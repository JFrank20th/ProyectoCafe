namespace ProyectoCafe.Domain.Entities;

public sealed class InvitacionUsuarioPermiso
{
    public int InvitacionUsuarioId { get; set; }

    public InvitacionUsuario? Invitacion { get; set; }

    public required string Modulo { get; set; }

    public required string Accion { get; set; }

    public bool Permitido { get; set; }
}
