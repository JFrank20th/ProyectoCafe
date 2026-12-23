using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.Web.Abstractions;
using ProyectoCafe.Application.Web.Dtos;
using ProyectoCafe.Application.Web.Validation;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Entities.Web;

namespace ProyectoCafe.Application.Web.Services;

public sealed class PublicCatalogService(
    IWebProductoRepository productos,
    IWebAjusteSitioRepository ajustes,
    ILoteCafeRepository lotes,
    MediaService media,
    IUnitOfWork unitOfWork,
    IContentCacheInvalidator cacheInvalidator,
    TimeProvider timeProvider)
{
    private readonly IWebProductoRepository _productos = productos;
    private readonly IWebAjusteSitioRepository _ajustes = ajustes;
    private readonly ILoteCafeRepository _lotes = lotes;
    private readonly MediaService _media = media;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IContentCacheInvalidator _cacheInvalidator = cacheInvalidator;
    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<PublicSiteDto> GetPublicSiteAsync(CancellationToken ct)
    {
        var ajuste = await _ajustes.FindAsync(ct);
        return MapPublicSite(ajuste);
    }

    public async Task<PagedResult<PublicProductDto>> GetPublicProductsAsync(
        PublicProductFilter filter,
        CancellationToken ct)
    {
        var sanitized = new PublicProductFilter
        {
            Page = Math.Max(1, filter.Page),
            PageSize = Math.Clamp(filter.PageSize, 1, 48),
            Proceso = filter.Proceso,
            Busqueda = string.IsNullOrWhiteSpace(filter.Busqueda) ? null : filter.Busqueda.Trim(),
            Destacado = filter.Destacado,
        };

        var (items, total) = await _productos.ListPublicAsync(sanitized, ct);
        return new PagedResult<PublicProductDto>
        {
            Items = items.Select(MapPublicProduct).ToArray(),
            Page = sanitized.Page,
            PageSize = sanitized.PageSize,
            Total = total,
        };
    }

    public async Task<OperationResult<PublicProductDto>> GetPublicProductBySlugAsync(
        string slug,
        CancellationToken ct)
    {
        var normalizedSlug = (slug ?? string.Empty).Trim().ToLowerInvariant();
        if (!WebValidation.IsValidSlug(normalizedSlug))
        {
            return OperationResult<PublicProductDto>.NotFound();
        }

        var producto = await _productos.FindPublicBySlugAsync(normalizedSlug, ct);
        return producto is null
            ? OperationResult<PublicProductDto>.NotFound()
            : OperationResult<PublicProductDto>.Success(MapPublicProduct(producto));
    }

    public async Task<IReadOnlyList<AdminProductDto>> GetAdminProductsAsync(CancellationToken ct)
    {
        var list = await _productos.ListAdminAsync(ct);
        return list.Select(MapAdminProduct).ToArray();
    }

    public async Task<OperationResult<AdminProductDto>> GetAdminProductAsync(
        int id,
        CancellationToken ct)
    {
        var producto = await _productos.FindByIdAsync(id, ct);
        return producto is null
            ? OperationResult<AdminProductDto>.NotFound()
            : OperationResult<AdminProductDto>.Success(MapAdminProduct(producto));
    }

    public async Task<OperationResult<int>> CreateProductAsync(
        UpsertProductRequest request,
        CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        if (!TryNormalizeProduct(request, out var data, out var errors))
        {
            return OperationResult<int>.Validation(errors);
        }

        if (data.LoteCafeId is { } loteId)
        {
            var lote = await _lotes.FindLoteAsync(loteId, ct);
            if (lote is null || lote.Estado == EstadoLoteCafe.Eliminado)
            {
                return OperationResult<int>.Validation(
                    WebValidation.Error(nameof(UpsertProductRequest.LoteCafeId), "El lote vinculado no existe."));
            }
        }

        if (await _productos.SlugExistsAsync(data.Slug, null, ct))
        {
            return OperationResult<int>.Validation(
                WebValidation.Error(nameof(UpsertProductRequest.Slug), "Ya existe un producto con ese slug."));
        }

        var producto = new ProductoPublico
        {
            Slug = data.Slug,
            Nombre = data.Nombre,
            TituloEditorial = data.TituloEditorial,
            Resumen = data.Resumen,
            Historia = data.Historia,
            NotasCata = data.NotasCata,
            AlturaMsnm = data.AlturaMsnm,
            VariedadTexto = data.VariedadTexto,
            Proceso = data.Proceso,
            Cosecha = data.Cosecha,
            Tueste = data.Tueste,
            Finca = data.Finca,
            Region = data.Region,
            ProductorPublico = data.ProductorPublico,
            LoteCafeId = data.LoteCafeId,
            Estado = data.Estado,
            Destacado = data.Destacado,
            Orden = data.Orden,
            SeoTitle = data.SeoTitle,
            SeoDescription = data.SeoDescription,
            CreadoEn = now,
            Variantes = data.Variantes.Select(v => new ProductoPublicoVariante
            {
                PresentacionGramos = v.PresentacionGramos,
                Molienda = v.Molienda,
                Precio = v.Precio,
                SKU = v.SKU,
                Activo = v.Activo,
                StockPublico = v.StockPublico,
                CreadoEn = now,
            }).ToList(),
        };

        if (!HasActiveVariantForPublish(producto))
        {
            return OperationResult<int>.Validation(
                WebValidation.Error(
                    nameof(UpsertProductRequest.Variantes),
                    "Un producto publicado debe tener al menos una variante activa."));
        }

        try
        {
            await _productos.AddAsync(producto, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<int>.Conflict("Ya existe un producto con esos datos.");
        }

        await _cacheInvalidator.InvalidateAsync([WebCacheTags.Products], ct);
        return OperationResult<int>.Success(producto.ProductoPublicoId);
    }

    public async Task<OperationResult> UpdateProductAsync(
        int id,
        UpsertProductRequest request,
        CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        if (!TryNormalizeProduct(request, out var data, out var errors))
        {
            return OperationResult.Validation(errors);
        }

        var producto = await _productos.FindByIdAsync(id, ct);
        if (producto is null)
        {
            return OperationResult.NotFound();
        }

        if (data.LoteCafeId is { } loteId)
        {
            var lote = await _lotes.FindLoteAsync(loteId, ct);
            if (lote is null || lote.Estado == EstadoLoteCafe.Eliminado)
            {
                return OperationResult.Validation(
                    WebValidation.Error(nameof(UpsertProductRequest.LoteCafeId), "El lote vinculado no existe."));
            }
        }

        if (await _productos.SlugExistsAsync(data.Slug, id, ct))
        {
            return OperationResult.Validation(
                WebValidation.Error(nameof(UpsertProductRequest.Slug), "Ya existe un producto con ese slug."));
        }

        var existingById = producto.Variantes.ToDictionary(v => v.ProductoPublicoVarianteId);
        foreach (var variant in data.Variantes)
        {
            if (variant.ProductoPublicoVarianteId is { } variantId &&
                !existingById.ContainsKey(variantId))
            {
                return OperationResult.Validation(
                    WebValidation.Error(
                        nameof(UpsertProductVariantRequest.ProductoPublicoVarianteId),
                        $"La variante {variantId} no pertenece a este producto."));
            }
        }

        var oldSlug = producto.Slug;
        producto.Slug = data.Slug;
        producto.Nombre = data.Nombre;
        producto.TituloEditorial = data.TituloEditorial;
        producto.Resumen = data.Resumen;
        producto.Historia = data.Historia;
        producto.NotasCata = data.NotasCata;
        producto.AlturaMsnm = data.AlturaMsnm;
        producto.VariedadTexto = data.VariedadTexto;
        producto.Proceso = data.Proceso;
        producto.Cosecha = data.Cosecha;
        producto.Tueste = data.Tueste;
        producto.Finca = data.Finca;
        producto.Region = data.Region;
        producto.ProductorPublico = data.ProductorPublico;
        producto.LoteCafeId = data.LoteCafeId;
        producto.Estado = data.Estado;
        producto.Destacado = data.Destacado;
        producto.Orden = data.Orden;
        producto.SeoTitle = data.SeoTitle;
        producto.SeoDescription = data.SeoDescription;
        producto.ActualizadoEn = now;

        var matchedIds = new HashSet<int>();
        foreach (var variantRequest in data.Variantes)
        {
            ProductoPublicoVariante? target = null;
            if (variantRequest.ProductoPublicoVarianteId is { } variantId &&
                existingById.TryGetValue(variantId, out var byId))
            {
                target = byId;
            }
            else
            {
                target = producto.Variantes.FirstOrDefault(v =>
                    !matchedIds.Contains(v.ProductoPublicoVarianteId) &&
                    v.PresentacionGramos == variantRequest.PresentacionGramos &&
                    v.Molienda == variantRequest.Molienda);
            }

            if (target is null)
            {
                target = new ProductoPublicoVariante
                {
                    PresentacionGramos = variantRequest.PresentacionGramos,
                    Molienda = variantRequest.Molienda,
                    Precio = variantRequest.Precio,
                    SKU = variantRequest.SKU,
                    Activo = variantRequest.Activo,
                    StockPublico = variantRequest.StockPublico,
                    CreadoEn = now,
                };
                producto.Variantes.Add(target);
            }
            else
            {
                target.PresentacionGramos = variantRequest.PresentacionGramos;
                target.Molienda = variantRequest.Molienda;
                target.Precio = variantRequest.Precio;
                target.SKU = variantRequest.SKU;
                target.Activo = variantRequest.Activo;
                target.StockPublico = variantRequest.StockPublico;
                target.ActualizadoEn = now;
                matchedIds.Add(target.ProductoPublicoVarianteId);
            }
        }

        var toRemove = producto.Variantes
            .Where(v => !matchedIds.Contains(v.ProductoPublicoVarianteId) && v.ProductoPublicoVarianteId != 0)
            .ToArray();
        foreach (var variant in toRemove)
        {
            if (await _productos.AnyOrderItemForVariantAsync(variant.ProductoPublicoVarianteId, ct))
            {
                variant.Activo = false;
                variant.StockPublico = 0;
                variant.ActualizadoEn = now;
            }
            else
            {
                producto.Variantes.Remove(variant);
                _productos.RemoveVariant(variant);
            }
        }

        if (!HasActiveVariantForPublish(producto))
        {
            return OperationResult.Validation(
                WebValidation.Error(
                    nameof(UpsertProductRequest.Variantes),
                    "Un producto publicado debe tener al menos una variante activa."));
        }

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult.Conflict("El producto fue modificado por otra operación.");
        }

        if (!string.Equals(oldSlug, data.Slug, StringComparison.Ordinal))
        {
            await _media.DeleteProductMediaAsync(oldSlug, ct);
        }

        await _cacheInvalidator.InvalidateAsync([WebCacheTags.Products], ct);
        return OperationResult.Success();
    }

    public async Task<OperationResult> ChangeProductStateAsync(
        int id,
        EstadoContenidoPublico estado,
        CancellationToken ct)
    {
        if (!Enum.IsDefined(estado))
        {
            return OperationResult.Validation(
                WebValidation.Error(nameof(estado), "El estado no es válido."));
        }

        var producto = await _productos.FindByIdAsync(id, ct);
        if (producto is null)
        {
            return OperationResult.NotFound();
        }

        if (estado == EstadoContenidoPublico.Publicado &&
            !producto.Variantes.Any(v => v.Activo))
        {
            return OperationResult.Validation(
                WebValidation.Error(nameof(estado), "Un producto publicado debe tener al menos una variante activa."));
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var wasPublished = producto.Estado == EstadoContenidoPublico.Publicado;
        producto.Estado = estado;
        producto.ActualizadoEn = now;

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult.Conflict("El producto fue modificado por otra operación.");
        }

        if (wasPublished && estado != EstadoContenidoPublico.Publicado)
        {
            await _media.DeleteProductMediaAsync(producto.Slug, ct);
        }

        await _cacheInvalidator.InvalidateAsync([WebCacheTags.Products], ct);
        return OperationResult.Success();
    }

    public async Task<OperationResult> DeleteProductAsync(int id, CancellationToken ct)
    {
        var producto = await _productos.FindByIdAsync(id, ct);
        if (producto is null)
        {
            return OperationResult.NotFound();
        }

        if (await _productos.AnyOrderItemForProductAsync(id, ct))
        {
            return OperationResult.Conflict(
                "El producto tiene pedidos asociados; archívalo en lugar de eliminarlo.");
        }

        var slug = producto.Slug;
        _productos.Remove(producto);

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult.Conflict("El producto tiene registros relacionados.");
        }

        await _media.DeleteProductMediaAsync(slug, ct);
        await _cacheInvalidator.InvalidateAsync([WebCacheTags.Products], ct);
        return OperationResult.Success();
    }

    public async Task<AdminSiteSettingsDto> GetAdminSiteSettingsAsync(CancellationToken ct)
    {
        var ajuste = await _ajustes.FindAsync(ct);
        return MapAdminSite(ajuste);
    }

    public async Task<OperationResult<AdminSiteSettingsDto>> UpdateSiteSettingsAsync(
        UpsertSiteSettingsRequest request,
        CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.TarifaEnvio < 0)
        {
            AddError(errors, nameof(request.TarifaEnvio), "La tarifa de envío no puede ser negativa.");
        }

        if (request.UmbralEnvioGratis < 0)
        {
            AddError(errors, nameof(request.UmbralEnvioGratis), "El umbral de envío gratis no puede ser negativo.");
        }

        ValidateOptionalEmail(errors, nameof(request.ContactoEmail), request.ContactoEmail);
        ValidateOptionalLength(errors, nameof(request.WhatsApp), request.WhatsApp, 30);
        ValidateOptionalLength(errors, nameof(request.Telefono), request.Telefono, 30);
        ValidateOptionalUrl(errors, nameof(request.InstagramUrl), request.InstagramUrl);
        ValidateOptionalUrl(errors, nameof(request.FacebookUrl), request.FacebookUrl);
        ValidateOptionalUrl(errors, nameof(request.TikTokUrl), request.TikTokUrl);
        ValidateOptionalLength(errors, nameof(request.TextoLegalPrivacidad), request.TextoLegalPrivacidad, 20000);
        ValidateOptionalLength(errors, nameof(request.TextoLegalTerminos), request.TextoLegalTerminos, 20000);
        ValidateOptionalLength(errors, nameof(request.TextoLegalEnvios), request.TextoLegalEnvios, 20000);
        ValidateOptionalLength(errors, nameof(request.SeoTituloGlobal), request.SeoTituloGlobal, 200);
        ValidateOptionalLength(errors, nameof(request.SeoDescripcionGlobal), request.SeoDescripcionGlobal, 400);

        if (errors.Count > 0)
        {
            return OperationResult<AdminSiteSettingsDto>.Validation(errors);
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var ajuste = await _ajustes.FindAsync(ct);
        if (ajuste is null)
        {
            ajuste = new AjusteSitio
            {
                AjusteSitioId = AjusteSitio.FilaUnicaId,
                CreadoEn = now,
            };
            ApplySettings(ajuste, request);
            await _ajustes.AddAsync(ajuste, ct);
        }
        else
        {
            ApplySettings(ajuste, request);
            ajuste.ActualizadoEn = now;
        }

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<AdminSiteSettingsDto>.Conflict("Los ajustes fueron modificados por otra operación.");
        }

        await _cacheInvalidator.InvalidateAsync([WebCacheTags.Site], ct);
        return OperationResult<AdminSiteSettingsDto>.Success(MapAdminSite(ajuste));
    }

    private static void ApplySettings(AjusteSitio entity, UpsertSiteSettingsRequest request)
    {
        entity.TarifaEnvio = request.TarifaEnvio;
        entity.UmbralEnvioGratis = request.UmbralEnvioGratis;
        entity.HabilitarRecogida = request.HabilitarRecogida;
        entity.ContactoEmail = Clean(request.ContactoEmail);
        entity.WhatsApp = Clean(request.WhatsApp);
        entity.Telefono = Clean(request.Telefono);
        entity.InstagramUrl = Clean(request.InstagramUrl);
        entity.FacebookUrl = Clean(request.FacebookUrl);
        entity.TikTokUrl = Clean(request.TikTokUrl);
        entity.TextoLegalPrivacidad = Clean(request.TextoLegalPrivacidad);
        entity.TextoLegalTerminos = Clean(request.TextoLegalTerminos);
        entity.TextoLegalEnvios = Clean(request.TextoLegalEnvios);
        entity.SeoTituloGlobal = Clean(request.SeoTituloGlobal);
        entity.SeoDescripcionGlobal = Clean(request.SeoDescripcionGlobal);
    }

    private static bool HasActiveVariantForPublish(ProductoPublico producto) =>
        producto.Estado != EstadoContenidoPublico.Publicado ||
        producto.Variantes.Any(v => v.Activo);

    private static bool TryNormalizeProduct(
        UpsertProductRequest request,
        out NormalizedProduct data,
        out Dictionary<string, string[]> errors)
    {
        data = new NormalizedProduct();
        errors = new Dictionary<string, string[]>();

        var slug = (request.Slug ?? string.Empty).Trim().ToLowerInvariant();
        var slugError = WebValidation.SlugError(slug);
        if (slugError is not null)
        {
            AddError(errors, nameof(UpsertProductRequest.Slug), slugError);
        }
        else
        {
            data.Slug = slug;
        }

        NormalizeRequired(errors, nameof(UpsertProductRequest.Nombre), request.Nombre, 150, "El nombre", out var nombre);
        data.Nombre = nombre;

        NormalizeOptional(errors, nameof(UpsertProductRequest.TituloEditorial), request.TituloEditorial, 200, out var titulo);
        data.TituloEditorial = titulo;

        NormalizeOptional(errors, nameof(UpsertProductRequest.Resumen), request.Resumen, 1000, out var resumen);
        data.Resumen = resumen;

        NormalizeOptional(errors, nameof(UpsertProductRequest.Historia), request.Historia, 30000, out var historia);
        data.Historia = historia;

        NormalizeOptional(errors, nameof(UpsertProductRequest.NotasCata), request.NotasCata, 1000, out var notas);
        data.NotasCata = notas;

        if (request.AlturaMsnm is { } altura && (altura < 0 || altura > 9000))
        {
            AddError(errors, nameof(UpsertProductRequest.AlturaMsnm), "La altura debe estar entre 0 y 9000 msnm.");
        }
        else
        {
            data.AlturaMsnm = request.AlturaMsnm;
        }

        NormalizeOptional(errors, nameof(UpsertProductRequest.VariedadTexto), request.VariedadTexto, 200, out var variedad);
        data.VariedadTexto = variedad;

        if (!Enum.IsDefined(request.Proceso))
        {
            AddError(errors, nameof(UpsertProductRequest.Proceso), "El proceso no es válido.");
        }
        else
        {
            data.Proceso = request.Proceso;
        }

        NormalizeOptional(errors, nameof(UpsertProductRequest.Cosecha), request.Cosecha, 100, out var cosecha);
        data.Cosecha = cosecha;

        NormalizeOptional(errors, nameof(UpsertProductRequest.Tueste), request.Tueste, 100, out var tueste);
        data.Tueste = tueste;

        NormalizeOptional(errors, nameof(UpsertProductRequest.Finca), request.Finca, 200, out var finca);
        data.Finca = finca;

        NormalizeOptional(errors, nameof(UpsertProductRequest.Region), request.Region, 200, out var region);
        data.Region = region;

        NormalizeOptional(errors, nameof(UpsertProductRequest.ProductorPublico), request.ProductorPublico, 200, out var productor);
        data.ProductorPublico = productor;

        if (request.LoteCafeId is <= 0)
        {
            AddError(errors, nameof(UpsertProductRequest.LoteCafeId), "El lote vinculado no es válido.");
        }
        else
        {
            data.LoteCafeId = request.LoteCafeId;
        }

        if (!Enum.IsDefined(request.Estado))
        {
            AddError(errors, nameof(UpsertProductRequest.Estado), "El estado no es válido.");
        }
        else
        {
            data.Estado = request.Estado;
        }

        data.Destacado = request.Destacado;
        data.Orden = request.Orden;

        NormalizeOptional(errors, nameof(UpsertProductRequest.SeoTitle), request.SeoTitle, 200, out var seoTitle);
        data.SeoTitle = seoTitle;

        NormalizeOptional(errors, nameof(UpsertProductRequest.SeoDescription), request.SeoDescription, 400, out var seoDescription);
        data.SeoDescription = seoDescription;

        var variants = request.Variantes ?? [];
        if (variants.Count == 0)
        {
            AddError(errors, nameof(UpsertProductRequest.Variantes), "El producto debe tener al menos una variante.");
        }
        else if (variants.Count > 40)
        {
            AddError(errors, nameof(UpsertProductRequest.Variantes), "No se permiten más de 40 variantes.");
        }

        var keys = new HashSet<(int, MoliendaPublica)>();
        var skus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var normalizedVariants = new List<NormalizedVariant>();
        for (var index = 0; index < variants.Count; index++)
        {
            var variant = variants[index];
            var prefix = $"{nameof(UpsertProductRequest.Variantes)}[{index}]";

            if (!ProductoPublicoVariante.PresentacionesPermitidas.Contains(variant.PresentacionGramos))
            {
                AddError(errors, prefix + ".PresentacionGramos", "El gramaje debe ser 250, 340, 500 o 1000.");
            }

            if (!Enum.IsDefined(variant.Molienda))
            {
                AddError(errors, prefix + ".Molienda", "La molienda no es válida.");
            }

            if (variant.Precio <= 0)
            {
                AddError(errors, prefix + ".Precio", "El precio debe ser mayor que cero.");
            }

            var sku = (variant.SKU ?? string.Empty).Trim();
            if (sku.Length == 0 || sku.Length > 60)
            {
                AddError(errors, prefix + ".SKU", "El SKU es requerido y no puede exceder 60 caracteres.");
            }
            else if (!skus.Add(sku))
            {
                AddError(errors, prefix + ".SKU", "El SKU está repetido entre las variantes.");
            }

            if (variant.StockPublico < 0)
            {
                AddError(errors, prefix + ".StockPublico", "El stock público no puede ser negativo.");
            }

            if (!keys.Add((variant.PresentacionGramos, variant.Molienda)))
            {
                AddError(errors, prefix, "No se puede repetir la combinación de gramaje y molienda.");
            }

            normalizedVariants.Add(new NormalizedVariant
            {
                ProductoPublicoVarianteId = variant.ProductoPublicoVarianteId,
                PresentacionGramos = variant.PresentacionGramos,
                Molienda = variant.Molienda,
                Precio = Math.Round(variant.Precio, 2, MidpointRounding.AwayFromZero),
                SKU = sku,
                Activo = variant.Activo,
                StockPublico = variant.StockPublico,
            });
        }

        data.Variantes = normalizedVariants;
        return errors.Count == 0;
    }

    private static PublicProductDto MapPublicProduct(ProductoPublico producto)
    {
        var variants = producto.Variantes
            .Where(v => v.Activo)
            .OrderBy(v => v.PresentacionGramos)
            .ThenBy(v => v.Molienda)
            .Select(v => new PublicProductVariantDto
            {
                ProductoPublicoVarianteId = v.ProductoPublicoVarianteId,
                PresentacionGramos = v.PresentacionGramos,
                Molienda = v.Molienda,
                Precio = v.Precio,
                SKU = v.SKU,
                Activo = v.Activo,
                StockPublico = v.StockPublico,
            })
            .ToArray();

        return new PublicProductDto
        {
            ProductoPublicoId = producto.ProductoPublicoId,
            Slug = producto.Slug,
            Nombre = producto.Nombre,
            TituloEditorial = producto.TituloEditorial,
            Resumen = producto.Resumen,
            Historia = producto.Historia,
            NotasCata = producto.NotasCata,
            AlturaMsnm = producto.AlturaMsnm,
            VariedadTexto = producto.VariedadTexto,
            Proceso = producto.Proceso,
            Cosecha = producto.Cosecha,
            Tueste = producto.Tueste,
            Finca = producto.Finca,
            Region = producto.Region,
            ProductorPublico = producto.ProductorPublico,
            Destacado = producto.Destacado,
            Orden = producto.Orden,
            SeoTitle = producto.SeoTitle,
            SeoDescription = producto.SeoDescription,
            PrecioDesde = variants.Length > 0 ? variants.Min(v => v.Precio) : null,
            Variantes = variants,
        };
    }

    private static AdminProductDto MapAdminProduct(ProductoPublico producto) =>
        new()
        {
            ProductoPublicoId = producto.ProductoPublicoId,
            Slug = producto.Slug,
            Nombre = producto.Nombre,
            TituloEditorial = producto.TituloEditorial,
            Resumen = producto.Resumen,
            Historia = producto.Historia,
            NotasCata = producto.NotasCata,
            AlturaMsnm = producto.AlturaMsnm,
            VariedadTexto = producto.VariedadTexto,
            Proceso = producto.Proceso,
            Cosecha = producto.Cosecha,
            Tueste = producto.Tueste,
            Finca = producto.Finca,
            Region = producto.Region,
            ProductorPublico = producto.ProductorPublico,
            LoteCafeId = producto.LoteCafeId,
            Estado = producto.Estado,
            Destacado = producto.Destacado,
            Orden = producto.Orden,
            SeoTitle = producto.SeoTitle,
            SeoDescription = producto.SeoDescription,
            CreadoEn = producto.CreadoEn,
            ActualizadoEn = producto.ActualizadoEn,
            Variantes = producto.Variantes
                .OrderBy(v => v.PresentacionGramos)
                .ThenBy(v => v.Molienda)
                .Select(v => new AdminProductVariantDto
                {
                    ProductoPublicoVarianteId = v.ProductoPublicoVarianteId,
                    PresentacionGramos = v.PresentacionGramos,
                    Molienda = v.Molienda,
                    Precio = v.Precio,
                    SKU = v.SKU,
                    Activo = v.Activo,
                    StockPublico = v.StockPublico,
                })
                .ToArray(),
        };

    private static PublicSiteDto MapPublicSite(AjusteSitio? ajuste) =>
        new()
        {
            TarifaEnvio = ajuste?.TarifaEnvio ?? 12000m,
            UmbralEnvioGratis = ajuste?.UmbralEnvioGratis ?? 150000m,
            HabilitarRecogida = ajuste?.HabilitarRecogida ?? true,
            ContactoEmail = ajuste?.ContactoEmail,
            WhatsApp = ajuste?.WhatsApp,
            Telefono = ajuste?.Telefono,
            InstagramUrl = ajuste?.InstagramUrl,
            FacebookUrl = ajuste?.FacebookUrl,
            TikTokUrl = ajuste?.TikTokUrl,
            TextoLegalPrivacidad = ajuste?.TextoLegalPrivacidad,
            TextoLegalTerminos = ajuste?.TextoLegalTerminos,
            TextoLegalEnvios = ajuste?.TextoLegalEnvios,
            SeoTituloGlobal = ajuste?.SeoTituloGlobal,
            SeoDescripcionGlobal = ajuste?.SeoDescripcionGlobal,
        };

    private static AdminSiteSettingsDto MapAdminSite(AjusteSitio? ajuste) =>
        new()
        {
            TarifaEnvio = ajuste?.TarifaEnvio ?? 0m,
            UmbralEnvioGratis = ajuste?.UmbralEnvioGratis ?? 0m,
            HabilitarRecogida = ajuste?.HabilitarRecogida ?? true,
            ContactoEmail = ajuste?.ContactoEmail,
            WhatsApp = ajuste?.WhatsApp,
            Telefono = ajuste?.Telefono,
            InstagramUrl = ajuste?.InstagramUrl,
            FacebookUrl = ajuste?.FacebookUrl,
            TikTokUrl = ajuste?.TikTokUrl,
            TextoLegalPrivacidad = ajuste?.TextoLegalPrivacidad,
            TextoLegalTerminos = ajuste?.TextoLegalTerminos,
            TextoLegalEnvios = ajuste?.TextoLegalEnvios,
            SeoTituloGlobal = ajuste?.SeoTituloGlobal,
            SeoDescripcionGlobal = ajuste?.SeoDescripcionGlobal,
            Existe = ajuste is not null,
            ActualizadoEn = ajuste?.ActualizadoEn,
        };

    private static string? Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim();
    }

    private static void NormalizeRequired(
        Dictionary<string, string[]> errors,
        string key,
        string? value,
        int maxLength,
        string label,
        out string normalized)
    {
        normalized = (value ?? string.Empty).Trim();
        var error = WebValidation.ValidateRequired(normalized, label, maxLength);
        if (error is not null)
        {
            AddError(errors, key, error);
        }
    }

    private static void NormalizeOptional(
        Dictionary<string, string[]> errors,
        string key,
        string? value,
        int maxLength,
        out string? normalized)
    {
        normalized = Clean(value);
        var error = WebValidation.ValidateOptional(normalized, key, maxLength);
        if (error is not null)
        {
            AddError(errors, key, error);
        }
    }

    private static void ValidateOptionalEmail(
        Dictionary<string, string[]> errors,
        string key,
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        var error = WebValidation.ValidateEmail(value);
        if (error is not null)
        {
            AddError(errors, key, error);
        }
    }

    private static void ValidateOptionalUrl(
        Dictionary<string, string[]> errors,
        string key,
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            AddError(errors, key, "La URL debe ser absoluta http/https.");
        }
    }

    private static void ValidateOptionalLength(
        Dictionary<string, string[]> errors,
        string key,
        string? value,
        int maxLength)
    {
        var error = WebValidation.ValidateOptional(value, key, maxLength);
        if (error is not null)
        {
            AddError(errors, key, error);
        }
    }

    private static void AddError(Dictionary<string, string[]> errors, string key, string message)
    {
        if (errors.TryGetValue(key, out var current))
        {
            errors[key] = [.. current, message];
            return;
        }

        errors[key] = [message];
    }

    private sealed class NormalizedProduct
    {
        public string Slug { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string? TituloEditorial { get; set; }
        public string? Resumen { get; set; }
        public string? Historia { get; set; }
        public string? NotasCata { get; set; }
        public int? AlturaMsnm { get; set; }
        public string? VariedadTexto { get; set; }
        public ProcesoPublicoCafe Proceso { get; set; }
        public string? Cosecha { get; set; }
        public string? Tueste { get; set; }
        public string? Finca { get; set; }
        public string? Region { get; set; }
        public string? ProductorPublico { get; set; }
        public int? LoteCafeId { get; set; }
        public EstadoContenidoPublico Estado { get; set; }
        public bool Destacado { get; set; }
        public int Orden { get; set; }
        public string? SeoTitle { get; set; }
        public string? SeoDescription { get; set; }
        public List<NormalizedVariant> Variantes { get; set; } = [];
    }

    private sealed class NormalizedVariant
    {
        public int? ProductoPublicoVarianteId { get; set; }
        public int PresentacionGramos { get; set; }
        public MoliendaPublica Molienda { get; set; }
        public decimal Precio { get; set; }
        public string SKU { get; set; } = string.Empty;
        public bool Activo { get; set; }
        public int StockPublico { get; set; }
    }
}
