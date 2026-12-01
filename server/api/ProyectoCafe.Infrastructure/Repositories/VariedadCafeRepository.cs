using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class VariedadCafeRepository(ProyectoCafeDbContext db) : IVariedadCafeRepository
{
    public async Task<IReadOnlyList<VariedadCafe>> ListAsync(CancellationToken ct) =>
        await db.Set<VariedadCafe>()
            .AsNoTracking()
            .Where(x => x.Estado != EstadoCatalogoCafe.Eliminado)
            .OrderBy(x => x.Nombre)
            .ToListAsync(ct);

    public Task<VariedadCafe?> FindAsync(int variedadCafeId, CancellationToken ct) =>
        db.Set<VariedadCafe>().FirstOrDefaultAsync(
            x => x.VariedadCafeId == variedadCafeId &&
                 x.Estado != EstadoCatalogoCafe.Eliminado,
            ct);

    public Task<bool> CodigoExistsAsync(
        string codigo,
        int? excludeVariedadCafeId,
        CancellationToken ct) =>
        db.Set<VariedadCafe>().AnyAsync(
            x => x.Codigo == codigo &&
                 (!excludeVariedadCafeId.HasValue ||
                  x.VariedadCafeId != excludeVariedadCafeId.Value),
            ct);

    public Task<bool> NombreExistsAsync(
        string nombre,
        int? excludeVariedadCafeId,
        CancellationToken ct) =>
        db.Set<VariedadCafe>().AnyAsync(
            x => x.Nombre == nombre &&
                 (!excludeVariedadCafeId.HasValue ||
                  x.VariedadCafeId != excludeVariedadCafeId.Value),
            ct);

    public Task AddAsync(VariedadCafe variedadCafe, CancellationToken ct)
    {
        db.Set<VariedadCafe>().Add(variedadCafe);
        return Task.CompletedTask;
    }
}
