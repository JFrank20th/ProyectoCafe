using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class CatalogoCostoRepository(ProyectoCafeDbContext db) : ICatalogoCostoRepository
{
    private readonly ProyectoCafeDbContext _db = db;

    public async Task<IReadOnlyList<ConceptoCosto>> ListConceptosAsync(CancellationToken ct) =>
        await _db.ConceptosCosto
            .AsNoTracking()
            .Where(c => c.Estado != EstadoCatalogoCafe.Eliminado)
            .OrderBy(c => c.Orden)
            .ThenBy(c => c.Nombre)
            .ToListAsync(ct);

    public Task<ConceptoCosto?> FindConceptoAsync(
        int conceptoCostoId,
        CancellationToken ct) =>
        _db.ConceptosCosto.FirstOrDefaultAsync(
            c => c.ConceptoCostoId == conceptoCostoId &&
                 c.Estado != EstadoCatalogoCafe.Eliminado,
            ct);

    public Task<bool> ConceptoCodigoExistsAsync(
        string codigo,
        int? excludeConceptoCostoId,
        CancellationToken ct) =>
        _db.ConceptosCosto.AnyAsync(
            c => c.Codigo == codigo &&
                 (!excludeConceptoCostoId.HasValue ||
                  c.ConceptoCostoId != excludeConceptoCostoId.Value),
            ct);

    public async Task<IReadOnlyList<string>> ListConceptoCodigosAsync(CancellationToken ct) =>
        await _db.ConceptosCosto
            .AsNoTracking()
            .Select(c => c.Codigo)
            .ToListAsync(ct);

    public Task AddConceptoAsync(ConceptoCosto concepto, CancellationToken ct)
    {
        _db.ConceptosCosto.Add(concepto);
        return Task.CompletedTask;
    }

    public Task<bool> ConceptoTieneTarifasAsync(
        int conceptoCostoId,
        CancellationToken ct) =>
        _db.TarifasConcepto.AnyAsync(
            t => t.ConceptoCostoId == conceptoCostoId &&
                 t.Estado != EstadoCatalogoCafe.Eliminado,
            ct);

    public Task<bool> ConceptoTieneCostosAsociadosAsync(
        int conceptoCostoId,
        CancellationToken ct) =>
        _db.CostosLote.AnyAsync(
            c => c.ConceptoCostoId == conceptoCostoId,
            ct);

    public async Task<IReadOnlyList<TarifaConcepto>> ListTarifasAsync(
        int conceptoCostoId,
        CancellationToken ct) =>
        await _db.TarifasConcepto
            .AsNoTracking()
            .Include(t => t.ConceptoCosto)
            .Include(t => t.PresentacionCafe)
            .Where(t => t.ConceptoCostoId == conceptoCostoId &&
                        t.Estado != EstadoCatalogoCafe.Eliminado)
            .OrderByDescending(t => t.VigenteDesde)
            .ThenByDescending(t => t.TarifaConceptoId)
            .ToListAsync(ct);

    public Task<TarifaConcepto?> FindTarifaAsync(
        int tarifaConceptoId,
        CancellationToken ct) =>
        _db.TarifasConcepto
            .Include(t => t.ConceptoCosto)
            .Include(t => t.PresentacionCafe)
            .FirstOrDefaultAsync(
                t => t.TarifaConceptoId == tarifaConceptoId &&
                     t.Estado != EstadoCatalogoCafe.Eliminado,
                ct);

    public async Task<IReadOnlyList<TarifaConcepto>> ListTarifasActivasAsync(
        int conceptoCostoId,
        int? presentacionCafeId,
        CancellationToken ct) =>
        await _db.TarifasConcepto
            .Where(t => t.ConceptoCostoId == conceptoCostoId &&
                        t.PresentacionCafeId == presentacionCafeId &&
                        t.Estado == EstadoCatalogoCafe.Activo)
            .OrderBy(t => t.VigenteDesde)
            .ToListAsync(ct);

    public Task AddTarifaAsync(TarifaConcepto tarifa, CancellationToken ct)
    {
        _db.TarifasConcepto.Add(tarifa);
        return Task.CompletedTask;
    }

    public Task<PresentacionCafe?> FindPresentacionActivaAsync(
        int presentacionCafeId,
        CancellationToken ct) =>
        _db.PresentacionesCafe.FirstOrDefaultAsync(
            p => p.PresentacionCafeId == presentacionCafeId &&
                 p.Estado == EstadoCatalogoCafe.Activo,
            ct);

    public Task<ParametroCosteo?> GetParametrosAsync(CancellationToken ct) =>
        _db.ParametrosCosteo.FirstOrDefaultAsync(
            p => p.ParametroCosteoId == ParametroCosteo.FilaUnicaId,
            ct);

    public Task AddParametrosAsync(ParametroCosteo parametros, CancellationToken ct)
    {
        _db.ParametrosCosteo.Add(parametros);
        return Task.CompletedTask;
    }
}
