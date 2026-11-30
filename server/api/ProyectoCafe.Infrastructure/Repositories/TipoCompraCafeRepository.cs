using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class TipoCompraCafeRepository(ProyectoCafeDbContext db) : ITipoCompraCafeRepository
{
    public async Task<IReadOnlyList<TipoCompraCafe>> ListAsync(CancellationToken ct)
    {
        return await db.Set<TipoCompraCafe>()
            .AsNoTracking()
            .Where(x => x.Estado != EstadoCatalogoCafe.Eliminado)
            .OrderBy(x => x.Nombre)
            .ToListAsync(ct);
    }

    public Task<TipoCompraCafe?> FindAsync(int tipoCompraCafeId, CancellationToken ct)
    {
        return db.Set<TipoCompraCafe>()
            .FirstOrDefaultAsync(
                x => x.TipoCompraCafeId == tipoCompraCafeId &&
                     x.Estado != EstadoCatalogoCafe.Eliminado,
                ct);
    }

    public async Task<bool> CodigoExistsAsync(
        string codigo,
        int? excludeTipoCompraCafeId,
        CancellationToken ct)
    {
        return await db.Set<TipoCompraCafe>().AnyAsync(
            x => x.Codigo == codigo &&
                 (!excludeTipoCompraCafeId.HasValue || x.TipoCompraCafeId != excludeTipoCompraCafeId.Value),
            ct);
    }

    public async Task<bool> NombreExistsAsync(
        string nombre,
        int? excludeTipoCompraCafeId,
        CancellationToken ct)
    {
        return await db.Set<TipoCompraCafe>().AnyAsync(
            x => x.Nombre == nombre &&
                 (!excludeTipoCompraCafeId.HasValue || x.TipoCompraCafeId != excludeTipoCompraCafeId.Value),
            ct);
    }

    public Task AddAsync(TipoCompraCafe tipoCompraCafe, CancellationToken ct)
    {
        db.Set<TipoCompraCafe>().Add(tipoCompraCafe);
        return Task.CompletedTask;
    }
}
