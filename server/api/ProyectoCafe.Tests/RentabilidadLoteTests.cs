using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class RentabilidadLoteTests
{
    [Fact]
    public async Task EjemploSeccion6_CuadraIngresosCostoComisionUtilidadYMargen()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        var loteId = seed.Lote.LoteCafeId;

        var costo250 = await RentabilidadTestData.ObtenerCostoUnitarioAsync(
            db, loteId, seed.Presentacion250.PresentacionCafeId, seed.TipoCafe.TipoCafeId);
        var costo454 = await RentabilidadTestData.ObtenerCostoUnitarioAsync(
            db, loteId, seed.Presentacion454.PresentacionCafeId, seed.TipoCafe.TipoCafeId);
        var costo2500 = await RentabilidadTestData.ObtenerCostoUnitarioAsync(
            db, loteId, seed.Presentacion2500.PresentacionCafeId, seed.TipoCafe.TipoCafeId);

        await RentabilidadTestData.CrearVentaAsync(
            db, loteId, seed.Presentacion250.PresentacionCafeId, seed.TipoCafe.TipoCafeId,
            80, 9_000m, costo250,
            modalidad: ModalidadComision.PorcentajeVenta, valorComision: 5m);
        await RentabilidadTestData.CrearVentaAsync(
            db, loteId, seed.Presentacion454.PresentacionCafeId, seed.TipoCafe.TipoCafeId,
            40, 16_000m, costo454,
            modalidad: ModalidadComision.PorcentajeVenta, valorComision: 5m);
        await RentabilidadTestData.CrearVentaAsync(
            db, loteId, seed.Presentacion2500.PresentacionCafeId, seed.TipoCafe.TipoCafeId,
            1, 65_000m, costo2500,
            modalidad: ModalidadComision.PorcentajeVenta, valorComision: 5m);

        var servicio = RentabilidadTestData.CreateService(db);
        var resultado = await servicio.GetLoteAsync(loteId, null, default);

        Assert.True(resultado.IsSuccess);
        var dto = resultado.Value!;

        Assert.Equal(1_425_000m, dto.Ingresos);
        Assert.Equal(494_258.13m, dto.CostoVendido);
        Assert.Equal(930_741.87m, dto.UtilidadBruta);
        Assert.Equal(71_250m, dto.ComisionAsignada);
        Assert.Equal(859_491.87m, dto.UtilidadNeta);
        Assert.Equal(60.3152m, dto.MargenNeto);
        Assert.Equal(60.32m, Math.Round(dto.MargenNeto!.Value, 2));
        Assert.Equal(65.3152m, dto.MargenBruto);
        Assert.Equal(100m, dto.CoberturaPorcentaje);
        Assert.Equal(3, dto.LineasVenta);
        Assert.Equal(3, dto.LineasConCosto);
        Assert.Equal(826_406m, dto.CostoProduccionLote);
        Assert.False(dto.EsLoteHistorico);

        Assert.Equal(196, dto.UnidadesProducidas);
        Assert.Equal(121, dto.UnidadesVendidas);
        Assert.Equal(75, dto.UnidadesDisponibles);

        Assert.Equal(332_147.31m, dto.CostoInventarioDisponible);
        Assert.Equal(1_475_344.56m, dto.UtilidadProyectada);

        var p250 = dto.Presentaciones.Single(p =>
            p.PresentacionCafeId == seed.Presentacion250.PresentacionCafeId);
        var p454 = dto.Presentaciones.Single(p =>
            p.PresentacionCafeId == seed.Presentacion454.PresentacionCafeId);
        var p2500 = dto.Presentaciones.Single(p =>
            p.PresentacionCafeId == seed.Presentacion2500.PresentacionCafeId);

        Assert.Equal(43, p250.Disponibles);
        Assert.Equal(31, p454.Disponibles);
        Assert.Equal(1, p2500.Disponibles);
        Assert.Equal(720_000m, p250.Ingresos);
        Assert.Equal(640_000m, p454.Ingresos);
        Assert.Equal(65_000m, p2500.Ingresos);
        Assert.Equal(243_117.60m, p250.CostoVendido);
        Assert.Equal(220_750.80m, p454.CostoVendido);
        Assert.Equal(30_389.73m, p2500.CostoVendido);
        Assert.Equal(7, dto.Pareto.Count);
        Assert.Equal(444_000m, dto.Pareto[0].Monto);
        Assert.Equal(ClaseCostoLote.MateriaPrima, dto.Pareto[0].ClaseCostoLote);
        Assert.Equal("Materia prima", dto.Pareto[0].ConceptoNombre);
        Assert.Equal(826_406m, dto.Pareto.Sum(p => p.Monto));
        Assert.Equal(99.9999m, dto.Pareto[^1].AcumuladoPorcentaje);
    }

    [Fact]
    public async Task VentaCanceladaOAnulada_NoAlteraLosIndicadores()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        var loteId = seed.Lote.LoteCafeId;
        var costo250 = await RentabilidadTestData.ObtenerCostoUnitarioAsync(
            db, loteId, seed.Presentacion250.PresentacionCafeId, seed.TipoCafe.TipoCafeId);

        await RentabilidadTestData.CrearVentaAsync(
            db, loteId, seed.Presentacion250.PresentacionCafeId, seed.TipoCafe.TipoCafeId,
            10, 9_000m, costo250,
            modalidad: ModalidadComision.PorcentajeVenta, valorComision: 5m);
        var cancelada = await RentabilidadTestData.CrearVentaAsync(
            db, loteId, seed.Presentacion250.PresentacionCafeId, seed.TipoCafe.TipoCafeId,
            50, 9_000m, costo250,
            estado: EstadoVenta.Cancelada,
            modalidad: ModalidadComision.PorcentajeVenta, valorComision: 5m);
        var anulada = await RentabilidadTestData.CrearVentaAsync(
            db, loteId, seed.Presentacion250.PresentacionCafeId, seed.TipoCafe.TipoCafeId,
            50, 9_000m, costo250,
            estado: EstadoVenta.Anulada,
            modalidad: ModalidadComision.PorcentajeVenta, valorComision: 5m);

        var servicio = RentabilidadTestData.CreateService(db);
        var dto = (await servicio.GetLoteAsync(loteId, null, default)).Value!;

        Assert.Equal(90_000m, dto.Ingresos);
        Assert.Equal(4_500m, dto.ComisionAsignada);
        Assert.DoesNotContain(dto.Ventas, v => v.VentaId == cancelada.VentaId);
        Assert.DoesNotContain(dto.Ventas, v => v.VentaId == anulada.VentaId);
        Assert.Single(dto.Ventas);
    }

    [Fact]
    public async Task LoteSinCosteo_InformaSinCosteoYCoberturaCeroSinMargen()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, RentabilidadTestData.FechaInicioCosteo);
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-SIN-COSTEO-RENT",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 20)]);

        await RentabilidadTestData.CrearVentaAsync(
            db, lote.Lote.LoteCafeId, presentacion.PresentacionCafeId, tipo.TipoCafeId,
            5, 10_000m, null);

        var dto = (await RentabilidadTestData.CreateService(db).GetLoteAsync(
            lote.Lote.LoteCafeId,
            null,
            default)).Value!;

        Assert.Equal(EstadoCosteoLote.SinCosteo, dto.EstadoCosteo);
        Assert.Equal(50_000m, dto.Ingresos);
        Assert.Equal(0m, dto.CostoVendido);
        Assert.Equal(0m, dto.LineasConCosto);
        Assert.Equal(1, dto.LineasVenta);
        Assert.Equal(0m, dto.CoberturaPorcentaje);
        Assert.Null(dto.MargenBruto);
        Assert.Null(dto.MargenNeto);
        Assert.Contains(dto.Advertencias, a => a.Contains("costo trazable"));
    }

    [Fact]
    public async Task LineaSinCosto_ReduceCoberturaYSinMargen()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        var loteId = seed.Lote.LoteCafeId;
        var costo250 = await RentabilidadTestData.ObtenerCostoUnitarioAsync(
            db, loteId, seed.Presentacion250.PresentacionCafeId, seed.TipoCafe.TipoCafeId);

        await RentabilidadTestData.CrearVentaAsync(
            db, loteId, seed.Presentacion250.PresentacionCafeId, seed.TipoCafe.TipoCafeId,
            10, 9_000m, costo250);
        await RentabilidadTestData.CrearVentaAsync(
            db, loteId, seed.Presentacion250.PresentacionCafeId, seed.TipoCafe.TipoCafeId,
            5, 9_000m, null);

        var dto = (await RentabilidadTestData.CreateService(db).GetLoteAsync(
            loteId,
            null,
            default)).Value!;

        Assert.Equal(2, dto.LineasVenta);
        Assert.Equal(1, dto.LineasConCosto);
        Assert.Equal(50m, dto.CoberturaPorcentaje);
        Assert.Null(dto.MargenNeto);
        Assert.Contains(dto.Ventas, v => !v.TieneCosto);
        var sinCosto = Assert.Single(dto.Ventas, v => !v.TieneCosto);
        Assert.Null(sinCosto.CostoAplicado);
        Assert.Null(sinCosto.CostoAplicadoActualizado);
        Assert.Null(sinCosto.Utilidad);
        Assert.Null(sinCosto.Margen);
        var conCosto = Assert.Single(dto.Ventas, v => v.TieneCosto);
        Assert.NotNull(conCosto.Utilidad);
        Assert.NotNull(conCosto.Margen);
        var presentacion = Assert.Single(
            dto.Presentaciones,
            p => p.PresentacionCafeId == seed.Presentacion250.PresentacionCafeId &&
                 p.TipoCafeId == seed.TipoCafe.TipoCafeId);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(costo250 * 10m),
            presentacion.CostoVendido);
        Assert.Null(presentacion.MargenBruto);
        Assert.Null(presentacion.MargenNeto);
    }

    [Fact]
    public async Task VentaSinCostoConAjuste_CalculaCostoEfectivoUtilidadMargenesYCobertura()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        var loteId = seed.Lote.LoteCafeId;
        var venta = await RentabilidadTestData.CrearVentaAsync(
            db,
            loteId,
            seed.Presentacion250.PresentacionCafeId,
            seed.TipoCafe.TipoCafeId,
            5,
            9_000m,
            null);
        const decimal ajusteMonto = 12_000m;
        await RentabilidadTestData.AgregarAjusteCostoVentaAsync(
            db,
            venta.VentaId,
            ajusteMonto,
            costoUnitarioNuevo: ajusteMonto / 5m);

        var servicio = RentabilidadTestData.CreateService(db);
        var dto = (await servicio.GetLoteAsync(loteId, null, default)).Value!;

        var linea = Assert.Single(dto.Ventas);
        Assert.Null(linea.CostoAplicado);
        Assert.Equal(ajusteMonto, linea.CostoAjustes);
        Assert.Equal(ajusteMonto, linea.CostoAplicadoActualizado);
        Assert.True(linea.TieneCosto);
        var utilidadEsperada = CosteoReglas.RedondearMoneda(45_000m - ajusteMonto);
        Assert.Equal(utilidadEsperada, linea.Utilidad);
        Assert.Equal(
            CosteoReglas.RedondearPorcentaje(utilidadEsperada / 45_000m * 100m),
            linea.Margen);
        Assert.Equal(1, dto.LineasVenta);
        Assert.Equal(1, dto.LineasConCosto);
        Assert.Equal(100m, dto.CoberturaPorcentaje);
        Assert.Equal(ajusteMonto, dto.CostoVendido);
        Assert.Equal(utilidadEsperada, dto.UtilidadBruta);
        Assert.NotNull(dto.MargenBruto);
        Assert.NotNull(dto.MargenNeto);
        Assert.DoesNotContain(dto.Advertencias, a => a.Contains("costo trazable"));

        var presentacion = Assert.Single(
            dto.Presentaciones,
            p => p.PresentacionCafeId == seed.Presentacion250.PresentacionCafeId &&
                 p.TipoCafeId == seed.TipoCafe.TipoCafeId);
        Assert.Equal(ajusteMonto, presentacion.CostoVendido);
        Assert.Equal(utilidadEsperada, presentacion.UtilidadBruta);
        Assert.NotNull(presentacion.MargenBruto);
        Assert.NotNull(presentacion.MargenNeto);

        var resumen = (await servicio.GetResumenAsync("2026-11", default)).Value!;
        Assert.Equal(ajusteMonto, resumen.Kpis.CostoVendido);
        Assert.Equal(utilidadEsperada, resumen.Kpis.UtilidadBruta);
        Assert.Equal(1, resumen.LineasVenta);
        Assert.Equal(1, resumen.LineasConCosto);
        Assert.Equal(100m, resumen.CoberturaPorcentaje);
        Assert.DoesNotContain(resumen.Advertencias, a => a.Contains("costo trazable"));
        var presentacionResumen = Assert.Single(
            resumen.TopPresentaciones,
            p => p.PresentacionCafeId == seed.Presentacion250.PresentacionCafeId &&
                 p.TipoCafeId == seed.TipoCafe.TipoCafeId);
        Assert.Equal(ajusteMonto, presentacionResumen.CostoVendido);
    }

    [Fact]
    public async Task VentaSinCostoSinAjustes_SigueSinCostoEnRentabilidadYResumen()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        var loteId = seed.Lote.LoteCafeId;
        await RentabilidadTestData.CrearVentaAsync(
            db,
            loteId,
            seed.Presentacion250.PresentacionCafeId,
            seed.TipoCafe.TipoCafeId,
            5,
            9_000m,
            null);

        var servicio = RentabilidadTestData.CreateService(db);
        var dto = (await servicio.GetLoteAsync(loteId, null, default)).Value!;

        var linea = Assert.Single(dto.Ventas);
        Assert.Null(linea.CostoAplicado);
        Assert.Equal(0m, linea.CostoAjustes);
        Assert.Null(linea.CostoAplicadoActualizado);
        Assert.False(linea.TieneCosto);
        Assert.Null(linea.Utilidad);
        Assert.Null(linea.Margen);
        Assert.Equal(0m, dto.CostoVendido);
        Assert.Equal(0, dto.LineasConCosto);
        Assert.Equal(1, dto.LineasVenta);
        Assert.Equal(0m, dto.CoberturaPorcentaje);
        Assert.Null(dto.MargenBruto);
        Assert.Null(dto.MargenNeto);
        Assert.Contains(dto.Advertencias, a => a.Contains("costo trazable"));
        var presentacion = Assert.Single(
            dto.Presentaciones,
            p => p.PresentacionCafeId == seed.Presentacion250.PresentacionCafeId &&
                 p.TipoCafeId == seed.TipoCafe.TipoCafeId);
        Assert.Equal(0m, presentacion.CostoVendido);
        Assert.Null(presentacion.MargenBruto);
        Assert.Null(presentacion.MargenNeto);

        var resumen = (await servicio.GetResumenAsync("2026-11", default)).Value!;
        Assert.Equal(0m, resumen.Kpis.CostoVendido);
        Assert.Equal(1, resumen.LineasVenta);
        Assert.Equal(0, resumen.LineasConCosto);
        Assert.Equal(0m, resumen.CoberturaPorcentaje);
        Assert.Contains(resumen.Advertencias, a => a.Contains("costo trazable"));
    }

    [Fact]
    public async Task VentaCanceladaConAjuste_SeExcluyeDeRentabilidadCoberturaYResumen()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        var loteId = seed.Lote.LoteCafeId;
        var costo250 = await RentabilidadTestData.ObtenerCostoUnitarioAsync(
            db,
            loteId,
            seed.Presentacion250.PresentacionCafeId,
            seed.TipoCafe.TipoCafeId);

        var activa = await RentabilidadTestData.CrearVentaAsync(
            db,
            loteId,
            seed.Presentacion250.PresentacionCafeId,
            seed.TipoCafe.TipoCafeId,
            10,
            9_000m,
            costo250);
        var cancelada = await RentabilidadTestData.CrearVentaAsync(
            db,
            loteId,
            seed.Presentacion250.PresentacionCafeId,
            seed.TipoCafe.TipoCafeId,
            5,
            9_000m,
            null);
        await RentabilidadTestData.AgregarAjusteCostoVentaAsync(
            db,
            cancelada.VentaId,
            monto: 99_999m,
            costoUnitarioNuevo: 19_999.8m);
        var ventaCancelada = await db.Ventas.SingleAsync(v => v.VentaId == cancelada.VentaId);
        ventaCancelada.Estado = EstadoVenta.Cancelada;
        await db.SaveChangesAsync();

        var servicio = RentabilidadTestData.CreateService(db);
        var dto = (await servicio.GetLoteAsync(loteId, null, default)).Value!;

        var costoActivoEsperado = CosteoReglas.RedondearMoneda(costo250 * 10m);
        var linea = Assert.Single(dto.Ventas);
        Assert.Equal(activa.VentaId, linea.VentaId);
        Assert.Equal(costoActivoEsperado, dto.CostoVendido);
        Assert.Equal(90_000m, dto.Ingresos);
        Assert.Equal(1, dto.LineasVenta);
        Assert.Equal(1, dto.LineasConCosto);
        Assert.Equal(100m, dto.CoberturaPorcentaje);

        var resumen = (await servicio.GetResumenAsync("2026-11", default)).Value!;
        Assert.Equal(90_000m, resumen.Kpis.Ingresos);
        Assert.Equal(costoActivoEsperado, resumen.Kpis.CostoVendido);
        Assert.Equal(1, resumen.LineasVenta);
        Assert.Equal(1, resumen.LineasConCosto);
        Assert.Equal(100m, resumen.CoberturaPorcentaje);
    }

    [Fact]
    public async Task ComisionFijaPorVenta_SeAsignaALaLineaDelLote()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        var loteId = seed.Lote.LoteCafeId;
        var costo250 = await RentabilidadTestData.ObtenerCostoUnitarioAsync(
            db, loteId, seed.Presentacion250.PresentacionCafeId, seed.TipoCafe.TipoCafeId);

        await RentabilidadTestData.CrearVentaAsync(
            db, loteId, seed.Presentacion250.PresentacionCafeId, seed.TipoCafe.TipoCafeId,
            2, 9_000m, costo250,
            modalidad: ModalidadComision.ValorFijoPorVenta, valorComision: 1_000m);

        var dto = (await RentabilidadTestData.CreateService(db).GetLoteAsync(
            loteId,
            null,
            default)).Value!;

        var costoTotal = CosteoReglas.RedondearMoneda(costo250 * 2m);
        Assert.Equal(1_000m, dto.ComisionAsignada);
        Assert.Equal(1_000m, Assert.Single(dto.Ventas).ComisionAsignada);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(18_000m - costoTotal - 1_000m),
            dto.UtilidadNeta);
    }

    [Fact]
    public async Task ComisionPorUtilidad_SeProrrateaPorUtilidadBrutaDeLinea()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        var loteId = seed.Lote.LoteCafeId;
        var costo250 = await RentabilidadTestData.ObtenerCostoUnitarioAsync(
            db, loteId, seed.Presentacion250.PresentacionCafeId, seed.TipoCafe.TipoCafeId);

        await RentabilidadTestData.CrearVentaAsync(
            db, loteId, seed.Presentacion250.PresentacionCafeId, seed.TipoCafe.TipoCafeId,
            2, 9_000m, costo250,
            modalidad: ModalidadComision.PorcentajeUtilidad, valorComision: 10m);

        var utilidadBruta = CosteoReglas.RedondearMoneda(
            18_000m - CosteoReglas.RedondearMoneda(costo250 * 2m));
        var comisionEsperada = CosteoReglas.RedondearMoneda(utilidadBruta * 0.10m);

        var dto = (await RentabilidadTestData.CreateService(db).GetLoteAsync(
            loteId,
            null,
            default)).Value!;

        Assert.Equal(utilidadBruta, dto.UtilidadBruta);
        Assert.Equal(comisionEsperada, dto.ComisionAsignada);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(utilidadBruta - comisionEsperada),
            dto.UtilidadNeta);
    }

    [Fact]
    public async Task Periodo_FiltraVentasSinAlterarProduccionNiInventario()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        var loteId = seed.Lote.LoteCafeId;
        var costo250 = await RentabilidadTestData.ObtenerCostoUnitarioAsync(
            db, loteId, seed.Presentacion250.PresentacionCafeId, seed.TipoCafe.TipoCafeId);

        await RentabilidadTestData.CrearVentaAsync(
            db, loteId, seed.Presentacion250.PresentacionCafeId, seed.TipoCafe.TipoCafeId,
            3, 9_000m, costo250,
            fechaVenta: new DateTime(2026, 11, 20));
        await RentabilidadTestData.CrearVentaAsync(
            db, loteId, seed.Presentacion454.PresentacionCafeId, seed.TipoCafe.TipoCafeId,
            1, 16_000m,
            await RentabilidadTestData.ObtenerCostoUnitarioAsync(
                db, loteId, seed.Presentacion454.PresentacionCafeId, seed.TipoCafe.TipoCafeId),
            fechaVenta: new DateTime(2026, 12, 10));

        var servicio = RentabilidadTestData.CreateService(db);
        var noviembre = (await servicio.GetLoteAsync(loteId, "2026-11", default)).Value!;
        var diciembre = (await servicio.GetLoteAsync(loteId, "2026-12", default)).Value!;

        Assert.Equal(27_000m, noviembre.Ingresos);
        Assert.Single(noviembre.Ventas);
        Assert.Equal(16_000m, diciembre.Ingresos);
        Assert.Single(diciembre.Ventas);
        Assert.Equal(196, noviembre.UnidadesProducidas);
        Assert.Equal(196, diciembre.UnidadesProducidas);
        Assert.Equal(192, noviembre.UnidadesDisponibles);
    }

    [Fact]
    public async Task LoteHistorico_NoCalculaMargenes()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 12, 1));
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-HISTORICO-RENT",
            new DateTime(2026, 11, 1),
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 20)]);

        await RentabilidadTestData.CrearVentaAsync(
            db, lote.Lote.LoteCafeId, presentacion.PresentacionCafeId, tipo.TipoCafeId,
            5, 10_000m, null,
            fechaVenta: new DateTime(2026, 11, 2));

        var dto = (await RentabilidadTestData.CreateService(db).GetLoteAsync(
            lote.Lote.LoteCafeId,
            null,
            default)).Value!;

        Assert.True(dto.EsLoteHistorico);
        Assert.Null(dto.MargenBruto);
        Assert.Null(dto.MargenNeto);
        Assert.Equal(0m, dto.UtilidadProyectada);
        Assert.Contains(dto.Advertencias, a => a.Contains("inicio del costeo"));
    }

    [Fact]
    public async Task VentaMixta_PropagaObsequioYSeparaMetricasSinDiluirPrecioPromedio()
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
            cantidadPagada: 80,
            precioUnitario: 9_000m,
            cantidadObsequio: 5,
            precioReferenciaObsequio: 9_000m,
            costoUnitarioProduccion: costo250,
            motivoObsequio: "Cortesía");

        var dto = (await RentabilidadTestData.CreateService(db).GetLoteAsync(
            loteId,
            null,
            default)).Value!;

        var costoEsperado = CosteoReglas.RedondearMoneda(costo250 * 85m);
        Assert.Equal(720_000m, dto.Ingresos);
        Assert.Equal(costoEsperado, dto.CostoVendido);
        Assert.Equal(720_000m - costoEsperado, dto.UtilidadBruta);
        Assert.Equal(80, dto.UnidadesVendidas);
        Assert.Equal(5, dto.UnidadesObsequiadas);
        Assert.Equal(45_000m, dto.ValorListaObsequiado);
        Assert.NotNull(dto.MargenNeto);

        var presentacion = Assert.Single(
            dto.Presentaciones,
            p => p.PresentacionCafeId == seed.Presentacion250.PresentacionCafeId);
        Assert.Equal(80, presentacion.Vendidas);
        Assert.Equal(5, presentacion.UnidadesObsequiadas);
        Assert.Equal(45_000m, presentacion.ValorListaObsequiado);
        Assert.Equal(720_000m, presentacion.Ingresos);
        Assert.Equal(costoEsperado, presentacion.CostoVendido);
        Assert.Equal(9_000m, presentacion.PrecioPromedio);

        Assert.Equal(2, dto.Ventas.Count);
        var obsequio = Assert.Single(dto.Ventas, v => v.EsObsequio);
        Assert.Equal(5, obsequio.CantidadPaquetes);
        Assert.Equal(0m, obsequio.PrecioUnitario);
        Assert.Equal(0m, obsequio.Subtotal);
        Assert.Equal("Cortesía", obsequio.MotivoObsequio);
        Assert.Equal(9_000m, obsequio.PrecioReferenciaUnitario);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(costo250 * 5m),
            obsequio.CostoAplicadoActualizado);
        Assert.True(obsequio.Utilidad < 0m);
        Assert.Null(obsequio.Margen);

        var pagada = Assert.Single(dto.Ventas, v => !v.EsObsequio);
        Assert.Equal(80, pagada.CantidadPaquetes);
        Assert.Equal(9_000m, pagada.PrecioUnitario);
        Assert.Null(pagada.MotivoObsequio);
        Assert.Null(pagada.PrecioReferenciaUnitario);
    }

    [Fact]
    public async Task SoloObsequio_MantieneCostoRealMargenNuloYPrecioPromedioCero()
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
            5,
            9_000m,
            costo250,
            esObsequio: true,
            motivoObsequio: "Degustación",
            precioReferenciaUnitario: 9_000m);

        var dto = (await RentabilidadTestData.CreateService(db).GetLoteAsync(
            loteId,
            null,
            default)).Value!;

        var costoEsperado = CosteoReglas.RedondearMoneda(costo250 * 5m);
        Assert.Equal(0m, dto.Ingresos);
        Assert.Equal(costoEsperado, dto.CostoVendido);
        Assert.Equal(-costoEsperado, dto.UtilidadBruta);
        Assert.Null(dto.MargenBruto);
        Assert.Null(dto.MargenNeto);
        Assert.Equal(0, dto.UnidadesVendidas);
        Assert.Equal(5, dto.UnidadesObsequiadas);
        Assert.Equal(45_000m, dto.ValorListaObsequiado);

        var presentacion = Assert.Single(
            dto.Presentaciones,
            p => p.PresentacionCafeId == seed.Presentacion250.PresentacionCafeId);
        Assert.Equal(0, presentacion.Vendidas);
        Assert.Equal(5, presentacion.UnidadesObsequiadas);
        Assert.Equal(45_000m, presentacion.ValorListaObsequiado);
        Assert.Equal(0m, presentacion.Ingresos);
        Assert.Equal(costoEsperado, presentacion.CostoVendido);
        Assert.Equal(0m, presentacion.PrecioPromedio);
        Assert.Null(presentacion.MargenBruto);
        Assert.Null(presentacion.MargenNeto);

        var obsequio = Assert.Single(dto.Ventas);
        Assert.True(obsequio.EsObsequio);
        Assert.Equal("Degustación", obsequio.MotivoObsequio);
        Assert.Equal(9_000m, obsequio.PrecioReferenciaUnitario);
        Assert.Equal(0m, obsequio.Subtotal);
        Assert.Equal(costoEsperado, obsequio.CostoAplicadoActualizado);
        Assert.Null(obsequio.Margen);
    }

    [Fact]
    public async Task VentaConDescuentoPorLinea_UsaSubtotalNetoEnIngresosUtilidadMargenYComision()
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

        var dto = (await RentabilidadTestData.CreateService(db).GetLoteAsync(
            loteId,
            null,
            default)).Value!;

        Assert.Equal(155_000m, dto.Ingresos);
        Assert.Equal(2, dto.LineasVenta);

        var linea250 = Assert.Single(
            dto.Ventas,
            v => v.PresentacionCafeId == seed.Presentacion250.PresentacionCafeId);
        var linea454 = Assert.Single(
            dto.Ventas,
            v => v.PresentacionCafeId == seed.Presentacion454.PresentacionCafeId);
        Assert.Equal(75_000m, linea250.Subtotal);
        Assert.Equal(80_000m, linea454.Subtotal);

        var costoLinea250 = CosteoReglas.RedondearMoneda(costo250 * 10m);
        var utilidad250 = CosteoReglas.RedondearMoneda(75_000m - costoLinea250);
        Assert.Equal(utilidad250, linea250.Utilidad);
        Assert.Equal(
            CosteoReglas.RedondearPorcentaje(utilidad250 / 75_000m * 100m),
            linea250.Margen);
        Assert.Equal(3_750m, linea250.ComisionAsignada);
        Assert.Equal(4_000m, linea454.ComisionAsignada);
        Assert.Equal(7_750m, dto.ComisionAsignada);

        var p250 = Assert.Single(
            dto.Presentaciones,
            p => p.PresentacionCafeId == seed.Presentacion250.PresentacionCafeId &&
                 p.TipoCafeId == seed.TipoCafe.TipoCafeId);
        var p454 = Assert.Single(
            dto.Presentaciones,
            p => p.PresentacionCafeId == seed.Presentacion454.PresentacionCafeId &&
                 p.TipoCafeId == seed.TipoCafe.TipoCafeId);
        Assert.Equal(75_000m, p250.Ingresos);
        Assert.Equal(80_000m, p454.Ingresos);
        Assert.Equal(utilidad250, p250.UtilidadBruta);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(utilidad250 - 3_750m),
            p250.UtilidadNeta);
    }

    private static ProyectoCafeDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseInMemoryDatabase($"rentabilidad-lote-{Guid.NewGuid():N}")
            .Options;

        return new ProyectoCafeDbContext(options);
    }
}
