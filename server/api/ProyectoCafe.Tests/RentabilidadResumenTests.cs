using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Infrastructure.Repositories;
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

    [Fact]
    public async Task Resumen_VentaMixtaYSoloObsequio_SeparaUnidadesYValorDeLista()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        var loteId = seed.Lote.LoteCafeId;
        var costo250 = await RentabilidadTestData.ObtenerCostoUnitarioAsync(
            db, loteId, seed.Presentacion250.PresentacionCafeId, seed.TipoCafe.TipoCafeId);

        await RentabilidadTestData.CrearVentaMixtaAsync(
            db,
            loteId,
            seed.Presentacion250.PresentacionCafeId,
            seed.TipoCafe.TipoCafeId,
            cantidadPagada: 10,
            precioUnitario: 9_000m,
            cantidadObsequio: 2,
            precioReferenciaObsequio: 9_000m,
            costoUnitarioProduccion: costo250);
        await RentabilidadTestData.CrearVentaAsync(
            db,
            loteId,
            seed.Presentacion250.PresentacionCafeId,
            seed.TipoCafe.TipoCafeId,
            3,
            9_000m,
            costo250,
            esObsequio: true,
            motivoObsequio: "Promoción",
            precioReferenciaUnitario: 9_000m);

        var dto = (await RentabilidadTestData.CreateService(db).GetResumenAsync(
            "2026-11",
            default)).Value!;

        var costoEsperado = CosteoReglas.RedondearMoneda(costo250 * 15m);
        Assert.Equal(90_000m, dto.Kpis.Ingresos);
        Assert.Equal(costoEsperado, dto.Kpis.CostoVendido);
        Assert.Equal(90_000m - costoEsperado, dto.Kpis.UtilidadBruta);
        Assert.Equal(10, dto.UnidadesVendidas);
        Assert.Equal(5, dto.UnidadesObsequiadas);
        Assert.Equal(45_000m, dto.ValorListaObsequiado);
        Assert.NotNull(dto.Kpis.MargenBruto);
        Assert.NotNull(dto.Kpis.MargenNeto);

        var lote = Assert.Single(dto.TopLotes);
        Assert.Equal(10, lote.UnidadesVendidas);
        Assert.Equal(5, lote.UnidadesObsequiadas);
        Assert.Equal(45_000m, lote.ValorListaObsequiado);
        Assert.Equal(90_000m, lote.Ingresos);

        var presentacion = Assert.Single(
            dto.TopPresentaciones,
            p => p.PresentacionCafeId == seed.Presentacion250.PresentacionCafeId);
        Assert.Equal(10, presentacion.UnidadesVendidas);
        Assert.Equal(5, presentacion.UnidadesObsequiadas);
        Assert.Equal(45_000m, presentacion.ValorListaObsequiado);
        Assert.Equal(90_000m, presentacion.Ingresos);
    }

    [Fact]
    public async Task Resumen_SoloObsequios_MargenesNulosYCostoReal()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        var loteId = seed.Lote.LoteCafeId;
        var costo250 = await RentabilidadTestData.ObtenerCostoUnitarioAsync(
            db, loteId, seed.Presentacion250.PresentacionCafeId, seed.TipoCafe.TipoCafeId);

        await RentabilidadTestData.CrearVentaAsync(
            db,
            loteId,
            seed.Presentacion250.PresentacionCafeId,
            seed.TipoCafe.TipoCafeId,
            4,
            9_000m,
            costo250,
            esObsequio: true,
            motivoObsequio: "Cortesía",
            precioReferenciaUnitario: 9_000m);

        var dto = (await RentabilidadTestData.CreateService(db).GetResumenAsync(
            "2026-11",
            default)).Value!;

        var costoEsperado = CosteoReglas.RedondearMoneda(costo250 * 4m);
        Assert.Equal(0m, dto.Kpis.Ingresos);
        Assert.Equal(costoEsperado, dto.Kpis.CostoVendido);
        Assert.Equal(-costoEsperado, dto.Kpis.UtilidadBruta);
        Assert.Null(dto.Kpis.MargenBruto);
        Assert.Null(dto.Kpis.MargenNeto);
        Assert.Equal(0, dto.UnidadesVendidas);
        Assert.Equal(4, dto.UnidadesObsequiadas);
        Assert.Equal(36_000m, dto.ValorListaObsequiado);

        var lote = Assert.Single(dto.TopLotes);
        Assert.Equal(0, lote.UnidadesVendidas);
        Assert.Equal(4, lote.UnidadesObsequiadas);
        Assert.Equal(36_000m, lote.ValorListaObsequiado);
        Assert.Equal(0m, lote.Ingresos);
        Assert.Null(lote.MargenNeto);

        var presentacion = Assert.Single(
            dto.TopPresentaciones,
            p => p.PresentacionCafeId == seed.Presentacion250.PresentacionCafeId);
        Assert.Equal(0, presentacion.UnidadesVendidas);
        Assert.Equal(4, presentacion.UnidadesObsequiadas);
        Assert.Equal(36_000m, presentacion.ValorListaObsequiado);
        Assert.Null(presentacion.MargenNeto);
    }

    [Fact]
    public async Task ResumenYParticipaciones_UsanIngresoNetoEnDescuentoPorLineaYPrecioPromedioSku()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        var loteId = seed.Lote.LoteCafeId;
        var costo250 = await RentabilidadTestData.ObtenerCostoUnitarioAsync(
            db, loteId, seed.Presentacion250.PresentacionCafeId, seed.TipoCafe.TipoCafeId);
        var costo454 = await RentabilidadTestData.ObtenerCostoUnitarioAsync(
            db, loteId, seed.Presentacion454.PresentacionCafeId, seed.TipoCafe.TipoCafeId);

        await RentabilidadTestData.CrearVentaConLineasAsync(
            db,
            loteId,
            [
                new LineaVentaDescuentoSeed(
                    seed.Presentacion250.PresentacionCafeId,
                    seed.TipoCafe.TipoCafeId,
                    10,
                    9_000m,
                    15_000m,
                    costo250),
                new LineaVentaDescuentoSeed(
                    seed.Presentacion454.PresentacionCafeId,
                    seed.TipoCafe.TipoCafeId,
                    5,
                    16_000m,
                    0m,
                    costo454),
            ],
            modalidad: ModalidadComision.PorcentajeVenta,
            valorComision: 5m);

        var servicio = RentabilidadTestData.CreateService(db);
        var resumen = (await servicio.GetResumenAsync("2026-11", default)).Value!;

        Assert.Equal(155_000m, resumen.Kpis.Ingresos);
        Assert.Equal(7_750m, resumen.Kpis.Comision);
        Assert.Equal(155_000m, Assert.Single(resumen.Series).Ingresos);
        var lote = Assert.Single(resumen.TopLotes);
        Assert.Equal(155_000m, lote.Ingresos);
        var top250 = Assert.Single(
            resumen.TopPresentaciones,
            p => p.PresentacionCafeId == seed.Presentacion250.PresentacionCafeId);
        var top454 = Assert.Single(
            resumen.TopPresentaciones,
            p => p.PresentacionCafeId == seed.Presentacion454.PresentacionCafeId);
        Assert.Equal(75_000m, top250.Ingresos);
        Assert.Equal(80_000m, top454.Ingresos);

        var repositorio = new RentabilidadRepository(db);
        var filtro = new RentabilidadFiltro
        {
            FechaInicioCosteo = RentabilidadTestData.FechaInicioCosteo,
        };
        var participacionVenta = Assert.Single(
            await repositorio.ListParticipacionesVentaAsync(filtro, default));
        Assert.Equal(155_000m, participacionVenta.SubtotalLote);
        Assert.Equal(155_000m, participacionVenta.VentaTotal);

        var participacionesPresentacion =
            await repositorio.ListParticipacionesPresentacionAsync(filtro, default);
        Assert.Equal(2, participacionesPresentacion.Count);
        Assert.Equal(
            75_000m,
            participacionesPresentacion.Single(p =>
                p.PresentacionCafeId == seed.Presentacion250.PresentacionCafeId).Subtotal);
        Assert.Equal(
            80_000m,
            participacionesPresentacion.Single(p =>
                p.PresentacionCafeId == seed.Presentacion454.PresentacionCafeId).Subtotal);

        var lineas = await repositorio.ListVentasLineasAsync(
            loteId,
            null,
            null,
            default);
        Assert.Equal(
            75_000m,
            lineas.Single(l =>
                l.PresentacionCafeId == seed.Presentacion250.PresentacionCafeId).Subtotal);
        Assert.Equal(
            80_000m,
            lineas.Single(l =>
                l.PresentacionCafeId == seed.Presentacion454.PresentacionCafeId).Subtotal);

        var precios = await repositorio.ListPreciosPromedioSkuAsync([loteId], default);
        var precio250 = Assert.Single(
            precios,
            p => p.PresentacionCafeId == seed.Presentacion250.PresentacionCafeId);
        var precio454 = Assert.Single(
            precios,
            p => p.PresentacionCafeId == seed.Presentacion454.PresentacionCafeId);
        Assert.Equal(75_000m, precio250.Ingresos);
        Assert.Equal(10, precio250.Unidades);
        Assert.Equal(80_000m, precio454.Ingresos);
        Assert.Equal(5, precio454.Unidades);

        var simulacion = (await servicio.SimularAsync(
            new SimulacionRequest { IncluirInventarioDisponible = true },
            default)).Value!;
        Assert.Equal(155_000m, simulacion.Actual.Ingresos);
        Assert.Equal(2_058_500m, simulacion.Simulado.Ingresos);
    }

    private static ProyectoCafeDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseInMemoryDatabase($"rentabilidad-resumen-{Guid.NewGuid():N}")
            .Options;

        return new ProyectoCafeDbContext(options);
    }
}
