using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.DTOs.Compras;

/// <summary>
/// Motivo por el cual una compra no puede eliminarse físicamente sin afectar
/// procesos posteriores o la trazabilidad de otros módulos.
/// </summary>
public enum MotivoBloqueoEliminacionCompraCafe
{
    SecadoRegistrado = 1,
    ConsumidaPorLotes = 2,
    MovimientosInventario = 3,
    CostosLote = 4,
    SaldoConsumido = 5,
    AsociadoLoteCafeTostado = 6,
}

public sealed class UpsertCaficultorRequest
{
    public string? TipoIdentificacion { get; set; }

    public string? NumeroIdentificacion { get; set; }

    public string? Nombre { get; set; }

    public string? Telefono { get; set; }

    public string? Vereda { get; set; }

    public string? Finca { get; set; }

    public string? Observacion { get; set; }

    public EstadoCatalogoCafe? Estado { get; set; }
}

public sealed class CaficultorDto
{
    public required int CaficultorId { get; set; }
    public required string TipoIdentificacion { get; set; }
    public required string NumeroIdentificacion { get; set; }
    public required string Nombre { get; set; }
    public string? Telefono { get; set; }
    public string? Vereda { get; set; }
    public string? Finca { get; set; }
    public string? Observacion { get; set; }
    public required EstadoCatalogoCafe Estado { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
}

public sealed class UpsertTipoCompraCafeRequest
{
    public string? Codigo { get; set; }

    public string? Nombre { get; set; }

    public bool RequiereSecado { get; set; }

    public decimal? PorcentajePrecioCarga { get; set; }

    public EstadoCatalogoCafe? Estado { get; set; }
}

public sealed class TipoCompraCafeDto
{
    public required int TipoCompraCafeId { get; set; }
    public required string Codigo { get; set; }
    public required string Nombre { get; set; }
    public required bool RequiereSecado { get; set; }
    public required decimal PorcentajePrecioCarga { get; set; }
    public required EstadoCatalogoCafe Estado { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
}

public sealed class CreateCompraCafeIncentivoRequest
{
    public ModalidadIncentivoCompraCafe Modalidad { get; set; }

    public decimal? Valor { get; set; }
}

public sealed class CreateCompraCafeRequest
{
    public int CaficultorId { get; set; }

    public DateTime? FechaCompra { get; set; }

    public int TipoCompraCafeId { get; set; }

    public int VariedadCafeId { get; set; }

    public decimal PesoInicialKg { get; set; }

    public decimal? PrecioCarga { get; set; }

    public CreateCompraCafeIncentivoRequest? Incentivo { get; set; }

    public string? Observacion { get; set; }
}

public sealed class UpdateCompraCafeRequest
{
    public int CaficultorId { get; set; }

    public DateTime? FechaCompra { get; set; }

    public int TipoCompraCafeId { get; set; }

    public int VariedadCafeId { get; set; }

    public decimal PesoInicialKg { get; set; }

    public decimal? PrecioCarga { get; set; }

    public CreateCompraCafeIncentivoRequest? Incentivo { get; set; }

    public string? Observacion { get; set; }
}

public sealed class RegistrarSecadoCompraCafeRequest
{
    public DateTime FechaRecoleccion { get; set; }

    public decimal PesoFinalKg { get; set; }

    /// <summary>
    /// Conservado por compatibilidad con clientes anteriores. El valor enviado
    /// se ignora: la fecha de pesaje final se calcula automáticamente con la
    /// fecha actual cuando el secado se marca como completo y queda vacía en
    /// caso contrario.
    /// </summary>
    public DateTime? FechaPesajeFinal { get; set; }

    public bool Completo { get; set; }

    public string? Observacion { get; set; }
}

public sealed class AjustarInventarioCompraCafeRequest
{
    /// <summary>
    /// Saldo disponible objetivo en kilogramos para el inventario de materia
    /// prima de la compra.
    /// </summary>
    public decimal? PesoDisponibleObjetivoKg { get; set; }

    /// <summary>
    /// Alias del saldo disponible objetivo aceptado por compatibilidad.
    /// </summary>
    public decimal? PesoDisponibleKg { get; set; }

    /// <summary>Observación obligatoria del ajuste (máximo 250 caracteres).</summary>
    public string? Observacion { get; set; }
}

public sealed class CompraCafeFiltro
{
    public int? NumeroCompra { get; set; }

    public int? CaficultorId { get; set; }

    public int? TipoCompraCafeId { get; set; }

    public DateTime? FechaDesde { get; set; }

    public DateTime? FechaHasta { get; set; }
}

public sealed class UpsertVariedadCafeRequest
{
    public string? Codigo { get; set; }

    public string? Nombre { get; set; }

