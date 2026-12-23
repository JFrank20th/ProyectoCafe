using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ImageMagick;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.Web.Abstractions;
using ProyectoCafe.Domain.Entities.Web;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class WebEndpointSecurityTests
{
    private static readonly (string Modulo, string Accion)[] WebAdminPermissions =
    [
        (Permissions.Modulos.WebProductos, Permissions.Actions.Ver),
        (Permissions.Modulos.WebProductos, Permissions.Actions.Crear),
        (Permissions.Modulos.WebProductos, Permissions.Actions.Editar),
        (Permissions.Modulos.WebProductos, Permissions.Actions.Eliminar),
        (Permissions.Modulos.WebHistorias, Permissions.Actions.Ver),
        (Permissions.Modulos.WebHistorias, Permissions.Actions.Crear),
        (Permissions.Modulos.WebHistorias, Permissions.Actions.Editar),
        (Permissions.Modulos.WebHistorias, Permissions.Actions.Eliminar),
        (Permissions.Modulos.WebPedidos, Permissions.Actions.Ver),
        (Permissions.Modulos.WebPedidos, Permissions.Actions.Editar),
        (Permissions.Modulos.WebMedios, Permissions.Actions.Ver),
        (Permissions.Modulos.WebMedios, Permissions.Actions.Crear),
        (Permissions.Modulos.WebMedios, Permissions.Actions.Eliminar),
        (Permissions.Modulos.WebAjustes, Permissions.Actions.Ver),
        (Permissions.Modulos.WebAjustes, Permissions.Actions.Editar),
    ];

    [Fact]
    public async Task PublicEndpoints_AreAnonymous_AndAdminEndpointsRequirePermissions()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var anonymous = factory.CreateClient();

        var site = await anonymous.GetAsync("/api/public/v1/site");
        Assert.Equal(HttpStatusCode.OK, site.StatusCode);
        var products = await anonymous.GetAsync("/api/public/v1/products");
        Assert.Equal(HttpStatusCode.OK, products.StatusCode);
        var unauthAdmin = await anonymous.GetAsync("/api/v1/web/products");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthAdmin.StatusCode);

        await factory.SeedUserWithPermissionsAsync(
            "solo-ver@test.local",
            (Permissions.Modulos.WebProductos, Permissions.Actions.Ver));
        using var viewer = await factory.CreateAuthenticatedClientAsync("solo-ver@test.local");
        var allowed = await viewer.GetAsync("/api/v1/web/products");
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        var forbidden = await viewer.PostAsJsonAsync("/api/v1/web/products", BuildProductJson("sin-permiso", 40000m, 2));
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }

    [Fact]
    public async Task AdminOrders_RejectPcWebOriginInCors_AndAllowPortalOrigin()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = factory.CreateClient();

        using var pcWeb = BuildPreflight("https://pc-web.orangemushroom-7496c01d.centralus.azurecontainerapps.io");
        using var pcWebResponse = await client.SendAsync(pcWeb);
        Assert.False(pcWebResponse.Headers.Contains("Access-Control-Allow-Origin"));

        using var portal = BuildPreflight("http://localhost:3010");
        using var portalResponse = await client.SendAsync(portal);
        Assert.Equal(HttpStatusCode.NoContent, portalResponse.StatusCode);
        Assert.Equal("http://localhost:3010", portalResponse.Headers.GetValues("Access-Control-Allow-Origin").Single());

        using var simple = new HttpRequestMessage(HttpMethod.Get, "/api/v1/web/products");
        simple.Headers.TryAddWithoutValidation("Origin", "https://pc-web.example");
        using var simpleResponse = await client.SendAsync(simple);
        Assert.False(simpleResponse.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task ProductsCaching_IsInvalidatedByAdminMutation_AndPublicEndpointsFilterPublished()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var admin = await CreateWebAdminAsync(factory, "catalog-admin@test.local");
        using var publicClient = factory.CreateClient();

        var create = await admin.PostAsJsonAsync("/api/v1/web/products", BuildProductJson("cafe-cache", 40000m, 5));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var productId = (await create.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("productoPublicoId").GetInt32();

        var first = await publicClient.GetAsync("/api/public/v1/products/cafe-cache");
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var firstJson = await first.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(40000m, firstJson.GetProperty("variantes")[0].GetProperty("precio").GetDecimal());

        // Cambio directo en BD (sin pasar por el servicio): la respuesta cacheada debe prevalecer.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var variant = await db.ProductosPublicoVariantes.SingleAsync();
            variant.Precio = 41000m;
            await db.SaveChangesAsync();
        }

        var cached = await publicClient.GetAsync("/api/public/v1/products/cafe-cache");
        Assert.Equal(HttpStatusCode.OK, cached.StatusCode);
        var cachedJson = await cached.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(40000m, cachedJson.GetProperty("variantes")[0].GetProperty("precio").GetDecimal());

        var update = await admin.PutAsJsonAsync(
            $"/api/v1/web/products/{productId}",
            BuildProductJson("cafe-cache", 42000m, 5));
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var refreshed = await publicClient.GetAsync("/api/public/v1/products/cafe-cache");
        var refreshedJson = await refreshed.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(42000m, refreshedJson.GetProperty("variantes")[0].GetProperty("precio").GetDecimal());

        var archive = await admin.PostAsJsonAsync(
            $"/api/v1/web/products/{productId}/estado",
            new { estado = "Archivado" });
        Assert.Equal(HttpStatusCode.NoContent, archive.StatusCode);

        var hidden = await publicClient.GetAsync("/api/public/v1/products/cafe-cache");
        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
    }

    [Fact]
    public async Task OrderFlow_RecalculatesTotals_IsIdempotent_ProtectsToken_AndDoesNotLogPii()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var admin = await CreateWebAdminAsync(factory, "orders-admin@test.local");
        using var publicClient = factory.CreateClient();

        var createProduct = await admin.PostAsJsonAsync("/api/v1/web/products", BuildProductJson("cafe-pedido", 42000m, 5));
        createProduct.EnsureSuccessStatusCode();

        var settings = await admin.PutAsJsonAsync("/api/v1/web/settings", new
        {
            tarifaEnvio = 12000m,
            umbralEnvioGratis = 150000m,
            habilitarRecogida = true,
            whatsApp = "3000000000",
        });
        settings.EnsureSuccessStatusCode();

        // El payload trae precios manipulados: el servidor debe ignorarlos.
        var orderPayload = new
        {
            clienteNombre = "María Clienta",
            clienteEmail = "maria@example.com",
            clienteTelefono = "3001234567",
            metodoEntrega = "Envio",
            direccionEntrega = "Calle 1 # 2-3",
            ciudad = "Neiva",
            departamento = "Huila",
            metodoPago = "Contraentrega",
            aceptaHabeasData = true,
            items = new[]
            {
                new
                {
                    productoSlug = "cafe-pedido",
                    presentacionGramos = 250,
                    molienda = "GranoEntero",
                    cantidad = 2,
                    precioUnitario = 1m,
                    precio = 1m,
                    subtotal = 2m,
                },
            },
        };

        using var orderRequest = new HttpRequestMessage(HttpMethod.Post, "/api/public/v1/orders")
        {
            Content = JsonContent.Create(orderPayload),
        };
        orderRequest.Headers.TryAddWithoutValidation("Idempotency-Key", "http-order-idem-1");
        using var orderResponse = await publicClient.SendAsync(orderRequest);
        Assert.Equal(HttpStatusCode.Created, orderResponse.StatusCode);
        Assert.Contains("no-store", orderResponse.Headers.CacheControl!.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal("no-referrer", orderResponse.Headers.GetValues("Referrer-Policy").Single());

        var orderJson = await orderResponse.Content.ReadFromJsonAsync<JsonElement>();
        var code = orderJson.GetProperty("codigoPublico").GetString()!;
        var token = orderJson.GetProperty("tokenConsulta").GetString()!;
        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.Equal(84000m, orderJson.GetProperty("subtotal").GetDecimal());
        Assert.Equal(12000m, orderJson.GetProperty("envio").GetDecimal());
        Assert.Equal(96000m, orderJson.GetProperty("total").GetDecimal());
        Assert.False(orderJson.GetProperty("esReintentoIdempotente").GetBoolean());

        using var replayRequest = new HttpRequestMessage(HttpMethod.Post, "/api/public/v1/orders")
        {
            Content = JsonContent.Create(orderPayload),
        };
        replayRequest.Headers.TryAddWithoutValidation("Idempotency-Key", "http-order-idem-1");
        using var replayResponse = await publicClient.SendAsync(replayRequest);
        Assert.Equal(HttpStatusCode.OK, replayResponse.StatusCode);
        var replayJson = await replayResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(code, replayJson.GetProperty("codigoPublico").GetString());
        Assert.Equal(JsonValueKind.Null, replayJson.GetProperty("tokenConsulta").ValueKind);
        Assert.True(replayJson.GetProperty("esReintentoIdempotente").GetBoolean());

        using var statusRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/public/v1/orders/{code}");
        statusRequest.Headers.TryAddWithoutValidation("X-Order-Token", token);
        using var statusResponse = await publicClient.SendAsync(statusRequest);
        Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);
        Assert.Contains("no-store", statusResponse.Headers.CacheControl!.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal("no-referrer", statusResponse.Headers.GetValues("Referrer-Policy").Single());
        var statusBody = await statusResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain("maria@example.com", statusBody, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("3001234567", statusBody, StringComparison.Ordinal);
        Assert.DoesNotContain(token, statusBody, StringComparison.Ordinal);

        using var wrongTokenRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/public/v1/orders/{code}");
        wrongTokenRequest.Headers.TryAddWithoutValidation("X-Order-Token", "token-incorrecto");
        using var wrongTokenResponse = await publicClient.SendAsync(wrongTokenRequest);
        Assert.Equal(HttpStatusCode.NotFound, wrongTokenResponse.StatusCode);

        using var missingTokenResponse = await publicClient.GetAsync($"/api/public/v1/orders/{code}");
        Assert.Equal(HttpStatusCode.NotFound, missingTokenResponse.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var stored = await db.PedidosPublicos.SingleAsync();
            Assert.Equal(1, await db.PedidosPublicos.CountAsync());
            Assert.Equal(3, (await db.ProductosPublicoVariantes.SingleAsync()).StockPublico);
            stored.TokenConsultaExpiraEn = DateTime.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        }

        using var expiredRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/public/v1/orders/{code}");
        expiredRequest.Headers.TryAddWithoutValidation("X-Order-Token", token);
        using var expiredResponse = await publicClient.SendAsync(expiredRequest);
        Assert.Equal(HttpStatusCode.NotFound, expiredResponse.StatusCode);

        var adminList = await admin.GetAsync("/api/v1/web/orders");
        Assert.Equal(HttpStatusCode.OK, adminList.StatusCode);
        var adminListJson = await adminList.Content.ReadFromJsonAsync<JsonElement>();
        var orderId = adminListJson.GetProperty("items")[0].GetProperty("pedidoPublicoId").GetInt32();

        var cancel = await admin.PostAsJsonAsync(
            $"/api/v1/web/orders/{orderId}/estado",
            new { estado = "Cancelado", nota = "Cancelado por prueba" });
        Assert.Equal(HttpStatusCode.NoContent, cancel.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            Assert.Equal(5, (await db.ProductosPublicoVariantes.SingleAsync()).StockPublico);
        }

        var logText = string.Join("\n", factory.Logs.Entries.Select(e => e.Message));
        Assert.DoesNotContain("maria@example.com", logText, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("3001234567", logText, StringComparison.Ordinal);
        Assert.DoesNotContain(token, logText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OrderHoneypot_AndOversizedBody_AreRejected()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var admin = await CreateWebAdminAsync(factory, "spam-admin@test.local");
        using var publicClient = factory.CreateClient();
        (await admin.PostAsJsonAsync("/api/v1/web/products", BuildProductJson("cafe-spam", 30000m, 5)))
            .EnsureSuccessStatusCode();

        var payload = new
        {
            clienteNombre = "Bot",
            clienteEmail = "bot@example.com",
            clienteTelefono = "3001112222",
            metodoEntrega = "Recogida",
            metodoPago = "Contraentrega",
            aceptaHabeasData = true,
            honeypot = "soy-un-bot",
            items = new[]
            {
                new { productoSlug = "cafe-spam", presentacionGramos = 250, molienda = "GranoEntero", cantidad = 1 },
            },
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/public/v1/orders")
        {
            Content = JsonContent.Create(payload),
        };
        request.Headers.TryAddWithoutValidation("Idempotency-Key", "spam-1");
        using var response = await publicClient.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        Assert.Equal(0, await db.PedidosPublicos.CountAsync());

        var large = new string('x', 70 * 1024);
        using var hugeRequest = new HttpRequestMessage(HttpMethod.Post, "/api/public/v1/orders")
        {
            Content = new StringContent($"{{\"clienteNombre\":\"{large}\"}}", Encoding.UTF8, "application/json"),
        };
        hugeRequest.Headers.TryAddWithoutValidation("Idempotency-Key", "huge-1");
        using var hugeResponse = await publicClient.SendAsync(hugeRequest);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, hugeResponse.StatusCode);
    }

    [Fact]
    public async Task RateLimiting_AppliesToOrdersAndReads_WithRetryAfter()
    {
        await using var factory = new ProyectoCafeApiFactory(new Dictionary<string, string?>
        {
            ["Web:RateLimit:Enabled"] = "true",
            ["Web:RateLimit:PublicOrdersMinutePermitLimit"] = "2",
            ["Web:RateLimit:PublicOrdersHourPermitLimit"] = "10",
            ["Web:RateLimit:PublicReadPermitLimit"] = "1",
            ["Web:RateLimit:PublicReadWindowSeconds"] = "60",
        });
        using var client = factory.CreateClient();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            db.ProductosPublicos.Add(new ProductoPublico
            {
                Slug = "cafe-rate",
                Nombre = "Café rate",
                Proceso = ProcesoPublicoCafe.Lavado,
                Estado = EstadoContenidoPublico.Publicado,
                CreadoEn = DateTime.UtcNow,
                Variantes =
                {
                    new ProductoPublicoVariante
                    {
                        PresentacionGramos = 250,
                        Molienda = MoliendaPublica.GranoEntero,
                        Precio = 30000m,
                        SKU = "RATE-250",
                        Activo = true,
                        StockPublico = 20,
                        CreadoEn = DateTime.UtcNow,
                    },
                },
            });
            await db.SaveChangesAsync();
        }

        var firstRead = await client.GetAsync("/api/public/v1/site");
        Assert.Equal(HttpStatusCode.OK, firstRead.StatusCode);
        var limitedRead = await client.GetAsync("/api/public/v1/site");
        Assert.Equal(HttpStatusCode.TooManyRequests, limitedRead.StatusCode);
        Assert.True(limitedRead.Headers.Contains("Retry-After"));

        for (var i = 0; i < 2; i++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/public/v1/orders")
            {
                Content = JsonContent.Create(new
                {
                    clienteNombre = "Cliente rate",
                    clienteEmail = "rate@example.com",
                    clienteTelefono = "3009998888",
                    metodoEntrega = "Recogida",
                    metodoPago = "Contraentrega",
                    aceptaHabeasData = true,
                    items = new[]
                    {
                        new { productoSlug = "cafe-rate", presentacionGramos = 250, molienda = "GranoEntero", cantidad = 1 },
                    },
                }),
            };
            request.Headers.TryAddWithoutValidation("Idempotency-Key", $"rate-{i}");
            using var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        using var blockedRequest = new HttpRequestMessage(HttpMethod.Post, "/api/public/v1/orders")
        {
            Content = JsonContent.Create(new
            {
                clienteNombre = "Cliente rate",
                clienteEmail = "rate@example.com",
                clienteTelefono = "3009998888",
                metodoEntrega = "Recogida",
                metodoPago = "Contraentrega",
                aceptaHabeasData = true,
                items = new[]
                {
                    new { productoSlug = "cafe-rate", presentacionGramos = 250, molienda = "GranoEntero", cantidad = 1 },
                },
            }),
        };
        blockedRequest.Headers.TryAddWithoutValidation("Idempotency-Key", "rate-blocked");
        using var blocked = await client.SendAsync(blockedRequest);
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.Equal("60", blocked.Headers.GetValues("Retry-After").Single());
    }

    [Fact]
    public async Task MediaUploadEndpoint_UsesStoragePort_AndRequiresPermission()
    {
        var storage = new WebTestHost.FakeMediaStorage();
        await using var factory = new ProyectoCafeApiFactory(configureServices: services =>
        {
            services.RemoveAll<IMediaStorage>();
            services.AddSingleton<IMediaStorage>(storage);
        });
        using var admin = await CreateWebAdminAsync(factory, "media-admin@test.local");

        using var image = new MagickImage(MagickColors.CadetBlue, 300, 200);
        image.Format = MagickFormat.Jpeg;
        var imageBytes = image.ToByteArray();

        using var content = new ByteArrayContent(imageBytes);
        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        using var upload = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/v1/web/media/upload?contexto=products&slug=cafe-media&alt=Taza&credito=Foto&generarOg=true")
        {
            Content = content,
        };
        using var uploadResponse = await admin.SendAsync(upload);
        Assert.Equal(HttpStatusCode.Created, uploadResponse.StatusCode);
        var result = await uploadResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(8, result.GetProperty("variantes").GetArrayLength());
        Assert.Equal(JsonValueKind.Object, result.GetProperty("og").ValueKind);
        Assert.False(string.IsNullOrWhiteSpace(result.GetProperty("blurHash").GetString()));
        Assert.Equal(9, storage.Blobs.Count);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            Assert.Equal(9, await db.RecursosMultimedia.CountAsync());
        }

        var invalidContent = new ByteArrayContent("no es imagen"u8.ToArray());
        invalidContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        using var invalidResponse = await admin.PostAsync(
            "/api/v1/web/media/upload?contexto=products&slug=cafe-media",
            invalidContent);
        Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);

        var mediaId = result.GetProperty("variantes")[0].GetProperty("recursoMultimediaId").GetInt32();
        var delete = await admin.DeleteAsync($"/api/v1/web/media/{mediaId}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(8, storage.Blobs.Count);
    }

    [Fact]
    public async Task AdminStoriesAndSettings_WorkEndToEnd()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var admin = await CreateWebAdminAsync(factory, "stories-admin@test.local");
        using var publicClient = factory.CreateClient();

        var create = await admin.PostAsJsonAsync("/api/v1/web/stories", new
        {
            slug = "historia-e2e",
            titulo = "Historia E2E",
            extracto = "Extracto",
            contenido = new[] { new { tipo = "parrafo", texto = "Hola" } },
            categoria = "Origen",
            tags = new[] { "origen", "huila" },
            autor = "Equipo",
            estado = "Publicado",
            destacado = true,
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);

        var list = await publicClient.GetAsync("/api/public/v1/stories?categoria=Origen");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var listJson = await list.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, listJson.GetProperty("total").GetInt32());

        var detail = await publicClient.GetAsync("/api/public/v1/stories/historia-e2e");
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
        var detailJson = await detail.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Array, detailJson.GetProperty("contenido").ValueKind);

        var settings = await admin.PutAsJsonAsync("/api/v1/web/settings", new
        {
            tarifaEnvio = 9000m,
            umbralEnvioGratis = 100000m,
            habilitarRecogida = false,
            contactoEmail = "hola@grieta.example",
            instagramUrl = "https://instagram.com/grieta",
            textoLegalPrivacidad = "Política de prueba",
        });
        Assert.Equal(HttpStatusCode.OK, settings.StatusCode);
        var site = await publicClient.GetFromJsonAsync<JsonElement>("/api/public/v1/site");
        Assert.Equal(9000m, site.GetProperty("tarifaEnvio").GetDecimal());
        Assert.False(site.GetProperty("habilitarRecogida").GetBoolean());
    }

    private static async Task<HttpClient> CreateWebAdminAsync(ProyectoCafeApiFactory factory, string email)
    {
        await factory.SeedUserWithPermissionsAsync(email, WebAdminPermissions);
        return await factory.CreateAuthenticatedClientAsync(email);
    }

    private static object BuildProductJson(string slug, decimal price, int stock) => new
    {
        slug,
        nombre = "Café de prueba",
        tituloEditorial = "Microlote",
        resumen = "Resumen editorial",
        notasCata = "Jazmín, panela",
        alturaMsnm = 1700,
        variedadTexto = "Castillo",
        proceso = "Lavado",
        cosecha = "2026",
        tueste = "Medio",
        finca = "La Esperanza",
        region = "Huila",
        productorPublico = "Familia",
        estado = "Publicado",
        destacado = true,
        orden = 1,
        variantes = new[]
        {
            new
            {
                presentacionGramos = 250,
                molienda = "GranoEntero",
                precio = price,
                sku = $"{slug}-250-grano",
                activo = true,
                stockPublico = stock,
            },
        },
    };

    private static HttpRequestMessage BuildPreflight(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1/web/products");
        request.Headers.TryAddWithoutValidation("Origin", origin);
        request.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "GET");
        request.Headers.TryAddWithoutValidation("Access-Control-Request-Headers", "content-type");
        return request;
    }
}
