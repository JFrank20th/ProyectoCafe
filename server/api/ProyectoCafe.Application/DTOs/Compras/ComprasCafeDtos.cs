using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.DTOs.Compras;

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

    public decimal? ValorAdicionalPorKg { get; set; }

    public EstadoCatalogoCafe? Estado { get; set; }
}

public sealed class TipoCompraCafeDto
{
    public required int TipoCompraCafeId { get; set; }
    public required string Codigo { get; set; }
    public required string Nombre { get; set; }
    public required bool RequiereSecado { get; set; }
    public required decimal PorcentajePrecioCarga { get; set; }
    public required decimal ValorAdicionalPorKg { get; set; }
    public required EstadoCatalogoCafe Estado { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
}

public sealed class UpsertIncentivoCompraCafeRequest
{
    public string? Codigo { get; set; }

    public string? Nombre { get; set; }

    public ModalidadIncentivoCompraCafe Modalidad { get; set; }

    public decimal? Valor { get; set; }

    public EstadoCatalogoCafe? Estado { get; set; }
}

public sealed class IncentivoCompraCafeDto
{
    public required int IncentivoCompraCafeId { get; set; }
    public required string Codigo { get; set; }
    public required string Nombre { get; set; }
    public required ModalidadIncentivoCompraCafe Modalidad { get; set; }
    public required decimal Valor { get; set; }
    public required EstadoCatalogoCafe Estado { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
}

public sealed class CreateCompraCafeRequest
{
    public int CaficultorId { get; set; }

    public DateTime? FechaCompra { get; set; }

    public int TipoCompraCafeId { get; set; }

    public int VariedadCafeId { get; set; }

    public decimal PesoInicialKg { get; set; }

    public decimal? PrecioCarga { get; set; }

    public List<int> IncentivoIds { get; set; } = new();

    public string? Observacion { get; set; }
}

public sealed class RegistrarSecadoCompraCafeRequest
{
    public DateTime FechaRecoleccion { get; set; }

    public decimal PesoEntradaKg { get; set; }

    public decimal PesoFinalKg { get; set; }

    public DateTime? FechaPesajeFinal { get; set; }

    public string? Observacion { get; set; }
}

public sealed class CompraCafeFiltro
{
    public int? NumeroCompra { get; set; }

    public int? CaficultorId { get; set; }

    public int? TipoCompraCafeId { get; set; }

    public int? Estado { get; set; }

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
    public required int IncentivoCompraCafeId { get; set; }
    public required string CodigoAplicado { get; set; }
    public required string NombreAplicado { get; set; }
    public required ModalidadIncentivoCompraCafe ModalidadAplicada { get; set; }
    public required decimal ValorAplicado { get; set; }
    public required decimal MontoCalculado { get; set; }
}

public sealed class SecadoCompraCafeDto
{
    public required int SecadoCompraCafeId { get; set; }
    public required int CompraCafeId { get; set; }
    public required DateTime FechaRecoleccion { get; set; }
    public required decimal PesoEntradaKg { get; set; }
    public required decimal PesoFinalKg { get; set; }
    public DateTime? FechaPesajeFinal { get; set; }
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
    public required decimal PrecioCargaAplicado { get; set; }
    public required decimal PesoCargaKgAplicado { get; set; }
    public required decimal PorcentajePrecioCargaAplicado { get; set; }
    public required decimal ValorAdicionalPorKgAplicado { get; set; }
    public required decimal ValorBase { get; set; }
    public required decimal ValorIncentivos { get; set; }
    public required decimal TotalPagar { get; set; }
    public required EstadoCompraCafe Estado { get; set; }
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
    public required decimal PrecioCargaAplicado { get; set; }
    public required decimal PesoCargaKgAplicado { get; set; }
    public required decimal PorcentajePrecioCargaAplicado { get; set; }
    public required decimal ValorAdicionalPorKgAplicado { get; set; }
    public required decimal ValorBase { get; set; }
    public required decimal ValorIncentivos { get; set; }
    public required decimal TotalPagar { get; set; }
    public required EstadoCompraCafe Estado { get; set; }
    public string? Observacion { get; set; }
    public int? RegistradoPorUsuarioId { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
    public List<CompraCafeIncentivoDto> Incentivos { get; set; } = new();
    public List<SecadoCompraCafeDto> Secados { get; set; } = new();
    public InventarioCompraCafeResumenDto? Inventario { get; set; }
    public List<MovimientoInventarioCompraCafeDto> MovimientosInventario { get; set; } = new();
    public List<CompraCafeConsumoLoteDto> ConsumosLote { get; set; } = new();
    public List<CompraCafeEventoDto> Eventos { get; set; } = new();
}
