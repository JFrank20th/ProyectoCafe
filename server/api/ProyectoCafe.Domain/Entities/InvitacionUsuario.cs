namespace ProyectoCafe.Domain.Entities;

public sealed class InvitacionUsuario
{
    public int InvitacionUsuarioId { get; set; }

    public required string Email { get; set; }

    public required string EmailNormalizado { get; set; }

    public required string Nombre { get; set; }

    public required string TokenHash { get; set; }

    public DateTime CreadoEn { get; set; }

    public DateTime ExpiraEn { get; set; }

    public DateTime? UsadoEn { get; set; }

    public DateTime? CanceladaEn { get; set; }

    public int? UsuarioId { get; set; }

    public Usuario? Usuario { get; set; }

    public ICollection<InvitacionUsuarioRol> Roles { get; set; } = new List<InvitacionUsuarioRol>();

    public ICollection<InvitacionUsuarioPermiso> Permisos { get; set; } = new List<InvitacionUsuarioPermiso>();
}
