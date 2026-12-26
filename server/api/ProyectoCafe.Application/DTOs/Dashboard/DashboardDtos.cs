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

    /// <summary>Unidades vendidas en líneas pagadas (excluye obsequios).</summary>
    public int Paquetes { get; set; }

    public decimal Total { get; set; }

    public int UnidadesObsequiadas { get; set; }

    public decimal ValorListaObsequiado { get; set; }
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

    public bool ContieneObsequios { get; set; }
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

    public int UnidadesObsequiadas { get; set; }

    public decimal ValorListaObsequiado { get; set; }

    public int ClientesConVentas { get; set; }
}

public sealed class CompraTipoDashboardDto
{
    public required string Tipo { get; set; }

    public int Compras { get; set; }

    public decimal Kg { get; set; }

    public decimal Total { get; set; }
}

public sealed class ProcesoKgDashboardDto
{
    public required string Proceso { get; set; }

    public decimal Kg { get; set; }
}

public sealed class TopCaficultorDashboardDto
{
    public int CaficultorId { get; set; }

    public required string Nombre { get; set; }

    public int Compras { get; set; }

    public decimal Kg { get; set; }

    public decimal Total { get; set; }
}

public sealed class SecadoCompraDashboardDto
{
    public int CompraId { get; set; }

    public int Numero { get; set; }

    public DateTime Fecha { get; set; }

    public required string Caficultor { get; set; }

    public decimal Kg { get; set; }

    public required EstadoInventarioCompraCafe Estado { get; set; }
}

public sealed class SecadoDashboardDto
{
    public int Pendientes { get; set; }

    public decimal KgPendientes { get; set; }

    public int Completadas { get; set; }

    public decimal PorcentajeCompletado { get; set; }

    public List<SecadoCompraDashboardDto> Items { get; set; } = new();
}

public sealed class SerieComprasDashboardDto
{
    public required DateOnly Fecha { get; set; }

    public decimal Total { get; set; }

    public decimal Kg { get; set; }

    public int Compras { get; set; }
}

public sealed class CompraRecienteDashboardDto
{
    public int CompraId { get; set; }

    public int Numero { get; set; }

    public DateTime Fecha { get; set; }

    public required string Caficultor { get; set; }

    public decimal Kg { get; set; }

    public decimal Total { get; set; }

    public required EstadoInventarioCompraCafe Estado { get; set; }
}

public sealed class ComprasDashboardDto
{
    public required DashboardPeriodoDto Periodo { get; set; }

    public required MetricaComparadaDto TotalComprado { get; set; }

    public required MetricaComparadaDto CantidadCompras { get; set; }

    public required MetricaComparadaDto KgComprados { get; set; }

    public decimal PrecioPromedioKg { get; set; }

    /// <summary>Saldo actual de materia prima disponible (kg).</summary>
    public decimal KgMateriaPrimaDisponible { get; set; }

    /// <summary>Materia prima consumida por lotes en el período (neto de reversas).</summary>
    public decimal KgMateriaPrimaConsumidaPeriodo { get; set; }

    /// <summary>Compras que requieren secado y aún tienen peso pendiente real.</summary>
    public int ComprasPendientesSecado { get; set; }

    /// <summary>Peso real pendiente de secado (no depende del estado de la compra).</summary>
    public decimal KgPendientesSecado { get; set; }

    /// <summary>Peso que entró a secado dentro del período.</summary>
    public decimal KgSecadosPeriodo { get; set; }

    /// <summary>Kilogramos recibidos en el período agrupados por tipo de proceso.</summary>
    public List<ProcesoKgDashboardDto> KgRecibidosPorProceso { get; set; } = new();

    /// <summary>Kilogramos recibidos de procesos que no requieren secado.</summary>
    public decimal KgSecosRecibidos { get; set; }

    /// <summary>Kilogramos finales de secados completados para compras del período.</summary>
    public decimal KgSecadosCompletos { get; set; }

    /// <summary>Suma consolidada de kg secos recibidos y kg de secados completos.</summary>
    public decimal TotalKgSecos { get; set; }

    public List<CompraTipoDashboardDto> ComprasPorTipo { get; set; } = new();

