using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Application.DTOs.Inventario;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Integración y concurrencia real sobre SQL Server para la edición de
/// consumos de materia prima de un lote: regeneración del costo desde consumos
/// vigentes y carreras contra otras operaciones que tocan el mismo lote o las
/// mismas compras.
/// </summary>
[Collection("SqlIntegration")]
public sealed class LoteCafeEdicionConsumoConcurrenciaSqlTests
{
    private readonly ProyectoCafeSqlIntegrationFactory _factory;

    public LoteCafeEdicionConsumoConcurrenciaSqlTests(
        ProyectoCafeSqlIntegrationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Edicion_EnTransaccionReal_RegeneraDetallesYCostoDesdeConsumosVigentes()
    {
        var usuarioId = await SeedUsuarioAsync();
        var catalogos = await SeedCatalogosAsync();
        var compraA = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var compraB = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 200m);
        await SetTotalPagarAsync(compraA.CompraCafeId, 800m);
        await SetTotalPagarAsync(compraB.CompraCafeId, 3_600m);
        var loteId = await CreateLoteAsync(
            $"LOTE-EDIT-REAL-{Suffix()}",
            compraA,
            catalogos,
            [(compraA.CompraCafeId, 30m), (compraB.CompraCafeId, 20m)]);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var inicial = await AssertCostoMateriaPrimaVigenteAsync(db, loteId);
            var detalleA = Assert.Single(
                inicial.DetallesMateriaPrima,
                x => x.CompraCafeId == compraA.CompraCafeId);
            var detalleB = Assert.Single(
                inicial.DetallesMateriaPrima,
                x => x.CompraCafeId == compraB.CompraCafeId);
            Assert.Equal(8m, detalleA.CostoKg);
            Assert.Equal(240m, detalleA.Monto);
            Assert.Equal(18m, detalleB.CostoKg);
            Assert.Equal(360m, detalleB.Monto);
            Assert.Equal(50m, inicial.BaseCantidad);
            Assert.Equal(12m, inicial.TarifaAplicada);
            Assert.Equal(600m, inicial.Monto);
            var costeo = await CalcularCosteoAsync(db, loteId);
            Assert.Equal(600m, costeo.CostoTotal);
            Assert.Equal(2.5m, costeo.KgProducidos);
            Assert.Equal(240m, costeo.CostoPorKg);
        }

        var primera = await EditarConsumosAsync(
            loteId,
            usuarioId,
            [(compraB.CompraCafeId, 40m)],
            "Se reemplaza compra A por más compra B.");
        Assert.True(primera.IsSuccess, ResultMessage(primera));

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var inventarioA = await db.InventariosCompraCafe.AsNoTracking()
                .SingleAsync(x => x.CompraCafeId == compraA.CompraCafeId);
            var inventarioB = await db.InventariosCompraCafe.AsNoTracking()
                .SingleAsync(x => x.CompraCafeId == compraB.CompraCafeId);
            Assert.Equal(100m, inventarioA.PesoDisponibleKg);
            Assert.Equal(0m, inventarioA.PesoConsumidoKg);
            Assert.Equal(160m, inventarioB.PesoDisponibleKg);
            Assert.Equal(40m, inventarioB.PesoConsumidoKg);
            await AssertLedgerInvariantsAsync(db, compraA.CompraCafeId);
            await AssertLedgerInvariantsAsync(db, compraB.CompraCafeId);

            var lote = await db.LotesCafeTerminado.AsNoTracking()
                .SingleAsync(x => x.LoteCafeId == loteId);
            Assert.Equal(40m, lote.PesoMateriaPrimaKg);

