namespace ProyectoCafe.Domain.Entities;

public sealed class ExcepcionPermisoUsuario
{
    public int UsuarioId { get; set; }

    public Usuario? Usuario { get; set; }

    public required string Modulo { get; set; }

    public required string Accion { get; set; }

    public bool Permitido { get; set; }
}
