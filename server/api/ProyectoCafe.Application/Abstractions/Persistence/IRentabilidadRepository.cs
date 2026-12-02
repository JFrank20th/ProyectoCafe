using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Abstractions.Persistence;

/// <summary>Filtro común de los reportes de rentabilidad.</summary>
public sealed class RentabilidadFiltro
{
    public DateTime? Desde { get; init; }

    /// <summary>Fecha final inclusive.</summary>
    public DateTime? Hasta { get; init; }

    public IReadOnlyList<int>? LoteCafeIds { get; init; }

    /// <summary>Los lotes anteriores a esta fecha no se recalculan ni alertan.</summary>
    public DateTime FechaInicioCosteo { get; init; } = DateTime.MinValue;
}

/// <summary>
/// Participación de una venta en un lote, agregada en SQL. Permite prorratear la
/// comisión sin cargar todas las líneas de la venta.
/// </summary>
public sealed class ParticipacionVentaRentabilidadRow
{
    public required int VentaId { get; init; }
    public required int NumeroVenta { get; init; }
    public required DateTime FechaVenta { get; init; }
    public required int LoteCafeId { get; init; }
    public required string CodigoLote { get; init; }
    public required DateTime FechaProduccion { get; init; }
    public required decimal SubtotalLote { get; init; }
    public required decimal CostoLote { get; init; }
    public required int UnidadesLote { get; init; }
    public required decimal VentaTotal { get; init; }
    public required decimal CostoVentaTotal { get; init; }
    public decimal? ComisionMonto { get; init; }
    public ModalidadComision? ComisionModalidad { get; init; }
    public EstadoComision? ComisionEstado { get; init; }
}

/// <summary>
/// Participación de una venta en un lote y SKU. Se usa para rankings por
/// presentación y para la cobertura de líneas con costo.
/// </summary>
public sealed class ParticipacionPresentacionRentabilidadRow
{
    public required int VentaId { get; init; }
    public required DateTime FechaVenta { get; init; }
    public required int LoteCafeId { get; init; }
    public required int PresentacionCafeId { get; init; }
    public required string PresentacionCodigo { get; init; }
    public required string PresentacionNombre { get; init; }
    public required int TipoCafeId { get; init; }
    public required string TipoCafeCodigo { get; init; }
    public required string TipoCafeNombre { get; init; }
    public required decimal Subtotal { get; init; }
    public required decimal Costo { get; init; }
    public required int Unidades { get; init; }
    public required int Lineas { get; init; }
    public required int LineasConCosto { get; init; }
    public required decimal VentaTotal { get; init; }
    public required decimal CostoVentaTotal { get; init; }
    public decimal? ComisionMonto { get; init; }
    public ModalidadComision? ComisionModalidad { get; init; }
    public EstadoComision? ComisionEstado { get; init; }
}

/// <summary>Línea de venta individual de un lote para el detalle de rentabilidad.</summary>
public sealed class VentaLineaRentabilidadRow
{
    public required int VentaId { get; init; }
    public required int NumeroVenta { get; init; }
    public required DateTime FechaVenta { get; init; }
    public string? ClienteNombre { get; init; }
    public required int VentaDetalleId { get; init; }
    public required int PresentacionCafeId { get; init; }
    public required string PresentacionCodigo { get; init; }
    public required string PresentacionNombre { get; init; }
    public required int TipoCafeId { get; init; }
    public required string TipoCafeCodigo { get; init; }
    public required string TipoCafeNombre { get; init; }
    public required int CantidadPaquetes { get; init; }
    public required decimal PrecioUnitario { get; init; }
    public required decimal Subtotal { get; init; }
    public decimal? CostoProduccionTotalAplicado { get; init; }
    public TipoCosteoAplicado? TipoCosteoAplicado { get; init; }
    public required decimal VentaTotal { get; init; }
    public required decimal CostoVentaTotal { get; init; }
    public decimal? ComisionMonto { get; init; }
    public ModalidadComision? ComisionModalidad { get; init; }
    public EstadoComision? ComisionEstado { get; init; }
}

/// <summary>Monto de un concepto agrupado por lote y SKU/tipo de costeo.</summary>
public sealed class CostoConceptoRentabilidadRow
{
    public required int LoteCafeId { get; init; }
    public required int ConceptoCostoId { get; init; }
    public required string ConceptoCodigo { get; init; }
    public required string ConceptoNombre { get; init; }
    public required EtapaCosto Etapa { get; init; }
    public required CategoriaCosto Categoria { get; init; }
    public int? PresentacionCafeId { get; init; }
    public int? TipoCafeId { get; init; }
    public required TipoCosteo TipoCosteo { get; init; }
    public required decimal Monto { get; init; }
}

