using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Infrastructure.Repositories;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class CostoLoteServiceTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task GenerarCostosIniciales_ConDosCompras_CreaMateriaPrimaYEstimadosIdempotentes()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(
            db,
            new DateTime(2026, 1, 1));
        var materiaPrima = await CostoLoteTestData.SeedMateriaPrimaAsync(db);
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
        await CostoLoteTestData.SeedTarifaAsync(db, tostion, 1500m);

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
        var agregados = await service.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);

        Assert.Equal(4, agregados);

        var rows = await db.CostosLote.AsNoTracking().ToListAsync();
        Assert.Equal(4, rows.Count);

        var materia = rows
            .Where(x => x.ConceptoCostoId == materiaPrima.ConceptoCostoId)
            .OrderBy(x => x.BaseCantidad)
            .ToArray();
        Assert.Equal(2, materia.Length);
        Assert.All(materia, x =>
        {
            Assert.Equal(TipoCosteo.Real, x.TipoCosteo);
            Assert.Equal(OrigenCosto.MateriaPrimaAutomatica, x.OrigenCosto);
            Assert.NotNull(x.MovimientoInventarioCompraCafeId);
        });
        Assert.Equal(300_000m, materia.Single(x => x.BaseCantidad == 60m).Monto);
        Assert.Equal(5_000m, materia.Single(x => x.BaseCantidad == 60m).TarifaAplicada);
        Assert.Equal(144_000m, materia.Single(x => x.BaseCantidad == 20m).Monto);
        Assert.Equal(7_200m, materia.Single(x => x.BaseCantidad == 20m).TarifaAplicada);

        var trillaRow = rows.Single(x => x.ConceptoCostoId == trilla.ConceptoCostoId);
        Assert.Equal(TipoCosteo.Estimado, trillaRow.TipoCosteo);
        Assert.Equal(OrigenCosto.EstimadoAutomatico, trillaRow.OrigenCosto);
        Assert.Equal(80m, trillaRow.BaseCantidad);
        Assert.Equal(16_000m, trillaRow.Monto);

        var tostionRow = rows.Single(x => x.ConceptoCostoId == tostion.ConceptoCostoId);
        Assert.Equal(67.984m, tostionRow.BaseCantidad);
        Assert.Equal(101_976m, tostionRow.Monto);

        var segunda = await service.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);
        Assert.Equal(0, segunda);
        Assert.Equal(4, await db.CostosLote.CountAsync());
    }

    [Fact]
    public async Task GenerarCostosIniciales_LoteAnteriorAFechaInicio_NoCostea()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 12, 1));
        var materiaPrima = await CostoLoteTestData.SeedMateriaPrimaAsync(db);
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
        var agregados = await service.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);

        Assert.Equal(0, agregados);
        Assert.Equal(0, await db.CostosLote.CountAsync());
    }

    [Fact]
    public async Task GenerarEstimados_SinTarifaVigente_OmiteSinBloquear()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var materiaPrima = await CostoLoteTestData.SeedMateriaPrimaAsync(db);
        await CostoLoteTestData.SeedConceptoAsync(
            db,
            "MAQUILA_SIN_TARIFA",
            BaseCalculoConcepto.PorKgMateriaPrima,
            generaEstimado: true);
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-SIN-TARIFA",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 20)]);

        var service = CreateService(db);
        var agregados = await service.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);

        Assert.Equal(1, agregados);
        var row = Assert.Single(await db.CostosLote.ToListAsync());
        Assert.Equal(materiaPrima.ConceptoCostoId, row.ConceptoCostoId);
        Assert.Equal(TipoCosteo.Real, row.TipoCosteo);
    }

    [Fact]
    public async Task RegistrarCosto_DirectoPorPresentacion_CalculaConTarifaYDesperdicio()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        await CostoLoteTestData.SeedMateriaPrimaAsync(db);
        var empaque = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "EMPAQUE",
            BaseCalculoConcepto.PorUnidadEmpacada,
            requierePresentacion: true,
            categoria: CategoriaCosto.Empaque);
        var presentacion250 = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var presentacion454 = await CostoLoteTestData.SeedPresentacionAsync(db, "454G", 454);
        await CostoLoteTestData.SeedTarifaAsync(
            db,
            empaque,
            600m,
            presentacionCafeId: presentacion250.PresentacionCafeId,
            porcentajeDesperdicio: 1.5m);
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-EMPAQUE",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [
                new IngresoLoteSeed(presentacion250, tipo, 123),
                new IngresoLoteSeed(presentacion454, tipo, 71),
            ]);

        var service = CreateService(db);
        var result = await service.RegistrarCostoAsync(
            lote.Lote.LoteCafeId,
            new RegistrarCostoLoteRequest
            {
                ConceptoCostoId = empaque.ConceptoCostoId,
                PresentacionCafeId = presentacion250.PresentacionCafeId,
                TipoCafeId = tipo.TipoCafeId,
                TipoCosteo = TipoCosteo.Real,
                FechaCosto = CostoLoteTestData.FechaProduccion,
                ProveedorNombre = "Proveedor de bolsas",
                ReferenciaDocumento = "FAC-001",
            },
            usuarioId: 7,
            default);

        Assert.Equal(OperationStatus.Success, result.Status);
        var row = result.Value!;
        Assert.Equal(123m, row.BaseCantidad);
        Assert.Equal(600m, row.TarifaAplicada);
        Assert.Equal(1.5m, row.PorcentajeDesperdicioAplicado);
        Assert.Equal(74_907m, row.Monto);
        Assert.Equal(presentacion250.PresentacionCafeId, row.PresentacionCafeId);
        Assert.Equal("Proveedor de bolsas", row.ProveedorNombre);
        Assert.Equal("FAC-001", row.ReferenciaDocumento);
        Assert.Equal(7, row.UsuarioId);
    }

    [Fact]
    public async Task RegistrarEstimado_Duplicado_DevuelveValidacion()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        await CostoLoteTestData.SeedMateriaPrimaAsync(db);
        var transporte = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "TRANSPORTE",
            BaseCalculoConcepto.FijoPorLote,
            generaEstimado: true,
            categoria: CategoriaCosto.Transporte);
        await CostoLoteTestData.SeedTarifaAsync(db, transporte, 50_000m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-DUPLICADO",
            CostoLoteTestData.FechaProduccion,
            null,
            [new IngresoLoteSeed(presentacion, tipo, 10)]);

        var service = CreateService(db);
        await service.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);

        var duplicate = await service.RegistrarCostoAsync(
            lote.Lote.LoteCafeId,
            new RegistrarCostoLoteRequest
            {
                ConceptoCostoId = transporte.ConceptoCostoId,
                TipoCosteo = TipoCosteo.Estimado,
                Monto = 60_000m,
                FechaCosto = CostoLoteTestData.FechaProduccion,
            },
            null,
            default);

        Assert.Equal(OperationStatus.ValidationFailed, duplicate.Status);
        Assert.Contains(nameof(RegistrarCostoLoteRequest.TipoCosteo), duplicate.Errors.Keys);
        Assert.Equal(1, await db.CostosLote.CountAsync());
    }

    [Fact]
    public async Task EditarYAnular_AntesDeVender_Permitido_Despues_ExigeAjuste()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var materiaPrima = await CostoLoteTestData.SeedMateriaPrimaAsync(db);
        var servicio = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "SERVICIO_MANUAL",
            BaseCalculoConcepto.Manual,
            categoria: CategoriaCosto.Servicio);
        var otroServicio = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "SERVICIO_ANULABLE",
            BaseCalculoConcepto.Manual,
            categoria: CategoriaCosto.Servicio);
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-INMUTABLE",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 10)]);

        var service = CreateService(db);
        await service.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);

        var creado = await service.RegistrarCostoAsync(
            lote.Lote.LoteCafeId,
            new RegistrarCostoLoteRequest
            {
                ConceptoCostoId = servicio.ConceptoCostoId,
                TipoCosteo = TipoCosteo.Real,
                Monto = 1_000m,
                FechaCosto = CostoLoteTestData.FechaProduccion,
            },
            null,
            default);
        Assert.Equal(OperationStatus.Success, creado.Status);

        var actualizado = await service.ActualizarCostoAsync(
            lote.Lote.LoteCafeId,
            creado.Value!.CostoLoteId,
            new ActualizarCostoLoteRequest { Monto = 1_100m },
            null,
            default);
        Assert.Equal(OperationStatus.Success, actualizado.Status);
        Assert.Equal(1_100m, actualizado.Value!.Monto);

        var anulable = await service.RegistrarCostoAsync(
            lote.Lote.LoteCafeId,
            new RegistrarCostoLoteRequest
            {
                ConceptoCostoId = otroServicio.ConceptoCostoId,
                TipoCosteo = TipoCosteo.Real,
                Monto = 500m,
                FechaCosto = CostoLoteTestData.FechaProduccion,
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
            x => x.ConceptoCostoId == materiaPrima.ConceptoCostoId);
        var materiaUpdate = await service.ActualizarCostoAsync(
            lote.Lote.LoteCafeId,
            materia.CostoLoteId,
            new ActualizarCostoLoteRequest { Monto = 1m },
            null,
            default);
        Assert.Equal(OperationStatus.ValidationFailed, materiaUpdate.Status);

        await CostoLoteTestData.SeedVentaAsync(
            db,
            lote,
            lote.Existencias[0],
            cantidadPaquetes: 2,
            precioUnitario: 10_000m);

        var updateDespues = await service.ActualizarCostoAsync(
            lote.Lote.LoteCafeId,
            creado.Value.CostoLoteId,
            new ActualizarCostoLoteRequest { Monto = 1_200m },
            null,
            default);
        Assert.Equal(OperationStatus.ValidationFailed, updateDespues.Status);
        Assert.Contains(nameof(CostoLote.CostoLoteId), updateDespues.Errors.Keys);

        var deleteDespues = await service.AnularCostoAsync(
            lote.Lote.LoteCafeId,
            creado.Value.CostoLoteId,
            null,
            default);
        Assert.Equal(OperationStatus.ValidationFailed, deleteDespues.Status);

        var ajuste = await service.RegistrarAjusteAsync(
            lote.Lote.LoteCafeId,
            new RegistrarAjusteCostoLoteRequest
            {
                CostoRelacionadoId = creado.Value.CostoLoteId,
                Monto = -100m,
                Motivo = "Corrección de factura",
                FechaCosto = CostoLoteTestData.FechaProduccion,
            },
            null,
            default);
        Assert.Equal(OperationStatus.Success, ajuste.Status);
        Assert.Equal(TipoCosteo.Ajuste, ajuste.Value!.TipoCosteo);
        Assert.Equal(creado.Value.CostoLoteId, ajuste.Value.CostoRelacionadoId);
        Assert.Equal(-100m, ajuste.Value.Monto);

        var original = await db.CostosLote.AsNoTracking().SingleAsync(
            x => x.CostoLoteId == creado.Value.CostoLoteId);
        Assert.Equal(1_100m, original.Monto);

        var listado = await service.ListarCostosAsync(lote.Lote.LoteCafeId, default);
        Assert.Equal(OperationStatus.Success, listado.Status);
        Assert.Equal(101_100m, listado.Value!.TotalReal);
        Assert.Equal(-100m, listado.Value.TotalAjustes);
        Assert.True(listado.Value.LoteTieneVentas);
    }

    [Fact]
    public async Task AnularCostosLote_MarcaTodosLosActivosSinBorrarlos()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        await CostoLoteTestData.SeedMateriaPrimaAsync(db);
        var tostion = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "MAQUILA_TOSTION",
            BaseCalculoConcepto.PorKgProducido,
            generaEstimado: true);
        await CostoLoteTestData.SeedTarifaAsync(db, tostion, 1_500m);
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
    public async Task RegistrarCosto_PorcentajeVenta_CongelaBaseYMonto()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        await CostoLoteTestData.SeedMateriaPrimaAsync(db);
        var pasarela = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "PASARELA_PAGO",
            BaseCalculoConcepto.PorcentajeVenta,
            etapa: EtapaCosto.Comercializacion,
            categoria: CategoriaCosto.Financiero);
        await CostoLoteTestData.SeedTarifaAsync(db, pasarela, 5m);
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-PORCENTAJE-VENTA",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 20)]);

        await CostoLoteTestData.SeedVentaAsync(
            db,
            lote,
            lote.Existencias[0],
            cantidadPaquetes: 2,
            precioUnitario: 10_000m);

        var service = CreateService(db);
        var result = await service.RegistrarCostoAsync(
            lote.Lote.LoteCafeId,
            new RegistrarCostoLoteRequest
            {
                ConceptoCostoId = pasarela.ConceptoCostoId,
                TipoCosteo = TipoCosteo.Real,
                FechaCosto = CostoLoteTestData.FechaProduccion.AddDays(2),
            },
            null,
            default);

        Assert.Equal(OperationStatus.Success, result.Status);
        Assert.Equal(20_000m, result.Value!.BaseCantidad);
        Assert.Equal(1_000m, result.Value.Monto);

        await CostoLoteTestData.SeedVentaAsync(
            db,
            lote,
            lote.Existencias[0],
            cantidadPaquetes: 1,
            precioUnitario: 20_000m);

        var stored = await db.CostosLote.AsNoTracking().SingleAsync();
        Assert.Equal(20_000m, stored.BaseCantidad);
        Assert.Equal(1_000m, stored.Monto);
    }

    [Fact]
    public async Task GenerarCostosIniciales_SinConceptoMateriaPrima_LanzaErrorDeConfiguracion()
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

        var service = CreateService(db);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default));

        Assert.Contains("MATERIA_PRIMA", error.Message, StringComparison.Ordinal);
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
            new CatalogoCafeRepository(db),
            new UnitOfWork(db),
            new FixedTimeProvider(Now));

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
