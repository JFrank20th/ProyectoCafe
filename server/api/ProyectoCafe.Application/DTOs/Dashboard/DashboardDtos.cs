using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.DTOs.Dashboard;

public sealed class DashboardPeriodoDto
{
    public required string Codigo { get; set; }

    public required DateOnly Desde { get; set; }

    public required DateOnly Hasta { get; set; }

    public required DateOnly ComparativoDesde { get; set; }

    public required DateOnly ComparativoHasta { get; set; }
}

public sealed class MetricaComparadaDto
{
    public required decimal Actual { get; set; }

    public required decimal Anterior { get; set; }

    public decimal? VariacionPorcentaje { get; set; }
}

public sealed class CarteraDashboardDto
{
    public decimal Monto { get; set; }

    public int VentasConSaldo { get; set; }

    public decimal MontoMayor30Dias { get; set; }

    public int VentasMayor30Dias { get; set; }
}

public sealed class VentaEstadoPagoDashboardDto
{
    public required EstadoPagoVenta Estado { get; set; }

    public int Cantidad { get; set; }

    public decimal Monto { get; set; }
}

public sealed class EntregaEstadoDashboardDto
{
    public required EstadoEntregaVenta Estado { get; set; }

    public int Cantidad { get; set; }
}

public sealed class EntregasDashboardDto
{
    public int Abiertas { get; set; }

    public List<EntregaEstadoDashboardDto> PorEstado { get; set; } = new();
}

public sealed class SerieVentasDashboardDto
{
    public required DateOnly Fecha { get; set; }

    public decimal Monto { get; set; }

    public int Cantidad { get; set; }
}

public sealed class TopClienteDashboardDto
{
    public int? ClienteId { get; set; }

    public required string Nombre { get; set; }

    public int Ventas { get; set; }

    public decimal Total { get; set; }
}

public sealed class TopProductoDashboardDto
{
    public required string Presentacion { get; set; }

    public required string TipoCafe { get; set; }

    public int Paquetes { get; set; }

    public decimal Total { get; set; }
}

public sealed class VentaRecienteDashboardDto
{
    public int VentaId { get; set; }

    public int Numero { get; set; }

    public DateTime Fecha { get; set; }

    public string? Cliente { get; set; }

    public decimal Total { get; set; }

    public required EstadoPagoVenta EstadoPago { get; set; }

    public required EstadoEntregaVenta EstadoEntrega { get; set; }
}

public sealed class VentasDashboardDto
{
    public required DashboardPeriodoDto Periodo { get; set; }

    public required MetricaComparadaDto MontoVendido { get; set; }

    public required MetricaComparadaDto CantidadVentas { get; set; }

    public required MetricaComparadaDto TicketPromedio { get; set; }

    public decimal CobrosPeriodo { get; set; }

    public decimal CobradoAcumuladoPeriodo { get; set; }

    public decimal PorcentajeCobradoPeriodo { get; set; }

    public required CarteraDashboardDto Cartera { get; set; }

    public List<VentaEstadoPagoDashboardDto> VentasPorEstadoPago { get; set; } = new();

    public required EntregasDashboardDto Entregas { get; set; }

    public List<SerieVentasDashboardDto> Serie { get; set; } = new();

    public List<TopClienteDashboardDto> TopClientes { get; set; } = new();

    public List<TopProductoDashboardDto> TopProductos { get; set; } = new();

    public List<VentaRecienteDashboardDto> VentasRecientes { get; set; } = new();

    public int ClientesConVentas { get; set; }
}
