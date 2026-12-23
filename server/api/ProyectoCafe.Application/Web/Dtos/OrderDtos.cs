using System.Text.Json.Serialization;
using ProyectoCafe.Domain.Entities.Web;

namespace ProyectoCafe.Application.Web.Dtos;

public sealed class CreatePublicOrderItemRequest
{
    public string? ProductoSlug { get; set; }

    public int PresentacionGramos { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public MoliendaPublica Molienda { get; set; } = MoliendaPublica.GranoEntero;

    public int Cantidad { get; set; }
}

public sealed class CreatePublicOrderRequest
{
    public List<CreatePublicOrderItemRequest>? Items { get; set; }

    public string? ClienteNombre { get; set; }

    public string? ClienteEmail { get; set; }

    public string? ClienteTelefono { get; set; }

    public string? ClienteDocumento { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public MetodoEntregaPedido MetodoEntrega { get; set; } = MetodoEntregaPedido.Envio;

    public string? DireccionEntrega { get; set; }

    public string? Ciudad { get; set; }

    public string? Departamento { get; set; }

    public string? CodigoPostal { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public MetodoPagoPedido MetodoPago { get; set; } = MetodoPagoPedido.Contraentrega;

    public string? Notas { get; set; }

    public bool AceptaHabeasData { get; set; }

    /// <summary>Campo trampa invisible para humanos; debe llegar vacío.</summary>
    public string? Honeypot { get; set; }

    public string? UtmSource { get; set; }

    public string? UtmMedium { get; set; }

    public string? UtmCampaign { get; set; }
}

public sealed class OrderSnapshotItemDto
{
    public string NombreProducto { get; init; } = string.Empty;

    public string SlugProducto { get; init; } = string.Empty;

    public int PresentacionGramos { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public MoliendaPublica Molienda { get; init; }

    public decimal PrecioUnitario { get; init; }

    public int Cantidad { get; init; }

    public decimal Subtotal { get; init; }
}

public sealed class CreatePublicOrderResponse
{
    public int PedidoPublicoId { get; init; }

    public string CodigoPublico { get; init; } = string.Empty;

    /// <summary>Token opaco de consulta; solo se entrega en la creación original.</summary>
    public string? TokenConsulta { get; init; }

    public DateTime TokenConsultaExpiraEn { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EstadoPedidoPublico Estado { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EstadoPagoPedidoPublico EstadoPago { get; init; }

    public string Moneda { get; init; } = "COP";

    public decimal Subtotal { get; init; }

    public decimal Envio { get; init; }

    public decimal Total { get; init; }

    public bool EsReintentoIdempotente { get; init; }

    public IReadOnlyList<OrderSnapshotItemDto> Items { get; init; } = [];
}

public sealed class PublicOrderStatusDto
{
    public string CodigoPublico { get; init; } = string.Empty;

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EstadoPedidoPublico Estado { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EstadoPagoPedidoPublico EstadoPago { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public MetodoEntregaPedido MetodoEntrega { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public MetodoPagoPedido MetodoPago { get; init; }

    public string Moneda { get; init; } = "COP";

    public decimal Subtotal { get; init; }

    public decimal Envio { get; init; }

    public decimal Total { get; init; }

    public DateTime CreadoEn { get; init; }

    public DateTime? ActualizadoEn { get; init; }

    public IReadOnlyList<OrderSnapshotItemDto> Items { get; init; } = [];
}

public sealed class AdminOrderFilter
{
    public EstadoPedidoPublico? Estado { get; set; }

    public EstadoPagoPedidoPublico? EstadoPago { get; set; }

    public DateTime? FechaDesde { get; set; }

    public DateTime? FechaHasta { get; set; }

    public string? Codigo { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 50;
}

public sealed class AdminOrderSummaryDto
{
    public int PedidoPublicoId { get; init; }

    public string CodigoPublico { get; init; } = string.Empty;

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EstadoPedidoPublico Estado { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EstadoPagoPedidoPublico EstadoPago { get; init; }

    public string ClienteNombre { get; init; } = string.Empty;

    public string ClienteEmail { get; init; } = string.Empty;

    public string ClienteTelefono { get; init; } = string.Empty;

    public string Moneda { get; init; } = "COP";

    public decimal Total { get; init; }

    public int? VentaId { get; init; }

    public DateTime CreadoEn { get; init; }

    public DateTime? ActualizadoEn { get; init; }
}

public sealed class AdminOrderItemDto
{
    public int PedidoPublicoItemId { get; init; }

    public string NombreProducto { get; init; } = string.Empty;

    public string SlugProducto { get; init; } = string.Empty;

    public int PresentacionGramos { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public MoliendaPublica Molienda { get; init; }

    public decimal PrecioUnitario { get; init; }

    public int Cantidad { get; init; }

    public decimal Subtotal { get; init; }

    public int? LoteCafeId { get; init; }
}

public sealed class AdminOrderEventDto
{
    public int PedidoPublicoEventoId { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public TipoEventoPedidoPublico TipoEvento { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EstadoPedidoPublico? EstadoAnterior { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EstadoPedidoPublico? EstadoNuevo { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EstadoPagoPedidoPublico? EstadoPagoAnterior { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EstadoPagoPedidoPublico? EstadoPagoNuevo { get; init; }

    public int? UsuarioId { get; init; }

    public int? VentaId { get; init; }

    public DateTime FechaEvento { get; init; }

    public string? Nota { get; init; }
}

public sealed class AdminOrderDetailDto
{
    public int PedidoPublicoId { get; init; }

    public string CodigoPublico { get; init; } = string.Empty;

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EstadoPedidoPublico Estado { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EstadoPagoPedidoPublico EstadoPago { get; init; }

    public string ClienteNombre { get; init; } = string.Empty;

    public string ClienteEmail { get; init; } = string.Empty;

    public string ClienteTelefono { get; init; } = string.Empty;

    public string? ClienteDocumento { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public MetodoEntregaPedido MetodoEntrega { get; init; }

    public string? DireccionEntrega { get; init; }

    public string? Ciudad { get; init; }

    public string? Departamento { get; init; }

    public string? CodigoPostal { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public MetodoPagoPedido MetodoPago { get; init; }

    public string Moneda { get; init; } = "COP";

    public decimal Subtotal { get; init; }

    public decimal Envio { get; init; }

    public decimal Total { get; init; }

    public string? Notas { get; init; }

    public bool AceptaHabeasData { get; init; }

    public string? UtmSource { get; init; }

    public string? UtmMedium { get; init; }

    public string? UtmCampaign { get; init; }

    public int? VentaId { get; init; }

    public DateTime CreadoEn { get; init; }

    public DateTime? ActualizadoEn { get; init; }

    public IReadOnlyList<AdminOrderItemDto> Items { get; init; } = [];

    public IReadOnlyList<AdminOrderEventDto> Eventos { get; init; } = [];
}

public sealed class ChangeOrderStateRequest
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EstadoPedidoPublico Estado { get; set; }

    public string? Nota { get; set; }
}

public sealed class MarkOrderPaymentRequest
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EstadoPagoPedidoPublico EstadoPago { get; set; }

    public string? Nota { get; set; }
}

public sealed class ConvertOrderToSaleRequest
{
    public int VentaId { get; set; }
}

public sealed class AddOrderNoteRequest
{
    public string? Nota { get; set; }
}

public sealed class MediaVariantDto
{
    public int RecursoMultimediaId { get; init; }

    public string BlobName { get; init; } = string.Empty;

    public string Url { get; init; } = string.Empty;

    public int Ancho { get; init; }

    public int Alto { get; init; }

    public string Mime { get; init; } = string.Empty;

    public string Formato { get; init; } = string.Empty;

    public string? Alt { get; init; }

    public string? Credito { get; init; }

    public string? BlurHash { get; init; }

    public string? PuntoFocal { get; init; }
}

public sealed class MediaUploadResultDto
{
    public string Hash { get; init; } = string.Empty;

    public string? BlurHash { get; init; }

    public string? PuntoFocal { get; init; }

    public int AnchoOriginal { get; init; }

    public int AltoOriginal { get; init; }

    public IReadOnlyList<MediaVariantDto> Variantes { get; init; } = [];

    public MediaVariantDto? Og { get; init; }
}

public sealed class MediaUploadMetadata
{
    public string Contexto { get; init; } = "products";

    public string Slug { get; init; } = string.Empty;

    public string? Alt { get; init; }

    public string? Credito { get; init; }

    public string? PuntoFocal { get; init; }

    public bool GenerarOg { get; init; }
}
