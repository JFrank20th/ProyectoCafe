using ProyectoCafe.Application.Web.Dtos;
using ProyectoCafe.Domain.Entities.Web;

namespace ProyectoCafe.Application.Web.Abstractions;

public sealed class PublicProductFilter
{
    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 12;

    public ProcesoPublicoCafe? Proceso { get; init; }

    public string? Busqueda { get; init; }

    public bool? Destacado { get; init; }
}

public sealed class PublicStoryFilter
{
    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 12;

    public string? Categoria { get; init; }

    public string? Tag { get; init; }
}

public interface IWebProductoRepository
{
    Task<(IReadOnlyList<ProductoPublico> Items, int Total)> ListPublicAsync(
        PublicProductFilter filter,
        CancellationToken ct);

    Task<IReadOnlyList<ProductoPublico>> ListAdminAsync(CancellationToken ct);

    Task<ProductoPublico?> FindPublicBySlugAsync(string slug, CancellationToken ct);

    Task<ProductoPublico?> FindByIdAsync(int id, CancellationToken ct);

    Task<bool> SlugExistsAsync(string slug, int? excludeId, CancellationToken ct);

    Task AddAsync(ProductoPublico producto, CancellationToken ct);

    void Remove(ProductoPublico producto);

    void RemoveVariant(ProductoPublicoVariante variant);

    Task<ProductoPublicoVariante?> FindVariantBySlugAsync(
        string slug,
        int presentacionGramos,
        MoliendaPublica molienda,
        CancellationToken ct);

    Task<ProductoPublicoVariante?> FindVariantForUpdateAsync(int variantId, CancellationToken ct);

    Task LockVariantAsync(int variantId, CancellationToken ct);

    Task<bool> AnyOrderItemForProductAsync(int productoId, CancellationToken ct);

    Task<bool> AnyOrderItemForVariantAsync(int variantId, CancellationToken ct);
}

public interface IWebHistoriaRepository
{
    Task<(IReadOnlyList<ArticuloHistoria> Items, int Total)> ListPublicAsync(
        PublicStoryFilter filter,
        DateTime now,
        CancellationToken ct);

    Task<IReadOnlyList<ArticuloHistoria>> ListAdminAsync(CancellationToken ct);

    Task<ArticuloHistoria?> FindPublicBySlugAsync(string slug, DateTime now, CancellationToken ct);

    Task<ArticuloHistoria?> FindByIdAsync(int id, CancellationToken ct);

    Task<bool> SlugExistsAsync(string slug, int? excludeId, CancellationToken ct);

    Task AddAsync(ArticuloHistoria historia, CancellationToken ct);

    void Remove(ArticuloHistoria historia);
}

public interface IWebRecursoMultimediaRepository
{
    Task AddRangeAsync(IReadOnlyCollection<RecursoMultimedia> recursos, CancellationToken ct);

    Task<RecursoMultimedia?> FindByIdAsync(int id, CancellationToken ct);

    Task<IReadOnlyList<RecursoMultimedia>> ListByPrefixAsync(string prefix, CancellationToken ct);

    Task<IReadOnlyList<RecursoMultimedia>> ListAsync(int take, CancellationToken ct);

    void RemoveRange(IEnumerable<RecursoMultimedia> recursos);
}

public interface IWebPedidoRepository
{
    Task<PedidoPublico?> FindByIdempotencyKeyAsync(string key, CancellationToken ct);

    Task<PedidoPublico?> FindByCodigoAsync(string codigo, CancellationToken ct);

    Task<PedidoPublico?> FindByIdAsync(int id, CancellationToken ct);

    Task<bool> CodigoExistsAsync(string codigo, CancellationToken ct);

    Task<bool> AnyByVentaIdAsync(int ventaId, int? excludePedidoId, CancellationToken ct);

    Task<(IReadOnlyList<PedidoPublico> Items, int Total)> ListAdminAsync(
        AdminOrderFilter filter,
        CancellationToken ct);

    Task AddAsync(PedidoPublico pedido, CancellationToken ct);
}

public interface IWebAjusteSitioRepository
{
    Task<AjusteSitio?> FindAsync(CancellationToken ct);

    Task AddAsync(AjusteSitio ajuste, CancellationToken ct);
}

public interface IMediaStorage
{
    Task UploadAsync(
        string blobName,
        ReadOnlyMemory<byte> content,
        string contentType,
        string cacheControl,
        CancellationToken ct);

    Task DeleteAsync(string blobName, CancellationToken ct);

    Task<int> DeleteByPrefixAsync(string prefix, CancellationToken ct);
}

public sealed class ImageProcessingRequest
{
    public int MaxBytes { get; init; } = 8 * 1024 * 1024;

    public int MaxDimension { get; init; } = 8000;

    public long MaxPixels { get; init; } = 40_000_000;
}

public sealed class ProcessedImageVariant
{
    public required int Width { get; init; }

    public required int Height { get; init; }

    public required string Format { get; init; }

    public required string Mime { get; init; }

    public required byte[] Content { get; init; }
}

public sealed class ProcessedImageResult
{
    public required int OriginalWidth { get; init; }

    public required int OriginalHeight { get; init; }

    public required string Format { get; init; }

    public required string Mime { get; init; }

    public required string BlurHash { get; init; }

    public required IReadOnlyList<ProcessedImageVariant> Variants { get; init; }

    public ProcessedImageVariant? Og { get; init; }
}

public sealed class ImageProcessingException(string message) : Exception(message);

public interface IImageProcessor
{
    Task<ProcessedImageResult> ProcessAsync(
        ReadOnlyMemory<byte> content,
        bool generateOg,
        ImageProcessingRequest request,
        CancellationToken ct);
}

public interface IContentCacheInvalidator
{
    Task InvalidateAsync(IEnumerable<string> tags, CancellationToken ct);
}

public sealed class NoOpContentCacheInvalidator : IContentCacheInvalidator
{
    public Task InvalidateAsync(IEnumerable<string> tags, CancellationToken ct) => Task.CompletedTask;
}

public sealed class WebOrdersOptions
{
    public const string SectionName = "Web:Orders";

    /// <summary>Vigencia del token opaco de consulta de pedido.</summary>
    public int TokenLifetimeHours { get; set; } = 720;

    public int MaxItems { get; set; } = 20;

    public int MaxQuantityPerItem { get; set; } = 20;
}

public sealed class WebRateLimitOptions
{
    public const string SectionName = "Web:RateLimit";

    public bool Enabled { get; set; } = true;

    public int PublicReadPermitLimit { get; set; } = 120;

    public int PublicReadWindowSeconds { get; set; } = 60;

    public int PublicOrdersMinutePermitLimit { get; set; } = 5;

    public int PublicOrdersHourPermitLimit { get; set; } = 20;

    public int PublicOrderQueryMinutePermitLimit { get; set; } = 10;

    public int PublicOrderQueryHourPermitLimit { get; set; } = 60;
}

public sealed class MediaStorageOptions
{
    public const string SectionName = "Storage";

    public string? BlobServiceUri { get; set; }

    public string? AccountName { get; set; }

    public string ContainerName { get; set; } = "web-media";

    public string? PublicBaseUrl { get; set; }

    public int MaxUploadBytes { get; set; } = 8 * 1024 * 1024;

    public int MaxUploadDimension { get; set; } = 8000;

    public long MaxUploadPixels { get; set; } = 40_000_000;
}

public static class WebCacheTags
{
    public const string Products = "products";
    public const string Stories = "stories";
    public const string Site = "site";
}
