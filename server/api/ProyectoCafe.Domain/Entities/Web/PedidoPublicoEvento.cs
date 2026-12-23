namespace ProyectoCafe.Domain.Entities.Web;

public enum TipoEventoPedidoPublico
{
    Creacion = 1,
    CambioEstado = 2,
    CambioPago = 3,
    ConversionVenta = 4,
    NotaInterna = 5,
}

public sealed class PedidoPublicoEvento
{
    public int PedidoPublicoEventoId { get; set; }

    public int PedidoPublicoId { get; set; }

    public PedidoPublico? PedidoPublico { get; set; }

    public TipoEventoPedidoPublico TipoEvento { get; set; } = TipoEventoPedidoPublico.CambioEstado;

    public EstadoPedidoPublico? EstadoAnterior { get; set; }

    public EstadoPedidoPublico? EstadoNuevo { get; set; }

    public EstadoPagoPedidoPublico? EstadoPagoAnterior { get; set; }

    public EstadoPagoPedidoPublico? EstadoPagoNuevo { get; set; }

    public int? UsuarioId { get; set; }

    public Venta? Venta { get; set; }

    public int? VentaId { get; set; }

    public DateTime FechaEvento { get; set; }

    public string? Nota { get; set; }

    public DateTime CreadoEn { get; set; }
}
