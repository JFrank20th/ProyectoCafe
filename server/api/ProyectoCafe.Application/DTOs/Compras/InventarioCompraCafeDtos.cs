using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.DTOs.Compras;

public sealed class InventarioCompraCafeFiltro
{
    public int? NumeroCompra { get; set; }

    public int? CaficultorId { get; set; }

    public int? VariedadCafeId { get; set; }

    public int? TipoCompraCafeId { get; set; }

    /// <summary>Filtra por <see cref="EstadoInventarioCompraCafe"/> calculado.</summary>
    public int? Estado { get; set; }

    /// <summary>Si es true, solo devuelve compras con saldo disponible.</summary>
    public bool? SoloDisponibles { get; set; }
}

public sealed class InventarioCompraCafeResumenDto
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

    /// <summary>Peso inicial comprado.</summary>
    public required decimal PesoInicialKg { get; set; }

    /// <summary>Suma de los pesos de entrada de todas las etapas de secado.</summary>
    public required decimal PesoEntradaSecadoKg { get; set; }

    /// <summary>Suma de los pesos finales liberados por las etapas de secado.</summary>
    public required decimal PesoFinalSecadoKg { get; set; }

    /// <summary>Peso que aún no ha entrado a ninguna etapa de secado.</summary>
    public required decimal PesoPendienteSecadoKg { get; set; }

    public required decimal PesoConsumidoKg { get; set; }

    /// <summary>Ajustes positivos menos ajustes negativos.</summary>
    public required decimal PesoAjustadoKg { get; set; }

    public required decimal PesoDisponibleKg { get; set; }

    public required EstadoInventarioCompraCafe Estado { get; set; }

    public required int CantidadEtapasSecado { get; set; }

    public required DateTime CreadoEn { get; set; }

    public DateTime? ActualizadoEn { get; set; }
}

public sealed class MovimientoInventarioCompraCafeDto
{
    public required int MovimientoInventarioCompraCafeId { get; set; }
    public required int CompraCafeId { get; set; }
    public required TipoMovimientoInventarioCompraCafe TipoMovimiento { get; set; }
    public required decimal PesoKg { get; set; }
    public required DateTime FechaMovimiento { get; set; }
    public int? SecadoCompraCafeId { get; set; }
    public int? LoteCafeId { get; set; }
    public string? Referencia { get; set; }
    public string? Observacion { get; set; }
    public int? UsuarioId { get; set; }
    public required DateTime CreadoEn { get; set; }
}

public sealed class InventarioCompraCafeDetalleDto
{
    public required InventarioCompraCafeResumenDto Inventario { get; set; }

    public List<SecadoCompraCafeDto> Secados { get; set; } = new();

    public List<MovimientoInventarioCompraCafeDto> Movimientos { get; set; } = new();

    public List<CompraCafeEventoDto> Eventos { get; set; } = new();
}

public sealed class AjusteInventarioCompraCafeRequest
{
    /// <summary>Solo admite AjustePositivo (5) o AjusteNegativo (6).</summary>
    public TipoMovimientoInventarioCompraCafe TipoMovimiento { get; set; }

    public decimal PesoKg { get; set; }

    public string? Observacion { get; set; }
}
