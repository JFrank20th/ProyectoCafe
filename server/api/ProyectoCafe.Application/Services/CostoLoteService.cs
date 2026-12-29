using Microsoft.Extensions.Logging;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;

namespace ProyectoCafe.Application.Services;

/// <summary>
/// Las filas de gastos adicionales y los ajustes históricos pueden editarse o
/// eliminarse lógicamente (anularse) antes o después de la primera venta,
/// excepto la materia prima automática. No se crean ajustes manuales nuevos:
/// los cambios posteriores a la venta se reflejan en las líneas activas
/// mediante AjustesCostoVenta acumulativos sin modificar sus snapshots. La
/// materia prima se sincroniza desde los consumos del lote.
/// </summary>
public sealed class CostoLoteService(
    ICostoLoteRepository costos,
    ICatalogoCostoRepository catalogosCosto,
    CostoLoteCalculadora calculadora,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<CostoLoteService>? logger = null)
{
    public const string CodigoMateriaPrima = "MATERIA_PRIMA";
    public const string NombreMateriaPrima = "Materia prima";
    public const string ObservacionMateriaPrima =
        "Costo real de materia prima del consumo.";

    public static IReadOnlyList<string> ConceptosSugeridos { get; } =
    [
        "Trilla",
        "Tostión",
        "Transporte",
        "Bolsas",
        "Cajas",
        "Etiquetas",
        "Selección",
        "Maquila",
        "Mano de obra",
        "Energía / gas",
        "Mantenimiento",
        "Depreciación",
        "Catación / calidad",
        "Administrativos",
        "Otros gastos",
    ];

    private readonly ICostoLoteRepository _costos = costos;
    private readonly ICatalogoCostoRepository _catalogosCosto = catalogosCosto;
    private readonly CostoLoteCalculadora _calculadora = calculadora;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly TimeProvider _timeProvider = timeProvider;
    private readonly ILogger<CostoLoteService>? _logger = logger;

    /// <summary>
    /// Mantiene la firma histórica usada por el alta y la regularización de
    /// lotes. Sincroniza únicamente el costo consolidado de materia prima; no
    /// genera estimados automáticos.
    /// </summary>
    public Task<int> GenerarCostosInicialesAsync(
        int loteCafeId,
        CancellationToken ct) =>
        SincronizarMateriaPrimaAsync(loteCafeId, ct);

    public Task<bool> LoteTieneVentasAsync(
        int loteCafeId,
        CancellationToken ct) =>
        _costos.LoteTieneVentasAsync(loteCafeId, ct);

    public Task<ParametroCosteo?> GetParametrosCosteoAsync(CancellationToken ct) =>
        _catalogosCosto.GetParametrosAsync(ct);

    /// <summary>
    /// Sincroniza de forma idempotente el único costo activo de materia prima
    /// del lote con sus consumos actuales. Cada consumo queda trazado como un
    /// detalle del costo. No actúa sobre lotes históricos ni lotes con
    /// movimientos bloqueantes. Si el lote tiene ventas activas, los cambios se
    /// reflejan como ajustes acumulativos sin alterar sus snapshots.
    /// </summary>
    public Task<int> SincronizarMateriaPrimaAsync(
        int loteCafeId,
        CancellationToken ct) =>
        SincronizarMateriaPrimaAsync(loteCafeId, null, ct);

    public async Task<int> SincronizarMateriaPrimaAsync(
        int loteCafeId,
        int? usuarioId,
        CancellationToken ct) =>
        await _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                await _costos.LockLoteAsync(loteCafeId, token);

                var lote = await _costos.FindLoteAsync(loteCafeId, token);
                if (lote is null ||
                    lote.Estado is not (EstadoLoteCafe.Activo or EstadoLoteCafe.Agotado))
                {
                    return 0;
                }

                var parametros = await _catalogosCosto.GetParametrosAsync(token);
                if (parametros is null ||
                    lote.FechaProduccion < parametros.FechaInicioCosteo)
                {
                    return 0;
                }

                if (await _costos.TieneMovimientosBloqueantesAsync(
                        loteCafeId,
                        token))
                {
                    return 0;
                }

                var consumos = await _costos.ListConsumosLoteAsync(loteCafeId, token);
                if (consumos.Count == 0 &&
                    (lote.PesoMateriaPrimaKg is null or <= 0m))
                {
                    return 0;
                }

                _logger?.LogDebug(
                    "Sincronizando costo de materia prima del lote {LoteCafeId}.",
                    loteCafeId);

                return await SincronizarMateriaPrimaEnTransaccionAsync(
                    lote,
                    consumos,
                    usuarioId,
                    token);
            },
            ct);

    public async Task<OperationResult<CostosLoteDto>> ListarCostosAsync(
        int loteCafeId,
        CancellationToken ct)
    {
        var lote = await _costos.FindLoteAsync(loteCafeId, ct);
        if (lote is null)
        {
            return OperationResult<CostosLoteDto>.NotFound();
        }

        var rows = await _costos.ListByLoteAsync(loteCafeId, ct);
        var tieneVentas = await _costos.LoteTieneVentasAsync(loteCafeId, ct);

        return OperationResult<CostosLoteDto>.Success(new CostosLoteDto
        {
            LoteCafeId = lote.LoteCafeId,
            CodigoLote = lote.CodigoLote,
            FechaProduccion = lote.FechaProduccion,
            LoteTieneVentas = tieneVentas,
            TotalEstimado = CosteoReglas.RedondearMoneda(rows
                .Where(c => c.EstadoCosto == EstadoCosto.Activo &&
                            c.TipoCosteo == TipoCosteo.Estimado)
                .Sum(c => c.Monto)),
            TotalReal = CosteoReglas.RedondearMoneda(rows
                .Where(c => c.EstadoCosto == EstadoCosto.Activo &&
                            c.TipoCosteo == TipoCosteo.Real)
                .Sum(c => c.Monto)),
            TotalAjustes = CosteoReglas.RedondearMoneda(rows
                .Where(c => c.EstadoCosto == EstadoCosto.Activo &&
                            c.TipoCosteo == TipoCosteo.Ajuste)
                .Sum(c => c.Monto)),
            Costos = rows.Select(Map).ToArray(),
        });
    }

    /// <summary>
    /// Registra un gasto adicional real con concepto propio. Está permitido
    /// antes o después de la primera venta del lote: las filas históricas y los
    /// snapshots de venta no se modifican; el costeo vigente redistribuye el
    /// gasto entre todas las unidades producidas del lote.
    /// </summary>
    public Task<OperationResult<CostoLoteDto>> RegistrarCostoAsync(
        int loteCafeId,
        RegistrarCostoLoteRequest request,
        CancellationToken ct) =>
        RegistrarCostoAsync(loteCafeId, request, null, ct);

    public async Task<OperationResult<CostoLoteDto>> RegistrarCostoAsync(
        int loteCafeId,
        RegistrarCostoLoteRequest request,
        int? usuarioId,
        CancellationToken ct)
    {
        var now = BusinessTime.GetUtcNow(_timeProvider);
        var lote = await _costos.FindLoteAsync(loteCafeId, ct);
        if (lote is null)
        {
            return OperationResult<CostoLoteDto>.NotFound();
        }

        var errors = new Dictionary<string, string[]>();
        var concepto = ValidateConcepto(
            request.Concepto,
            nameof(RegistrarCostoLoteRequest.Concepto),
            errors);
        ValidateMontoGasto(
            request.Monto,
            nameof(RegistrarCostoLoteRequest.Monto),
            errors);
        var today = BusinessTime.GetToday(_timeProvider);
        var fechaCosto = today;
        ValidateFechaCosto(fechaCosto, lote, today, errors);

        if (errors.Count > 0)
        {
            return OperationResult<CostoLoteDto>.Validation(errors);
        }

        var costo = new CostoLote
        {
            LoteCafeId = loteCafeId,
            ClaseCostoLote = ClaseCostoLote.GastoAdicional,
            OrigenCosto = OrigenCosto.Manual,
            TipoCosteo = TipoCosteo.Real,
            ConceptoCostoId = null,
            PresentacionCafeId = null,
            TipoCafeId = null,
            Concepto = concepto,
            ConceptoCodigoAplicado = string.Empty,
            ConceptoNombreAplicado = concepto,
            EtapaAplicada = EtapaCosto.Produccion,
            CategoriaAplicada = CategoriaCosto.Otro,
            BaseCantidad = null,
            TarifaAplicada = null,
            PorcentajeDesperdicioAplicado = 0m,
            Monto = CosteoReglas.RedondearMoneda(request.Monto!.Value),
            FechaCosto = fechaCosto,
            EstadoCosto = EstadoCosto.Activo,
            UsuarioId = usuarioId,
            CreadoEn = now,
        };

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                await _costos.LockLoteAsync(loteCafeId, token);
                await _costos.AddAsync(costo, token);
                await _unitOfWork.SaveChangesAsync(token);
                await RegistrarAjustesCostoVentaAsync(
                    loteCafeId,
                    costo,
                    usuarioId,
                    now,
                    token);
                return OperationResult<CostoLoteDto>.Success(Map(costo));
            }, ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<CostoLoteDto>.Conflict();
        }
    }
    public Task<OperationResult<CostoLoteDto>> ActualizarCostoAsync(
        int loteCafeId,
        int costoLoteId,
        ActualizarCostoLoteRequest request,
        CancellationToken ct) =>
        ActualizarCostoAsync(loteCafeId, costoLoteId, request, null, ct);

    public async Task<OperationResult<CostoLoteDto>> ActualizarCostoAsync(
        int loteCafeId,
        int costoLoteId,
        ActualizarCostoLoteRequest request,
        int? usuarioId,
        CancellationToken ct)
    {
        var now = BusinessTime.GetUtcNow(_timeProvider);
        var lote = await _costos.FindLoteAsync(loteCafeId, ct);
        if (lote is null)
        {
            return OperationResult<CostoLoteDto>.NotFound();
        }

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                await _costos.LockLoteAsync(loteCafeId, token);

                var costo = await _costos.FindAsync(loteCafeId, costoLoteId, token);
                if (costo is null)
                {
                    return OperationResult<CostoLoteDto>.NotFound();
                }

                if (EsMateriaPrimaAutomatica(costo))
                {
                    return OperationResult<CostoLoteDto>.Validation(Error(
                        nameof(CostoLote.CostoLoteId),
                        "La materia prima automática no se edita. Se sincroniza desde los consumos del lote."));
                }

                if (costo.EstadoCosto != EstadoCosto.Activo)
                {
                    return OperationResult<CostoLoteDto>.Validation(Error(
                        nameof(CostoLote.CostoLoteId),
                        "El costo está anulado y no se puede editar."));
                }

                var errors = new Dictionary<string, string[]>();
                var concepto = ValidateConcepto(
                    request.Concepto,
                    nameof(ActualizarCostoLoteRequest.Concepto),
                    errors);
                if (EsAjuste(costo))
                {
                    ValidateMontoAjuste(
                        request.Monto,
                        nameof(ActualizarCostoLoteRequest.Monto),
                        errors);
                }
                else
                {
                    ValidateMontoGasto(
                        request.Monto,
                        nameof(ActualizarCostoLoteRequest.Monto),
                        errors);
                }
                var fechaCosto = costo.FechaCosto;
                ValidateFechaCosto(
                    fechaCosto,
                    lote,
                    BusinessTime.GetToday(_timeProvider),
                    errors);

                if (errors.Count > 0)
                {
                    return OperationResult<CostoLoteDto>.Validation(errors);
                }

                costo.Concepto = concepto;
                costo.ConceptoNombreAplicado = concepto;
                costo.Monto = CosteoReglas.RedondearMoneda(request.Monto!.Value);
                costo.UsuarioId = usuarioId;
                costo.ActualizadoEn = now;

                await _costos.UpdateAsync(costo, token);
                await _unitOfWork.SaveChangesAsync(token);
                await RegistrarAjustesCostoVentaAsync(
                    loteCafeId,
                    costo,
                    usuarioId,
                    now,
                    token,
                    "Costo actualizado");

                return OperationResult<CostoLoteDto>.Success(Map(costo));
            }, ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<CostoLoteDto>.Conflict();
        }
    }
    public Task<OperationResult> AnularCostoAsync(
        int loteCafeId,
        int costoLoteId,
        CancellationToken ct) =>
        AnularCostoAsync(loteCafeId, costoLoteId, null, ct);

    public async Task<OperationResult> AnularCostoAsync(
        int loteCafeId,
        int costoLoteId,
        int? usuarioId,
        CancellationToken ct)
    {
        var lote = await _costos.FindLoteAsync(loteCafeId, ct);
        if (lote is null)
        {
            return OperationResult.NotFound();
        }

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                await _costos.LockLoteAsync(loteCafeId, token);

                var costo = await _costos.FindAsync(loteCafeId, costoLoteId, token);
                if (costo is null)
                {
                    return OperationResult.NotFound();
                }

                if (EsMateriaPrimaAutomatica(costo))
                {
                    return OperationResult.Validation(Error(
                        nameof(CostoLote.CostoLoteId),
                        "La materia prima automática no se elimina. Se sincroniza desde los consumos del lote."));
                }

                if (costo.EstadoCosto == EstadoCosto.Anulado)
                {
                    return OperationResult.Success();
                }

                var now = BusinessTime.GetUtcNow(_timeProvider);
                costo.EstadoCosto = EstadoCosto.Anulado;
                costo.UsuarioId = usuarioId;
                costo.ActualizadoEn = now;

                await _costos.UpdateAsync(costo, token);
                await _unitOfWork.SaveChangesAsync(token);
                await RegistrarAjustesCostoVentaAsync(
                    loteCafeId,
                    costo,
                    usuarioId,
                    now,
                    token,
                    "Costo eliminado");

                return OperationResult.Success();
            }, ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult.Conflict();
        }
    }

    private async Task RegistrarAjustesCostoVentaAsync(
        int loteCafeId,
        CostoLote costoOrigen,
        int? usuarioId,
        DateTime now,
        CancellationToken ct,
        string prefijoObservacion = "Costo posterior")
    {
        var lineas = await _costos.ListLineasVentaActivasParaAjusteAsync(loteCafeId, ct);
        if (lineas.Count == 0)
        {
            return;
        }

        var costeoResultado = await _calculadora.CalcularCosteoAsync(loteCafeId, ct);
        if (!costeoResultado.IsSuccess || costeoResultado.Value is null)
        {
            throw new InvalidOperationException(
                $"No se pudo calcular el costeo del lote {loteCafeId} para generar ajustes de costo de venta.");
        }

        var presentaciones = costeoResultado.Value.Presentaciones
            .GroupBy(p => (p.PresentacionCafeId, TipoCafeId: p.TipoCafeId ?? 0))
            .ToDictionary(g => g.Key, g => g.First());
        var concepto = (costoOrigen.Concepto
            ?? costoOrigen.ConceptoNombreAplicado
            ?? string.Empty).Trim();
        var observacion = concepto.Length == 0
            ? "Ajuste por costo posterior"
            : $"{prefijoObservacion}: {concepto}";
        if (observacion.Length > 250)
        {
            observacion = observacion[..250];
        }

        var ajustes = new List<AjusteCostoVenta>();
        foreach (var linea in lineas)
        {
            if (!presentaciones.TryGetValue(
                    (linea.PresentacionCafeId, linea.TipoCafeId),
                    out var sku))
            {
                continue;
            }

            var costoUnitarioNuevo = sku.CostoUnitario ?? 0m;

            var costoNuevoTotal = CosteoReglas.RedondearMoneda(
                costoUnitarioNuevo * linea.CantidadPaquetes);
            var costoEfectivoAnterior = CosteoReglas.RedondearMoneda(
                (linea.CostoProduccionTotalAplicado ?? 0m) +
                linea.AjustesAcumulados);
            var montoAjuste = CosteoReglas.RedondearMoneda(
                costoNuevoTotal - costoEfectivoAnterior);
            if (montoAjuste == 0m)
            {
                continue;
            }

            var costoUnitarioAnterior = linea.CantidadPaquetes > 0
                ? CosteoReglas.RedondearCostoUnitario(
                    costoEfectivoAnterior / linea.CantidadPaquetes)
                : linea.CostoUnitarioProduccionAplicado ?? 0m;

            ajustes.Add(new AjusteCostoVenta
            {
                CostoLoteId = costoOrigen.CostoLoteId,
                VentaId = linea.VentaId,
                VentaDetalleId = linea.VentaDetalleId,
                CantidadPaquetes = linea.CantidadPaquetes,
                CostoUnitarioAnterior = costoUnitarioAnterior,
                CostoUnitarioNuevo = costoUnitarioNuevo,
                Monto = montoAjuste,
                FechaAjuste = now,
                UsuarioId = usuarioId,
                Observacion = observacion,
                CreadoEn = now,
            });
        }

        if (ajustes.Count == 0)
        {
            return;
        }

        await _costos.AddAjustesCostoVentaAsync(ajustes, ct);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Anula todos los costos activos del lote cuando este se elimina. No borra
    /// filas: conserva el ledger y su auditoría.
    /// </summary>
    public Task<int> AnularCostosLoteAsync(
        int loteCafeId,
        CancellationToken ct) =>
        AnularCostosLoteAsync(loteCafeId, null, ct);

    public async Task<int> AnularCostosLoteAsync(
        int loteCafeId,
        int? usuarioId,
        CancellationToken ct)
    {
        var rows = await _costos.ListActivosByLoteAsync(loteCafeId, ct);
        if (rows.Count == 0)
        {
            return 0;
        }

        var now = BusinessTime.GetUtcNow(_timeProvider);
        foreach (var row in rows)
        {
            row.EstadoCosto = EstadoCosto.Anulado;
            row.UsuarioId = usuarioId;
            row.ActualizadoEn = now;
            await _costos.UpdateAsync(row, ct);
        }

        await _unitOfWork.SaveChangesAsync(ct);
        return rows.Count;
    }

    private async Task<int> SincronizarMateriaPrimaEnTransaccionAsync(
        LoteCafeTerminado lote,
        IReadOnlyList<ConsumoLoteCostoRow> consumos,
        int? usuarioId,
        CancellationToken ct)
    {
        var now = BusinessTime.GetUtcNow(_timeProvider);
        var existentes = (await _costos.ListActivosMateriaPrimaByLoteAsync(
                lote.LoteCafeId,
                ct))
            .ToList();
        var principal = existentes.FirstOrDefault();
        var extras = existentes.Skip(1).ToList();

        if (consumos.Count == 0)
        {
            if (existentes.Count == 0)
            {
                return 0;
            }

            var detallesActivos = existentes
                .SelectMany(c => c.DetallesMateriaPrima)
                .ToArray();
            await _costos.RemoveDetallesMateriaPrimaAsync(detallesActivos, ct);

            foreach (var row in existentes)
            {
                row.EstadoCosto = EstadoCosto.Anulado;
                row.ActualizadoEn = now;
                await _costos.UpdateAsync(row, ct);
            }

            await _unitOfWork.SaveChangesAsync(ct);
            await RegistrarAjustesCostoVentaAsync(
                lote.LoteCafeId,
                existentes[0],
                usuarioId,
                now,
                ct);
            return 1;
        }

        var deseados = consumos.Select(CrearDetalleMateriaPrima).ToList();
        var kgTotal = CosteoReglas.RedondearKg(
            deseados.Sum(d => d.PesoConsumidoKg));
        var montoTotal = CosteoReglas.RedondearMoneda(
            deseados.Sum(d => d.Monto));
        var tarifaPromedio = kgTotal > 0m
            ? CosteoReglas.RedondearTarifa(montoTotal / kgTotal)
            : 0m;
        var fechaCosto = BusinessTime.ToBusinessDate(
            consumos.Max(c => c.FechaMovimiento));

        var filaCoincide = principal is not null &&
            CoincideFilaMateriaPrima(
                principal,
                kgTotal,
                tarifaPromedio,
                montoTotal,
                fechaCosto);
        var detallesCoinciden = principal is not null &&
            CoincidenDetallesMateriaPrima(
                principal.DetallesMateriaPrima,
                deseados);

        if (filaCoincide && detallesCoinciden && extras.Count == 0)
        {
            return 0;
        }

        if (extras.Count > 0)
        {
            var detallesExtras = extras
                .SelectMany(c => c.DetallesMateriaPrima)
                .ToArray();
            await _costos.RemoveDetallesMateriaPrimaAsync(detallesExtras, ct);

            foreach (var extra in extras)
            {
                extra.EstadoCosto = EstadoCosto.Anulado;
                extra.ActualizadoEn = now;
                await _costos.UpdateAsync(extra, ct);
            }
        }

        if (principal is null)
        {
            principal = new CostoLote
            {
                LoteCafeId = lote.LoteCafeId,
                CreadoEn = now,
            };
            AplicarCamposMateriaPrima(
                principal,
                kgTotal,
                tarifaPromedio,
                montoTotal,
                fechaCosto,
                now);
            await _costos.AddAsync(principal, ct);
        }
        else
        {
            // Al reconstruir la cabecera (cambio de fila o limpieza de filas
            // duplicadas legadas) se regeneran siempre los detalles para no
            // reinsertar movimientos que ya tenían detalle y violar su índice único.
            if (principal.DetallesMateriaPrima.Count > 0)
            {
                await _costos.RemoveDetallesMateriaPrimaAsync(
                    principal.DetallesMateriaPrima.ToArray(),
                    ct);
            }

            AplicarCamposMateriaPrima(
                principal,
                kgTotal,
                tarifaPromedio,
                montoTotal,
                fechaCosto,
                now);
            await _costos.UpdateAsync(principal, ct);
        }

        // Primero se confirman bajas y el alta/actualización de la cabecera para
        // liberar los movimientos únicos antes de insertar los nuevos detalles.
        await _unitOfWork.SaveChangesAsync(ct);

        foreach (var detalle in deseados)
        {
            detalle.CostoLoteId = principal.CostoLoteId;
            await _costos.AddDetalleMateriaPrimaAsync(detalle, ct);
        }

        await _unitOfWork.SaveChangesAsync(ct);
        await RegistrarAjustesCostoVentaAsync(
            lote.LoteCafeId,
            principal,
            usuarioId,
            now,
            ct);
        return 1;
    }

    private static CostoLoteMateriaPrimaDetalle CrearDetalleMateriaPrima(
        ConsumoLoteCostoRow consumo)
    {
        var costoKg = CosteoReglas.CalcularCostoKgCompra(
            consumo.TotalPagar,
            consumo.PesoInicialKg,
            consumo.PesoFinalKg,
            consumo.SecadoCompleto);
        var pesoConsumidoKg = CosteoReglas.RedondearKg(consumo.PesoConsumidoKg);
        var monto = CosteoReglas.RedondearMoneda(pesoConsumidoKg * costoKg);

        return new CostoLoteMateriaPrimaDetalle
        {
            MovimientoInventarioCompraCafeId = consumo.MovimientoInventarioCompraCafeId,
            CompraCafeId = consumo.CompraCafeId,
            PesoConsumidoKg = pesoConsumidoKg,
            CostoKg = costoKg,
            Monto = monto,
            NumeroCompra = consumo.NumeroCompra,
            FechaCompra = consumo.FechaCompra,
            PesoInicialKg = consumo.PesoInicialKg,
            PesoFinalKg = consumo.PesoFinalKg,
            TotalPagar = consumo.TotalPagar,
            SecadoCompleto = consumo.SecadoCompleto,
        };
    }

    private static void AplicarCamposMateriaPrima(
        CostoLote costo,
        decimal kgTotal,
        decimal tarifaPromedio,
        decimal montoTotal,
        DateOnly fechaCosto,
        DateTime now)
    {
        costo.ClaseCostoLote = ClaseCostoLote.MateriaPrima;
        costo.Concepto = NombreMateriaPrima;
        costo.ConceptoCostoId = null;
        costo.PresentacionCafeId = null;
        costo.TipoCafeId = null;
        costo.EtapaAplicada = EtapaCosto.Produccion;
        costo.CategoriaAplicada = CategoriaCosto.MateriaPrima;
        costo.ConceptoCodigoAplicado = CodigoMateriaPrima;
        costo.ConceptoNombreAplicado = NombreMateriaPrima;
        costo.TipoCosteo = TipoCosteo.Real;
        costo.OrigenCosto = OrigenCosto.MateriaPrimaAutomatica;
        costo.MovimientoInventarioCompraCafeId = null;
        costo.BaseCantidad = kgTotal;
        costo.TarifaAplicada = tarifaPromedio;
        costo.PorcentajeDesperdicioAplicado = 0m;
        costo.Monto = montoTotal;
        costo.FechaCosto = fechaCosto;
        costo.EstadoCosto = EstadoCosto.Activo;
        costo.Observacion = ObservacionMateriaPrima;
        costo.ActualizadoEn = now;
    }

    private static bool CoincideFilaMateriaPrima(
        CostoLote costo,
        decimal kgTotal,
        decimal tarifaPromedio,
        decimal montoTotal,
        DateOnly fechaCosto) =>
        costo.ClaseCostoLote == ClaseCostoLote.MateriaPrima &&
        costo.OrigenCosto == OrigenCosto.MateriaPrimaAutomatica &&
        costo.TipoCosteo == TipoCosteo.Real &&
        costo.ConceptoCostoId is null &&
        string.Equals(
            costo.ConceptoCodigoAplicado,
            CodigoMateriaPrima,
            StringComparison.Ordinal) &&
        string.Equals(
            costo.ConceptoNombreAplicado,
            NombreMateriaPrima,
            StringComparison.Ordinal) &&
        string.Equals(costo.Concepto, NombreMateriaPrima, StringComparison.Ordinal) &&
        costo.PresentacionCafeId is null &&
        costo.TipoCafeId is null &&
        costo.EtapaAplicada == EtapaCosto.Produccion &&
        costo.CategoriaAplicada == CategoriaCosto.MateriaPrima &&
        costo.MovimientoInventarioCompraCafeId is null &&
        costo.BaseCantidad == kgTotal &&
        costo.TarifaAplicada == tarifaPromedio &&
        costo.Monto == montoTotal &&
        costo.FechaCosto == fechaCosto &&
        costo.EstadoCosto == EstadoCosto.Activo &&
        costo.PorcentajeDesperdicioAplicado == 0m &&
        string.Equals(
            costo.Observacion,
            ObservacionMateriaPrima,
            StringComparison.Ordinal);

    private static bool CoincidenDetallesMateriaPrima(
        IEnumerable<CostoLoteMateriaPrimaDetalle> existentes,
        IReadOnlyCollection<CostoLoteMateriaPrimaDetalle> deseados)
    {
        var actuales = existentes.ToArray();
        if (actuales.Length != deseados.Count)
        {
            return false;
        }

        var porMovimiento = actuales
            .GroupBy(d => d.MovimientoInventarioCompraCafeId)
            .ToDictionary(g => g.Key, g => g.ToArray());

        foreach (var deseado in deseados)
        {
            if (!porMovimiento.TryGetValue(
                    deseado.MovimientoInventarioCompraCafeId,
                    out var actual) ||
                actual.Length != 1 ||
                !CoincideDetalle(actual[0], deseado))
            {
                return false;
            }
        }

        return true;
    }

    private static bool CoincideDetalle(
        CostoLoteMateriaPrimaDetalle actual,
        CostoLoteMateriaPrimaDetalle deseado) =>
        actual.CompraCafeId == deseado.CompraCafeId &&
        actual.PesoConsumidoKg == deseado.PesoConsumidoKg &&
        actual.CostoKg == deseado.CostoKg &&
        actual.Monto == deseado.Monto &&
        actual.NumeroCompra == deseado.NumeroCompra &&
        actual.FechaCompra == deseado.FechaCompra &&
        actual.PesoInicialKg == deseado.PesoInicialKg &&
        actual.PesoFinalKg == deseado.PesoFinalKg &&
        actual.TotalPagar == deseado.TotalPagar &&
        actual.SecadoCompleto == deseado.SecadoCompleto;

    private static void ValidateFechaCosto(
        DateOnly fechaCosto,
        LoteCafeTerminado lote,
        DateOnly today,
        Dictionary<string, string[]> errors)
    {
        if (fechaCosto > today)
        {
            AddError(
                errors,
                nameof(CostoLote.FechaCosto),
                "La fecha del costo no puede ser futura.");
        }

        if (fechaCosto < lote.FechaProduccion)
        {
            AddError(
                errors,
                nameof(CostoLote.FechaCosto),
                "La fecha del costo no puede ser anterior a la fecha de producción del lote.");
        }
    }

    private static string ValidateConcepto(
        string? concepto,
        string key,
        Dictionary<string, string[]> errors)
    {
        var normalized = (concepto ?? string.Empty).Trim();
        if (normalized.Length == 0)
        {
            AddError(errors, key, "El concepto es obligatorio.");
        }
        else if (normalized.Length > 150)
        {
            AddError(errors, key, "El concepto no puede exceder 150 caracteres.");
        }

        return normalized;
    }

    private static void ValidateMontoGasto(
        decimal? monto,
        string key,
        Dictionary<string, string[]> errors)
    {
        if (monto is null)
        {
            AddError(errors, key, "El monto es requerido.");
        }
        else if (monto.Value <= 0m)
        {
            AddError(errors, key, "El monto debe ser mayor que cero.");
        }
        else if (CosteoReglas.RedondearMoneda(monto.Value) != monto.Value)
        {
            AddError(errors, key, "El monto no puede tener más de 2 decimales.");
        }
    }

    private static void ValidateMontoAjuste(
        decimal? monto,
        string key,
        Dictionary<string, string[]> errors)
    {
        if (monto is null)
        {
            AddError(errors, key, "El monto del ajuste es requerido.");
        }
        else
        {
            var redondeado = CosteoReglas.RedondearMoneda(monto.Value);
            if (redondeado == 0m)
            {
                AddError(errors, key, "El monto del ajuste no puede ser cero.");
            }
            else if (redondeado != monto.Value)
            {
                AddError(errors, key, "El monto del ajuste no puede tener más de 2 decimales.");
            }
        }
    }

    private static bool EsMateriaPrimaAutomatica(CostoLote costo) =>
        costo.OrigenCosto == OrigenCosto.MateriaPrimaAutomatica ||
        costo.ClaseCostoLote == ClaseCostoLote.MateriaPrima;

    private static bool EsAjuste(CostoLote costo) =>
        costo.TipoCosteo == TipoCosteo.Ajuste ||
        costo.ClaseCostoLote == ClaseCostoLote.Ajuste;

    private static CostoLoteDto Map(CostoLote costo) =>
        new()
        {
            CostoLoteId = costo.CostoLoteId,
            LoteCafeId = costo.LoteCafeId,
            ClaseCostoLote = costo.ClaseCostoLote,
            Concepto = costo.Concepto ?? costo.ConceptoNombreAplicado,
            ConceptoCostoId = costo.ConceptoCostoId,
            ConceptoCodigoAplicado = costo.ConceptoCodigoAplicado,
            ConceptoNombreAplicado = costo.ConceptoNombreAplicado,
            PresentacionCafeId = costo.PresentacionCafeId,
            PresentacionCodigo = costo.PresentacionCafe?.Codigo,
            PresentacionNombre = costo.PresentacionCafe?.Nombre,
            TipoCafeId = costo.TipoCafeId,
            TipoCafeCodigo = costo.TipoCafe?.Codigo,
            TipoCafeNombre = costo.TipoCafe?.Nombre,
            EtapaAplicada = costo.EtapaAplicada,
            CategoriaAplicada = costo.CategoriaAplicada,
            TipoCosteo = costo.TipoCosteo,
            OrigenCosto = costo.OrigenCosto,
            MovimientoInventarioCompraCafeId =
                costo.MovimientoInventarioCompraCafeId,
            CostoRelacionadoId = costo.CostoRelacionadoId,
            BaseCantidad = costo.BaseCantidad,
            TarifaAplicada = costo.TarifaAplicada,
            PorcentajeDesperdicioAplicado = costo.PorcentajeDesperdicioAplicado,
            Monto = costo.Monto,
            FechaCosto = costo.FechaCosto,
            EstadoCosto = costo.EstadoCosto,
            ProveedorNombre = costo.ProveedorNombre,
            ReferenciaDocumento = costo.ReferenciaDocumento,
            Observacion = costo.Observacion,
            UsuarioId = costo.UsuarioId,
            CreadoEn = costo.CreadoEn,
            ActualizadoEn = costo.ActualizadoEn,
        };

    private static Dictionary<string, string[]> Error(string key, string message) =>
        new() { [key] = [message] };

    private static void AddError(
        Dictionary<string, string[]> errors,
        string key,
        string message)
    {
        if (errors.TryGetValue(key, out var current))
        {
            errors[key] = [.. current, message];
            return;
        }

        errors[key] = [message];
    }
}
