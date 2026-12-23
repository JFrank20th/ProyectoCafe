using System.Text.Json;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.Web.Abstractions;
using ProyectoCafe.Application.Web.Dtos;
using ProyectoCafe.Application.Web.Validation;
using ProyectoCafe.Domain.Entities.Web;

namespace ProyectoCafe.Application.Web.Services;

public sealed class PublicStoriesService(
    IWebHistoriaRepository historias,
    IWebRecursoMultimediaRepository multimedia,
    MediaService media,
    IUnitOfWork unitOfWork,
    IContentCacheInvalidator cacheInvalidator,
    TimeProvider timeProvider)
{
    private readonly IWebHistoriaRepository _historias = historias;
    private readonly IWebRecursoMultimediaRepository _multimedia = multimedia;
    private readonly MediaService _media = media;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IContentCacheInvalidator _cacheInvalidator = cacheInvalidator;
    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<PagedResult<PublicStorySummaryDto>> GetPublicStoriesAsync(
        PublicStoryFilter filter,
        CancellationToken ct)
    {
        var sanitized = new PublicStoryFilter
        {
            Page = Math.Max(1, filter.Page),
            PageSize = Math.Clamp(filter.PageSize, 1, 48),
            Categoria = string.IsNullOrWhiteSpace(filter.Categoria) ? null : filter.Categoria.Trim(),
            Tag = string.IsNullOrWhiteSpace(filter.Tag) ? null : filter.Tag.Trim(),
        };

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var (items, total) = await _historias.ListPublicAsync(sanitized, now, ct);
        return new PagedResult<PublicStorySummaryDto>
        {
            Items = items.Select(MapPublicSummary).ToArray(),
            Page = sanitized.Page,
            PageSize = sanitized.PageSize,
            Total = total,
        };
    }

    public async Task<OperationResult<PublicStoryDto>> GetPublicStoryBySlugAsync(
        string slug,
        CancellationToken ct)
    {
        var normalizedSlug = (slug ?? string.Empty).Trim().ToLowerInvariant();
        if (!WebValidation.IsValidSlug(normalizedSlug))
        {
            return OperationResult<PublicStoryDto>.NotFound();
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var historia = await _historias.FindPublicBySlugAsync(normalizedSlug, now, ct);
        return historia is null
            ? OperationResult<PublicStoryDto>.NotFound()
            : OperationResult<PublicStoryDto>.Success(MapPublicDetail(historia));
    }

    public async Task<IReadOnlyList<AdminStoryDto>> GetAdminStoriesAsync(CancellationToken ct)
    {
        var list = await _historias.ListAdminAsync(ct);
        return list.Select(MapAdmin).ToArray();
    }

    public async Task<OperationResult<AdminStoryDto>> GetAdminStoryAsync(
        int id,
        CancellationToken ct)
    {
        var historia = await _historias.FindByIdAsync(id, ct);
        return historia is null
            ? OperationResult<AdminStoryDto>.NotFound()
            : OperationResult<AdminStoryDto>.Success(MapAdmin(historia));
    }

    public async Task<OperationResult<int>> CreateStoryAsync(
        UpsertStoryRequest request,
        CancellationToken ct)
    {
        if (!TryNormalize(request, out var data, out var errors))
        {
            return OperationResult<int>.Validation(errors);
        }

        if (data.ImagenPortadaId is { } portadaId &&
            await _multimedia.FindByIdAsync(portadaId, ct) is null)
        {
            return OperationResult<int>.Validation(
                WebValidation.Error(nameof(UpsertStoryRequest.ImagenPortadaId), "La imagen de portada no existe."));
        }

        if (await _historias.SlugExistsAsync(data.Slug, null, ct))
        {
            return OperationResult<int>.Validation(
                WebValidation.Error(nameof(UpsertStoryRequest.Slug), "Ya existe una historia con ese slug."));
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var historia = new ArticuloHistoria
        {
            Slug = data.Slug,
            Titulo = data.Titulo,
            Extracto = data.Extracto,
            Contenido = data.ContenidoJson,
            ImagenPortadaId = data.ImagenPortadaId,
            Categoria = data.Categoria,
            Tags = data.TagsJson,
            Autor = data.Autor,
            Estado = data.Estado,
            Destacado = data.Destacado,
            PublicadoEn = data.Estado == EstadoContenidoPublico.Publicado
                ? data.PublicadoEn ?? now
                : data.PublicadoEn,
            SeoTitle = data.SeoTitle,
            SeoDescription = data.SeoDescription,
            CreadoEn = now,
        };

        try
        {
            await _historias.AddAsync(historia, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<int>.Conflict("Ya existe una historia con esos datos.");
        }

        await _cacheInvalidator.InvalidateAsync([WebCacheTags.Stories], ct);
        return OperationResult<int>.Success(historia.ArticuloHistoriaId);
    }

    public async Task<OperationResult> UpdateStoryAsync(
        int id,
        UpsertStoryRequest request,
        CancellationToken ct)
    {
        if (!TryNormalize(request, out var data, out var errors))
        {
            return OperationResult.Validation(errors);
        }

        var historia = await _historias.FindByIdAsync(id, ct);
        if (historia is null)
        {
            return OperationResult.NotFound();
        }

        if (data.ImagenPortadaId is { } portadaId &&
            await _multimedia.FindByIdAsync(portadaId, ct) is null)
        {
            return OperationResult.Validation(
                WebValidation.Error(nameof(UpsertStoryRequest.ImagenPortadaId), "La imagen de portada no existe."));
        }

        if (await _historias.SlugExistsAsync(data.Slug, id, ct))
        {
            return OperationResult.Validation(
                WebValidation.Error(nameof(UpsertStoryRequest.Slug), "Ya existe una historia con ese slug."));
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var oldSlug = historia.Slug;
        historia.Slug = data.Slug;
        historia.Titulo = data.Titulo;
        historia.Extracto = data.Extracto;
        historia.Contenido = data.ContenidoJson;
        historia.ImagenPortadaId = data.ImagenPortadaId;
        historia.Categoria = data.Categoria;
        historia.Tags = data.TagsJson;
        historia.Autor = data.Autor;
        historia.Estado = data.Estado;
        historia.Destacado = data.Destacado;
        historia.PublicadoEn = data.Estado == EstadoContenidoPublico.Publicado
            ? historia.PublicadoEn ?? data.PublicadoEn ?? now
            : data.PublicadoEn;
        historia.SeoTitle = data.SeoTitle;
        historia.SeoDescription = data.SeoDescription;
        historia.ActualizadoEn = now;

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult.Conflict("La historia fue modificada por otra operación.");
        }

        if (!string.Equals(oldSlug, data.Slug, StringComparison.Ordinal))
        {
            await _media.DeleteStoryMediaAsync(oldSlug, ct);
        }

        await _cacheInvalidator.InvalidateAsync([WebCacheTags.Stories], ct);
        return OperationResult.Success();
    }

    public async Task<OperationResult> ChangeStoryStateAsync(
        int id,
        EstadoContenidoPublico estado,
        CancellationToken ct)
    {
        if (!Enum.IsDefined(estado))
        {
            return OperationResult.Validation(
                WebValidation.Error(nameof(estado), "El estado no es válido."));
        }

        var historia = await _historias.FindByIdAsync(id, ct);
        if (historia is null)
        {
            return OperationResult.NotFound();
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var wasPublished = historia.Estado == EstadoContenidoPublico.Publicado;
        historia.Estado = estado;
        historia.PublicadoEn = estado == EstadoContenidoPublico.Publicado
            ? historia.PublicadoEn ?? now
            : historia.PublicadoEn;
        historia.ActualizadoEn = now;

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult.Conflict("La historia fue modificada por otra operación.");
        }

        if (wasPublished && estado != EstadoContenidoPublico.Publicado)
        {
            await _media.DeleteStoryMediaAsync(historia.Slug, ct);
        }

        await _cacheInvalidator.InvalidateAsync([WebCacheTags.Stories], ct);
        return OperationResult.Success();
    }

    public async Task<OperationResult> DeleteStoryAsync(int id, CancellationToken ct)
    {
        var historia = await _historias.FindByIdAsync(id, ct);
        if (historia is null)
        {
            return OperationResult.NotFound();
        }

        var slug = historia.Slug;
        _historias.Remove(historia);

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult.Conflict("La historia tiene registros relacionados.");
        }

        await _media.DeleteStoryMediaAsync(slug, ct);
        await _cacheInvalidator.InvalidateAsync([WebCacheTags.Stories], ct);
        return OperationResult.Success();
    }

    private static bool TryNormalize(
        UpsertStoryRequest request,
        out NormalizedStory data,
        out Dictionary<string, string[]> errors)
    {
        data = new NormalizedStory();
        errors = new Dictionary<string, string[]>();

        var slug = (request.Slug ?? string.Empty).Trim().ToLowerInvariant();
        var slugError = WebValidation.SlugError(slug);
        if (slugError is not null)
        {
            AddError(errors, nameof(UpsertStoryRequest.Slug), slugError);
        }
        else
        {
            data.Slug = slug;
        }

        var titulo = (request.Titulo ?? string.Empty).Trim();
        var tituloError = WebValidation.ValidateRequired(titulo, "El título", 200);
        if (tituloError is not null)
        {
            AddError(errors, nameof(UpsertStoryRequest.Titulo), tituloError);
        }
        else
        {
            data.Titulo = titulo;
        }

        var extracto = Clean(request.Extracto);
        var extractoError = WebValidation.ValidateOptional(extracto, "El extracto", 1000);
        if (extractoError is not null)
        {
            AddError(errors, nameof(UpsertStoryRequest.Extracto), extractoError);
        }
        else
        {
            data.Extracto = extracto;
        }

        var contenidoError = WebValidation.ValidateStoryBlocks(request.Contenido);
        if (contenidoError is not null)
        {
            AddError(errors, nameof(UpsertStoryRequest.Contenido), contenidoError);
        }
        else
        {
            data.ContenidoJson = request.Contenido.ValueKind == JsonValueKind.Undefined
                ? "[]"
                : request.Contenido.GetRawText();
        }

        if (request.ImagenPortadaId is <= 0)
        {
            AddError(errors, nameof(UpsertStoryRequest.ImagenPortadaId), "La imagen de portada no es válida.");
        }
        else
        {
            data.ImagenPortadaId = request.ImagenPortadaId;
        }

        var categoria = Clean(request.Categoria);
        var categoriaError = WebValidation.ValidateOptional(categoria, "La categoría", 80);
        if (categoriaError is not null)
        {
            AddError(errors, nameof(UpsertStoryRequest.Categoria), categoriaError);
        }
        else
        {
            data.Categoria = categoria;
        }

        if (!WebValidation.TryNormalizeTags(request.Tags, out var tags, out var tagsError))
        {
            AddError(errors, nameof(UpsertStoryRequest.Tags), tagsError ?? "Las etiquetas no son válidas.");
        }
        else
        {
            data.TagsJson = WebValidation.SerializeTags(tags);
        }

        var autor = Clean(request.Autor);
        var autorError = WebValidation.ValidateOptional(autor, "El autor", 120);
        if (autorError is not null)
        {
            AddError(errors, nameof(UpsertStoryRequest.Autor), autorError);
        }
        else
        {
            data.Autor = autor;
        }

        if (!Enum.IsDefined(request.Estado))
        {
            AddError(errors, nameof(UpsertStoryRequest.Estado), "El estado no es válido.");
        }
        else
        {
            data.Estado = request.Estado;
        }

        data.Destacado = request.Destacado;
        data.PublicadoEn = request.PublicadoEn;

        var seoTitle = Clean(request.SeoTitle);
        var seoTitleError = WebValidation.ValidateOptional(seoTitle, "El título SEO", 200);
        if (seoTitleError is not null)
        {
            AddError(errors, nameof(UpsertStoryRequest.SeoTitle), seoTitleError);
        }
        else
        {
            data.SeoTitle = seoTitle;
        }

        var seoDescription = Clean(request.SeoDescription);
        var seoDescriptionError = WebValidation.ValidateOptional(seoDescription, "La descripción SEO", 400);
        if (seoDescriptionError is not null)
        {
            AddError(errors, nameof(UpsertStoryRequest.SeoDescription), seoDescriptionError);
        }
        else
        {
            data.SeoDescription = seoDescription;
        }

        return errors.Count == 0;
    }

    private static PublicStorySummaryDto MapPublicSummary(ArticuloHistoria historia) =>
        new()
        {
            ArticuloHistoriaId = historia.ArticuloHistoriaId,
            Slug = historia.Slug,
            Titulo = historia.Titulo,
            Extracto = historia.Extracto,
            ImagenPortadaId = historia.ImagenPortadaId,
            Categoria = historia.Categoria,
            Tags = WebValidation.DeserializeTags(historia.Tags),
            Autor = historia.Autor,
            Destacado = historia.Destacado,
            PublicadoEn = historia.PublicadoEn,
            SeoTitle = historia.SeoTitle,
            SeoDescription = historia.SeoDescription,
        };

    private static PublicStoryDto MapPublicDetail(ArticuloHistoria historia) =>
        new()
        {
            ArticuloHistoriaId = historia.ArticuloHistoriaId,
            Slug = historia.Slug,
            Titulo = historia.Titulo,
            Extracto = historia.Extracto,
            Contenido = WebValidation.ParseJsonElement(historia.Contenido),
            ImagenPortadaId = historia.ImagenPortadaId,
            Categoria = historia.Categoria,
            Tags = WebValidation.DeserializeTags(historia.Tags),
            Autor = historia.Autor,
            Destacado = historia.Destacado,
            PublicadoEn = historia.PublicadoEn,
            SeoTitle = historia.SeoTitle,
            SeoDescription = historia.SeoDescription,
        };

    private static AdminStoryDto MapAdmin(ArticuloHistoria historia) =>
        new()
        {
            ArticuloHistoriaId = historia.ArticuloHistoriaId,
            Slug = historia.Slug,
            Titulo = historia.Titulo,
            Extracto = historia.Extracto,
            Contenido = WebValidation.ParseJsonElement(historia.Contenido),
            ImagenPortadaId = historia.ImagenPortadaId,
            Categoria = historia.Categoria,
            Tags = WebValidation.DeserializeTags(historia.Tags),
            Autor = historia.Autor,
            Estado = historia.Estado,
            Destacado = historia.Destacado,
            PublicadoEn = historia.PublicadoEn,
            SeoTitle = historia.SeoTitle,
            SeoDescription = historia.SeoDescription,
            CreadoEn = historia.CreadoEn,
            ActualizadoEn = historia.ActualizadoEn,
        };

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void AddError(Dictionary<string, string[]> errors, string key, string message)
    {
        if (errors.TryGetValue(key, out var current))
        {
            errors[key] = [.. current, message];
            return;
        }

        errors[key] = [message];
    }

    private sealed class NormalizedStory
    {
        public string Slug { get; set; } = string.Empty;
        public string Titulo { get; set; } = string.Empty;
        public string? Extracto { get; set; }
        public string ContenidoJson { get; set; } = "[]";
        public int? ImagenPortadaId { get; set; }
        public string? Categoria { get; set; }
        public string TagsJson { get; set; } = "[]";
        public string? Autor { get; set; }
        public EstadoContenidoPublico Estado { get; set; }
        public bool Destacado { get; set; }
        public DateTime? PublicadoEn { get; set; }
        public string? SeoTitle { get; set; }
        public string? SeoDescription { get; set; }
    }
}
