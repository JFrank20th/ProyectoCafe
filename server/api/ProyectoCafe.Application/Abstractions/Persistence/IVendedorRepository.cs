using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Abstractions.Persistence;

public interface IVendedorRepository
{
    Task<IReadOnlyList<Vendedor>> ListAsync(CancellationToken ct);

    Task<Vendedor?> FindAsync(int vendedorId, CancellationToken ct);

    Task<bool> NombreExistsAsync(
        string nombre,
        int? excludeVendedorId,
        CancellationToken ct);

    Task<bool> TieneVentasAsync(int vendedorId, CancellationToken ct);

    Task<bool> ReglaAsignadaAsync(int reglaComisionId, CancellationToken ct);

    Task AddAsync(Vendedor vendedor, CancellationToken ct);
}
