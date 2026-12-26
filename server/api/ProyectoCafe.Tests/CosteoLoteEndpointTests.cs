using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class CosteoLoteEndpointTests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    public CosteoLoteEndpointTests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }
    [Fact]
    public async Task CosteoLote_ContratoYPermisos()
    {
        var factory = Factory;
        var loteId = await SeedEscenarioAsync(factory);

        await factory.SeedUserWithPermissionsAsync(
            "costeo-ver@test.local",
            (Permissions.Modulos.CostosLotes, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync(
            "costeo-ver@test.local");

        var response = await client.GetAsync(
            $"/api/v1/costos/lotes/{loteId}/costeo");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<CosteoLoteDto>();
        Assert.NotNull(dto);
        Assert.Equal(loteId, dto!.LoteCafeId);
        Assert.Equal("LOTE-COSTEO-ENDPOINT", dto.CodigoLote);
        Assert.Equal(EstadoCosteoLote.Real, dto.EstadoCosteo);
        Assert.Equal(100_000m, dto.CostoMateriaPrima);
        Assert.Equal(7_500m, dto.CostoGastosAdicionales);
        Assert.Equal(107_500m, dto.CostoTotal);
        Assert.Equal(5m, dto.KgProducidos);
        Assert.NotEmpty(dto.Conceptos);
        var presentacion = Assert.Single(dto.Presentaciones);
        Assert.Equal(20, presentacion.Producidas);
        Assert.Equal(20, presentacion.Disponibles);
        Assert.NotNull(presentacion.CostoUnitario);
        Assert.Equal(5_375m, presentacion.CostoUnitario!.Value);

        await factory.SeedUserWithPermissionsAsync("costeo-sin-permiso@test.local");
        using var sinPermiso = await factory.CreateAuthenticatedClientAsync(
            "costeo-sin-permiso@test.local");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await sinPermiso.GetAsync(
                $"/api/v1/costos/lotes/{loteId}/costeo")).StatusCode);

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.GetAsync(
                "/api/v1/costos/lotes/999999/costeo")).StatusCode);
    }

    private static async Task<int> SeedEscenarioAsync(ProyectoCafeApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();

        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-COSTEO-ENDPOINT",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 20)]);

        var service = scope.ServiceProvider.GetRequiredService<CostoLoteService>();
        await service.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);
        var gasto = await service.RegistrarCostoAsync(
            lote.Lote.LoteCafeId,
            new RegistrarCostoLoteRequest
            {
                Concepto = "Tostión",
                Monto = 7_500m,
            },
            null,
            default);
        Assert.True(gasto.IsSuccess);

        return lote.Lote.LoteCafeId;
    }
}
