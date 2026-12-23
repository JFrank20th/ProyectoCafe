namespace ProyectoCafe.Domain.Entities.Web;

/// <summary>
/// Snapshot inmutable de una línea de pedido. No depende de cambios futuros
/// de precio, nombre o variante.
/// </summary>
public sealed class PedidoPublicoItem
{
    public int PedidoPublicoItemId { get; set; }

    public int PedidoPublicoId { get; set; }

    public PedidoPublico? PedidoPublico { get; set; }

    /// <summary>Referencia interna para liberar stock al cancelar; puede quedar nula si la variante se retira.</summary>
    public int? ProductoPublicoVarianteId { get; set; }

    public ProductoPublicoVariante? ProductoPublicoVariante { get; set; }

    public string NombreProducto { get; set; } = string.Empty;

    public string SlugProducto { get; set; } = string.Empty;

    public int PresentacionGramos { get; set; }

    public MoliendaPublica Molienda { get; set; } = MoliendaPublica.GranoEntero;

    public decimal PrecioUnitario { get; set; }

    public int Cantidad { get; set; }

    public decimal Subtotal { get; set; }

    /// <summary>Trazabilidad opcional de solo lectura al lote de origen.</summary>
    public int? LoteCafeId { get; set; }

    public DateTime CreadoEn { get; set; }
}
