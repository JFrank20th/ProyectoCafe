namespace ProyectoCafe.Domain.Entities;

public sealed class InvitacionUsuarioRol
{
    public int InvitacionUsuarioId { get; set; }

    public InvitacionUsuario? Invitacion { get; set; }

    public int RolId { get; set; }

    public Rol? Rol { get; set; }
}
