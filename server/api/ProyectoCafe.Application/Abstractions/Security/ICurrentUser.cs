namespace ProyectoCafe.Application.Abstractions.Security;

/// <summary>
/// Identifica al usuario autenticado que ejecuta la operación actual.
/// Devuelve null en flujos anónimos (por ejemplo, aceptar una invitación).
/// </summary>
public interface ICurrentUser
{
    int? UsuarioId { get; }
}
