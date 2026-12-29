using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.DTOs.Inventario;

public sealed class CreateLoteCafeRequest
{
    public string? CodigoLote { get; set; }

    public DateOnly FechaProduccion { get; set; }

    public DateOnly? FechaEnvasado { get; set; }

    public DateOnly? FechaVencimiento { get; set; }

    public string? Observacion { get; set; }

    public int? TipoTuesteCafeId { get; set; }

    /// <summary>Materia prima consumida del inventario de Compras.</summary>
    public List<ConsumoLoteCafeRequest> Consumos { get; set; } = new();

    /// <summary>Producto terminado que ingresa al lote en la misma transacci�n.</summary>
    public List<IngresoLoteCafeRequest> Ingresos { get; set; } = new();
}

public sealed class ConsumoLoteCafeRequest
{
    public int CompraCafeId { get; set; }

    public decimal PesoKg { get; set; }
}

public sealed class IngresoLoteCafeRequest
{
    public int PresentacionCafeId { get; set; }

    public int TipoCafeId { get; set; }

    public int CantidadPaquetes { get; set; }
}

public sealed class RegistrarMovimientoRequest
{
    public TipoMovimientoLoteCafe TipoMovimiento { get; set; }

    public int PresentacionCafeId { get; set; }

    public int TipoCafeId { get; set; }

    public int CantidadPaquetes { get; set; }

    public string? Referencia { get; set; }

    public string? Observacion { get; set; }

    public DateTime? FechaMovimiento { get; set; }
}

/// <summary>
/// Regularización auditada de la materia prima consumida por un lote histórico.
/// Los consumos descuentan saldo actual de las compras seleccionadas.
/// </summary>
public sealed class RegularizarTrazabilidadLoteCafeRequest
{
    public List<ConsumoLoteCafeRequest> Consumos { get; set; } = new();
}

/// <summary>
/// Edición auditada de los consumos de materia prima de un lote existente.
/// </summary>
public sealed class ActualizarConsumosLoteRequest
{
    public List<ConsumoLoteCafeRequest> Consumos { get; set; } = new();

    public string? Observacion { get; set; }
}

/// <summary>
/// Edición de los datos identificatorios del lote: código y fecha de tueste.
/// La fecha de vencimiento siempre se recalcula en el backend.
/// </summary>
public sealed class ActualizarLoteCafeRequest
{
    public string? CodigoLote { get; set; }

    public DateOnly FechaProduccion { get; set; }
}

public sealed class UpsertPresentacionCafeRequest
{
    public string? Codigo { get; set; }

    public string? Nombre { get; set; }

    public int? PesoUnitarioGramos { get; set; }

    public EstadoCatalogoCafe? Estado { get; set; }
}

public sealed class UpsertTipoCafeRequest
{
    public string? Codigo { get; set; }

    public string? Nombre { get; set; }

    public EstadoCatalogoCafe? Estado { get; set; }
}

