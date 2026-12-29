using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;

namespace ProyectoCafe.Application.Abstractions.Persistence;

/// <summary>
/// Consumo de materia prima de un lote con los datos de la compra y su secado.
/// </summary>
public sealed class ConsumoLoteCostoRow
{
    public required int MovimientoInventarioCompraCafeId { get; set; }
    public required int CompraCafeId { get; set; }
    public required int NumeroCompra { get; set; }
    public required DateOnly FechaCompra { get; set; }
    public required int LoteCafeId { get; set; }
    public required decimal PesoConsumidoKg { get; set; }
    public required decimal TotalPagar { get; set; }
    public required decimal PesoInicialKg { get; set; }
    public decimal PesoFinalKg { get; set; }
    public bool SecadoCompleto { get; set; }
    public required DateTime FechaMovimiento { get; set; }

    /// <summary>Peso base usado para repartir el TotalPagar de la compra.</summary>
    public decimal PesoBaseKg =>
        CosteoReglas.CalcularPesoBaseCompra(
            PesoInicialKg,
            PesoFinalKg,
            SecadoCompleto);
}

/// <summary>
/// Ingreso de producción inicial de un lote, por existencia/SKU.
/// </summary>
public sealed class IngresoProduccionCostoRow
{
    public required int LoteCafeExistenciaId { get; set; }
    public required int PresentacionCafeId { get; set; }
    public required string PresentacionCodigo { get; set; }
    public required string PresentacionNombre { get; set; }
    public required int TipoCafeId { get; set; }
    public required int CantidadPaquetes { get; set; }
    public required int PesoUnitarioGramos { get; set; }
    public required decimal PesoNetoKg { get; set; }
}

/// <summary>
/// Producción neta por SKU: ingreso de producción inicial más ajustes
/// positivos menos ajustes negativos. No incluye ventas ni sus reversas.
/// </summary>
public sealed class ProduccionNetaCostoRow
{
    public required int PresentacionCafeId { get; set; }
    public required string PresentacionCodigo { get; set; }
    public required string PresentacionNombre { get; set; }
    public required int TipoCafeId { get; set; }
    public required string TipoCafeCodigo { get; set; }
    public required string TipoCafeNombre { get; set; }
    public required int CantidadPaquetes { get; set; }
    public required decimal PesoNetoKg { get; set; }
}

/// <summary>Existencia actual de un SKU del lote.</summary>
public sealed class ExistenciaCostoRow
{
    public required int PresentacionCafeId { get; set; }
    public required string PresentacionCodigo { get; set; }
    public required string PresentacionNombre { get; set; }
    public required int TipoCafeId { get; set; }
    public required string TipoCafeCodigo { get; set; }
    public required string TipoCafeNombre { get; set; }
    public required int CantidadPaquetes { get; set; }
    public required decimal PesoNetoKg { get; set; }
}

/// <summary>
/// Línea de venta activa de un lote usada para distribuir un costo posterior.
/// </summary>
public sealed class VentaLineaAjusteCostoRow
{
    public required int VentaId { get; set; }
    public required int VentaDetalleId { get; set; }
    public required int PresentacionCafeId { get; set; }
    public required int TipoCafeId { get; set; }
    public required int CantidadPaquetes { get; set; }
    public decimal? CostoUnitarioProduccionAplicado { get; set; }
    public required decimal CostoProduccionTotalAplicado { get; set; }
    public required decimal AjustesAcumulados { get; set; }
}

public interface ICostoLoteRepository
{
    Task<LoteCafeTerminado?> FindLoteAsync(int loteCafeId, CancellationToken ct);

    /// <summary>
    /// Bloquea la fila del lote durante la transacción actual para serializar
    /// sincronizaciones concurrentes del costo de materia prima.
    /// </summary>
    Task LockLoteAsync(int loteCafeId, CancellationToken ct);

    Task<IReadOnlyList<CostoLote>> ListByLoteAsync(int loteCafeId, CancellationToken ct);

    Task<IReadOnlyList<CostoLote>> ListActivosMateriaPrimaByLoteAsync(
        int loteCafeId,
        CancellationToken ct);

    Task AddDetalleMateriaPrimaAsync(
        CostoLoteMateriaPrimaDetalle detalle,
        CancellationToken ct);

    Task RemoveDetallesMateriaPrimaAsync(
        IReadOnlyCollection<CostoLoteMateriaPrimaDetalle> detalles,
        CancellationToken ct);

    Task<IReadOnlyList<CostoLote>> ListActivosByLoteAsync(int loteCafeId, CancellationToken ct);

    Task<CostoLote?> FindAsync(
        int loteCafeId,
        int costoLoteId,
        CancellationToken ct);

    Task<CostoLote?> FindMateriaPrimaByMovimientoAsync(
        int movimientoInventarioCompraCafeId,
        CancellationToken ct);

    Task AddAsync(CostoLote costo, CancellationToken ct);

    Task UpdateAsync(CostoLote costo, CancellationToken ct);

    Task<IReadOnlyList<VentaLineaAjusteCostoRow>> ListLineasVentaActivasParaAjusteAsync(
        int loteCafeId,
        CancellationToken ct);

    Task AddAjustesCostoVentaAsync(
        IReadOnlyCollection<AjusteCostoVenta> ajustes,
        CancellationToken ct);

    Task<IReadOnlyList<ConsumoLoteCostoRow>> ListConsumosLoteAsync(
        int loteCafeId,
        CancellationToken ct);

    Task<IReadOnlyList<IngresoProduccionCostoRow>> ListIngresosProduccionInicialAsync(
        int loteCafeId,
        CancellationToken ct);

    Task<IReadOnlyList<ProduccionNetaCostoRow>> ListProduccionNetaCostoAsync(
        int loteCafeId,
        CancellationToken ct);

    Task<IReadOnlyList<ExistenciaCostoRow>> ListExistenciasActualesCostoAsync(
        int loteCafeId,
        CancellationToken ct);

    Task<bool> LoteTieneVentasAsync(int loteCafeId, CancellationToken ct);

    Task<bool> LoteTieneVentasActivasAsync(int loteCafeId, CancellationToken ct);

    Task<bool> TieneMovimientosNoProduccionInicialAsync(
        int loteCafeId,
        CancellationToken ct);

    Task<bool> TieneMovimientosBloqueantesAsync(
        int loteCafeId,
        CancellationToken ct);

    /// <summary>
    /// Suma de los ingresos vendidos del lote, calculada a partir de los
    /// movimientos de venta y los precios capturados en cada venta.
    /// </summary>
    Task<decimal> ObtenerIngresosVendidosLoteAsync(
        int loteCafeId,
        CancellationToken ct);
}