    public EstadoCatalogoCafe? Estado { get; set; }
}

public sealed class VariedadCafeDto
{
    public required int VariedadCafeId { get; set; }
    public required string Codigo { get; set; }
    public required string Nombre { get; set; }
    public required EstadoCatalogoCafe Estado { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
}

public sealed class CompraCafeIncentivoDto
{
    public required int CompraCafeIncentivoId { get; set; }
    public required ModalidadIncentivoCompraCafe ModalidadAplicada { get; set; }
    public required decimal ValorAplicado { get; set; }
    public required decimal MontoCalculado { get; set; }
}

public sealed class SecadoCompraCafeDto
{
    public required int SecadoCompraCafeId { get; set; }
    public required int CompraCafeId { get; set; }
    public required DateTime FechaRecoleccion { get; set; }
    public required decimal PesoFinalKg { get; set; }
    public DateTime? FechaPesajeFinal { get; set; }
    public required bool Completo { get; set; }
    public required decimal ReduccionKg { get; set; }
    public required decimal ReduccionPorcentaje { get; set; }
    public string? Observacion { get; set; }
    public int? RegistradoPorUsuarioId { get; set; }
    public required DateTime CreadoEn { get; set; }
}

public sealed class CompraCafeEventoDto
{
    public required int CompraCafeEventoId { get; set; }
    public required TipoEventoCompraCafe TipoEvento { get; set; }
    public required DateTime FechaEvento { get; set; }
    public string? Descripcion { get; set; }
    public int? UsuarioId { get; set; }
}

public sealed class CompraCafeConsumoLoteDto
{
    public required int MovimientoInventarioCompraCafeId { get; set; }
    public required int LoteCafeId { get; set; }
    public required string CodigoLote { get; set; }
    public required decimal PesoKg { get; set; }
    public required DateTime FechaMovimiento { get; set; }
    public required bool EsMezcla { get; set; }
    public decimal? PesoMateriaPrimaKg { get; set; }
    public decimal? PesoProducidoKg { get; set; }
}

public sealed class CompraCafeResumenDto
{
    public required int CompraCafeId { get; set; }
    public required int NumeroCompra { get; set; }
    public required DateTime FechaCompra { get; set; }
    public required int CaficultorId { get; set; }
    public required string CaficultorNombreAplicado { get; set; }
    public required string CaficultorIdentificacionAplicada { get; set; }
    public required int TipoCompraCafeId { get; set; }
    public required string TipoCompraCodigoAplicado { get; set; }
    public required string TipoCompraNombreAplicado { get; set; }
    public int? VariedadCafeId { get; set; }
    public string? VariedadCodigoAplicado { get; set; }
    public string? VariedadNombreAplicado { get; set; }
    public required bool RequiereSecadoAplicado { get; set; }
    public required decimal PesoInicialKg { get; set; }
    /// <summary>
    /// Peso final del café seco: peso inicial si el proceso no requiere secado
    /// o el secado aún no está completo; peso final registrado cuando el secado
    /// está completo.
    /// </summary>
    public required decimal PesoFinalKg { get; set; }
    public required decimal PrecioCargaAplicado { get; set; }
    public required decimal PesoCargaKgAplicado { get; set; }
    public required decimal PorcentajePrecioCargaAplicado { get; set; }
    public required decimal ValorBase { get; set; }
    public required decimal ValorIncentivos { get; set; }
    public required decimal TotalPagar { get; set; }
    public string? Observacion { get; set; }
    public required DateTime CreadoEn { get; set; }
}

public sealed class CompraCafeDetalleDto
{
    public required int CompraCafeId { get; set; }
    public required int NumeroCompra { get; set; }
    public required DateTime FechaCompra { get; set; }
    public required int CaficultorId { get; set; }
    public required string CaficultorNombreAplicado { get; set; }
    public required string CaficultorIdentificacionAplicada { get; set; }
    public required int TipoCompraCafeId { get; set; }
    public required string TipoCompraCodigoAplicado { get; set; }
    public required string TipoCompraNombreAplicado { get; set; }
    public int? VariedadCafeId { get; set; }
    public string? VariedadCodigoAplicado { get; set; }
    public string? VariedadNombreAplicado { get; set; }
    public required bool RequiereSecadoAplicado { get; set; }
    public required decimal PesoInicialKg { get; set; }
    public required decimal PesoFinalKg { get; set; }
    public required decimal PrecioCargaAplicado { get; set; }
    public required decimal PesoCargaKgAplicado { get; set; }
    public required decimal PorcentajePrecioCargaAplicado { get; set; }
    public required decimal ValorBase { get; set; }
    public required decimal ValorIncentivos { get; set; }
    public required decimal TotalPagar { get; set; }
    public string? Observacion { get; set; }
    public int? RegistradoPorUsuarioId { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
    public required bool PuedeEditarse { get; set; }
    public MotivoBloqueoEliminacionCompraCafe? MotivoBloqueoEdicion { get; set; }
    public required bool PuedeAjustarInventario { get; set; }
    public MotivoBloqueoEliminacionCompraCafe? MotivoBloqueoAjusteInventario { get; set; }
    public required bool PuedeEliminarse { get; set; }
    public MotivoBloqueoEliminacionCompraCafe? MotivoBloqueoEliminacion { get; set; }
    public List<CompraCafeIncentivoDto> Incentivos { get; set; } = new();
    public List<SecadoCompraCafeDto> Secados { get; set; } = new();
    public InventarioCompraCafeResumenDto? Inventario { get; set; }
    public List<MovimientoInventarioCompraCafeDto> MovimientosInventario { get; set; } = new();
    public List<CompraCafeConsumoLoteDto> ConsumosLote { get; set; } = new();
    public List<CompraCafeEventoDto> Eventos { get; set; } = new();
}
