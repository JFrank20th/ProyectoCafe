namespace ProyectoCafe.Domain.Entities;

/// <summary>
/// Detalle de la edición de consumo de materia prima para una compra concreta.
/// Registra el peso anterior y el peso nuevo aplicados al lote.
/// </summary>
public sealed class EdicionConsumoLoteDetalle
{
    public int EdicionConsumoLoteDetalleId { get; set; }

    public int EdicionConsumoLoteId { get; set; }

    public EdicionConsumoLote? EdicionConsumoLote { get; set; }

    public int CompraCafeId { get; set; }

    public CompraCafe? CompraCafe { get; set; }

    public decimal PesoAnteriorKg { get; set; }

    public decimal PesoNuevoKg { get; set; }
}
