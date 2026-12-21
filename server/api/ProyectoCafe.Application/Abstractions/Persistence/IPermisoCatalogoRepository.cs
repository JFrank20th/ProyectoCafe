using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Abstractions.Persistence;

public interface IPermisoCatalogoRepository
{
    Task<IReadOnlyList<PermisoCatalogo>> ListAsync(CancellationToken ct);

    /// <summary>
    /// Marca como revisados los permisos indicados que aún estén pendientes.
    /// No guarda cambios: la transacción la confirma el caso de uso junto con
    /// el registro de auditoría.
    /// </summary>
    Task<int> MarkReviewedAsync(
        IReadOnlyCollection<(string Modulo, string Accion)> permissions,
        DateTime reviewedAt,
        CancellationToken ct);
}
