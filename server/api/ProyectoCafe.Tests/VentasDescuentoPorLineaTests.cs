using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class VentasDescuentoPorLineaTests
    : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    public VentasDescuentoPorLineaTests(ProyectoCafeApiFactory factory)
        : base(factory)
    {
    }

    private static readonly (string Modulo, string Accion)[] BasePermissions =
    [
        (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
        (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
        (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver),
    ];

    private static readonly (string Modulo, string Accion)[] WithObsequio =
    [
        .. BasePermissions,
        (Permissions.Modulos.VentasVentas, Permissions.Actions.Obsequio),
    ];

    public static TheoryData<int, decimal, string> DescuentosInvalidos =>
        new()
        {
            { (int)ModalidadDescuento.Porcentaje, -5m, nameof(CreateDescuentoVentaDetalleRequest.Valor) },
            { (int)ModalidadDescuento.Porcentaje, 0m, nameof(CreateDescuentoVentaDetalleRequest.Valor) },
            { (int)ModalidadDescuento.ValorFijo, 0m, nameof(CreateDescuentoVentaDetalleRequest.Valor) },
            { (int)ModalidadDescuento.Porcentaje, 100m, nameof(CreateDescuentoVentaDetalleRequest.Valor) },
            { (int)ModalidadDescuento.Porcentaje, 150m, nameof(CreateDescuentoVentaDetalleRequest.Valor) },
            { (int)ModalidadDescuento.Porcentaje, 0.00001m, nameof(CreateDescuentoVentaDetalleRequest.Valor) },
            { (int)ModalidadDescuento.ValorFijo, 20_000m, nameof(CreateVentaDetalleRequest.Descuento) },
            { (int)ModalidadDescuento.ValorFijo, 25_000m, nameof(CreateVentaDetalleRequest.Descuento) },
            { (int)ModalidadDescuento.ValorFijo, 0.001m, nameof(CreateVentaDetalleRequest.Descuento) },
            { 99, 10m, nameof(CreateDescuentoVentaDetalleRequest.Modalidad) },
        };

    [Fact]
    public async Task VentaConDescuentosPorLinea_PersistePorcentajeYValorFijoYCalculaTotalNeto()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync("descuento-mixto@test.local", BasePermissions);
        using var client = await factory.CreateAuthenticatedClientAsync("descuento-mixto@test.local");
        var escenario = await SeedEscenarioAsync(factory);

        var request = CrearRequest(
            escenario,
            Detalle(
                escenario,
                cantidad: 2,
                descuento: new CreateDescuentoVentaDetalleRequest
                {
                    Modalidad = ModalidadDescuento.Porcentaje,
                    Valor = 12.34567m,
                }),
            Detalle(
                escenario,
                cantidad: 1,
                descuento: new CreateDescuentoVentaDetalleRequest
                {
                    Modalidad = ModalidadDescuento.ValorFijo,
                    Valor = 3_500m,
                }));

        var response = await client.PostAsJsonAsync("/api/v1/ventas/ventas", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var ventaId = (await response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];
        var venta = await GetVentaAsync(client, ventaId);

        Assert.Equal(51_561.72m, venta.Total);
        Assert.Equal(8_438.28m, venta.DescuentoTotal);
        Assert.Equal(2, venta.Detalles.Length);

        var lineaPorcentaje = Assert.Single(
            venta.Detalles,
            d => d.DescuentoMonto == 4_938.28m);
        Assert.Equal(20_000m, lineaPorcentaje.PrecioUnitario);
        Assert.Equal(40_000m, lineaPorcentaje.Subtotal);
        Assert.Equal(4_938.28m, lineaPorcentaje.DescuentoMonto);
        Assert.Equal(12.3457m, lineaPorcentaje.DescuentoPorcentaje);
        Assert.Equal(35_061.72m, lineaPorcentaje.SubtotalNeto);

        var lineaFija = Assert.Single(
            venta.Detalles,
            d => d.DescuentoMonto == 3_500m);
        Assert.Equal(20_000m, lineaFija.PrecioUnitario);
        Assert.Equal(20_000m, lineaFija.Subtotal);
        Assert.Equal(3_500m, lineaFija.DescuentoMonto);
        Assert.Null(lineaFija.DescuentoPorcentaje);
        Assert.Equal(16_500m, lineaFija.SubtotalNeto);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var ventaPersistida = await db.Ventas
            .AsNoTracking()
            .SingleAsync(v => v.VentaId == ventaId);
        Assert.Equal(51_561.72m, ventaPersistida.Total);

        var detallesPersistidos = await db.VentaDetalles
            .AsNoTracking()
            .Where(d => d.VentaId == ventaId)
            .OrderBy(d => d.VentaDetalleId)
            .ToListAsync();
        Assert.Equal(2, detallesPersistidos.Count);
        Assert.Contains(detallesPersistidos, d =>
            d.DescuentoMonto == 4_938.28m &&
            d.DescuentoPorcentaje == 12.3457m &&
            d.Subtotal == 40_000m);
        Assert.Contains(detallesPersistidos, d =>
            d.DescuentoMonto == 3_500m &&
            d.DescuentoPorcentaje is null &&
            d.Subtotal == 20_000m);
    }

    [Fact]
    public async Task VentaMultiplesLineas_SoloUnaDescontada_ConservaLineaSinDescuentoIntacta()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync("descuento-una-linea@test.local", BasePermissions);
        using var client = await factory.CreateAuthenticatedClientAsync("descuento-una-linea@test.local");
        var escenario = await SeedEscenarioAsync(factory);

        var request = CrearRequest(
            escenario,
            Detalle(escenario, cantidad: 2),
            Detalle(
                escenario,
                cantidad: 1,
                descuento: new CreateDescuentoVentaDetalleRequest
                {
                    Modalidad = ModalidadDescuento.ValorFijo,
                    Valor = 2_500m,
                }));

        var response = await client.PostAsJsonAsync("/api/v1/ventas/ventas", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var ventaId = (await response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];
        var venta = await GetVentaAsync(client, ventaId);

        Assert.Equal(57_500m, venta.Total);
        Assert.Equal(2_500m, venta.DescuentoTotal);

        var lineaSinDescuento = Assert.Single(
            venta.Detalles,
            d => d.Subtotal == 40_000m);
        Assert.Equal(20_000m, lineaSinDescuento.PrecioUnitario);
        Assert.Equal(40_000m, lineaSinDescuento.Subtotal);
        Assert.Equal(0m, lineaSinDescuento.DescuentoMonto);
        Assert.Null(lineaSinDescuento.DescuentoPorcentaje);
        Assert.Equal(40_000m, lineaSinDescuento.SubtotalNeto);

        var lineaDescontada = Assert.Single(
            venta.Detalles,
            d => d.Subtotal == 20_000m);
        Assert.Equal(20_000m, lineaDescontada.PrecioUnitario);
        Assert.Equal(2_500m, lineaDescontada.DescuentoMonto);
        Assert.Null(lineaDescontada.DescuentoPorcentaje);
        Assert.Equal(17_500m, lineaDescontada.SubtotalNeto);
    }

    [Fact]
    public async Task VentaConDescuento_LineaObsequioEsRechazada()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync("descuento-obsequio@test.local", WithObsequio);
        using var client = await factory.CreateAuthenticatedClientAsync("descuento-obsequio@test.local");
        var escenario = await SeedEscenarioAsync(factory);

        var request = CrearRequest(
            escenario,
            Detalle(
                escenario,
                cantidad: 1,
                esObsequio: true,
                motivoObsequio: "Degustación",
                descuento: new CreateDescuentoVentaDetalleRequest
                {
                    Modalidad = ModalidadDescuento.ValorFijo,
                    Valor = 1_000m,
                }));

        var response = await client.PostAsJsonAsync("/api/v1/ventas/ventas", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>();
        Assert.NotNull(problem);
        Assert.True(problem!.Errors.ContainsKey(nameof(CreateVentaDetalleRequest.Descuento)));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        Assert.Equal(0, await db.Ventas.CountAsync());
    }

    [Theory]
    [MemberData(nameof(DescuentosInvalidos))]
    public async Task VentaConDescuento_ValoresInvalidosSonRechazados(
        int modalidad,
        decimal valor,
        string expectedKey)
    {
        var factory = Factory;
        var email = $"descuento-invalido-{Guid.NewGuid():N}@test.local";
        await factory.SeedUserWithPermissionsAsync(email, BasePermissions);
        using var client = await factory.CreateAuthenticatedClientAsync(email);
        var escenario = await SeedEscenarioAsync(factory);

        var request = CrearRequest(
            escenario,
            Detalle(
                escenario,
                cantidad: 1,
                descuento: new CreateDescuentoVentaDetalleRequest
                {
                    Modalidad = (ModalidadDescuento)modalidad,
                    Valor = valor,
                }));

        var response = await client.PostAsJsonAsync("/api/v1/ventas/ventas", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>();
        Assert.NotNull(problem);
        Assert.True(
            problem!.Errors.ContainsKey(expectedKey),
            $"Se esperaba el error '{expectedKey}'. Errores: {string.Join(", ", problem.Errors.Keys)}");

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        Assert.Equal(0, await db.Ventas.CountAsync());
    }

    [Fact]
    public async Task VentaConDescuentoPorcentual_RedondeoIgualAlSubtotalEsRechazado()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync("descuento-redondeo@test.local", BasePermissions);
        using var client = await factory.CreateAuthenticatedClientAsync("descuento-redondeo@test.local");
        var escenario = await SeedEscenarioAsync(factory, precioUnitario: 0.01m);

        var request = CrearRequest(
            escenario,
            Detalle(
                escenario,
                cantidad: 1,
                descuento: new CreateDescuentoVentaDetalleRequest
                {
                    Modalidad = ModalidadDescuento.Porcentaje,
                    Valor = 99.9999m,
                }));

        var response = await client.PostAsJsonAsync("/api/v1/ventas/ventas", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>();
        Assert.NotNull(problem);
        Assert.True(problem!.Errors.ContainsKey(nameof(CreateVentaDetalleRequest.Descuento)));
    }

    [Fact]
    public async Task VentaConDescuento_PagoIgualAlTotalNetoEsAceptado()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync("descuento-pago-neto@test.local", BasePermissions);
        using var client = await factory.CreateAuthenticatedClientAsync("descuento-pago-neto@test.local");
        var escenario = await SeedEscenarioAsync(factory);
        var request = CrearRequest(
            escenario,
            Detalle(
                escenario,
                cantidad: 2,
                descuento: new CreateDescuentoVentaDetalleRequest
                {
                    Modalidad = ModalidadDescuento.Porcentaje,
                    Valor = 10m,
                }));
        request.Pagos.Add(new CreatePagoVentaRequest
        {
            Monto = 36_000m,
            FechaPago = BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            MetodoPago = "Efectivo",
        });

        var response = await client.PostAsJsonAsync("/api/v1/ventas/ventas", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var ventaId = (await response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];
        var venta = await GetVentaAsync(client, ventaId);
        Assert.Equal(36_000m, venta.Total);
        Assert.Equal(36_000m, venta.MontoPagado);
        Assert.Equal(0m, venta.SaldoPendiente);
        Assert.Equal(EstadoPagoVenta.Pagada, (EstadoPagoVenta)venta.EstadoPago);
    }

    [Fact]
    public async Task VentaConDescuento_PagoMayorAlTotalNetoEsRechazado()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync("descuento-pago-excesivo@test.local", BasePermissions);
        using var client = await factory.CreateAuthenticatedClientAsync("descuento-pago-excesivo@test.local");
        var escenario = await SeedEscenarioAsync(factory);
        var request = CrearRequest(
            escenario,
            Detalle(
                escenario,
                cantidad: 2,
                descuento: new CreateDescuentoVentaDetalleRequest
                {
                    Modalidad = ModalidadDescuento.Porcentaje,
                    Valor = 10m,
                }));
        request.Pagos.Add(new CreatePagoVentaRequest
        {
            Monto = 40_000m,
            FechaPago = BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            MetodoPago = "Efectivo",
        });

        var response = await client.PostAsJsonAsync("/api/v1/ventas/ventas", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>();
        Assert.NotNull(problem);
        Assert.True(problem!.Errors.ContainsKey(nameof(CreatePagoVentaRequest.Monto)));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        Assert.Equal(0, await db.Ventas.CountAsync());
    }

    [Fact]
    public async Task ComisionPorcentajeVenta_SeCalculaSobreTotalNeto()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync("descuento-comision-venta@test.local", BasePermissions);
        using var client = await factory.CreateAuthenticatedClientAsync("descuento-comision-venta@test.local");
        var escenario = await SeedEscenarioAsync(
            factory,
            modalidadComision: ModalidadComision.PorcentajeVenta,
            valorComision: 5m);

        var response = await client.PostAsJsonAsync(
            "/api/v1/ventas/ventas",
            CrearRequest(
                escenario,
                Detalle(
                    escenario,
                    cantidad: 2,
                    descuento: new CreateDescuentoVentaDetalleRequest
                    {
                        Modalidad = ModalidadDescuento.Porcentaje,
                        Valor = 10m,
                    })));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var ventaId = (await response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];
        var venta = await GetVentaAsync(client, ventaId);

        Assert.Equal(36_000m, venta.Total);
        Assert.NotNull(venta.Comision);
        Assert.Equal(36_000m, venta.Comision!.BaseCalculo);
        Assert.Equal(1_800m, venta.Comision.Monto);
    }

    [Fact]
    public async Task ComisionPorcentajeUtilidad_SeCalculaSobreUtilidadNeta()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync("descuento-comision-utilidad@test.local", BasePermissions);
        using var client = await factory.CreateAuthenticatedClientAsync("descuento-comision-utilidad@test.local");
        var escenario = await SeedEscenarioAsync(
            factory,
            costear: true,
            modalidadComision: ModalidadComision.PorcentajeUtilidad,
            valorComision: 10m);

        var response = await client.PostAsJsonAsync(
            "/api/v1/ventas/ventas",
            CrearRequest(
                escenario,
                Detalle(
                    escenario,
                    cantidad: 2,
                    descuento: new CreateDescuentoVentaDetalleRequest
                    {
                        Modalidad = ModalidadDescuento.Porcentaje,
                        Valor = 10m,
                    })));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var ventaId = (await response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];
        var venta = await GetVentaAsync(client, ventaId);
        var detalle = Assert.Single(venta.Detalles);
        Assert.NotNull(detalle.CostoProduccionTotalAplicado);

        var utilidadNeta = CosteoReglas.RedondearMoneda(
            36_000m - detalle.CostoProduccionTotalAplicado!.Value);
        Assert.Equal(36_000m, venta.Total);
        Assert.NotNull(venta.Comision);
        Assert.Equal(utilidadNeta, venta.Comision!.BaseCalculo);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(utilidadNeta * 10m / 100m),
            venta.Comision.Monto);
    }

    [Theory]
    [InlineData((int)ModalidadComision.ValorFijoPorVenta, 1_500, 1_500)]
    [InlineData((int)ModalidadComision.ValorFijoPorUnidad, 1_000, 2_000)]
    public async Task ComisionesFijas_MantienenMontoSinCambiosConDescuento(
        int modalidad,
        int valor,
        int montoEsperado)
    {
        var factory = Factory;
        var email = $"descuento-comision-fija-{Guid.NewGuid():N}@test.local";
        await factory.SeedUserWithPermissionsAsync(email, BasePermissions);
        using var client = await factory.CreateAuthenticatedClientAsync(email);
        var escenario = await SeedEscenarioAsync(
            factory,
            modalidadComision: (ModalidadComision)modalidad,
            valorComision: valor);

        var conDescuentoResponse = await client.PostAsJsonAsync(
            "/api/v1/ventas/ventas",
            CrearRequest(
                escenario,
                Detalle(
                    escenario,
                    cantidad: 2,
                    descuento: new CreateDescuentoVentaDetalleRequest
                    {
                        Modalidad = ModalidadDescuento.Porcentaje,
                        Valor = 10m,
                    })));
        Assert.Equal(HttpStatusCode.Created, conDescuentoResponse.StatusCode);
        var ventaConDescuentoId = (await conDescuentoResponse.Content
            .ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];
        var ventaConDescuento = await GetVentaAsync(client, ventaConDescuentoId);

        var sinDescuentoResponse = await client.PostAsJsonAsync(
            "/api/v1/ventas/ventas",
            CrearRequest(escenario, Detalle(escenario, cantidad: 2)));
        Assert.Equal(HttpStatusCode.Created, sinDescuentoResponse.StatusCode);
        var ventaSinDescuentoId = (await sinDescuentoResponse.Content
            .ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];
        var ventaSinDescuento = await GetVentaAsync(client, ventaSinDescuentoId);

        Assert.Equal(36_000m, ventaConDescuento.Total);
        Assert.Equal(40_000m, ventaSinDescuento.Total);
        Assert.NotNull(ventaConDescuento.Comision);
        Assert.NotNull(ventaSinDescuento.Comision);
        Assert.Equal(montoEsperado, ventaConDescuento.Comision!.Monto);
        Assert.Equal(ventaSinDescuento.Comision!.Monto, ventaConDescuento.Comision.Monto);
    }

    [Fact]
    public async Task VentaConDescuento_UtilidadYMargenPorLineaSeCalculanSobreSubtotalNeto()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync("descuento-margen@test.local", BasePermissions);
        using var client = await factory.CreateAuthenticatedClientAsync("descuento-margen@test.local");
        var escenario = await SeedEscenarioAsync(factory, costear: true);

        var response = await client.PostAsJsonAsync(
            "/api/v1/ventas/ventas",
            CrearRequest(
                escenario,
                Detalle(
                    escenario,
                    cantidad: 2,
                    descuento: new CreateDescuentoVentaDetalleRequest
                    {
                        Modalidad = ModalidadDescuento.Porcentaje,
                        Valor = 10m,
                    })));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var ventaId = (await response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];
        var venta = await GetVentaAsync(client, ventaId);
        var detalle = Assert.Single(venta.Detalles);
        Assert.NotNull(detalle.CostoProduccionTotalAplicado);
        Assert.Equal(40_000m, detalle.Subtotal);
        Assert.Equal(4_000m, detalle.DescuentoMonto);
        Assert.Equal(36_000m, detalle.SubtotalNeto);

        var costoTotal = detalle.CostoProduccionTotalAplicado!.Value;
        var utilidadNetaEsperada = CosteoReglas.RedondearMoneda(36_000m - costoTotal);
        var margenNetoEsperado = CosteoReglas.RedondearPorcentaje(
            utilidadNetaEsperada / 36_000m * 100m);
        var utilidadBrutaEsperada = CosteoReglas.RedondearMoneda(40_000m - costoTotal);

        Assert.Equal(utilidadNetaEsperada, detalle.UtilidadLinea);
        Assert.Equal(margenNetoEsperado, detalle.MargenLinea);
        Assert.NotEqual(utilidadBrutaEsperada, detalle.UtilidadLinea);
    }

    [Fact]
    public async Task VentaSinDescuento_ConservaComportamientoActual()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync("descuento-sin-descuento@test.local", BasePermissions);
        using var client = await factory.CreateAuthenticatedClientAsync("descuento-sin-descuento@test.local");
        var escenario = await SeedEscenarioAsync(
            factory,
            costear: true,
            modalidadComision: ModalidadComision.PorcentajeVenta,
            valorComision: 5m);

        var response = await client.PostAsJsonAsync(
            "/api/v1/ventas/ventas",
            CrearRequest(escenario, Detalle(escenario, cantidad: 2)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var ventaId = (await response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];
        var venta = await GetVentaAsync(client, ventaId);
        var detalle = Assert.Single(venta.Detalles);

        Assert.Equal(40_000m, venta.Total);
        Assert.Equal(0m, venta.DescuentoTotal);
        Assert.Equal(20_000m, detalle.PrecioUnitario);
        Assert.Equal(40_000m, detalle.Subtotal);
        Assert.Equal(0m, detalle.DescuentoMonto);
        Assert.Null(detalle.DescuentoPorcentaje);
        Assert.Equal(40_000m, detalle.SubtotalNeto);

        Assert.NotNull(detalle.CostoProduccionTotalAplicado);
        var costoTotal = detalle.CostoProduccionTotalAplicado!.Value;
        var utilidadEsperada = CosteoReglas.RedondearMoneda(40_000m - costoTotal);
        Assert.Equal(utilidadEsperada, detalle.UtilidadLinea);
        Assert.Equal(
            CosteoReglas.RedondearPorcentaje(utilidadEsperada / 40_000m * 100m),
            detalle.MargenLinea);

        Assert.NotNull(venta.Comision);
        Assert.Equal(40_000m, venta.Comision!.BaseCalculo);
        Assert.Equal(2_000m, venta.Comision.Monto);
    }

    [Fact]
    public async Task ListadoVentas_ExponeDescuentoTotalYObtieneTotalNeto()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync("descuento-listado@test.local", BasePermissions);
        using var client = await factory.CreateAuthenticatedClientAsync("descuento-listado@test.local");
        var escenario = await SeedEscenarioAsync(factory);

        var request = CrearRequest(
            escenario,
            Detalle(escenario, cantidad: 2),
            Detalle(
                escenario,
                cantidad: 1,
                descuento: new CreateDescuentoVentaDetalleRequest
                {
                    Modalidad = ModalidadDescuento.ValorFijo,
                    Valor = 2_500m,
                }));

        var response = await client.PostAsJsonAsync("/api/v1/ventas/ventas", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var listado = await client.GetFromJsonAsync<VentaListadoDto>("/api/v1/ventas/ventas");

        Assert.NotNull(listado);
        var item = Assert.Single(listado!.Items);
        Assert.Equal(57_500m, item.Total);
        Assert.Equal(2_500m, item.DescuentoTotal);
        Assert.Equal(57_500m, listado.Resumen.Total);
    }

    private static CreateVentaRequest CrearRequest(
        Escenario escenario,
        params CreateVentaDetalleRequest[] detalles) =>
        new()
        {
            VendedorId = escenario.VendedorId,
            Detalles = detalles.ToList(),
        };

    private static CreateVentaDetalleRequest Detalle(
        Escenario escenario,
        int cantidad,
        CreateDescuentoVentaDetalleRequest? descuento = null,
        bool esObsequio = false,
        string? motivoObsequio = null) =>
        new()
        {
            LoteCafeId = escenario.LoteCafeId,
            PresentacionCafeId = escenario.PresentacionId,
            TipoCafeId = escenario.TipoCafeId,
            PrecioVentaId = escenario.PrecioId,
            CantidadPaquetes = cantidad,
            EsObsequio = esObsequio,
            MotivoObsequio = motivoObsequio,
            Descuento = descuento,
        };

    private static async Task<VentaResponse> GetVentaAsync(HttpClient client, int ventaId)
    {
        var venta = await client.GetFromJsonAsync<VentaResponse>(
            $"/api/v1/ventas/ventas/{ventaId}");
        Assert.NotNull(venta);
        return venta!;
    }

    private static async Task<Escenario> SeedEscenarioAsync(
        ProyectoCafeApiFactory factory,
        bool costear = false,
        ModalidadComision modalidadComision = ModalidadComision.PorcentajeVenta,
        decimal valorComision = 5m,
        decimal precioUnitario = 20_000m)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var now = DateTime.UtcNow;

        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2020, 1, 1));
        await CostoLoteTestData.SeedMateriaPrimaAsync(db);

        var compra = await CostoLoteTestData.SeedCompraAsync(
            db,
            totalPagar: 100_000m,
            pesoInicialKg: 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            $"LOTE-DESC-{Guid.NewGuid():N}"[..30].ToUpperInvariant(),
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 10)]);

        if (costear)
        {
            var costos = scope.ServiceProvider.GetRequiredService<CostoLoteService>();
            await costos.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);
        }

        var precio = new PrecioVenta
        {
            Nombre = $"Precio {Guid.NewGuid():N}"[..30],
            PresentacionCafeId = presentacion.PresentacionCafeId,
            Precio = precioUnitario,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        db.PreciosVenta.Add(precio);
        await db.SaveChangesAsync();

        var regla = new ReglaComision
        {
            Nombre = $"Regla {Guid.NewGuid():N}",
            Modalidad = modalidadComision,
            Valor = valorComision,
            VigenteDesde = new DateOnly(2020, 1, 1),
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        db.ReglasComision.Add(regla);
        await db.SaveChangesAsync();

        var vendedor = new Vendedor
        {
            Nombre = $"Vendedor {Guid.NewGuid():N}",
            ReglaComisionId = regla.ReglaComisionId,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        db.Vendedores.Add(vendedor);
        await db.SaveChangesAsync();

        return new Escenario(
            lote.Lote.LoteCafeId,
            presentacion.PresentacionCafeId,
            tipo.TipoCafeId,
            precio.PrecioVentaId,
            vendedor.VendedorId);
    }

    private sealed record Escenario(
        int LoteCafeId,
        int PresentacionId,
        int TipoCafeId,
        int PrecioId,
        int VendedorId);

    private sealed record ValidationProblemResponse(Dictionary<string, string[]> Errors);

    private sealed class VentaResponse
    {
        public int VentaId { get; set; }
        public int EstadoPago { get; set; }
        public decimal Total { get; set; }
        public decimal DescuentoTotal { get; set; }
        public decimal MontoPagado { get; set; }
        public decimal SaldoPendiente { get; set; }
        public ComisionResponse? Comision { get; set; }
        public VentaDetalleResponse[] Detalles { get; set; } = [];
    }

    private sealed class ComisionResponse
    {
        public decimal BaseCalculo { get; set; }
        public decimal Monto { get; set; }
    }

    private sealed class VentaDetalleResponse
    {
        public int CantidadPaquetes { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Subtotal { get; set; }
        public decimal DescuentoMonto { get; set; }
        public decimal? DescuentoPorcentaje { get; set; }
        public decimal SubtotalNeto { get; set; }
        public bool EsObsequio { get; set; }
        public decimal? CostoProduccionTotalAplicado { get; set; }
        public decimal? UtilidadLinea { get; set; }
        public decimal? MargenLinea { get; set; }
    }
}
