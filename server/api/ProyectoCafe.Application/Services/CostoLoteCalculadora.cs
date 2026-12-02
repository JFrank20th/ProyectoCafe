using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;

namespace ProyectoCafe.Application.Services;

/// <summary>
/// Calcula la hoja de costeo de un lote a partir del ledger de costos y de la
/// producción neta por SKU. No calcula ventas ni comisiones: los costos de
/// comercialización se informan aparte y no contaminan el costo del producto.
/// </summary>
public sealed class CostoLoteCalculadora(
    ICostoLoteRepository costos,
    ICatalogoCostoRepository catalogosCosto)
{
    private const string CodigoMateriaPrima = "MATERIA_PRIMA";

    private readonly ICostoLoteRepository _costos = costos;
    private readonly ICatalogoCostoRepository _catalogosCosto = catalogosCosto;

    public async Task<OperationResult<CosteoLoteDto>> CalcularCosteoAsync(
        int loteCafeId,
        CancellationToken ct)
    {
        var lote = await _costos.FindLoteAsync(loteCafeId, ct);
        if (lote is null)
        {
            return OperationResult<CosteoLoteDto>.NotFound();
        }

        var costosActivos = await _costos.ListActivosByLoteAsync(loteCafeId, ct);
        // Los estimados automáticos de empaque/etiqueta se crean por
        // presentación (sin tipo). Si el usuario registra el real del mismo
        // concepto/presentación con un tipo concreto, el real reemplaza al
        // estimado: sumar ambos duplicaría el costo.
        var realesDirectos = costosActivos
            .Where(c => c.TipoCosteo == TipoCosteo.Real &&
                        c.PresentacionCafeId.HasValue)
            .Select(c => (c.ConceptoCostoId, PresentacionCafeId: c.PresentacionCafeId!.Value))
            .ToHashSet();
        var costosParaCalculo = costosActivos
            .Where(c => c.TipoCosteo != TipoCosteo.Estimado ||
                        !c.PresentacionCafeId.HasValue ||
                        !realesDirectos.Contains(
                            (c.ConceptoCostoId, c.PresentacionCafeId.Value)))
            .ToArray();
        var produccion = await _costos.ListProduccionNetaCostoAsync(loteCafeId, ct);
        var existencias = await _costos.ListExistenciasActualesCostoAsync(loteCafeId, ct);
        var parametros = await _catalogosCosto.GetParametrosAsync(ct);

        var advertencias = new List<string>();
        var skus = new Dictionary<(int PresentacionCafeId, int TipoCafeId), SkuAcumulado>();

        SkuAcumulado ObtenerSku(
            int presentacionCafeId,
            int tipoCafeId,
            string? presentacionCodigo,
            string? presentacionNombre,
            string? tipoCafeCodigo,
            string? tipoCafeNombre)
        {
            var key = (presentacionCafeId, tipoCafeId);
            if (!skus.TryGetValue(key, out var sku))
            {
                sku = new SkuAcumulado
                {
                    PresentacionCafeId = presentacionCafeId,
                    PresentacionCodigo = presentacionCodigo ?? string.Empty,
                    PresentacionNombre = presentacionNombre ?? string.Empty,
                    TipoCafeId = tipoCafeId,
                    TipoCafeCodigo = tipoCafeCodigo ?? string.Empty,
                    TipoCafeNombre = tipoCafeNombre ?? string.Empty,
                };
                skus[key] = sku;
            }
            else
            {
                if (string.IsNullOrEmpty(sku.PresentacionCodigo))
                {
                    sku.PresentacionCodigo = presentacionCodigo ?? string.Empty;
                }

                if (string.IsNullOrEmpty(sku.PresentacionNombre))
                {
                    sku.PresentacionNombre = presentacionNombre ?? string.Empty;
                }

                if (string.IsNullOrEmpty(sku.TipoCafeCodigo))
                {
                    sku.TipoCafeCodigo = tipoCafeCodigo ?? string.Empty;
                }

                if (string.IsNullOrEmpty(sku.TipoCafeNombre))
                {
                    sku.TipoCafeNombre = tipoCafeNombre ?? string.Empty;
                }
            }

            return sku;
        }

        foreach (var row in produccion)
        {
            var sku = ObtenerSku(
                row.PresentacionCafeId,
                row.TipoCafeId,
                row.PresentacionCodigo,
                row.PresentacionNombre,
                row.TipoCafeCodigo,
                row.TipoCafeNombre);

            sku.Producidas = row.CantidadPaquetes;
            sku.KgProducidos = row.PesoNetoKg;
        }

        foreach (var row in existencias)
        {
            var sku = ObtenerSku(
                row.PresentacionCafeId,
                row.TipoCafeId,
                row.PresentacionCodigo,
                row.PresentacionNombre,
                row.TipoCafeCodigo,
                row.TipoCafeNombre);

            sku.Disponibles = row.CantidadPaquetes;
        }

        // Un costo directo puede apuntar a un SKU que no produjo; se conserva
        // para mostrarlo con costo asignado y costo unitario no calculable.
        foreach (var costo in costosActivos.Where(c =>
                     c.PresentacionCafeId.HasValue && c.TipoCafeId.HasValue))
        {
            ObtenerSku(
                costo.PresentacionCafeId!.Value,
                costo.TipoCafeId!.Value,
                costo.PresentacionCafe?.Codigo,
                costo.PresentacionCafe?.Nombre,
                costo.TipoCafe?.Codigo,
                costo.TipoCafe?.Nombre);
        }

        var grupos = costosParaCalculo
            .GroupBy(c => new { c.ConceptoCostoId, c.PresentacionCafeId, c.TipoCafeId })
            .Select(g =>
            {
                var first = g.First();
                var tieneEstimado = g.Any(c => c.TipoCosteo == TipoCosteo.Estimado);
                var tieneReal = g.Any(c => c.TipoCosteo == TipoCosteo.Real);
                var tieneAjuste = g.Any(c => c.TipoCosteo == TipoCosteo.Ajuste);
                var estimado = CosteoReglas.RedondearMoneda(g
                    .Where(c => c.TipoCosteo == TipoCosteo.Estimado)
                    .Sum(c => c.Monto));
                var real = CosteoReglas.RedondearMoneda(g
                    .Where(c => c.TipoCosteo == TipoCosteo.Real)
                    .Sum(c => c.Monto));
                var ajuste = CosteoReglas.RedondearMoneda(g
                    .Where(c => c.TipoCosteo == TipoCosteo.Ajuste)
                    .Sum(c => c.Monto));
                var bases = g
                    .Where(c => c.BaseCantidad.HasValue)
                    .Select(c => c.BaseCantidad!.Value)
                    .ToArray();

                return new GrupoCosto
                {
                    ConceptoCostoId = first.ConceptoCostoId,
                    ConceptoCodigo = first.ConceptoCodigoAplicado,
                    ConceptoNombre = first.ConceptoNombreAplicado,
                    Etapa = first.EtapaAplicada,
                    Categoria = first.CategoriaAplicada,
                    MetodoDistribucion = first.ConceptoCosto?.MetodoDistribucion
                        ?? MetodoDistribucionCosto.NoDistribuir,
                    PresentacionCafeId = first.PresentacionCafeId,
                    PresentacionCodigo = first.PresentacionCafe?.Codigo,
                    TipoCafeId = first.TipoCafeId,
                    TipoCafeCodigo = first.TipoCafe?.Codigo,
                    BaseCantidad = bases.Length > 0 ? bases.Sum() : null,
                    TarifaAplicada = g
                        .Select(c => c.TarifaAplicada)
                        .LastOrDefault(t => t.HasValue),
                    TieneEstimado = tieneEstimado,
                    TieneReal = tieneReal,
                    TieneAjuste = tieneAjuste,
                    Estimado = estimado,
                    Real = real,
                    Ajuste = ajuste,
                    Vigente = CosteoReglas.RedondearMoneda(
                        (tieneReal ? real : estimado) + ajuste),
                };
            })
            .OrderBy(g => g.Etapa)
            .ThenBy(g => g.ConceptoCodigo)
            .ThenBy(g => g.PresentacionCodigo)
            .ThenBy(g => g.TipoCafeCodigo)
            .ToArray();

        var conceptos = new List<CostoConceptoCalculadoDto>(grupos.Length);
        var costoNoDistribuido = 0m;

        void RegistrarAsignacion(
            SkuAcumulado sku,
            GrupoCosto grupo,
            decimal monto,
            bool directo)
        {
            if (directo)
            {
                sku.CostoDirecto += monto;
            }
            else
            {
                sku.CostoCompartido += monto;
            }

            if (string.Equals(
                    grupo.ConceptoCodigo,
                    CodigoMateriaPrima,
                    StringComparison.Ordinal))
            {
                sku.CostoMateriaPrima += monto;
            }

            // El vigente prefiere el real; solo si no hay real usa el estimado.
            if (grupo.TieneReal || (!grupo.TieneEstimado && grupo.TieneAjuste))
            {
                sku.TieneCostoReal = true;
            }
            else if (grupo.TieneEstimado)
            {
                sku.TieneCostoEstimado = true;
            }
        }

        foreach (var grupo in grupos)
        {
            var distribuido = grupo.Etapa != EtapaCosto.Produccion ||
                              grupo.Vigente == 0m;
            string? advertencia = null;

            if (grupo.Etapa == EtapaCosto.Produccion && grupo.Vigente != 0m)
            {
                if (grupo.PresentacionCafeId is { } presentacionCafeId)
                {
                    if (grupo.TipoCafeId is { } tipoCafeId)
                    {
                        var sku = ObtenerSku(
                            presentacionCafeId,
                            tipoCafeId,
                            grupo.PresentacionCodigo,
                            null,
                            grupo.TipoCafeCodigo,
                            null);
                        RegistrarAsignacion(sku, grupo, grupo.Vigente, directo: true);
                        distribuido = true;
                    }
                    else
                    {
                        var bases = skus.Values
                            .Where(s => s.PresentacionCafeId == presentacionCafeId)
                            .OrderBy(s => s.TipoCafeCodigo)
                            .Select(s => new BaseDistribucionCosto(
                                new SkuCosteo(s.PresentacionCafeId, s.TipoCafeId),
                                s.KgProducidos))
                            .ToArray();

                        var resultado = CosteoReglas.DistribuirCosto(
                            grupo.Vigente,
                            bases,
                            MetodoDistribucionCosto.PorKgNeto);

                        if (resultado.EsExitoso)
                        {
                            foreach (var asignacion in resultado.Asignaciones)
                            {
                                RegistrarAsignacion(
                                    skus[(asignacion.Sku.PresentacionCafeId,
                                            asignacion.Sku.TipoCafeId)],
                                    grupo,
                                    asignacion.Monto,
                                    directo: true);
                            }

                            distribuido = true;
                        }
                        else
                        {
                            advertencia = $"No se pudo repartir el costo directo " +
                                          $"'{grupo.ConceptoCodigo}' entre los tipos de la " +
                                          $"presentación: {resultado.MensajeError}";
                        }
                    }
                }
                else if (grupo.MetodoDistribucion is
                         MetodoDistribucionCosto.NoDistribuir)
                {
                    advertencia = $"El costo '{grupo.ConceptoCodigo}' está marcado " +
                                  "como NoDistribuir; queda a nivel de lote y se excluye " +
                                  "del costo unitario.";
                }
                else if (grupo.MetodoDistribucion is
                         MetodoDistribucionCosto.PorValorVenta)
                {
                    advertencia = $"El costo '{grupo.ConceptoCodigo}' se distribuye por " +
                                  "valor de venta y se completará en la fase de ventas; " +
                                  "por ahora queda como no distribuido.";
                }
                else if (grupo.MetodoDistribucion is
                         MetodoDistribucionCosto.DirectoPresentacion)
                {
                    advertencia = $"El costo '{grupo.ConceptoCodigo}' requiere una " +
                                  "presentación para distribuirse; queda como no distribuido.";
                }
                else
                {
                    var candidatos = skus.Values
                        .Where(s => s.Producidas > 0 || s.KgProducidos > 0m)
                        .OrderBy(s => s.PresentacionCodigo)
                        .ThenBy(s => s.TipoCafeCodigo)
                        .ToArray();

                    var bases = candidatos
                        .Select(s => new BaseDistribucionCosto(
                            new SkuCosteo(s.PresentacionCafeId, s.TipoCafeId),
                            grupo.MetodoDistribucion switch
                            {
                                MetodoDistribucionCosto.PorUnidades => s.Producidas,
                                MetodoDistribucionCosto.PartesIguales => 1m,
                                _ => s.KgProducidos,
                            }))
                        .ToArray();

                    var resultado = CosteoReglas.DistribuirCosto(
                        grupo.Vigente,
                        bases,
                        grupo.MetodoDistribucion);

                    if (resultado.EsExitoso)
                    {
                        foreach (var asignacion in resultado.Asignaciones)
                        {
                            RegistrarAsignacion(
                                skus[(asignacion.Sku.PresentacionCafeId,
                                        asignacion.Sku.TipoCafeId)],
                                grupo,
                                asignacion.Monto,
                                directo: false);
                        }

                        distribuido = true;
                    }
                    else
                    {
                        advertencia = $"No se pudo distribuir el costo " +
                                      $"'{grupo.ConceptoCodigo}': {resultado.MensajeError}";
                    }
                }

                if (!distribuido)
                {
                    costoNoDistribuido += grupo.Vigente;
                }
            }
            else if (grupo.Etapa == EtapaCosto.Comercializacion &&
                     grupo.Vigente != 0m &&
                     grupo.MetodoDistribucion is MetodoDistribucionCosto.PorValorVenta)
            {
                advertencia = $"El costo de comercialización '{grupo.ConceptoCodigo}' " +
                              "se distribuirá por valor de venta en la fase de ventas.";
            }

            if (!string.IsNullOrWhiteSpace(advertencia))
            {
                advertencias.Add(advertencia);
            }

            var diferencia = CosteoReglas.RedondearMoneda(
                grupo.Vigente - grupo.Estimado);

            conceptos.Add(new CostoConceptoCalculadoDto
            {
                ConceptoCostoId = grupo.ConceptoCostoId,
                ConceptoCodigo = grupo.ConceptoCodigo,
                ConceptoNombre = grupo.ConceptoNombre,
                Etapa = grupo.Etapa,
                Categoria = grupo.Categoria,
                MetodoDistribucion = grupo.MetodoDistribucion,
                PresentacionCafeId = grupo.PresentacionCafeId,
                PresentacionCodigo = grupo.PresentacionCodigo,
                TipoCafeId = grupo.TipoCafeId,
                TipoCafeCodigo = grupo.TipoCafeCodigo,
                BaseCantidad = grupo.BaseCantidad.HasValue
                    ? CosteoReglas.RedondearKg(grupo.BaseCantidad.Value)
                    : null,
                TarifaAplicada = grupo.TarifaAplicada,
                Estimado = grupo.Estimado,
                Real = grupo.Real,
                Ajuste = grupo.Ajuste,
                Vigente = grupo.Vigente,
                Diferencia = diferencia,
                VariacionPorcentaje = grupo.Estimado == 0m
                    ? null
                    : CosteoReglas.RedondearPorcentaje(
                        diferencia / grupo.Estimado * 100m),
                EsDirecto = grupo.PresentacionCafeId.HasValue,
                Distribuido = distribuido,
                Advertencia = advertencia,
            });
        }

        var presentaciones = skus.Values
            .Where(s => s.Producidas != 0 ||
                        s.Disponibles != 0 ||
                        s.KgProducidos != 0m ||
                        s.CostoDirecto != 0m ||
                        s.CostoCompartido != 0m)
            .OrderBy(s => s.PresentacionCodigo)
            .ThenBy(s => s.TipoCafeCodigo)
            .Select(s =>
            {
                var costoTotalSku = CosteoReglas.RedondearMoneda(
                    s.CostoDirecto + s.CostoCompartido);
                var costoUnitario = s.Producidas > 0 && costoTotalSku != 0m
                    ? CosteoReglas.RedondearCostoUnitario(
                        costoTotalSku / s.Producidas)
                    : (decimal?)null;
                var costoUnitarioMateriaPrima = s.Producidas > 0
                    ? CosteoReglas.RedondearCostoUnitario(
                        s.CostoMateriaPrima / s.Producidas)
                    : (decimal?)null;
                var costoInventario = costoUnitario.HasValue
                    ? CosteoReglas.RedondearMoneda(
                        CosteoReglas.RedondearMoneda(costoUnitario.Value) *
                        s.Disponibles)
                    : 0m;

                return new CostoPresentacionDto
                {
                    PresentacionCafeId = s.PresentacionCafeId,
                    PresentacionCodigo = s.PresentacionCodigo,
                    PresentacionNombre = s.PresentacionNombre,
                    TipoCafeId = s.TipoCafeId,
                    TipoCafeCodigo = s.TipoCafeCodigo,
                    TipoCafeNombre = s.TipoCafeNombre,
                    Producidas = s.Producidas,
                    Vendidas = Math.Max(0, s.Producidas - s.Disponibles),
                    Disponibles = s.Disponibles,
                    KgProducidos = CosteoReglas.RedondearKg(s.KgProducidos),
                    CostoDirecto = CosteoReglas.RedondearMoneda(s.CostoDirecto),
                    CostoCompartido = CosteoReglas.RedondearMoneda(s.CostoCompartido),
                    CostoTotal = costoTotalSku,
                    CostoMateriaPrima = CosteoReglas.RedondearMoneda(
                        s.CostoMateriaPrima),
                    CostoUnitario = costoUnitario,
                    CostoUnitarioMateriaPrima = costoUnitarioMateriaPrima,
                    TipoCosteoAplicado = s.TieneCostoReal && s.TieneCostoEstimado
                        ? TipoCosteoAplicado.Mixto
                        : s.TieneCostoReal
                            ? TipoCosteoAplicado.Real
                            : s.TieneCostoEstimado
                                ? TipoCosteoAplicado.Estimado
                                : TipoCosteoAplicado.SinCosto,
                    CostoInventario = costoInventario,
                    TieneProduccion = s.Producidas > 0,
                };
            })
            .ToArray();

        var gruposProduccion = grupos
            .Where(g => g.Etapa == EtapaCosto.Produccion)
            .ToArray();
        var costoTotal = CosteoReglas.RedondearMoneda(
            gruposProduccion.Sum(g => g.Vigente));
        // La base estimada usa el estimado donde existe y, cuando el concepto no
        // tiene estimado (por ejemplo la materia prima real), usa el vigente para
        // comparar real contra real sin inventar un estimado de materia prima.
        var costoTotalEstimado = CosteoReglas.RedondearMoneda(
            gruposProduccion.Sum(g => g.TieneEstimado ? g.Estimado : g.Vigente));
        var costoTotalReal = costoTotal;
        var diferenciaTotal = CosteoReglas.RedondearMoneda(
            costoTotalReal - costoTotalEstimado);
        var costoComercializacion = CosteoReglas.RedondearMoneda(grupos
            .Where(g => g.Etapa == EtapaCosto.Comercializacion)
            .Sum(g => g.Vigente));
        var costoMateriaPrima = CosteoReglas.RedondearMoneda(gruposProduccion
            .Where(g => string.Equals(
                g.ConceptoCodigo,
                CodigoMateriaPrima,
                StringComparison.Ordinal))
            .Sum(g => g.Vigente));

        var kgMateriaPrima = lote.PesoMateriaPrimaKg is > 0m
            ? CosteoReglas.RedondearKg(lote.PesoMateriaPrimaKg.Value)
            : CosteoReglas.RedondearKg(
                (await _costos.ListConsumosLoteAsync(loteCafeId, ct))
                .Sum(c => c.PesoConsumidoKg));
        var kgProducidos = CosteoReglas.RedondearKg(
            skus.Values.Sum(s => s.KgProducidos));
        var unidadesProducidas = skus.Values.Sum(s => s.Producidas);
        var rendimiento = kgMateriaPrima > 0m
            ? CosteoReglas.RedondearPorcentaje(
                kgProducidos / kgMateriaPrima * 100m)
            : 0m;
        var kgMerma = kgMateriaPrima > 0m
            ? CosteoReglas.RedondearKg(kgMateriaPrima - kgProducidos)
            : 0m;
        var costoMateriaPrimaPorKgConsumido = kgMateriaPrima > 0m
            ? CosteoReglas.RedondearCostoUnitario(
                costoMateriaPrima / kgMateriaPrima)
            : 0m;
        var costoMateriaPrimaPorKgProducido = kgProducidos > 0m
            ? CosteoReglas.RedondearCostoUnitario(
                costoMateriaPrima / kgProducidos)
            : 0m;
        var costoMerma = CosteoReglas.RedondearMoneda(
            costoMateriaPrimaPorKgConsumido * kgMerma);
        var esLoteHistorico = parametros is not null &&
                              lote.FechaProduccion.Date <
                              parametros.FechaInicioCosteo.Date;

        if (esLoteHistorico)
        {
            advertencias.Add(
                "Lote anterior al inicio del costeo; no se calcula margen.");
        }

        var estadoCosteo = CalcularEstadoCosteo(grupos);

        return OperationResult<CosteoLoteDto>.Success(new CosteoLoteDto
        {
            LoteCafeId = lote.LoteCafeId,
            CodigoLote = lote.CodigoLote,
            FechaProduccion = lote.FechaProduccion,
            EstadoLote = lote.Estado,
            EsLoteHistorico = esLoteHistorico,
            EstadoCosteo = estadoCosteo,
            KgMateriaPrima = kgMateriaPrima,
            KgProducidos = kgProducidos,
            UnidadesProducidas = unidadesProducidas,
            RendimientoPorcentaje = rendimiento,
            KgMerma = kgMerma,
            CostoMermaAproximado = costoMerma,
            CostoMateriaPrima = costoMateriaPrima,
            CostoMateriaPrimaPorKgProducido = costoMateriaPrimaPorKgProducido,
            CostoMateriaPrimaPorKgConsumido = costoMateriaPrimaPorKgConsumido,
            CostoTotal = costoTotal,
            CostoPorKg = kgProducidos > 0m
                ? CosteoReglas.RedondearCostoUnitario(costoTotal / kgProducidos)
                : 0m,
            CostoUnitarioPromedio = unidadesProducidas > 0
                ? CosteoReglas.RedondearCostoUnitario(
                    costoTotal / unidadesProducidas)
                : 0m,
            CostoTotalEstimado = costoTotalEstimado,
            CostoTotalReal = costoTotalReal,
            DiferenciaTotal = diferenciaTotal,
            VariacionTotalPorcentaje = costoTotalEstimado == 0m
                ? 0m
                : CosteoReglas.RedondearPorcentaje(
                    diferenciaTotal / costoTotalEstimado * 100m),
            CostoComercializacion = costoComercializacion,
            CostoNoDistribuido = CosteoReglas.RedondearMoneda(costoNoDistribuido),
            Conceptos = conceptos,
            Presentaciones = presentaciones,
            Advertencias = advertencias,
        });
    }

    /// <summary>Variante sin token para consumidores internos de la fase de ventas.</summary>
    public Task<decimal?> ObtenerCostoUnitarioAsync(
        int loteCafeId,
        int presentacionCafeId,
        int tipoCafeId) =>
        ObtenerCostoUnitarioAsync(
            loteCafeId,
            presentacionCafeId,
            tipoCafeId,
            CancellationToken.None);

    /// <summary>
    /// Costo unitario vigente de un SKU con precisión interna de 6 decimales.
    /// Devuelve nulo si el lote no existe, el SKU no tiene producción neta o no
    /// hay costo vigente.
    /// </summary>
    public async Task<decimal?> ObtenerCostoUnitarioAsync(
        int loteCafeId,
        int presentacionCafeId,
        int tipoCafeId,
        CancellationToken ct)
    {
        var resultado = await CalcularCosteoAsync(loteCafeId, ct);
        if (!resultado.IsSuccess || resultado.Value is null)
        {
            return null;
        }

        return resultado.Value.Presentaciones
            .FirstOrDefault(p =>
                p.PresentacionCafeId == presentacionCafeId &&
                p.TipoCafeId == tipoCafeId)
            ?.CostoUnitario;
    }

    /// <summary>
    /// Costo aplicable a una línea de venta. Devuelve nulo cuando el lote o el
    /// SKU no existen; cuando el SKU no tiene costo vigente informa
    /// <see cref="TipoCosteoAplicado.SinCosto"/>.
    /// </summary>
    public async Task<CostoAplicadoSkuDto?> ObtenerCostoAplicadoAsync(
        int loteCafeId,
        int presentacionCafeId,
        int tipoCafeId,
        CancellationToken ct)
    {
        var resultado = await CalcularCosteoAsync(loteCafeId, ct);
        if (!resultado.IsSuccess || resultado.Value is null)
        {
            return null;
        }

        var sku = resultado.Value.Presentaciones.FirstOrDefault(p =>
            p.PresentacionCafeId == presentacionCafeId &&
            p.TipoCafeId == tipoCafeId);

        return sku is null
            ? null
            : new CostoAplicadoSkuDto
            {
                CostoUnitarioProduccion = sku.CostoUnitario,
                CostoUnitarioMateriaPrima = sku.CostoUnitarioMateriaPrima,
                TipoCosteoAplicado = sku.CostoUnitario.HasValue
                    ? sku.TipoCosteoAplicado
                    : TipoCosteoAplicado.SinCosto,
            };
    }

    private static EstadoCosteoLote CalcularEstadoCosteo(
        IReadOnlyList<GrupoCosto> grupos)
    {
        if (grupos.Count == 0)
        {
            return EstadoCosteoLote.SinCosteo;
        }

        var noMateria = grupos
            .Where(g => !string.Equals(
                g.ConceptoCodigo,
                CodigoMateriaPrima,
                StringComparison.Ordinal))
            .ToArray();

        if (!noMateria.Any(g => g.TieneReal))
        {
            return EstadoCosteoLote.Estimado;
        }

        var conEstimado = noMateria.Where(g => g.TieneEstimado).ToArray();
        if (conEstimado.Length > 0 &&
            conEstimado.All(g => g.TieneReal || g.TieneAjuste))
        {
            return EstadoCosteoLote.Conciliado;
        }

        return EstadoCosteoLote.Real;
    }

    private sealed class SkuAcumulado
    {
        public required int PresentacionCafeId { get; init; }
        public required string PresentacionCodigo { get; set; }
        public required string PresentacionNombre { get; set; }
        public required int TipoCafeId { get; init; }
        public required string TipoCafeCodigo { get; set; }
        public required string TipoCafeNombre { get; set; }
        public int Producidas { get; set; }
        public decimal KgProducidos { get; set; }
        public int Disponibles { get; set; }
        public decimal CostoDirecto { get; set; }
        public decimal CostoCompartido { get; set; }
        public decimal CostoMateriaPrima { get; set; }
        public bool TieneCostoReal { get; set; }
        public bool TieneCostoEstimado { get; set; }
    }

    private sealed class GrupoCosto
    {
        public required int ConceptoCostoId { get; init; }
        public required string ConceptoCodigo { get; init; }
        public required string ConceptoNombre { get; init; }
        public required EtapaCosto Etapa { get; init; }
        public required CategoriaCosto Categoria { get; init; }
        public required MetodoDistribucionCosto MetodoDistribucion { get; init; }
        public int? PresentacionCafeId { get; init; }
        public string? PresentacionCodigo { get; init; }
        public int? TipoCafeId { get; init; }
        public string? TipoCafeCodigo { get; init; }
        public decimal? BaseCantidad { get; init; }
        public decimal? TarifaAplicada { get; init; }
        public required bool TieneEstimado { get; init; }
        public required bool TieneReal { get; init; }
        public required bool TieneAjuste { get; init; }
        public required decimal Estimado { get; init; }
        public required decimal Real { get; init; }
        public required decimal Ajuste { get; init; }
        public required decimal Vigente { get; init; }
    }
}
