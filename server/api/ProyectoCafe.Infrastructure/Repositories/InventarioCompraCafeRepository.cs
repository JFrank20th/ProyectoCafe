using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class InventarioCompraCafeRepository(ProyectoCafeDbContext db)
    : IInventarioCompraCafeRepository
{
    public async Task<IReadOnlyList<InventarioCompraCafe>> ListAsync(
        InventarioCompraCafeFiltro? filtro,
        CancellationToken ct)
    {
        IQueryable<InventarioCompraCafe> query = db.Set<InventarioCompraCafe>()
            .AsNoTracking()
            .Include(x => x.CompraCafe)
                .ThenInclude(x => x!.Secados)
            .Include(x => x.CompraCafe)
                .ThenInclude(x => x!.MovimientosInventario);

        if (filtro is not null)
        {
            if (filtro.NumeroCompra.HasValue)
            {
                query = query.Where(x =>
                    x.CompraCafe!.NumeroCompra == filtro.NumeroCompra.Value);
            }

            if (filtro.CaficultorId.HasValue)
            {
                query = query.Where(x =>
                    x.CompraCafe!.CaficultorId == filtro.CaficultorId.Value);
            }

            if (filtro.VariedadCafeId.HasValue)
            {
                query = query.Where(x =>
                    x.CompraCafe!.VariedadCafeId == filtro.VariedadCafeId.Value);
            }

            if (filtro.TipoCompraCafeId.HasValue)
            {
                query = query.Where(x =>
                    x.CompraCafe!.TipoCompraCafeId == filtro.TipoCompraCafeId.Value);
            }

            if (filtro.SoloDisponibles == true)
            {
                query = query.Where(x =>
                    x.PesoDisponibleKg > InventarioCompraCafeReglas.ToleranciaKg);
            }
        }

        return await query
            .OrderBy(x => x.CompraCafe!.FechaCompra)
            .ThenBy(x => x.CompraCafe!.NumeroCompra)
            .ToListAsync(ct);
    }

    public Task<InventarioCompraCafe?> FindByCompraIdAsync(
        int compraCafeId,
        CancellationToken ct)
    {
        return db.Set<InventarioCompraCafe>()
            .Include(x => x.CompraCafe)
                .ThenInclude(x => x!.Secados)
            .Include(x => x.CompraCafe)
                .ThenInclude(x => x!.MovimientosInventario)
            .Include(x => x.CompraCafe)
                .ThenInclude(x => x!.Eventos)
            .FirstOrDefaultAsync(x => x.CompraCafeId == compraCafeId, ct);
    }

    public async Task<IReadOnlyList<MovimientoInventarioCompraCafe>> ListMovimientosAsync(
        int compraCafeId,
        CancellationToken ct)
    {
        return await db.Set<MovimientoInventarioCompraCafe>()
            .AsNoTracking()
            .Where(x => x.CompraCafeId == compraCafeId)
            .OrderBy(x => x.FechaMovimiento)
            .ThenBy(x => x.MovimientoInventarioCompraCafeId)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<MovimientoInventarioCompraCafe>> ListConsumosLoteAsync(
        int loteCafeId,
        CancellationToken ct)
    {
        return await db.Set<MovimientoInventarioCompraCafe>()
            .Include(x => x.CompraCafe!)
                .ThenInclude(x => x.Inventario)
            .Where(x =>
                x.LoteCafeId == loteCafeId &&
                x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote &&
                x.ConsumoVigente)
            .OrderBy(x => x.MovimientoInventarioCompraCafeId)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<MovimientoInventarioCompraCafe>>
        ListConsumosVigentesLoteForUpdateAsync(
            int loteCafeId,
            CancellationToken ct)
    {
        return await db.Set<MovimientoInventarioCompraCafe>()
            .Include(x => x.CompraCafe!)
                .ThenInclude(x => x.Inventario)
            .Where(x =>
                x.LoteCafeId == loteCafeId &&
                x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote &&
                x.ConsumoVigente)
            .OrderBy(x => x.MovimientoInventarioCompraCafeId)
            .ToListAsync(ct);
    }

    public Task AddMovimientoAsync(
        MovimientoInventarioCompraCafe movimiento,
        CancellationToken ct)
    {
        db.Set<MovimientoInventarioCompraCafe>().Add(movimiento);
        return Task.CompletedTask;
    }

    public Task AddMovimientosAsync(
        IReadOnlyCollection<MovimientoInventarioCompraCafe> movimientos,
        CancellationToken ct)
    {
        if (movimientos.Count > 0)
        {
            db.Set<MovimientoInventarioCompraCafe>().AddRange(movimientos);
        }

        return Task.CompletedTask;
    }

    public Task AddEdicionConsumoLoteAsync(
        EdicionConsumoLote edicion,
        CancellationToken ct)
    {
        db.Set<EdicionConsumoLote>().Add(edicion);
        return Task.CompletedTask;
    }

    public Task AddEdicionConsumoLoteDetallesAsync(
        IReadOnlyCollection<EdicionConsumoLoteDetalle> detalles,
        CancellationToken ct)
    {
        if (detalles.Count > 0)
        {
            db.Set<EdicionConsumoLoteDetalle>().AddRange(detalles);
        }

        return Task.CompletedTask;
    }

    public Task AddAsync(InventarioCompraCafe inventario, CancellationToken ct)
    {
        db.Set<InventarioCompraCafe>().Add(inventario);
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

        await db.Set<CompraCafe>()
            .FromSql($"""
                SELECT *
                FROM [Compras].[ComprasCafe] WITH (XLOCK, HOLDLOCK)
                WHERE [CompraCafeId] = {compraCafeId}
                """)
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<int>> ListConsumoCompraIdsLoteAsync(
        int loteCafeId,
        CancellationToken ct)
    {
        return await db.Set<MovimientoInventarioCompraCafe>()
            .AsNoTracking()
            .Where(x =>
                x.LoteCafeId == loteCafeId &&
                x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote &&
                x.ConsumoVigente)
            .Select(x => x.CompraCafeId)
            .Distinct()
            .ToListAsync(ct);
    }
}