public sealed class LoteCafeResumenDto
{
    public required int LoteCafeId { get; set; }
    public required string CodigoLote { get; set; }
    public required DateOnly FechaProduccion { get; set; }
    public DateOnly? FechaEnvasado { get; set; }
    public DateOnly? FechaVencimiento { get; set; }
    public required EstadoLoteCafe Estado { get; set; }
    public string? Observacion { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
    public int? VariedadCafeId { get; set; }
    public string? VariedadCafeNombre { get; set; }
    public int? TipoTuesteCafeId { get; set; }
    public string? TipoTuesteCafeNombre { get; set; }
    public int? TipoCompraCafeId { get; set; }
    public string? TipoCompraCafeNombre { get; set; }
    public bool EsMezcla { get; set; }
    public decimal? PesoMateriaPrimaKg { get; set; }
    public decimal? PesoProducidoKg { get; set; }
    public decimal? RendimientoPorcentaje { get; set; }
    public bool TrazabilidadCompleta { get; set; }
    public DateTime? TrazabilidadRegularizadaEn { get; set; }
    public int? RegularizadoPorUsuarioId { get; set; }
    public bool PuedeEliminarse { get; set; }
    public bool PuedeEditarMateriaPrima { get; set; }
    public bool PuedeEditarLote { get; set; }
    public List<string> MotivosNoEditarMateriaPrima { get; set; } = new();
    public List<string> MotivosNoEditarLote { get; set; } = new();
    public List<string> MotivosNoEliminarLote { get; set; } = new();
    public List<LoteCafeVariedadDto> Variedades { get; set; } = new();
    public List<LoteCafeTipoCompraDto> TiposCompra { get; set; } = new();
    public List<LoteCafeConsumoDto> Consumos { get; set; } = new();
    public List<PaqueteProduccionInicialCafeDto> PaquetesProduccionInicial { get; set; } = new();
    public int TotalPaquetes { get; set; }
    public decimal TotalPesoNetoKg { get; set; }
}

public sealed class PaqueteProduccionInicialCafeDto
{
    public required int PresentacionCafeId { get; set; }
    public required string PresentacionNombre { get; set; }
    public required int PesoUnitarioGramos { get; set; }
    public required int CantidadPaquetes { get; set; }
}

public sealed class LoteCafeDetalleDto
{
    public required int LoteCafeId { get; set; }
    public required string CodigoLote { get; set; }
    public required DateOnly FechaProduccion { get; set; }
    public DateOnly? FechaEnvasado { get; set; }
    public DateOnly? FechaVencimiento { get; set; }
    public required EstadoLoteCafe Estado { get; set; }
    public string? Observacion { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
    public int? VariedadCafeId { get; set; }
    public string? VariedadCafeNombre { get; set; }
    public int? TipoTuesteCafeId { get; set; }
    public string? TipoTuesteCafeNombre { get; set; }
    public int? TipoCompraCafeId { get; set; }
    public string? TipoCompraCafeNombre { get; set; }
    public bool EsMezcla { get; set; }
    public decimal? PesoMateriaPrimaKg { get; set; }
    public decimal? PesoProducidoKg { get; set; }
    public decimal? RendimientoPorcentaje { get; set; }
    public bool TrazabilidadCompleta { get; set; }
    public DateTime? TrazabilidadRegularizadaEn { get; set; }
    public int? RegularizadoPorUsuarioId { get; set; }
    public bool PuedeEliminarse { get; set; }
    public bool PuedeEditarMateriaPrima { get; set; }
    public bool PuedeEditarLote { get; set; }
    public List<string> MotivosNoEditarMateriaPrima { get; set; } = new();
    public List<string> MotivosNoEditarLote { get; set; } = new();
    public List<string> MotivosNoEliminarLote { get; set; } = new();
    public List<LoteCafeVariedadDto> Variedades { get; set; } = new();
    public List<LoteCafeTipoCompraDto> TiposCompra { get; set; } = new();
    public List<LoteCafeConsumoDto> Consumos { get; set; } = new();
    public int TotalPaquetes { get; set; }
    public decimal TotalPesoNetoKg { get; set; }
}

public sealed class LoteCafeVariedadDto
{
    public required int VariedadCafeId { get; set; }
    public required string Nombre { get; set; }
}

public sealed class LoteCafeTipoCompraDto
{
    public required int TipoCompraCafeId { get; set; }
    public required string Nombre { get; set; }
}

public sealed class LoteCafeConsumoDto
{
    public required int MovimientoInventarioCompraCafeId { get; set; }
    public required int CompraCafeId { get; set; }
    public required int NumeroCompra { get; set; }
    public required string CaficultorNombreAplicado { get; set; }
    public int? VariedadCafeId { get; set; }
    public string? VariedadNombreAplicado { get; set; }
    public required int TipoCompraCafeId { get; set; }
    public required string TipoCompraNombreAplicado { get; set; }
    public required decimal PesoKg { get; set; }
    public required DateTime FechaMovimiento { get; set; }
}

public sealed class ExistenciaCafeDto
{
    public required int LoteCafeExistenciaId { get; set; }
    public required int LoteCafeId { get; set; }
    public required int PresentacionCafeId { get; set; }
    public required string PresentacionCodigo { get; set; }
    public required string PresentacionNombre { get; set; }
    public required EstadoCatalogoCafe PresentacionEstado { get; set; }
    public required int TipoCafeId { get; set; }
    public required string TipoCafeCodigo { get; set; }
    public required string TipoCafeNombre { get; set; }
    public required EstadoCatalogoCafe TipoCafeEstado { get; set; }
    public required int CantidadPaquetes { get; set; }
    public required int PesoUnitarioGramos { get; set; }
    public required decimal PesoNetoKg { get; set; }
    public DateTime? ActualizadoEn { get; set; }
}

public sealed class MovimientoCafeDto
{
    public required int MovimientoLoteCafeId { get; set; }
    public required int LoteCafeExistenciaId { get; set; }
    public required int LoteCafeId { get; set; }
    public required TipoMovimientoLoteCafe TipoMovimiento { get; set; }
    public required OrigenMovimientoLoteCafe OrigenMovimiento { get; set; }
    public required int CantidadPaquetes { get; set; }
    public required decimal PesoNetoKg { get; set; }
    public required DateTime FechaMovimiento { get; set; }
    public string? Referencia { get; set; }
    public string? Observacion { get; set; }
    public int? UsuarioId { get; set; }
    public required DateTime CreadoEn { get; set; }
    public required int PresentacionCafeId { get; set; }
    public required string PresentacionCodigo { get; set; }
    public required string PresentacionNombre { get; set; }
    public required int TipoCafeId { get; set; }
    public required string TipoCafeCodigo { get; set; }
    public required string TipoCafeNombre { get; set; }
}

public sealed class PresentacionCafeDto
{
    public required int PresentacionCafeId { get; set; }
    public required string Codigo { get; set; }
    public required string Nombre { get; set; }
    public required int PesoUnitarioGramos { get; set; }
    public required EstadoCatalogoCafe Estado { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
}

public sealed class TipoCafeDto
{
    public required int TipoCafeId { get; set; }
    public required string Codigo { get; set; }
    public required string Nombre { get; set; }
    public required EstadoCatalogoCafe Estado { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
}

public sealed class UpsertTipoTuesteCafeRequest
{
    public string? Codigo { get; set; }

    public string? Nombre { get; set; }

    public EstadoCatalogoCafe? Estado { get; set; }
}

public sealed class TipoTuesteCafeDto
{
    public required int TipoTuesteCafeId { get; set; }
    public required string Codigo { get; set; }
    public required string Nombre { get; set; }
    public required EstadoCatalogoCafe Estado { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
}
