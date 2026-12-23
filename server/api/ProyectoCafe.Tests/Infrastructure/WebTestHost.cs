using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ProyectoCafe.Application.Web.Abstractions;
using ProyectoCafe.Application.Web.Dtos;
using ProyectoCafe.Application.Web.Security;
using ProyectoCafe.Application.Web.Services;
using ProyectoCafe.Domain.Entities.Web;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Infrastructure.Repositories;

namespace ProyectoCafe.Tests.Infrastructure;

internal sealed class WebTestHost : IAsyncDisposable
{
    private readonly string _databaseName;

    public WebTestHost(
        IImageProcessor? imageProcessor = null,
        WebOrdersOptions? ordersOptions = null,
        MediaStorageOptions? storageOptions = null,
        DateTimeOffset? now = null)
    {
        _databaseName = $"web-tests-{Guid.NewGuid():N}";
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseInMemoryDatabase(_databaseName)
            .Options;
        Db = new ProyectoCafeDbContext(options);
        Clock = new MutableTimeProvider(now ?? new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero));
        Storage = new FakeMediaStorage();
        Cache = new RecordingCacheInvalidator();

        var unitOfWork = new UnitOfWork(Db);
        Media = new MediaService(
            new WebRecursoMultimediaRepository(Db),
            Storage,
            imageProcessor ?? new FakeImageProcessor(),
            unitOfWork,
            Options.Create(storageOptions ?? new MediaStorageOptions
            {
                BlobServiceUri = "https://storage.test",
                ContainerName = "web-media",
                PublicBaseUrl = "https://storage.test/web-media",
            }),
            Clock);

        Catalog = new PublicCatalogService(
            new WebProductoRepository(Db),
            new WebAjusteSitioRepository(Db),
            new LoteCafeRepository(Db),
            Media,
            unitOfWork,
            Cache,
            Clock);

        Stories = new PublicStoriesService(
            new WebHistoriaRepository(Db),
            new WebRecursoMultimediaRepository(Db),
            Media,
            unitOfWork,
            Cache,
            Clock);

