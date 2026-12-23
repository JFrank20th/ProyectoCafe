namespace ProyectoCafe.Domain.Entities.Web;

public enum EstadoPedidoPublico
{
    Nuevo = 1,
    Confirmado = 2,
    EnPreparacion = 3,
    Enviado = 4,
    Entregado = 5,
    Cancelado = 6,
}

public enum EstadoPagoPedidoPublico
{
    Pendiente = 1,
    Pagado = 2,
    Rechazado = 3,
    Reembolsado = 4,
}

public enum MetodoEntregaPedido
{
    Envio = 1,
    Recogida = 2,
}

public enum MetodoPagoPedido
{
    Contraentrega = 1,
    Transferencia = 2,
    CoordinarPorWhatsApp = 3,
}

public sealed class PedidoPublico
{
    public int PedidoPublicoId { get; set; }

    /// <summary>Código público aleatorio no secuencial.</summary>
    public string CodigoPublico { get; set; } = string.Empty;

    /// <summary>Hash SHA-256 del token opaco de consulta; nunca se guarda el token.</summary>
    public string TokenConsultaHash { get; set; } = string.Empty;

    public DateTime TokenConsultaExpiraEn { get; set; }

    public EstadoPedidoPublico Estado { get; set; } = EstadoPedidoPublico.Nuevo;

    public EstadoPagoPedidoPublico EstadoPago { get; set; } = EstadoPagoPedidoPublico.Pendiente;

    // Datos de contacto y entrega (PII; nunca se exponen en la consulta pública ni en logs).
    public string ClienteNombre { get; set; } = string.Empty;

    public string ClienteEmail { get; set; } = string.Empty;

    public string ClienteTelefono { get; set; } = string.Empty;

    public string? ClienteDocumento { get; set; }

    public MetodoEntregaPedido MetodoEntrega { get; set; } = MetodoEntregaPedido.Envio;

    public string? DireccionEntrega { get; set; }

    public string? Ciudad { get; set; }

    public string? Departamento { get; set; }

    public string? CodigoPostal { get; set; }

    public MetodoPagoPedido MetodoPago { get; set; } = MetodoPagoPedido.Contraentrega;

    public string Moneda { get; set; } = "COP";

    public decimal Subtotal { get; set; }

    public decimal Envio { get; set; }

    public decimal Total { get; set; }

    public string? IdempotencyKey { get; set; }

    public string? Notas { get; set; }

    public bool AceptaHabeasData { get; set; }

    public string? UtmSource { get; set; }

    public string? UtmMedium { get; set; }

    public string? UtmCampaign { get; set; }

    /// <summary>Vínculo opcional y explícito a una venta creada por un operador.</summary>
    public int? VentaId { get; set; }

    public Venta? Venta { get; set; }

    public DateTime CreadoEn { get; set; }

    public DateTime? ActualizadoEn { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<PedidoPublicoItem> Items { get; set; } = new List<PedidoPublicoItem>();

    public ICollection<PedidoPublicoEvento> Eventos { get; set; } = new List<PedidoPublicoEvento>();
}
