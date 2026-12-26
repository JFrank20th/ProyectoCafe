using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Abstractions.Persistence;

public sealed record DashboardVentasQuery(
    DateOnly Desde,
    DateOnly Hasta,
    DateOnly ComparativoDesde,
    DateOnly ComparativoHasta,
    DateOnly Hoy);

public sealed record DashboardEstadoPagoRow(EstadoPagoVenta Estado, int Cantidad, decimal Monto);

public sealed record DashboardEstadoEntregaRow(EstadoEntregaVenta Estado, int Cantidad);

public sealed record DashboardSerieRow(DateTime Fecha, decimal Monto, int Cantidad);

public sealed record DashboardTopClienteRow(int? ClienteId, string Nombre, int Ventas, decimal Total);

public sealed record DashboardTopProductoRow(
    string Presentacion,
    string TipoCafe,
    int Paquetes,
    decimal Total,
    int UnidadesObsequiadas,
    decimal ValorListaObsequiado);

public sealed record DashboardVentaRecienteRow(
    int VentaId,
    int NumeroVenta,
    DateTime FechaVenta,
    string Cliente,
    decimal Total,
    decimal MontoPagado,
    EstadoEntregaVenta EstadoEntrega,
    bool ContieneObsequios);

public sealed class DashboardVentasData
{
    public required decimal MontoVendido { get; init; }

    public required int CantidadVentas { get; init; }

    public required int CantidadVentasConTotal { get; init; }

    public required decimal MontoAnterior { get; init; }

    public required int CantidadVentasAnterior { get; init; }

    public required int CantidadVentasConTotalAnterior { get; init; }

    public required int UnidadesObsequiadas { get; init; }

    public required decimal ValorListaObsequiado { get; init; }

    public required decimal CobrosPeriodo { get; init; }

    public required decimal CobradoAcumuladoPeriodo { get; init; }

    public required decimal CarteraMonto { get; init; }

    public required int CarteraVentasConSaldo { get; init; }

    public required decimal CarteraMayor30Monto { get; init; }

    public required int CarteraMayor30Ventas { get; init; }

    public required IReadOnlyList<DashboardEstadoPagoRow> VentasPorEstadoPago { get; init; }

    public required int EntregasAbiertas { get; init; }

    public required IReadOnlyList<DashboardEstadoEntregaRow> EntregasPorEstado { get; init; }

    public required IReadOnlyList<DashboardSerieRow> Serie { get; init; }

    public required IReadOnlyList<DashboardTopClienteRow> TopClientes { get; init; }

    public required IReadOnlyList<DashboardTopProductoRow> TopProductos { get; init; }

    public required IReadOnlyList<DashboardVentaRecienteRow> VentasRecientes { get; init; }

    public required int ClientesConVentas { get; init; }
}

public sealed record DashboardComprasQuery(
    DateOnly Desde,
    DateOnly Hasta,
    DateOnly ComparativoDesde,
    DateOnly ComparativoHasta);

public sealed record DashboardInventarioQuery(
    DateOnly Desde,
    DateOnly Hasta,
    DateOnly Hoy);

public sealed record DashboardMovimientosQuery(
    DateOnly Desde,
    DateOnly Hasta);

public sealed record DashboardClientesQuery(
    DateOnly Desde,
    DateOnly Hasta);

public sealed record DashboardCompraTipoRow(string Tipo, int Compras, decimal Kg, decimal Total);

public sealed record DashboardProcesoKgRow(string Proceso, decimal Kg);

public sealed record DashboardTopCaficultorRow(
    int CaficultorId,
    string Nombre,
    int Compras,
    decimal Kg,
    decimal Total);

public sealed record DashboardSecadoItemRow(
    int CompraId,
    int Numero,
    DateTime Fecha,
    string Caficultor,
    decimal Kg,
    EstadoInventarioCompraCafe Estado);

public sealed record DashboardSerieComprasRow(
    DateTime Fecha,
    decimal Total,
    decimal Kg,
    int Compras);

public sealed record DashboardCompraRecienteRow(
    int CompraId,
    int Numero,
    DateTime Fecha,
    string Caficultor,
    decimal Kg,
    decimal Total,
    EstadoInventarioCompraCafe Estado);

public sealed class DashboardComprasData
{
    public required decimal TotalComprado { get; init; }

    public required int CantidadCompras { get; init; }

    public required decimal KgComprados { get; init; }

    public required decimal TotalCompradoAnterior { get; init; }

    public required int CantidadComprasAnterior { get; init; }

    public required decimal KgCompradosAnterior { get; init; }

