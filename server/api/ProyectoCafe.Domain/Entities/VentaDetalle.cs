namespace ProyectoCafe.Domain.Entities;

public enum TipoCosteoAplicado
{
    Estimado = 1,
    Real = 2,
    SinCosto = 3,
    Mixto = 4,
}

public enum ModalidadDescuento
{
    Porcentaje = 1,
    ValorFijo = 2,
}

public sealed class VentaDetalle
{
    public int VentaDetalleId { get; set; }

    public int VentaId { get; set; }

    public Venta? Venta { get; set; }

    public int PresentacionCafeId { get; set; }

    public PresentacionCafe? PresentacionCafe { get; set; }

    public int TipoCafeId { get; set; }

    public TipoCafe? TipoCafe { get; set; }

    public int PrecioVentaId { get; set; }

    public PrecioVenta? PrecioVenta { get; set; }

    /// <summary>Lote del que salió la línea. Nulo en ventas históricas.</summary>
    public int? LoteCafeId { get; set; }

    public LoteCafeTerminado? LoteCafe { get; set; }

    public int CantidadPaquetes { get; set; }

    public decimal PrecioUnitario { get; set; }

    public decimal Subtotal { get; set; }

    public decimal DescuentoMonto { get; set; }

    public decimal? DescuentoPorcentaje { get; set; }

    public bool EsObsequio { get; set; }

    public string? MotivoObsequio { get; set; }

    public decimal? PrecioReferenciaUnitario { get; set; }

    public decimal? CostoUnitarioMateriaPrimaAplicado { get; set; }

    public decimal? CostoUnitarioProduccionAplicado { get; set; }

    public decimal? CostoMateriaPrimaTotalAplicado { get; set; }

    public decimal? CostoProduccionTotalAplicado { get; set; }

    /// <summary>
    /// Tipo de costeo congelado al vender. Nulo en ventas históricas; en ventas
    /// nuevas siempre se informa, incluso como <see cref="TipoCosteoAplicado.SinCosto"/>.
    /// </summary>
    public TipoCosteoAplicado? TipoCosteoAplicado { get; set; }

    public DateTime CreadoEn { get; set; }

    /// <summary>
    /// Ajustes posteriores al registro de la venta. No modifican los snapshots
    /// originales de esta línea.
    /// </summary>
    public ICollection<AjusteCostoVenta> AjustesCosto { get; set; } =
        new List<AjusteCostoVenta>();
}
