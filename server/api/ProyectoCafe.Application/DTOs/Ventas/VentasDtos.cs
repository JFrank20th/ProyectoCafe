using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.DTOs.Ventas;

public sealed class VentaFiltro
{
    public int? NumeroVenta { get; set; }

    public List<int>? ClienteId { get; set; }

    public bool? SinCliente { get; set; }

    public List<int>? Estado { get; set; }

    public List<int>? EstadoEntrega { get; set; }

    public List<int>? EstadoPago { get; set; }

    public DateOnly? FechaDesde { get; set; }

    public DateOnly? FechaHasta { get; set; }

    public List<int>? LoteCafeId { get; set; }
}

public sealed class VentaListadoItemDto
{
    public required int VentaId { get; set; }
    public required int NumeroVenta { get; set; }
    public required DateTime FechaVenta { get; set; }
    public int? ClienteId { get; set; }
    public string? ClienteNombre { get; set; }
    public required EstadoVenta Estado { get; set; }
    public required EstadoEntregaVenta EstadoEntrega { get; set; }
    public EstadoPagoVenta? EstadoPago { get; set; }
    public required decimal MontoPagado { get; set; }
    public required decimal SaldoPendiente { get; set; }
    public required decimal Total { get; set; }
    public required decimal DescuentoTotal { get; set; }
    public required int Unidades { get; set; }
    public List<string> CodigosLote { get; set; } = new();
    public List<VentaListadoPresentacionDto> Presentaciones { get; set; } = new();
}

public sealed class VentaListadoPresentacionDto
{
    public required int PresentacionCafeId { get; set; }
    public required string PresentacionCodigo { get; set; }
    public required string PresentacionNombre { get; set; }
    public required int PesoUnitarioGramos { get; set; }
    public required int CantidadPaquetes { get; set; }
}

public sealed class VentaListadoResumenDto
{
    public required int Productos { get; set; }
    public required decimal Total { get; set; }
    public required decimal Pagado { get; set; }
    public required decimal Saldo { get; set; }
}

public sealed class VentaListadoResultado
{
    public required IReadOnlyList<VentaListadoItemDto> Items { get; set; }
    public required int Total { get; set; }
    public required VentaListadoResumenDto Resumen { get; set; }
}

public sealed class VentaListadoDto
{
    public required IReadOnlyList<VentaListadoItemDto> Items { get; set; }
    public required int Total { get; set; }
    public required int Pagina { get; set; }
    public required int TamanoPagina { get; set; }
    public required int TotalPaginas { get; set; }
    public required VentaListadoResumenDto Resumen { get; set; }
}

public enum VentaResumenClientesOrden
{
    Cliente = 1,
    Ventas = 2,
    Unidades = 3,
    Total = 4,
    Pagado = 5,
    Saldo = 6,
    UltimaVenta = 7,
}

public sealed class VentaResumenClientesItemDto
{
    public int? ClienteId { get; set; }
    public string? ClienteNombre { get; set; }
    public required int VentasRegistradas { get; set; }
    public required int VentasNoComputables { get; set; }
    public required int Unidades { get; set; }
    public required decimal Total { get; set; }
    public required decimal Pagado { get; set; }
    public required decimal Saldo { get; set; }
    public required DateTime UltimaVenta { get; set; }
}

public sealed class VentaResumenClientesResultado
{
    public required IReadOnlyList<VentaResumenClientesItemDto> Items { get; set; }
    public required int TotalGrupos { get; set; }
    public required int TotalVentas { get; set; }
    public required int TotalVentasRegistradas { get; set; }
    public required int TotalVentasNoComputables { get; set; }
    public required VentaListadoResumenDto Resumen { get; set; }
}

public sealed class VentaResumenClientesDto
{
    public required IReadOnlyList<VentaResumenClientesItemDto> Items { get; set; }
    public required int TotalGrupos { get; set; }
    public required int TotalVentas { get; set; }
    public required int TotalVentasRegistradas { get; set; }
    public required int TotalVentasNoComputables { get; set; }
    public required int Pagina { get; set; }
    public required int TamanoPagina { get; set; }
    public required int TotalPaginas { get; set; }
    public required VentaListadoResumenDto Resumen { get; set; }
}

