namespace ProyectoCafe.Domain.Entities;

/// <summary>
/// Detalle del consumo de materia prima que compone el costo automático de un
/// lote. Conserva los datos de la compra usados en el cálculo para que cambios
/// posteriores en compras o secados no alteren el costo histórico.
/// </summary>
public sealed class CostoLoteMateriaPrimaDetalle
{
    public int CostoLoteMateriaPrimaDetalleId { get; set; }

    public int CostoLoteId { get; set; }

    public CostoLote? CostoLote { get; set; }

    public int MovimientoInventarioCompraCafeId { get; set; }

    public MovimientoInventarioCompraCafe? MovimientoInventarioCompraCafe { get; set; }

    public int CompraCafeId { get; set; }

    public CompraCafe? CompraCafe { get; set; }

    public decimal PesoConsumidoKg { get; set; }

    public decimal CostoKg { get; set; }

    public decimal Monto { get; set; }

    public int NumeroCompra { get; set; }

    public DateTime FechaCompra { get; set; }

    public decimal PesoInicialKg { get; set; }

    public decimal PesoFinalKg { get; set; }

    public decimal TotalPagar { get; set; }

    public bool SecadoCompleto { get; set; }
}
