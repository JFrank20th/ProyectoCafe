using System.Globalization;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;

namespace ProyectoCafe.Application.Services;

/// <summary>
/// Reportes de rentabilidad, KPIs, alertas y simulación. El servicio solo lee:
/// no modifica ventas, costos ni comisiones. La simulación es un cálculo en
/// memoria sobre las proyecciones agregadas del repositorio.
/// </summary>
public sealed class RentabilidadService(
    IRentabilidadRepository rentabilidad,
    ICostoLoteRepository costosLote,
    ICatalogoCostoRepository catalogosCosto,
    CostoLoteCalculadora calculadora,
    TimeProvider timeProvider)
{
    private const string CodigoMateriaPrima = "MATERIA_PRIMA";

    private readonly IRentabilidadRepository _rentabilidad = rentabilidad;
    private readonly ICostoLoteRepository _costosLote = costosLote;
    private readonly ICatalogoCostoRepository _catalogosCosto = catalogosCosto;
    private readonly CostoLoteCalculadora _calculadora = calculadora;
    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<OperationResult<RentabilidadLoteDto>> GetLoteAsync(
        int loteCafeId,
        string? periodo,
        CancellationToken ct)
    {
        var periodoResultado = ParsePeriodo(periodo, null, null);
        if (!periodoResultado.IsSuccess)
        {
            return OperationResult<RentabilidadLoteDto>.Validation(
                new Dictionary<string, string[]>(periodoResultado.Errors));
        }

        var rango = periodoResultado.Value!;
        var lote = await _costosLote.FindLoteAsync(loteCafeId, ct);
        if (lote is null)
        {
            return OperationResult<RentabilidadLoteDto>.NotFound();
        }

        var parametros = await _catalogosCosto.GetParametrosAsync(ct);
        var fechaInicio = parametros?.FechaInicioCosteo.Date ?? DateTime.MinValue;
        var umbral = parametros?.UmbralVariacionPorcentaje ?? 10m;
        var esHistorico = lote.FechaProduccion.Date < fechaInicio;

        var lineas = await _rentabilidad.ListVentasLineasAsync(
            loteCafeId,
            rango.Desde,
            rango.Hasta,
            ct);
        var costeoResultado = await _calculadora.CalcularCosteoAsync(loteCafeId, ct);
        if (!costeoResultado.IsSuccess || costeoResultado.Value is null)
        {
            return OperationResult<RentabilidadLoteDto>.NotFound();
        }

        var costeo = costeoResultado.Value;
        var costos = await _rentabilidad.ListCostosConceptoAsync(
            [loteCafeId],
            fechaInicio,
            ct);

        var skuCosteo = costeo.Presentaciones.ToDictionary(
            p => (PresentacionCafeId: p.PresentacionCafeId,
                  TipoCafeId: p.TipoCafeId ?? 0));
        var ventas = new List<VentaLoteDto>(lineas.Count);
        var acumulados = new Dictionary<(int PresentacionCafeId, int TipoCafeId), AcumuladoVenta>();

        foreach (var linea in lineas)
        {
            var utilidadVenta = linea.VentaTotal - linea.CostoVentaTotal;
            var utilidadLinea = linea.CostoProduccionTotalAplicado.HasValue
                ? linea.Subtotal - linea.CostoProduccionTotalAplicado.Value
                : 0m;
            var comision = CalcularComisionAsignada(
                linea.ComisionMonto,
                linea.ComisionModalidad,
                linea.ComisionEstado,
                linea.Subtotal,
                utilidadLinea,
                linea.VentaTotal,
                utilidadVenta);

            decimal? costoActual = null;
            if (skuCosteo.TryGetValue(
                    (linea.PresentacionCafeId, linea.TipoCafeId),
                    out var sku) &&
                sku.CostoUnitario.HasValue)
            {
                costoActual = CosteoReglas.RedondearMoneda(
                    sku.CostoUnitario.Value * linea.CantidadPaquetes);
            }

            var utilidad = linea.CostoProduccionTotalAplicado.HasValue
                ? CosteoReglas.RedondearMoneda(
                    linea.Subtotal - linea.CostoProduccionTotalAplicado.Value)
                : (decimal?)null;
            var margen = utilidad.HasValue && linea.Subtotal > 0m
                ? CosteoReglas.RedondearPorcentaje(utilidad.Value / linea.Subtotal * 100m)
                : (decimal?)null;

            ventas.Add(new VentaLoteDto
            {
                VentaId = linea.VentaId,
                NumeroVenta = linea.NumeroVenta,
                FechaVenta = linea.FechaVenta,
                ClienteNombre = linea.ClienteNombre,
                VentaDetalleId = linea.VentaDetalleId,
                PresentacionCafeId = linea.PresentacionCafeId,
                PresentacionCodigo = linea.PresentacionCodigo,
                PresentacionNombre = linea.PresentacionNombre,
                TipoCafeId = linea.TipoCafeId,
                TipoCafeCodigo = linea.TipoCafeCodigo,
                TipoCafeNombre = linea.TipoCafeNombre,
                CantidadPaquetes = linea.CantidadPaquetes,
                PrecioUnitario = linea.PrecioUnitario,
                Subtotal = linea.Subtotal,
                CostoAplicado = linea.CostoProduccionTotalAplicado,
                CostoActual = costoActual,
                ComisionAsignada = comision,
                Utilidad = utilidad,
                Margen = margen,
                TipoCosteoAplicado = linea.TipoCosteoAplicado,
                TieneCosto = linea.CostoProduccionTotalAplicado.HasValue,
            });

            var key = (linea.PresentacionCafeId, linea.TipoCafeId);
            if (!acumulados.TryGetValue(key, out var acumulado))
            {
                acumulado = new AcumuladoVenta
                {
                    PresentacionCafeId = linea.PresentacionCafeId,
                    PresentacionCodigo = linea.PresentacionCodigo,
                    PresentacionNombre = linea.PresentacionNombre,
                    TipoCafeId = linea.TipoCafeId,
                    TipoCafeCodigo = linea.TipoCafeCodigo,
                    TipoCafeNombre = linea.TipoCafeNombre,
                };
                acumulados[key] = acumulado;
            }

            acumulado.Ingresos += linea.Subtotal;
            acumulado.CostoVendido += linea.CostoProduccionTotalAplicado ?? 0m;
            acumulado.Comision += comision;
            acumulado.Vendidas += linea.CantidadPaquetes;
            acumulado.Lineas++;
            if (linea.CostoProduccionTotalAplicado.HasValue)
            {
                acumulado.LineasConCosto++;
            }
        }

        var presentaciones = new List<RentabilidadPresentacionDto>();
        foreach (var key in skuCosteo.Keys
                     .Union(acumulados.Keys)
                     .OrderBy(k => skuCosteo.TryGetValue(k, out var s)
                         ? s.PresentacionCodigo
                         : acumulados[k].PresentacionCodigo)
                     .ThenBy(k => k.TipoCafeId))
        {
            skuCosteo.TryGetValue(key, out var sku);
            acumulados.TryGetValue(key, out var acumulado);
            var ingresos = CosteoReglas.RedondearMoneda(acumulado?.Ingresos ?? 0m);
            var costoVendido = CosteoReglas.RedondearMoneda(acumulado?.CostoVendido ?? 0m);
            var comision = CosteoReglas.RedondearMoneda(acumulado?.Comision ?? 0m);
            var bruta = CosteoReglas.RedondearMoneda(ingresos - costoVendido);
            var neta = CosteoReglas.RedondearMoneda(bruta - comision);
            var vendidas = acumulado?.Vendidas ?? 0;

            presentaciones.Add(new RentabilidadPresentacionDto
            {
                PresentacionCafeId = key.PresentacionCafeId,
                PresentacionCodigo = sku?.PresentacionCodigo ??
                                     acumulado?.PresentacionCodigo ?? string.Empty,
                PresentacionNombre = sku?.PresentacionNombre ??
                                     acumulado?.PresentacionNombre ?? string.Empty,
                TipoCafeId = key.TipoCafeId,
                TipoCafeCodigo = sku?.TipoCafeCodigo ?? acumulado?.TipoCafeCodigo,
                TipoCafeNombre = sku?.TipoCafeNombre ?? acumulado?.TipoCafeNombre,
                Producidas = sku?.Producidas ?? 0,
                Vendidas = vendidas,
                Disponibles = sku?.Disponibles ?? 0,
                KgProducidos = sku?.KgProducidos ?? 0m,
                CostoUnitario = sku?.CostoUnitario,
                CostoVendido = costoVendido,
                CostoInventario = sku?.CostoInventario ?? 0m,
                Ingresos = ingresos,
                PrecioPromedio = vendidas > 0
                    ? CosteoReglas.RedondearMoneda(ingresos / vendidas)
                    : 0m,
                ComisionAsignada = comision,
                UtilidadBruta = bruta,
                UtilidadNeta = neta,
                MargenBruto = ingresos > 0m &&
                              acumulado is not null &&
                              acumulado.Lineas == acumulado.LineasConCosto
                    ? CosteoReglas.RedondearPorcentaje(bruta / ingresos * 100m)
                    : null,
                MargenNeto = ingresos > 0m &&
                             acumulado is not null &&
                             acumulado.Lineas == acumulado.LineasConCosto
                    ? CosteoReglas.RedondearPorcentaje(neta / ingresos * 100m)
                    : null,
            });
        }

        var ingresosTotal = CosteoReglas.RedondearMoneda(ventas.Sum(v => v.Subtotal));
        var costoVendidoTotal = CosteoReglas.RedondearMoneda(
            ventas.Sum(v => v.CostoAplicado ?? 0m));
        var comisionTotal = CosteoReglas.RedondearMoneda(
            ventas.Sum(v => v.ComisionAsignada));
        var utilidadBruta = CosteoReglas.RedondearMoneda(
            ingresosTotal - costoVendidoTotal);
        var gastosComercializacion = CosteoReglas.RedondearMoneda(
            costeo.CostoComercializacion);
        var utilidadNeta = CosteoReglas.RedondearMoneda(
            utilidadBruta - comisionTotal - gastosComercializacion);
        var costoInventario = CosteoReglas.RedondearMoneda(
            costeo.Presentaciones.Sum(p => p.CostoInventario));
        var utilidadProyectada = CalcularUtilidadProyectada(
            utilidadNeta,
            presentaciones,
            esHistorico);

        var advertencias = new List<string>();
        if (esHistorico)
        {
            advertencias.Add(
                "Lote anterior al inicio del costeo; no se calculan márgenes históricos.");
        }

        var lineasConCosto = ventas.Count(v => v.TieneCosto);
        var cobertura = ventas.Count > 0
            ? CosteoReglas.RedondearPorcentaje(
                lineasConCosto * 100m / ventas.Count)
            : 0m;

        if (ventas.Count > 0 && lineasConCosto < ventas.Count)
        {
            advertencias.Add(
                $"{ventas.Count - lineasConCosto} línea(s) de venta no tienen costo trazable.");
        }

        if (utilidadNeta < 0 && ingresosTotal > 0)
        {
            advertencias.Add("La utilidad neta del lote es negativa.");
        }

        return OperationResult<RentabilidadLoteDto>.Success(new RentabilidadLoteDto
        {
            LoteCafeId = lote.LoteCafeId,
            CodigoLote = lote.CodigoLote,
            FechaProduccion = lote.FechaProduccion,
            EstadoLote = lote.Estado,
            EsLoteHistorico = esHistorico,
            EstadoCosteo = costeo.EstadoCosteo,
            Ingresos = ingresosTotal,
            CostoVendido = costoVendidoTotal,
            UtilidadBruta = utilidadBruta,
            ComisionAsignada = comisionTotal,
            GastosComercializacion = gastosComercializacion,
            UtilidadNeta = utilidadNeta,
            MargenBruto = !esHistorico && ingresosTotal > 0m &&
                          ventas.Count > 0 &&
                          ventas.Count == lineasConCosto
                ? CosteoReglas.RedondearPorcentaje(utilidadBruta / ingresosTotal * 100m)
                : null,
            MargenNeto = !esHistorico && ingresosTotal > 0m &&
                         ventas.Count > 0 &&
                         ventas.Count == lineasConCosto
                ? CosteoReglas.RedondearPorcentaje(utilidadNeta / ingresosTotal * 100m)
                : null,
            CostoProduccionLote = costeo.CostoTotal,
            CostoInventarioDisponible = costoInventario,
            UtilidadProyectada = utilidadProyectada,
            UnidadesProducidas = costeo.Presentaciones.Sum(p => p.Producidas),
            UnidadesVendidas = ventas.Sum(v => v.CantidadPaquetes),
            UnidadesDisponibles = costeo.Presentaciones.Sum(p => p.Disponibles),
            KgProducidos = costeo.KgProducidos,
            CostoPorKg = costeo.CostoPorKg,
            LineasVenta = ventas.Count,
            LineasConCosto = lineasConCosto,
            CoberturaPorcentaje = cobertura,
            Presentaciones = presentaciones,
            Ventas = ventas,
            Pareto = ConstruirPareto(costos, EtapaCosto.Produccion),
            VariacionEstimadoReal = ConstruirVariaciones(costos, umbral),
            Advertencias = advertencias,
        });
    }

    public async Task<OperationResult<RentabilidadResumenDto>> GetResumenAsync(
        string? periodo,
        CancellationToken ct)
    {
        var periodoResultado = ParsePeriodo(periodo, null, null);
        if (!periodoResultado.IsSuccess)
        {
            return OperationResult<RentabilidadResumenDto>.Validation(
                new Dictionary<string, string[]>(periodoResultado.Errors));
        }

        var resumen = await CalcularResumenAsync(
            periodoResultado.Value!,
            null,
            null,
            ct);

        return OperationResult<RentabilidadResumenDto>.Success(resumen);
    }

    public async Task<IReadOnlyList<AlertaCostoDto>> GetAlertasAsync(CancellationToken ct)
    {
        var parametros = await _catalogosCosto.GetParametrosAsync(ct);
        var fechaInicio = parametros?.FechaInicioCosteo.Date ?? DateTime.MinValue;
        var dias = parametros?.DiasAlertaCostoPendiente ?? 7;
        var umbral = parametros?.UmbralVariacionPorcentaje ?? 10m;
        var margenObjetivo = parametros?.MargenObjetivoPorcentaje ?? 30m;
        var hoy = _timeProvider.GetUtcNow().UtcDateTime.Date;
        var fechaLimite = hoy.AddDays(-dias);

        var alertas = new List<AlertaCostoDto>();

        foreach (var concepto in await _rentabilidad.ListConceptosSinTarifaAsync(hoy, ct))
        {
            alertas.Add(new AlertaCostoDto
            {
                Tipo = TipoAlertaCosto.ConceptoSinTarifa,
                Severidad = SeveridadAlertaCosto.Media,
                Entidad = "ConceptoCosto",
                EntidadId = concepto.ConceptoCostoId,
                Mensaje = $"El concepto '{concepto.Nombre}' genera estimado automático " +
                          "pero no tiene una tarifa vigente.",
                RutaAccion = $"/costos/conceptos/{concepto.ConceptoCostoId}/tarifas",
            });
        }

        foreach (var lote in await _rentabilidad.ListLotesSinCostosNoMateriaPrimaAsync(
                     fechaInicio,
                     fechaLimite,
                     hoy,
                     ct))
        {
            alertas.Add(new AlertaCostoDto
            {
                Tipo = TipoAlertaCosto.LoteSinCostos,
                Severidad = SeveridadAlertaCosto.Alta,
                Entidad = "LoteCafe",
                EntidadId = lote.LoteCafeId,
                Mensaje = $"El lote '{lote.CodigoLote}' lleva {lote.DiasTranscurridos} " +
                          "día(s) sin costos distintos de materia prima.",
                RutaAccion = $"/costos/lotes/{lote.LoteCafeId}",
            });
        }

        foreach (var variacion in await _rentabilidad.ListVariacionesCostoAsync(
                     fechaInicio,
                     ct))
        {
            var diferencia = CosteoReglas.RedondearMoneda(
                variacion.Real - variacion.Estimado);
            var porcentaje = CosteoReglas.RedondearPorcentaje(
                diferencia / variacion.Estimado * 100m);
            if (Math.Abs(porcentaje) <= umbral)
            {
                continue;
            }

            alertas.Add(new AlertaCostoDto
            {
                Tipo = TipoAlertaCosto.VariacionEstimadoReal,
                Severidad = Math.Abs(porcentaje) >= umbral * 2m
                    ? SeveridadAlertaCosto.Alta
                    : SeveridadAlertaCosto.Media,
                Entidad = "LoteCafe",
                EntidadId = variacion.LoteCafeId,
                Mensaje = $"El concepto '{variacion.ConceptoNombre}' del lote " +
                          $"'{variacion.CodigoLote}' varió {porcentaje.ToString("0.####", CultureInfo.InvariantCulture)} % " +
                          $"frente al estimado.",
                RutaAccion = $"/costos/lotes/{variacion.LoteCafeId}",
            });
        }

        foreach (var linea in await _rentabilidad.ListLotesConLineasSinCostoAsync(
                     fechaInicio,
                     ct))
        {
            alertas.Add(new AlertaCostoDto
            {
                Tipo = TipoAlertaCosto.VentaSinCosto,
                Severidad = SeveridadAlertaCosto.Alta,
                Entidad = "LoteCafe",
                EntidadId = linea.LoteCafeId,
                Mensaje = $"El lote costeable '{linea.CodigoLote}' tiene " +
                          $"{linea.LineasSinCosto} línea(s) de venta sin costo trazable.",
                RutaAccion = $"/costos/lotes/{linea.LoteCafeId}",
            });
        }

        foreach (var comision in await _rentabilidad.ListComisionesPendientesAsync(
                     fechaInicio,
                     fechaLimite,
                     hoy,
                     ct))
        {
            alertas.Add(new AlertaCostoDto
            {
                Tipo = TipoAlertaCosto.ComisionPendiente,
                Severidad = SeveridadAlertaCosto.Media,
                Entidad = "ComisionVenta",
                EntidadId = comision.ComisionVentaId,
                Mensaje = $"La comisión de la venta {comision.NumeroVenta} " +
                          $"({comision.VendedorNombre}) lleva {comision.DiasTranscurridos} " +
                          "día(s) pendiente de pago.",
                RutaAccion = "/costos/comisiones",
            });
        }

        var margenes = await CalcularMargenesPorLoteAsync(fechaInicio, null, null, ct);
        foreach (var lote in margenes)
        {
            if (lote.Ingresos <= 0m || !lote.MargenNeto.HasValue)
            {
                continue;
            }

            if (lote.MargenNeto.Value >= margenObjetivo)
            {
                continue;
            }

            alertas.Add(new AlertaCostoDto
            {
                Tipo = TipoAlertaCosto.MargenBajoObjetivo,
                Severidad = SeveridadAlertaCosto.Alta,
                Entidad = "LoteCafe",
                EntidadId = lote.LoteCafeId,
                Mensaje = $"El lote '{lote.CodigoLote}' tiene un margen neto de " +
                          $"{lote.MargenNeto.Value.ToString("0.####", CultureInfo.InvariantCulture)} %, " +
                          $"por debajo del objetivo de {margenObjetivo.ToString("0.####", CultureInfo.InvariantCulture)} %.",
                RutaAccion = $"/costos/lotes/{lote.LoteCafeId}",
            });
        }

        return alertas
            .OrderByDescending(a => a.Severidad)
            .ThenBy(a => a.Tipo)
            .ThenBy(a => a.EntidadId)
            .ToArray();
    }

    public async Task<OperationResult<SimulacionResponse>> SimularAsync(
        SimulacionRequest request,
        CancellationToken ct)
    {
        var errores = new Dictionary<string, string[]>();
        if (request.AjustePrecioPorcentaje < -100m)
        {
            errores[nameof(SimulacionRequest.AjustePrecioPorcentaje)] =
                ["El ajuste de precio no puede reducir más del 100 %."];
        }

        if (request.AjusteCostoPorcentaje < -100m)
        {
            errores[nameof(SimulacionRequest.AjusteCostoPorcentaje)] =
                ["El ajuste de costo no puede reducir más del 100 %."];
        }

        if (request.AjusteVolumenPorcentaje < -100m)
        {
            errores[nameof(SimulacionRequest.AjusteVolumenPorcentaje)] =
                ["El ajuste de volumen no puede reducir más del 100 %."];
        }

        var periodoResultado = ParsePeriodo(
            request.Periodo,
            request.Desde,
            request.Hasta);
        if (!periodoResultado.IsSuccess)
        {
            foreach (var error in periodoResultado.Errors)
            {
                errores[error.Key] = error.Value;
            }
        }

        if (errores.Count > 0)
        {
            return OperationResult<SimulacionResponse>.Validation(errores);
        }

        var rango = periodoResultado.Value!;
        IReadOnlyList<int>? loteIds = null;
        if (request.LoteCafeIds is { Count: > 0 })
        {
            loteIds = request.LoteCafeIds.Distinct().ToArray();
        }
        else if (request.LoteCafeId.HasValue)
        {
            loteIds = [request.LoteCafeId.Value];
        }

        if (loteIds is not null)
        {
            foreach (var loteId in loteIds)
            {
                var lote = await _costosLote.FindLoteAsync(loteId, ct);
                if (lote is null)
                {
                    return OperationResult<SimulacionResponse>.NotFound();
                }
            }
        }

        var parametros = await _catalogosCosto.GetParametrosAsync(ct);
        var fechaInicio = parametros?.FechaInicioCosteo.Date ?? DateTime.MinValue;
        var filtro = new RentabilidadFiltro
        {
            Desde = rango.Desde,
            Hasta = rango.Hasta,
            LoteCafeIds = loteIds,
            FechaInicioCosteo = fechaInicio,
        };

        var participaciones = await _rentabilidad.ListParticipacionesVentaAsync(
            filtro,
            ct);
        var lotes = participaciones
            .GroupBy(p => new { p.LoteCafeId, p.CodigoLote })
            .Select(g => new LoteSimulacionBase
            {
                LoteCafeId = g.Key.LoteCafeId,
                CodigoLote = g.Key.CodigoLote,
                Ingresos = CosteoReglas.RedondearMoneda(g.Sum(x => x.SubtotalLote)),
                CostoVendido = CosteoReglas.RedondearMoneda(g.Sum(x => x.CostoLote)),
                Comision = CosteoReglas.RedondearMoneda(g.Sum(x =>
                    CalcularComisionAsignada(
                        x.ComisionMonto,
                        x.ComisionModalidad,
                        x.ComisionEstado,
                        x.SubtotalLote,
                        x.SubtotalLote - x.CostoLote,
                        x.VentaTotal,
                        x.VentaTotal - x.CostoVentaTotal))),
                ComisionesPorModalidad = g
                    .Where(x => x.ComisionModalidad.HasValue)
                    .GroupBy(x => x.ComisionModalidad!.Value)
                    .ToDictionary(
                        mg => mg.Key,
                        mg => CosteoReglas.RedondearMoneda(mg.Sum(x =>
                            CalcularComisionAsignada(
                                x.ComisionMonto,
                                x.ComisionModalidad,
                                x.ComisionEstado,
                                x.SubtotalLote,
                                x.SubtotalLote - x.CostoLote,
                                x.VentaTotal,
                                x.VentaTotal - x.CostoVentaTotal)))),
            })
            .OrderBy(l => l.CodigoLote)
            .ToList();

        var idsConVentas = lotes.Select(l => l.LoteCafeId).ToArray();
        var costos = await _rentabilidad.ListCostosConceptoAsync(
            idsConVentas,
            fechaInicio,
            ct);
        var costosPorLote = costos
            .GroupBy(c => c.LoteCafeId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<CostoConceptoRentabilidadRow>)g.ToArray());

        Dictionary<(int LoteCafeId, int PresentacionCafeId, int TipoCafeId), decimal>
            preciosPorSku = new();
        if (request.IncluirInventarioDisponible && idsConVentas.Length > 0)
        {
            foreach (var precio in await _rentabilidad.ListPreciosPromedioSkuAsync(
                         idsConVentas,
                         ct))
            {
                preciosPorSku[(precio.LoteCafeId, precio.PresentacionCafeId, precio.TipoCafeId)] =
                    precio.Unidades > 0
                        ? precio.Ingresos / precio.Unidades
                        : 0m;
            }
        }

        var simulados = new List<SimulacionLoteDto>(lotes.Count);
        foreach (var lote in lotes)
        {
            var costosLote = costosPorLote.GetValueOrDefault(
                lote.LoteCafeId,
                Array.Empty<CostoConceptoRentabilidadRow>());
            var costoProduccion = CalcularCostoVigente(costosLote, EtapaCosto.Produccion);
            var costoMateriaPrima = CalcularCostoVigente(
                costosLote,
                EtapaCosto.Produccion,
                CodigoMateriaPrima);
            var gastos = CalcularCostoVigente(costosLote, EtapaCosto.Comercializacion);
            var utilidadBruta = CosteoReglas.RedondearMoneda(
                lote.Ingresos - lote.CostoVendido);
            var utilidadNeta = CosteoReglas.RedondearMoneda(
                utilidadBruta - lote.Comision - gastos);

            var actual = new SimulacionEscenarioDto
            {
                Ingresos = lote.Ingresos,
                CostoVendido = lote.CostoVendido,
                Comision = lote.Comision,
                GastosComercializacion = gastos,
                UtilidadBruta = utilidadBruta,
                UtilidadNeta = utilidadNeta,
                MargenBruto = lote.Ingresos > 0m
                    ? CosteoReglas.RedondearPorcentaje(utilidadBruta / lote.Ingresos * 100m)
                    : null,
                MargenNeto = lote.Ingresos > 0m
                    ? CosteoReglas.RedondearPorcentaje(utilidadNeta / lote.Ingresos * 100m)
                    : null,
            };

            var factorPrecio = 1m + request.AjustePrecioPorcentaje / 100m;
            var factorCosto = 1m + request.AjusteCostoPorcentaje / 100m;
            var factorVolumen = 1m + request.AjusteVolumenPorcentaje / 100m;
            var ingresosSimulados = CosteoReglas.RedondearMoneda(
                lote.Ingresos * factorPrecio * factorVolumen);
            var costoNoMateria = Math.Max(0m, costoProduccion - costoMateriaPrima);
            var costoProduccionSimulado = CosteoReglas.RedondearMoneda(
                costoMateriaPrima + costoNoMateria * factorCosto);
            var proporcionVendida = costoProduccion > 0m
                ? lote.CostoVendido / costoProduccion
                : 1m;
            var costoVendidoSimulado = CosteoReglas.RedondearMoneda(
                costoProduccionSimulado * proporcionVendida * factorVolumen);
            var brutaVentasSimulada = CosteoReglas.RedondearMoneda(
                ingresosSimulados - costoVendidoSimulado);
            var comisionSimulada = CalcularComisionSimulada(
                lote.ComisionesPorModalidad,
                lote.Ingresos,
                ingresosSimulados,
                utilidadBruta,
                brutaVentasSimulada,
                factorVolumen);
            var gastosSimulados = CosteoReglas.RedondearMoneda(gastos * factorCosto);

            if (request.IncluirInventarioDisponible)
            {
                var costeoResultado = await _calculadora.CalcularCosteoAsync(
                    lote.LoteCafeId,
                    ct);
                if (costeoResultado.IsSuccess && costeoResultado.Value is not null)
                {
                    var proporcionNoMateria = costoProduccion > 0m
                        ? costoNoMateria / costoProduccion
                        : 0m;
                    foreach (var presentacion in costeoResultado.Value.Presentaciones)
                    {
                        if (presentacion.Disponibles <= 0)
                        {
                            continue;
                        }

                        var precioPromedio = preciosPorSku.GetValueOrDefault(
                            (lote.LoteCafeId,
                                presentacion.PresentacionCafeId,
                                presentacion.TipoCafeId ?? 0));
                        var unidadesSimuladas = Math.Max(
                            0m,
                            presentacion.Disponibles * factorVolumen);
                        var ingresoInventario = CosteoReglas.RedondearMoneda(
                            unidadesSimuladas * precioPromedio * factorPrecio);
                        var costoInventarioSimulado = CosteoReglas.RedondearMoneda(
                            presentacion.CostoInventario *
                            (1m + request.AjusteCostoPorcentaje / 100m * proporcionNoMateria) *
                            factorVolumen);

                        ingresosSimulados = CosteoReglas.RedondearMoneda(
                            ingresosSimulados + ingresoInventario);
                        costoVendidoSimulado = CosteoReglas.RedondearMoneda(
                            costoVendidoSimulado + costoInventarioSimulado);
                    }
                }
            }

            var brutaSimulada = CosteoReglas.RedondearMoneda(
                ingresosSimulados - costoVendidoSimulado);
            var netaSimulada = CosteoReglas.RedondearMoneda(
                brutaSimulada - comisionSimulada - gastosSimulados);

            simulados.Add(new SimulacionLoteDto
            {
                LoteCafeId = lote.LoteCafeId,
                CodigoLote = lote.CodigoLote,
                Actual = actual,
                Simulado = new SimulacionEscenarioDto
                {
                    Ingresos = ingresosSimulados,
                    CostoVendido = costoVendidoSimulado,
                    Comision = comisionSimulada,
                    GastosComercializacion = gastosSimulados,
                    UtilidadBruta = brutaSimulada,
                    UtilidadNeta = netaSimulada,
                    MargenBruto = ingresosSimulados > 0m
                        ? CosteoReglas.RedondearPorcentaje(
                            brutaSimulada / ingresosSimulados * 100m)
                        : null,
                    MargenNeto = ingresosSimulados > 0m
                        ? CosteoReglas.RedondearPorcentaje(
                            netaSimulada / ingresosSimulados * 100m)
                        : null,
                },
            });
        }

        return OperationResult<SimulacionResponse>.Success(new SimulacionResponse
        {
            AjustePrecioPorcentaje = request.AjustePrecioPorcentaje,
            AjusteCostoPorcentaje = request.AjusteCostoPorcentaje,
            AjusteVolumenPorcentaje = request.AjusteVolumenPorcentaje,
            IncluyeInventarioDisponible = request.IncluirInventarioDisponible,
            Periodo = rango,
            Lotes = simulados,
            Actual = SumarEscenarios(simulados.Select(l => l.Actual)),
            Simulado = SumarEscenarios(simulados.Select(l => l.Simulado)),
        });
    }

    private async Task<RentabilidadResumenDto> CalcularResumenAsync(
        PeriodoRentabilidadDto rango,
        IReadOnlyList<int>? loteFiltro,
        int? topLimite,
        CancellationToken ct)
    {
        var parametros = await _catalogosCosto.GetParametrosAsync(ct);
        var fechaInicio = parametros?.FechaInicioCosteo.Date ?? DateTime.MinValue;
        var umbral = parametros?.UmbralVariacionPorcentaje ?? 10m;
        var filtro = new RentabilidadFiltro
        {
            Desde = rango.Desde,
            Hasta = rango.Hasta,
            LoteCafeIds = loteFiltro,
            FechaInicioCosteo = fechaInicio,
        };

        var participaciones = await _rentabilidad.ListParticipacionesVentaAsync(
            filtro,
            ct);
        var presentacionesVenta = await _rentabilidad.ListParticipacionesPresentacionAsync(
            filtro,
            ct);
        var loteIds = participaciones
            .Select(p => p.LoteCafeId)
            .Distinct()
            .ToArray();
        var costos = await _rentabilidad.ListCostosConceptoAsync(
            loteIds,
            fechaInicio,
            ct);
        var produccion = await _rentabilidad.ListProduccionExistenciaAsync(loteIds, ct);
        var produccionPorLote = produccion.ToDictionary(p => p.LoteCafeId);
        var costosPorLote = costos
            .GroupBy(c => c.LoteCafeId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<CostoConceptoRentabilidadRow>)g.ToArray());

        var lotes = participaciones
            .GroupBy(p => new
            {
                p.LoteCafeId,
                p.CodigoLote,
                p.FechaProduccion,
            })
            .Select(g =>
            {
                var ingresos = CosteoReglas.RedondearMoneda(g.Sum(x => x.SubtotalLote));
                var costoVendido = CosteoReglas.RedondearMoneda(g.Sum(x => x.CostoLote));
                var comision = CosteoReglas.RedondearMoneda(g.Sum(x =>
                    CalcularComisionAsignada(
                        x.ComisionMonto,
                        x.ComisionModalidad,
                        x.ComisionEstado,
                        x.SubtotalLote,
                        x.SubtotalLote - x.CostoLote,
                        x.VentaTotal,
                        x.VentaTotal - x.CostoVentaTotal)));
                var costosLote = costosPorLote.GetValueOrDefault(
                    g.Key.LoteCafeId,
                    Array.Empty<CostoConceptoRentabilidadRow>());
                var gastos = CalcularCostoVigente(
                    costosLote,
                    EtapaCosto.Comercializacion);
                var bruta = CosteoReglas.RedondearMoneda(ingresos - costoVendido);
                var neta = CosteoReglas.RedondearMoneda(
                    bruta - comision - gastos);

                return new LoteResumenCalculado
                {
                    LoteCafeId = g.Key.LoteCafeId,
                    CodigoLote = g.Key.CodigoLote,
                    FechaProduccion = g.Key.FechaProduccion,
                    Ingresos = ingresos,
                    CostoVendido = costoVendido,
                    Comision = comision,
                    GastosComercializacion = gastos,
                    UtilidadBruta = bruta,
                    UtilidadNeta = neta,
                    UnidadesVendidas = g.Sum(x => x.UnidadesLote),
                    CostoProduccion = CalcularCostoVigente(
                        costosLote,
                        EtapaCosto.Produccion),
                    TieneCostosNoMateriaPrima = costosLote.Any(c =>
                        c.Etapa == EtapaCosto.Produccion &&
                        !string.Equals(
                            c.ConceptoCodigo,
                            CodigoMateriaPrima,
                            StringComparison.Ordinal)),
                    EstadoCosteo = CalcularEstadoCosteo(costosLote),
                };
            })
            .OrderByDescending(l => l.UtilidadNeta)
            .ToList();

        var ingresosTotal = CosteoReglas.RedondearMoneda(
            lotes.Sum(l => l.Ingresos));
        var costoVendidoTotal = CosteoReglas.RedondearMoneda(
            lotes.Sum(l => l.CostoVendido));
        var comisionTotal = CosteoReglas.RedondearMoneda(
            lotes.Sum(l => l.Comision));
        var gastosTotal = CosteoReglas.RedondearMoneda(
            lotes.Sum(l => l.GastosComercializacion));
        var utilidadBruta = CosteoReglas.RedondearMoneda(
            ingresosTotal - costoVendidoTotal);
        var utilidadNeta = CosteoReglas.RedondearMoneda(
            utilidadBruta - comisionTotal - gastosTotal);

        var lineas = presentacionesVenta.Sum(p => p.Lineas);
        var lineasConCosto = presentacionesVenta.Sum(p => p.LineasConCosto);
        var cobertura = lineas > 0
            ? CosteoReglas.RedondearPorcentaje(lineasConCosto * 100m / lineas)
            : 0m;

        var gastosPorLote = lotes.ToDictionary(
            l => l.LoteCafeId,
            l => l.GastosComercializacion);
        var ingresosPorLote = lotes.ToDictionary(
            l => l.LoteCafeId,
            l => l.Ingresos);

        var series = participaciones
            .GroupBy(p => new { p.FechaVenta.Year, p.FechaVenta.Month })
            .OrderBy(g => g.Key.Year)
            .ThenBy(g => g.Key.Month)
            .Select(g =>
            {
                var ingresos = CosteoReglas.RedondearMoneda(
                    g.Sum(x => x.SubtotalLote));
                var costo = CosteoReglas.RedondearMoneda(g.Sum(x => x.CostoLote));
                var comision = CosteoReglas.RedondearMoneda(g.Sum(x =>
                    CalcularComisionAsignada(
                        x.ComisionMonto,
                        x.ComisionModalidad,
                        x.ComisionEstado,
                        x.SubtotalLote,
                        x.SubtotalLote - x.CostoLote,
                        x.VentaTotal,
                        x.VentaTotal - x.CostoVentaTotal)));
                var gastos = CosteoReglas.RedondearMoneda(g.Sum(x =>
                {
                    var ingresosLote = ingresosPorLote.GetValueOrDefault(x.LoteCafeId);
                    var gastosLote = gastosPorLote.GetValueOrDefault(x.LoteCafeId);
                    return ingresosLote > 0m
                        ? gastosLote * x.SubtotalLote / ingresosLote
                        : 0m;
                }));
                var neta = CosteoReglas.RedondearMoneda(
                    ingresos - costo - comision - gastos);

                return new SerieRentabilidadDto
                {
                    Anio = g.Key.Year,
                    Mes = g.Key.Month,
                    Etiqueta = new DateTime(g.Key.Year, g.Key.Month, 1)
                        .ToString("yyyy-MM", CultureInfo.InvariantCulture),
                    Ingresos = ingresos,
                    CostoVendido = costo,
                    Comision = comision,
                    UtilidadNeta = neta,
                    MargenNeto = ingresos > 0m
                        ? CosteoReglas.RedondearPorcentaje(neta / ingresos * 100m)
                        : null,
                };
            })
            .ToArray();

        var topLotes = lotes
            .Take(topLimite ?? int.MaxValue)
            .Select(l =>
            {
                var prod = produccionPorLote.GetValueOrDefault(l.LoteCafeId);
                var kg = prod?.KgProducidos ?? 0m;
                var costoKg = kg > 0m
                    ? CosteoReglas.RedondearCostoUnitario(l.CostoProduccion / kg)
                    : 0m;

                return new RentabilidadLoteResumenDto
                {
                    LoteCafeId = l.LoteCafeId,
                    CodigoLote = l.CodigoLote,
                    FechaProduccion = l.FechaProduccion,
                    UnidadesProducidas = prod?.UnidadesProducidas ?? 0,
                    UnidadesVendidas = l.UnidadesVendidas,
                    UnidadesDisponibles = prod?.UnidadesDisponibles ?? 0,
                    KgProducidos = kg,
                    CostoPorKg = costoKg,
                    Ingresos = l.Ingresos,
                    CostoVendido = l.CostoVendido,
                    Comision = l.Comision,
                    UtilidadNeta = l.UtilidadNeta,
                    MargenNeto = l.Ingresos > 0m
                        ? CosteoReglas.RedondearPorcentaje(
                            l.UtilidadNeta / l.Ingresos * 100m)
                        : null,
                    EstadoCosteo = l.EstadoCosteo,
                };
            })
            .ToArray();

        var topPresentaciones = presentacionesVenta
            .GroupBy(p => new
            {
                p.PresentacionCafeId,
                p.PresentacionCodigo,
                p.PresentacionNombre,
                p.TipoCafeId,
                p.TipoCafeCodigo,
                p.TipoCafeNombre,
            })
            .Select(g =>
            {
                var ingresos = CosteoReglas.RedondearMoneda(g.Sum(x => x.Subtotal));
                var costo = CosteoReglas.RedondearMoneda(g.Sum(x => x.Costo));
                var comision = CosteoReglas.RedondearMoneda(g.Sum(x =>
                    CalcularComisionAsignada(
                        x.ComisionMonto,
                        x.ComisionModalidad,
                        x.ComisionEstado,
                        x.Subtotal,
                        x.Subtotal - x.Costo,
                        x.VentaTotal,
                        x.VentaTotal - x.CostoVentaTotal)));
                var neta = CosteoReglas.RedondearMoneda(ingresos - costo - comision);

                return new RentabilidadPresentacionResumenDto
                {
                    PresentacionCafeId = g.Key.PresentacionCafeId,
                    PresentacionCodigo = g.Key.PresentacionCodigo,
                    PresentacionNombre = g.Key.PresentacionNombre,
                    TipoCafeId = g.Key.TipoCafeId,
                    TipoCafeCodigo = g.Key.TipoCafeCodigo,
                    TipoCafeNombre = g.Key.TipoCafeNombre,
                    UnidadesVendidas = g.Sum(x => x.Unidades),
                    Ingresos = ingresos,
                    CostoVendido = costo,
                    Comision = comision,
                    UtilidadNeta = neta,
                    MargenNeto = ingresos > 0m
                        ? CosteoReglas.RedondearPorcentaje(neta / ingresos * 100m)
                        : null,
                };
            })
            .OrderByDescending(p => p.UtilidadNeta)
            .Take(topLimite ?? int.MaxValue)
            .ToArray();

        var advertencias = new List<string>();
        if (lineas > 0 && lineasConCosto < lineas)
        {
            advertencias.Add(
                $"La cobertura de costos es {cobertura.ToString("0.####", CultureInfo.InvariantCulture)} %: " +
                $"{lineas - lineasConCosto} línea(s) no tienen costo trazable.");
        }

        if (parametros is null)
        {
            advertencias.Add(
                "No hay parámetros de costeo configurados; se usaron valores por defecto.");
        }

        return new RentabilidadResumenDto
        {
            Periodo = rango,
            Kpis = new KpiRentabilidadDto
            {
                Ingresos = ingresosTotal,
                CostoVendido = costoVendidoTotal,
                Comision = comisionTotal,
                GastosComercializacion = gastosTotal,
                UtilidadBruta = utilidadBruta,
                UtilidadNeta = utilidadNeta,
                MargenBruto = ingresosTotal > 0m
                    ? CosteoReglas.RedondearPorcentaje(
                        utilidadBruta / ingresosTotal * 100m)
                    : null,
                MargenNeto = ingresosTotal > 0m
                    ? CosteoReglas.RedondearPorcentaje(
                        utilidadNeta / ingresosTotal * 100m)
                    : null,
                LotesAnalizados = lotes.Count,
                LotesConCosteoPendiente = lotes.Count(l =>
                    !l.TieneCostosNoMateriaPrima),
            },
            LineasVenta = lineas,
            LineasConCosto = lineasConCosto,
            CoberturaPorcentaje = cobertura,
            Series = series,
            Pareto = ConstruirPareto(costos, EtapaCosto.Produccion),
            TopLotes = topLotes,
            TopPresentaciones = topPresentaciones,
            Advertencias = advertencias,
        };
    }

    private async Task<IReadOnlyList<LoteResumenCalculado>> CalcularMargenesPorLoteAsync(
        DateTime fechaInicioCosteo,
        DateTime? desde,
        DateTime? hasta,
        CancellationToken ct)
    {
        var filtro = new RentabilidadFiltro
        {
            Desde = desde,
            Hasta = hasta,
            FechaInicioCosteo = fechaInicioCosteo,
        };
        var participaciones = await _rentabilidad.ListParticipacionesVentaAsync(
            filtro,
            ct);
        var loteIds = participaciones.Select(p => p.LoteCafeId).Distinct().ToArray();
        var costos = await _rentabilidad.ListCostosConceptoAsync(
            loteIds,
            fechaInicioCosteo,
            ct);
        var costosPorLote = costos
            .GroupBy(c => c.LoteCafeId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<CostoConceptoRentabilidadRow>)g.ToArray());

        return participaciones
            .GroupBy(p => new
            {
                p.LoteCafeId,
                p.CodigoLote,
                p.FechaProduccion,
            })
            .Select(g =>
            {
                var ingresos = CosteoReglas.RedondearMoneda(g.Sum(x => x.SubtotalLote));
                var costo = CosteoReglas.RedondearMoneda(g.Sum(x => x.CostoLote));
                var comision = CosteoReglas.RedondearMoneda(g.Sum(x =>
                    CalcularComisionAsignada(
                        x.ComisionMonto,
                        x.ComisionModalidad,
                        x.ComisionEstado,
                        x.SubtotalLote,
                        x.SubtotalLote - x.CostoLote,
                        x.VentaTotal,
                        x.VentaTotal - x.CostoVentaTotal)));
                var costosLote = costosPorLote.GetValueOrDefault(
                    g.Key.LoteCafeId,
                    Array.Empty<CostoConceptoRentabilidadRow>());
                var gastos = CalcularCostoVigente(
                    costosLote,
                    EtapaCosto.Comercializacion);
                var neta = CosteoReglas.RedondearMoneda(ingresos - costo - comision - gastos);

                return new LoteResumenCalculado
                {
                    LoteCafeId = g.Key.LoteCafeId,
                    CodigoLote = g.Key.CodigoLote,
                    FechaProduccion = g.Key.FechaProduccion,
                    Ingresos = ingresos,
                    CostoVendido = costo,
                    Comision = comision,
                    GastosComercializacion = gastos,
                    UtilidadBruta = CosteoReglas.RedondearMoneda(ingresos - costo),
                    UtilidadNeta = neta,
                    UnidadesVendidas = g.Sum(x => x.UnidadesLote),
                    MargenNeto = ingresos > 0m
                        ? CosteoReglas.RedondearPorcentaje(neta / ingresos * 100m)
                        : null,
                };
            })
            .ToArray();
    }

    private static decimal CalcularComisionSimulada(
        IReadOnlyDictionary<ModalidadComision, decimal> comisionesPorModalidad,
        decimal ingresosActuales,
        decimal ingresosSimulados,
        decimal utilidadBrutaActual,
        decimal utilidadBrutaSimulada,
        decimal factorVolumen)
    {
        var total = 0m;
        foreach (var (modalidad, monto) in comisionesPorModalidad)
        {
            if (monto == 0m)
            {
                continue;
            }

            total += modalidad switch
            {
                ModalidadComision.ValorFijoPorVenta => monto,
                ModalidadComision.ValorFijoPorUnidad =>
                    CosteoReglas.RedondearMoneda(monto * factorVolumen),
                ModalidadComision.PorcentajeUtilidad =>
                    utilidadBrutaActual != 0m
                        ? CosteoReglas.RedondearMoneda(
                            monto * utilidadBrutaSimulada / utilidadBrutaActual)
                        : 0m,
                _ => ingresosActuales != 0m
                    ? CosteoReglas.RedondearMoneda(
                        monto * ingresosSimulados / ingresosActuales)
                    : 0m,
            };
        }

        return CosteoReglas.RedondearMoneda(total);
    }

    private static decimal CalcularComisionAsignada(
        decimal? comisionMonto,
        ModalidadComision? modalidad,
        EstadoComision? estado,
        decimal subtotalLinea,
        decimal utilidadLinea,
        decimal ventaTotal,
        decimal utilidadVenta)
    {
        if (comisionMonto is null ||
            comisionMonto.Value == 0m ||
            estado == EstadoComision.Anulada)
        {
            return 0m;
        }

        if (modalidad == ModalidadComision.PorcentajeUtilidad)
        {
            return utilidadVenta == 0m
                ? 0m
                : CosteoReglas.RedondearMoneda(
                    comisionMonto.Value * utilidadLinea / utilidadVenta);
        }

        return ventaTotal == 0m
            ? 0m
            : CosteoReglas.RedondearMoneda(
                comisionMonto.Value * subtotalLinea / ventaTotal);
    }

    private static IReadOnlyList<ParetoConceptoDto> ConstruirPareto(
        IReadOnlyList<CostoConceptoRentabilidadRow> rows,
        EtapaCosto etapa)
    {
        var conceptos = rows
            .Where(r => r.Etapa == etapa)
            .GroupBy(r => new
            {
                r.ConceptoCostoId,
                r.ConceptoCodigo,
                r.ConceptoNombre,
            })
            .Select(g => new
            {
                g.Key.ConceptoCostoId,
                g.Key.ConceptoCodigo,
                g.Key.ConceptoNombre,
                Monto = CosteoReglas.RedondearMoneda(
                    g.GroupBy(r => new { r.PresentacionCafeId, r.TipoCafeId })
                        .Sum(sku => CalcularMontoVigenteSku(sku))),
            })
            .Where(c => c.Monto != 0m)
            .OrderByDescending(c => c.Monto)
            .ToArray();

        var total = conceptos.Sum(c => c.Monto);
        var acumulado = 0m;
        var resultado = new List<ParetoConceptoDto>(conceptos.Length);
        foreach (var concepto in conceptos)
        {
            var porcentaje = total != 0m
                ? CosteoReglas.RedondearPorcentaje(concepto.Monto / total * 100m)
                : 0m;
            acumulado = CosteoReglas.RedondearPorcentaje(acumulado + porcentaje);
            resultado.Add(new ParetoConceptoDto
            {
                ConceptoCostoId = concepto.ConceptoCostoId,
                ConceptoCodigo = concepto.ConceptoCodigo,
                ConceptoNombre = concepto.ConceptoNombre,
                Etapa = etapa,
                Monto = concepto.Monto,
                Porcentaje = porcentaje,
                AcumuladoPorcentaje = acumulado,
            });
        }

        return resultado;
    }

    private static IReadOnlyList<VariacionConceptoDto> ConstruirVariaciones(
        IReadOnlyList<CostoConceptoRentabilidadRow> rows,
        decimal umbral)
    {
        return rows
            .GroupBy(r => new
            {
                r.ConceptoCostoId,
                r.ConceptoCodigo,
                r.ConceptoNombre,
            })
            .Select(g =>
            {
                var estimado = CosteoReglas.RedondearMoneda(g
                    .Where(r => r.TipoCosteo == TipoCosteo.Estimado)
                    .Sum(r => r.Monto));
                var real = CosteoReglas.RedondearMoneda(g
                    .Where(r => r.TipoCosteo == TipoCosteo.Real)
                    .Sum(r => r.Monto));
                var diferencia = CosteoReglas.RedondearMoneda(real - estimado);
                var variacion = estimado != 0m
                    ? CosteoReglas.RedondearPorcentaje(diferencia / estimado * 100m)
                    : (decimal?)null;

                return new VariacionConceptoDto
                {
                    ConceptoCostoId = g.Key.ConceptoCostoId,
                    ConceptoCodigo = g.Key.ConceptoCodigo,
                    ConceptoNombre = g.Key.ConceptoNombre,
                    Estimado = estimado,
                    Real = real,
                    Diferencia = diferencia,
                    VariacionPorcentaje = variacion,
                    SuperaUmbral = variacion.HasValue &&
                                   Math.Abs(variacion.Value) > umbral,
                };
            })
            .Where(v => v.Estimado != 0m || v.Real != 0m)
            .OrderByDescending(v => Math.Abs(v.Diferencia))
            .ToArray();
    }

    private static decimal CalcularMontoVigenteSku(
        IEnumerable<CostoConceptoRentabilidadRow> sku)
    {
        var filas = sku.ToArray();
        var real = CosteoReglas.RedondearMoneda(filas
            .Where(r => r.TipoCosteo == TipoCosteo.Real)
            .Sum(r => r.Monto));
        var estimado = CosteoReglas.RedondearMoneda(filas
            .Where(r => r.TipoCosteo == TipoCosteo.Estimado)
            .Sum(r => r.Monto));
        var ajuste = CosteoReglas.RedondearMoneda(filas
            .Where(r => r.TipoCosteo == TipoCosteo.Ajuste)
            .Sum(r => r.Monto));

        return CosteoReglas.RedondearMoneda(
            (filas.Any(r => r.TipoCosteo == TipoCosteo.Real) ? real : estimado) +
            ajuste);
    }

    private static decimal CalcularCostoVigente(
        IReadOnlyList<CostoConceptoRentabilidadRow> rows,
        EtapaCosto etapa,
        string? conceptoCodigo = null)
    {
        return CosteoReglas.RedondearMoneda(rows
            .Where(r => r.Etapa == etapa &&
                        (conceptoCodigo is null ||
                         string.Equals(
                             r.ConceptoCodigo,
                             conceptoCodigo,
                             StringComparison.Ordinal)))
            .GroupBy(r => new
            {
                r.ConceptoCostoId,
                r.PresentacionCafeId,
                r.TipoCafeId,
            })
            .Sum(CalcularMontoVigenteSku));
    }

    private static EstadoCosteoLote CalcularEstadoCosteo(
        IReadOnlyList<CostoConceptoRentabilidadRow> rows)
    {
        if (rows.Count == 0)
        {
            return EstadoCosteoLote.SinCosteo;
        }

        var grupos = rows
            .Where(r => !string.Equals(
                r.ConceptoCodigo,
                CodigoMateriaPrima,
                StringComparison.Ordinal))
            .GroupBy(r => new
            {
                r.ConceptoCostoId,
                r.PresentacionCafeId,
                r.TipoCafeId,
            })
            .Select(g => new
            {
                TieneEstimado = g.Any(r => r.TipoCosteo == TipoCosteo.Estimado),
                TieneReal = g.Any(r => r.TipoCosteo == TipoCosteo.Real),
                TieneAjuste = g.Any(r => r.TipoCosteo == TipoCosteo.Ajuste),
            })
            .ToArray();

        if (!grupos.Any(g => g.TieneReal))
        {
            return EstadoCosteoLote.Estimado;
        }

        var conEstimado = grupos.Where(g => g.TieneEstimado).ToArray();
        if (conEstimado.Length > 0 &&
            conEstimado.All(g => g.TieneReal || g.TieneAjuste))
        {
            return EstadoCosteoLote.Conciliado;
        }

        return EstadoCosteoLote.Real;
    }

    private static decimal CalcularUtilidadProyectada(
        decimal utilidadNeta,
        IReadOnlyList<RentabilidadPresentacionDto> presentaciones,
        bool esHistorico)
    {
        if (esHistorico)
        {
            return 0m;
        }

        var proyectada = utilidadNeta;
        foreach (var presentacion in presentaciones)
        {
            if (presentacion.Disponibles <= 0 || presentacion.PrecioPromedio <= 0m)
            {
                continue;
            }

            proyectada += CosteoReglas.RedondearMoneda(
                presentacion.Disponibles * presentacion.PrecioPromedio -
                presentacion.CostoInventario);
        }

        return CosteoReglas.RedondearMoneda(proyectada);
    }

    private static SimulacionEscenarioDto SumarEscenarios(
        IEnumerable<SimulacionEscenarioDto> escenarios)
    {
        var lista = escenarios.ToArray();
        var ingresos = CosteoReglas.RedondearMoneda(lista.Sum(e => e.Ingresos));
        var costo = CosteoReglas.RedondearMoneda(lista.Sum(e => e.CostoVendido));
        var comision = CosteoReglas.RedondearMoneda(lista.Sum(e => e.Comision));
        var gastos = CosteoReglas.RedondearMoneda(
            lista.Sum(e => e.GastosComercializacion));
        var bruta = CosteoReglas.RedondearMoneda(ingresos - costo);
        var neta = CosteoReglas.RedondearMoneda(bruta - comision - gastos);

        return new SimulacionEscenarioDto
        {
            Ingresos = ingresos,
            CostoVendido = costo,
            Comision = comision,
            GastosComercializacion = gastos,
            UtilidadBruta = bruta,
            UtilidadNeta = neta,
            MargenBruto = ingresos > 0m
                ? CosteoReglas.RedondearPorcentaje(bruta / ingresos * 100m)
                : null,
            MargenNeto = ingresos > 0m
                ? CosteoReglas.RedondearPorcentaje(neta / ingresos * 100m)
                : null,
        };
    }

    private static OperationResult<PeriodoRentabilidadDto> ParsePeriodo(
        string? periodo,
        DateTime? desde,
        DateTime? hasta)
    {
        if (desde.HasValue || hasta.HasValue)
        {
            return OperationResult<PeriodoRentabilidadDto>.Success(new PeriodoRentabilidadDto
            {
                Etiqueta = CrearEtiqueta(desde, hasta),
                Desde = desde?.Date,
                Hasta = hasta?.Date,
            });
        }

        var texto = (periodo ?? string.Empty).Trim();
        if (texto.Length == 0)
        {
            return OperationResult<PeriodoRentabilidadDto>.Success(new PeriodoRentabilidadDto
            {
                Etiqueta = "Histórico",
            });
        }

        if (texto.Length == 4 &&
            int.TryParse(texto, NumberStyles.None, CultureInfo.InvariantCulture, out var anio))
        {
            return OperationResult<PeriodoRentabilidadDto>.Success(new PeriodoRentabilidadDto
            {
                Etiqueta = texto,
                Desde = new DateTime(anio, 1, 1),
                Hasta = new DateTime(anio, 12, 31),
            });
        }

        if (texto.Length == 7 &&
            texto[4] == '-' &&
            int.TryParse(texto[..4], NumberStyles.None, CultureInfo.InvariantCulture, out var anioMes) &&
            int.TryParse(texto[5..], NumberStyles.None, CultureInfo.InvariantCulture, out var mes) &&
            mes is >= 1 and <= 12)
        {
            var inicio = new DateTime(anioMes, mes, 1);
            return OperationResult<PeriodoRentabilidadDto>.Success(new PeriodoRentabilidadDto
            {
                Etiqueta = texto,
                Desde = inicio,
                Hasta = inicio.AddMonths(1).AddDays(-1),
            });
        }

        var separador = texto.Contains("..", StringComparison.Ordinal)
            ? ".."
            : texto.Contains(':', StringComparison.Ordinal) ? ":" : null;
        if (separador is not null)
        {
            var partes = texto.Split(separador, 2, StringSplitOptions.TrimEntries);
            if (partes.Length == 2 &&
                TryParseFecha(partes[0], out var inicio) &&
                TryParseFecha(partes[1], out var fin) &&
                fin.Date >= inicio.Date)
            {
                return OperationResult<PeriodoRentabilidadDto>.Success(new PeriodoRentabilidadDto
                {
                    Etiqueta = CrearEtiqueta(inicio, fin),
                    Desde = inicio.Date,
                    Hasta = fin.Date,
                });
            }
        }
        else if (TryParseFecha(texto, out var dia))
        {
            return OperationResult<PeriodoRentabilidadDto>.Success(new PeriodoRentabilidadDto
            {
                Etiqueta = dia.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                Desde = dia.Date,
                Hasta = dia.Date,
            });
        }

        return OperationResult<PeriodoRentabilidadDto>.Validation(
            new Dictionary<string, string[]>
            {
                ["periodo"] =
                [
                    "El período debe ser un año (2026), un mes (2026-11), " +
                    "un día (2026-11-15) o un rango (2026-11-01..2026-11-30).",
                ],
            });
    }

    private static bool TryParseFecha(string texto, out DateTime fecha) =>
        DateTime.TryParseExact(
            texto.Trim(),
            ["yyyy-MM-dd", "dd/MM/yyyy", "yyyy/MM/dd"],
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out fecha);

    private static string CrearEtiqueta(DateTime? desde, DateTime? hasta)
    {
        if (desde.HasValue && hasta.HasValue)
        {
            return $"{desde.Value:yyyy-MM-dd} - {hasta.Value:yyyy-MM-dd}";
        }

        if (desde.HasValue)
        {
            return $"Desde {desde.Value:yyyy-MM-dd}";
        }

        return hasta.HasValue ? $"Hasta {hasta.Value:yyyy-MM-dd}" : "Histórico";
    }

    private sealed class AcumuladoVenta
    {
        public required int PresentacionCafeId { get; init; }
        public required string PresentacionCodigo { get; init; }
        public required string PresentacionNombre { get; init; }
        public required int TipoCafeId { get; init; }
        public required string TipoCafeCodigo { get; init; }
        public required string TipoCafeNombre { get; init; }
        public decimal Ingresos { get; set; }
        public decimal CostoVendido { get; set; }
        public decimal Comision { get; set; }
        public int Vendidas { get; set; }
        public int Lineas { get; set; }
        public int LineasConCosto { get; set; }
    }

    private sealed class LoteResumenCalculado
    {
        public required int LoteCafeId { get; init; }
        public required string CodigoLote { get; init; }
        public required DateTime FechaProduccion { get; init; }
        public required decimal Ingresos { get; init; }
        public required decimal CostoVendido { get; init; }
        public required decimal Comision { get; init; }
        public required decimal GastosComercializacion { get; init; }
        public required decimal UtilidadBruta { get; init; }
        public required decimal UtilidadNeta { get; init; }
        public required int UnidadesVendidas { get; init; }
        public decimal CostoProduccion { get; init; }
        public bool TieneCostosNoMateriaPrima { get; init; }
        public EstadoCosteoLote EstadoCosteo { get; init; } = EstadoCosteoLote.SinCosteo;
        public decimal? MargenNeto { get; init; }
    }

    private sealed class LoteSimulacionBase
    {
        public required int LoteCafeId { get; init; }
        public required string CodigoLote { get; init; }
        public required decimal Ingresos { get; init; }
        public required decimal CostoVendido { get; init; }
        public required decimal Comision { get; init; }
        public IReadOnlyDictionary<ModalidadComision, decimal> ComisionesPorModalidad { get; init; } =
            new Dictionary<ModalidadComision, decimal>();
    }
}
