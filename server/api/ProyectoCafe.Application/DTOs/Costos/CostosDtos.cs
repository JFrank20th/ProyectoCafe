using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.DTOs.Costos;

public sealed class UpsertConceptoCostoRequest
{
    public string? Codigo { get; set; }

    public string? Nombre { get; set; }

    public string? Descripcion { get; set; }

    public EtapaCosto? Etapa { get; set; }

    public CategoriaCosto? Categoria { get; set; }

    public BaseCalculoConcepto? BaseCalculo { get; set; }

    public MetodoDistribucionCosto? MetodoDistribucion { get; set; }

    public bool? RequierePresentacion { get; set; }

    public bool? GeneraEstimadoAutomatico { get; set; }

    public EstadoCatalogoCafe? Estado { get; set; }

    public int? Orden { get; set; }
}

public sealed class ConceptoCostoDto
{
    public required int ConceptoCostoId { get; set; }
    public required string Codigo { get; set; }
    public required string Nombre { get; set; }
    public string? Descripcion { get; set; }
    public required EtapaCosto Etapa { get; set; }
    public required CategoriaCosto Categoria { get; set; }
    public required BaseCalculoConcepto BaseCalculo { get; set; }
    public required MetodoDistribucionCosto MetodoDistribucion { get; set; }
    public required bool RequierePresentacion { get; set; }
    public required bool GeneraEstimadoAutomatico { get; set; }
    public required bool EsSistema { get; set; }
    public required EstadoCatalogoCafe Estado { get; set; }
    public required int Orden { get; set; }
    public int? CreadoPorUsuarioId { get; set; }
    public int? ActualizadoPorUsuarioId { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
}

public sealed class UpsertTarifaConceptoRequest
{
    public int? PresentacionCafeId { get; set; }

    public decimal? Valor { get; set; }

    public decimal? PorcentajeDesperdicio { get; set; }

    public DateTime? VigenteDesde { get; set; }

    public DateTime? VigenteHasta { get; set; }

    public EstadoCatalogoCafe? Estado { get; set; }

    public string? Observacion { get; set; }
}

public sealed class TarifaConceptoDto
{
    public required int TarifaConceptoId { get; set; }
    public required int ConceptoCostoId { get; set; }
    public required string ConceptoCodigo { get; set; }
    public required string ConceptoNombre { get; set; }
    public int? PresentacionCafeId { get; set; }
    public string? PresentacionCodigo { get; set; }
    public string? PresentacionNombre { get; set; }
    public required decimal Valor { get; set; }
    public required decimal PorcentajeDesperdicio { get; set; }
    public required DateTime VigenteDesde { get; set; }
    public DateTime? VigenteHasta { get; set; }
    public required EstadoCatalogoCafe Estado { get; set; }
    public string? Observacion { get; set; }
    public int? CreadoPorUsuarioId { get; set; }
    public int? ActualizadoPorUsuarioId { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
}

public sealed class UpsertParametroCosteoRequest
{
    public decimal? MargenObjetivoPorcentaje { get; set; }

    public int? DiasAlertaCostoPendiente { get; set; }

    public decimal? UmbralVariacionPorcentaje { get; set; }

    public DateTime? FechaInicioCosteo { get; set; }
}

public sealed class ParametroCosteoDto
{
    public required int ParametroCosteoId { get; set; }
    public required decimal MargenObjetivoPorcentaje { get; set; }
    public required int DiasAlertaCostoPendiente { get; set; }
    public required decimal UmbralVariacionPorcentaje { get; set; }
    public required DateTime FechaInicioCosteo { get; set; }
    public int? CreadoPorUsuarioId { get; set; }
    public int? ActualizadoPorUsuarioId { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
}

public sealed class ResultadoPlantillaConceptosDto
{
    public required int Creados { get; set; }

    public required int Existentes { get; set; }

    public IReadOnlyList<string> CodigosExistentes { get; set; } = Array.Empty<string>();

    public IReadOnlyList<ConceptoCostoDto> Conceptos { get; set; } = Array.Empty<ConceptoCostoDto>();
}
