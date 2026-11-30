using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class IncentivoCompraCafeRepository(ProyectoCafeDbContext db) : IIncentivoCompraCafeRepository
{
    public async Task<IReadOnlyList<IncentivoCompraCafe>> ListAsync(CancellationToken ct)
    {
        return await db.Set<IncentivoCompraCafe>()
            .AsNoTracking()
            .Where(x => x.Estado != EstadoCatalogoCafe.Eliminado)
            .OrderBy(x => x.Nombre)
            .ToListAsync(ct);
    }

    public Task<IncentivoCompraCafe?> FindAsync(int incentivoCompraCafeId, CancellationToken ct)
    {
        return db.Set<IncentivoCompraCafe>()
            .FirstOrDefaultAsync(
                x => x.IncentivoCompraCafeId == incentivoCompraCafeId &&
                     x.Estado != EstadoCatalogoCafe.Eliminado,
                ct);
    }

    public async Task<bool> CodigoExistsAsync(
        string codigo,
        int? excludeIncentivoCompraCafeId,
        CancellationToken ct)
    {
        return await db.Set<IncentivoCompraCafe>().AnyAsync(
            x => x.Codigo == codigo &&
                 (!excludeIncentivoCompraCafeId.HasValue ||
                  x.IncentivoCompraCafeId != excludeIncentivoCompraCafeId.Value),
            ct);
    }

    public async Task<bool> NombreExistsAsync(
        string nombre,
        int? excludeIncentivoCompraCafeId,
        CancellationToken ct)
    {
        return await db.Set<IncentivoCompraCafe>().AnyAsync(
            x => x.Nombre == nombre &&
                 (!excludeIncentivoCompraCafeId.HasValue ||
                  x.IncentivoCompraCafeId != excludeIncentivoCompraCafeId.Value),
            ct);
    }

    public Task AddAsync(IncentivoCompraCafe incentivoCompraCafe, CancellationToken ct)
    {
        db.Set<IncentivoCompraCafe>().Add(incentivoCompraCafe);
        return Task.CompletedTask;
    }
}
