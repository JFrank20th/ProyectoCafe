using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Infrastructure.Repositories;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class CostoLoteServiceTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task GenerarCostosIniciales_ConDosCompras_CreaUnSoloCostoMateriaPrimaConDetalles_SinEstimados()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(
            db,
            new DateTime(2026, 1, 1));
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
        await CostoLoteTestData.SeedTarifaAsync(db, trilla, 200m);
        await CostoLoteTestData.SeedTarifaAsync(db, tostion, 1_500m);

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
            "LOTE-COSTO-1",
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

        var service = CreateService(db);
        var cambios = await service.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);

        Assert.Equal(1, cambios);

        var rows = await db.CostosLote.AsNoTracking().ToListAsync();
        var materia = Assert.Single(rows);
        Assert.Equal(ClaseCostoLote.MateriaPrima, materia.ClaseCostoLote);
        Assert.Equal(OrigenCosto.MateriaPrimaAutomatica, materia.OrigenCosto);
        Assert.Equal(TipoCosteo.Real, materia.TipoCosteo);
        Assert.Null(materia.ConceptoCostoId);
        Assert.Equal(CostoLoteService.CodigoMateriaPrima, materia.ConceptoCodigoAplicado);
        Assert.Equal(CostoLoteService.NombreMateriaPrima, materia.ConceptoNombreAplicado);
        Assert.Equal(CostoLoteService.NombreMateriaPrima, materia.Concepto);
        Assert.Null(materia.PresentacionCafeId);
        Assert.Null(materia.TipoCafeId);
        Assert.Null(materia.MovimientoInventarioCompraCafeId);
        Assert.Equal(80m, materia.BaseCantidad);
        Assert.Equal(5_550m, materia.TarifaAplicada);
        Assert.Equal(444_000m, materia.Monto);
        Assert.Equal(CostoLoteTestData.FechaProduccion, materia.FechaCosto);
        Assert.Equal(CostoLoteService.ObservacionMateriaPrima, materia.Observacion);
        Assert.Equal(EstadoCosto.Activo, materia.EstadoCosto);
        Assert.Equal(EtapaCosto.Produccion, materia.EtapaAplicada);
        Assert.Equal(CategoriaCosto.MateriaPrima, materia.CategoriaAplicada);

        var detalles = await db.CostosLoteMateriaPrimaDetalle
            .AsNoTracking()
            .OrderBy(x => x.PesoConsumidoKg)
            .ToListAsync();
        Assert.Equal(2, detalles.Count);
        Assert.All(detalles, d => Assert.Equal(materia.CostoLoteId, d.CostoLoteId));
        Assert.Equal(materia.Monto, detalles.Sum(d => d.Monto));
        Assert.Equal(materia.BaseCantidad, detalles.Sum(d => d.PesoConsumidoKg));

        var detalleA = detalles.Single(d => d.CompraCafeId == compraA.CompraCafeId);
        Assert.Equal(compraA.NumeroCompra, detalleA.NumeroCompra);
        Assert.Equal(compraA.FechaCompra, detalleA.FechaCompra);
        Assert.Equal(60m, detalleA.PesoConsumidoKg);
        Assert.Equal(5_000m, detalleA.CostoKg);
        Assert.Equal(300_000m, detalleA.Monto);
        Assert.Equal(500m, detalleA.PesoInicialKg);
        Assert.Equal(400m, detalleA.PesoFinalKg);
        Assert.Equal(2_000_000m, detalleA.TotalPagar);
        Assert.True(detalleA.SecadoCompleto);

        var detalleB = detalles.Single(d => d.CompraCafeId == compraB.CompraCafeId);
        Assert.Equal(20m, detalleB.PesoConsumidoKg);
        Assert.Equal(7_200m, detalleB.CostoKg);
        Assert.Equal(144_000m, detalleB.Monto);
        Assert.DoesNotContain(rows, x => x.TipoCosteo == TipoCosteo.Estimado);

        var rowId = materia.CostoLoteId;
        var detalleIds = detalles
            .Select(d => d.CostoLoteMateriaPrimaDetalleId)
            .OrderBy(x => x)
            .ToArray();

        var segunda = await service.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);
        Assert.Equal(0, segunda);
        Assert.Equal(1, await db.CostosLote.CountAsync());
        Assert.Equal(2, await db.CostosLoteMateriaPrimaDetalle.CountAsync());
        var repetida = await db.CostosLote.AsNoTracking().SingleAsync();
        Assert.Equal(rowId, repetida.CostoLoteId);
        Assert.Equal(
            detalleIds,
            await db.CostosLoteMateriaPrimaDetalle
                .AsNoTracking()
                .OrderBy(x => x.CostoLoteMateriaPrimaDetalleId)
                .Select(x => x.CostoLoteMateriaPrimaDetalleId)
                .ToArrayAsync());
    }

    [Fact]
    public async Task GenerarCostosIniciales_LoteAnteriorAFechaInicio_NoCostea()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 12, 1));
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-HISTORICO",
            new DateTime(2026, 11, 1),
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 20)]);

        var service = CreateService(db);
        var cambios = await service.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);

        Assert.Equal(0, cambios);
        Assert.Equal(0, await db.CostosLote.CountAsync());
        Assert.Equal(0, await db.CostosLoteMateriaPrimaDetalle.CountAsync());
    }

    [Fact]
    public async Task GenerarCostosIniciales_SinConceptoMateriaPrima_NoDependeDelCatalogo()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-SIN-CONCEPTO",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 20)]);

        Assert.Null(db.Model.FindEntityType("ProyectoCafe.Domain.Entities.ConceptoCosto"));

        var service = CreateService(db);
        var cambios = await service.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);

        Assert.Equal(1, cambios);
        var row = await db.CostosLote.AsNoTracking().SingleAsync();
        Assert.Null(row.ConceptoCostoId);
        Assert.Equal("MATERIA_PRIMA", row.ConceptoCodigoAplicado);
        Assert.Equal(100_000m, row.Monto);
        Assert.Equal(1, await db.CostosLoteMateriaPrimaDetalle.CountAsync());
    }

    [Fact]
    public async Task GenerarCostosIniciales_SinConsumos_NoCreaCosto()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-SIN-CONSUMOS",
            CostoLoteTestData.FechaProduccion,
            null,
            [new IngresoLoteSeed(presentacion, tipo, 10)]);

        var service = CreateService(db);
        var cambios = await service.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);

        Assert.Equal(0, cambios);
        Assert.Equal(0, await db.CostosLote.CountAsync());
        Assert.Equal(0, await db.CostosLoteMateriaPrimaDetalle.CountAsync());
    }

    [Fact]
    public async Task SincronizarMateriaPrima_SinConsumos_AnulaFilaActivaYEliminaDetalles()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-ANULA-SIN-CONSUMOS",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 10)]);

        var service = CreateService(db);
        Assert.Equal(1, await service.SincronizarMateriaPrimaAsync(lote.Lote.LoteCafeId, default));
        Assert.Equal(1, await db.CostosLoteMateriaPrimaDetalle.CountAsync());

        db.ChangeTracker.Clear();
        var movimiento = await db.MovimientosInventarioCompraCafe.SingleAsync(x =>
            x.LoteCafeId == lote.Lote.LoteCafeId &&
            x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote);
        db.MovimientosInventarioCompraCafe.Remove(movimiento);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var cambios = await service.SincronizarMateriaPrimaAsync(lote.Lote.LoteCafeId, default);

        Assert.Equal(1, cambios);
        var row = await db.CostosLote.AsNoTracking().SingleAsync();
        Assert.Equal(EstadoCosto.Anulado, row.EstadoCosto);
        Assert.Equal(0, await db.CostosLoteMateriaPrimaDetalle.CountAsync());
        Assert.Equal(
            0,
            await service.SincronizarMateriaPrimaAsync(lote.Lote.LoteCafeId, default));
    }

    [Fact]
    public async Task SincronizarMateriaPrima_EditaConsumosAntesDeVentas_ActualizaFilaYDetalles()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var compraA = await CostoLoteTestData.SeedCompraAsync(
            db,
            2_000_000m,
            500m,
            400m,
            secadoCompleto: true);
        var compraB = await CostoLoteTestData.SeedCompraAsync(
            db,
            1_800_000m,
            300m,
            250m,
            secadoCompleto: true);
        var compraC = await CostoLoteTestData.SeedCompraAsync(db, 600_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-EDICION-CONSUMOS",
            CostoLoteTestData.FechaProduccion,
            [
                new ConsumoCompraSeed(compraA, 60m),
                new ConsumoCompraSeed(compraB, 20m),
            ],
            [new IngresoLoteSeed(presentacion, tipo, 10)]);

        var service = CreateService(db);
        Assert.Equal(1, await service.SincronizarMateriaPrimaAsync(lote.Lote.LoteCafeId, default));
        var original = await db.CostosLote.AsNoTracking().SingleAsync();

        db.ChangeTracker.Clear();
        var movimientos = await db.MovimientosInventarioCompraCafe
            .Where(x => x.LoteCafeId == lote.Lote.LoteCafeId &&
                        x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote)
            .OrderBy(x => x.MovimientoInventarioCompraCafeId)
            .ToListAsync();
        var movA = movimientos.Single(x => x.CompraCafeId == compraA.CompraCafeId);
        var movB = movimientos.Single(x => x.CompraCafeId == compraB.CompraCafeId);
        movA.PesoKg = 45m;
        movB.PesoKg = 25m;
        db.MovimientosInventarioCompraCafe.Add(new MovimientoInventarioCompraCafe
        {
            CompraCafeId = compraC.CompraCafeId,
            LoteCafeId = lote.Lote.LoteCafeId,
            TipoMovimiento = TipoMovimientoInventarioCompraCafe.ConsumoLote,
            PesoKg = 10m,
            FechaMovimiento = lote.Lote.FechaProduccion.AddDays(1).ToUtcStartOfBusinessDay(),
            Referencia = "LOTE-EDICION-CONSUMOS",
            CreadoEn = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var cambios = await service.SincronizarMateriaPrimaAsync(lote.Lote.LoteCafeId, default);

        Assert.Equal(1, cambios);
        var row = await db.CostosLote.AsNoTracking().SingleAsync();
        Assert.Equal(original.CostoLoteId, row.CostoLoteId);
        Assert.Equal(80m, row.BaseCantidad);
        Assert.Equal(465_000m, row.Monto);
        Assert.Equal(5_812.5m, row.TarifaAplicada);
        Assert.Equal(lote.Lote.FechaProduccion.AddDays(1), row.FechaCosto);

        var detalles = await db.CostosLoteMateriaPrimaDetalle
            .AsNoTracking()
            .OrderBy(x => x.CompraCafeId)
            .ToListAsync();
        Assert.Equal(3, detalles.Count);
        Assert.Equal(row.Monto, detalles.Sum(d => d.Monto));
        Assert.Equal(row.BaseCantidad, detalles.Sum(d => d.PesoConsumidoKg));
        Assert.Equal(225_000m, detalles.Single(d => d.CompraCafeId == compraA.CompraCafeId).Monto);
        Assert.Equal(180_000m, detalles.Single(d => d.CompraCafeId == compraB.CompraCafeId).Monto);
        Assert.Equal(60_000m, detalles.Single(d => d.CompraCafeId == compraC.CompraCafeId).Monto);

        Assert.Equal(0, await service.SincronizarMateriaPrimaAsync(lote.Lote.LoteCafeId, default));
        Assert.Equal(1, await db.CostosLote.CountAsync());
        Assert.Equal(3, await db.CostosLoteMateriaPrimaDetalle.CountAsync());
    }

    [Fact]
    public async Task SincronizarMateriaPrima_IgnoraConsumosNoVigentes()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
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
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-CONSUMO-NO-VIGENTE",
            CostoLoteTestData.FechaProduccion,
            [
                new ConsumoCompraSeed(compraA, 60m),
                new ConsumoCompraSeed(compraB, 20m),
            ],
            [new IngresoLoteSeed(presentacion, tipo, 10)]);

        var reemplazado = await db.MovimientosInventarioCompraCafe.SingleAsync(x =>
            x.LoteCafeId == lote.Lote.LoteCafeId &&
            x.CompraCafeId == compraB.CompraCafeId &&
            x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote);
        reemplazado.ConsumoVigente = false;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var service = CreateService(db);
        var cambios = await service.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);

        Assert.Equal(1, cambios);
        var row = await db.CostosLote.AsNoTracking().SingleAsync();
        Assert.Equal(60m, row.BaseCantidad);
        Assert.Equal(300_000m, row.Monto);
        var detalle = await db.CostosLoteMateriaPrimaDetalle.AsNoTracking().SingleAsync();
        Assert.Equal(compraA.CompraCafeId, detalle.CompraCafeId);
        Assert.Equal(60m, detalle.PesoConsumidoKg);
        Assert.NotEqual(compraB.CompraCafeId, detalle.CompraCafeId);
    }

    [Fact]
    public async Task SincronizarMateriaPrima_DespuesDeVentas_ActualizaCostoYGeneraAjusteEnLineaSinCosto()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var compraA = await CostoLoteTestData.SeedCompraAsync(
            db,
            2_000_000m,
            500m,
            400m,
            secadoCompleto: true);
        var compraB = await CostoLoteTestData.SeedCompraAsync(
            db,
            1_800_000m,
            300m,
            250m,
            secadoCompleto: true);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-BLOQUEO-VENTAS",
            CostoLoteTestData.FechaProduccion,
            [
                new ConsumoCompraSeed(compraA, 60m),
                new ConsumoCompraSeed(compraB, 20m),
            ],
            [new IngresoLoteSeed(presentacion, tipo, 10)]);

        var service = CreateService(db);
        Assert.Equal(1, await service.SincronizarMateriaPrimaAsync(lote.Lote.LoteCafeId, default));
        var venta = await CostoLoteTestData.SeedVentaAsync(
            db,
            lote,
            lote.Existencias[0],
            cantidadPaquetes: 2,
            precioUnitario: 20_000m,
            vincularLote: true);
        var ventaDetalle = await db.VentaDetalles
            .AsNoTracking()
            .SingleAsync(d => d.VentaId == venta.VentaId);

        db.ChangeTracker.Clear();
        var movimientos = await db.MovimientosInventarioCompraCafe
            .Where(x => x.LoteCafeId == lote.Lote.LoteCafeId &&
                        x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote)
            .OrderBy(x => x.CompraCafeId)
            .ToListAsync();
        movimientos[0].PesoKg = 5m;
        db.MovimientosInventarioCompraCafe.Remove(movimientos[1]);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var cambios = await service.SincronizarMateriaPrimaAsync(lote.Lote.LoteCafeId, default);

        Assert.Equal(1, cambios);
        var row = await db.CostosLote.AsNoTracking().SingleAsync();
        Assert.Equal(5m, row.BaseCantidad);
        Assert.Equal(5_000m, row.TarifaAplicada);
        Assert.Equal(25_000m, row.Monto);
        Assert.Equal(EstadoCosto.Activo, row.EstadoCosto);
        var detalle = Assert.Single(
            await db.CostosLoteMateriaPrimaDetalle.AsNoTracking().ToListAsync());
        Assert.Equal(25_000m, detalle.Monto);
        Assert.Equal(5m, detalle.PesoConsumidoKg);

        var ajuste = Assert.Single(await db.AjustesCostoVenta.AsNoTracking().ToListAsync());
        Assert.Equal(row.CostoLoteId, ajuste.CostoLoteId);
        Assert.Equal(venta.VentaId, ajuste.VentaId);
        Assert.Equal(ventaDetalle.VentaDetalleId, ajuste.VentaDetalleId);
        Assert.Equal(2, ajuste.CantidadPaquetes);
        Assert.Equal(0m, ajuste.CostoUnitarioAnterior);
        Assert.Equal(2_500m, ajuste.CostoUnitarioNuevo);
        Assert.Equal(5_000m, ajuste.Monto);
        Assert.Equal("Costo posterior: Materia prima", ajuste.Observacion);

        var detallePersistido = await db.VentaDetalles.AsNoTracking()
            .SingleAsync(d => d.VentaDetalleId == ventaDetalle.VentaDetalleId);
        Assert.Null(detallePersistido.CostoProduccionTotalAplicado);
        Assert.Null(detallePersistido.CostoUnitarioProduccionAplicado);
        Assert.Null(detallePersistido.TipoCosteoAplicado);
    }

    [Fact]
    public async Task SincronizarMateriaPrima_ConVentaActivaConSnapshot_GeneraDeltaSinAlterarSnapshot()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-MATERIA-VENTA-ACTIVA",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 10)]);

        var service = CreateService(db);
        Assert.Equal(1, await service.SincronizarMateriaPrimaAsync(lote.Lote.LoteCafeId, default));
        var venta = await CostoLoteTestData.SeedVentaAsync(
            db,
            lote,
            lote.Existencias[0],
            cantidadPaquetes: 2,
            precioUnitario: 20_000m,
            vincularLote: true);
        var ventaDetalle = await db.VentaDetalles.SingleAsync(d => d.VentaId == venta.VentaId);
        ventaDetalle.CostoUnitarioProduccionAplicado = 10_000m;
        ventaDetalle.CostoProduccionTotalAplicado = 20_000m;
        ventaDetalle.TipoCosteoAplicado = TipoCosteoAplicado.Real;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var movimiento = await db.MovimientosInventarioCompraCafe.SingleAsync(x =>
            x.LoteCafeId == lote.Lote.LoteCafeId &&
            x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote);
        movimiento.PesoKg = 20m;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var cambios = await service.SincronizarMateriaPrimaAsync(lote.Lote.LoteCafeId, default);

        Assert.Equal(1, cambios);
        var materia = await db.CostosLote.AsNoTracking().SingleAsync();
        Assert.Equal(200_000m, materia.Monto);

        var ajuste = Assert.Single(await db.AjustesCostoVenta.AsNoTracking().ToListAsync());
        Assert.Equal(materia.CostoLoteId, ajuste.CostoLoteId);
        Assert.Equal(ventaDetalle.VentaDetalleId, ajuste.VentaDetalleId);
        Assert.Equal(10_000m, ajuste.CostoUnitarioAnterior);
        Assert.Equal(20_000m, ajuste.CostoUnitarioNuevo);
        Assert.Equal(20_000m, ajuste.Monto);

        var detallePersistido = await db.VentaDetalles.AsNoTracking()
            .SingleAsync(d => d.VentaDetalleId == ventaDetalle.VentaDetalleId);
        Assert.Equal(10_000m, detallePersistido.CostoUnitarioProduccionAplicado);
        Assert.Equal(20_000m, detallePersistido.CostoProduccionTotalAplicado);
        Assert.Equal(TipoCosteoAplicado.Real, detallePersistido.TipoCosteoAplicado);
    }

    [Fact]
    public async Task SincronizarMateriaPrima_MultiplesCambios_AcumulaAjustesSobreCostoEfectivo()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-MATERIA-ACUMULADO",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 10)]);

        var service = CreateService(db);
        Assert.Equal(1, await service.SincronizarMateriaPrimaAsync(lote.Lote.LoteCafeId, default));
        var venta = await CostoLoteTestData.SeedVentaAsync(
            db,
            lote,
            lote.Existencias[0],
            cantidadPaquetes: 1,
            precioUnitario: 20_000m,
            vincularLote: true);
        var ventaDetalle = await db.VentaDetalles.SingleAsync(d => d.VentaId == venta.VentaId);
        ventaDetalle.CostoUnitarioProduccionAplicado = 10_000m;
        ventaDetalle.CostoProduccionTotalAplicado = 10_000m;
        ventaDetalle.TipoCosteoAplicado = TipoCosteoAplicado.Real;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var movimiento = await db.MovimientosInventarioCompraCafe.SingleAsync(x =>
            x.LoteCafeId == lote.Lote.LoteCafeId &&
            x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote);
        movimiento.PesoKg = 20m;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        Assert.Equal(1, await service.SincronizarMateriaPrimaAsync(lote.Lote.LoteCafeId, default));

        db.ChangeTracker.Clear();
        movimiento = await db.MovimientosInventarioCompraCafe.SingleAsync(x =>
            x.LoteCafeId == lote.Lote.LoteCafeId &&
            x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote);
        movimiento.PesoKg = 35m;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        Assert.Equal(1, await service.SincronizarMateriaPrimaAsync(lote.Lote.LoteCafeId, default));

        Assert.Equal(
            0,
            await service.SincronizarMateriaPrimaAsync(lote.Lote.LoteCafeId, default));

        var ajustes = await db.AjustesCostoVenta.AsNoTracking()
            .OrderBy(a => a.AjusteCostoVentaId)
            .ToListAsync();
        Assert.Equal(2, ajustes.Count);
        Assert.All(
            ajustes,
            a =>
            {
                Assert.Equal(ventaDetalle.VentaId, a.VentaId);
                Assert.Equal(ventaDetalle.VentaDetalleId, a.VentaDetalleId);
            });
        Assert.Equal(10_000m, ajustes[0].CostoUnitarioAnterior);
        Assert.Equal(20_000m, ajustes[0].CostoUnitarioNuevo);
        Assert.Equal(10_000m, ajustes[0].Monto);
        Assert.Equal(20_000m, ajustes[1].CostoUnitarioAnterior);
        Assert.Equal(35_000m, ajustes[1].CostoUnitarioNuevo);
        Assert.Equal(15_000m, ajustes[1].Monto);
        Assert.Equal(25_000m, ajustes.Sum(a => a.Monto));

        var detallePersistido = await db.VentaDetalles.AsNoTracking()
            .SingleAsync(d => d.VentaDetalleId == ventaDetalle.VentaDetalleId);
        Assert.Equal(10_000m, detallePersistido.CostoProduccionTotalAplicado);
        Assert.Equal(
            35_000m,
            CosteoReglas.RedondearMoneda(
                detallePersistido.CostoProduccionTotalAplicado!.Value +
                ajustes.Sum(a => a.Monto)));
    }

    [Fact]
    public async Task SincronizarMateriaPrima_ConVentaCancelada_NoGeneraAjuste()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-MATERIA-VENTA-CANCELADA",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 10)]);

        var service = CreateService(db);
        Assert.Equal(1, await service.SincronizarMateriaPrimaAsync(lote.Lote.LoteCafeId, default));
        var ventaActiva = await CostoLoteTestData.SeedVentaAsync(
            db,
            lote,
            lote.Existencias[0],
            cantidadPaquetes: 1,
            precioUnitario: 20_000m,
            vincularLote: true);
        var ventaCancelada = await CostoLoteTestData.SeedVentaAsync(
            db,
            lote,
            lote.Existencias[0],
            cantidadPaquetes: 1,
            precioUnitario: 20_000m,
            vincularLote: true);
        var cancelada = await db.Ventas.SingleAsync(v => v.VentaId == ventaCancelada.VentaId);
        cancelada.Estado = EstadoVenta.Cancelada;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var movimiento = await db.MovimientosInventarioCompraCafe.SingleAsync(x =>
            x.LoteCafeId == lote.Lote.LoteCafeId &&
            x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote);
        movimiento.PesoKg = 20m;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        Assert.Equal(1, await service.SincronizarMateriaPrimaAsync(lote.Lote.LoteCafeId, default));

        var ajuste = Assert.Single(await db.AjustesCostoVenta.AsNoTracking().ToListAsync());
        Assert.Equal(ventaActiva.VentaId, ajuste.VentaId);
        Assert.NotEqual(ventaCancelada.VentaId, ajuste.VentaId);
        Assert.Equal(20_000m, ajuste.Monto);
        var detalleCancelado = await db.VentaDetalles.AsNoTracking()
            .SingleAsync(d => d.VentaId == ventaCancelada.VentaId);
        Assert.Null(detalleCancelado.CostoProduccionTotalAplicado);
    }

    [Fact]
    public async Task RegistrarGasto_ConContratoCompleto_CreaFilaSimplificada()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-GASTO-SIMPLIFICADO",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 10)]);

        var service = CreateService(db);
        var result = await service.RegistrarCostoAsync(
            lote.Lote.LoteCafeId,
            new RegistrarCostoLoteRequest
            {
                Concepto = "  Maquila  ",
                Monto = 200_000m,
            },
            usuarioId: 7,
            default);

        Assert.Equal(OperationStatus.Success, result.Status);
        var row = result.Value!;
        Assert.Equal(ClaseCostoLote.GastoAdicional, row.ClaseCostoLote);
        Assert.Equal(OrigenCosto.Manual, row.OrigenCosto);
        Assert.Equal(TipoCosteo.Real, row.TipoCosteo);
        Assert.Null(row.ConceptoCostoId);
        Assert.Null(row.PresentacionCafeId);
        Assert.Null(row.TipoCafeId);
        Assert.Equal("Maquila", row.Concepto);
        Assert.Equal("Maquila", row.ConceptoNombreAplicado);
        Assert.Equal(string.Empty, row.ConceptoCodigoAplicado);
        Assert.Equal(EtapaCosto.Produccion, row.EtapaAplicada);
        Assert.Equal(CategoriaCosto.Otro, row.CategoriaAplicada);
        Assert.Null(row.BaseCantidad);
        Assert.Null(row.TarifaAplicada);
        Assert.Equal(0m, row.PorcentajeDesperdicioAplicado);
        Assert.Equal(200_000m, row.Monto);
        Assert.Equal(DateOnly.FromDateTime(Now.UtcDateTime.Date), row.FechaCosto);
        Assert.Equal(EstadoCosto.Activo, row.EstadoCosto);
        Assert.Equal(7, row.UsuarioId);

        var stored = await db.CostosLote.AsNoTracking().SingleAsync();
        Assert.Equal(row.CostoLoteId, stored.CostoLoteId);
        Assert.Equal("Maquila", stored.ConceptoNombreAplicado);
        Assert.Equal(string.Empty, stored.ConceptoCodigoAplicado);
        Assert.Equal(EtapaCosto.Produccion, stored.EtapaAplicada);
        Assert.Equal(CategoriaCosto.Otro, stored.CategoriaAplicada);
        Assert.Equal(Now.UtcDateTime, stored.CreadoEn);
    }

    [Fact]
    public async Task RegistrarGasto_PermiteVariosMismoConceptoYConceptoNuevoSinCatalogo()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-GASTOS-DUPLICADOS",
            CostoLoteTestData.FechaProduccion,
            null,
            [new IngresoLoteSeed(presentacion, tipo, 10)]);

        var service = CreateService(db);
        var primero = await service.RegistrarCostoAsync(
            lote.Lote.LoteCafeId,
            new RegistrarCostoLoteRequest { Concepto = "Maquila", Monto = 100.50m },
            null,
            default);
        var segundo = await service.RegistrarCostoAsync(
            lote.Lote.LoteCafeId,
            new RegistrarCostoLoteRequest { Concepto = "Maquila", Monto = 50.25m },
            null,
            default);
        var nuevo = await service.RegistrarCostoAsync(
            lote.Lote.LoteCafeId,
            new RegistrarCostoLoteRequest
            {
                Concepto = "Concepto nuevo sin catálogo",
                Monto = 10m,
            },
            null,
            default);

        Assert.Equal(OperationStatus.Success, primero.Status);
        Assert.Equal(OperationStatus.Success, segundo.Status);
        Assert.Equal(OperationStatus.Success, nuevo.Status);
        Assert.Equal(3, await db.CostosLote.CountAsync());
        Assert.All(
            await db.CostosLote.AsNoTracking().ToListAsync(),
            row =>
            {
                Assert.Equal(ClaseCostoLote.GastoAdicional, row.ClaseCostoLote);
                Assert.Null(row.ConceptoCostoId);
                Assert.Equal(TipoCosteo.Real, row.TipoCosteo);
            });

        var listado = await service.ListarCostosAsync(lote.Lote.LoteCafeId, default);
        Assert.Equal(OperationStatus.Success, listado.Status);
        Assert.Equal(3, listado.Value!.Costos.Count);
        Assert.Equal(160.75m, listado.Value.TotalReal);
        Assert.Equal(2, listado.Value.Costos.Count(c => c.Concepto == "Maquila"));
    }

    [Fact]
    public async Task RegistrarGasto_ValidaConceptoMontoYFechaDeProduccion()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-VALIDACIONES-GASTO",
            CostoLoteTestData.FechaProduccion,
            null,
            [new IngresoLoteSeed(presentacion, tipo, 10)]);
        var loteFuturo = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-FUTURO-GASTO",
            Now.Date.AddDays(1),
            null,
            [new IngresoLoteSeed(presentacion, tipo, 5)]);
        var service = CreateService(db);

        foreach (var concepto in new[] { null, "", "   ", new string('A', 151) })
        {
            var result = await service.RegistrarCostoAsync(
                lote.Lote.LoteCafeId,
                new RegistrarCostoLoteRequest { Concepto = concepto, Monto = 100m },
                null,
                default);
            Assert.Equal(OperationStatus.ValidationFailed, result.Status);
            Assert.Contains(
                nameof(RegistrarCostoLoteRequest.Concepto),
                result.Errors.Keys);
        }

        foreach (var monto in new decimal?[] { null, 0m, -10m, 12.345m })
        {
            var result = await service.RegistrarCostoAsync(
                lote.Lote.LoteCafeId,
                new RegistrarCostoLoteRequest { Concepto = "Maquila", Monto = monto },
                null,
                default);
            Assert.Equal(OperationStatus.ValidationFailed, result.Status);
            Assert.Contains(
                nameof(RegistrarCostoLoteRequest.Monto),
                result.Errors.Keys);
        }

        var fechaInvalida = await service.RegistrarCostoAsync(
            loteFuturo.Lote.LoteCafeId,
            new RegistrarCostoLoteRequest { Concepto = "Maquila", Monto = 100m },
            null,
            default);
        Assert.Equal(OperationStatus.ValidationFailed, fechaInvalida.Status);
        Assert.Contains(nameof(CostoLote.FechaCosto), fechaInvalida.Errors.Keys);
        Assert.Equal(0, await db.CostosLote.CountAsync());
    }

    [Fact]
    public async Task EditarYAnular_CualquierCostoSalvoMateriaPrima_AntesYDespuesDeVender()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-EDITABLE",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 10)]);

        var service = CreateService(db);
        await service.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);

        var creado = await service.RegistrarCostoAsync(
            lote.Lote.LoteCafeId,
            new RegistrarCostoLoteRequest
            {
                Concepto = "Maquila",
                Monto = 1_000m,
            },
            null,
            default);
        Assert.Equal(OperationStatus.Success, creado.Status);

        var actualizado = await service.ActualizarCostoAsync(
            lote.Lote.LoteCafeId,
            creado.Value!.CostoLoteId,
            new ActualizarCostoLoteRequest
            {
                Concepto = "  Maquila corregida  ",
                Monto = 1_100.50m,
            },
            null,
            default);
        Assert.Equal(OperationStatus.Success, actualizado.Status);
        Assert.Equal("Maquila corregida", actualizado.Value!.Concepto);
        Assert.Equal("Maquila corregida", actualizado.Value.ConceptoNombreAplicado);
        Assert.Equal(string.Empty, actualizado.Value.ConceptoCodigoAplicado);
        Assert.Equal(1_100.50m, actualizado.Value.Monto);
        Assert.Equal(DateOnly.FromDateTime(Now.UtcDateTime.Date), actualizado.Value.FechaCosto);

        var anulable = await service.RegistrarCostoAsync(
            lote.Lote.LoteCafeId,
            new RegistrarCostoLoteRequest
            {
                Concepto = "Otro gasto",
                Monto = 500m,
            },
            null,
            default);
        var anulado = await service.AnularCostoAsync(
            lote.Lote.LoteCafeId,
            anulable.Value!.CostoLoteId,
            null,
            default);
        Assert.Equal(OperationStatus.Success, anulado.Status);
        Assert.Equal(
            EstadoCosto.Anulado,
            (await db.CostosLote.AsNoTracking().SingleAsync(
                x => x.CostoLoteId == anulable.Value.CostoLoteId)).EstadoCosto);

        var materia = await db.CostosLote.AsNoTracking().SingleAsync(
            x => x.ClaseCostoLote == ClaseCostoLote.MateriaPrima);
        var materiaUpdate = await service.ActualizarCostoAsync(
            lote.Lote.LoteCafeId,
            materia.CostoLoteId,
            new ActualizarCostoLoteRequest { Concepto = "Materia", Monto = 1m },
            null,
            default);
        Assert.Equal(OperationStatus.ValidationFailed, materiaUpdate.Status);
        var materiaDelete = await service.AnularCostoAsync(
            lote.Lote.LoteCafeId,
            materia.CostoLoteId,
            null,
            default);
        Assert.Equal(OperationStatus.ValidationFailed, materiaDelete.Status);

        await CostoLoteTestData.SeedVentaAsync(
            db,
            lote,
            lote.Existencias[0],
            cantidadPaquetes: 2,
            precioUnitario: 10_000m);

        var updateDespues = await service.ActualizarCostoAsync(
            lote.Lote.LoteCafeId,
            creado.Value.CostoLoteId,
            new ActualizarCostoLoteRequest { Concepto = "Maquila", Monto = 1_200m },
            null,
            default);
        Assert.Equal(OperationStatus.Success, updateDespues.Status);
        Assert.Equal(1_200m, updateDespues.Value!.Monto);

        var deleteDespues = await service.AnularCostoAsync(
            lote.Lote.LoteCafeId,
            creado.Value.CostoLoteId,
            null,
            default);
        Assert.Equal(OperationStatus.Success, deleteDespues.Status);
        Assert.Equal(
            EstadoCosto.Anulado,
            (await db.CostosLote.AsNoTracking().SingleAsync(
                x => x.CostoLoteId == creado.Value.CostoLoteId)).EstadoCosto);

        var ajuste = await CostoLoteTestData.SeedAjusteHistoricoAsync(
            db,
            lote.Lote.LoteCafeId,
            materia.CostoLoteId,
            -100m,
            "Corrección de factura",
            CostoLoteTestData.FechaProduccion);
        Assert.Equal(ClaseCostoLote.Ajuste, ajuste.ClaseCostoLote);
        Assert.Equal(TipoCosteo.Ajuste, ajuste.TipoCosteo);
        Assert.Equal(OrigenCosto.Ajuste, ajuste.OrigenCosto);
        Assert.Equal(materia.CostoLoteId, ajuste.CostoRelacionadoId);
        Assert.Equal(-100m, ajuste.Monto);
        Assert.Equal("Materia prima", ajuste.Concepto);
        Assert.Equal("Materia prima", ajuste.ConceptoNombreAplicado);

        var ajusteEditado = await service.ActualizarCostoAsync(
            lote.Lote.LoteCafeId,
            ajuste.CostoLoteId,
            new ActualizarCostoLoteRequest { Concepto = "Materia prima", Monto = -150m },
            null,
            default);
        Assert.Equal(OperationStatus.Success, ajusteEditado.Status);
        Assert.Equal(-150m, ajusteEditado.Value!.Monto);
        Assert.Equal(materia.CostoLoteId, ajusteEditado.Value.CostoRelacionadoId);

        var ajusteAnulado = await service.AnularCostoAsync(
            lote.Lote.LoteCafeId,
            ajuste.CostoLoteId,
            null,
            default);
        Assert.Equal(OperationStatus.Success, ajusteAnulado.Status);
        Assert.Equal(
            EstadoCosto.Anulado,
            (await db.CostosLote.AsNoTracking().SingleAsync(
                x => x.CostoLoteId == ajuste.CostoLoteId)).EstadoCosto);

        var listado = await service.ListarCostosAsync(lote.Lote.LoteCafeId, default);
        Assert.Equal(OperationStatus.Success, listado.Status);
        Assert.True(listado.Value!.LoteTieneVentas);
    }

    [Fact]
    public async Task AnularCostosLote_MarcaTodosLosActivosSinBorrarlos()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-ANULACION",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 20)]);

        var service = CreateService(db);
        await service.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);
        var manual = await service.RegistrarCostoAsync(
            lote.Lote.LoteCafeId,
            new RegistrarCostoLoteRequest
            {
                Concepto = "Tostión",
                Monto = 1_000m,
            },
            null,
            default);
        Assert.Equal(OperationStatus.Success, manual.Status);
        var total = await db.CostosLote.CountAsync();
        Assert.Equal(2, total);

        var anulados = await service.AnularCostosLoteAsync(
            lote.Lote.LoteCafeId,
            usuarioId: 3,
            default);

        Assert.Equal(2, anulados);
        Assert.Equal(total, await db.CostosLote.CountAsync());
        Assert.All(
            await db.CostosLote.AsNoTracking().ToListAsync(),
            x =>
            {
                Assert.Equal(EstadoCosto.Anulado, x.EstadoCosto);
                Assert.Equal(3, x.UsuarioId);
            });
    }
    [Fact]
    public async Task SincronizarMateriaPrima_LoteBloqueado_NoModificaCostos()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-SYNC-BLOQUEADO",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 10)]);

        var service = CreateService(db);
        Assert.Equal(1, await service.SincronizarMateriaPrimaAsync(
            lote.Lote.LoteCafeId,
            default));

        db.ChangeTracker.Clear();
        var movimiento = await db.MovimientosInventarioCompraCafe.SingleAsync(x =>
            x.LoteCafeId == lote.Lote.LoteCafeId &&
            x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote);
        db.MovimientosInventarioCompraCafe.Remove(movimiento);
        var entidadLote = await db.LotesCafeTerminado.SingleAsync(x =>
            x.LoteCafeId == lote.Lote.LoteCafeId);
        entidadLote.Estado = EstadoLoteCafe.Bloqueado;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var cambios = await service.SincronizarMateriaPrimaAsync(
            lote.Lote.LoteCafeId,
            default);

        Assert.Equal(0, cambios);
        var row = await db.CostosLote.AsNoTracking().SingleAsync();
        Assert.Equal(EstadoCosto.Activo, row.EstadoCosto);
        Assert.Equal(1, await db.CostosLoteMateriaPrimaDetalle.CountAsync());
    }

    [Fact]
    public async Task SincronizarMateriaPrima_ConMovimientosPosteriores_NoModificaCostos()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-SYNC-MOVIMIENTO",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 10)]);

        var service = CreateService(db);
        Assert.Equal(1, await service.SincronizarMateriaPrimaAsync(
            lote.Lote.LoteCafeId,
            default));

        db.ChangeTracker.Clear();
        var movimientoConsumo = await db.MovimientosInventarioCompraCafe.SingleAsync(x =>
            x.LoteCafeId == lote.Lote.LoteCafeId &&
            x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote);
        db.MovimientosInventarioCompraCafe.Remove(movimientoConsumo);
        db.MovimientosLoteCafe.Add(new MovimientoLoteCafe
        {
            LoteCafeExistenciaId = lote.Existencias[0].LoteCafeExistenciaId,
            TipoMovimiento = TipoMovimientoLoteCafe.AjustePositivo,
            OrigenMovimiento = OrigenMovimientoLoteCafe.Ajuste,
            CantidadPaquetes = 1,
            PesoNetoKg = 0.25m,
            FechaMovimiento = CostoLoteTestData.FechaProduccion.AddDays(1).ToUtcStartOfBusinessDay(),
            Observacion = "Ajuste posterior.",
            CreadoEn = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var cambios = await service.SincronizarMateriaPrimaAsync(
            lote.Lote.LoteCafeId,
            default);

        Assert.Equal(0, cambios);
        var row = await db.CostosLote.AsNoTracking().SingleAsync();
        Assert.Equal(EstadoCosto.Activo, row.EstadoCosto);
        Assert.Equal(1, await db.CostosLoteMateriaPrimaDetalle.CountAsync());
    }

    [Fact]
    public async Task SincronizarMateriaPrima_SinParametrosCosteo_NoModificaCostos()
    {
        await using var db = CreateDbContext();
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-SYNC-SIN-PARAMETROS",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 10)]);

        var service = CreateService(db);
        var cambios = await service.SincronizarMateriaPrimaAsync(
            lote.Lote.LoteCafeId,
            default);

        Assert.Equal(0, cambios);
        Assert.Equal(0, await db.CostosLote.CountAsync());
        Assert.Equal(0, await db.CostosLoteMateriaPrimaDetalle.CountAsync());
    }

    [Fact]
    public async Task SincronizarMateriaPrima_FilaLegadaDuplicada_RegeneraDetallesSinDuplicarlos()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-SYNC-DUPLICADO",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 10)]);

        var service = CreateService(db);
        Assert.Equal(1, await service.SincronizarMateriaPrimaAsync(
            lote.Lote.LoteCafeId,
            default));

        db.ChangeTracker.Clear();
        var principal = await db.CostosLote.AsNoTracking().SingleAsync();
        var extra = new CostoLote
        {
            LoteCafeId = lote.Lote.LoteCafeId,
            ClaseCostoLote = ClaseCostoLote.GastoAdicional,
            OrigenCosto = OrigenCosto.MateriaPrimaAutomatica,
            TipoCosteo = TipoCosteo.Real,
            Concepto = "Materia prima duplicada legada",
            ConceptoCodigoAplicado = "MATERIA_PRIMA_DUP",
            ConceptoNombreAplicado = "Materia prima duplicada legada",
            EtapaAplicada = EtapaCosto.Produccion,
            CategoriaAplicada = CategoriaCosto.MateriaPrima,
            Monto = 1m,
            FechaCosto = CostoLoteTestData.FechaProduccion.ToDateOnly(),
            EstadoCosto = EstadoCosto.Activo,
            CreadoEn = DateTime.UtcNow,
        };
        db.CostosLote.Add(extra);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var cambios = await service.SincronizarMateriaPrimaAsync(
            lote.Lote.LoteCafeId,
            default);

        Assert.Equal(1, cambios);
        var rows = await db.CostosLote.AsNoTracking()
            .Where(x => x.LoteCafeId == lote.Lote.LoteCafeId)
            .ToListAsync();
        Assert.Equal(2, rows.Count);
        Assert.Single(rows, x =>
            x.CostoLoteId == principal.CostoLoteId &&
            x.EstadoCosto == EstadoCosto.Activo);
        Assert.Equal(
            EstadoCosto.Anulado,
            rows.Single(x => x.CostoLoteId == extra.CostoLoteId).EstadoCosto);
        var detalles = await db.CostosLoteMateriaPrimaDetalle.AsNoTracking()
            .Where(x => x.CostoLoteId == principal.CostoLoteId)
            .ToListAsync();
        var detalle = Assert.Single(detalles);
        Assert.Equal(10m, detalle.PesoConsumidoKg);
    }
    private static ProyectoCafeDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseInMemoryDatabase($"costo-lote-service-{Guid.NewGuid():N}")
            .Options;

        return new ProyectoCafeDbContext(options);
    }

    private static CostoLoteService CreateService(ProyectoCafeDbContext db) =>
        new(
            new CostoLoteRepository(db),
            new CatalogoCostoRepository(db),
            new CostoLoteCalculadora(
                new CostoLoteRepository(db),
                new CatalogoCostoRepository(db)),
            new UnitOfWork(db),
            new FixedTimeProvider(Now));

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
