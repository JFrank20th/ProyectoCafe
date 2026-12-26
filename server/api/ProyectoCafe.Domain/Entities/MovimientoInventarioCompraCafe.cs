namespace ProyectoCafe.Domain.Entities;

/// <summary>
/// Movimiento inmutable del ledger de materia prima de una compra. El peso se
/// guarda siempre positivo; el signo lo determina el tipo de movimiento.
/// </summary>
public sealed class MovimientoInventarioCompraCafe
{
    public int MovimientoInventarioCompraCafeId { get; set; }

    public int CompraCafeId { get; set; }

    public CompraCafe? CompraCafe { get; set; }

    public TipoMovimientoInventarioCompraCafe TipoMovimiento { get; set; }

    public decimal PesoKg { get; set; }

    public DateTime FechaMovimiento { get; set; }

    public int? SecadoCompraCafeId { get; set; }

    public SecadoCompraCafe? SecadoCompraCafe { get; set; }

    public int? LoteCafeId { get; set; }

    public LoteCafeTerminado? LoteCafe { get; set; }

    public string? Referencia { get; set; }

    public string? Observacion { get; set; }

    public int? UsuarioId { get; set; }

    public Usuario? Usuario { get; set; }

    public DateTime CreadoEn { get; set; }

    /// <summary>
    /// Indica si un movimiento <see cref="TipoMovimientoInventarioCompraCafe.ConsumoLote"/>
    /// sigue vigente. Los consumos históricos quedan vigentes por defecto; una
    /// edición los marca como no vigentes y registra un nuevo consumo vigente.
    /// </summary>
    public bool ConsumoVigente { get; set; } = true;

    public int? EdicionConsumoLoteId { get; set; }

    public EdicionConsumoLote? EdicionConsumoLote { get; set; }
}
