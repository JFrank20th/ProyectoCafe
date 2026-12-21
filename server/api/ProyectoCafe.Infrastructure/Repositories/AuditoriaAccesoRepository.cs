using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class AuditoriaAccesoRepository(ProyectoCafeDbContext db) : IAuditoriaAccesoRepository
{
    private readonly ProyectoCafeDbContext _db = db;

    public Task AddAsync(AuditoriaAcceso registro, CancellationToken ct)
    {
        _db.AuditoriaAccesos.Add(registro);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<AuditoriaRecienteRow>> ListRecentAsync(
        int take,
        CancellationToken ct)
    {
        var rows = await (
                from auditoria in _db.AuditoriaAccesos.AsNoTracking()
                join usuario in _db.Usuarios
                    on auditoria.ActorUsuarioId equals (int?)usuario.UsuarioId into actores
                from actor in actores.DefaultIfEmpty()
                orderby auditoria.CreadoEn descending, auditoria.AuditoriaAccesoId descending
                select new
                {
                    auditoria.AuditoriaAccesoId,
                    ActorEmail = actor != null ? actor.Email : null,
                    ActorNombre = actor != null ? actor.Nombre : null,
                    auditoria.Accion,
                    auditoria.Entidad,
                    auditoria.EntidadId,
                    auditoria.Resumen,
                    auditoria.CreadoEn,
                })
            .Take(take)
            .ToListAsync(ct);

        return rows
            .Select(row => new AuditoriaRecienteRow(
                row.AuditoriaAccesoId,
                row.ActorEmail,
                row.ActorNombre,
                row.Accion,
                row.Entidad,
                row.EntidadId,
                row.Resumen,
                row.CreadoEn))
            .ToArray();
    }
}
