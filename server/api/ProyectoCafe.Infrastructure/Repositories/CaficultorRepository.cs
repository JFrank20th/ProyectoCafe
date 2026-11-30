using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class CaficultorRepository(ProyectoCafeDbContext db) : ICaficultorRepository
{
    public async Task<IReadOnlyList<Caficultor>> ListAsync(CancellationToken ct)
    {
        return await db.Set<Caficultor>()
            .AsNoTracking()
            .Where(x => x.Estado != EstadoCatalogoCafe.Eliminado)
            .OrderBy(x => x.Nombre)
            .ToListAsync(ct);
    }

    public Task<Caficultor?> FindAsync(int caficultorId, CancellationToken ct)
    {
        return db.Set<Caficultor>()
            .FirstOrDefaultAsync(
                x => x.CaficultorId == caficultorId &&
                     x.Estado != EstadoCatalogoCafe.Eliminado,
                ct);
    }

    public async Task<bool> NumeroIdentificacionExistsAsync(
        string numeroIdentificacion,
        int? excludeCaficultorId,
        CancellationToken ct)
    {
        return await db.Set<Caficultor>().AnyAsync(
            x => x.NumeroIdentificacion == numeroIdentificacion &&
                 (!excludeCaficultorId.HasValue || x.CaficultorId != excludeCaficultorId.Value),
            ct);
    }

    public Task AddAsync(Caficultor caficultor, CancellationToken ct)
    {
        db.Set<Caficultor>().Add(caficultor);
        return Task.CompletedTask;
    }
}
