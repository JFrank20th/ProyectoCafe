namespace ProyectoCafe.Domain.Entities;

public sealed class CompraCafeEvento
{
    public int CompraCafeEventoId { get; set; }

    public int CompraCafeId { get; set; }

    public CompraCafe? CompraCafe { get; set; }

    public TipoEventoCompraCafe TipoEvento { get; set; }

    public DateTime FechaEvento { get; set; }

    public string? Descripcion { get; set; }

    public int? UsuarioId { get; set; }

    public DateTime CreadoEn { get; set; }
}
