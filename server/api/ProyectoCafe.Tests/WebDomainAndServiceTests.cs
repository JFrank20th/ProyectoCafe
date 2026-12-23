using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.Web.Abstractions;
using ProyectoCafe.Application.Web.Dtos;
using ProyectoCafe.Application.Web.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Entities.Web;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class WebDomainAndServiceTests
{
    [Fact]
    public async Task CreateProduct_PublishedWithoutActiveVariant_ReturnsValidation()
    {
        await using var host = new WebTestHost();
        var result = await host.Catalog.CreateProductAsync(new UpsertProductRequest
        {
            Slug = "cafe-borrador",
            Nombre = "Café",
            Estado = EstadoContenidoPublico.Publicado,
            Variantes =
            [
                new UpsertProductVariantRequest
                {
                    PresentacionGramos = 250,
                    Molienda = MoliendaPublica.GranoEntero,
                    Precio = 40000m,
                    SKU = "SKU-1",
                    Activo = false,
                    StockPublico = 5,
                },
            ],
        }, CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
    }

    [Fact]
    public async Task CreateProduct_Published_InvalidatesProductsCache_AndAppearsInPublicCatalog()
    {
        await using var host = new WebTestHost();

        var created = await host.Catalog.CreateProductAsync(BuildProductRequest("cafe-huila", 48000m, 6), CancellationToken.None);

        Assert.True(created.IsSuccess);
        Assert.Contains(WebCacheTags.Products, host.Cache.Tags);

        var list = await host.Catalog.GetPublicProductsAsync(new PublicProductFilter(), CancellationToken.None);
        var product = Assert.Single(list.Items);
        Assert.Equal("cafe-huila", product.Slug);
        Assert.Equal(48000m, product.PrecioDesde);
        Assert.DoesNotContain("LoteCafeId", JsonSerializer.Serialize(product), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateProduct_DuplicateSlug_ReturnsValidation()
    {
        await using var host = new WebTestHost();
        await host.SeedPublishedProductAsync("cafe-origen");

        var result = await host.Catalog.CreateProductAsync(
            BuildProductRequest("cafe-origen", 48000m, 6),
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.Contains("Slug", result.Errors.Keys);
    }

    [Fact]
    public async Task ArchiveProduct_DeletesProductAndOgMedia_AndInvalidatesCache()
    {
        await using var host = new WebTestHost();
        var product = await host.SeedPublishedProductAsync("cafe-media");
        host.Storage.Blobs["products/cafe-media/hash-480.webp"] = [1];
        host.Storage.Blobs["og/cafe-media.jpg"] = [2];
        host.Db.RecursosMultimedia.AddRange(
            new RecursoMultimedia
            {
                BlobName = "products/cafe-media/hash-480.webp",
                Url = "https://storage.test/web-media/products/cafe-media/hash-480.webp",
                Mime = "image/webp",
                CreadoEn = host.Clock.UtcNow.UtcDateTime,
            },
            new RecursoMultimedia
            {
                BlobName = "og/cafe-media.jpg",
                Url = "https://storage.test/web-media/og/cafe-media.jpg",
                Mime = "image/jpeg",
                CreadoEn = host.Clock.UtcNow.UtcDateTime,
            });
        await host.Db.SaveChangesAsync();

        var result = await host.Catalog.ChangeProductStateAsync(
            product.ProductoPublicoId,
            EstadoContenidoPublico.Archivado,
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Contains("products/cafe-media/", host.Storage.DeletedPrefixes);
        Assert.Empty(host.Storage.Blobs);
        Assert.Equal(0, await host.Db.RecursosMultimedia.CountAsync());
        Assert.Contains(WebCacheTags.Products, host.Cache.Tags);

        var publicDetail = await host.Catalog.GetPublicProductBySlugAsync("cafe-media", CancellationToken.None);
        Assert.Equal(OperationStatus.NotFound, publicDetail.Status);
    }

    [Fact]
    public async Task Story_InvalidBlocks_FailValidation_AndFutureStoriesAreHidden()
    {
        await using var host = new WebTestHost();

        using var invalidDoc = JsonDocument.Parse("""[{"tipo":"script","texto":"x"}]""");
        var invalid = await host.Stories.CreateStoryAsync(new UpsertStoryRequest
        {
            Slug = "historia-invalida",
            Titulo = "Historia",
            Contenido = invalidDoc.RootElement.Clone(),
            Estado = EstadoContenidoPublico.Publicado,
        }, CancellationToken.None);
        Assert.Equal(OperationStatus.ValidationFailed, invalid.Status);

        await host.SeedPublishedStoryAsync("futura", host.Clock.UtcNow.UtcDateTime.AddDays(5));
        await host.SeedPublishedStoryAsync("visible", host.Clock.UtcNow.UtcDateTime.AddDays(-1));

        var list = await host.Stories.GetPublicStoriesAsync(new PublicStoryFilter(), CancellationToken.None);
        var story = Assert.Single(list.Items);
        Assert.Equal("visible", story.Slug);

        var hidden = await host.Stories.GetPublicStoryBySlugAsync("futura", CancellationToken.None);
        Assert.Equal(OperationStatus.NotFound, hidden.Status);
    }

    [Fact]
    public async Task CreateStory_Published_InvalidatesStoriesCache()
    {
        await using var host = new WebTestHost();
        using var doc = JsonDocument.Parse("""[{"tipo":"parrafo","texto":"Hola"}]""");

        var result = await host.Stories.CreateStoryAsync(new UpsertStoryRequest
        {
            Slug = "nueva-historia",
            Titulo = "Nueva historia",
            Extracto = "Resumen",
            Contenido = doc.RootElement.Clone(),
            Tags = ["origen", "Origen", "cata"],
            Estado = EstadoContenidoPublico.Publicado,
        }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Contains(WebCacheTags.Stories, host.Cache.Tags);
        var stored = await host.Db.ArticulosHistoria.SingleAsync();
        Assert.Equal("""["origen","cata"]""", stored.Tags);
        Assert.NotNull(stored.PublicadoEn);
    }

    [Fact]
    public async Task UpdateSiteSettings_InvalidatesSiteTag_AndPublicSiteReflectsValues()
    {
        await using var host = new WebTestHost();

        var update = await host.Catalog.UpdateSiteSettingsAsync(new UpsertSiteSettingsRequest
        {
            TarifaEnvio = 15000m,
            UmbralEnvioGratis = 120000m,
            HabilitarRecogida = true,
            WhatsApp = "3001234567",
            ContactoEmail = "hola@example.com",
        }, CancellationToken.None);

        Assert.True(update.IsSuccess);
        Assert.Contains(WebCacheTags.Site, host.Cache.Tags);
        var site = await host.Catalog.GetPublicSiteAsync(CancellationToken.None);
        Assert.Equal(15000m, site.TarifaEnvio);
        Assert.Equal(120000m, site.UmbralEnvioGratis);
        Assert.Equal("3001234567", site.WhatsApp);
    }

    [Fact]
    public async Task CreateOrder_RecalculatesTotalsFromServerPrice_AndDecrementsStock()
    {
        await using var host = new WebTestHost();
        var product = await host.SeedPublishedProductAsync("cafe-origen", 42000m, 10);

        var result = await host.Orders.CreateOrderAsync(
            WebTestHost.BuildOrderRequest(cantidad: 2),
            "idem-totals-1",
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        var order = result.Value!;
        Assert.Equal(84000m, order.Subtotal);
        Assert.Equal(12000m, order.Envio);
        Assert.Equal(96000m, order.Total);
        Assert.Equal("COP", order.Moneda);
        Assert.False(string.IsNullOrWhiteSpace(order.TokenConsulta));
        Assert.Equal(8, (await host.Db.ProductosPublicoVariantes.SingleAsync()).StockPublico);

        var stored = await host.Db.PedidosPublicos.AsNoTracking().SingleAsync();
        Assert.NotEqual(order.TokenConsulta, stored.TokenConsultaHash);
        Assert.Equal(64, stored.TokenConsultaHash.Length);
        Assert.Equal("idem-totals-1", stored.IdempotencyKey);
        Assert.Equal(order.CodigoPublico, stored.CodigoPublico);
        Assert.Single(await host.Db.PedidosPublicosItems.ToListAsync());
        Assert.Equal("María Clienta", stored.ClienteNombre);
        Assert.True(stored.AceptaHabeasData);
        Assert.Equal(product.ProductoPublicoId, (await host.Db.ProductosPublicos.SingleAsync()).ProductoPublicoId);
    }

    [Fact]
    public async Task CreateOrder_AppliesFreeShippingThreshold_AndPickupHasNoShipping()
    {
        await using var host = new WebTestHost();
        await host.SeedPublishedProductAsync("cafe-origen", 50000m, 10);
        await host.Catalog.UpdateSiteSettingsAsync(new UpsertSiteSettingsRequest
        {
            TarifaEnvio = 10000m,
            UmbralEnvioGratis = 90000m,
            HabilitarRecogida = true,
        }, CancellationToken.None);

        var freeShipping = await host.Orders.CreateOrderAsync(
            WebTestHost.BuildOrderRequest(cantidad: 2),
            "idem-free-shipping",
            CancellationToken.None);
        Assert.True(freeShipping.IsSuccess);
        Assert.Equal(100000m, freeShipping.Value!.Subtotal);
        Assert.Equal(0m, freeShipping.Value.Envio);
        Assert.Equal(100000m, freeShipping.Value.Total);

        var pickup = await host.Orders.CreateOrderAsync(
            WebTestHost.BuildOrderRequest(cantidad: 1, envio: false),
            "idem-pickup",
            CancellationToken.None);
        Assert.True(pickup.IsSuccess);
        Assert.Equal(50000m, pickup.Value!.Subtotal);
        Assert.Equal(0m, pickup.Value.Envio);
        Assert.Equal(50000m, pickup.Value.Total);
    }

    [Fact]
    public async Task CreateOrder_IdempotencyReplay_DoesNotCreateSecondOrderOrDecStockAgain()
    {
        await using var host = new WebTestHost();
        await host.SeedPublishedProductAsync("cafe-origen", 42000m, 10);

        var first = await host.Orders.CreateOrderAsync(
            WebTestHost.BuildOrderRequest(cantidad: 3),
            "idem-replay-1",
            CancellationToken.None);
        var second = await host.Orders.CreateOrderAsync(
            WebTestHost.BuildOrderRequest(cantidad: 3),
            "idem-replay-1",
            CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.False(first.Value!.EsReintentoIdempotente);
        Assert.NotNull(first.Value.TokenConsulta);
        Assert.True(second.Value!.EsReintentoIdempotente);
        Assert.Null(second.Value.TokenConsulta);
        Assert.Equal(first.Value.CodigoPublico, second.Value.CodigoPublico);
        Assert.Equal(1, await host.Db.PedidosPublicos.CountAsync());
        Assert.Equal(7, (await host.Db.ProductosPublicoVariantes.SingleAsync()).StockPublico);
    }

    [Fact]
    public async Task CreateOrder_InsufficientStock_ReturnsConflictAndDoesNotCreateOrder()
    {
        await using var host = new WebTestHost();
        await host.SeedPublishedProductAsync("cafe-origen", 42000m, 2);

        var result = await host.Orders.CreateOrderAsync(
            WebTestHost.BuildOrderRequest(cantidad: 3),
            "idem-overstock",
            CancellationToken.None);

        Assert.Equal(OperationStatus.Conflict, result.Status);
        Assert.Equal(0, await host.Db.PedidosPublicos.CountAsync());
        Assert.Equal(2, (await host.Db.ProductosPublicoVariantes.SingleAsync()).StockPublico);
    }

    [Fact]
    public async Task CreateOrder_HoneypotOrMissingKeyOrMissingHabeasData_IsRejected()
    {
        await using var host = new WebTestHost();
        await host.SeedPublishedProductAsync("cafe-origen", 42000m, 10);

        var request = WebTestHost.BuildOrderRequest();
        request.Honeypot = "bot-value";
        var honeypot = await host.Orders.CreateOrderAsync(request, "idem-honeypot", CancellationToken.None);
        Assert.Equal(OperationStatus.ValidationFailed, honeypot.Status);

        var missingKey = await host.Orders.CreateOrderAsync(WebTestHost.BuildOrderRequest(), null, CancellationToken.None);
        Assert.Equal(OperationStatus.ValidationFailed, missingKey.Status);

        var noHabeas = WebTestHost.BuildOrderRequest();
        noHabeas.AceptaHabeasData = false;
        var habeas = await host.Orders.CreateOrderAsync(noHabeas, "idem-habeas", CancellationToken.None);
        Assert.Equal(OperationStatus.ValidationFailed, habeas.Status);
        Assert.Equal(0, await host.Db.PedidosPublicos.CountAsync());
    }

    [Fact]
    public async Task GetOrderStatus_RequiresValidNonExpiredToken_AndReturnsNoPii()
    {
        await using var host = new WebTestHost();
        await host.SeedPublishedProductAsync("cafe-origen", 42000m, 10);
        var created = await host.Orders.CreateOrderAsync(
            WebTestHost.BuildOrderRequest(),
            "idem-token-1",
            CancellationToken.None);
        var order = created.Value!;

        var valid = await host.Orders.GetOrderStatusAsync(
            order.CodigoPublico,
            order.TokenConsulta!,
            CancellationToken.None);
        Assert.True(valid.IsSuccess);
        var payload = JsonSerializer.Serialize(valid.Value);
        Assert.DoesNotContain("maria@example.com", payload, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("3001234567", payload, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(order.TokenConsulta!, payload, StringComparison.Ordinal);

        var wrong = await host.Orders.GetOrderStatusAsync(
            order.CodigoPublico,
            "token-incorrecto",
            CancellationToken.None);
        Assert.Equal(OperationStatus.NotFound, wrong.Status);

        var unknownCode = await host.Orders.GetOrderStatusAsync(
            "GRT-NOEXISTE",
            order.TokenConsulta!,
            CancellationToken.None);
        Assert.Equal(OperationStatus.NotFound, unknownCode.Status);

        host.Clock.UtcNow = host.Clock.UtcNow.AddHours(721);
        var expired = await host.Orders.GetOrderStatusAsync(
            order.CodigoPublico,
            order.TokenConsulta!,
            CancellationToken.None);
        Assert.Equal(OperationStatus.NotFound, expired.Status);
    }

    [Fact]
    public async Task CancelOrder_ReleasesStockOnce_AndRecordsEvent()
    {
        await using var host = new WebTestHost();
        await host.SeedPublishedProductAsync("cafe-origen", 42000m, 10);
        var created = await host.Orders.CreateOrderAsync(
            WebTestHost.BuildOrderRequest(cantidad: 4),
            "idem-cancel-1",
            CancellationToken.None);
        var orderId = created.Value!.PedidoPublicoId;
        Assert.Equal(6, (await host.Db.ProductosPublicoVariantes.SingleAsync()).StockPublico);

        var cancel = await host.Orders.ChangeOrderStateAsync(
            orderId,
            EstadoPedidoPublico.Cancelado,
            "Cliente solicitó cancelar",
            usuarioId: 7,
            CancellationToken.None);

        Assert.True(cancel.IsSuccess);
        Assert.Equal(10, (await host.Db.ProductosPublicoVariantes.SingleAsync()).StockPublico);
        var order = await host.Db.PedidosPublicos.Include(p => p.Eventos).SingleAsync();
        Assert.Equal(EstadoPedidoPublico.Cancelado, order.Estado);
        Assert.Contains(order.Eventos, e =>
            e.TipoEvento == TipoEventoPedidoPublico.CambioEstado &&
            e.EstadoAnterior == EstadoPedidoPublico.Nuevo &&
            e.EstadoNuevo == EstadoPedidoPublico.Cancelado &&
            e.UsuarioId == 7);

        var cancelAgain = await host.Orders.ChangeOrderStateAsync(
            orderId,
            EstadoPedidoPublico.Cancelado,
            null,
            null,
            CancellationToken.None);
        Assert.Equal(OperationStatus.Conflict, cancelAgain.Status);
        Assert.Equal(10, (await host.Db.ProductosPublicoVariantes.SingleAsync()).StockPublico);
    }

    [Fact]
    public async Task OrderAdminFlow_TransitionsPaymentsNotesAndConversion()
    {
        await using var host = new WebTestHost();
        await host.SeedPublishedProductAsync("cafe-origen", 42000m, 10);
        var created = await host.Orders.CreateOrderAsync(
            WebTestHost.BuildOrderRequest(),
            "idem-admin-flow",
            CancellationToken.None);
        var orderId = created.Value!.PedidoPublicoId;

        var invalidBack = await host.Orders.ChangeOrderStateAsync(
            orderId,
            EstadoPedidoPublico.Entregado,
            null,
            null,
            CancellationToken.None);
        Assert.True(invalidBack.IsSuccess);
        var back = await host.Orders.ChangeOrderStateAsync(
            orderId,
            EstadoPedidoPublico.Nuevo,
            null,
            null,
            CancellationToken.None);
        Assert.Equal(OperationStatus.Conflict, back.Status);

        var pay = await host.Orders.MarkPaymentAsync(
            orderId,
            EstadoPagoPedidoPublico.Pagado,
            "Transferencia verificada",
            3,
            CancellationToken.None);
        Assert.True(pay.IsSuccess);
        var payAgain = await host.Orders.MarkPaymentAsync(
            orderId,
            EstadoPagoPedidoPublico.Pagado,
            null,
            null,
            CancellationToken.None);
        Assert.Equal(OperationStatus.Conflict, payAgain.Status);

        var note = await host.Orders.AddInternalNoteAsync(orderId, "Nota interna", 3, CancellationToken.None);
        Assert.True(note.IsSuccess);

        var venta = new Venta
        {
            NumeroVenta = 99001,
            FechaVenta = host.Clock.UtcNow.UtcDateTime,
            Estado = EstadoVenta.Registrada,
            EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
            Total = created.Value.Total,
            CreadoEn = host.Clock.UtcNow.UtcDateTime,
        };
        host.Db.Ventas.Add(venta);
        await host.Db.SaveChangesAsync();

        var convert = await host.Orders.ConvertToSaleAsync(orderId, venta.VentaId, 3, CancellationToken.None);
        Assert.True(convert.IsSuccess);
        var stored = await host.Db.PedidosPublicos.Include(p => p.Eventos).SingleAsync();
        Assert.Equal(venta.VentaId, stored.VentaId);
        Assert.Contains(stored.Eventos, e => e.TipoEvento == TipoEventoPedidoPublico.ConversionVenta);

        var convertAgain = await host.Orders.ConvertToSaleAsync(orderId, venta.VentaId, 3, CancellationToken.None);
        Assert.Equal(OperationStatus.Conflict, convertAgain.Status);

        var detail = await host.Orders.GetAdminOrderAsync(orderId, CancellationToken.None);
        Assert.True(detail.IsSuccess);
        Assert.Equal(venta.VentaId, detail.Value!.VentaId);
        Assert.NotEmpty(detail.Value.Eventos);
        Assert.Contains(detail.Value.Items, i => i.NombreProducto == "Café de origen");
    }

    [Fact]
    public async Task MediaService_UploadAndDelete_StoresOnlyOptimizedVariants()
    {
        await using var host = new WebTestHost();
        var upload = await host.Media.UploadAsync(
            new byte[] { 1, 2, 3, 4, 5 },
            new MediaUploadMetadata
            {
                Contexto = "products",
                Slug = "cafe-origen",
                Alt = "Taza de café",
                Credito = "Foto Grieta",
                PuntoFocal = "50% 40%",
                GenerarOg = true,
            },
            CancellationToken.None);

        Assert.True(upload.IsSuccess);
        var result = upload.Value!;
        Assert.Equal(16, result.Hash.Length);
        Assert.Equal(8, result.Variantes.Count);
        Assert.NotNull(result.Og);
        Assert.Equal(9, host.Storage.Blobs.Count);
        Assert.DoesNotContain(host.Storage.Blobs.Keys, k => k.StartsWith("original", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(host.Storage.Blobs.Keys, k => k == $"products/cafe-origen/{result.Hash}-480.webp");
        Assert.Contains(host.Storage.Blobs.Keys, k => k == $"products/cafe-origen/{result.Hash}-2400.avif");
        Assert.Contains("og/cafe-origen.jpg", host.Storage.Blobs.Keys);
        Assert.Equal(9, await host.Db.RecursosMultimedia.CountAsync());
        Assert.All(result.Variantes, v =>
        {
            Assert.StartsWith("https://storage.test/web-media/products/cafe-origen/", v.Url);
            Assert.False(string.IsNullOrWhiteSpace(v.BlurHash));
        });

        await host.Media.DeleteProductMediaAsync("cafe-origen", CancellationToken.None);
        Assert.Empty(host.Storage.Blobs);
        Assert.Equal(0, await host.Db.RecursosMultimedia.CountAsync());
    }

    [Fact]
    public async Task MediaService_RejectsInvalidRequests_AndProcessorErrors()
    {
        await using var host = new WebTestHost();

        var badContext = await host.Media.UploadAsync(
            new byte[] { 1 },
            new MediaUploadMetadata { Contexto = "otros", Slug = "cafe" },
            CancellationToken.None);
        Assert.Equal(OperationStatus.ValidationFailed, badContext.Status);

        var badSlug = await host.Media.UploadAsync(
            new byte[] { 1 },
            new MediaUploadMetadata { Contexto = "products", Slug = "Café con espacios" },
            CancellationToken.None);
        Assert.Equal(OperationStatus.ValidationFailed, badSlug.Status);

        var tooLargeHost = new WebTestHost(storageOptions: new MediaStorageOptions
        {
            BlobServiceUri = "https://storage.test",
            ContainerName = "web-media",
            MaxUploadBytes = 4,
        });
        await using (tooLargeHost)
        {
            var tooLarge = await tooLargeHost.Media.UploadAsync(
                new byte[] { 1, 2, 3, 4, 5 },
                new MediaUploadMetadata { Contexto = "products", Slug = "cafe" },
                CancellationToken.None);
            Assert.Equal(OperationStatus.ValidationFailed, tooLarge.Status);
        }

        await using var failingHost = new WebTestHost(imageProcessor: new WebTestHost.FakeImageProcessor { ShouldFail = true });
        var processorError = await failingHost.Media.UploadAsync(
            new byte[] { 1, 2 },
            new MediaUploadMetadata { Contexto = "stories", Slug = "historia" },
            CancellationToken.None);
        Assert.Equal(OperationStatus.ValidationFailed, processorError.Status);
        Assert.Contains("Archivo", processorError.Errors.Keys);
    }

    private static UpsertProductRequest BuildProductRequest(string slug, decimal price, int stock) =>
        new()
        {
            Slug = slug,
            Nombre = "Café de origen",
            TituloEditorial = "Microlote",
            Resumen = "Resumen",
            NotasCata = "Jazmín",
            AlturaMsnm = 1750,
            VariedadTexto = "Castillo",
            Proceso = ProcesoPublicoCafe.Lavado,
            Cosecha = "2026",
            Tueste = "Medio",
            Finca = "La Esperanza",
            Region = "Huila",
            ProductorPublico = "Familia",
            Estado = EstadoContenidoPublico.Publicado,
            Destacado = true,
            Orden = 1,
            Variantes =
            [
                new UpsertProductVariantRequest
                {
                    PresentacionGramos = 250,
                    Molienda = MoliendaPublica.GranoEntero,
                    Precio = price,
                    SKU = $"{slug}-250-grano",
                    Activo = true,
                    StockPublico = stock,
                },
            ],
        };
}
