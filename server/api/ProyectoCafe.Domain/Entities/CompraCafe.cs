namespace ProyectoCafe.Domain.Entities;

public enum EstadoCompraCafe
{
    Registrada = 1,
    SecadoCompletado = 2,
}

public enum ModalidadIncentivoCompraCafe
{
    ValorFijoPorKg = 1,
    PorcentajeSobreValorBase = 2,
}

public enum TipoEventoCompraCafe
{
    Registro = 1,
    SecadoRegistrado = 2,
}

public sealed class CompraCafe
{
    public int CompraCafeId { get; set; }

    public int NumeroCompra { get; set; }

    /// <summary>Fecha de la compra normalizada a fecha (sin hora).</summary>
    public DateTime FechaCompra { get; set; }

    public int CaficultorId { get; set; }

    public Caficultor? Caficultor { get; set; }

    public int TipoCompraCafeId { get; set; }

    public TipoCompraCafe? TipoCompraCafe { get; set; }

    /// <summary>
    /// Variedad de café comprada. Es obligatoria en compras nuevas; queda nula
    /// en compras históricas registradas antes de la unificación de catálogos.
    /// </summary>
    public int? VariedadCafeId { get; set; }

    public VariedadCafe? VariedadCafe { get; set; }

    public decimal PesoInicialKg { get; set; }

    public required string CaficultorNombreAplicado { get; set; }

    public required string CaficultorIdentificacionAplicada { get; set; }

    public required string TipoCompraCodigoAplicado { get; set; }

    public required string TipoCompraNombreAplicado { get; set; }

    public string? VariedadCodigoAplicado { get; set; }

    public string? VariedadNombreAplicado { get; set; }

    public bool RequiereSecadoAplicado { get; set; }

    public decimal PrecioCargaAplicado { get; set; }

    public decimal PesoCargaKgAplicado { get; set; }

    public decimal PorcentajePrecioCargaAplicado { get; set; }

    public decimal ValorAdicionalPorKgAplicado { get; set; }

    public decimal ValorBase { get; set; }

    public decimal ValorIncentivos { get; set; }

    public decimal TotalPagar { get; set; }

    public EstadoCompraCafe Estado { get; set; } = EstadoCompraCafe.Registrada;

    public string? Observacion { get; set; }

    public int? RegistradoPorUsuarioId { get; set; }

    public DateTime CreadoEn { get; set; }

    public DateTime? ActualizadoEn { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<CompraCafeIncentivo> Incentivos { get; set; } = new List<CompraCafeIncentivo>();

    /// <summary>
    /// Etapas de secado. Cada etapa representa una porción distinta de café y
    /// libera su peso final como saldo disponible.
    /// </summary>
    public ICollection<SecadoCompraCafe> Secados { get; set; } = new List<SecadoCompraCafe>();

    public InventarioCompraCafe? Inventario { get; set; }

    public ICollection<MovimientoInventarioCompraCafe> MovimientosInventario { get; set; } =
        new List<MovimientoInventarioCompraCafe>();

    public ICollection<CompraCafeEvento> Eventos { get; set; } = new List<CompraCafeEvento>();
}
