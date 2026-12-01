namespace ProyectoCafe.Domain.Entities;

/// <summary>
/// Tipos de movimiento del ledger de materia prima por compra.
/// </summary>
public enum TipoMovimientoInventarioCompraCafe
{
    EntradaCompra = 1,
    EntradaSecado = 2,
    ConsumoLote = 3,
    ReversaConsumo = 4,
    AjustePositivo = 5,
    AjusteNegativo = 6,
}

/// <summary>
/// Estado calculado del inventario de una compra. No se persiste: se deriva de
/// los pesos comprados, secados, consumidos y disponibles.
/// </summary>
public enum EstadoInventarioCompraCafe
{
    PendienteSecado = 1,
    EnSecado = 2,
    SecadoCompletado = 3,
    ParcialmenteUtilizada = 4,
    Agotada = 5,
}

/// <summary>
/// Saldo actual de materia prima de una compra. La fuente de auditoría es el
/// ledger de <see cref="MovimientoInventarioCompraCafe"/>; este registro se
/// actualiza en la misma transacción y protege la concurrencia con RowVersion.
/// </summary>
public sealed class InventarioCompraCafe
{
    public int InventarioCompraCafeId { get; set; }

    public int CompraCafeId { get; set; }

    public CompraCafe? CompraCafe { get; set; }

    public decimal PesoDisponibleKg { get; set; }

    public decimal PesoConsumidoKg { get; set; }

    public DateTime CreadoEn { get; set; }

    public DateTime? ActualizadoEn { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