public sealed class LoteVentaOpcionDto
{
    public required int LoteCafeId { get; set; }
    public required string CodigoLote { get; set; }
    public required DateOnly FechaProduccion { get; set; }
}

public sealed class CreateDescuentoVentaDetalleRequest
{
    public ModalidadDescuento Modalidad { get; set; }

    public decimal Valor { get; set; }
}

public sealed class CreateVentaDetalleRequest
{
    public int LoteCafeId { get; set; }

    public int PresentacionCafeId { get; set; }

    public int TipoCafeId { get; set; }

    public int PrecioVentaId { get; set; }

    public int CantidadPaquetes { get; set; }

    public bool EsObsequio { get; set; }

    public string? MotivoObsequio { get; set; }

    public CreateDescuentoVentaDetalleRequest? Descuento { get; set; }
}

public sealed class CreateVentaRequest
{
    public int? ClienteId { get; set; }

    public int? VendedorId { get; set; }

    public DateTime? FechaVenta { get; set; }

    public string? Observacion { get; set; }

    public EstadoEntregaVenta EstadoEntrega { get; set; } = EstadoEntregaVenta.PendientePreparacion;

    public List<CreatePagoVentaRequest> Pagos { get; set; } = new();

    public List<CreateVentaDetalleRequest> Detalles { get; set; } = new();
}

public sealed class VentaDetalleDto
{
    public required int VentaDetalleId { get; set; }
    public required int PresentacionCafeId { get; set; }
    public required string PresentacionCodigo { get; set; }
    public required string PresentacionNombre { get; set; }
    public required int TipoCafeId { get; set; }
    public required string TipoCafeCodigo { get; set; }
    public required string TipoCafeNombre { get; set; }
    public required int PrecioVentaId { get; set; }
    public required int CantidadPaquetes { get; set; }
    public required decimal PrecioUnitario { get; set; }
    public required decimal Subtotal { get; set; }
    public required decimal DescuentoMonto { get; set; }
    public decimal? DescuentoPorcentaje { get; set; }
    public required decimal SubtotalNeto { get; set; }
    public bool EsObsequio { get; set; }
    public string? MotivoObsequio { get; set; }
    public decimal? PrecioReferenciaUnitario { get; set; }
    public int? LoteCafeId { get; set; }
    public string? CodigoLote { get; set; }
    public decimal? CostoUnitarioMateriaPrimaAplicado { get; set; }
    public decimal? CostoUnitarioProduccionAplicado { get; set; }
    public decimal? CostoMateriaPrimaTotalAplicado { get; set; }
    public decimal? CostoProduccionTotalAplicado { get; set; }
    public decimal? CostoUnitarioProduccionActualizado { get; set; }
    public decimal CostoProduccionTotalAjustes { get; set; }
    public decimal? CostoProduccionTotalActualizado { get; set; }
    public TipoCosteoAplicado? TipoCosteoAplicado { get; set; }
    public decimal? UtilidadLinea { get; set; }
    public decimal? MargenLinea { get; set; }
    public List<AjusteCostoVentaDto> AjustesCosto { get; set; } = new();
}

/// <summary>
/// Ajuste trazable aplicado a una línea de venta por un costo posterior.
/// </summary>
public sealed class AjusteCostoVentaDto
{
    public required int AjusteCostoVentaId { get; set; }
    public required int CostoLoteId { get; set; }
    public string? Concepto { get; set; }
    public required int CantidadPaquetes { get; set; }
    public required decimal CostoUnitarioAnterior { get; set; }
    public required decimal CostoUnitarioNuevo { get; set; }
    public required decimal Monto { get; set; }
    public required DateTime FechaAjuste { get; set; }
    public int? UsuarioId { get; set; }
    public string? Observacion { get; set; }
}

