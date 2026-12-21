using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.DTOs.Costos;

/// <summary>
/// Hoja calculada de costeo de un lote. Los costos de producción alimentan el
/// costo unitario por SKU; los de comercialización se informan aparte.
/// </summary>
public sealed class CosteoLoteDto
{
    public required int LoteCafeId { get; init; }
    public required string CodigoLote { get; init; }
    public required DateTime FechaProduccion { get; init; }
    public required EstadoLoteCafe EstadoLote { get; init; }
    public required bool EsLoteHistorico { get; init; }
    public required EstadoCosteoLote EstadoCosteo { get; init; }

    public required decimal KgMateriaPrima { get; init; }
    public required decimal KgProducidos { get; init; }
    public required int UnidadesProducidas { get; init; }
    public required decimal RendimientoPorcentaje { get; init; }
    public required decimal KgMerma { get; init; }
    public required decimal CostoMermaAproximado { get; init; }

    public required decimal CostoMateriaPrima { get; init; }

    /// <summary>Gastos adicionales activos del lote (clase GastoAdicional).</summary>
    public required decimal CostoGastosAdicionales { get; init; }

    public required decimal CostoMateriaPrimaPorKgProducido { get; init; }
    public required decimal CostoMateriaPrimaPorKgConsumido { get; init; }

    /// <summary>Costo vigente de producción. No incluye comercialización.</summary>
    public required decimal CostoTotal { get; init; }
    public required decimal CostoPorKg { get; init; }
    public required decimal CostoUnitarioPromedio { get; init; }
    public required decimal CostoTotalEstimado { get; init; }
    public required decimal CostoTotalReal { get; init; }
    public required decimal DiferenciaTotal { get; init; }
    public required decimal VariacionTotalPorcentaje { get; init; }

    /// <summary>Costos de comercialización vigentes, informados aparte.</summary>
    public required decimal CostoComercializacion { get; init; }

    /// <summary>
    /// Producción no asignada a ningún SKU (NoDistribuir, PorValorVenta sin
    /// ventas o falta de bases). Se excluye del costo unitario.
    /// </summary>
    public required decimal CostoNoDistribuido { get; init; }

    public IReadOnlyList<CostoConceptoCalculadoDto> Conceptos { get; init; } =
        Array.Empty<CostoConceptoCalculadoDto>();

    public IReadOnlyList<CostoPresentacionDto> Presentaciones { get; init; } =
        Array.Empty<CostoPresentacionDto>();

    public IReadOnlyList<string> Advertencias { get; init; } = Array.Empty<string>();
}

/// <summary>
/// Detalle calculado por concepto y SKU. El vigente usa los reales si existen;
/// en su defecto usa los estimados, y siempre suma los ajustes activos.
/// </summary>
public sealed class CostoConceptoCalculadoDto
{
    public ClaseCostoLote ClaseCostoLote { get; init; } =
        ClaseCostoLote.GastoAdicional;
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
    public required decimal Estimado { get; init; }
    public required decimal Real { get; init; }
    public required decimal Ajuste { get; init; }
    public required decimal Vigente { get; init; }
    public required decimal Diferencia { get; init; }
    public decimal? VariacionPorcentaje { get; init; }
    public required bool EsDirecto { get; init; }
    public required bool Distribuido { get; init; }
    public string? Advertencia { get; init; }
}

/// <summary>
/// Costo de producción asignado a una presentación/tipo de café. Las ventas se
/// obtienen de la existencia actual, sin alterar la base de producción.
/// </summary>
public sealed class CostoPresentacionDto
{
    public required int PresentacionCafeId { get; init; }
    public required string PresentacionCodigo { get; init; }
    public required string PresentacionNombre { get; init; }
    public int? TipoCafeId { get; init; }
    public string? TipoCafeCodigo { get; init; }
    public string? TipoCafeNombre { get; init; }
    public required int Producidas { get; init; }
    public required int Vendidas { get; init; }
    public required int Disponibles { get; init; }
    public required decimal KgProducidos { get; init; }
    public required decimal CostoDirecto { get; init; }
    public required decimal CostoCompartido { get; init; }
    public required decimal CostoTotal { get; init; }

    /// <summary>Costo de materia prima asignado al SKU en la distribución.</summary>
    public decimal CostoMateriaPrima { get; init; }

    /// <summary>Nulo cuando el SKU no tiene producción neta.</summary>
    public decimal? CostoUnitario { get; init; }

    /// <summary>Nulo cuando el SKU no tiene producción neta.</summary>
    public decimal? CostoUnitarioMateriaPrima { get; init; }

    /// <summary>Tipo de costeo que explica el costo vigente del SKU.</summary>
    public TipoCosteoAplicado TipoCosteoAplicado { get; init; } = TipoCosteoAplicado.SinCosto;

    public required decimal CostoInventario { get; init; }
    public required bool TieneProduccion { get; init; }
}

/// <summary>
/// Costo unitario aplicable a una línea de venta. Se calcula sin escribir datos y
/// se congela en el detalle al registrar la venta.
/// </summary>
public sealed class CostoAplicadoSkuDto
{
    public decimal? CostoUnitarioProduccion { get; init; }
    public decimal? CostoUnitarioMateriaPrima { get; init; }
    public required TipoCosteoAplicado TipoCosteoAplicado { get; init; }
}
