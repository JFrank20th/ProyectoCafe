using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Web.Abstractions;
using ProyectoCafe.Domain.Entities.Web;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class WebRecursoMultimediaRepository(ProyectoCafeDbContext db) : IWebRecursoMultimediaRepository
{
    private readonly ProyectoCafeDbContext _db = db;

    public Task AddRangeAsync(
        IReadOnlyCollection<RecursoMultimedia> recursos,
        CancellationToken ct)
    {
        _db.RecursosMultimedia.AddRange(recursos);
        return Task.CompletedTask;
    }

    public Task<RecursoMultimedia?> FindByIdAsync(int id, CancellationToken ct) =>
        _db.RecursosMultimedia.FirstOrDefaultAsync(r => r.RecursoMultimediaId == id, ct);

    public async Task<IReadOnlyList<RecursoMultimedia>> ListByPrefixAsync(
        string prefix,
        CancellationToken ct) =>
        await _db.RecursosMultimedia
            .Where(r => r.BlobName.StartsWith(prefix))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<RecursoMultimedia>> ListAsync(
        int take,
        CancellationToken ct) =>
        await _db.RecursosMultimedia
            .AsNoTracking()
            .OrderByDescending(r => r.CreadoEn)
            .Take(take)
            .ToListAsync(ct);

    public void RemoveRange(IEnumerable<RecursoMultimedia> recursos) =>
        _db.RecursosMultimedia.RemoveRange(recursos);
}