public sealed class VentaDto
{
    public required int VentaId { get; set; }
    public required int NumeroVenta { get; set; }
    public required DateTime FechaVenta { get; set; }
    public int? ClienteId { get; set; }
    public string? ClienteNombre { get; set; }
    public int? VendedorId { get; set; }
    public string? VendedorNombre { get; set; }
    public required EstadoVenta Estado { get; set; }
    public required EstadoEntregaVenta EstadoEntrega { get; set; }
    public DateTime? CanceladoEn { get; set; }
    public string? MotivoCancelacion { get; set; }
    public DateTime? AnuladoEn { get; set; }
    public string? MotivoAnulacion { get; set; }
    public required EstadoPagoVenta EstadoPago { get; set; }
    public required decimal MontoPagado { get; set; }
    public required decimal SaldoPendiente { get; set; }
    public string? Observacion { get; set; }
    public required decimal Total { get; set; }
    public required decimal DescuentoTotal { get; set; }

    /// <summary>
    /// Costo de producción actualizado de la venta: suma de los snapshots
    /// originales más los ajustes posteriores activos.
    /// </summary>
    public decimal? CostoProduccionAplicado { get; set; }

    /// <summary>Suma de los snapshots originales de costo de producción.</summary>
    public decimal? CostoProduccionOriginal { get; set; }

    /// <summary>Suma de los ajustes posteriores de costo de producción.</summary>
    public decimal CostoProduccionAjustes { get; set; }

    public decimal? UtilidadBruta { get; set; }
    public decimal? MargenBruto { get; set; }
    public ComisionVentaDto? Comision { get; set; }
    public required DateTime CreadoEn { get; set; }
    public List<VentaDetalleDto> Detalles { get; set; } = new();
    public List<PagoVentaDto> Pagos { get; set; } = new();
}

/// <summary>
/// Vista previa de costo y margen para el formulario de venta. No escribe datos.
/// </summary>
public sealed class PrevisualizacionVentaDto
{
    public required int LoteCafeId { get; set; }
    public required string CodigoLote { get; set; }
    public required int PresentacionCafeId { get; set; }
    public required string PresentacionCodigo { get; set; }
    public required string PresentacionNombre { get; set; }
    public required int TipoCafeId { get; set; }
    public required string TipoCafeCodigo { get; set; }
    public required string TipoCafeNombre { get; set; }
    public required int CantidadPaquetes { get; set; }
    public int? PrecioVentaId { get; set; }
    public decimal? PrecioUnitario { get; set; }
    public decimal? PrecioReferenciaUnitario { get; set; }
    public decimal? Subtotal { get; set; }
    public bool EsObsequio { get; set; }
    public decimal? CostoUnitarioMateriaPrima { get; set; }
    public decimal? CostoMateriaPrimaTotal { get; set; }
    public decimal? CostoUnitarioProduccion { get; set; }
    public decimal? CostoProduccionTotal { get; set; }
    public decimal? Utilidad { get; set; }
    public decimal? MargenPorcentaje { get; set; }
    public TipoCosteoAplicado TipoCosteoAplicado { get; set; } = TipoCosteoAplicado.SinCosto;
    public string? Advertencia { get; set; }
}

public sealed class UpdateEstadoEntregaVentaRequest
{
    public EstadoEntregaVenta EstadoEntrega { get; set; }
}

public sealed class CancelVentaRequest
{
    public string? Motivo { get; set; }
}

public sealed class AnulateVentaRequest
{
    public string? Motivo { get; set; }
}

public sealed class AnularPagoVentaRequest
{
    public string? Motivo { get; set; }
}

public sealed class CreatePagoVentaRequest
{
    public decimal Monto { get; set; }

    public DateOnly? FechaPago { get; set; }

    public string? MetodoPago { get; set; }

    public string? Referencia { get; set; }
}

public sealed class ResumenFinancieroVentaDto
{
    public required int VentaId { get; set; }
    public required decimal Total { get; set; }
    public required decimal MontoPagado { get; set; }
    public required decimal SaldoPendiente { get; set; }
    public required EstadoPagoVenta EstadoPago { get; set; }
    public List<PagoVentaDto> Pagos { get; set; } = new();
}

public sealed class PagoVentaDto
{
    public required int PagoVentaId { get; set; }
    public required int VentaId { get; set; }
    public required decimal Monto { get; set; }
    public required DateOnly FechaPago { get; set; }
    public required string MetodoPago { get; set; }
    public string? Referencia { get; set; }
    public int? UsuarioId { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? AnuladoEn { get; set; }
    public int? AnuladoPorUsuarioId { get; set; }
    public string? MotivoAnulacion { get; set; }
}