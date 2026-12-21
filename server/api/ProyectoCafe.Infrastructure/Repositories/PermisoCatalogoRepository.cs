using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Security;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class PermisoCatalogoRepository(ProyectoCafeDbContext db) : IPermisoCatalogoRepository
{
    private readonly ProyectoCafeDbContext _db = db;

    public async Task<IReadOnlyList<PermisoCatalogo>> ListAsync(CancellationToken ct) =>
        await _db.PermisosCatalogo
            .AsNoTracking()
            .OrderBy(p => p.Modulo)
            .ThenBy(p => p.Accion)
            .ToListAsync(ct);

    public async Task<int> MarkReviewedAsync(
        IReadOnlyCollection<(string Modulo, string Accion)> permissions,
        DateTime reviewedAt,
        CancellationToken ct)
    {
        if (permissions.Count == 0)
        {
            return 0;
        }

        var keys = permissions
            .Select(p => PermissionKey.Build(p.Modulo, p.Accion))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var pending = await _db.PermisosCatalogo
            .Where(p => p.RevisadoEn == null)
            .ToListAsync(ct);

        var updated = 0;
        foreach (var permission in pending)
        {
            if (!keys.Contains(PermissionKey.Build(permission.Modulo, permission.Accion)))
            {
                continue;
            }

            permission.RevisadoEn = reviewedAt;
            updated++;
        }

        return updated;
    }
}
