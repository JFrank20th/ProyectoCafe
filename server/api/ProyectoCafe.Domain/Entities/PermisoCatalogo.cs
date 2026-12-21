namespace ProyectoCafe.Domain.Entities;

public sealed class PermisoCatalogo
{
    public required string Modulo { get; set; }

    public required string Accion { get; set; }

    public DateTime DetectadoEn { get; set; }

    public DateTime? RevisadoEn { get; set; }
}
