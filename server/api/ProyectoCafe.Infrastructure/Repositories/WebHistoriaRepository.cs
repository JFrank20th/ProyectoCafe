using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Web.Abstractions;
using ProyectoCafe.Domain.Entities.Web;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class WebHistoriaRepository(ProyectoCafeDbContext db) : IWebHistoriaRepository
{
    private readonly ProyectoCafeDbContext _db = db;

    public async Task<(IReadOnlyList<ArticuloHistoria> Items, int Total)> ListPublicAsync(
        PublicStoryFilter filter,
        DateTime now,
        CancellationToken ct)
    {
        IQueryable<ArticuloHistoria> query = _db.ArticulosHistoria
            .AsNoTracking()
            .Where(h => h.Estado == EstadoContenidoPublico.Publicado &&
                        (h.PublicadoEn == null || h.PublicadoEn <= now));

        if (!string.IsNullOrWhiteSpace(filter.Categoria))
        {
            var category = filter.Categoria;
            query = query.Where(h => h.Categoria == category);
        }

        if (!string.IsNullOrWhiteSpace(filter.Tag))
        {
            var tagToken = $"\"{filter.Tag}\"";
            query = query.Where(h => h.Tags.Contains(tagToken));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(h => h.Destacado)
            .ThenByDescending(h => h.PublicadoEn)
            .ThenByDescending(h => h.CreadoEn)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<IReadOnlyList<ArticuloHistoria>> ListAdminAsync(CancellationToken ct) =>
        await _db.ArticulosHistoria
            .AsNoTracking()
            .OrderByDescending(h => h.CreadoEn)
            .ToListAsync(ct);

    public Task<ArticuloHistoria?> FindPublicBySlugAsync(
        string slug,
        DateTime now,
        CancellationToken ct) =>
        _db.ArticulosHistoria
            .AsNoTracking()
            .FirstOrDefaultAsync(
                h => h.Slug == slug &&
                     h.Estado == EstadoContenidoPublico.Publicado &&
                     (h.PublicadoEn == null || h.PublicadoEn <= now),
                ct);

    public Task<ArticuloHistoria?> FindByIdAsync(int id, CancellationToken ct) =>
        _db.ArticulosHistoria.FirstOrDefaultAsync(h => h.ArticuloHistoriaId == id, ct);

    public Task<bool> SlugExistsAsync(string slug, int? excludeId, CancellationToken ct) =>
        _db.ArticulosHistoria.AnyAsync(
            h => h.Slug == slug &&
                 (!excludeId.HasValue || h.ArticuloHistoriaId != excludeId.Value),
            ct);

    public Task AddAsync(ArticuloHistoria historia, CancellationToken ct)
    {
        _db.ArticulosHistoria.Add(historia);
        return Task.CompletedTask;
    }

    public void Remove(ArticuloHistoria historia) => _db.ArticulosHistoria.Remove(historia);
}
