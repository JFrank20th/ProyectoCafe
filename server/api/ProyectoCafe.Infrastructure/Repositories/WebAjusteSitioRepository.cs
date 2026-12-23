using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Web.Abstractions;
using ProyectoCafe.Domain.Entities.Web;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class WebAjusteSitioRepository(ProyectoCafeDbContext db) : IWebAjusteSitioRepository
{
    private readonly ProyectoCafeDbContext _db = db;

    public Task<AjusteSitio?> FindAsync(CancellationToken ct) =>
        _db.AjustesSitio.FirstOrDefaultAsync(a => a.AjusteSitioId == AjusteSitio.FilaUnicaId, ct);

    public Task AddAsync(AjusteSitio ajuste, CancellationToken ct)
    {
        _db.AjustesSitio.Add(ajuste);
        return Task.CompletedTask;
    }
}
