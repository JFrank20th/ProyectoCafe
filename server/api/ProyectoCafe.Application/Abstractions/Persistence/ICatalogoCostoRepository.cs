using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Abstractions.Persistence;

public interface ICatalogoCostoRepository
{
    Task<ParametroCosteo?> GetParametrosAsync(CancellationToken ct);

    Task AddParametrosAsync(ParametroCosteo parametros, CancellationToken ct);
}
