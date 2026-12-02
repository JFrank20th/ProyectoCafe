using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class ReglaComisionRepository(ProyectoCafeDbContext db) : IReglaComisionRepository
{
    public async Task<IReadOnlyList<ReglaComision>> ListAsync(CancellationToken ct)
    {
        return await db.Set<ReglaComision>()
            .AsNoTracking()
            .OrderBy(x => x.Nombre)
            .ThenByDescending(x => x.VigenteDesde)
            .ToListAsync(ct);
    }

    public Task<ReglaComision?> FindAsync(int reglaComisionId, CancellationToken ct)
    {
        return db.Set<ReglaComision>()
            .FirstOrDefaultAsync(x => x.ReglaComisionId == reglaComisionId, ct);
    }

    public async Task<bool> ExisteSolapamientoAsync(
        string nombre,
        DateTime vigenteDesde,
        DateTime? vigenteHasta,
        int? excludeReglaComisionId,
        CancellationToken ct)
    {
        var desde = vigenteDesde.Date;
        var hasta = vigenteHasta?.Date;

        var reglas = await db.Set<ReglaComision>()
            .AsNoTracking()
            .Where(x => x.Nombre == nombre &&
                        x.Estado == EstadoCatalogoCafe.Activo &&
                        (!excludeReglaComisionId.HasValue ||
                         x.ReglaComisionId != excludeReglaComisionId.Value))
            .ToListAsync(ct);

        return reglas.Any(regla =>
        {
            var otraDesde = regla.VigenteDesde.Date;
            var otraHasta = regla.VigenteHasta?.Date;

            // Dos intervalos se cruzan cuando cada uno empieza antes de que
            // termine el otro. Un extremo nulo representa vigencia abierta.
            var empiezaAntesDeTerminarOtra = hasta is null || otraDesde <= hasta;
            var otraEmpiezaAntesDeTerminar = otraHasta is null || desde <= otraHasta;

            return empiezaAntesDeTerminarOtra && otraEmpiezaAntesDeTerminar;
        });
    }

    public Task AddAsync(ReglaComision regla, CancellationToken ct)
    {
        db.Set<ReglaComision>().Add(regla);
        return Task.CompletedTask;
    }
}
