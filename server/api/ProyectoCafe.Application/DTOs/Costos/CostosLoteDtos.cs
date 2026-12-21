using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.DTOs.Costos;

/// <summary>
/// Alta de un gasto adicional del lote, antes o después de la primera venta.
/// El usuario solo captura el concepto (sugerido o texto libre) y el monto
/// total para todo el lote.
/// </summary>
public sealed class RegistrarCostoLoteRequest
{
    public string? Concepto { get; set; }

    public decimal? Monto { get; set; }
}

/// <summary>
/// Edición de un costo activo del lote (gasto adicional o ajuste), antes o
/// después de la primera venta. La materia prima automática no se edita.
/// </summary>
public sealed class ActualizarCostoLoteRequest
{
    public string? Concepto { get; set; }

    public decimal? Monto { get; set; }
}

public sealed class CostoLoteDto
{
    public required int CostoLoteId { get; set; }
    public required int LoteCafeId { get; set; }
    public required ClaseCostoLote ClaseCostoLote { get; set; }
    public string? Concepto { get; set; }
    public int? ConceptoCostoId { get; set; }
    public string? ConceptoCodigoAplicado { get; set; }
    public string? ConceptoNombreAplicado { get; set; }
    public int? PresentacionCafeId { get; set; }
    public string? PresentacionCodigo { get; set; }
    public string? PresentacionNombre { get; set; }
    public int? TipoCafeId { get; set; }
    public string? TipoCafeCodigo { get; set; }
    public string? TipoCafeNombre { get; set; }
    public EtapaCosto? EtapaAplicada { get; set; }
    public CategoriaCosto? CategoriaAplicada { get; set; }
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
