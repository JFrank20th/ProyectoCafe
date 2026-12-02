using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.DTOs.Costos;

public enum TipoAlertaCosto
{
    ConceptoSinTarifa = 1,
    LoteSinCostos = 2,
    VariacionEstimadoReal = 3,
    MargenBajoObjetivo = 4,
    VentaSinCosto = 5,
    ComisionPendiente = 6,
}

public enum SeveridadAlertaCosto
{
    Baja = 1,
    Media = 2,
    Alta = 3,
    Critica = 4,
}

/// <summary>Rango de fechas aplicado al reporte. Nulo significa histórico completo.</summary>
public sealed class PeriodoRentabilidadDto
{
    public required string Etiqueta { get; init; }

    public DateTime? Desde { get; init; }

    public DateTime? Hasta { get; init; }
}

/// <summary>
/// Rentabilidad acumulada de un lote. Separa el costo de producción vendido, los
/// gastos de comercialización y el inventario disponible.
/// </summary>
public sealed class RentabilidadLoteDto
{
    public required int LoteCafeId { get; init; }

    public required string CodigoLote { get; init; }

    public required DateTime FechaProduccion { get; init; }

    public required EstadoLoteCafe EstadoLote { get; init; }

    /// <summary>Lote anterior a FechaInicioCosteo: se informa, no se recalcula.</summary>
    public required bool EsLoteHistorico { get; init; }

    public required EstadoCosteoLote EstadoCosteo { get; init; }

    public required decimal Ingresos { get; init; }

    public required decimal CostoVendido { get; init; }

    public required decimal UtilidadBruta { get; init; }

    public required decimal ComisionAsignada { get; init; }

    /// <summary>Costos del ledger con etapa Comercializacion distintos de la comisión.</summary>
    public required decimal GastosComercializacion { get; init; }

    public required decimal UtilidadNeta { get; init; }

    public decimal? MargenBruto { get; init; }

    public decimal? MargenNeto { get; init; }

    /// <summary>Costo vigente de producción de todo el lote, vendido o no.</summary>
    public required decimal CostoProduccionLote { get; init; }

    public required decimal CostoInventarioDisponible { get; init; }

    /// <summary>Utilidad neta realizada más la utilidad proyectada del inventario.</summary>
    public required decimal UtilidadProyectada { get; init; }

    public required int UnidadesProducidas { get; init; }

    public required int UnidadesVendidas { get; init; }

    public required int UnidadesDisponibles { get; init; }

    public required decimal KgProducidos { get; init; }

    public required decimal CostoPorKg { get; init; }

    public required int LineasVenta { get; init; }

    public required int LineasConCosto { get; init; }

    /// <summary>Porcentaje de líneas vendidas con costo trazable.</summary>
    public required decimal CoberturaPorcentaje { get; init; }

    public IReadOnlyList<RentabilidadPresentacionDto> Presentaciones { get; init; } =
        Array.Empty<RentabilidadPresentacionDto>();

    public IReadOnlyList<VentaLoteDto> Ventas { get; init; } =
        Array.Empty<VentaLoteDto>();

    public IReadOnlyList<ParetoConceptoDto> Pareto { get; init; } =
        Array.Empty<ParetoConceptoDto>();

    public IReadOnlyList<VariacionConceptoDto> VariacionEstimadoReal { get; init; } =
        Array.Empty<VariacionConceptoDto>();

    public IReadOnlyList<string> Advertencias { get; init; } = Array.Empty<string>();
}

/// <summary>Rentabilidad de una presentación/tipo de café dentro del lote.</summary>
public sealed class RentabilidadPresentacionDto
{
    public required int PresentacionCafeId { get; init; }

    public required string PresentacionCodigo { get; init; }

    public required string PresentacionNombre { get; init; }

    public int? TipoCafeId { get; init; }

    public string? TipoCafeCodigo { get; init; }

    public string? TipoCafeNombre { get; init; }

    public required int Producidas { get; init; }

    public required int Vendidas { get; init; }

    public required int Disponibles { get; init; }

    public required decimal KgProducidos { get; init; }

    public decimal? CostoUnitario { get; init; }

    public required decimal CostoVendido { get; init; }

    public required decimal CostoInventario { get; init; }

    public required decimal Ingresos { get; init; }

    public required decimal PrecioPromedio { get; init; }

    public required decimal ComisionAsignada { get; init; }

