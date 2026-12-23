using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Web.Abstractions;
using ProyectoCafe.Domain.Entities.Web;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class WebProductoRepository(ProyectoCafeDbContext db) : IWebProductoRepository
{
    private readonly ProyectoCafeDbContext _db = db;

    public async Task<(IReadOnlyList<ProductoPublico> Items, int Total)> ListPublicAsync(
        PublicProductFilter filter,
        CancellationToken ct)
    {
        IQueryable<ProductoPublico> query = _db.ProductosPublicos
            .AsNoTracking()
            .Include(p => p.Variantes)
            .Where(p => p.Estado == EstadoContenidoPublico.Publicado);

        if (filter.Proceso.HasValue)
        {
            query = query.Where(p => p.Proceso == filter.Proceso.Value);
        }

        if (filter.Destacado.HasValue)
        {
            query = query.Where(p => p.Destacado == filter.Destacado.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Busqueda))
        {
            var search = filter.Busqueda;
            query = query.Where(p =>
                p.Nombre.Contains(search) ||
                (p.Resumen != null && p.Resumen.Contains(search)) ||
                (p.NotasCata != null && p.NotasCata.Contains(search)) ||
                (p.Region != null && p.Region.Contains(search)));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(p => p.Destacado)
            .ThenBy(p => p.Orden)
            .ThenBy(p => p.Nombre)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<IReadOnlyList<ProductoPublico>> ListAdminAsync(CancellationToken ct) =>
        await _db.ProductosPublicos
            .AsNoTracking()
            .Include(p => p.Variantes)
            .OrderBy(p => p.Orden)
            .ThenBy(p => p.Nombre)
            .ToListAsync(ct);

    public Task<ProductoPublico?> FindPublicBySlugAsync(string slug, CancellationToken ct) =>
        _db.ProductosPublicos
            .AsNoTracking()
            .Include(p => p.Variantes)
            .FirstOrDefaultAsync(
                p => p.Slug == slug && p.Estado == EstadoContenidoPublico.Publicado,
                ct);

    public Task<ProductoPublico?> FindByIdAsync(int id, CancellationToken ct) =>
        _db.ProductosPublicos
            .Include(p => p.Variantes)
            .FirstOrDefaultAsync(p => p.ProductoPublicoId == id, ct);

    public Task<bool> SlugExistsAsync(string slug, int? excludeId, CancellationToken ct) =>
        _db.ProductosPublicos.AnyAsync(
            p => p.Slug == slug &&
                 (!excludeId.HasValue || p.ProductoPublicoId != excludeId.Value),
            ct);

    public Task AddAsync(ProductoPublico producto, CancellationToken ct)
    {
        _db.ProductosPublicos.Add(producto);
        return Task.CompletedTask;
    }

    public void Remove(ProductoPublico producto) => _db.ProductosPublicos.Remove(producto);

    public void RemoveVariant(ProductoPublicoVariante variant) =>
        _db.ProductosPublicoVariantes.Remove(variant);

    public Task<ProductoPublicoVariante?> FindVariantBySlugAsync(
        string slug,
        int presentacionGramos,
        MoliendaPublica molienda,
        CancellationToken ct) =>
        _db.ProductosPublicoVariantes
            .AsNoTracking()
            .Include(v => v.ProductoPublico)
            .FirstOrDefaultAsync(
                v => v.ProductoPublico!.Slug == slug &&
                     v.PresentacionGramos == presentacionGramos &&
                     v.Molienda == molienda,
                ct);

    public Task<ProductoPublicoVariante?> FindVariantForUpdateAsync(
        int variantId,
        CancellationToken ct) =>
        _db.ProductosPublicoVariantes
            .Include(v => v.ProductoPublico)
            .FirstOrDefaultAsync(v => v.ProductoPublicoVarianteId == variantId, ct);

    public async Task LockVariantAsync(int variantId, CancellationToken ct)
    {
        if (!_db.Database.IsRelational() ||
            string.Equals(
                _db.Database.ProviderName,
                "Microsoft.EntityFrameworkCore.InMemory",
                StringComparison.Ordinal))
        {
            return;
        }

        await _db.ProductosPublicoVariantes
            .FromSql($"""
                SELECT *
                FROM [Web].[ProductosPublicoVariantes] WITH (UPDLOCK, ROWLOCK)
                WHERE [ProductoPublicoVarianteId] = {variantId}
                """)
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);
    }

    public Task<bool> AnyOrderItemForProductAsync(int productoId, CancellationToken ct) =>
        _db.PedidosPublicosItems
            .AsNoTracking()
            .AnyAsync(
                item => item.ProductoPublicoVarianteId != null &&
                        _db.ProductosPublicoVariantes.Any(v =>
                            v.ProductoPublicoVarianteId == item.ProductoPublicoVarianteId &&
                            v.ProductoPublicoId == productoId),
                ct);

    public Task<bool> AnyOrderItemForVariantAsync(int variantId, CancellationToken ct) =>
        _db.PedidosPublicosItems
            .AsNoTracking()
            .AnyAsync(item => item.ProductoPublicoVarianteId == variantId, ct);
}
