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
            .Include(x => x.Secados)
            .OrderBy(x => x.FechaCompra)
            .ThenBy(x => x.NumeroCompra)
            .ToListAsync(ct);
    }

    public Task<CompraCafe?> FindAsync(int compraCafeId, CancellationToken ct)
    {
        return db.Set<CompraCafe>()
            .Include(x => x.Caficultor)
            .Include(x => x.TipoCompraCafe)
            .Include(x => x.VariedadCafe)
            .Include(x => x.Incentivos)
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

    public async Task LockCompraAsync(int compraCafeId, CancellationToken ct)
    {
        if (string.Equals(
                db.Database.ProviderName,
                "Microsoft.EntityFrameworkCore.InMemory",
                StringComparison.Ordinal))
        {
            return;
        }

        // XLOCK + HOLDLOCK mantiene un bloqueo exclusivo sobre la clave de la
        // compra hasta el fin de la transacción. Así se impide que otra
        // transacción inserte un consumo/secado o valide una FK contra esta
        // compra entre la verificación de dependencias y el DELETE en cascada.
        await db.Set<CompraCafe>()
            .FromSql($"""
                SELECT *
                FROM [Compras].[ComprasCafe] WITH (XLOCK, HOLDLOCK)
                WHERE [CompraCafeId] = {compraCafeId}
                """)
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);
    }

    public async Task<bool> TieneCostosLoteAsync(int compraCafeId, CancellationToken ct)
    {
        var tieneCostoLegado = await db.Set<CostoLote>().AnyAsync(
            costo =>
                costo.MovimientoInventarioCompraCafeId != null &&
                costo.MovimientoInventarioCompraCafe != null &&
                costo.MovimientoInventarioCompraCafe.CompraCafeId == compraCafeId,
            ct);

        return tieneCostoLegado ||
               await db.Set<CostoLoteMateriaPrimaDetalle>().AnyAsync(
                   detalle => detalle.CompraCafeId == compraCafeId,
                   ct);
    }

    public void Remove(CompraCafe compraCafe)
    {
        // Se eliminan explícitamente los dependientes cargados para respetar
        // las FKs Restrict entre movimientos y secados antes de borrar la compra.
        if (compraCafe.MovimientosInventario.Count > 0)
        {
            db.Set<MovimientoInventarioCompraCafe>().RemoveRange(
                compraCafe.MovimientosInventario);
        }

        if (compraCafe.Secados.Count > 0)
        {
            db.Set<SecadoCompraCafe>().RemoveRange(compraCafe.Secados);
        }

        if (compraCafe.Incentivos.Count > 0)
        {
            db.Set<CompraCafeIncentivo>().RemoveRange(compraCafe.Incentivos);
        }

        if (compraCafe.Eventos.Count > 0)
        {
            db.Set<CompraCafeEvento>().RemoveRange(compraCafe.Eventos);
        }

        if (compraCafe.Inventario is not null)
        {
            db.Set<InventarioCompraCafe>().Remove(compraCafe.Inventario);
        }

        db.Set<CompraCafe>().Remove(compraCafe);
    }
}
