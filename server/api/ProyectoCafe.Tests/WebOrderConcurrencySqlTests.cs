using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.Web.Dtos;
using ProyectoCafe.Application.Web.Services;
using ProyectoCafe.Domain.Entities.Web;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

[Collection("SqlIntegration")]
public sealed class WebOrderConcurrencySqlTests : IClassFixture<ProyectoCafeSqlIntegrationFactory>
{
    private readonly ProyectoCafeSqlIntegrationFactory _factory;

    public WebOrderConcurrencySqlTests(ProyectoCafeSqlIntegrationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task TwoConcurrentOrders_ForLastUnit_OnlyOneSucceeds_NoOversell()
    {
        var slug = $"conc-{Guid.NewGuid():N}"[..24];
        await SeedProductAsync(slug, price: 30000m, stock: 1);
        var prefix = $"conc-key-{Guid.NewGuid():N}";

        var results = await Task.WhenAll(
            CreateOrderConcurrentlyAsync(slug, $"{prefix}-1"),
            CreateOrderConcurrentlyAsync(slug, $"{prefix}-2"));

        var successes = results.OfType<OperationResult<CreatePublicOrderResponse>>()
            .Count(r => r.IsSuccess);
        var conflicts = results.OfType<OperationResult<CreatePublicOrderResponse>>()
            .Count(r => r.Status == OperationStatus.Conflict);
        Assert.Equal(1, successes);
        Assert.Equal(1, conflicts);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var variant = await db.ProductosPublicoVariantes.AsNoTracking()
            .SingleAsync(v => v.ProductoPublico!.Slug == slug);
        Assert.Equal(0, variant.StockPublico);
        var orders = await db.PedidosPublicos.AsNoTracking()
            .CountAsync(o => o.IdempotencyKey!.StartsWith(prefix));
        Assert.Equal(1, orders);
    }

    [Fact]
    public async Task ConcurrentIdempotentRequests_CreateOneOrder_AndReplayWithoutToken()
    {
        var slug = $"idem-{Guid.NewGuid():N}"[..24];
        await SeedProductAsync(slug, price: 25000m, stock: 5);
        var key = $"same-{Guid.NewGuid():N}";

        var results = await Task.WhenAll(
            CreateOrderConcurrentlyAsync(slug, key),
            CreateOrderConcurrentlyAsync(slug, key));

        var successful = results.OfType<OperationResult<CreatePublicOrderResponse>>()
            .Where(r => r.IsSuccess)
            .ToArray();
        Assert.Equal(2, successful.Length);
        Assert.Single(successful, r => !r.Value!.EsReintentoIdempotente && r.Value.TokenConsulta is not null);
        Assert.Single(successful, r => r.Value!.EsReintentoIdempotente && r.Value.TokenConsulta is null);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var variant = await db.ProductosPublicoVariantes.AsNoTracking()
            .SingleAsync(v => v.ProductoPublico!.Slug == slug);
        Assert.Equal(4, variant.StockPublico);
        Assert.Equal(1, await db.PedidosPublicos.AsNoTracking().CountAsync(o => o.IdempotencyKey == key));
    }

    [Fact]
    public async Task ConcurrentCancellations_ReleaseStockOnlyOnce()
    {
        var slug = $"canc-{Guid.NewGuid():N}"[..24];
        await SeedProductAsync(slug, price: 28000m, stock: 10);
        var created = await CreateOrderConcurrentlyAsync(slug, $"cancel-key-{Guid.NewGuid():N}", cantidad: 3);
        Assert.True(created.IsSuccess);
        var orderId = created.Value!.PedidoPublicoId;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            Assert.Equal(7, (await db.ProductosPublicoVariantes.SingleAsync(v => v.ProductoPublico!.Slug == slug)).StockPublico);
        }

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = Enumerable.Range(0, 2).Select(_ => Task.Run<object>(async () =>
        {
            using var scope = _factory.Services.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<PublicOrdersService>();
            await start.Task;
            try
            {
                return await service.ChangeOrderStateAsync(
                    orderId,
                    EstadoPedidoPublico.Cancelado,
                    "Cancelación concurrente",
                    null,
                    CancellationToken.None);
            }
            catch (Exception ex)
            {
                return ex;
            }
        })).ToArray();

        start.SetResult();
        var results = await Task.WhenAll(tasks);
        var successes = results.OfType<OperationResult>().Count(r => r.IsSuccess);
        Assert.Equal(1, successes);

        using var verify = _factory.Services.CreateScope();
        var verifyDb = verify.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var variant = await verifyDb.ProductosPublicoVariantes.AsNoTracking()
            .SingleAsync(v => v.ProductoPublico!.Slug == slug);
        Assert.Equal(10, variant.StockPublico);
        var order = await verifyDb.PedidosPublicos.AsNoTracking().SingleAsync(o => o.PedidoPublicoId == orderId);
        Assert.Equal(EstadoPedidoPublico.Cancelado, order.Estado);
    }

    private async Task SeedProductAsync(string slug, decimal price, int stock)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        db.ProductosPublicos.Add(new ProductoPublico
        {
            Slug = slug,
            Nombre = $"Producto {slug}",
            Proceso = ProcesoPublicoCafe.Lavado,
            Estado = EstadoContenidoPublico.Publicado,
            CreadoEn = DateTime.UtcNow,
            Variantes =
            {
                new ProductoPublicoVariante
                {
                    PresentacionGramos = 250,
                    Molienda = MoliendaPublica.GranoEntero,
                    Precio = price,
                    SKU = $"{slug}-250",
                    Activo = true,
                    StockPublico = stock,
                    CreadoEn = DateTime.UtcNow,
                },
            },
        });
        await db.SaveChangesAsync();
    }

    private async Task<OperationResult<CreatePublicOrderResponse>> CreateOrderConcurrentlyAsync(
        string slug,
        string idempotencyKey,
        int cantidad = 1)
    {
        await Task.Yield();
        using var scope = _factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<PublicOrdersService>();
        try
        {
            return await service.CreateOrderAsync(new CreatePublicOrderRequest
            {
                ClienteNombre = "Cliente concurrencia",
                ClienteEmail = "conc@example.com",
                ClienteTelefono = "3001234567",
                MetodoEntrega = MetodoEntregaPedido.Recogida,
                MetodoPago = MetodoPagoPedido.Contraentrega,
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
            }, idempotencyKey, CancellationToken.None);
        }
        catch (Exception ex)
        {
            return OperationResult<CreatePublicOrderResponse>.Conflict(ex.Message);
        }
    }
}