    public required decimal UtilidadBruta { get; init; }

    public required decimal UtilidadNeta { get; init; }

    public decimal? MargenBruto { get; init; }

    public decimal? MargenNeto { get; init; }
}

/// <summary>Línea de venta del lote con el costo congelado y el costo vigente.</summary>
public sealed class VentaLoteDto
{
    public required int VentaId { get; init; }

    public required int NumeroVenta { get; init; }

    public required DateTime FechaVenta { get; init; }

    public string? ClienteNombre { get; init; }

    public required int VentaDetalleId { get; init; }

    public required int PresentacionCafeId { get; init; }

    public required string PresentacionCodigo { get; init; }

    public required string PresentacionNombre { get; init; }

    public required int TipoCafeId { get; init; }

    public required string TipoCafeCodigo { get; init; }

    public required string TipoCafeNombre { get; init; }

    public required int CantidadPaquetes { get; init; }

    public required decimal PrecioUnitario { get; init; }

    public required decimal Subtotal { get; init; }

    /// <summary>Snapshot congelado al registrar la venta.</summary>
    public decimal? CostoAplicado { get; init; }

    /// <summary>Costo vigente del SKU a la fecha del reporte.</summary>
    public decimal? CostoActual { get; init; }

    public required decimal ComisionAsignada { get; init; }

    public decimal? Utilidad { get; init; }

    public decimal? Margen { get; init; }

    public TipoCosteoAplicado? TipoCosteoAplicado { get; init; }

    public required bool TieneCosto { get; init; }
}

/// <summary>Participación de un concepto dentro del costo total (Pareto).</summary>
public sealed class ParetoConceptoDto
{
    public required int ConceptoCostoId { get; init; }

    public required string ConceptoCodigo { get; init; }

    public required string ConceptoNombre { get; init; }

    public required EtapaCosto Etapa { get; init; }

    public required decimal Monto { get; init; }

    public required decimal Porcentaje { get; init; }

    public required decimal AcumuladoPorcentaje { get; init; }
}

/// <summary>Comparación estimado vs real de un concepto.</summary>
public sealed class VariacionConceptoDto
{
    public required int ConceptoCostoId { get; init; }

    public required string ConceptoCodigo { get; init; }

    public required string ConceptoNombre { get; init; }

    public required decimal Estimado { get; init; }

    public required decimal Real { get; init; }

    public required decimal Diferencia { get; init; }

    public decimal? VariacionPorcentaje { get; init; }

    public required bool SuperaUmbral { get; init; }
}

public sealed class KpiRentabilidadDto
{
    public required decimal Ingresos { get; init; }

    public required decimal CostoVendido { get; init; }

    public required decimal Comision { get; init; }

    public required decimal GastosComercializacion { get; init; }

    public required decimal UtilidadBruta { get; init; }

    public required decimal UtilidadNeta { get; init; }

    public decimal? MargenBruto { get; init; }

    public decimal? MargenNeto { get; init; }

    public required int LotesAnalizados { get; init; }

    public required int LotesConCosteoPendiente { get; init; }
}

public sealed class SerieRentabilidadDto
{
    public required int Anio { get; init; }

    public required int Mes { get; init; }

    public required string Etiqueta { get; init; }

    public required decimal Ingresos { get; init; }

    public required decimal CostoVendido { get; init; }

    public required decimal Comision { get; init; }

    public required decimal UtilidadNeta { get; init; }

    public decimal? MargenNeto { get; init; }
}

public sealed class RentabilidadLoteResumenDto
{
    public required int LoteCafeId { get; init; }

    public required string CodigoLote { get; init; }

    public required DateTime FechaProduccion { get; init; }

    public required int UnidadesProducidas { get; init; }

    public required int UnidadesVendidas { get; init; }

    public required int UnidadesDisponibles { get; init; }

    public required decimal KgProducidos { get; init; }

    public required decimal CostoPorKg { get; init; }

    public required decimal Ingresos { get; init; }

    public required decimal CostoVendido { get; init; }

    public required decimal Comision { get; init; }

    public required decimal UtilidadNeta { get; init; }

    public decimal? MargenNeto { get; init; }

    public required EstadoCosteoLote EstadoCosteo { get; init; }
}

public sealed class RentabilidadPresentacionResumenDto
{
    public required int PresentacionCafeId { get; init; }

    public required string PresentacionCodigo { get; init; }