    public required IReadOnlyList<DashboardCompraTipoRow> ComprasPorTipo { get; init; }

    public required IReadOnlyList<DashboardTopCaficultorRow> TopCaficultores { get; init; }

    public required int SecadoPendientes { get; init; }

    public required decimal SecadoKgPendientes { get; init; }

    public required int SecadoCompletadas { get; init; }

    /// <summary>Compras que requieren secado y aún tienen peso pendiente real.</summary>
    public required int ComprasPendientesSecado { get; init; }

    /// <summary>Peso real pendiente de secado (PesoInicialKg - suma de entradas).</summary>
    public required decimal KgPendientesSecado { get; init; }

    /// <summary>Saldo actual de materia prima en el ledger de inventario por compra.</summary>
    public required decimal KgMateriaPrimaDisponible { get; init; }

    /// <summary>Consumos netos del período (ConsumoLote - ReversaConsumo).</summary>
    public required decimal KgMateriaPrimaConsumidaPeriodo { get; init; }

    /// <summary>Peso que entró a secado dentro del período (EntradaSecado).</summary>
    public required decimal KgSecadosPeriodo { get; init; }

    /// <summary>Kilogramos recibidos en el período agrupados por tipo de proceso.</summary>
    public required IReadOnlyList<DashboardProcesoKgRow> KgRecibidosPorProceso { get; init; }

    /// <summary>Kilogramos recibidos de procesos que no requieren secado.</summary>
    public required decimal KgSecosRecibidos { get; init; }

    /// <summary>Kilogramos finales de secados completos de compras del período.</summary>
    public required decimal KgSecadosCompletos { get; init; }

    public required IReadOnlyList<DashboardSecadoItemRow> SecadoItems { get; init; }

    public required IReadOnlyList<DashboardSerieComprasRow> Serie { get; init; }

    public required IReadOnlyList<DashboardCompraRecienteRow> ComprasRecientes { get; init; }

    public required int CaficultoresConComprasPeriodo { get; init; }
}

public sealed record DashboardExistenciaPresentacionRow(
    string Presentacion,
    int Paquetes,
    decimal Kg);

public sealed record DashboardExistenciaTipoCafeRow(
    string TipoCafe,
    int Paquetes,
    decimal Kg);

public sealed class DashboardLoteStockRow
{
    public required int LoteId { get; init; }

    public required string Codigo { get; init; }

    public required DateTime FechaProduccion { get; init; }

    public DateTime? FechaVencimiento { get; init; }

    public required EstadoLoteCafe Estado { get; init; }

    public required int Paquetes { get; init; }

    public required decimal Kg { get; init; }
}

public sealed class DashboardInventarioData
{
    public required int TotalPaquetes { get; init; }

    public required decimal TotalPesoNetoKg { get; init; }

    public required IReadOnlyList<DashboardLoteStockRow> Lotes { get; init; }

    public required IReadOnlyList<DashboardExistenciaPresentacionRow> ExistenciasPorPresentacion { get; init; }

    public required IReadOnlyList<DashboardExistenciaTipoCafeRow> ExistenciasPorTipoCafe { get; init; }
}

public sealed record DashboardMovimientoTipoRow(
    TipoMovimientoLoteCafe Tipo,
    int Cantidad,
    decimal Kg);

public sealed record DashboardMovimientoRecienteRow(
    DateTime Fecha,
    string Lote,
    string Presentacion,
    string TipoCafe,
    TipoMovimientoLoteCafe TipoMovimiento,
    int Paquetes,
    decimal Kg,
    string? Referencia);

public sealed class DashboardMovimientosData
{
    public required IReadOnlyList<DashboardMovimientoTipoRow> MovimientosPorTipo { get; init; }

    public required IReadOnlyList<DashboardMovimientoRecienteRow> MovimientosRecientes { get; init; }
}

public sealed class DashboardClientesData
{
    public required int Activos { get; init; }

    public required int NuevosPeriodo { get; init; }
}

public interface IDashboardRepository
{
    Task<DashboardVentasData> GetVentasAsync(DashboardVentasQuery query, CancellationToken ct);

    Task<DashboardComprasData> GetComprasAsync(DashboardComprasQuery query, CancellationToken ct);

    Task<DashboardInventarioData> GetInventarioAsync(
        DashboardInventarioQuery query,
        CancellationToken ct);

    Task<DashboardMovimientosData> GetMovimientosAsync(
        DashboardMovimientosQuery query,
        CancellationToken ct);

    Task<DashboardClientesData> GetClientesAsync(
        DashboardClientesQuery query,
        CancellationToken ct);
}
