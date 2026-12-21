namespace ProyectoCafe.Domain.Entities;

public sealed class AuditoriaAcceso
{
    public long AuditoriaAccesoId { get; set; }

    public int? ActorUsuarioId { get; set; }

    public required string Accion { get; set; }

    public required string Entidad { get; set; }

    public string? EntidadId { get; set; }

    public required string Resumen { get; set; }

    public string? DatosAntes { get; set; }

    public string? DatosDespues { get; set; }

    public DateTime CreadoEn { get; set; }
}
