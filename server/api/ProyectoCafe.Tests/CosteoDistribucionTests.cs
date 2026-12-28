using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Infrastructure.Repositories;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class CosteoDistribucionTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void DistribuirCosto_PorUnidades_AsignaSegunUnidades()
    {
        var resultado = CosteoReglas.DistribuirCosto(
            100m,
            [
                new BaseDistribucionCosto(new SkuCosteo(1, 1), 10m),
                new BaseDistribucionCosto(new SkuCosteo(2, 1), 30m),
            ],
            MetodoDistribucionCosto.PorUnidades);

        Assert.True(resultado.EsExitoso);
        Assert.Equal(25m, Monto(resultado, 1, 1));
        Assert.Equal(75m, Monto(resultado, 2, 1));
    }

    [Fact]
    public void DistribuirCosto_PartesIguales_AsignaResidualAlMayorMonto()
    {
        var resultado = CosteoReglas.DistribuirCosto(
            100m,
            [
                new BaseDistribucionCosto(new SkuCosteo(1, 1), 10m),
                new BaseDistribucionCosto(new SkuCosteo(2, 1), 20m),
                new BaseDistribucionCosto(new SkuCosteo(3, 1), 30m),
            ],
            MetodoDistribucionCosto.PartesIguales);

        Assert.True(resultado.EsExitoso);
        Assert.Equal(100m, resultado.Asignaciones.Sum(a => a.Monto));
        Assert.Equal(33.34m, Monto(resultado, 1, 1));
        Assert.Equal(33.33m, Monto(resultado, 2, 1));
        Assert.Equal(33.33m, Monto(resultado, 3, 1));
    }

    [Fact]
    public void DistribuirCosto_BasesCero_DevuelveErrorSinDividirPorCero()
    {
        var resultado = CosteoReglas.DistribuirCosto(
            500m,
            [
                new BaseDistribucionCosto(new SkuCosteo(1, 1), 0m),
                new BaseDistribucionCosto(new SkuCosteo(2, 1), 0m),
            ],
            MetodoDistribucionCosto.PorKgNeto);

        Assert.False(resultado.EsExitoso);
        Assert.Empty(resultado.Asignaciones);
        Assert.Contains("bases", resultado.MensajeError, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DistribuirCosto_DirectoPresentacion_AsignaTodoAlSku()
    {
        var resultado = CosteoReglas.DistribuirCosto(
            1_250.50m,
            [new BaseDistribucionCosto(new SkuCosteo(7, 3), 0m)],
            MetodoDistribucionCosto.DirectoPresentacion);

        Assert.True(resultado.EsExitoso);
        var asignacion = Assert.Single(resultado.Asignaciones);
        Assert.Equal(new SkuCosteo(7, 3), asignacion.Sku);
        Assert.Equal(1_250.50m, asignacion.Monto);
    }

    [Fact]
    public void DistribuirCosto_NoDistribuir_NoAsignaMonto()
    {
        var resultado = CosteoReglas.DistribuirCosto(
            1_000m,
            [new BaseDistribucionCosto(new SkuCosteo(1, 1), 10m)],
            MetodoDistribucionCosto.NoDistribuir);

        Assert.True(resultado.EsExitoso);
        Assert.Empty(resultado.Asignaciones);
    }

    [Fact]
    public async Task HojaCosteo_EjemploSeccion6_CuadraCostosUnitariosYTotal()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        await CostoLoteTestData.SeedMateriaPrimaAsync(db);

        var trilla = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "MAQUILA_TRILLA",
            BaseCalculoConcepto.PorKgMateriaPrima,
            generaEstimado: true,
            categoria: CategoriaCosto.Maquila);
        var tostion = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "MAQUILA_TOSTION",
            BaseCalculoConcepto.PorKgProducido,
            generaEstimado: true,
            categoria: CategoriaCosto.Maquila);
        var transporte = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "TRANSPORTE",
            BaseCalculoConcepto.FijoPorLote,
            generaEstimado: true,
            categoria: CategoriaCosto.Transporte);
        var seleccion = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "SELECCION",
            BaseCalculoConcepto.PorKgMateriaPrima,
            generaEstimado: true,
            categoria: CategoriaCosto.Seleccion);
        var empaque = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "EMPAQUE",
            BaseCalculoConcepto.PorUnidadEmpacada,
            requierePresentacion: true,
            categoria: CategoriaCosto.Empaque);

        await CostoLoteTestData.SeedTarifaAsync(db, trilla, 200m);
        await CostoLoteTestData.SeedTarifaAsync(db, tostion, 1_500m);
        await CostoLoteTestData.SeedTarifaAsync(db, transporte, 50_000m);
        await CostoLoteTestData.SeedTarifaAsync(db, seleccion, 500m);

        var compraA = await CostoLoteTestData.SeedCompraAsync(
            db,
            totalPagar: 2_000_000m,
            pesoInicialKg: 500m,
            pesoFinalKg: 400m,
            secadoCompleto: true);
        var compraB = await CostoLoteTestData.SeedCompraAsync(
            db,
            totalPagar: 1_800_000m,
            pesoInicialKg: 300m,
            pesoFinalKg: 250m,
            secadoCompleto: true);

        var presentacion250 = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var presentacion454 = await CostoLoteTestData.SeedPresentacionAsync(db, "454G", 454);
        var presentacion2500 = await CostoLoteTestData.SeedPresentacionAsync(db, "2500G", 2500);
        var tipoGrano = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");

        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-EJEMPLO-6",
            CostoLoteTestData.FechaProduccion,
            [
                new ConsumoCompraSeed(compraA, 60m),
                new ConsumoCompraSeed(compraB, 20m),
            ],
            [
                new IngresoLoteSeed(presentacion250, tipoGrano, 123),
                new IngresoLoteSeed(presentacion454, tipoGrano, 71),
                new IngresoLoteSeed(presentacion2500, tipoGrano, 2),
            ]);

        var costos = CreateCostoLoteService(db);
        await costos.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);
        await SeedCostoLegadoAsync(
            db,
            lote.Lote.LoteCafeId,
            trilla,
            TipoCosteo.Estimado,
            16_000m);
        await SeedCostoLegadoAsync(
            db,
            lote.Lote.LoteCafeId,
            tostion,
            TipoCosteo.Estimado,
            101_976m);
        await SeedCostoLegadoAsync(
            db,
            lote.Lote.LoteCafeId,
            transporte,
            TipoCosteo.Estimado,
            50_000m);
        await SeedCostoLegadoAsync(
            db,
            lote.Lote.LoteCafeId,
            seleccion,
            TipoCosteo.Estimado,
            40_000m);

        await SeedCostoLegadoAsync(
            db,
            lote.Lote.LoteCafeId,
            empaque,
            TipoCosteo.Real,
            92_250m,
            presentacion250.PresentacionCafeId);
        await SeedCostoLegadoAsync(
            db,
            lote.Lote.LoteCafeId,
            empaque,
            TipoCosteo.Real,
            76_680m,
            presentacion454.PresentacionCafeId);
        await SeedCostoLegadoAsync(
            db,
            lote.Lote.LoteCafeId,
            empaque,
            TipoCosteo.Real,
            5_500m,
            presentacion2500.PresentacionCafeId);

        var calculadora = CreateCalculadora(db);
        var resultado = await calculadora.CalcularCosteoAsync(
            lote.Lote.LoteCafeId,
            default);

        Assert.True(resultado.IsSuccess);
        var dto = resultado.Value!;

        Assert.Equal(826_406m, dto.CostoTotal);
        Assert.Equal(67.984m, dto.KgProducidos);
        Assert.Equal(84.98m, dto.RendimientoPorcentaje);
        Assert.Equal(651_976m, dto.Conceptos
            .Where(c => c.Etapa == EtapaCosto.Produccion && !c.EsDirecto)
            .Sum(c => c.Vigente));
        Assert.Equal(174_430m, dto.Conceptos
            .Where(c => c.EsDirecto)
            .Sum(c => c.Vigente));
        Assert.Equal(826_406m, dto.Presentaciones.Sum(p => p.CostoTotal));
        // La comparación estimado/real incluye los conceptos sin estimado (la
        // materia prima real y el empaque directo) para no comparar bases distintas.
        Assert.Equal(826_406m, dto.CostoTotalEstimado);
        Assert.Equal(0m, dto.DiferenciaTotal);

        var p250 = dto.Presentaciones.Single(p =>
            p.PresentacionCafeId == presentacion250.PresentacionCafeId);
        var p454 = dto.Presentaciones.Single(p =>
            p.PresentacionCafeId == presentacion454.PresentacionCafeId);
        var p2500 = dto.Presentaciones.Single(p =>
            p.PresentacionCafeId == presentacion2500.PresentacionCafeId);

        AssertCerca(3_147.53m, p250.CostoUnitario!.Value);
        AssertCerca(5_433.92m, p454.CostoUnitario!.Value);
        AssertCerca(26_725.35m, p2500.CostoUnitario!.Value);

        Assert.Equal(92_250m, p250.CostoDirecto);
        Assert.Equal(76_680m, p454.CostoDirecto);
        Assert.Equal(5_500m, p2500.CostoDirecto);
        Assert.Equal(123, p250.Producidas);
        Assert.Equal(71, p454.Producidas);
        Assert.Equal(2, p2500.Producidas);

        Assert.Equal(
            3_147.53m,
            await calculadora.ObtenerCostoUnitarioAsync(
                lote.Lote.LoteCafeId,
                presentacion250.PresentacionCafeId,
                tipoGrano.TipoCafeId,
                default) is { } unitario
                ? CosteoReglas.RedondearMoneda(unitario)
                : 0m);
    }

    [Fact]
    public async Task CostosCompartidos_UsanReglaUnicaPorKgNetoAunqueElLegadoTengaOtroMetodo()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var porUnidades = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "COMPARTIDO_UNIDADES",
            BaseCalculoConcepto.Manual,
            metodoDistribucion: MetodoDistribucionCosto.PorUnidades);
        var partesIguales = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "COMPARTIDO_IGUALES",
            BaseCalculoConcepto.Manual,
            metodoDistribucion: MetodoDistribucionCosto.PartesIguales);

        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacionA = await CostoLoteTestData.SeedPresentacionAsync(db, "A", 250);
        var presentacionB = await CostoLoteTestData.SeedPresentacionAsync(db, "B", 500);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-METODOS",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [
                new IngresoLoteSeed(presentacionA, tipo, 10),
                new IngresoLoteSeed(presentacionB, tipo, 30),
            ]);

        await SeedCostoLegadoAsync(
            db,
            lote.Lote.LoteCafeId,
            porUnidades,
            TipoCosteo.Real,
            100m);
        await SeedCostoLegadoAsync(
            db,
            lote.Lote.LoteCafeId,
            partesIguales,
            TipoCosteo.Real,
            90m);

        var dto = (await CreateCalculadora(db).CalcularCosteoAsync(
            lote.Lote.LoteCafeId,
            default)).Value!;

        var skuA = dto.Presentaciones.Single(p =>
            p.PresentacionCafeId == presentacionA.PresentacionCafeId);
        var skuB = dto.Presentaciones.Single(p =>
            p.PresentacionCafeId == presentacionB.PresentacionCafeId);

        // La regla única distribute todo lo compartido por kg neto producido,
        // sin importar el método legado del catálogo.
        // A: 10 * 0,25 = 2,5 kg; B: 30 * 0,50 = 15 kg; total 17,5 kg.
        Assert.Equal(27.14m, skuA.CostoCompartido);
        Assert.Equal(162.86m, skuB.CostoCompartido);
        Assert.Equal(190m, dto.CostoTotal);
        Assert.Equal(0m, dto.CostoNoDistribuido);
        Assert.Equal(190m, dto.Presentaciones.Sum(p => p.CostoTotal));
    }

    [Fact]
    public async Task EstimadoPorPresentacion_SeReemplazaPorRealAunqueElRealTengaTipo()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        await CostoLoteTestData.SeedMateriaPrimaAsync(db);
        var empaque = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "EMPAQUE_CON_TIPO",
            BaseCalculoConcepto.PorUnidadEmpacada,
            generaEstimado: true,
            requierePresentacion: true,
            categoria: CategoriaCosto.Empaque);
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        await CostoLoteTestData.SeedTarifaAsync(
            db,
            empaque,
            600m,
            presentacionCafeId: presentacion.PresentacionCafeId);
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-ESTIMADO-REAL-TIPO",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 10)]);

        var costos = CreateCostoLoteService(db);
        await costos.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);
        await SeedCostoLegadoAsync(
            db,
            lote.Lote.LoteCafeId,
            empaque,
            TipoCosteo.Estimado,
            6_000m,
            presentacion.PresentacionCafeId);
        await SeedCostoLegadoAsync(
            db,
            lote.Lote.LoteCafeId,
            empaque,
            TipoCosteo.Real,
            5_000m,
            presentacion.PresentacionCafeId,
            tipo.TipoCafeId);

        var dto = (await CreateCalculadora(db).CalcularCosteoAsync(
            lote.Lote.LoteCafeId,
            default)).Value!;

        // El real del SKU reemplaza al estimado de la presentación; no se suman.
        var sku = Assert.Single(
            dto.Presentaciones,
            p => p.PresentacionCafeId == presentacion.PresentacionCafeId &&
                 p.TipoCafeId == tipo.TipoCafeId);
        Assert.Equal(5_000m, sku.CostoDirecto);
        Assert.Equal(105_000m, dto.CostoTotal);
        Assert.Single(dto.Conceptos, c => c.ConceptoCodigo == "EMPAQUE_CON_TIPO");
    }

    [Fact]
    public async Task CostoDirectoConTipoNulo_ReparteEntreTiposPorKgNeto()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var empaque = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "EMPAQUE_PRESENTACION",
            BaseCalculoConcepto.Manual,
            requierePresentacion: true,
            categoria: CategoriaCosto.Empaque);
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var grano = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var molido = await CostoLoteTestData.SeedTipoCafeAsync(db, "MOLIDO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-TIPO-NULO",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [
                new IngresoLoteSeed(presentacion, grano, 10),
                new IngresoLoteSeed(presentacion, molido, 30),
            ]);

        await SeedCostoLegadoAsync(
            db,
            lote.Lote.LoteCafeId,
            empaque,
            TipoCosteo.Real,
            100m,
            presentacion.PresentacionCafeId);

        var dto = (await CreateCalculadora(db).CalcularCosteoAsync(
            lote.Lote.LoteCafeId,
            default)).Value!;

        var skuGrano = dto.Presentaciones.Single(p => p.TipoCafeId == grano.TipoCafeId);
        var skuMolido = dto.Presentaciones.Single(p => p.TipoCafeId == molido.TipoCafeId);

        Assert.Equal(25m, skuGrano.CostoDirecto); // 2,5 kg de 10 kg
        Assert.Equal(75m, skuMolido.CostoDirecto); // 7,5 kg de 10 kg
        Assert.Equal(100m, dto.Presentaciones.Sum(p => p.CostoDirecto));
    }

    [Fact]
    public async Task SkuSinProduccion_SeMuestraSinCostoUnitarioYNoDivide()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var manual = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "SERVICIO_MANUAL",
            BaseCalculoConcepto.Manual,
            categoria: CategoriaCosto.Servicio);
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacionProducida = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var presentacionSinProduccion = await CostoLoteTestData.SeedPresentacionAsync(db, "454G", 454);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-SIN-PRODUCCION-SKU",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacionProducida, tipo, 10)]);

        await SeedCostoLegadoAsync(
            db,
            lote.Lote.LoteCafeId,
            manual,
            TipoCosteo.Real,
            50m,
            presentacionSinProduccion.PresentacionCafeId,
            tipo.TipoCafeId);

        var dto = (await CreateCalculadora(db).CalcularCosteoAsync(
            lote.Lote.LoteCafeId,
            default)).Value!;

        var sinProduccion = dto.Presentaciones.Single(p =>
            p.PresentacionCafeId == presentacionSinProduccion.PresentacionCafeId);

        Assert.Equal(0, sinProduccion.Producidas);
        Assert.False(sinProduccion.TieneProduccion);
        Assert.Null(sinProduccion.CostoUnitario);
        Assert.Equal(50m, sinProduccion.CostoDirecto);
        Assert.Equal(50m, sinProduccion.CostoTotal);
        Assert.Equal(0m, sinProduccion.CostoInventario);
    }

    [Fact]
    public async Task LoteSinCostos_EstadoSinCosteoYNoDivide()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-SIN-COSTOS",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 20)]);

        var dto = (await CreateCalculadora(db).CalcularCosteoAsync(
            lote.Lote.LoteCafeId,
            default)).Value!;

        Assert.Equal(EstadoCosteoLote.SinCosteo, dto.EstadoCosteo);
        Assert.Equal(0m, dto.CostoTotal);
        Assert.Empty(dto.Conceptos);
        Assert.Equal(5m, dto.KgProducidos);
        Assert.Null(Assert.Single(dto.Presentaciones).CostoUnitario);
    }

    [Fact]
    public async Task LoteHistorico_SeInformaYNoCalculaCostoUnitario()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 12, 1));
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-HISTORICO-COSTEO",
            new DateTime(2026, 11, 1),
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 20)]);

        var dto = (await CreateCalculadora(db).CalcularCosteoAsync(
            lote.Lote.LoteCafeId,
            default)).Value!;

        Assert.True(dto.EsLoteHistorico);
        Assert.Equal(EstadoCosteoLote.SinCosteo, dto.EstadoCosteo);
        Assert.Contains(
            dto.Advertencias,
            a => a.Contains("inicio del costeo", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(0m, dto.CostoTotal);
        Assert.Null(Assert.Single(dto.Presentaciones).CostoUnitario);
    }

    [Fact]
    public async Task CostoLegadoConOtroMetodo_SeDistribuyeConLaReglaUnicaPorKgNeto()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var publicidad = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "PUBLICIDAD",
            BaseCalculoConcepto.Manual,
            metodoDistribucion: MetodoDistribucionCosto.PorValorVenta);
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-VALOR-VENTA",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 20)]);

        await SeedCostoLegadoAsync(
            db,
            lote.Lote.LoteCafeId,
            publicidad,
            TipoCosteo.Real,
            100m);

        var dto = (await CreateCalculadora(db).CalcularCosteoAsync(
            lote.Lote.LoteCafeId,
            default)).Value!;

        var sku = Assert.Single(dto.Presentaciones);
        Assert.Equal(0m, dto.CostoNoDistribuido);
        Assert.Equal(100m, dto.CostoTotal);
        Assert.Equal(100m, sku.CostoCompartido);
        Assert.Equal(5m, sku.CostoUnitario);
        var concepto = Assert.Single(dto.Conceptos);
        Assert.True(concepto.Distribuido);
    }

    [Fact]
    public async Task HojaCosteo_EjemploReglaUnica_DistribuyePorKgNetoYCalculaUnitarios()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        await CostoLoteTestData.SeedMateriaPrimaAsync(db);
        var compra = await CostoLoteTestData.SeedCompraAsync(
            db,
            totalPagar: 1_000_000m,
            pesoInicialKg: 100m);
        var presentacion250 = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var presentacion500 = await CostoLoteTestData.SeedPresentacionAsync(db, "500G", 500);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-REGLA-UNICA",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 100m)],
            [
                new IngresoLoteSeed(presentacion250, tipo, 100),
                new IngresoLoteSeed(presentacion500, tipo, 50),
            ]);

        var costos = CreateCostoLoteService(db);
        await costos.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);
        var gasto = await costos.RegistrarCostoAsync(
            lote.Lote.LoteCafeId,
            new RegistrarCostoLoteRequest
            {
                Concepto = "Gastos adicionales",
                Monto = 263_000m,
            },
            null,
            default);
        Assert.True(gasto.IsSuccess);

        var dto = (await CreateCalculadora(db).CalcularCosteoAsync(
            lote.Lote.LoteCafeId,
            default)).Value!;

        Assert.Equal(EstadoCosteoLote.Real, dto.EstadoCosteo);
        Assert.Equal(1_000_000m, dto.CostoMateriaPrima);
        Assert.Equal(263_000m, dto.CostoGastosAdicionales);
        Assert.Equal(1_263_000m, dto.CostoTotal);
        Assert.Equal(0m, dto.CostoNoDistribuido);
        Assert.Equal(50m, dto.KgProducidos);
        Assert.Equal(150, dto.UnidadesProducidas);

        var sku250 = dto.Presentaciones.Single(p =>
            p.PresentacionCafeId == presentacion250.PresentacionCafeId);
        var sku500 = dto.Presentaciones.Single(p =>
            p.PresentacionCafeId == presentacion500.PresentacionCafeId);

        Assert.Equal(25m, sku250.KgProducidos);
        Assert.Equal(25m, sku500.KgProducidos);
        Assert.Equal(631_500m, sku250.CostoTotal);
        Assert.Equal(631_500m, sku500.CostoTotal);
        Assert.Equal(500_000m, sku250.CostoMateriaPrima);
        Assert.Equal(500_000m, sku500.CostoMateriaPrima);
        Assert.Equal(6_315m, sku250.CostoUnitario);
        Assert.Equal(12_630m, sku500.CostoUnitario);
        Assert.Equal(5_000m, sku250.CostoUnitarioMateriaPrima);
        Assert.Equal(10_000m, sku500.CostoUnitarioMateriaPrima);
        Assert.Equal(631_500m, sku250.CostoInventario);
        Assert.Equal(631_500m, sku500.CostoInventario);
        Assert.Equal(dto.CostoTotal, dto.Presentaciones.Sum(p => p.CostoTotal));

        Assert.Equal(2, dto.Conceptos.Count);
        Assert.Contains(dto.Conceptos, c =>
            c.ClaseCostoLote == ClaseCostoLote.MateriaPrima &&
            c.ConceptoNombre == "Materia prima" &&
            c.Vigente == 1_000_000m);
        Assert.Contains(dto.Conceptos, c =>
            c.ClaseCostoLote == ClaseCostoLote.GastoAdicional &&
            c.ConceptoNombre == "Gastos adicionales" &&
            c.Vigente == 263_000m);
    }

    [Fact]
    public async Task SinKgProducidosConUnidades_UsaFallbackPorUnidades()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        await CostoLoteTestData.SeedMateriaPrimaAsync(db);
        var compra = await CostoLoteTestData.SeedCompraAsync(
            db,
            totalPagar: 1_000_000m,
            pesoInicialKg: 100m);
        var presentacionA = await CostoLoteTestData.SeedPresentacionAsync(db, "A250", 250);
        var presentacionB = await CostoLoteTestData.SeedPresentacionAsync(db, "B250", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-FALLBACK-UNIDADES",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [
                new IngresoLoteSeed(presentacionA, tipo, 10),
                new IngresoLoteSeed(presentacionB, tipo, 30),
            ]);

        var costos = CreateCostoLoteService(db);
        await costos.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);
        var gasto = await costos.RegistrarCostoAsync(
            lote.Lote.LoteCafeId,
            new RegistrarCostoLoteRequest
            {
                Concepto = "Gastos adicionales",
                Monto = 20_000m,
            },
            null,
            default);
        Assert.True(gasto.IsSuccess);

        var movimientos = await db.MovimientosLoteCafe
            .Where(m => m.LoteCafeExistencia!.LoteCafeId == lote.Lote.LoteCafeId)
            .ToListAsync();
        Assert.Equal(2, movimientos.Count);
        foreach (var movimiento in movimientos)
        {
            movimiento.PesoNetoKg = 0m;
        }

        await db.SaveChangesAsync();

        var dto = (await CreateCalculadora(db).CalcularCosteoAsync(
            lote.Lote.LoteCafeId,
            default)).Value!;

        Assert.Equal(120_000m, dto.CostoTotal);
        Assert.Equal(0m, dto.CostoNoDistribuido);
        Assert.Equal(120_000m, dto.Presentaciones.Sum(p => p.CostoTotal));
        var skuA = dto.Presentaciones.Single(p =>
            p.PresentacionCafeId == presentacionA.PresentacionCafeId);
        var skuB = dto.Presentaciones.Single(p =>
            p.PresentacionCafeId == presentacionB.PresentacionCafeId);
        Assert.Equal(30_000m, skuA.CostoTotal);
        Assert.Equal(90_000m, skuB.CostoTotal);
        Assert.Contains(
            dto.Advertencias,
            a => a.Contains("por unidades", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task AjustesActivos_SeIncluyenEnCostoTotalYDistribucion()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        await CostoLoteTestData.SeedMateriaPrimaAsync(db);
        var compra = await CostoLoteTestData.SeedCompraAsync(
            db,
            totalPagar: 1_000_000m,
            pesoInicialKg: 100m);
        var presentacion250 = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var presentacion500 = await CostoLoteTestData.SeedPresentacionAsync(db, "500G", 500);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-AJUSTES-REGLA",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 100m)],
            [
                new IngresoLoteSeed(presentacion250, tipo, 100),
                new IngresoLoteSeed(presentacion500, tipo, 50),
            ]);

        var costos = CreateCostoLoteService(db);
        await costos.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);
        var gasto = await costos.RegistrarCostoAsync(
            lote.Lote.LoteCafeId,
            new RegistrarCostoLoteRequest
            {
                Concepto = "Gastos adicionales",
                Monto = 263_000m,
            },
            null,
            default);
        Assert.True(gasto.IsSuccess);
        var ajuste = await CostoLoteTestData.SeedAjusteHistoricoAsync(
            db,
            lote.Lote.LoteCafeId,
            gasto.Value!.CostoLoteId,
            -63_000m,
            "Corrección del gasto");
        Assert.Equal(ClaseCostoLote.Ajuste, ajuste.ClaseCostoLote);

        var dto = (await CreateCalculadora(db).CalcularCosteoAsync(
            lote.Lote.LoteCafeId,
            default)).Value!;

        Assert.Equal(1_000_000m, dto.CostoMateriaPrima);
        Assert.Equal(263_000m, dto.CostoGastosAdicionales);
        Assert.Equal(1_200_000m, dto.CostoTotal);
        Assert.Equal(1_200_000m, dto.Presentaciones.Sum(p => p.CostoTotal));
        Assert.All(dto.Presentaciones, p => Assert.Equal(600_000m, p.CostoTotal));
        Assert.Contains(dto.Conceptos, c =>
            c.ClaseCostoLote == ClaseCostoLote.Ajuste &&
            c.Ajuste == -63_000m &&
            c.Vigente == -63_000m);
    }

    [Fact]
    public async Task LoteSinProduccion_NoDividePorCeroYMarcaCostoNoDistribuido()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        await CostoLoteTestData.SeedMateriaPrimaAsync(db);
        var compra = await CostoLoteTestData.SeedCompraAsync(
            db,
            totalPagar: 1_000_000m,
            pesoInicialKg: 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-SIN-PRODUCCION",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            []);

        var costos = CreateCostoLoteService(db);
        await costos.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);
        var gasto = await costos.RegistrarCostoAsync(
            lote.Lote.LoteCafeId,
            new RegistrarCostoLoteRequest
            {
                Concepto = "Gastos adicionales",
                Monto = 50_000m,
            },
            null,
            default);
        Assert.True(gasto.IsSuccess);

        var dto = (await CreateCalculadora(db).CalcularCosteoAsync(
            lote.Lote.LoteCafeId,
            default)).Value!;

        Assert.Equal(100_000m, dto.CostoMateriaPrima);
        Assert.Equal(50_000m, dto.CostoGastosAdicionales);
        Assert.Equal(150_000m, dto.CostoTotal);
        Assert.Equal(150_000m, dto.CostoNoDistribuido);
        Assert.Empty(dto.Presentaciones);
        Assert.Contains(
            dto.Advertencias,
            a => a.Contains("sin dividir por cero", StringComparison.OrdinalIgnoreCase));
        Assert.All(dto.Conceptos, c => Assert.False(c.Distribuido));
    }

    private static decimal Monto(
        ResultadoDistribucionCosto resultado,
        int presentacionCafeId,
        int tipoCafeId) =>
        resultado.Asignaciones.Single(a =>
            a.Sku.PresentacionCafeId == presentacionCafeId &&
            a.Sku.TipoCafeId == tipoCafeId).Monto;

    private static void AssertCerca(decimal esperado, decimal actual)
    {
        Assert.True(
            Math.Abs(esperado - actual) <= 0.01m,
            $"Se esperaba {esperado} ± 0,01 pero se obtuvo {actual}.");
    }

    private static async Task SeedCostoLegadoAsync(
        ProyectoCafeDbContext db,
        int loteCafeId,
        ConceptoLegadoSeed concepto,
        TipoCosteo tipoCosteo,
        decimal monto,
        int? presentacionCafeId = null,
        int? tipoCafeId = null)
    {
        db.CostosLote.Add(new CostoLote
        {
            LoteCafeId = loteCafeId,
            ClaseCostoLote = ClaseCostoLote.GastoAdicional,
            OrigenCosto = OrigenCosto.Manual,
            TipoCosteo = tipoCosteo,
            ConceptoCostoId = null,
            PresentacionCafeId = presentacionCafeId,
            TipoCafeId = tipoCafeId,
            Concepto = concepto.Nombre,
            ConceptoCodigoAplicado = concepto.Codigo,
            ConceptoNombreAplicado = concepto.Nombre,
            EtapaAplicada = concepto.Etapa,
            CategoriaAplicada = concepto.Categoria,
            BaseCantidad = null,
            TarifaAplicada = null,
            PorcentajeDesperdicioAplicado = 0m,
            Monto = monto,
            FechaCosto = CostoLoteTestData.FechaProduccion.ToDateOnly(),
            EstadoCosto = EstadoCosto.Activo,
            CreadoEn = Now.UtcDateTime,
        });
        await db.SaveChangesAsync();
    }

    private static ProyectoCafeDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseInMemoryDatabase($"costeo-distribucion-{Guid.NewGuid():N}")
            .Options;

        return new ProyectoCafeDbContext(options);
    }

    private static CostoLoteService CreateCostoLoteService(ProyectoCafeDbContext db) =>
        new(
            new CostoLoteRepository(db),
            new CatalogoCostoRepository(db),
            CreateCalculadora(db),
            new UnitOfWork(db),
            new FixedTimeProvider(Now));

    private static CostoLoteCalculadora CreateCalculadora(ProyectoCafeDbContext db) =>
        new(new CostoLoteRepository(db), new CatalogoCostoRepository(db));

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
