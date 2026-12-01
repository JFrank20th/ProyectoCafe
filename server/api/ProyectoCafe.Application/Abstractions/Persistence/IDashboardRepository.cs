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

public sealed record DashboardTopProductoRow(string Presentacion, string TipoCafe, int Paquetes, decimal Total);

public sealed record DashboardVentaRecienteRow(
    int VentaId,
    int NumeroVenta,
    DateTime FechaVenta,
    string Cliente,
    decimal Total,
    decimal MontoPagado,
    EstadoEntregaVenta EstadoEntrega);

public sealed class DashboardVentasData
{
    public required decimal MontoVendido { get; init; }

    public required int CantidadVentas { get; init; }

    public required decimal MontoAnterior { get; init; }

    public required int CantidadVentasAnterior { get; init; }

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

public interface IDashboardRepository
{
    Task<DashboardVentasData> GetVentasAsync(DashboardVentasQuery query, CancellationToken ct);
}
