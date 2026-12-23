using System.Text.Json;
using System.Text.Json.Serialization;
using ProyectoCafe.Domain.Entities.Web;

namespace ProyectoCafe.Application.Web.Dtos;

public sealed class PagedResult<T>
{
    public required IReadOnlyList<T> Items { get; init; }

    public required int Page { get; init; }

    public required int PageSize { get; init; }

    public required int Total { get; init; }

    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(Total / (double)PageSize);
}

public sealed class PublicProductVariantDto
{
    public int ProductoPublicoVarianteId { get; init; }

    public int PresentacionGramos { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public MoliendaPublica Molienda { get; init; }

    public decimal Precio { get; init; }

    public string SKU { get; init; } = string.Empty;

    public bool Activo { get; init; }

    public int StockPublico { get; init; }
}

public sealed class PublicProductDto
{
    public int ProductoPublicoId { get; init; }

    public string Slug { get; init; } = string.Empty;

    public string Nombre { get; init; } = string.Empty;

    public string? TituloEditorial { get; init; }

    public string? Resumen { get; init; }

    public string? Historia { get; init; }

    public string? NotasCata { get; init; }

    public int? AlturaMsnm { get; init; }

    public string? VariedadTexto { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public ProcesoPublicoCafe Proceso { get; init; }

    public string? Cosecha { get; init; }

    public string? Tueste { get; init; }

    public string? Finca { get; init; }

    public string? Region { get; init; }

    public string? ProductorPublico { get; init; }

    public bool Destacado { get; init; }

    public int Orden { get; init; }

    public string? SeoTitle { get; init; }

    public string? SeoDescription { get; init; }

    public decimal? PrecioDesde { get; init; }

    public IReadOnlyList<PublicProductVariantDto> Variantes { get; init; } = [];
}

public sealed class PublicStorySummaryDto
{
    public int ArticuloHistoriaId { get; init; }

    public string Slug { get; init; } = string.Empty;

    public string Titulo { get; init; } = string.Empty;

    public string? Extracto { get; init; }

    public int? ImagenPortadaId { get; init; }

    public string? Categoria { get; init; }

    public IReadOnlyList<string> Tags { get; init; } = [];

    public string? Autor { get; init; }

    public bool Destacado { get; init; }

    public DateTime? PublicadoEn { get; init; }

    public string? SeoTitle { get; init; }

    public string? SeoDescription { get; init; }
}

public sealed class PublicStoryDto
{
    public int ArticuloHistoriaId { get; init; }

    public string Slug { get; init; } = string.Empty;

    public string Titulo { get; init; } = string.Empty;

    public string? Extracto { get; init; }

    public JsonElement Contenido { get; init; }

    public int? ImagenPortadaId { get; init; }

    public string? Categoria { get; init; }

    public IReadOnlyList<string> Tags { get; init; } = [];

    public string? Autor { get; init; }

    public bool Destacado { get; init; }

    public DateTime? PublicadoEn { get; init; }

    public string? SeoTitle { get; init; }

    public string? SeoDescription { get; init; }
}

public sealed class PublicSiteDto
{
    public decimal TarifaEnvio { get; init; }

    public decimal UmbralEnvioGratis { get; init; }

    public bool HabilitarRecogida { get; init; }

    public string? ContactoEmail { get; init; }

    public string? WhatsApp { get; init; }

    public string? Telefono { get; init; }

    public string? InstagramUrl { get; init; }

    public string? FacebookUrl { get; init; }

    public string? TikTokUrl { get; init; }

    public string? TextoLegalPrivacidad { get; init; }

    public string? TextoLegalTerminos { get; init; }

    public string? TextoLegalEnvios { get; init; }

    public string? SeoTituloGlobal { get; init; }

    public string? SeoDescripcionGlobal { get; init; }
}

public sealed class AdminProductDto
{
    public int ProductoPublicoId { get; init; }

    public string Slug { get; init; } = string.Empty;

    public string Nombre { get; init; } = string.Empty;

    public string? TituloEditorial { get; init; }

    public string? Resumen { get; init; }

    public string? Historia { get; init; }

    public string? NotasCata { get; init; }

    public int? AlturaMsnm { get; init; }

