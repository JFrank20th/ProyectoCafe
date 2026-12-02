using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class ComisionVentaRepository(ProyectoCafeDbContext db) : IComisionVentaRepository
{
    public async Task<IReadOnlyList<ComisionVenta>> ListAsync(
        ComisionVentaFiltro filtro,
        CancellationToken ct)
    {
        IQueryable<ComisionVenta> query = db.Set<ComisionVenta>()
            .AsNoTracking()
            .Include(x => x.Venta)
            .Include(x => x.Vendedor);

        if (filtro.VendedorId.HasValue)
        {
            query = query.Where(x => x.VendedorId == filtro.VendedorId.Value);
        }

        if (filtro.EstadoComision.HasValue)
        {
            query = query.Where(x =>
                (int)x.EstadoComision == filtro.EstadoComision.Value);
        }

        if (filtro.FechaDesde.HasValue)
        {
            query = query.Where(x => x.FechaCalculo >= filtro.FechaDesde.Value);
        }

        if (filtro.FechaHasta.HasValue)
        {
            var hasta = filtro.FechaHasta.Value.Date.AddDays(1);
            query = query.Where(x => x.FechaCalculo < hasta);
        }

        return await query
            .OrderByDescending(x => x.FechaCalculo)
            .ThenByDescending(x => x.ComisionVentaId)
            .ToListAsync(ct);
    }

    public Task<ComisionVenta?> FindAsync(int comisionVentaId, CancellationToken ct)
    {
        return db.Set<ComisionVenta>()
            .Include(x => x.Venta)
            .Include(x => x.Vendedor)
            .FirstOrDefaultAsync(x => x.ComisionVentaId == comisionVentaId, ct);
    }

    public Task<ComisionVenta?> FindByVentaAsync(int ventaId, CancellationToken ct)
    {
        return db.Set<ComisionVenta>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.VentaId == ventaId, ct);
    }

    public Task AddAsync(ComisionVenta comision, CancellationToken ct)
    {
        db.Set<ComisionVenta>().Add(comision);
        return Task.CompletedTask;
    }
}
