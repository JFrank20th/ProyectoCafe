using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class RentabilidadSimulacionTests
{
    [Fact]
    public async Task SimulacionSeccion68_RespetaAjustesYNoEscribeDatos()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        await RentabilidadTestData.SeedVentasEjemploAsync(db, seed);

        var antes = await SnapshotAsync(db);

        var resultado = await RentabilidadTestData.CreateService(db).SimularAsync(
            new SimulacionRequest
            {
                AjustePrecioPorcentaje = 10m,
                AjusteCostoPorcentaje = 5m,
                AjusteVolumenPorcentaje = 0m,
            },
            default);

        Assert.True(resultado.IsSuccess);
        var response = resultado.Value!;

        Assert.Equal(1_425_000m, response.Actual.Ingresos);
        Assert.Equal(495_884.55m, response.Actual.CostoVendido);
        Assert.Equal(71_250m, response.Actual.Comision);
        Assert.Equal(857_865.45m, response.Actual.UtilidadNeta);

        Assert.Equal(1_567_500m, response.Simulado.Ingresos);
        Assert.Equal(507_357.68m, response.Simulado.CostoVendido);
        Assert.Equal(78_375m, response.Simulado.Comision);
        Assert.Equal(1_060_142.32m, response.Simulado.UtilidadBruta);
        Assert.Equal(981_767.32m, response.Simulado.UtilidadNeta);
        Assert.Equal(
            CosteoReglas.RedondearPorcentaje(
                response.Simulado.UtilidadNeta / response.Simulado.Ingresos * 100m),
            response.Simulado.MargenNeto);

        var lote = Assert.Single(response.Lotes);
        Assert.Equal(seed.Lote.LoteCafeId, lote.LoteCafeId);
        Assert.Equal(
            response.Simulado.Ingresos,
            CosteoReglas.RedondearMoneda(response.Lotes.Sum(l => l.Simulado.Ingresos)));
        Assert.Equal(
            response.Simulado.UtilidadNeta,
            CosteoReglas.RedondearMoneda(response.Lotes.Sum(l => l.Simulado.UtilidadNeta)));

        var despues = await SnapshotAsync(db);
        Assert.Equal(antes, despues);
    }

    [Fact]
    public async Task SimulacionVolumen_EscalaIngresosCostoYComision()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        await RentabilidadTestData.SeedVentasEjemploAsync(db, seed);

        var response = (await RentabilidadTestData.CreateService(db).SimularAsync(
            new SimulacionRequest
            {
                AjusteVolumenPorcentaje = 10m,
            },
            default)).Value!;

        Assert.Equal(1_567_500m, response.Simulado.Ingresos);
        Assert.Equal(545_473.01m, response.Simulado.CostoVendido);
        Assert.Equal(78_375m, response.Simulado.Comision);
        Assert.Equal(10m, response.AjusteVolumenPorcentaje);
        Assert.False(response.IncluyeInventarioDisponible);
    }

    [Fact]
    public async Task SimulacionInventario_IncluyeUtilidadProyectadaDelStock()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        await RentabilidadTestData.SeedVentasEjemploAsync(db, seed);

        var response = (await RentabilidadTestData.CreateService(db).SimularAsync(
            new SimulacionRequest
            {
                IncluirInventarioDisponible = true,
            },
            default)).Value!;

        Assert.True(response.IncluyeInventarioDisponible);
        Assert.Equal(1_425_000m, response.Actual.Ingresos);
        Assert.Equal(857_865.45m, response.Actual.UtilidadNeta);

        Assert.Equal(2_373_000m, response.Simulado.Ingresos);
        Assert.Equal(826_405.21m, response.Simulado.CostoVendido);
        Assert.Equal(71_250m, response.Simulado.Comision);
        Assert.Equal(1_475_344.79m, response.Simulado.UtilidadNeta);
    }

    [Fact]
    public async Task SimulacionPorLote_DevuelveSoloElLoteSolicitado()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        await RentabilidadTestData.SeedVentasEjemploAsync(db, seed);

        var response = (await RentabilidadTestData.CreateService(db).SimularAsync(
            new SimulacionRequest
            {
                AjustePrecioPorcentaje = 5m,
                LoteCafeId = seed.Lote.LoteCafeId,
            },
            default)).Value!;

        Assert.Single(response.Lotes);
        Assert.Equal(
            seed.Lote.LoteCafeId,
            response.Lotes[0].LoteCafeId);
        Assert.Equal(1_496_250m, response.Simulado.Ingresos);
    }

    [Fact]
    public async Task Simulacion_LoteInexistenteDevuelveNoEncontrado()
    {
        await using var db = CreateDbContext();
        await RentabilidadTestData.SeedEjemploAsync(db);

        var resultado = await RentabilidadTestData.CreateService(db).SimularAsync(
            new SimulacionRequest { LoteCafeId = 999_999 },
            default);

        Assert.False(resultado.IsSuccess);
        Assert.Equal(Application.Common.OperationStatus.NotFound, resultado.Status);
    }

    [Fact]
    public async Task Simulacion_AjusteMenorAlCienPorCientoEsInvalido()
    {
        await using var db = CreateDbContext();
        await RentabilidadTestData.SeedEjemploAsync(db);

        var resultado = await RentabilidadTestData.CreateService(db).SimularAsync(
            new SimulacionRequest { AjustePrecioPorcentaje = -101m },
            default);

        Assert.False(resultado.IsSuccess);
        Assert.Equal(Application.Common.OperationStatus.ValidationFailed, resultado.Status);
        Assert.Contains("AjustePrecioPorcentaje", resultado.Errors.Keys);
    }

    private static async Task<(int Ventas, int Detalles, int Costos, int Comisiones, decimal Montos)>
        SnapshotAsync(ProyectoCafeDbContext db) =>
        (
            await db.Ventas.CountAsync(),
            await db.VentaDetalles.CountAsync(),
            await db.CostosLote.CountAsync(),
            await db.ComisionesVenta.CountAsync(),
            await db.CostosLote.SumAsync(c => c.Monto));

    private static ProyectoCafeDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseInMemoryDatabase($"rentabilidad-simulacion-{Guid.NewGuid():N}")
            .Options;

        return new ProyectoCafeDbContext(options);
    }
}
