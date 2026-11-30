using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Abstractions.Persistence;

public interface IIncentivoCompraCafeRepository
{
    Task<IReadOnlyList<IncentivoCompraCafe>> ListAsync(CancellationToken ct);

    Task<IncentivoCompraCafe?> FindAsync(int incentivoCompraCafeId, CancellationToken ct);

    Task<bool> CodigoExistsAsync(
        string codigo,
        int? excludeIncentivoCompraCafeId,
        CancellationToken ct);

    Task<bool> NombreExistsAsync(
        string nombre,
        int? excludeIncentivoCompraCafeId,
        CancellationToken ct);

    Task AddAsync(IncentivoCompraCafe incentivoCompraCafe, CancellationToken ct);
}