    public List<TopCaficultorDashboardDto> TopCaficultores { get; set; } = new();

    public SecadoDashboardDto Secado { get; set; } = new();

    public List<SerieComprasDashboardDto> Serie { get; set; } = new();

    public List<CompraRecienteDashboardDto> ComprasRecientes { get; set; } = new();

    public int CaficultoresConComprasPeriodo { get; set; }
}

public sealed class ExistenciaPresentacionDashboardDto
{
    public required string Presentacion { get; set; }

    public int Paquetes { get; set; }

    public decimal Kg { get; set; }
}

public sealed class ExistenciaTipoCafeDashboardDto
{
    public required string TipoCafe { get; set; }

    public int Paquetes { get; set; }

    public decimal Kg { get; set; }
}

public sealed class LoteVencimientoDashboardDto
{
    public int LoteId { get; set; }

    public required string Codigo { get; set; }

    public DateTime FechaProduccion { get; set; }

    public DateTime FechaVencimiento { get; set; }

    public int Dias { get; set; }

    public int Paquetes { get; set; }

    public decimal Kg { get; set; }

    public required EstadoLoteCafe Estado { get; set; }
}

public sealed class SerieLotesProducidosDashboardDto
{
    public required DateOnly Fecha { get; set; }

    public int Lotes { get; set; }
}

public sealed class LoteRecienteDashboardDto
{
    public int LoteId { get; set; }

    public required string Codigo { get; set; }

    public DateTime FechaProduccion { get; set; }

    public DateTime? FechaVencimiento { get; set; }

    public required EstadoLoteCafe Estado { get; set; }

    public int Paquetes { get; set; }

    public decimal Kg { get; set; }
}

public sealed class InventarioDashboardDto
{
    public required DashboardPeriodoDto Periodo { get; set; }

    public int TotalPaquetes { get; set; }

    public decimal TotalPesoNetoKg { get; set; }

    public int LotesActivos { get; set; }

    public int LotesAgotados { get; set; }

    public int LotesBloqueados { get; set; }

    public int LotesBloqueadosConStock { get; set; }

    public List<ExistenciaPresentacionDashboardDto> ExistenciasPorPresentacion { get; set; } = new();

    public List<ExistenciaTipoCafeDashboardDto> ExistenciasPorTipoCafe { get; set; } = new();

    public List<LoteVencimientoDashboardDto> LotesPorVencer { get; set; } = new();

    public List<LoteVencimientoDashboardDto> LotesVencidos { get; set; } = new();

    public int LotesProducidosPeriodo { get; set; }

    public List<SerieLotesProducidosDashboardDto> SerieLotesProducidos { get; set; } = new();

    public List<LoteRecienteDashboardDto> LotesRecientes { get; set; } = new();
}

public sealed class MovimientoTipoDashboardDto
{
    public required TipoMovimientoLoteCafe Tipo { get; set; }

    public int Cantidad { get; set; }

    public decimal Kg { get; set; }
}

public sealed class MovimientoRecienteDashboardDto
{
    public DateTime Fecha { get; set; }

    public required string Lote { get; set; }

    public required string Presentacion { get; set; }

    public required string TipoCafe { get; set; }

    public required TipoMovimientoLoteCafe TipoMovimiento { get; set; }

    public int Paquetes { get; set; }

    public decimal Kg { get; set; }

    public string? Referencia { get; set; }
}

public sealed class MovimientosDashboardDto
{
    public required DashboardPeriodoDto Periodo { get; set; }

    public decimal IngresosKg { get; set; }

    public decimal SalidasKg { get; set; }

    public decimal AjustesPositivosKg { get; set; }

    public decimal AjustesNegativosKg { get; set; }

    public List<MovimientoTipoDashboardDto> MovimientosPorTipo { get; set; } = new();

    public List<MovimientoRecienteDashboardDto> MovimientosRecientes { get; set; } = new();
}

public sealed class ClientesDashboardDto
{
    public required DashboardPeriodoDto Periodo { get; set; }

    public int Activos { get; set; }

    public int NuevosPeriodo { get; set; }
}