    public required string PresentacionNombre { get; init; }

    public int? TipoCafeId { get; init; }

    public string? TipoCafeCodigo { get; init; }

    public string? TipoCafeNombre { get; init; }

    public required int UnidadesVendidas { get; init; }

    public required decimal Ingresos { get; init; }

    public required decimal CostoVendido { get; init; }

    public required decimal Comision { get; init; }

    public required decimal UtilidadNeta { get; init; }

    public decimal? MargenNeto { get; init; }
}

/// <summary>KPIs, series, Pareto y rankings del período consultado.</summary>
public sealed class RentabilidadResumenDto
{
    public required PeriodoRentabilidadDto Periodo { get; init; }

    public required KpiRentabilidadDto Kpis { get; init; }

    public required int LineasVenta { get; init; }

    public required int LineasConCosto { get; init; }

    public required decimal CoberturaPorcentaje { get; init; }

    public IReadOnlyList<SerieRentabilidadDto> Series { get; init; } =
        Array.Empty<SerieRentabilidadDto>();

    public IReadOnlyList<ParetoConceptoDto> Pareto { get; init; } =
        Array.Empty<ParetoConceptoDto>();

    public IReadOnlyList<RentabilidadLoteResumenDto> TopLotes { get; init; } =
        Array.Empty<RentabilidadLoteResumenDto>();

    public IReadOnlyList<RentabilidadPresentacionResumenDto> TopPresentaciones { get; init; } =
        Array.Empty<RentabilidadPresentacionResumenDto>();

    public IReadOnlyList<string> Advertencias { get; init; } = Array.Empty<string>();
}

public sealed class AlertaCostoDto
{
    public required TipoAlertaCosto Tipo { get; init; }

    public required SeveridadAlertaCosto Severidad { get; init; }

    public required string Entidad { get; init; }

    public int? EntidadId { get; init; }

    public required string Mensaje { get; init; }

    /// <summary>Ruta del Portal que permite resolver o revisar la alerta.</summary>
    public required string RutaAccion { get; init; }
}

public sealed class SimulacionRequest
{
    /// <summary>Variación porcentual del precio de venta. Ej.: 10 = +10 %.</summary>
    public decimal AjustePrecioPorcentaje { get; set; }

    /// <summary>Variación porcentual de costos distintos de materia prima.</summary>
    public decimal AjusteCostoPorcentaje { get; set; }

    /// <summary>Variación porcentual del volumen vendido.</summary>
    public decimal AjusteVolumenPorcentaje { get; set; }

    /// <summary>Lote específico. Si se omite, aplica a todos los lotes del período.</summary>
    public int? LoteCafeId { get; set; }

    /// <summary>Uno o varios lotes. Tiene prioridad sobre LoteCafeId.</summary>
    public IReadOnlyList<int>? LoteCafeIds { get; set; }

    public bool IncluirInventarioDisponible { get; set; }

    public string? Periodo { get; set; }

    public DateTime? Desde { get; set; }

    public DateTime? Hasta { get; set; }
}

public sealed class SimulacionEscenarioDto
{
    public required decimal Ingresos { get; init; }

    public required decimal CostoVendido { get; init; }

    public required decimal Comision { get; init; }

    public required decimal GastosComercializacion { get; init; }

    public required decimal UtilidadBruta { get; init; }

    public required decimal UtilidadNeta { get; init; }

    public decimal? MargenBruto { get; init; }

    public decimal? MargenNeto { get; init; }
}

public sealed class SimulacionLoteDto
{
    public required int LoteCafeId { get; init; }

    public required string CodigoLote { get; init; }

    public required SimulacionEscenarioDto Actual { get; init; }

    public required SimulacionEscenarioDto Simulado { get; init; }
}

public sealed class SimulacionResponse
{
    public required decimal AjustePrecioPorcentaje { get; init; }

    public required decimal AjusteCostoPorcentaje { get; init; }

    public required decimal AjusteVolumenPorcentaje { get; init; }

    public required bool IncluyeInventarioDisponible { get; init; }

    public required PeriodoRentabilidadDto Periodo { get; init; }

    public IReadOnlyList<SimulacionLoteDto> Lotes { get; init; } =
        Array.Empty<SimulacionLoteDto>();

    public required SimulacionEscenarioDto Actual { get; init; }

    public required SimulacionEscenarioDto Simulado { get; init; }
}