            var costo = await AssertCostoMateriaPrimaVigenteAsync(db, loteId);
            var detalle = Assert.Single(costo.DetallesMateriaPrima);
            Assert.Equal(compraB.CompraCafeId, detalle.CompraCafeId);
            Assert.Equal(40m, detalle.PesoConsumidoKg);
            Assert.Equal(18m, detalle.CostoKg);
            Assert.Equal(720m, detalle.Monto);
            Assert.Equal(40m, costo.BaseCantidad);
            Assert.Equal(18m, costo.TarifaAplicada);
            Assert.Equal(720m, costo.Monto);
            Assert.Equal(1, await db.CostosLote.CountAsync(x => x.LoteCafeId == loteId));
            Assert.Equal(
                1,
                await db.CostosLoteMateriaPrimaDetalle.CountAsync(x =>
                    x.CostoLote!.LoteCafeId == loteId));
            var costeo = await CalcularCosteoAsync(db, loteId);
            Assert.Equal(720m, costeo.CostoTotal);
            Assert.Equal(2.5m, costeo.KgProducidos);
            Assert.Equal(288m, costeo.CostoPorKg);
        }

        var segunda = await EditarConsumosAsync(
            loteId,
            usuarioId,
            [(compraB.CompraCafeId, 25m)],
            "Segunda edición con movimientos y detalles históricos.");
        Assert.True(segunda.IsSuccess, ResultMessage(segunda));

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var inventarioA = await db.InventariosCompraCafe.AsNoTracking()
                .SingleAsync(x => x.CompraCafeId == compraA.CompraCafeId);
            var inventarioB = await db.InventariosCompraCafe.AsNoTracking()
                .SingleAsync(x => x.CompraCafeId == compraB.CompraCafeId);
            Assert.Equal(100m, inventarioA.PesoDisponibleKg);
            Assert.Equal(0m, inventarioA.PesoConsumidoKg);
            Assert.Equal(175m, inventarioB.PesoDisponibleKg);
            Assert.Equal(25m, inventarioB.PesoConsumidoKg);
            await AssertLedgerInvariantsAsync(db, compraA.CompraCafeId);
            await AssertLedgerInvariantsAsync(db, compraB.CompraCafeId);

            var costo = await AssertCostoMateriaPrimaVigenteAsync(db, loteId);
            var detalle = Assert.Single(costo.DetallesMateriaPrima);
            Assert.Equal(compraB.CompraCafeId, detalle.CompraCafeId);
            Assert.Equal(25m, detalle.PesoConsumidoKg);
            Assert.Equal(18m, detalle.CostoKg);
            Assert.Equal(450m, detalle.Monto);
            Assert.Equal(25m, costo.BaseCantidad);
            Assert.Equal(18m, costo.TarifaAplicada);
            Assert.Equal(450m, costo.Monto);
            Assert.Equal(1, await db.CostosLote.CountAsync(x => x.LoteCafeId == loteId));
            Assert.Equal(
                1,
                await db.CostosLoteMateriaPrimaDetalle.CountAsync(x =>
                    x.CostoLote!.LoteCafeId == loteId));

            var movimientosConsumo = await db.MovimientosInventarioCompraCafe
                .AsNoTracking()
                .Where(x =>
                    x.LoteCafeId == loteId &&
                    x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote)
                .ToListAsync();
            Assert.Equal(4, movimientosConsumo.Count);
            Assert.Equal(3, movimientosConsumo.Count(x => !x.ConsumoVigente));
            var consumoVigente = Assert.Single(
                movimientosConsumo,
                x => x.ConsumoVigente);
            Assert.Equal(compraB.CompraCafeId, consumoVigente.CompraCafeId);
            Assert.Equal(25m, consumoVigente.PesoKg);
            Assert.Equal(
                consumoVigente.MovimientoInventarioCompraCafeId,
                detalle.MovimientoInventarioCompraCafeId);
            Assert.Equal(
                3,
                await db.MovimientosInventarioCompraCafe.CountAsync(x =>
                    x.LoteCafeId == loteId &&
                    x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ReversaConsumo));
            Assert.Equal(
                2,
                await db.EdicionesConsumoLote.CountAsync(x => x.LoteCafeId == loteId));

            var costeo = await CalcularCosteoAsync(db, loteId);
            Assert.Equal(450m, costeo.CostoTotal);
            Assert.Equal(180m, costeo.CostoPorKg);
        }
    }

    [Fact]
    public async Task EdicionYEdicionConcurrentes_MantienenInventarioYLedgerCoherentes()
    {
        var usuarioId = await SeedUsuarioAsync();
        var catalogos = await SeedCatalogosAsync();
        var compra = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            $"LOTE-CONC-EDIT-EDIT-{Suffix()}",
            compra,
            catalogos,
            [(compra.CompraCafeId, 30m)]);

        using var scope1 = _factory.Services.CreateScope();
        using var scope2 = _factory.Services.CreateScope();
        var service1 = scope1.ServiceProvider.GetRequiredService<LoteCafeService>();
        var service2 = scope2.ServiceProvider.GetRequiredService<LoteCafeService>();

        var (edit1, edit2) = await RunConcurrentlyAsync(
            () => service1.ActualizarConsumosAsync(
                loteId,
                new ActualizarConsumosLoteRequest
                {
                    Consumos = [new ConsumoLoteCafeRequest { CompraCafeId = compra.CompraCafeId, PesoKg = 20m }],
                    Observacion = "Edición concurrente 1.",
                },
                usuarioId,
                CancellationToken.None),
            () => service2.ActualizarConsumosAsync(
                loteId,
                new ActualizarConsumosLoteRequest
                {
                    Consumos = [new ConsumoLoteCafeRequest { CompraCafeId = compra.CompraCafeId, PesoKg = 45m }],
                    Observacion = "Edición concurrente 2.",
                },
                usuarioId,
                CancellationToken.None));

        Assert.True(edit1.IsSuccess, ResultMessage(edit1));
        Assert.True(edit2.IsSuccess, ResultMessage(edit2));

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var activo = await db.MovimientosInventarioCompraCafe.AsNoTracking()
            .SingleAsync(x =>
                x.LoteCafeId == loteId &&
                x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote &&
                x.ConsumoVigente);
        Assert.Contains(activo.PesoKg, new[] { 20m, 45m });
        var inventario = await db.InventariosCompraCafe.AsNoTracking()
            .SingleAsync(x => x.CompraCafeId == compra.CompraCafeId);
        Assert.Equal(100m - activo.PesoKg, inventario.PesoDisponibleKg);
        Assert.Equal(activo.PesoKg, inventario.PesoConsumidoKg);
        await AssertLedgerInvariantsAsync(db, compra.CompraCafeId);

        var costo = await AssertCostoMateriaPrimaVigenteAsync(db, loteId);
        Assert.Equal(activo.PesoKg, costo.BaseCantidad);
        Assert.Equal(activo.MovimientoInventarioCompraCafeId,
            Assert.Single(costo.DetallesMateriaPrima).MovimientoInventarioCompraCafeId);
        Assert.Equal(2, await db.EdicionesConsumoLote.CountAsync(x => x.LoteCafeId == loteId));
        Assert.Equal(
            3,
            await db.MovimientosInventarioCompraCafe.CountAsync(x =>
                x.LoteCafeId == loteId &&
                x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote));
        Assert.Equal(
            2,
            await db.MovimientosInventarioCompraCafe.CountAsync(x =>
                x.LoteCafeId == loteId &&
                x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ReversaConsumo));
        Assert.Equal(1, await db.CostosLote.CountAsync(x => x.LoteCafeId == loteId));
        Assert.Equal(
            1,
            await db.CostosLoteMateriaPrimaDetalle.CountAsync(x =>
                x.CostoLote!.LoteCafeId == loteId));
    }

    [Fact]
    public async Task EdicionYEdicionConcurrentesConComprasNuevasDistintas_ConflictanSinBloquearComprasAjenas()
    {
        var usuarioId = await SeedUsuarioAsync();
        var catalogos = await SeedCatalogosAsync();
        var compraA = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var compraB = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var compraC = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            $"LOTE-CONC-EDIT-SWAP-{Suffix()}",
            compraA,
            catalogos,
            [(compraA.CompraCafeId, 30m)]);

        using var scope1 = _factory.Services.CreateScope();
        using var scope2 = _factory.Services.CreateScope();
        var service1 = scope1.ServiceProvider.GetRequiredService<LoteCafeService>();
        var service2 = scope2.ServiceProvider.GetRequiredService<LoteCafeService>();

        var (editB, editC) = await RunConcurrentlyAsync(
            () => service1.ActualizarConsumosAsync(
                loteId,
                new ActualizarConsumosLoteRequest
                {
                    Consumos = [new ConsumoLoteCafeRequest { CompraCafeId = compraB.CompraCafeId, PesoKg = 10m }],
                    Observacion = "Cambio a compra B.",
                },
                usuarioId,
                CancellationToken.None),
            () => service2.ActualizarConsumosAsync(
                loteId,
                new ActualizarConsumosLoteRequest
                {
                    Consumos = [new ConsumoLoteCafeRequest { CompraCafeId = compraC.CompraCafeId, PesoKg = 15m }],
                    Observacion = "Cambio a compra C.",
                },
                usuarioId,
                CancellationToken.None));

        Assert.True(
            editB.IsSuccess ^ editC.IsSuccess,
            $"Solo una edición concurrente debe confirmar. B={editB.Status}, C={editC.Status}.");

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var activo = await db.MovimientosInventarioCompraCafe.AsNoTracking()
            .SingleAsync(x =>
                x.LoteCafeId == loteId &&
                x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote &&
                x.ConsumoVigente);
        var compraEsperada = editB.IsSuccess
            ? (Id: compraB.CompraCafeId, Peso: 10m)
            : (Id: compraC.CompraCafeId, Peso: 15m);
        Assert.Equal(compraEsperada.Id, activo.CompraCafeId);
        Assert.Equal(compraEsperada.Peso, activo.PesoKg);

        var inventarios = await db.InventariosCompraCafe.AsNoTracking()
            .Where(x => new[] { compraA.CompraCafeId, compraB.CompraCafeId, compraC.CompraCafeId }.Contains(x.CompraCafeId))
            .ToDictionaryAsync(x => x.CompraCafeId);
        Assert.Equal(100m, inventarios[compraA.CompraCafeId].PesoDisponibleKg);
        Assert.Equal(0m, inventarios[compraA.CompraCafeId].PesoConsumidoKg);
        var otra = editB.IsSuccess ? compraC.CompraCafeId : compraB.CompraCafeId;
        Assert.Equal(100m, inventarios[otra].PesoDisponibleKg);
        Assert.Equal(0m, inventarios[otra].PesoConsumidoKg);
        Assert.Equal(
            100m - compraEsperada.Peso,
            inventarios[compraEsperada.Id].PesoDisponibleKg);
        Assert.Equal(compraEsperada.Peso, inventarios[compraEsperada.Id].PesoConsumidoKg);
        await AssertLedgerInvariantsAsync(db, compraA.CompraCafeId);
        await AssertLedgerInvariantsAsync(db, compraEsperada.Id);

        await AssertCostoMateriaPrimaVigenteAsync(db, loteId);
        Assert.Equal(1, await db.EdicionesConsumoLote.CountAsync(x => x.LoteCafeId == loteId));
    }

    [Fact]
    public async Task EdicionYAltaDeOtroLoteConcurrentes_MantienenSaldoDeCompra()
    {
        var usuarioId = await SeedUsuarioAsync();
        var catalogos = await SeedCatalogosAsync();
        var compra = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var lote1Id = await CreateLoteAsync(
            $"LOTE-CONC-EDIT-BASE-{Suffix()}",
            compra,
            catalogos,
            [(compra.CompraCafeId, 80m)]);
        var codigoLote2 = $"LOTE-CONC-EDIT-NUEVO-{Suffix()}";

        using var editScope = _factory.Services.CreateScope();
        using var createScope = _factory.Services.CreateScope();
        var loteService = editScope.ServiceProvider.GetRequiredService<LoteCafeService>();
        var editService = createScope.ServiceProvider.GetRequiredService<LoteCafeService>();

        var (editResult, createResult) = await RunConcurrentlyAsync(
            () => loteService.ActualizarConsumosAsync(
                lote1Id,
                new ActualizarConsumosLoteRequest
                {
                    Consumos = [new ConsumoLoteCafeRequest { CompraCafeId = compra.CompraCafeId, PesoKg = 60m }],
                    Observacion = "Edición concurrente con alta de otro lote.",
                },
                usuarioId,
                CancellationToken.None),
            () => editService.CreateLoteAsync(
                CreateLoteRequest(
                    codigoLote2,
                    compra,
                    catalogos,
                    [(compra.CompraCafeId, 35m)]),
                CancellationToken.None));

        Assert.True(editResult.IsSuccess, ResultMessage(editResult));

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var inventario = await db.InventariosCompraCafe.AsNoTracking()
            .SingleAsync(x => x.CompraCafeId == compra.CompraCafeId);
        var lote2 = await db.LotesCafeTerminado.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CodigoLote == codigoLote2);
        var pesoLote2 = 0m;
        if (createResult.IsSuccess)
        {
            Assert.NotNull(lote2);
            pesoLote2 = 35m;
            await AssertCostoMateriaPrimaVigenteAsync(db, lote2!.LoteCafeId);
        }
        else
        {
            Assert.Equal(OperationStatus.ValidationFailed, createResult.Status);
            Assert.Null(lote2);
        }

        var consumoLote1 = await db.MovimientosInventarioCompraCafe.AsNoTracking()
            .SingleAsync(x =>
                x.LoteCafeId == lote1Id &&
                x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote &&
                x.ConsumoVigente);
        Assert.Equal(60m, consumoLote1.PesoKg);
        Assert.Equal(100m - 60m - pesoLote2, inventario.PesoDisponibleKg);
        Assert.Equal(60m + pesoLote2, inventario.PesoConsumidoKg);
        await AssertLedgerInvariantsAsync(db, compra.CompraCafeId);
        await AssertCostoMateriaPrimaVigenteAsync(db, lote1Id);
    }

    [Fact]
    public async Task EdicionYRegularizacionConcurrentes_MantienenTrazabilidadYCostosCoherentes()
    {
        var usuarioId = await SeedUsuarioAsync();
        var (presentacionCafeId, tipoCafeId) = await SeedCatalogosAsync();
        var compra = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await SeedLoteHistoricoAsync(presentacionCafeId, tipoCafeId);

        using var editScope = _factory.Services.CreateScope();
        using var regScope = _factory.Services.CreateScope();
        var loteService = editScope.ServiceProvider.GetRequiredService<LoteCafeService>();
        var regService = regScope.ServiceProvider.GetRequiredService<LoteCafeService>();

        var (editResult, regResult) = await RunConcurrentlyAsync(
            () => loteService.ActualizarConsumosAsync(
                loteId,
                new ActualizarConsumosLoteRequest
                {
                    Consumos = [new ConsumoLoteCafeRequest { CompraCafeId = compra.CompraCafeId, PesoKg = 15m }],
                    Observacion = "Edición concurrente con regularización.",
                },
                usuarioId,
                CancellationToken.None),
            () => regService.RegularizarTrazabilidadAsync(
                loteId,
                new RegularizarTrazabilidadLoteCafeRequest
                {
                    Consumos = [new ConsumoLoteCafeRequest { CompraCafeId = compra.CompraCafeId, PesoKg = 10m }],
                },
                usuarioId,
                CancellationToken.None));

        Assert.True(regResult.IsSuccess, ResultMessage(regResult));
        if (!editResult.IsSuccess)
        {
            Assert.Equal(OperationStatus.ValidationFailed, editResult.Status);
            Assert.Contains("Trazabilidad", editResult.Errors.Keys);
        }

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var lote = await db.LotesCafeTerminado.AsNoTracking()
            .SingleAsync(x => x.LoteCafeId == loteId);
        var pesoEsperado = editResult.IsSuccess ? 15m : 10m;
        Assert.Equal(pesoEsperado, lote.PesoMateriaPrimaKg);
        var consumo = await db.MovimientosInventarioCompraCafe.AsNoTracking()
            .SingleAsync(x =>
                x.LoteCafeId == loteId &&
                x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote &&
                x.ConsumoVigente);
        Assert.Equal(pesoEsperado, consumo.PesoKg);
        var inventario = await db.InventariosCompraCafe.AsNoTracking()
            .SingleAsync(x => x.CompraCafeId == compra.CompraCafeId);
        Assert.Equal(100m - pesoEsperado, inventario.PesoDisponibleKg);
        Assert.Equal(pesoEsperado, inventario.PesoConsumidoKg);
        await AssertLedgerInvariantsAsync(db, compra.CompraCafeId);
        await AssertCostoMateriaPrimaVigenteAsync(db, loteId);
        Assert.Equal(
            editResult.IsSuccess ? 1 : 0,
            await db.EdicionesConsumoLote.CountAsync(x => x.LoteCafeId == loteId));
    }

    [Fact]
    public async Task EdicionYEliminacionDeLoteConcurrentes_DejanEstadoFinalCoherente()
    {
        var usuarioId = await SeedUsuarioAsync();
        var catalogos = await SeedCatalogosAsync();
        var compra = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            $"LOTE-CONC-EDIT-DEL-{Suffix()}",
            compra,
            catalogos,
            [(compra.CompraCafeId, 30m)]);

        using var editScope = _factory.Services.CreateScope();
        using var deleteScope = _factory.Services.CreateScope();
        var loteService = editScope.ServiceProvider.GetRequiredService<LoteCafeService>();
        var deleteService = deleteScope.ServiceProvider.GetRequiredService<LoteCafeService>();

        var (editResult, deleteResult) = await RunConcurrentlyAsync(
            () => loteService.ActualizarConsumosAsync(
                loteId,
                new ActualizarConsumosLoteRequest
                {
                    Consumos = [new ConsumoLoteCafeRequest { CompraCafeId = compra.CompraCafeId, PesoKg = 20m }],
                    Observacion = "Edición concurrente con eliminación.",
                },
                usuarioId,
                CancellationToken.None),
            () => deleteService.DeleteLoteAsync(
                loteId,
                usuarioId,
                CancellationToken.None));

        Assert.True(deleteResult.IsSuccess, $"La eliminación debe confirmar. Status={deleteResult.Status}.");
        if (!editResult.IsSuccess)
        {
            Assert.Equal(OperationStatus.NotFound, editResult.Status);
        }

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var lote = await db.LotesCafeTerminado.AsNoTracking()
            .SingleAsync(x => x.LoteCafeId == loteId);
        Assert.Equal(EstadoLoteCafe.Eliminado, lote.Estado);
        var inventario = await db.InventariosCompraCafe.AsNoTracking()
            .SingleAsync(x => x.CompraCafeId == compra.CompraCafeId);
        Assert.Equal(100m, inventario.PesoDisponibleKg);
        Assert.Equal(0m, inventario.PesoConsumidoKg);
        await AssertLedgerInvariantsAsync(db, compra.CompraCafeId);

        var costos = await db.CostosLote.AsNoTracking()
            .Where(x => x.LoteCafeId == loteId)
            .ToListAsync();
        Assert.NotEmpty(costos);
        Assert.All(costos, x => Assert.Equal(EstadoCosto.Anulado, x.EstadoCosto));
        var detalles = await db.CostosLoteMateriaPrimaDetalle.AsNoTracking()
            .Where(x => x.CostoLote!.LoteCafeId == loteId)
            .ToListAsync();
        Assert.All(detalles, d => Assert.Contains(costos, c => c.CostoLoteId == d.CostoLoteId));
        Assert.Equal(
            editResult.IsSuccess ? 1 : 0,
            await db.EdicionesConsumoLote.CountAsync(x => x.LoteCafeId == loteId));
    }

    [Fact]
    public async Task EdicionYEliminacionDeCompraConcurrentes_SoloUnaConfirmaCuandoCorresponde()
    {
        var usuarioId = await SeedUsuarioAsync();
        var catalogos = await SeedCatalogosAsync();
        var compraA = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var compraB = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            $"LOTE-CONC-EDIT-DEL-COMPRA-{Suffix()}",
            compraA,
            catalogos,
            [(compraA.CompraCafeId, 10m)]);

        using var editScope = _factory.Services.CreateScope();
        using var deleteScope = _factory.Services.CreateScope();
        var loteService = editScope.ServiceProvider.GetRequiredService<LoteCafeService>();
        var compraService = deleteScope.ServiceProvider.GetRequiredService<CompraCafeService>();

        var (editResult, deleteResult) = await RunConcurrentlyAsync(
            () => loteService.ActualizarConsumosAsync(
                loteId,
                new ActualizarConsumosLoteRequest
                {
                    Consumos = [new ConsumoLoteCafeRequest { CompraCafeId = compraB.CompraCafeId, PesoKg = 20m }],
                    Observacion = "Edición concurrente con eliminación de compra.",
                },
                usuarioId,
                CancellationToken.None),
            () => compraService.DeleteCompraAsync(compraB.CompraCafeId, CancellationToken.None));

        Assert.True(
            editResult.IsSuccess ^ deleteResult.IsSuccess,
            $"Solo una operación debe confirmar. Edit={editResult.Status}, Delete={deleteResult.Status}.");

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var inventarioA = await db.InventariosCompraCafe.AsNoTracking()
            .SingleAsync(x => x.CompraCafeId == compraA.CompraCafeId);
        if (editResult.IsSuccess)
        {
            Assert.Equal(OperationStatus.ValidationFailed, deleteResult.Status);
            Assert.Equal(100m, inventarioA.PesoDisponibleKg);
            Assert.Equal(0m, inventarioA.PesoConsumidoKg);
            var inventarioB = await db.InventariosCompraCafe.AsNoTracking()
                .SingleAsync(x => x.CompraCafeId == compraB.CompraCafeId);
            Assert.Equal(80m, inventarioB.PesoDisponibleKg);
            Assert.Equal(20m, inventarioB.PesoConsumidoKg);
            await AssertLedgerInvariantsAsync(db, compraA.CompraCafeId);
            await AssertLedgerInvariantsAsync(db, compraB.CompraCafeId);
            var costo = await AssertCostoMateriaPrimaVigenteAsync(db, loteId);
            Assert.Equal(compraB.CompraCafeId, Assert.Single(costo.DetallesMateriaPrima).CompraCafeId);
        }
        else
        {
            Assert.Equal(OperationStatus.ValidationFailed, editResult.Status);
            Assert.False(await db.ComprasCafe.AnyAsync(x => x.CompraCafeId == compraB.CompraCafeId));
            Assert.Equal(90m, inventarioA.PesoDisponibleKg);
            Assert.Equal(10m, inventarioA.PesoConsumidoKg);
            await AssertLedgerInvariantsAsync(db, compraA.CompraCafeId);
            var costo = await AssertCostoMateriaPrimaVigenteAsync(db, loteId);
            Assert.Equal(compraA.CompraCafeId, Assert.Single(costo.DetallesMateriaPrima).CompraCafeId);
        }
    }

    [Fact]
    public async Task EdicionYAjusteDeCompraConcurrentes_SoloUnaConfirmaCuandoCorresponde()
    {
        var usuarioId = await SeedUsuarioAsync();
        var catalogos = await SeedCatalogosAsync();
        var compraA = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var compraB = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 20m);
        var loteId = await CreateLoteAsync(
            $"LOTE-CONC-EDIT-AJUSTE-COMPRA-{Suffix()}",
            compraA,
            catalogos,
            [(compraA.CompraCafeId, 10m)]);

        using var editScope = _factory.Services.CreateScope();
        using var adjustScope = _factory.Services.CreateScope();
        var loteService = editScope.ServiceProvider.GetRequiredService<LoteCafeService>();
        var compraService = adjustScope.ServiceProvider.GetRequiredService<CompraCafeService>();

        var (editResult, adjustResult) = await RunConcurrentlyAsync(
            () => loteService.ActualizarConsumosAsync(
                loteId,
                new ActualizarConsumosLoteRequest
                {
                    Consumos = [new ConsumoLoteCafeRequest { CompraCafeId = compraB.CompraCafeId, PesoKg = 10m }],
                    Observacion = "Edición concurrente con ajuste de compra.",
                },
                usuarioId,
                CancellationToken.None),
            () => compraService.AjustarInventarioAsync(
                compraB.CompraCafeId,
                new AjustarInventarioCompraCafeRequest
                {
                    PesoDisponibleObjetivoKg = 0m,
                    Observacion = "Ajuste concurrente con edición.",
                },
                usuarioId,
                CancellationToken.None));

        Assert.True(
            editResult.IsSuccess ^ adjustResult.IsSuccess,
            $"Solo una operación debe confirmar. Edit={editResult.Status}, Adjust={adjustResult.Status}.");

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var inventarioA = await db.InventariosCompraCafe.AsNoTracking()
            .SingleAsync(x => x.CompraCafeId == compraA.CompraCafeId);
        var inventarioB = await db.InventariosCompraCafe.AsNoTracking()
            .SingleAsync(x => x.CompraCafeId == compraB.CompraCafeId);
        if (editResult.IsSuccess)
        {
            Assert.Equal(OperationStatus.ValidationFailed, adjustResult.Status);
            Assert.Equal(100m, inventarioA.PesoDisponibleKg);
            Assert.Equal(0m, inventarioA.PesoConsumidoKg);
            Assert.Equal(10m, inventarioB.PesoDisponibleKg);
            Assert.Equal(10m, inventarioB.PesoConsumidoKg);
            await AssertLedgerInvariantsAsync(db, compraA.CompraCafeId);
            await AssertLedgerInvariantsAsync(db, compraB.CompraCafeId);
            var costo = await AssertCostoMateriaPrimaVigenteAsync(db, loteId);
            Assert.Equal(compraB.CompraCafeId, Assert.Single(costo.DetallesMateriaPrima).CompraCafeId);
        }
        else
        {
            Assert.Equal(OperationStatus.ValidationFailed, editResult.Status);
            Assert.Equal(90m, inventarioA.PesoDisponibleKg);
            Assert.Equal(10m, inventarioA.PesoConsumidoKg);
            Assert.Equal(0m, inventarioB.PesoDisponibleKg);
            Assert.Equal(0m, inventarioB.PesoConsumidoKg);
            await AssertLedgerInvariantsAsync(db, compraA.CompraCafeId);
            await AssertLedgerInvariantsAsync(db, compraB.CompraCafeId);
            var costo = await AssertCostoMateriaPrimaVigenteAsync(db, loteId);
            Assert.Equal(compraA.CompraCafeId, Assert.Single(costo.DetallesMateriaPrima).CompraCafeId);
        }
    }

    [Fact]
    public async Task EdicionYVentaConcurrentes_CongelanCostoDeVentaCoherente()
    {
        var usuarioId = await SeedUsuarioAsync();
        var catalogos = await SeedCatalogosAsync();
        var compra = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            $"LOTE-CONC-EDIT-VENTA-{Suffix()}",
            compra,
            catalogos,
            [(compra.CompraCafeId, 30m)],
            cantidadPaquetes: 10);
        var precioVentaId = await SeedPrecioVentaAsync(catalogos.PresentacionCafeId);

        using var editScope = _factory.Services.CreateScope();
        using var saleScope = _factory.Services.CreateScope();
        var loteService = editScope.ServiceProvider.GetRequiredService<LoteCafeService>();
        var ventaService = saleScope.ServiceProvider.GetRequiredService<VentaService>();

        var (editResult, saleResult) = await RunConcurrentlyAsync(
            () => loteService.ActualizarConsumosAsync(
                loteId,
                new ActualizarConsumosLoteRequest
                {
                    Consumos = [new ConsumoLoteCafeRequest { CompraCafeId = compra.CompraCafeId, PesoKg = 20m }],
                    Observacion = "Edición concurrente con venta.",
                },
                usuarioId,
                CancellationToken.None),
            () => ventaService.CreateVentaAsync(
                new CreateVentaRequest
                {
                    Detalles =
                    [
                        new CreateVentaDetalleRequest
                        {
                            LoteCafeId = loteId,
                            PresentacionCafeId = catalogos.PresentacionCafeId,
                            TipoCafeId = catalogos.TipoCafeId,
                            PrecioVentaId = precioVentaId,
                            CantidadPaquetes = 1,
                        },
                    ],
                },
                usuarioId,
                CancellationToken.None));

        Assert.True(editResult.IsSuccess, ResultMessage(editResult));
        Assert.True(saleResult.IsSuccess, ResultMessage(saleResult));

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        const decimal pesoEsperado = 20m;
        var activo = await db.MovimientosInventarioCompraCafe.AsNoTracking()
            .SingleAsync(x =>
                x.LoteCafeId == loteId &&
                x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote &&
                x.ConsumoVigente);
        Assert.Equal(pesoEsperado, activo.PesoKg);
        var inventario = await db.InventariosCompraCafe.AsNoTracking()
            .SingleAsync(x => x.CompraCafeId == compra.CompraCafeId);
        Assert.Equal(100m - pesoEsperado, inventario.PesoDisponibleKg);
        Assert.Equal(pesoEsperado, inventario.PesoConsumidoKg);
        await AssertLedgerInvariantsAsync(db, compra.CompraCafeId);
        var costoMateria = await AssertCostoMateriaPrimaVigenteAsync(db, loteId);
        Assert.Equal(pesoEsperado, costoMateria.BaseCantidad);

        var detalleVenta = await db.VentaDetalles.AsNoTracking()
            .SingleAsync(x => x.VentaId == saleResult.Value);
        var costoUnitarioInicialEsperado = 30m * 8m / 10m;
        var costoUnitarioFinalEsperado = pesoEsperado * 8m / 10m;
        var costoUnitarioAplicado = detalleVenta.CostoUnitarioProduccionAplicado!.Value;
        Assert.Contains(
            costoUnitarioAplicado,
            new[] { costoUnitarioInicialEsperado, costoUnitarioFinalEsperado });
        Assert.Equal(costoUnitarioAplicado, detalleVenta.CostoProduccionTotalAplicado);
        var ajustes = await db.AjustesCostoVenta.AsNoTracking()
            .Where(x => x.VentaDetalleId == detalleVenta.VentaDetalleId)
            .ToListAsync();
        if (costoUnitarioAplicado == costoUnitarioInicialEsperado)
        {
            var ajuste = Assert.Single(ajustes);
            Assert.Equal(costoMateria.CostoLoteId, ajuste.CostoLoteId);
            Assert.Equal(
                costoUnitarioFinalEsperado - costoUnitarioInicialEsperado,
                ajuste.Monto);
        }
        else
        {
            Assert.Empty(ajustes);
        }

        Assert.Equal(
            costoUnitarioFinalEsperado,
            detalleVenta.CostoProduccionTotalAplicado!.Value + ajustes.Sum(x => x.Monto));
        Assert.Equal(
            1,
            await db.EdicionesConsumoLote.CountAsync(x => x.LoteCafeId == loteId));
    }

    private async Task<int> SeedUsuarioAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var suffix = Suffix().ToLowerInvariant();
        var usuario = new Usuario
        {
            Email = $"edicion-conc-{suffix}@test.local",
            EmailNormalizado = $"edicion-conc-{suffix}@test.local",
            Nombre = $"Usuario edición concurrencia {suffix}",
            PasswordHash = "test",
            Estado = UsuarioEstado.Activo,
            CreadoEn = DateTime.UtcNow,
        };
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();
        return usuario.UsuarioId;
    }

    private async Task<(int PresentacionCafeId, int TipoCafeId)> SeedCatalogosAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var suffix = Suffix();
        var presentacion = new PresentacionCafe
        {
            Codigo = $"P-EDIT-{suffix}",
            Nombre = $"Presentación edición {suffix}",
            PesoUnitarioGramos = 250,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = DateTime.UtcNow,
        };
        var tipoCafe = new TipoCafe
        {
            Codigo = $"T-EDIT-{suffix}",
            Nombre = $"Tipo edición {suffix}",
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = DateTime.UtcNow,
        };
        db.PresentacionesCafe.Add(presentacion);
        db.TiposCafe.Add(tipoCafe);
        await db.SaveChangesAsync();
        return (presentacion.PresentacionCafeId, tipoCafe.TipoCafeId);
    }

    private async Task<int> SeedLoteHistoricoAsync(
        int presentacionCafeId,
        int tipoCafeId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var now = DateTime.UtcNow;
        var lote = new LoteCafeTerminado
        {
            CodigoLote = $"LOTE-CONC-HIST-{Suffix()}",
            FechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(now).AddDays(-10).ToDateOnly(),
            FechaVencimiento = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(now).AddDays(-10).AddMonths(3).ToDateOnly(),
            Estado = EstadoLoteCafe.Activo,
            Observacion = "Lote histórico para concurrencia de regularización.",
            EsMezcla = false,
            PesoMateriaPrimaKg = null,
            PesoProducidoKg = null,
            CreadoEn = now,
        };
        db.LotesCafeTerminado.Add(lote);
        await db.SaveChangesAsync();

        var existencia = new LoteCafeExistencia
        {
            LoteCafeId = lote.LoteCafeId,
            PresentacionCafeId = presentacionCafeId,
            TipoCafeId = tipoCafeId,
            CantidadPaquetes = 20,
            PesoUnitarioGramos = 250,
            CreadoEn = now,
        };
        db.LotesCafeExistencias.Add(existencia);
        await db.SaveChangesAsync();

        db.MovimientosLoteCafe.Add(new MovimientoLoteCafe
        {
            LoteCafeExistenciaId = existencia.LoteCafeExistenciaId,
            TipoMovimiento = TipoMovimientoLoteCafe.Ingreso,
            OrigenMovimiento = OrigenMovimientoLoteCafe.ProduccionInicial,
            CantidadPaquetes = 20,
            PesoNetoKg = 5m,
            FechaMovimiento = lote.FechaProduccion.ToUtcStartOfBusinessDay(),
            Observacion = "Producción inicial del lote histórico.",
            CreadoEn = now,
        });
        await db.SaveChangesAsync();
        return lote.LoteCafeId;
    }

    private async Task<int> SeedPrecioVentaAsync(int presentacionCafeId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var precio = new PrecioVenta
        {
            Nombre = $"Tarifa edición {Suffix()}",
            PresentacionCafeId = presentacionCafeId,
            Precio = 25_000m,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = DateTime.UtcNow,
        };
        db.PreciosVenta.Add(precio);
        await db.SaveChangesAsync();
        return precio.PrecioVentaId;
    }

    private async Task SetTotalPagarAsync(int compraCafeId, decimal totalPagar)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var compra = await db.ComprasCafe.SingleAsync(x => x.CompraCafeId == compraCafeId);
        compra.TotalPagar = totalPagar;
        compra.ValorBase = totalPagar;
        compra.ValorIncentivos = 0m;
        await db.SaveChangesAsync();
    }

    private async Task<int> CreateLoteAsync(
        string codigoLote,
        (int CompraCafeId, int VariedadCafeId, int TipoTuesteCafeId, int TipoCompraCafeId) compra,
        (int PresentacionCafeId, int TipoCafeId) catalogos,
        IReadOnlyList<(int CompraCafeId, decimal PesoKg)> consumos,
        int cantidadPaquetes = 10)
    {
        using var scope = _factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<LoteCafeService>();
        var result = await service.CreateLoteAsync(
            CreateLoteRequest(
                codigoLote,
                compra,
                catalogos,
                consumos,
                cantidadPaquetes),
            CancellationToken.None);
        Assert.True(result.IsSuccess, string.Join("; ", result.Errors.SelectMany(x => x.Value)));
        return result.Value;
    }

    private static CreateLoteCafeRequest CreateLoteRequest(
        string codigoLote,
        (int CompraCafeId, int VariedadCafeId, int TipoTuesteCafeId, int TipoCompraCafeId) compra,
        (int PresentacionCafeId, int TipoCafeId) catalogos,
        IReadOnlyList<(int CompraCafeId, decimal PesoKg)> consumos,
        int cantidadPaquetes = 10) =>
        new()
        {
            CodigoLote = codigoLote,
            FechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            Observacion = "Lote de prueba de concurrencia de edición.",
            TipoTuesteCafeId = compra.TipoTuesteCafeId,
            Consumos = consumos
                .Select(x => new ConsumoLoteCafeRequest
                {
                    CompraCafeId = x.CompraCafeId,
                    PesoKg = x.PesoKg,
                })
                .ToList(),
            Ingresos =
            [
                new IngresoLoteCafeRequest
                {
                    PresentacionCafeId = catalogos.PresentacionCafeId,
                    TipoCafeId = catalogos.TipoCafeId,
                    CantidadPaquetes = cantidadPaquetes,
                },
            ],
        };

    private async Task<OperationResult<LoteCafeDetalleDto>> EditarConsumosAsync(
        int loteCafeId,
        int usuarioId,
        IReadOnlyList<(int CompraCafeId, decimal PesoKg)> consumos,
        string observacion)
    {
        using var scope = _factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<LoteCafeService>();
        return await service.ActualizarConsumosAsync(
            loteCafeId,
            new ActualizarConsumosLoteRequest
            {
                Consumos = consumos
                    .Select(x => new ConsumoLoteCafeRequest
                    {
                        CompraCafeId = x.CompraCafeId,
                        PesoKg = x.PesoKg,
                    })
                    .ToList(),
                Observacion = observacion,
            },
            usuarioId,
            CancellationToken.None);
    }

    private static async Task<(T1, T2)> RunConcurrentlyAsync<T1, T2>(
        Func<Task<T1>> operation1,
        Func<Task<T2>> operation2)
    {
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var task1 = Task.Run(async () =>
        {
            await start.Task;
            return await operation1();
        });
        var task2 = Task.Run(async () =>
        {
            await start.Task;
            return await operation2();
        });

        start.SetResult();
        var all = Task.WhenAll(task1, task2);
        var completed = await Task.WhenAny(all, Task.Delay(TimeSpan.FromSeconds(30)));
        Assert.True(
            ReferenceEquals(completed, all),
            "Las operaciones concurrentes superaron el tiempo límite; posible interbloqueo.");
        await all;
        return (await task1, await task2);
    }

    private static async Task<CosteoLoteDto> CalcularCosteoAsync(
        ProyectoCafeDbContext db,
        int loteId)
    {
        var calculadora = new CostoLoteCalculadora(
            new ProyectoCafe.Infrastructure.Repositories.CostoLoteRepository(db),
            new ProyectoCafe.Infrastructure.Repositories.CatalogoCostoRepository(db));
        var resultado = await calculadora.CalcularCosteoAsync(loteId, CancellationToken.None);
        Assert.True(resultado.IsSuccess);
        Assert.NotNull(resultado.Value);
        return resultado.Value!;
    }

    private static async Task<CostoLote> AssertCostoMateriaPrimaVigenteAsync(
        ProyectoCafeDbContext db,
        int loteId)
    {
        var activos = await db.CostosLote
            .AsNoTracking()
            .Include(x => x.DetallesMateriaPrima)
            .Where(x => x.LoteCafeId == loteId && x.EstadoCosto == EstadoCosto.Activo)
            .ToListAsync();
        var costo = Assert.Single(activos);
        Assert.Equal(ClaseCostoLote.MateriaPrima, costo.ClaseCostoLote);
        Assert.Equal(OrigenCosto.MateriaPrimaAutomatica, costo.OrigenCosto);
        Assert.Equal(TipoCosteo.Real, costo.TipoCosteo);

        var consumosVigentes = await db.MovimientosInventarioCompraCafe
            .AsNoTracking()
            .Where(x =>
                x.LoteCafeId == loteId &&
                x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote &&
                x.ConsumoVigente)
            .OrderBy(x => x.MovimientoInventarioCompraCafeId)
            .ToListAsync();
        Assert.Equal(consumosVigentes.Count, costo.DetallesMateriaPrima.Count);
        Assert.Equal(
            consumosVigentes.Sum(x => x.PesoKg),
            costo.DetallesMateriaPrima.Sum(x => x.PesoConsumidoKg));
        Assert.Equal(costo.BaseCantidad, costo.DetallesMateriaPrima.Sum(x => x.PesoConsumidoKg));
        Assert.Equal(costo.Monto, costo.DetallesMateriaPrima.Sum(x => x.Monto));
        if (costo.BaseCantidad is > 0m)
        {
            Assert.Equal(
                CosteoReglas.RedondearTarifa(costo.Monto / costo.BaseCantidad!.Value),
                costo.TarifaAplicada);
        }

        foreach (var consumo in consumosVigentes)
        {
            var detalle = Assert.Single(
                costo.DetallesMateriaPrima,
                x => x.MovimientoInventarioCompraCafeId ==
                     consumo.MovimientoInventarioCompraCafeId);
            Assert.Equal(consumo.CompraCafeId, detalle.CompraCafeId);
            Assert.Equal(consumo.PesoKg, detalle.PesoConsumidoKg);

            var compra = await db.ComprasCafe
                .AsNoTracking()
                .Include(x => x.Secados)
                .SingleAsync(x => x.CompraCafeId == detalle.CompraCafeId);
            var secado = compra.Secados
                .OrderBy(x => x.SecadoCompraCafeId)
                .FirstOrDefault();
            var pesoFinalKg = secado?.PesoFinalKg ?? 0m;
            var secadoCompleto = secado is { Completo: true, PesoFinalKg: > 0m };
            var costoKgEsperado = CosteoReglas.CalcularCostoKgCompra(
                compra.TotalPagar,
                compra.PesoInicialKg,
                pesoFinalKg,
                secadoCompleto);
            Assert.Equal(costoKgEsperado, detalle.CostoKg);
            Assert.Equal(
                CosteoReglas.RedondearMoneda(
                    detalle.PesoConsumidoKg * costoKgEsperado),
                detalle.Monto);
            Assert.Equal(compra.NumeroCompra, detalle.NumeroCompra);
            Assert.Equal(compra.FechaCompra, detalle.FechaCompra);
            Assert.Equal(compra.PesoInicialKg, detalle.PesoInicialKg);
            Assert.Equal(pesoFinalKg, detalle.PesoFinalKg);
            Assert.Equal(compra.TotalPagar, detalle.TotalPagar);
            Assert.Equal(secadoCompleto, detalle.SecadoCompleto);
        }

        var idsCostosLote = await db.CostosLote.AsNoTracking()
            .Where(x => x.LoteCafeId == loteId)
            .Select(x => x.CostoLoteId)
            .ToListAsync();
        var detallesDelLote = await db.CostosLoteMateriaPrimaDetalle.AsNoTracking()
            .Where(x => idsCostosLote.Contains(x.CostoLoteId))
            .ToListAsync();
        Assert.All(
            detallesDelLote,
            d => Assert.Contains(idsCostosLote, id => id == d.CostoLoteId));
        return costo;
    }

    private static async Task AssertLedgerInvariantsAsync(
        ProyectoCafeDbContext db,
        int compraId)
    {
        var inventario = await db.InventariosCompraCafe
            .AsNoTracking()
            .SingleAsync(x => x.CompraCafeId == compraId);
        var movimientos = await db.MovimientosInventarioCompraCafe
            .AsNoTracking()
            .Where(x => x.CompraCafeId == compraId)
            .ToListAsync();

        var saldo = CompraCafeReglas.RedondearPeso(movimientos.Sum(x =>
            InventarioCompraCafeReglas.PesoConSigno(
                x.TipoMovimiento,
                x.PesoKg)));
        var consumido = CompraCafeReglas.RedondearPeso(
            movimientos
                .Where(x => x.TipoMovimiento ==
                            TipoMovimientoInventarioCompraCafe.ConsumoLote)
                .Sum(x => x.PesoKg) -
            movimientos
                .Where(x => x.TipoMovimiento ==
                            TipoMovimientoInventarioCompraCafe.ReversaConsumo)
                .Sum(x => x.PesoKg));

        Assert.Equal(saldo, inventario.PesoDisponibleKg);
        Assert.Equal(consumido, inventario.PesoConsumidoKg);
        Assert.True(inventario.PesoDisponibleKg >= 0m);
        Assert.True(inventario.PesoConsumidoKg >= 0m);
    }

    private static string ResultMessage(OperationResult result) =>
        $"{result.Status}: {string.Join("; ", result.Errors.SelectMany(x => x.Value))}";

    private static string ResultMessage<T>(OperationResult<T> result) =>
        $"{result.Status}: {string.Join("; ", result.Errors.SelectMany(x => x.Value))}";

    private static string Suffix() =>
        Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
}
