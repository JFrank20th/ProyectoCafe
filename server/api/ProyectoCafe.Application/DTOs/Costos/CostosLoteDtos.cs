using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.DTOs.Costos;

/// <summary>
/// Registro de un costo estimado o real de un lote. Si <see cref="Monto"/> no se
/// envía, se calcula con la tarifa vigente y la base del concepto. Si se envía,
/// se usa como monto manual.
/// </summary>
public sealed class RegistrarCostoLoteRequest
{
    public int? ConceptoCostoId { get; set; }

    public int? PresentacionCafeId { get; set; }

    public int? TipoCafeId { get; set; }

    public TipoCosteo? TipoCosteo { get; set; }

    public int? TarifaConceptoId { get; set; }

    public decimal? TarifaAplicada { get; set; }

    public decimal? BaseCantidad { get; set; }

    public decimal? Monto { get; set; }

    public DateTime? FechaCosto { get; set; }

    public string? ProveedorNombre { get; set; }

    public string? ReferenciaDocumento { get; set; }

    public string? Observacion { get; set; }
}

/// <summary>
/// Edición de una fila de costo antes de la primera venta del lote. No permite
/// cambiar el concepto ni la naturaleza estimado/real de la fila.
/// </summary>
public sealed class ActualizarCostoLoteRequest
{
    public int? PresentacionCafeId { get; set; }

    public int? TipoCafeId { get; set; }

    public int? TarifaConceptoId { get; set; }

    public decimal? TarifaAplicada { get; set; }

    public decimal? BaseCantidad { get; set; }

    public decimal? Monto { get; set; }

    public DateTime? FechaCosto { get; set; }

    public string? ProveedorNombre { get; set; }

    public string? ReferenciaDocumento { get; set; }

    public string? Observacion { get; set; }
}

/// <summary>
/// Ajuste positivo o negativo sobre una fila existente. La fila original no se
/// modifica; el ajuste queda relacionado para trazabilidad.
/// </summary>
public sealed class RegistrarAjusteCostoLoteRequest
{
    public int CostoRelacionadoId { get; set; }

    public decimal? Monto { get; set; }

    public DateTime? FechaCosto { get; set; }

    public string? Motivo { get; set; }

    public string? ProveedorNombre { get; set; }

    public string? ReferenciaDocumento { get; set; }
}

public sealed class CostoLoteDto
{
    public required int CostoLoteId { get; set; }
    public required int LoteCafeId { get; set; }
    public required int ConceptoCostoId { get; set; }
    public required string ConceptoCodigoAplicado { get; set; }
    public required string ConceptoNombreAplicado { get; set; }
    public int? PresentacionCafeId { get; set; }
    public string? PresentacionCodigo { get; set; }
    public string? PresentacionNombre { get; set; }
    public int? TipoCafeId { get; set; }
    public string? TipoCafeCodigo { get; set; }
    public string? TipoCafeNombre { get; set; }
    public required EtapaCosto EtapaAplicada { get; set; }
    public required CategoriaCosto CategoriaAplicada { get; set; }
    public required TipoCosteo TipoCosteo { get; set; }
    public required OrigenCosto OrigenCosto { get; set; }
    public int? MovimientoInventarioCompraCafeId { get; set; }
    public int? CostoRelacionadoId { get; set; }
    public decimal? BaseCantidad { get; set; }
    public decimal? TarifaAplicada { get; set; }
    public required decimal PorcentajeDesperdicioAplicado { get; set; }
    public required decimal Monto { get; set; }
    public required DateTime FechaCosto { get; set; }
    public required EstadoCosto EstadoCosto { get; set; }
    public string? ProveedorNombre { get; set; }
    public string? ReferenciaDocumento { get; set; }
    public string? Observacion { get; set; }
    public int? UsuarioId { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
}

/// <summary>
/// Ledger del lote. Los totales incluyen únicamente filas activas; los ajustes
/// se informan por separado porque pueden ser negativos.
/// </summary>
public sealed class CostosLoteDto
{
    public required int LoteCafeId { get; set; }
    public required string CodigoLote { get; set; }
    public required DateTime FechaProduccion { get; set; }
    public required bool LoteTieneVentas { get; set; }
    public required decimal TotalEstimado { get; set; }
    public required decimal TotalReal { get; set; }
    public required decimal TotalAjustes { get; set; }
    public IReadOnlyList<CostoLoteDto> Costos { get; set; } = Array.Empty<CostoLoteDto>();
}
