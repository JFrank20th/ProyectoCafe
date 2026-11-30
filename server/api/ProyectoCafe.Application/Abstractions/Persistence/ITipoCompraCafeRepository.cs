using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Abstractions.Persistence;

public interface ITipoCompraCafeRepository
{
    Task<IReadOnlyList<TipoCompraCafe>> ListAsync(CancellationToken ct);

    Task<TipoCompraCafe?> FindAsync(int tipoCompraCafeId, CancellationToken ct);

    Task<bool> CodigoExistsAsync(
        string codigo,
        int? excludeTipoCompraCafeId,
        CancellationToken ct);

    Task<bool> NombreExistsAsync(
        string nombre,
        int? excludeTipoCompraCafeId,
        CancellationToken ct);

    Task AddAsync(TipoCompraCafe tipoCompraCafe, CancellationToken ct);
}
