using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Application.Web.Abstractions;
using ProyectoCafe.Application.Web.Services;

namespace ProyectoCafe.Application.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registra los casos de uso de la capa Application. Las implementaciones de
    /// persistencia y de infraestructura se registran desde Infrastructure/API.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AuthenticationService>();
        services.AddScoped<AdministrationService>();
        services.AddScoped<LoteCafeService>();
        services.AddScoped<CatalogoCafeService>();
        services.AddScoped<PrecioVentaService>();
        services.AddScoped<ClienteService>();
        services.AddScoped<VentaService>();
        services.AddScoped<PagoVentaService>();
        services.AddScoped<VendedorService>();
        services.AddScoped<ReglaComisionService>();
        services.AddScoped<ComisionVentaService>();
        services.AddScoped<CaficultorService>();
        services.AddScoped<CompraCafeCatalogoService>();
        services.AddScoped<CompraCafeService>();
        services.AddScoped<InventarioCompraCafeService>();
        services.AddScoped<DashboardService>();
        services.AddScoped<ParametroCosteoService>();
        services.AddScoped<CostoLoteService>();
        services.AddScoped<CostoLoteCalculadora>();
        services.AddScoped<RentabilidadService>();

        services.AddScoped<PublicCatalogService>();
        services.AddScoped<PublicStoriesService>();
        services.AddScoped<PublicOrdersService>();
        services.AddScoped<MediaService>();

        services.TryAddSingleton<IContentCacheInvalidator, NoOpContentCacheInvalidator>();
        services.TryAddSingleton(TimeProvider.System);

        return services;
    }
}