        Orders = new PublicOrdersService(
            new WebPedidoRepository(Db),
            new WebProductoRepository(Db),
            new WebAjusteSitioRepository(Db),
            new VentaRepository(Db),
            unitOfWork,
            Options.Create(ordersOptions ?? new WebOrdersOptions()),
            Clock,
            NullLogger<PublicOrdersService>.Instance);
    }

    public ProyectoCafeDbContext Db { get; }

    public MutableTimeProvider Clock { get; }

    public FakeMediaStorage Storage { get; }

    public RecordingCacheInvalidator Cache { get; }

    public MediaService Media { get; }

    public PublicCatalogService Catalog { get; }

    public PublicStoriesService Stories { get; }

    public PublicOrdersService Orders { get; }

    public async Task<ProductoPublico> SeedPublishedProductAsync(
        string slug = "cafe-origen",
        decimal price = 42000m,
        int stock = 10,
        string name = "Café de origen",
        bool includeLote = false)
    {
        var producto = new ProductoPublico
        {
            Slug = slug,
            Nombre = name,
            TituloEditorial = "Microlote de la montaña",
            Resumen = "Café de origen con notas florales.",
            NotasCata = "Jazmín, panela, cítricos.",
            AlturaMsnm = 1750,
            VariedadTexto = "Castillo",
            Proceso = ProcesoPublicoCafe.Lavado,
            Cosecha = "2026",
            Tueste = "Medio",
            Finca = "La Esperanza",
            Region = "Huila",
            ProductorPublico = "Familia caficultora",
            LoteCafeId = includeLote ? null : null,
            Estado = EstadoContenidoPublico.Publicado,
            Destacado = true,
            Orden = 1,
            CreadoEn = Clock.UtcNow.UtcDateTime,
            Variantes =
            {
                new ProductoPublicoVariante
                {
                    PresentacionGramos = 250,
                    Molienda = MoliendaPublica.GranoEntero,
                    Precio = price,
                    SKU = $"{slug}-250-grano",
                    Activo = true,
                    StockPublico = stock,
                    CreadoEn = Clock.UtcNow.UtcDateTime,
                },
            },
        };
        Db.ProductosPublicos.Add(producto);
        await Db.SaveChangesAsync();
        return producto;
    }

    public async Task<ArticuloHistoria> SeedPublishedStoryAsync(
        string slug = "origen-huila",
        DateTime? publicadoEn = null)
    {
        var historia = new ArticuloHistoria
        {
            Slug = slug,
            Titulo = "Donde nace el café",
            Extracto = "Un relato sobre el origen.",
            Contenido = """[{"tipo":"parrafo","texto":"Contenido de prueba."}]""",
            Categoria = "Origen",
            Tags = """["origen","huila"]""",
            Autor = "Equipo Grieta",
            Estado = EstadoContenidoPublico.Publicado,
            Destacado = true,
            PublicadoEn = publicadoEn ?? Clock.UtcNow.UtcDateTime.AddDays(-1),
            CreadoEn = Clock.UtcNow.UtcDateTime,
        };
        Db.ArticulosHistoria.Add(historia);
        await Db.SaveChangesAsync();
        return historia;
    }

    public static CreatePublicOrderRequest BuildOrderRequest(
        string slug = "cafe-origen",
        int cantidad = 1,
        bool envio = true,
        MetodoPagoPedido metodoPago = MetodoPagoPedido.Contraentrega)
    {
        return new CreatePublicOrderRequest
        {
            ClienteNombre = "María Clienta",
            ClienteEmail = "maria@example.com",
            ClienteTelefono = "3001234567",
            MetodoEntrega = envio ? MetodoEntregaPedido.Envio : MetodoEntregaPedido.Recogida,
            DireccionEntrega = envio ? "Calle 1 # 2-3" : null,
            Ciudad = envio ? "Neiva" : null,
            Departamento = envio ? "Huila" : null,
            MetodoPago = metodoPago,
            AceptaHabeasData = true,
            Items =
            [
                new CreatePublicOrderItemRequest
                {
                    ProductoSlug = slug,
                    PresentacionGramos = 250,
                    Molienda = MoliendaPublica.GranoEntero,
                    Cantidad = cantidad,
                },
            ],
        };
    }

    public ValueTask DisposeAsync()
    {
        Db.Dispose();
        return ValueTask.CompletedTask;
    }

    public sealed class MutableTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => UtcNow;
    }

    public sealed class RecordingCacheInvalidator : IContentCacheInvalidator
    {
        public List<string> Tags { get; } = [];

        public Task InvalidateAsync(IEnumerable<string> tags, CancellationToken ct)
        {
            Tags.AddRange(tags);
            return Task.CompletedTask;
        }
    }

    public sealed class FakeMediaStorage : IMediaStorage
    {
        public Dictionary<string, byte[]> Blobs { get; } = new(StringComparer.Ordinal);

        public List<string> DeletedPrefixes { get; } = [];

        public Task UploadAsync(
            string blobName,
            ReadOnlyMemory<byte> content,
            string contentType,
            string cacheControl,
            CancellationToken ct)
        {
            Blobs[blobName] = content.ToArray();
            return Task.CompletedTask;
        }

        public Task DeleteAsync(string blobName, CancellationToken ct)
        {
            Blobs.Remove(blobName);
            return Task.CompletedTask;
        }

        public Task<int> DeleteByPrefixAsync(string prefix, CancellationToken ct)
        {
            DeletedPrefixes.Add(prefix);
            var keys = Blobs.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal)).ToArray();
            foreach (var key in keys)
            {
                Blobs.Remove(key);
            }

            return Task.FromResult(keys.Length);
        }
    }

    public sealed class FakeImageProcessor : IImageProcessor
    {
        public bool ShouldFail { get; set; }

        public Task<ProcessedImageResult> ProcessAsync(
            ReadOnlyMemory<byte> content,
            bool generateOg,
            ImageProcessingRequest request,
            CancellationToken ct)
        {
            if (ShouldFail)
            {
                throw new ImageProcessingException("Imagen inválida para prueba.");
            }

            var variants = new List<ProcessedImageVariant>();
            foreach (var width in new[] { 480, 960, 1600, 2400 })
            {
                foreach (var (format, mime) in new[] { ("webp", "image/webp"), ("avif", "image/avif") })
                {
                    variants.Add(new ProcessedImageVariant
                    {
                        Width = width,
                        Height = width * 2 / 3,
                        Format = format,
                        Mime = mime,
                        Content = [1, 2, 3, 4],
                    });
                }
            }

            return Task.FromResult(new ProcessedImageResult
            {
                OriginalWidth = 3000,
                OriginalHeight = 2000,
                Format = "jpeg",
                Mime = "image/jpeg",
                BlurHash = "LEHV6nWB2yk8pyo0adR*.7kCMdnj",
                Variants = variants,
                Og = generateOg
                    ? new ProcessedImageVariant
                    {
                        Width = 1200,
                        Height = 630,
                        Format = "jpg",
                        Mime = "image/jpeg",
                        Content = [9, 8, 7],
                    }
                    : null,
            });
        }
    }
}
