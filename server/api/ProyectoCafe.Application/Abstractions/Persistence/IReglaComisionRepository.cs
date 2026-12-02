using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Abstractions.Persistence;

public interface IReglaComisionRepository
{
    Task<IReadOnlyList<ReglaComision>> ListAsync(CancellationToken ct);

    Task<ReglaComision?> FindAsync(int reglaComisionId, CancellationToken ct);

    /// <summary>
    /// Indica si otra regla activa con el mismo nombre se cruza con la vigencia
    /// indicada. Las reglas se agrupan por nombre: representan el historial de
    /// una misma regla.
    /// </summary>
    Task<bool> ExisteSolapamientoAsync(
        string nombre,
        DateTime vigenteDesde,
        DateTime? vigenteHasta,
        int? excludeReglaComisionId,
        CancellationToken ct);

    Task AddAsync(ReglaComision regla, CancellationToken ct);
}
