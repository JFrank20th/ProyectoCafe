using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.Web.Abstractions;
using ProyectoCafe.Application.Web.Dtos;
using ProyectoCafe.Domain.Entities.Web;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class WebPedidoRepository(ProyectoCafeDbContext db) : IWebPedidoRepository
{
    private readonly ProyectoCafeDbContext _db = db;

    public Task<PedidoPublico?> FindByIdempotencyKeyAsync(
        string key,
        CancellationToken ct) =>
        _db.PedidosPublicos
            .AsNoTracking()
            .Include(p => p.Items)
            .FirstOrDefaultAsync(p => p.IdempotencyKey == key, ct);

    public Task<PedidoPublico?> FindByCodigoAsync(
        string codigo,
        CancellationToken ct) =>
        _db.PedidosPublicos
            .AsNoTracking()
            .Include(p => p.Items)
            .FirstOrDefaultAsync(p => p.CodigoPublico == codigo, ct);

    public Task<PedidoPublico?> FindByIdAsync(int id, CancellationToken ct) =>
        _db.PedidosPublicos
            .Include(p => p.Items)
            .Include(p => p.Eventos)
            .FirstOrDefaultAsync(p => p.PedidoPublicoId == id, ct);

    public Task<bool> CodigoExistsAsync(string codigo, CancellationToken ct) =>
        _db.PedidosPublicos.AnyAsync(p => p.CodigoPublico == codigo, ct);

    public Task<bool> AnyByVentaIdAsync(
        int ventaId,
        int? excludePedidoId,
        CancellationToken ct) =>
        _db.PedidosPublicos.AnyAsync(
            p => p.VentaId == ventaId &&
                 (!excludePedidoId.HasValue || p.PedidoPublicoId != excludePedidoId.Value),
            ct);

    public async Task<(IReadOnlyList<PedidoPublico> Items, int Total)> ListAdminAsync(
        AdminOrderFilter filter,
        CancellationToken ct)
    {
        IQueryable<PedidoPublico> query = _db.PedidosPublicos.AsNoTracking();

        if (filter.Estado.HasValue)
        {
            query = query.Where(p => p.Estado == filter.Estado.Value);
        }

        if (filter.EstadoPago.HasValue)
        {
            query = query.Where(p => p.EstadoPago == filter.EstadoPago.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Codigo))
        {
            var codigo = filter.Codigo;
            query = query.Where(p => p.CodigoPublico.Contains(codigo));
        }

        if (filter.FechaDesde.HasValue)
        {
            var desde = BusinessTime.ToUtcStartOfBusinessDay(filter.FechaDesde.Value);
            query = query.Where(p => p.CreadoEn >= desde);
        }

        if (filter.FechaHasta.HasValue)
        {
            var hasta = BusinessTime.ToUtcEndOfBusinessDayExclusive(filter.FechaHasta.Value);
            query = query.Where(p => p.CreadoEn < hasta);
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(p => p.CreadoEn)
            .ThenByDescending(p => p.PedidoPublicoId)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public Task AddAsync(PedidoPublico pedido, CancellationToken ct)
    {
        _db.PedidosPublicos.Add(pedido);
        return Task.CompletedTask;
    }
}