    public string? VariedadTexto { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public ProcesoPublicoCafe Proceso { get; init; }

    public string? Cosecha { get; init; }

    public string? Tueste { get; init; }

    public string? Finca { get; init; }

    public string? Region { get; init; }

    public string? ProductorPublico { get; init; }

    public int? LoteCafeId { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EstadoContenidoPublico Estado { get; init; }

    public bool Destacado { get; init; }

    public int Orden { get; init; }

    public string? SeoTitle { get; init; }

    public string? SeoDescription { get; init; }

    public DateTime CreadoEn { get; init; }

    public DateTime? ActualizadoEn { get; init; }

    public IReadOnlyList<AdminProductVariantDto> Variantes { get; init; } = [];
}

public sealed class AdminProductVariantDto
{
    public int ProductoPublicoVarianteId { get; init; }

    public int PresentacionGramos { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public MoliendaPublica Molienda { get; init; }

    public decimal Precio { get; init; }

    public string SKU { get; init; } = string.Empty;

    public bool Activo { get; init; }

    public int StockPublico { get; init; }
}

public sealed class UpsertProductVariantRequest
{
    public int? ProductoPublicoVarianteId { get; set; }

    public int PresentacionGramos { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public MoliendaPublica Molienda { get; set; } = MoliendaPublica.GranoEntero;

    public decimal Precio { get; set; }

    public string? SKU { get; set; }

    public bool Activo { get; set; } = true;

    public int StockPublico { get; set; }
}

public sealed class UpsertProductRequest
{
    public string? Slug { get; set; }

    public string? Nombre { get; set; }

    public string? TituloEditorial { get; set; }

    public string? Resumen { get; set; }

    public string? Historia { get; set; }

    public string? NotasCata { get; set; }

    public int? AlturaMsnm { get; set; }

    public string? VariedadTexto { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public ProcesoPublicoCafe Proceso { get; set; } = ProcesoPublicoCafe.Lavado;

    public string? Cosecha { get; set; }

    public string? Tueste { get; set; }

    public string? Finca { get; set; }

    public string? Region { get; set; }

    public string? ProductorPublico { get; set; }

    public int? LoteCafeId { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EstadoContenidoPublico Estado { get; set; } = EstadoContenidoPublico.Borrador;

    public bool Destacado { get; set; }

    public int Orden { get; set; }

    public string? SeoTitle { get; set; }

    public string? SeoDescription { get; set; }

    public List<UpsertProductVariantRequest>? Variantes { get; set; }
}

public sealed class ChangePublishStateRequest
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EstadoContenidoPublico Estado { get; set; }
}

public sealed class AdminStoryDto
{
    public int ArticuloHistoriaId { get; init; }

    public string Slug { get; init; } = string.Empty;

    public string Titulo { get; init; } = string.Empty;

    public string? Extracto { get; init; }

    public JsonElement Contenido { get; init; }

    public int? ImagenPortadaId { get; init; }

    public string? Categoria { get; init; }

    public IReadOnlyList<string> Tags { get; init; } = [];

    public string? Autor { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EstadoContenidoPublico Estado { get; init; }

    public bool Destacado { get; init; }

    public DateTime? PublicadoEn { get; init; }

    public string? SeoTitle { get; init; }

    public string? SeoDescription { get; init; }

    public DateTime CreadoEn { get; init; }

    public DateTime? ActualizadoEn { get; init; }
}

public sealed class UpsertStoryRequest
{
    public string? Slug { get; set; }

    public string? Titulo { get; set; }

    public string? Extracto { get; set; }

    public JsonElement Contenido { get; set; }

    public int? ImagenPortadaId { get; set; }

    public string? Categoria { get; set; }

    public List<string>? Tags { get; set; }

    public string? Autor { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EstadoContenidoPublico Estado { get; set; } = EstadoContenidoPublico.Borrador;

    public bool Destacado { get; set; }

    public DateTime? PublicadoEn { get; set; }

    public string? SeoTitle { get; set; }

    public string? SeoDescription { get; set; }
}

public sealed class AdminSiteSettingsDto
{
    public decimal TarifaEnvio { get; init; }

    public decimal UmbralEnvioGratis { get; init; }

    public bool HabilitarRecogida { get; init; }

    public string? ContactoEmail { get; init; }

    public string? WhatsApp { get; init; }

    public string? Telefono { get; init; }

    public string? InstagramUrl { get; init; }

    public string? FacebookUrl { get; init; }

    public string? TikTokUrl { get; init; }

    public string? TextoLegalPrivacidad { get; init; }

    public string? TextoLegalTerminos { get; init; }

    public string? TextoLegalEnvios { get; init; }

    public string? SeoTituloGlobal { get; init; }

    public string? SeoDescripcionGlobal { get; init; }

    public bool Existe { get; init; }

    public DateTime? ActualizadoEn { get; init; }
}

public sealed class UpsertSiteSettingsRequest
{
    public decimal TarifaEnvio { get; set; }

    public decimal UmbralEnvioGratis { get; set; }

    public bool HabilitarRecogida { get; set; } = true;

    public string? ContactoEmail { get; set; }

    public string? WhatsApp { get; set; }

    public string? Telefono { get; set; }

    public string? InstagramUrl { get; set; }

    public string? FacebookUrl { get; set; }

    public string? TikTokUrl { get; set; }

    public string? TextoLegalPrivacidad { get; set; }

    public string? TextoLegalTerminos { get; set; }

    public string? TextoLegalEnvios { get; set; }

    public string? SeoTituloGlobal { get; set; }

    public string? SeoDescripcionGlobal { get; set; }
}
