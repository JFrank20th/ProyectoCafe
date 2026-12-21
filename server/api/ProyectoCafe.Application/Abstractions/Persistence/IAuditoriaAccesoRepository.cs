using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Abstractions.Persistence;

public sealed record AuditoriaRecienteRow(
    long AuditoriaAccesoId,
    string? ActorEmail,
    string? ActorNombre,
    string Accion,
    string Entidad,
    string? EntidadId,
    string Resumen,
    DateTime CreadoEn);

public interface IAuditoriaAccesoRepository
{
    Task AddAsync(AuditoriaAcceso registro, CancellationToken ct);

    Task<IReadOnlyList<AuditoriaRecienteRow>> ListRecentAsync(int take, CancellationToken ct);
}
