using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;

namespace ProyectoCafe.Application.Services;

/// <summary>
/// Calcula la hoja de costeo de un lote a partir del ledger de costos y de la
/// producción neta por SKU. El costo total de producción (materia prima,
/// gastos adicionales y ajustes) se distribuye con una regla única por kg neto
/// producido entre los SKUs con producción; los costos directos legados
/// conservan su presentación/tipo. No calcula ventas ni comisiones.
/// </summary>
public sealed class CostoLoteCalculadora(
    ICostoLoteRepository costos,
    ICatalogoCostoRepository catalogosCosto)
{
    private const string CodigoMateriaPrima = "MATERIA_PRIMA";
    private const string NombreMateriaPrima = "Materia prima";
    private const string AdvertenciaSinProduccion =
        "No hay producción del lote; el costo no se puede distribuir sin dividir por cero.";
    private const string AdvertenciaFallbackUnidades =
        "No hay kilogramos netos producidos; el costo se distribuyó por unidades como excepción.";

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
        // Los estimados automáticos legados de empaque/etiqueta se creaban por
        // presentación (sin tipo). Si existe el real del mismo concepto y
        // presentación, el real reemplaza al estimado para no duplicar el costo.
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

        var grupos = AgruparCostos(costosParaCalculo);
        var gruposProduccion = grupos
            .Where(g => g.Etapa == EtapaCosto.Produccion)
            .ToArray();
        var gruposComercializacion = grupos
            .Where(g => g.Etapa == EtapaCosto.Comercializacion)
            .ToArray();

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

            if (grupo.ClaseCostoLote == ClaseCostoLote.MateriaPrima)
            {
                sku.CostoMateriaPrima += monto;
            }

            if (EsGrupoReal(grupo))
            {
                sku.TieneCostoReal = true;
            }
            else if (grupo.TieneEstimado)
            {
                sku.TieneCostoEstimado = true;
            }
        }

        var costoNoDistribuido = 0m;
        var gruposCompartidos = new List<GrupoCosto>();

        foreach (var grupo in gruposProduccion)
        {
            if (grupo.Vigente == 0m)
            {
                grupo.Distribuido = true;
                continue;
            }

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
                    grupo.Distribuido = true;
                    continue;
                }

                var candidatos = skus.Values
                    .Where(s => s.PresentacionCafeId == presentacionCafeId)
                    .ToArray();
                var resultado = DistribuirPorReglaUnica(
                    grupo.Vigente,
                    candidatos,
                    out var usoFallbackUnidades);

                if (resultado.EsExitoso)
                {
                    foreach (var asignacion in resultado.Asignaciones)
                    {
                        if (skus.TryGetValue(
                                (asignacion.Sku.PresentacionCafeId,
                                 asignacion.Sku.TipoCafeId),
                                out var sku))
                        {
                            RegistrarAsignacion(
                                sku,
                                grupo,
                                asignacion.Monto,
                                directo: true);
                        }
                    }

                    grupo.Distribuido = true;
                    if (usoFallbackUnidades)
                    {
                        grupo.Advertencia = AdvertenciaFallbackUnidades;
                        AgregarAdvertencia(advertencias, AdvertenciaFallbackUnidades);
                    }
                }
                else
                {
                    grupo.Advertencia = $"No se pudo distribuir el costo " +
                                        $"'{grupo.ConceptoNombre}' entre los SKUs de la " +
                                        $"presentación: {resultado.MensajeError}";
                    grupo.Distribuido = false;
                    costoNoDistribuido += grupo.Vigente;
                    AgregarAdvertencia(advertencias, grupo.Advertencia);
                }

                continue;
            }

            if (grupo.TipoCafeId is { } tipoDirecto)
            {
                var candidatos = skus.Values
                    .Where(s => s.TipoCafeId == tipoDirecto)
                    .ToArray();
                var resultado = DistribuirPorReglaUnica(
                    grupo.Vigente,
                    candidatos,
                    out var usoFallbackUnidades);

                if (resultado.EsExitoso)
                {
                    foreach (var asignacion in resultado.Asignaciones)
                    {
                        if (skus.TryGetValue(
                                (asignacion.Sku.PresentacionCafeId,
                                 asignacion.Sku.TipoCafeId),
                                out var sku))
                        {
                            RegistrarAsignacion(
                                sku,
                                grupo,
                                asignacion.Monto,
                                directo: true);
                        }
                    }

                    grupo.Distribuido = true;
                    if (usoFallbackUnidades)
                    {
                        grupo.Advertencia = AdvertenciaFallbackUnidades;
                        AgregarAdvertencia(advertencias, AdvertenciaFallbackUnidades);
                    }
                }
                else
                {
                    grupo.Advertencia = $"No se pudo distribuir el costo " +
                                        $"'{grupo.ConceptoNombre}' entre los SKUs del " +
                                        $"tipo de café: {resultado.MensajeError}";
                    grupo.Distribuido = false;
                    costoNoDistribuido += grupo.Vigente;
                    AgregarAdvertencia(advertencias, grupo.Advertencia);
                }

                continue;
            }

            gruposCompartidos.Add(grupo);
        }

        if (gruposCompartidos.Count > 0)
        {
            var totalCompartido = CosteoReglas.RedondearMoneda(
                gruposCompartidos.Sum(g => g.Vigente));
            var materiaPrimaCompartida = CosteoReglas.RedondearMoneda(
                gruposCompartidos
                    .Where(g => g.ClaseCostoLote == ClaseCostoLote.MateriaPrima)
                    .Sum(g => g.Vigente));
            var candidatos = skus.Values
                .Where(s => s.Producidas > 0 || s.KgProducidos > 0m)
                .ToArray();
            var hayProduccion = candidatos.Length > 0;

            if (!hayProduccion)
            {
                foreach (var grupo in gruposCompartidos)
                {
                    grupo.Distribuido = false;
                    grupo.Advertencia = AdvertenciaSinProduccion;
                }

                costoNoDistribuido += totalCompartido;
                AgregarAdvertencia(advertencias, AdvertenciaSinProduccion);
            }
            else
            {
                var resultado = DistribuirPorReglaUnica(
                    totalCompartido,
                    candidatos,
                    out var usoFallbackUnidades);

                if (resultado.EsExitoso)
                {
                    var tieneReal = gruposCompartidos.Any(EsGrupoReal);
                    var tieneEstimado = gruposCompartidos.Any(g =>
                        !EsGrupoReal(g) && g.TieneEstimado);

                    foreach (var asignacion in resultado.Asignaciones)
                    {
                        if (skus.TryGetValue(
                                (asignacion.Sku.PresentacionCafeId,
                                 asignacion.Sku.TipoCafeId),
                                out var sku))
                        {
                            sku.CostoCompartido += asignacion.Monto;
                            if (tieneReal)
                            {
                                sku.TieneCostoReal = true;
                            }
                            else if (tieneEstimado)
                            {
                                sku.TieneCostoEstimado = true;
                            }
                        }
                    }

                    foreach (var grupo in gruposCompartidos)
                    {
                        grupo.Distribuido = true;
                    }

                    if (usoFallbackUnidades)
                    {
                        foreach (var grupo in gruposCompartidos)
                        {
                            grupo.Advertencia ??= AdvertenciaFallbackUnidades;
                        }

                        AgregarAdvertencia(advertencias, AdvertenciaFallbackUnidades);
                    }

                    if (materiaPrimaCompartida != 0m)
                    {
                        var resultadoMateria = DistribuirPorReglaUnica(
                            materiaPrimaCompartida,
                            candidatos,
                            out _);

                        if (resultadoMateria.EsExitoso)
                        {
                            foreach (var asignacion in resultadoMateria.Asignaciones)
                            {
                                if (skus.TryGetValue(
                                        (asignacion.Sku.PresentacionCafeId,
                                         asignacion.Sku.TipoCafeId),
                                        out var sku))
                                {
                                    sku.CostoMateriaPrima += asignacion.Monto;
                                }
                            }
                        }
                    }
                }
                else
                {
                    var advertencia = $"No se pudo distribuir el costo de " +
                                      $"producción del lote: {resultado.MensajeError}";
                    foreach (var grupo in gruposCompartidos)
                    {
                        grupo.Distribuido = false;
                        grupo.Advertencia = advertencia;
                    }

                    costoNoDistribuido += totalCompartido;
                    AgregarAdvertencia(advertencias, advertencia);
                }
            }
        }

        foreach (var grupo in gruposComercializacion)
        {
            grupo.Distribuido = true;
            if (grupo.Vigente != 0m &&
                grupo.MetodoDistribucion == MetodoDistribucionCosto.PorValorVenta)
            {
                grupo.Advertencia = $"El costo de comercialización " +
                                    $"'{grupo.ConceptoNombre}' se distribuirá por " +
                                    "valor de venta en la fase de ventas.";
                AgregarAdvertencia(advertencias, grupo.Advertencia);
            }
        }

        var conceptos = ConstruirConceptos(grupos);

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

        var costoTotal = CosteoReglas.RedondearMoneda(
            gruposProduccion.Sum(g => g.Vigente));
        var costoMateriaPrima = CosteoReglas.RedondearMoneda(
            gruposProduccion
                .Where(g => g.ClaseCostoLote == ClaseCostoLote.MateriaPrima)
                .Sum(g => g.Vigente));
        var costoGastosAdicionales = CosteoReglas.RedondearMoneda(
            gruposProduccion
                .Where(g => g.ClaseCostoLote == ClaseCostoLote.GastoAdicional)
                .Sum(g => g.Vigente));
        // Compatibilidad de lectura: la base "estimada" usa el estimado cuando
        // existe y el vigente cuando no hay estimado legado.
        var costoTotalEstimado = CosteoReglas.RedondearMoneda(
            gruposProduccion.Sum(g => g.TieneEstimado ? g.Estimado : g.Vigente));
        var costoTotalReal = costoTotal;
        var diferenciaTotal = CosteoReglas.RedondearMoneda(
            costoTotalReal - costoTotalEstimado);
        var costoComercializacion = CosteoReglas.RedondearMoneda(
            gruposComercializacion.Sum(g => g.Vigente));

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
            CostoGastosAdicionales = costoGastosAdicionales,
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

    private static List<GrupoCosto> AgruparCostos(IReadOnlyList<CostoLote> costos)
    {
        return costos
            .Select(costo => new
            {
                Costo = costo,
                Clase = ObtenerClaseCosto(costo),
                Nombre = ObtenerConceptoNombre(costo),
                Etapa = costo.EtapaAplicada ?? EtapaCosto.Produccion,
            })
            .GroupBy(x => new
            {
                x.Clase,
                x.Nombre,
                x.Costo.PresentacionCafeId,
                x.Costo.TipoCafeId,
                x.Etapa,
            })
            .Select(g =>
            {
                var filas = g.Select(x => x.Costo).ToArray();
                var first = filas[0];
                var tieneEstimado = filas.Any(c => c.TipoCosteo == TipoCosteo.Estimado);
                var tieneReal = filas.Any(c => c.TipoCosteo == TipoCosteo.Real);
                var tieneAjuste = filas.Any(c => c.TipoCosteo == TipoCosteo.Ajuste);
                var estimado = CosteoReglas.RedondearMoneda(filas
                    .Where(c => c.TipoCosteo == TipoCosteo.Estimado)
                    .Sum(c => c.Monto));
                var real = CosteoReglas.RedondearMoneda(filas
                    .Where(c => c.TipoCosteo == TipoCosteo.Real)
                    .Sum(c => c.Monto));
                var ajuste = CosteoReglas.RedondearMoneda(filas
                    .Where(c => c.TipoCosteo == TipoCosteo.Ajuste)
                    .Sum(c => c.Monto));
                var bases = filas
                    .Where(c => c.BaseCantidad.HasValue)
                    .Select(c => c.BaseCantidad!.Value)
                    .ToArray();
                var conceptIds = filas
                    .Select(c => c.ConceptoCostoId)
                    .Distinct()
                    .ToArray();
                var codigosConcepto = filas
                    .Select(c => c.ConceptoCodigoAplicado)
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Select(s => s!.Trim())
                    .ToArray();
                var codigosPresentacion = filas
                    .Select(c => c.PresentacionCafe?.Codigo)
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .ToArray();
                var codigosTipo = filas
                    .Select(c => c.TipoCafe?.Codigo)
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .ToArray();
                var categoria = filas
                    .Select(c => c.CategoriaAplicada)
                    .FirstOrDefault(v => v.HasValue)
                    ?? (g.Key.Clase == ClaseCostoLote.MateriaPrima
                        ? CategoriaCosto.MateriaPrima
                        : CategoriaCosto.Otro);
                var esDirecto = first.PresentacionCafeId.HasValue ||
                                first.TipoCafeId.HasValue;

                return new GrupoCosto
                {
                    ClaseCostoLote = g.Key.Clase,
                    ConceptoCostoId = conceptIds.Length == 1
                        ? conceptIds[0]
                        : null,
                    ConceptoCodigo = codigosConcepto.Length > 0
                        ? codigosConcepto[0]
                        : g.Key.Nombre,
                    ConceptoNombre = g.Key.Nombre,
                    Etapa = g.Key.Etapa,
                    Categoria = categoria,
                    MetodoDistribucion = esDirecto
                        ? MetodoDistribucionCosto.DirectoPresentacion
                        : MetodoDistribucionCosto.PorKgNeto,
                    PresentacionCafeId = first.PresentacionCafeId,
                    PresentacionCodigo = codigosPresentacion.FirstOrDefault(),
                    TipoCafeId = first.TipoCafeId,
                    TipoCafeCodigo = codigosTipo.FirstOrDefault(),
                    BaseCantidad = bases.Length > 0 ? bases.Sum() : null,
                    TarifaAplicada = filas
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
                    EsDirecto = esDirecto,
                    Distribuido = false,
                };
            })
            .OrderBy(g => g.Etapa)
            .ThenBy(g => g.ClaseCostoLote)
            .ThenBy(g => g.ConceptoNombre)
            .ThenBy(g => g.PresentacionCodigo)
            .ThenBy(g => g.TipoCafeCodigo)
            .ToList();
    }

    private static IReadOnlyList<CostoConceptoCalculadoDto> ConstruirConceptos(
        IReadOnlyList<GrupoCosto> grupos)
    {
        return grupos
            .GroupBy(g => new { g.ClaseCostoLote, g.ConceptoNombre })
            .Select(g =>
            {
                var filas = g.ToArray();
                var first = filas[0];
                var estimado = CosteoReglas.RedondearMoneda(
                    filas.Sum(x => x.Estimado));
                var real = CosteoReglas.RedondearMoneda(
                    filas.Sum(x => x.Real));
                var ajuste = CosteoReglas.RedondearMoneda(
                    filas.Sum(x => x.Ajuste));
                var vigente = CosteoReglas.RedondearMoneda(
                    filas.Sum(x => x.Vigente));
                var diferencia = CosteoReglas.RedondearMoneda(
                    vigente - estimado);
                var unaPresentacion = filas
                    .Select(x => x.PresentacionCafeId)
                    .Distinct()
                    .Count() == 1;
                var unTipo = filas
                    .Select(x => x.TipoCafeId)
                    .Distinct()
                    .Count() == 1;
                var bases = filas
                    .Where(x => x.BaseCantidad.HasValue)
                    .Select(x => x.BaseCantidad!.Value)
                    .ToArray();
                var conceptIds = filas
                    .Where(x => x.ConceptoCostoId.HasValue)
                    .Select(x => x.ConceptoCostoId!.Value)
                    .Distinct()
                    .ToArray();
                var conceptoId = conceptIds.Length == 1 &&
                                 filas.All(x => x.ConceptoCostoId.HasValue)
                    ? conceptIds[0]
                    : (int?)null;
                var advertenciasGrupo = filas
                    .Select(x => x.Advertencia)
                    .Where(a => !string.IsNullOrWhiteSpace(a))
                    .Distinct()
                    .ToArray();
                var etapa = filas.Any(x => x.Etapa == EtapaCosto.Produccion)
                    ? EtapaCosto.Produccion
                    : first.Etapa;

                return new CostoConceptoCalculadoDto
                {
                    ClaseCostoLote = g.Key.ClaseCostoLote,
                    ConceptoCostoId = conceptoId,
                    ConceptoCodigo = first.ConceptoCodigo,
                    ConceptoNombre = g.Key.ConceptoNombre,
                    Etapa = etapa,
                    Categoria = first.Categoria,
                    MetodoDistribucion = first.MetodoDistribucion,
                    PresentacionCafeId = unaPresentacion
                        ? first.PresentacionCafeId
                        : null,
                    PresentacionCodigo = unaPresentacion
                        ? first.PresentacionCodigo
                        : null,
                    TipoCafeId = unTipo ? first.TipoCafeId : null,
                    TipoCafeCodigo = unTipo ? first.TipoCafeCodigo : null,
                    BaseCantidad = bases.Length > 0
                        ? CosteoReglas.RedondearKg(bases.Sum())
                        : null,
                    TarifaAplicada = filas
                        .Select(x => x.TarifaAplicada)
                        .LastOrDefault(t => t.HasValue),
                    Estimado = estimado,
                    Real = real,
                    Ajuste = ajuste,
                    Vigente = vigente,
                    Diferencia = diferencia,
                    VariacionPorcentaje = estimado == 0m
                        ? null
                        : CosteoReglas.RedondearPorcentaje(
                            diferencia / estimado * 100m),
                    EsDirecto = filas.Any(x => x.EsDirecto),
                    Distribuido = filas.All(x => x.Distribuido),
                    Advertencia = advertenciasGrupo.Length == 0
                        ? null
                        : string.Join(" ", advertenciasGrupo),
                };
            })
            .OrderBy(c => c.Etapa)
            .ThenBy(c => c.ClaseCostoLote)
            .ThenBy(c => c.ConceptoNombre)
            .ToArray();
    }

    private static ResultadoDistribucionCosto DistribuirPorReglaUnica(
        decimal monto,
        IReadOnlyList<SkuAcumulado> candidatos,
        out bool usoFallbackUnidades)
    {
        usoFallbackUnidades = false;
        var conKg = candidatos
            .Where(s => s.KgProducidos > 0m)
            .ToArray();
        if (conKg.Length > 0)
        {
            var bases = conKg
                .Select(s => new BaseDistribucionCosto(
                    new SkuCosteo(s.PresentacionCafeId, s.TipoCafeId),
                    s.KgProducidos))
                .ToArray();
            return CosteoReglas.DistribuirCosto(
                monto,
                bases,
                MetodoDistribucionCosto.PorKgNeto);
        }

        var conUnidades = candidatos
            .Where(s => s.Producidas > 0)
            .ToArray();
        if (conUnidades.Length > 0)
        {
            usoFallbackUnidades = true;
            var bases = conUnidades
                .Select(s => new BaseDistribucionCosto(
                    new SkuCosteo(s.PresentacionCafeId, s.TipoCafeId),
                    s.Producidas))
                .ToArray();
            return CosteoReglas.DistribuirCosto(
                monto,
                bases,
                MetodoDistribucionCosto.PorUnidades);
        }

        return ResultadoDistribucionCosto.Error(
            "No hay SKU con producción para distribuir el costo.");
    }

    private static ClaseCostoLote ObtenerClaseCosto(CostoLote costo)
    {
        if (costo.ClaseCostoLote == ClaseCostoLote.Ajuste ||
            costo.TipoCosteo == TipoCosteo.Ajuste ||
            costo.OrigenCosto == OrigenCosto.Ajuste)
        {
            return ClaseCostoLote.Ajuste;
        }

        if (costo.ClaseCostoLote == ClaseCostoLote.MateriaPrima ||
            costo.OrigenCosto == OrigenCosto.MateriaPrimaAutomatica ||
            string.Equals(
                costo.ConceptoCodigoAplicado,
                CodigoMateriaPrima,
                StringComparison.Ordinal))
        {
            return ClaseCostoLote.MateriaPrima;
        }

        return ClaseCostoLote.GastoAdicional;
    }

    private static string ObtenerConceptoNombre(CostoLote costo)
    {
        if (string.Equals(
                costo.ConceptoCodigoAplicado,
                CodigoMateriaPrima,
                StringComparison.Ordinal) &&
            string.IsNullOrWhiteSpace(costo.ConceptoNombreAplicado) &&
            string.IsNullOrWhiteSpace(costo.Concepto))
        {
            return NombreMateriaPrima;
        }

        var nombre = PrimerTexto(
            costo.ConceptoNombreAplicado,
            costo.Concepto,
            costo.ConceptoCodigoAplicado);
        if (nombre.Length > 0)
        {
            return nombre;
        }

        return ObtenerClaseCosto(costo) switch
        {
            ClaseCostoLote.MateriaPrima => NombreMateriaPrima,
            ClaseCostoLote.Ajuste => "Ajuste",
            _ => "Gasto adicional",
        };
    }

    private static string PrimerTexto(params string?[] valores) =>
        valores
            .FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?
            .Trim() ?? string.Empty;

    private static bool EsGrupoReal(GrupoCosto grupo) =>
        grupo.TieneReal || (!grupo.TieneEstimado && grupo.TieneAjuste);

    private static void AgregarAdvertencia(
        List<string> advertencias,
        string? advertencia)
    {
        if (!string.IsNullOrWhiteSpace(advertencia) &&
            !advertencias.Contains(advertencia, StringComparer.Ordinal))
        {
            advertencias.Add(advertencia);
        }
    }

    private static EstadoCosteoLote CalcularEstadoCosteo(
        IReadOnlyList<GrupoCosto> grupos)
    {
        if (grupos.Count == 0)
        {
            return EstadoCosteoLote.SinCosteo;
        }

        // Las filas nuevas (sin estimados legados) siempre son costo real.
        if (!grupos.Any(g => g.TieneEstimado))
        {
            return EstadoCosteoLote.Real;
        }

        var noMateria = grupos
            .Where(g => g.ClaseCostoLote != ClaseCostoLote.MateriaPrima)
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
        public required ClaseCostoLote ClaseCostoLote { get; init; }
        public int? ConceptoCostoId { get; init; }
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
        public required bool EsDirecto { get; init; }
        public bool Distribuido { get; set; }
        public string? Advertencia { get; set; }
    }
}
