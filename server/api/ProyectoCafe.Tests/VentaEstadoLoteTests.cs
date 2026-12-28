using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.DTOs.Inventario;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Verifica que el estado del lote refleje inmediatamente el stock resultante
/// de ventas y movimientos manuales, incluyendo la reactivación al recuperar stock.
/// </summary>
public sealed class VentaEstadoLoteTests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    private static readonly (string Modulo, string Accion)[] Permissions =
    [
        (ProyectoCafe.API.Auth.Permissions.Modulos.VentasVentas, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.VentasVentas, ProyectoCafe.API.Auth.Permissions.Actions.Crear),
        (ProyectoCafe.API.Auth.Permissions.Modulos.VentasPrecios, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.VentasPrecios, ProyectoCafe.API.Auth.Permissions.Actions.Crear),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioPresentaciones, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioTiposCafe, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Crear),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioMovimientos, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioMovimientos, ProyectoCafe.API.Auth.Permissions.Actions.Crear),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioExistencias, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
    ];

    public VentaEstadoLoteTests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Venta_QueAgotaLote_LoDejaAgotadoInmediatamente()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "venta-agota@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var loteId = await CreateLoteWithStockAsync(
            client,
            factory,
            catalogs,
            "LOTE-VENTA-AGOTA",
            cantidadTotal: 3);
        var precioId = await CreatePrecioAsync(client, catalogs.Presentacion250Id);

        var ventaResponse = await CreateVentaAsync(
            client,
            loteId,
            catalogs,
            precioId,
            cantidadPaquetes: 3);
        Assert.Equal(HttpStatusCode.Created, ventaResponse.StatusCode);

        var lote = await GetLotePersistidoAsync(factory, loteId);
        Assert.Equal(EstadoLoteCafe.Agotado, lote.Estado);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var totalPaquetes = await db.LotesCafeExistencias
            .AsNoTracking()
            .Where(e => e.LoteCafeId == loteId)
            .SumAsync(e => (int?)e.CantidadPaquetes) ?? 0;
        Assert.Equal(0, totalPaquetes);
    }

    [Fact]
    public async Task Venta_Parcial_MantieneLoteActivo()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "venta-parcial@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var loteId = await CreateLoteWithStockAsync(
            client,
            factory,
            catalogs,
            "LOTE-VENTA-PARCIAL",
            cantidadTotal: 3);
        var precioId = await CreatePrecioAsync(client, catalogs.Presentacion250Id);

        var ventaResponse = await CreateVentaAsync(
            client,
            loteId,
            catalogs,
            precioId,
            cantidadPaquetes: 1);
        Assert.Equal(HttpStatusCode.Created, ventaResponse.StatusCode);

        var lote = await GetLotePersistidoAsync(factory, loteId);
        Assert.Equal(EstadoLoteCafe.Activo, lote.Estado);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var totalPaquetes = await db.LotesCafeExistencias
            .AsNoTracking()
            .Where(e => e.LoteCafeId == loteId)
            .SumAsync(e => (int?)e.CantidadPaquetes) ?? 0;
        Assert.Equal(2, totalPaquetes);
    }

    [Theory]
    [InlineData(TipoMovimientoLoteCafe.Salida)]
    [InlineData(TipoMovimientoLoteCafe.AjusteNegativo)]
    public async Task MovimientoManual_QueAgotaLote_LoDejaAgotadoYEntradaLoReactiva(
        TipoMovimientoLoteCafe tipoMovimiento)
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, $"movimiento-{tipoMovimiento}@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var loteId = await CreateLoteWithStockAsync(
            client,
            factory,
            catalogs,
            $"LOTE-MOV-{tipoMovimiento}",
            cantidadTotal: 3);

        var salidaResponse = await client.PostAsJsonAsync(
            $"/api/v1/inventario/lotes/{loteId}/movimientos",
            new
            {
                tipoMovimiento = (int)tipoMovimiento,
                presentacionCafeId = catalogs.Presentacion250Id,
                tipoCafeId = catalogs.TipoGranoId,
                cantidadPaquetes = 3,
                referencia = (string?)null,
                observacion = tipoMovimiento == TipoMovimientoLoteCafe.AjusteNegativo
                    ? "Merma que agota el lote"
                    : (string?)null,
            });
        Assert.Equal(HttpStatusCode.Created, salidaResponse.StatusCode);

        var loteAgotado = await GetLotePersistidoAsync(factory, loteId);
        Assert.Equal(EstadoLoteCafe.Agotado, loteAgotado.Estado);

        var entradaResponse = await client.PostAsJsonAsync(
            $"/api/v1/inventario/lotes/{loteId}/movimientos",
            new
            {
                tipoMovimiento = (int)TipoMovimientoLoteCafe.Ingreso,
                presentacionCafeId = catalogs.Presentacion250Id,
                tipoCafeId = catalogs.TipoGranoId,
                cantidadPaquetes = 2,
                referencia = (string?)null,
                observacion = (string?)null,
            });
        Assert.Equal(HttpStatusCode.Created, entradaResponse.StatusCode);

        var loteReactivado = await GetLotePersistidoAsync(factory, loteId);
        Assert.Equal(EstadoLoteCafe.Activo, loteReactivado.Estado);
        var detalle = await client.GetFromJsonAsync<LoteCafeDetalleDto>(
            $"/api/v1/inventario/lotes/{loteId}");
        Assert.NotNull(detalle);
        Assert.Equal(2, detalle!.TotalPaquetes);
        Assert.Equal(EstadoLoteCafe.Activo, detalle.Estado);
    }

    private static async Task<HttpClient> CreateClientAsync(
        ProyectoCafeApiFactory factory,
        string email)
    {
        await factory.SeedUserWithPermissionsAsync(email, Permissions);
        return await factory.CreateAuthenticatedClientAsync(email);
    }

    private static async Task<int> CreateLoteWithStockAsync(
        HttpClient client,
        ProyectoCafeApiFactory factory,
        (int Presentacion250Id, int Presentacion454Id, int TipoGranoId, int TipoMolidoId, int VariedadCafeId, int TipoTuesteCafeId, int TipoCompraCafeId) catalogs,
        string codigoLote,
        int cantidadTotal)
    {
        var compra = await factory.SeedCompraCafeConSaldoAsync();
        var loteResponse = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote,
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            observacion = "Lote de prueba de estado",
            tipoTuesteCafeId = compra.TipoTuesteCafeId,
            consumos = new[] { new { compraCafeId = compra.CompraCafeId, pesoKg = 1m } },
            ingresos = new[]
            {
                new
                {
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    cantidadPaquetes = 1,
                },
            },
        });
        Assert.Equal(HttpStatusCode.Created, loteResponse.StatusCode);
        var loteId = (await loteResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["loteCafeId"];

        var cantidadExtra = cantidadTotal - 1;
        if (cantidadExtra > 0)
        {
            var movimientoResponse = await client.PostAsJsonAsync(
                $"/api/v1/inventario/lotes/{loteId}/movimientos",
                new
                {
                    tipoMovimiento = (int)TipoMovimientoLoteCafe.Ingreso,
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    cantidadPaquetes = cantidadExtra,
                    referencia = (string?)null,
                    observacion = (string?)null,
                });
            Assert.Equal(HttpStatusCode.Created, movimientoResponse.StatusCode);
        }

        return loteId;
    }

    private static async Task<int> CreatePrecioAsync(HttpClient client, int presentacionCafeId)
    {
        var precioResponse = await client.PostAsJsonAsync("/api/v1/ventas/precios", new
        {
            nombre = "Publico",
            presentacionCafeId,
            precio = 20000m,
            estado = EstadoCatalogoCafe.Activo,
        });
        Assert.Equal(HttpStatusCode.Created, precioResponse.StatusCode);
        return (await precioResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["precioVentaId"];
    }

    private static Task<HttpResponseMessage> CreateVentaAsync(
        HttpClient client,
        int loteId,
        (int Presentacion250Id, int Presentacion454Id, int TipoGranoId, int TipoMolidoId, int VariedadCafeId, int TipoTuesteCafeId, int TipoCompraCafeId) catalogs,
        int precioId,
        int cantidadPaquetes) =>
        client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            clienteId = (int?)null,
            fechaVenta = (DateTime?)null,
            observacion = (string?)null,
            detalles = new[]
            {
                new
                {
                    loteCafeId = loteId,
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    precioVentaId = precioId,
                    cantidadPaquetes,
                },
            },
        });

    private static async Task<LoteCafeTerminado> GetLotePersistidoAsync(
        ProyectoCafeApiFactory factory,
        int loteId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        return await db.LotesCafeTerminado
            .AsNoTracking()
            .SingleAsync(l => l.LoteCafeId == loteId);
    }
}
