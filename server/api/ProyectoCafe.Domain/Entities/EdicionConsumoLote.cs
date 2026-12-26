namespace ProyectoCafe.Domain.Entities;

/// <summary>
/// Auditoría de una edición de los consumos de materia prima de un lote de café
/// terminado. Conserva quién realizó la edición, cuándo y los pesos anteriores
/// y nuevos de cada compra intervenida.
/// </summary>
public sealed class EdicionConsumoLote
{
    public int EdicionConsumoLoteId { get; set; }

    public int LoteCafeId { get; set; }

    public LoteCafeTerminado? LoteCafe { get; set; }

    public int UsuarioId { get; set; }

    public Usuario? Usuario { get; set; }

    public DateTime FechaEdicion { get; set; }

    public string? Observacion { get; set; }

    public DateTime CreadoEn { get; set; }

    public ICollection<EdicionConsumoLoteDetalle> Detalles { get; set; } =
        new List<EdicionConsumoLoteDetalle>();

    public ICollection<MovimientoInventarioCompraCafe> Movimientos { get; set; } =
        new List<MovimientoInventarioCompraCafe>();
}
