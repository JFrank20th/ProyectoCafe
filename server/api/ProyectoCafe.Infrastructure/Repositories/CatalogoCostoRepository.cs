using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class CatalogoCostoRepository(ProyectoCafeDbContext db) : ICatalogoCostoRepository
{
    private readonly ProyectoCafeDbContext _db = db;

    public Task<ParametroCosteo?> GetParametrosAsync(CancellationToken ct) =>
        _db.ParametrosCosteo.FirstOrDefaultAsync(
            p => p.ParametroCosteoId == ParametroCosteo.FilaUnicaId,
            ct);

    public Task AddParametrosAsync(ParametroCosteo parametros, CancellationToken ct)
    {
        _db.ParametrosCosteo.Add(parametros);
        return Task.CompletedTask;
    }
}
