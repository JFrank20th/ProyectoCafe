using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class VendedorRepository(ProyectoCafeDbContext db) : IVendedorRepository
{
    public async Task<IReadOnlyList<Vendedor>> ListAsync(CancellationToken ct)
    {
        return await db.Set<Vendedor>()
            .AsNoTracking()
            .Include(x => x.ReglaComision)
            .OrderBy(x => x.Nombre)
            .ToListAsync(ct);
    }

    public Task<Vendedor?> FindAsync(int vendedorId, CancellationToken ct)
    {
        return db.Set<Vendedor>()
            .Include(x => x.ReglaComision)
            .FirstOrDefaultAsync(x => x.VendedorId == vendedorId, ct);
    }

    public async Task<bool> NombreExistsAsync(
        string nombre,
        int? excludeVendedorId,
        CancellationToken ct)
    {
        return await db.Set<Vendedor>().AnyAsync(
            x => x.Nombre == nombre &&
                 (!excludeVendedorId.HasValue || x.VendedorId != excludeVendedorId.Value),
            ct);
    }

    public Task<bool> TieneVentasAsync(int vendedorId, CancellationToken ct) =>
        db.Set<Venta>().AnyAsync(x => x.VendedorId == vendedorId, ct);

    public Task<bool> ReglaAsignadaAsync(int reglaComisionId, CancellationToken ct) =>
        db.Set<Vendedor>().AnyAsync(
            x => x.ReglaComisionId == reglaComisionId &&
                 x.Estado != EstadoCatalogoCafe.Eliminado,
            ct);

    public Task AddAsync(Vendedor vendedor, CancellationToken ct)
    {
        db.Set<Vendedor>().Add(vendedor);
        return Task.CompletedTask;
    }
}
