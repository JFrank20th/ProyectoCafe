using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class CompraCafeRepository(ProyectoCafeDbContext db) : ICompraCafeRepository
{
    public async Task<IReadOnlyList<CompraCafe>> ListAsync(
        CompraCafeFiltro? filtro,
        CancellationToken ct)
    {
        IQueryable<CompraCafe> query = db.Set<CompraCafe>().AsNoTracking();

        if (filtro is not null)
        {
            if (filtro.NumeroCompra.HasValue)
            {
                query = query.Where(x => x.NumeroCompra == filtro.NumeroCompra.Value);
            }

            if (filtro.CaficultorId.HasValue)
            {
                query = query.Where(x => x.CaficultorId == filtro.CaficultorId.Value);
            }

            if (filtro.TipoCompraCafeId.HasValue)
            {
                query = query.Where(x => x.TipoCompraCafeId == filtro.TipoCompraCafeId.Value);
            }

            if (filtro.Estado.HasValue)
            {
                query = query.Where(x => (int)x.Estado == filtro.Estado.Value);
            }

            if (filtro.FechaDesde.HasValue)
            {
                var desde = filtro.FechaDesde.Value.Date;
                query = query.Where(x => x.FechaCompra >= desde);
            }

            if (filtro.FechaHasta.HasValue)
            {
                var hasta = filtro.FechaHasta.Value.Date.AddDays(1);
                query = query.Where(x => x.FechaCompra < hasta);
            }
        }

        return await query
            .OrderByDescending(x => x.FechaCompra)
            .ThenByDescending(x => x.NumeroCompra)
            .ToListAsync(ct);
    }

    public Task<CompraCafe?> FindAsync(int compraCafeId, CancellationToken ct)
    {
        return db.Set<CompraCafe>()
            .Include(x => x.Caficultor)
            .Include(x => x.TipoCompraCafe)
            .Include(x => x.VariedadCafe)
            .Include(x => x.Incentivos)
                .ThenInclude(x => x.IncentivoCompraCafe)
            .Include(x => x.Secados)
            .Include(x => x.Inventario)
            .Include(x => x.MovimientosInventario)
                .ThenInclude(x => x.LoteCafe)
            .Include(x => x.Eventos)
            .FirstOrDefaultAsync(x => x.CompraCafeId == compraCafeId, ct);
    }

    public async Task<int> GetNextNumeroAsync(CancellationToken ct)
    {
        var last = await db.Set<CompraCafe>()
            .OrderByDescending(x => x.NumeroCompra)
            .Select(x => (int?)x.NumeroCompra)
            .FirstOrDefaultAsync(ct);

        return (last ?? 0) + 1;
    }

    public Task AddAsync(CompraCafe compraCafe, CancellationToken ct)
    {
        db.Set<CompraCafe>().Add(compraCafe);
        return Task.CompletedTask;
    }
}