public sealed class ProduccionExistenciaLoteRow
{
    public required int LoteCafeId { get; init; }
    public required int UnidadesProducidas { get; init; }
    public required decimal KgProducidos { get; init; }
    public required int UnidadesDisponibles { get; init; }
}

public sealed class ConceptoSinTarifaRow
{
    public required int ConceptoCostoId { get; init; }
    public required string Codigo { get; init; }
    public required string Nombre { get; init; }
}

public sealed class LoteSinCostosRow
{
    public required int LoteCafeId { get; init; }
    public required string CodigoLote { get; init; }
    public required DateTime FechaProduccion { get; init; }
    public required int DiasTranscurridos { get; init; }
}

public sealed class VariacionCostoRow
{
    public required int LoteCafeId { get; init; }
    public required string CodigoLote { get; init; }
    public required DateTime FechaProduccion { get; init; }
    public required int ConceptoCostoId { get; init; }
    public required string ConceptoCodigo { get; init; }
    public required string ConceptoNombre { get; init; }
    public required decimal Estimado { get; init; }
    public required decimal Real { get; init; }
}

public sealed class LoteSinCostoVentaRow
{
    public required int LoteCafeId { get; init; }
    public required string CodigoLote { get; init; }
    public required DateTime FechaProduccion { get; init; }
    public required int LineasSinCosto { get; init; }
}

public sealed class ComisionPendienteRow
{
    public required int ComisionVentaId { get; init; }
    public required int VentaId { get; init; }
    public required int NumeroVenta { get; init; }
    public required string VendedorNombre { get; init; }
    public required decimal Monto { get; init; }
    public required DateTime FechaCalculo { get; init; }
    public required int DiasTranscurridos { get; init; }
}

public interface IRentabilidadRepository
{
    /// <summary>Ventas registradas agrupadas por venta y lote.</summary>
    Task<IReadOnlyList<ParticipacionVentaRentabilidadRow>> ListParticipacionesVentaAsync(
        RentabilidadFiltro filtro,
        CancellationToken ct);

    /// <summary>Ventas registradas agrupadas por venta, lote y SKU.</summary>
    Task<IReadOnlyList<ParticipacionPresentacionRentabilidadRow>>
        ListParticipacionesPresentacionAsync(
            RentabilidadFiltro filtro,
            CancellationToken ct);

    /// <summary>Líneas de venta de un lote para el detalle. Incluye históricos.</summary>
    Task<IReadOnlyList<VentaLineaRentabilidadRow>> ListVentasLineasAsync(
        int loteCafeId,
        DateTime? desde,
        DateTime? hasta,
        CancellationToken ct);

    /// <summary>
    /// Costos activos agrupados por lote, concepto, SKU y tipo de costeo. Si no
    /// se envían lotes se devuelven todos los lotes costeables.
    /// </summary>
    Task<IReadOnlyList<CostoConceptoRentabilidadRow>> ListCostosConceptoAsync(
        IReadOnlyList<int>? loteCafeIds,
        DateTime fechaInicioCosteo,
        CancellationToken ct);

    /// <summary>Producción neta y stock actual por lote, agregados en SQL.</summary>
    Task<IReadOnlyList<ProduccionExistenciaLoteRow>> ListProduccionExistenciaAsync(
        IReadOnlyList<int> loteCafeIds,
        CancellationToken ct);

    Task<IReadOnlyList<ConceptoSinTarifaRow>> ListConceptosSinTarifaAsync(
        DateTime fecha,
        CancellationToken ct);

    Task<IReadOnlyList<LoteSinCostosRow>> ListLotesSinCostosNoMateriaPrimaAsync(
        DateTime fechaInicioCosteo,
        DateTime fechaLimite,
        DateTime hoy,
        CancellationToken ct);

    Task<IReadOnlyList<VariacionCostoRow>> ListVariacionesCostoAsync(
        DateTime fechaInicioCosteo,
        CancellationToken ct);

    Task<IReadOnlyList<LoteSinCostoVentaRow>> ListLotesConLineasSinCostoAsync(
        DateTime fechaInicioCosteo,
        CancellationToken ct);

    Task<IReadOnlyList<ComisionPendienteRow>> ListComisionesPendientesAsync(
        DateTime fechaInicioCosteo,
        DateTime fechaLimite,
        DateTime hoy,
        CancellationToken ct);

    /// <summary>Precio promedio realizado por SKU de los lotes indicados.</summary>
    Task<IReadOnlyList<PrecioPromedioSkuRow>> ListPreciosPromedioSkuAsync(
        IReadOnlyList<int> loteCafeIds,
        CancellationToken ct);
}

public sealed class PrecioPromedioSkuRow
{
    public required int LoteCafeId { get; init; }
    public required int PresentacionCafeId { get; init; }
    public required int TipoCafeId { get; init; }
    public required decimal Ingresos { get; init; }
    public required int Unidades { get; init; }
}
