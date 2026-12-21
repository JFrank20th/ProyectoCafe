using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Abstractions.Persistence;

public interface IInvitacionUsuarioRepository
{
    Task AddAsync(InvitacionUsuario invitacion, CancellationToken ct);

    Task<InvitacionUsuario?> FindByIdAsync(int invitacionUsuarioId, CancellationToken ct);

    Task<InvitacionUsuario?> FindByTokenHashAsync(string tokenHash, CancellationToken ct);

    Task<bool> HasPendingActiveAsync(
        string emailNormalizado,
        DateTime now,
        CancellationToken ct);

    Task<IReadOnlyList<InvitacionUsuario>> ListAsync(CancellationToken ct);
}
