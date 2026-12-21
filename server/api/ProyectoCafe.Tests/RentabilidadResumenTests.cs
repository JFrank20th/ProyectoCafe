using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class RentabilidadResumenTests
{
    [Fact]
    public async Task Resumen_CuadraKpisSeriesParetoYRankings()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        await RentabilidadTestData.SeedVentasEjemploAsync(db, seed);

        var resultado = await RentabilidadTestData.CreateService(db).GetResumenAsync(
            "2026-11",
            default);

        Assert.True(resultado.IsSuccess);
        var dto = resultado.Value!;

        Assert.Equal("2026-11", dto.Periodo.Etiqueta);
        Assert.Equal(1_425_000m, dto.Kpis.Ingresos);
        Assert.Equal(494_258.13m, dto.Kpis.CostoVendido);
        Assert.Equal(71_250m, dto.Kpis.Comision);
        Assert.Equal(930_741.87m, dto.Kpis.UtilidadBruta);
        Assert.Equal(859_491.87m, dto.Kpis.UtilidadNeta);
        Assert.Equal(60.3152m, dto.Kpis.MargenNeto);
        Assert.Equal(1, dto.Kpis.LotesAnalizados);
        Assert.Equal(0, dto.Kpis.LotesConCosteoPendiente);
        Assert.Equal(3, dto.LineasVenta);
        Assert.Equal(3, dto.LineasConCosto);
        Assert.Equal(100m, dto.CoberturaPorcentaje);

        var serie = Assert.Single(dto.Series);
        Assert.Equal(2026, serie.Anio);
        Assert.Equal(11, serie.Mes);
        Assert.Equal(1_425_000m, serie.Ingresos);
        Assert.Equal(60.3152m, serie.MargenNeto);

        var lote = Assert.Single(dto.TopLotes);
        Assert.Equal(seed.Lote.LoteCafeId, lote.LoteCafeId);
        Assert.Equal(196, lote.UnidadesProducidas);
        Assert.Equal(121, lote.UnidadesVendidas);
        Assert.Equal(75, lote.UnidadesDisponibles);
        Assert.Equal(EstadoCosteoLote.Real, lote.EstadoCosteo);
        Assert.Equal(859_491.87m, lote.UtilidadNeta);

        Assert.Equal(3, dto.TopPresentaciones.Count);
        Assert.Equal(720_000m, dto.TopPresentaciones.Single(p =>
            p.PresentacionCafeId == seed.Presentacion250.PresentacionCafeId).Ingresos);
        Assert.Equal(7, dto.Pareto.Count);
        Assert.Equal(826_406m, dto.Pareto.Sum(p => p.Monto));
        Assert.Empty(dto.Advertencias);
    }

    [Fact]
    public async Task Resumen_ExcluyeLotesAnterioresAFechaInicioCosteoEInformaCobertura()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        await RentabilidadTestData.SeedVentasEjemploAsync(db, seed);

        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "HIS-RES", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "HIS-RES-T");
        var historico = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-HISTORICO-RESUMEN",
            new DateTime(2025, 12, 1),
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 20)]);
        await RentabilidadTestData.CrearVentaAsync(
            db,
            historico.Lote.LoteCafeId,
            presentacion.PresentacionCafeId,
            tipo.TipoCafeId,
            10,
            9_000m,
            null,
            fechaVenta: new DateTime(2025, 12, 15));

        var dto = (await RentabilidadTestData.CreateService(db).GetResumenAsync(
            null,
            default)).Value!;

        Assert.Equal(1_425_000m, dto.Kpis.Ingresos);
        Assert.Equal(1, dto.Kpis.LotesAnalizados);
        Assert.DoesNotContain(dto.TopLotes, l => l.LoteCafeId == historico.Lote.LoteCafeId);

        var septiembre = (await RentabilidadTestData.CreateService(db).GetResumenAsync(
            "2025-12",
            default)).Value!;
        Assert.Equal(0m, septiembre.Kpis.Ingresos);
        Assert.Equal(0m, septiembre.CoberturaPorcentaje);
        Assert.Empty(septiembre.TopLotes);
    }

    [Fact]
    public async Task Resumen_IncluirSinVentasAgregaLotesCosteablesSinVentas()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        await RentabilidadTestData.SeedVentasEjemploAsync(db, seed);
        var sinVentas = await RentabilidadTestData.SeedLoteConMateriaPrimaAsync(
            db,
            "LOTE-SIN-VENTAS",
            cantidadPaquetes: 20);

        var porDefecto = (await RentabilidadTestData.CreateService(db).GetResumenAsync(
            null,
            default)).Value!;
        Assert.Single(porDefecto.TopLotes);
        Assert.DoesNotContain(
            porDefecto.TopLotes,
            l => l.LoteCafeId == sinVentas.Lote.LoteCafeId);

        var conSinVentas = (await RentabilidadTestData.CreateService(db).GetResumenAsync(
            null,
            default,
            incluirSinVentas: true)).Value!;
        Assert.Equal(2, conSinVentas.TopLotes.Count);
        var lote = Assert.Single(
            conSinVentas.TopLotes,
            l => l.LoteCafeId == sinVentas.Lote.LoteCafeId);
        Assert.Equal("LOTE-SIN-VENTAS", lote.CodigoLote);
        Assert.Equal(0m, lote.Ingresos);
        Assert.Equal(0m, lote.CostoVendido);
        Assert.Equal(0m, lote.Comision);
        Assert.Equal(0m, lote.UtilidadNeta);
        Assert.Null(lote.MargenNeto);
        Assert.Equal(0, lote.UnidadesVendidas);
        Assert.Equal(20, lote.UnidadesProducidas);
        Assert.Equal(20, lote.UnidadesDisponibles);
        Assert.Equal(5m, lote.KgProducidos);
        Assert.True(lote.CostoPorKg > 0m);
        Assert.NotEqual(EstadoCosteoLote.SinCosteo, lote.EstadoCosteo);
    }

    [Fact]
    public async Task Resumen_SinParametrosConfigurados_NoEmiteAvisoDeValoresPorDefecto()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        await RentabilidadTestData.SeedVentasEjemploAsync(db, seed);
        var parametros = await db.ParametrosCosteo.ToListAsync();
        db.ParametrosCosteo.RemoveRange(parametros);
        await db.SaveChangesAsync();

        var resultado = await RentabilidadTestData.CreateService(db).GetResumenAsync(
            "2026-11",
            default);

        Assert.True(resultado.IsSuccess);
        var dto = resultado.Value!;
        Assert.DoesNotContain(
            dto.Advertencias,
            a => a.Contains("parámetros de costeo", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(
            dto.Advertencias,
            a => a.Contains("valores por defecto", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(1_425_000m, dto.Kpis.Ingresos);
        Assert.Equal(859_491.87m, dto.Kpis.UtilidadNeta);
        Assert.Equal(1, dto.Kpis.LotesAnalizados);
    }

    [Fact]
    public async Task Resumen_PeriodoInvalidoDevuelveValidacion()
    {
        await using var db = CreateDbContext();
        await RentabilidadTestData.SeedEjemploAsync(db);

        var resultado = await RentabilidadTestData.CreateService(db).GetResumenAsync(
            "no-es-un-periodo",
            default);

        Assert.False(resultado.IsSuccess);
        Assert.Equal(OperationStatus.ValidationFailed, resultado.Status);
        Assert.Contains("periodo", resultado.Errors.Keys);
    }

    private static ProyectoCafeDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseInMemoryDatabase($"rentabilidad-resumen-{Guid.NewGuid():N}")
            .Options;

        return new ProyectoCafeDbContext(options);
    }
}
