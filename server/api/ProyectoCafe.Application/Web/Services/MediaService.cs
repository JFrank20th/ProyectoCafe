using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.Web.Abstractions;
using ProyectoCafe.Application.Web.Dtos;
using ProyectoCafe.Application.Web.Validation;
using ProyectoCafe.Domain.Entities.Web;

namespace ProyectoCafe.Application.Web.Services;

public sealed class MediaService(
    IWebRecursoMultimediaRepository recursos,
    IMediaStorage storage,
    IImageProcessor processor,
    IUnitOfWork unitOfWork,
    IOptions<MediaStorageOptions> options,
    TimeProvider timeProvider)
{
    private const string CacheControl = "public, max-age=31536000, immutable";
    private readonly IWebRecursoMultimediaRepository _recursos = recursos;
    private readonly IMediaStorage _storage = storage;
    private readonly IImageProcessor _processor = processor;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly MediaStorageOptions _options = options.Value;
    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<OperationResult<MediaUploadResultDto>> UploadAsync(
        ReadOnlyMemory<byte> content,
        MediaUploadMetadata metadata,
        CancellationToken ct)
    {
        var contexto = (metadata.Contexto ?? string.Empty).Trim().ToLowerInvariant();
        if (contexto is not ("products" or "stories" or "og"))
        {
            return OperationResult<MediaUploadResultDto>.Validation(
                WebValidation.Error(nameof(metadata.Contexto), "El contexto debe ser products, stories u og."));
        }

        var slugError = WebValidation.SlugError(metadata.Slug);
        if (slugError is not null)
        {
            return OperationResult<MediaUploadResultDto>.Validation(
                WebValidation.Error(nameof(metadata.Slug), slugError));
        }

        if (metadata.Alt is not null && metadata.Alt.Length > 300)
        {
            return OperationResult<MediaUploadResultDto>.Validation(
                WebValidation.Error(nameof(metadata.Alt), "El texto alternativo no puede exceder 300 caracteres."));
        }

        if (metadata.Credito is not null && metadata.Credito.Length > 200)
        {
            return OperationResult<MediaUploadResultDto>.Validation(
                WebValidation.Error(nameof(metadata.Credito), "El crédito no puede exceder 200 caracteres."));
        }

        if (metadata.PuntoFocal is not null && metadata.PuntoFocal.Length > 40)
        {
            return OperationResult<MediaUploadResultDto>.Validation(
                WebValidation.Error(nameof(metadata.PuntoFocal), "El punto focal no puede exceder 40 caracteres."));
        }

        if (content.Length == 0)
        {
            return OperationResult<MediaUploadResultDto>.Validation(
                WebValidation.Error("Archivo", "El archivo está vacío."));
        }

        if (content.Length > _options.MaxUploadBytes)
        {
            return OperationResult<MediaUploadResultDto>.Validation(
                WebValidation.Error(
                    "Archivo",
                    $"El archivo supera el máximo permitido de {_options.MaxUploadBytes / (1024 * 1024)} MB."));
        }

        ProcessedImageResult processed;
        try
        {
            processed = await _processor.ProcessAsync(
                content,
                metadata.GenerarOg || contexto == "og",
                new ImageProcessingRequest
                {
                    MaxBytes = _options.MaxUploadBytes,
                    MaxDimension = _options.MaxUploadDimension,
                    MaxPixels = _options.MaxUploadPixels,
                },
                ct);
        }
        catch (ImageProcessingException ex)
        {
            return OperationResult<MediaUploadResultDto>.Validation(
                WebValidation.Error("Archivo", ex.Message));
        }

        var hash = Convert.ToHexString(SHA256.HashData(content.Span))[..16].ToLowerInvariant();
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var pendingUploads = new List<(string BlobName, RecursoMultimedia Recurso)>();
        var uploadedBlobs = new List<string>();

        try
        {
            if (contexto != "og")
            {
                foreach (var variant in processed.Variants)
                {
                    var blobName = $"{contexto}/{metadata.Slug}/{hash}-{variant.Width}.{variant.Format}";
                    await _storage.UploadAsync(
                        blobName,
                        variant.Content,
                        variant.Mime,
                        CacheControl,
                        ct);
                    uploadedBlobs.Add(blobName);

                    pendingUploads.Add((blobName, new RecursoMultimedia
                    {
                        BlobName = blobName,
                        Url = BuildPublicUrl(blobName),
                        Ancho = variant.Width,
                        Alto = variant.Height,
                        Mime = variant.Mime,
                        Alt = metadata.Alt,
                        Credito = metadata.Credito,
                        BlurHash = processed.BlurHash,
                        PuntoFocal = metadata.PuntoFocal,
                        CreadoEn = now,
                    }));
                }
            }

            if (processed.Og is not null)
            {
                var ogBlobName = $"og/{metadata.Slug}.jpg";
                await _storage.UploadAsync(
                    ogBlobName,
                    processed.Og.Content,
                    processed.Og.Mime,
                    CacheControl,
                    ct);
                uploadedBlobs.Add(ogBlobName);

                pendingUploads.Add((ogBlobName, new RecursoMultimedia
                {
                    BlobName = ogBlobName,
                    Url = BuildPublicUrl(ogBlobName),
                    Ancho = processed.Og.Width,
                    Alto = processed.Og.Height,
                    Mime = processed.Og.Mime,
                    Alt = metadata.Alt,
                    Credito = metadata.Credito,
                    BlurHash = processed.BlurHash,
                    PuntoFocal = metadata.PuntoFocal,
                    CreadoEn = now,
                }));
            }

            await _recursos.AddRangeAsync(pendingUploads.Select(x => x.Recurso).ToArray(), ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (InvalidOperationException)
        {
            await CleanupUploadedAsync(uploadedBlobs, ct);
            return OperationResult<MediaUploadResultDto>.Conflict(
                "El almacenamiento de medios no está configurado en este entorno.");
        }
        catch
        {
            await CleanupUploadedAsync(uploadedBlobs, ct);
            throw;
        }

        var variantDtos = pendingUploads
            .Where(x => !x.BlobName.StartsWith("og/", StringComparison.Ordinal))
            .Select(x => MapVariant(x.Recurso, x.Recurso.BlobName, processed))
            .ToArray();

        var ogEntity = pendingUploads
            .FirstOrDefault(x => x.BlobName.StartsWith("og/", StringComparison.Ordinal))
            .Recurso;

        return OperationResult<MediaUploadResultDto>.Success(new MediaUploadResultDto
        {
            Hash = hash,
            BlurHash = processed.BlurHash,
            PuntoFocal = metadata.PuntoFocal,
            AnchoOriginal = processed.OriginalWidth,
            AltoOriginal = processed.OriginalHeight,
            Variantes = variantDtos,
            Og = ogEntity is null ? null : MapOg(ogEntity),
        });
    }

    public async Task<IReadOnlyList<MediaVariantDto>> ListAsync(int take, CancellationToken ct)
    {
        var list = await _recursos.ListAsync(Math.Clamp(take, 1, 200), ct);
        return list.Select(r => new MediaVariantDto
        {
            RecursoMultimediaId = r.RecursoMultimediaId,
            BlobName = r.BlobName,
            Url = r.Url,
            Ancho = r.Ancho ?? 0,
            Alto = r.Alto ?? 0,
            Mime = r.Mime,
            Formato = MimeToFormat(r.Mime),
            Alt = r.Alt,
            Credito = r.Credito,
            BlurHash = r.BlurHash,
            PuntoFocal = r.PuntoFocal,
        }).ToArray();
    }

    public async Task<OperationResult> DeleteAsync(int recursoId, CancellationToken ct)
    {
        var recurso = await _recursos.FindByIdAsync(recursoId, ct);
        if (recurso is null)
        {
            return OperationResult.NotFound();
        }

        try
        {
            await _storage.DeleteAsync(recurso.BlobName, ct);
        }
        catch (InvalidOperationException)
        {
            // Almacenamiento no configurado: se limpia el registro local.
        }

        _recursos.RemoveRange([recurso]);
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult.Success();
    }

    public async Task DeleteByPrefixAsync(string prefix, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(prefix) || prefix.Length < 3 ||
            !prefix.EndsWith('/'))
        {
            throw new ArgumentException("Prefijo de medios no válido.", nameof(prefix));
        }

        try
        {
            await _storage.DeleteByPrefixAsync(prefix, ct);
        }
        catch (InvalidOperationException)
        {
            // Almacenamiento no configurado: se limpian solo los registros locales.
        }

        var rows = await _recursos.ListByPrefixAsync(prefix, ct);
        if (rows.Count > 0)
        {
            _recursos.RemoveRange(rows);
            await _unitOfWork.SaveChangesAsync(ct);
        }
    }

    public async Task DeleteExactAsync(string blobName, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(blobName))
        {
            return;
        }

        try
        {
            await _storage.DeleteAsync(blobName, ct);
        }
        catch (InvalidOperationException)
        {
            // Almacenamiento no configurado.
        }

        var rows = await _recursos.ListByPrefixAsync(blobName, ct);
        var exact = rows.Where(r => string.Equals(r.BlobName, blobName, StringComparison.Ordinal)).ToArray();
        if (exact.Length > 0)
        {
            _recursos.RemoveRange(exact);
            await _unitOfWork.SaveChangesAsync(ct);
        }
    }

    public async Task DeleteProductMediaAsync(string slug, CancellationToken ct)
    {
        await DeleteByPrefixAsync($"products/{slug}/", ct);
        await DeleteExactAsync($"og/{slug}.jpg", ct);
    }

    public async Task DeleteStoryMediaAsync(string slug, CancellationToken ct)
    {
        await DeleteByPrefixAsync($"stories/{slug}/", ct);
        await DeleteExactAsync($"og/{slug}.jpg", ct);
    }

    private string BuildPublicUrl(string blobName)
    {
        var baseUrl = _options.PublicBaseUrl?.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            var serviceUri = _options.BlobServiceUri?.TrimEnd('/');
            if (!string.IsNullOrWhiteSpace(serviceUri))
            {
                baseUrl = $"{serviceUri}/{_options.ContainerName}";
            }
            else if (!string.IsNullOrWhiteSpace(_options.AccountName))
            {
                baseUrl = $"https://{_options.AccountName}.blob.core.windows.net/{_options.ContainerName}";
            }
        }

        return string.IsNullOrWhiteSpace(baseUrl)
            ? "/" + blobName
            : $"{baseUrl}/{blobName}";
    }

    private async Task CleanupUploadedAsync(IEnumerable<string> uploadedBlobs, CancellationToken ct)
    {
        foreach (var blobName in uploadedBlobs)
        {
            try
            {
                await _storage.DeleteAsync(blobName, ct);
            }
            catch
            {
                // Mejor esfuerzo: el lifecycle de orphans/limpia residuos.
            }
        }
    }

    private static MediaVariantDto MapVariant(
        RecursoMultimedia recurso,
        string blobName,
        ProcessedImageResult processed) =>
        new()
        {
            RecursoMultimediaId = recurso.RecursoMultimediaId,
            BlobName = blobName,
            Url = recurso.Url,
            Ancho = recurso.Ancho ?? 0,
            Alto = recurso.Alto ?? 0,
            Mime = recurso.Mime,
            Formato = MimeToFormat(recurso.Mime),
            Alt = recurso.Alt,
            Credito = recurso.Credito,
            BlurHash = recurso.BlurHash ?? processed.BlurHash,
            PuntoFocal = recurso.PuntoFocal,
        };

    private static MediaVariantDto MapOg(RecursoMultimedia recurso) =>
        new()
        {
            RecursoMultimediaId = recurso.RecursoMultimediaId,
            BlobName = recurso.BlobName,
            Url = recurso.Url,
            Ancho = recurso.Ancho ?? 0,
            Alto = recurso.Alto ?? 0,
            Mime = recurso.Mime,
            Formato = "jpg",
            Alt = recurso.Alt,
            Credito = recurso.Credito,
            BlurHash = recurso.BlurHash,
            PuntoFocal = recurso.PuntoFocal,
        };

    private static string MimeToFormat(string mime) =>
        mime.ToLowerInvariant() switch
        {
            "image/webp" => "webp",
            "image/avif" => "avif",
            "image/jpeg" => "jpg",
            "image/png" => "png",
            _ => "bin",
        };
}
