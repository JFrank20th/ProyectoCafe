using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Abstractions.Persistence;

public interface ICatalogoCostoRepository
{
    Task<IReadOnlyList<ConceptoCosto>> ListConceptosAsync(CancellationToken ct);

    Task<ConceptoCosto?> FindConceptoAsync(int conceptoCostoId, CancellationToken ct);

    Task<bool> ConceptoCodigoExistsAsync(
        string codigo,
        int? excludeConceptoCostoId,
        CancellationToken ct);

    Task<IReadOnlyList<string>> ListConceptoCodigosAsync(CancellationToken ct);

    Task AddConceptoAsync(ConceptoCosto concepto, CancellationToken ct);

    Task<bool> ConceptoTieneTarifasAsync(int conceptoCostoId, CancellationToken ct);

    /// <summary>
    /// Indica si el concepto tiene costos de lote asociados. El ledger de costos
    /// se implementa en una fase posterior; hoy siempre devuelve false.
    /// </summary>
    Task<bool> ConceptoTieneCostosAsociadosAsync(int conceptoCostoId, CancellationToken ct);

    Task<IReadOnlyList<TarifaConcepto>> ListTarifasAsync(
        int conceptoCostoId,
        CancellationToken ct);

    Task<TarifaConcepto?> FindTarifaAsync(int tarifaConceptoId, CancellationToken ct);

    Task<IReadOnlyList<TarifaConcepto>> ListTarifasActivasAsync(
        int conceptoCostoId,
        int? presentacionCafeId,
        CancellationToken ct);

    Task AddTarifaAsync(TarifaConcepto tarifa, CancellationToken ct);

    Task<PresentacionCafe?> FindPresentacionActivaAsync(
        int presentacionCafeId,
        CancellationToken ct);

    Task<ParametroCosteo?> GetParametrosAsync(CancellationToken ct);

    Task AddParametrosAsync(ParametroCosteo parametros, CancellationToken ct);
}
