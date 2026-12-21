using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class RentabilidadEndpointTests
{
    [Fact]
    public async Task Endpoints_RequierenPermisoCostosRentabilidad()
    {
        await using var factory = new ProyectoCafeApiFactory();
        var escenario = await SeedEscenarioAsync(factory);

        await factory.SeedUserWithPermissionsAsync(
            "rentabilidad-lotes@test.local",
            (Permissions.Modulos.CostosLotes, Permissions.Actions.Ver));
        using var sinPermiso = await factory.CreateAuthenticatedClientAsync(
            "rentabilidad-lotes@test.local");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await sinPermiso.GetAsync(
                $"/api/v1/costos/lotes/{escenario.LoteCafeId}/rentabilidad")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await sinPermiso.GetAsync(
                "/api/v1/costos/rentabilidad/resumen")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await sinPermiso.PostAsJsonAsync(
                "/api/v1/costos/rentabilidad/simulacion",
                new { ajustePrecioPorcentaje = 5m })).StatusCode);

        await factory.SeedUserWithPermissionsAsync(
            "rentabilidad-ver@test.local",
            (Permissions.Modulos.CostosRentabilidad, Permissions.Actions.Ver));
        using var conPermiso = await factory.CreateAuthenticatedClientAsync(
            "rentabilidad-ver@test.local");

        Assert.Equal(
            HttpStatusCode.OK,
            (await conPermiso.GetAsync(
                $"/api/v1/costos/lotes/{escenario.LoteCafeId}/rentabilidad")).StatusCode);
        Assert.Equal(
            HttpStatusCode.OK,
            (await conPermiso.GetAsync(
                "/api/v1/costos/rentabilidad/resumen?periodo=2026-11")).StatusCode);
        Assert.Equal(
            HttpStatusCode.OK,
            (await conPermiso.PostAsJsonAsync(
                "/api/v1/costos/rentabilidad/simulacion",
                new { ajustePrecioPorcentaje = 5m })).StatusCode);
    }

    [Fact]
    public async Task Contrato_RentabilidadResumenYSimulacion()
    {
        await using var factory = new ProyectoCafeApiFactory();
        var escenario = await SeedEscenarioAsync(factory);
        await factory.SeedUserWithPermissionsAsync(
            "rentabilidad-contrato@test.local",
            (Permissions.Modulos.CostosRentabilidad, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync(
            "rentabilidad-contrato@test.local");

        var lote = await client.GetFromJsonAsync<RentabilidadLoteDto>(
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/rentabilidad");
        Assert.NotNull(lote);
        Assert.Equal(escenario.LoteCafeId, lote!.LoteCafeId);
        Assert.Equal(1_425_000m, lote.Ingresos);
        Assert.Equal(494_258.13m, lote.CostoVendido);
        Assert.Equal(71_250m, lote.ComisionAsignada);
        Assert.Equal(859_491.87m, lote.UtilidadNeta);
        Assert.Equal(60.3152m, lote.MargenNeto);
        Assert.Equal(3, lote.Presentaciones.Count);
        Assert.Equal(3, lote.Ventas.Count);
        Assert.NotEmpty(lote.Pareto);

        var resumen = await client.GetFromJsonAsync<RentabilidadResumenDto>(
            "/api/v1/costos/rentabilidad/resumen?periodo=2026-11");
        Assert.NotNull(resumen);
        Assert.Equal(1_425_000m, resumen!.Kpis.Ingresos);
        Assert.Equal(859_491.87m, resumen.Kpis.UtilidadNeta);
        Assert.Equal(100m, resumen.CoberturaPorcentaje);
        Assert.Single(resumen.TopLotes);
        Assert.Equal(3, resumen.TopPresentaciones.Count);

        var antes = await ContarEscrituraAsync(factory);
        var simulacionHttp = await client.PostAsJsonAsync(
            "/api/v1/costos/rentabilidad/simulacion",
            new
            {
                ajustePrecioPorcentaje = 10m,
                ajusteCostoPorcentaje = 5m,
                ajusteVolumenPorcentaje = 0m,
                loteCafeId = escenario.LoteCafeId,
            });
        simulacionHttp.EnsureSuccessStatusCode();
        var simulacion = await simulacionHttp.Content.ReadFromJsonAsync<SimulacionResponse>();
        Assert.NotNull(simulacion);
        Assert.Equal(1_567_500m, simulacion!.Simulado.Ingresos);
        Assert.Equal(78_375m, simulacion.Simulado.Comision);
        Assert.Equal(escenario.LoteCafeId, Assert.Single(simulacion.Lotes).LoteCafeId);
        Assert.Equal(antes, await ContarEscrituraAsync(factory));
    }

    [Fact]
    public async Task Contrato_ResumenIncluyeLotesSinVentasSoloConElParametro()
    {
        await using var factory = new ProyectoCafeApiFactory();
        var escenario = await SeedEscenarioAsync(factory);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            await RentabilidadTestData.SeedLoteConMateriaPrimaAsync(
                db,
                "P666",
                new DateTime(2026, 11, 15));
        }

        await factory.SeedUserWithPermissionsAsync(
            "rentabilidad-sin-ventas@test.local",
            (Permissions.Modulos.CostosRentabilidad, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync(
            "rentabilidad-sin-ventas@test.local");

        var porDefecto = await client.GetFromJsonAsync<RentabilidadResumenDto>(
            "/api/v1/costos/rentabilidad/resumen");
        Assert.NotNull(porDefecto);
        Assert.Single(porDefecto!.TopLotes);
        Assert.Equal(escenario.LoteCafeId, porDefecto.TopLotes[0].LoteCafeId);

        var conSinVentas = await client.GetFromJsonAsync<RentabilidadResumenDto>(
            "/api/v1/costos/rentabilidad/resumen?incluirSinVentas=true");
        Assert.NotNull(conSinVentas);
        Assert.Equal(2, conSinVentas!.TopLotes.Count);
        Assert.Contains(conSinVentas.TopLotes, l => l.CodigoLote == "P666");
    }

    [Fact]
    public async Task Contrato_PeriodoInvalidoDevuelve400()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await SeedEscenarioAsync(factory);
        await factory.SeedUserWithPermissionsAsync(
            "rentabilidad-periodo@test.local",
            (Permissions.Modulos.CostosRentabilidad, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync(
            "rentabilidad-periodo@test.local");

        var response = await client.GetAsync(
            "/api/v1/costos/rentabilidad/resumen?periodo=invalido");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Contrato_LoteInexistenteDevuelve404()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "rentabilidad-404@test.local",
            (Permissions.Modulos.CostosRentabilidad, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync(
            "rentabilidad-404@test.local");

        var response = await client.GetAsync(
            "/api/v1/costos/lotes/999999/rentabilidad");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task<int> LoteCafeIdSeedAsync(
        ProyectoCafeApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        await RentabilidadTestData.SeedVentasEjemploAsync(db, seed);
        return seed.Lote.LoteCafeId;
    }

    private static async Task<Escenario> SeedEscenarioAsync(
        ProyectoCafeApiFactory factory)
    {
        var loteCafeId = await LoteCafeIdSeedAsync(factory);
        return new Escenario(loteCafeId);
    }

    private static async Task<(int Ventas, int Costos, int Comisiones, decimal Monto)>
        ContarEscrituraAsync(ProyectoCafeApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        return (
            await db.Ventas.CountAsync(),
            await db.CostosLote.CountAsync(),
            await db.ComisionesVenta.CountAsync(),
            await db.CostosLote.SumAsync(c => c.Monto));
    }

    private sealed record Escenario(int LoteCafeId);
}
