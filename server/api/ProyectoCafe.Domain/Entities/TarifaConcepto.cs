namespace ProyectoCafe.Domain.Entities;

/// <summary>
/// Tarifa histórica de un concepto de costo. Una tarifa nueva puede cerrar la
/// anterior, pero nunca se sobrescribe el pasado: las vigencias son explícitas.
/// </summary>
public sealed class TarifaConcepto
{
    public int TarifaConceptoId { get; set; }

    public int ConceptoCostoId { get; set; }

    public ConceptoCosto? ConceptoCosto { get; set; }

    /// <summary>
    /// Presentación a la que aplica la tarifa. Es obligatoria cuando el concepto
    /// tiene <see cref="ConceptoCosto.RequierePresentacion"/>.
    /// </summary>
    public int? PresentacionCafeId { get; set; }

    public PresentacionCafe? PresentacionCafe { get; set; }

    public decimal Valor { get; set; }

    public decimal PorcentajeDesperdicio { get; set; }

    public DateTime VigenteDesde { get; set; }

    public DateTime? VigenteHasta { get; set; }

    public EstadoCatalogoCafe Estado { get; set; } = EstadoCatalogoCafe.Activo;

    public string? Observacion { get; set; }

    public int? CreadoPorUsuarioId { get; set; }

    public int? ActualizadoPorUsuarioId { get; set; }

    public DateTime CreadoEn { get; set; }

    public DateTime? ActualizadoEn { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
