using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Web.Abstractions;
using ProyectoCafe.Infrastructure.Configuration;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Infrastructure.Media;
using ProyectoCafe.Infrastructure.Repositories;

namespace ProyectoCafe.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        var dbOptions = configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>();
        if (string.IsNullOrWhiteSpace(dbOptions?.ConnectionString))
        {
            throw new InvalidOperationException($"Missing required config: {DatabaseOptions.SectionName}:ConnectionString");
        }

        services.AddDbContext<ProyectoCafeDbContext>(options =>
            options.UseSqlServer(
                dbOptions.ConnectionString,
                sqlServer => sqlServer.EnableRetryOnFailure()));

        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IRolRepository, RolRepository>();
        services.AddScoped<IInvitacionUsuarioRepository, InvitacionUsuarioRepository>();
        services.AddScoped<IAuditoriaAccesoRepository, AuditoriaAccesoRepository>();
        services.AddScoped<IPermisoCatalogoRepository, PermisoCatalogoRepository>();
        services.AddScoped<ILoteCafeRepository, LoteCafeRepository>();
        services.AddScoped<ICatalogoCafeRepository, CatalogoCafeRepository>();
        services.AddScoped<IPrecioVentaRepository, PrecioVentaRepository>();
        services.AddScoped<IClienteRepository, ClienteRepository>();
        services.AddScoped<IVentaRepository, VentaRepository>();
        services.AddScoped<IPagoVentaRepository, PagoVentaRepository>();
        services.AddScoped<IVendedorRepository, VendedorRepository>();
        services.AddScoped<IReglaComisionRepository, ReglaComisionRepository>();
        services.AddScoped<IComisionVentaRepository, ComisionVentaRepository>();
        services.AddScoped<ICaficultorRepository, CaficultorRepository>();
        services.AddScoped<ITipoCompraCafeRepository, TipoCompraCafeRepository>();
        services.AddScoped<IVariedadCafeRepository, VariedadCafeRepository>();
        services.AddScoped<ICompraCafeRepository, CompraCafeRepository>();
        services.AddScoped<IInventarioCompraCafeRepository, InventarioCompraCafeRepository>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();
        services.AddScoped<ICatalogoCostoRepository, CatalogoCostoRepository>();
        services.AddScoped<ICostoLoteRepository, CostoLoteRepository>();
        services.AddScoped<IRentabilidadRepository, RentabilidadRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ISecurityBootstrapStore, SecurityBootstrapStore>();

        services.AddScoped<IWebProductoRepository, WebProductoRepository>();
        services.AddScoped<IWebHistoriaRepository, WebHistoriaRepository>();
        services.AddScoped<IWebRecursoMultimediaRepository, WebRecursoMultimediaRepository>();
        services.AddScoped<IWebPedidoRepository, WebPedidoRepository>();
        services.AddScoped<IWebAjusteSitioRepository, WebAjusteSitioRepository>();

        services.Configure<WebOrdersOptions>(
            configuration.GetSection(WebOrdersOptions.SectionName));
        services.Configure<MediaStorageOptions>(
            configuration.GetSection(MediaStorageOptions.SectionName));

        services.AddSingleton<IImageProcessor, MagickImageProcessor>();
        var storageSection = configuration.GetSection(MediaStorageOptions.SectionName);
        var blobServiceUri = storageSection[nameof(MediaStorageOptions.BlobServiceUri)];
        var accountName = storageSection[nameof(MediaStorageOptions.AccountName)];
        if (!string.IsNullOrWhiteSpace(blobServiceUri) || !string.IsNullOrWhiteSpace(accountName))
        {
            services.AddSingleton<IMediaStorage, AzureBlobMediaStorage>();
        }
        else
        {
            services.AddSingleton<IMediaStorage, UnconfiguredMediaStorage>();
        }

        return services;
    }
}
