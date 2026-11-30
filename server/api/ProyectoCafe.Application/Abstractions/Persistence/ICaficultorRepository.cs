using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Abstractions.Persistence;

public interface ICaficultorRepository
{
    Task<IReadOnlyList<Caficultor>> ListAsync(CancellationToken ct);

    Task<Caficultor?> FindAsync(int caficultorId, CancellationToken ct);

    Task<bool> NumeroIdentificacionExistsAsync(
        string numeroIdentificacion,
        int? excludeCaficultorId,
        CancellationToken ct);

    Task AddAsync(Caficultor caficultor, CancellationToken ct);
}
