using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class InvitacionUsuarioRepository(ProyectoCafeDbContext db) : IInvitacionUsuarioRepository
{
    private readonly ProyectoCafeDbContext _db = db;

    public Task AddAsync(InvitacionUsuario invitacion, CancellationToken ct)
    {
        _db.InvitacionesUsuarios.Add(invitacion);
        return Task.CompletedTask;
    }

    public Task<InvitacionUsuario?> FindByIdAsync(int invitacionUsuarioId, CancellationToken ct) =>
        _db.InvitacionesUsuarios.FirstOrDefaultAsync(
            i => i.InvitacionUsuarioId == invitacionUsuarioId,
            ct);

    public Task<InvitacionUsuario?> FindByTokenHashAsync(string tokenHash, CancellationToken ct) =>
        _db.InvitacionesUsuarios
            .Include(i => i.Roles)
            .ThenInclude(r => r.Rol)
            .Include(i => i.Permisos)
            .FirstOrDefaultAsync(i => i.TokenHash == tokenHash, ct);

    public Task<bool> HasPendingActiveAsync(
        string emailNormalizado,
        DateTime now,
        CancellationToken ct) =>
        _db.InvitacionesUsuarios.AnyAsync(
            i => i.EmailNormalizado == emailNormalizado &&
                 i.UsadoEn == null &&
                 i.CanceladaEn == null &&
                 i.ExpiraEn > now,
            ct);

    public async Task<IReadOnlyList<InvitacionUsuario>> ListAsync(CancellationToken ct) =>
        await _db.InvitacionesUsuarios
            .AsNoTracking()
            .Include(i => i.Roles)
            .ThenInclude(r => r.Rol)
            .OrderByDescending(i => i.CreadoEn)
            .ToListAsync(ct);
}
