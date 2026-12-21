namespace ProyectoCafe.Domain.Entities;

/// <summary>
/// Ajuste trazable al costo de una línea de venta originado por una creación,
/// edición o eliminación lógica de un costo posterior a la venta. El snapshot
/// original de <see cref="VentaDetalle"/> no se modifica; el costo actualizado
/// de venta se obtiene sumando todos estos ajustes acumulativos.
/// </summary>
public sealed class AjusteCostoVenta
{
    public int AjusteCostoVentaId { get; set; }

    /// <summary>Costo del lote que originó el ajuste posterior.</summary>
    public int CostoLoteId { get; set; }

    public CostoLote? CostoLote { get; set; }

    public int VentaId { get; set; }

    public Venta? Venta { get; set; }

    public int VentaDetalleId { get; set; }

    public VentaDetalle? VentaDetalle { get; set; }

    public int CantidadPaquetes { get; set; }

    /// <summary>Costo unitario efectivo de la línea antes de este ajuste.</summary>
    public decimal CostoUnitarioAnterior { get; set; }

    /// <summary>Costo unitario vigente del SKU al aplicar este ajuste.</summary>
    public decimal CostoUnitarioNuevo { get; set; }

    /// <summary>Diferencia total con signo aplicada a la línea de venta.</summary>
    public decimal Monto { get; set; }

    public DateTime FechaAjuste { get; set; }

    public int? UsuarioId { get; set; }

    public Usuario? Usuario { get; set; }

    public string? Observacion { get; set; }

    public DateTime CreadoEn { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
