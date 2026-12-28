using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Application.DTOs.Inventario;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Integración y concurrencia real sobre SQL Server para los ajustes de
/// inventario de materia prima, la eliminación en cascada y las carreras entre
/// operaciones de lote y de compra.
/// </summary>
[Collection("SqlIntegration")]
public sealed class CompraCafeAjusteConcurrenciaSqlTests
{
    private readonly ProyectoCafeSqlIntegrationFactory _factory;

    public CompraCafeAjusteConcurrenciaSqlTests(
        ProyectoCafeSqlIntegrationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task AjustesPositivoYNegativo_ActualizanLedgerYRespetanInvariantes()
    {
        var compra = await _factory.SeedCompraCafeConSaldoAsync(
            pesoInicialKg: 100m);
        var (usuarioPositivoId, usuarioNegativoId) =
            await SeedUsuariosAjusteAsync();

        using (var scope = _factory.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<CompraCafeService>();
            var positivo = await service.AjustarInventarioAsync(
                compra.CompraCafeId,
                new AjustarInventarioCompraCafeRequest
                {
                    PesoDisponibleObjetivoKg = 130m,
                    Observacion = "Conteo físico inicial",
                },
                usuarioId: usuarioPositivoId,
                CancellationToken.None);

            Assert.Equal(OperationStatus.Success, positivo.Status);
            Assert.Equal(130m, positivo.Value!.Inventario!.PesoDisponibleKg);
            Assert.Equal(0m, positivo.Value.Inventario.PesoConsumidoKg);
            var ajustePositivo = Assert.Single(
                positivo.Value.MovimientosInventario,
                x => x.TipoMovimiento ==
                     TipoMovimientoInventarioCompraCafe.AjustePositivo);
            Assert.Equal(30m, ajustePositivo.PesoKg);
            Assert.Equal(usuarioPositivoId, ajustePositivo.UsuarioId);
            Assert.Equal("Conteo físico inicial", ajustePositivo.Observacion);
            Assert.Equal(
                $"AJUSTE-{positivo.Value.NumeroCompra}",
                ajustePositivo.Referencia);
        }

        using (var scope = _factory.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<CompraCafeService>();
            var negativo = await service.AjustarInventarioAsync(
                compra.CompraCafeId,
                new AjustarInventarioCompraCafeRequest
                {
                    PesoDisponibleObjetivoKg = 110m,
                    Observacion = "Merma verificada",
                },
                usuarioId: usuarioNegativoId,
                CancellationToken.None);

            Assert.Equal(OperationStatus.Success, negativo.Status);
            Assert.Equal(110m, negativo.Value!.Inventario!.PesoDisponibleKg);
            Assert.Equal(0m, negativo.Value.Inventario.PesoConsumidoKg);
            var ajusteNegativo = Assert.Single(
                negativo.Value.MovimientosInventario,
                x => x.TipoMovimiento ==
                     TipoMovimientoInventarioCompraCafe.AjusteNegativo);
            Assert.Equal(20m, ajusteNegativo.PesoKg);
            Assert.Equal(usuarioNegativoId, ajusteNegativo.UsuarioId);
        }

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        await AssertLedgerInvariantsAsync(db, compra.CompraCafeId);
    }

    [Fact]
    public async Task Ajuste_ConLoteVigenteSeRechazaYConLoteEliminadoSePermite()
    {
        var compra = await _factory.SeedCompraCafeConSaldoAsync(
            pesoInicialKg: 100m);
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var catalogos = await SeedCatalogosLoteAsync(suffix);
        var codigoLote = $"LOTE-AJUSTE-{suffix}";
        int loteCafeId;

        using (var scope = _factory.Services.CreateScope())
        {
            var loteService = scope.ServiceProvider.GetRequiredService<LoteCafeService>();
            var creado = await loteService.CreateLoteAsync(
                CreateLoteRequest(
                    codigoLote,
                    compra.TipoTuesteCafeId,
                    compra.CompraCafeId,
                    10m,
                    catalogos.PresentacionCafeId,
                    catalogos.TipoCafeId),
                CancellationToken.None);
            Assert.True(creado.IsSuccess);
            loteCafeId = creado.Value;
        }

        using (var scope = _factory.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<CompraCafeService>();
            var bloqueado = await service.AjustarInventarioAsync(
                compra.CompraCafeId,
                new AjustarInventarioCompraCafeRequest
                {
                    PesoDisponibleObjetivoKg = 120m,
                    Observacion = "Intento con lote vigente",
                },
                usuarioId: null,
                CancellationToken.None);

            Assert.Equal(OperationStatus.ValidationFailed, bloqueado.Status);
            Assert.True(bloqueado.Errors.ContainsKey("Compra"));
        }

        using (var scope = _factory.Services.CreateScope())
        {
            var loteService = scope.ServiceProvider.GetRequiredService<LoteCafeService>();
            var eliminado = await loteService.DeleteLoteAsync(
                loteCafeId,
                usuarioId: null,
                CancellationToken.None);
            Assert.Equal(OperationStatus.Success, eliminado.Status);
        }

        using (var scope = _factory.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<CompraCafeService>();
            var permitido = await service.AjustarInventarioAsync(
                compra.CompraCafeId,
                new AjustarInventarioCompraCafeRequest
                {
                    PesoDisponibleObjetivoKg = 90m,
                    Observacion = "Ajuste tras eliminar lote",
                },
                usuarioId: null,
                CancellationToken.None);

            Assert.Equal(OperationStatus.Success, permitido.Status);
            Assert.Equal(90m, permitido.Value!.Inventario!.PesoDisponibleKg);
            Assert.Contains(
                permitido.Value.MovimientosInventario,
                x => x.TipoMovimiento ==
                         TipoMovimientoInventarioCompraCafe.AjusteNegativo &&
                     x.PesoKg == 10m);
        }

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        await AssertLedgerInvariantsAsync(db, compra.CompraCafeId);
        var lotePersistido = await db.LotesCafeTerminado
            .AsNoTracking()
            .SingleAsync(x => x.LoteCafeId == loteCafeId);
        Assert.Equal(EstadoLoteCafe.Eliminado, lotePersistido.Estado);
    }

    [Fact]
    public async Task EliminarCompra_ConLoteEliminadoYSinCostos_BorraEnCascadaSinErroresDeFk()
    {
        var compra = await _factory.SeedCompraCafeConSaldoAsync(
            pesoInicialKg: 100m,
            requiereSecado: true);
        int loteCafeId;
        int movimientoSecadoId;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var lote = new LoteCafeTerminado
            {
                CodigoLote = $"LOTE-ELIM-{Guid.NewGuid():N}"[..30],
                FechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
                Estado = EstadoLoteCafe.Eliminado,
                CreadoEn = DateTime.UtcNow,
            };
            db.LotesCafeTerminado.Add(lote);
            await db.SaveChangesAsync();
            loteCafeId = lote.LoteCafeId;

            movimientoSecadoId = await db.MovimientosInventarioCompraCafe
                .AsNoTracking()
                .Where(x =>
                    x.CompraCafeId == compra.CompraCafeId &&
                    x.TipoMovimiento ==
                    TipoMovimientoInventarioCompraCafe.EntradaSecado)
                .Select(x => x.MovimientoInventarioCompraCafeId)
                .SingleAsync();

            // Movimiento de secado dentro de la compra para forzar el orden de
            // borrado entre movimientos y secados.
            var movimientoSecado = await db.MovimientosInventarioCompraCafe
                .SingleAsync(x =>
                    x.MovimientoInventarioCompraCafeId == movimientoSecadoId);
            movimientoSecado.LoteCafeId = null;

            db.MovimientosInventarioCompraCafe.AddRange(
                new MovimientoInventarioCompraCafe
                {
                    CompraCafeId = compra.CompraCafeId,
                    LoteCafeId = loteCafeId,
                    TipoMovimiento =
                        TipoMovimientoInventarioCompraCafe.ConsumoLote,
                    PesoKg = 10m,
                    FechaMovimiento = DateTime.UtcNow,
                    Referencia = "CONSUMO-LOTE-ELIMINADO",
                    Observacion = "Consumo de lote eliminado.",
                    CreadoEn = DateTime.UtcNow,
                },
                new MovimientoInventarioCompraCafe
                {
                    CompraCafeId = compra.CompraCafeId,
                    LoteCafeId = loteCafeId,
                    TipoMovimiento =
                        TipoMovimientoInventarioCompraCafe.ReversaConsumo,
                    PesoKg = 10m,
                    FechaMovimiento = DateTime.UtcNow,
                    Referencia = "REVERSA-LOTE-ELIMINADO",
                    Observacion = "Reversa de lote eliminado.",
                    CreadoEn = DateTime.UtcNow,
                });

            var inventario = await db.InventariosCompraCafe
                .SingleAsync(x => x.CompraCafeId == compra.CompraCafeId);
            inventario.PesoDisponibleKg = 90m;
            inventario.PesoConsumidoKg = 0m;

            db.ComprasCafeIncentivos.Add(new CompraCafeIncentivo
            {
                CompraCafeId = compra.CompraCafeId,
                ModalidadAplicada =
                    ModalidadIncentivoCompraCafe.ValorFijoPorKg,
                ValorAplicado = 100m,
                MontoCalculado = 10_000m,
            });

            await db.SaveChangesAsync();
        }

        using (var scope = _factory.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<CompraCafeService>();
            var ajuste = await service.AjustarInventarioAsync(
                compra.CompraCafeId,
                new AjustarInventarioCompraCafeRequest
                {
                    PesoDisponibleObjetivoKg = 95m,
                    Observacion = "Ajuste previo a eliminación",
                },
                usuarioId: null,
                CancellationToken.None);
            Assert.Equal(OperationStatus.Success, ajuste.Status);

            var eliminado = await service.DeleteCompraAsync(
                compra.CompraCafeId,
                CancellationToken.None);

            Assert.Equal(OperationStatus.Success, eliminado.Status);
        }

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider
            .GetRequiredService<ProyectoCafeDbContext>();
        Assert.False(await verifyDb.ComprasCafe.AnyAsync(x =>
            x.CompraCafeId == compra.CompraCafeId));
        Assert.False(await verifyDb.InventariosCompraCafe.AnyAsync(x =>
            x.CompraCafeId == compra.CompraCafeId));
        Assert.False(await verifyDb.MovimientosInventarioCompraCafe.AnyAsync(x =>
            x.CompraCafeId == compra.CompraCafeId));
        Assert.False(await verifyDb.SecadosCompraCafe.AnyAsync(x =>
            x.CompraCafeId == compra.CompraCafeId));
        Assert.False(await verifyDb.ComprasCafeIncentivos.AnyAsync(x =>
            x.CompraCafeId == compra.CompraCafeId));
        Assert.False(await verifyDb.EventosCompraCafe.AnyAsync(x =>
            x.CompraCafeId == compra.CompraCafeId));
        Assert.True(await verifyDb.LotesCafeTerminado.AnyAsync(x =>
            x.LoteCafeId == loteCafeId));
        Assert.False(await verifyDb.CostosLote.AnyAsync(x =>
            x.LoteCafeId == loteCafeId));
    }

    [Fact]
    public async Task EliminarCompra_ConCostosHistoricos_DevuelveBloqueoClaro()
    {
        var compra = await _factory.SeedCompraCafeConSaldoAsync(
            pesoInicialKg: 100m);
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var catalogos = await SeedCatalogosLoteAsync(suffix);
        int loteCafeId;

        using (var scope = _factory.Services.CreateScope())
        {
            var loteService = scope.ServiceProvider.GetRequiredService<LoteCafeService>();
            var creado = await loteService.CreateLoteAsync(
                CreateLoteRequest(
                    $"LOTE-COSTO-{suffix}",
                    compra.TipoTuesteCafeId,
                    compra.CompraCafeId,
                    10m,
                    catalogos.PresentacionCafeId,
                    catalogos.TipoCafeId),
                CancellationToken.None);
            Assert.True(creado.IsSuccess);
            loteCafeId = creado.Value;

            var eliminado = await loteService.DeleteLoteAsync(
                loteCafeId,
                usuarioId: null,
                CancellationToken.None);
            Assert.Equal(OperationStatus.Success, eliminado.Status);
        }

        using (var scope = _factory.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<CompraCafeService>();
            var detalle = await service.GetCompraAsync(
                compra.CompraCafeId,
                CancellationToken.None);
            Assert.True(detalle.IsSuccess);
            Assert.True(detalle.Value!.PuedeEditarse);
            Assert.True(detalle.Value.PuedeAjustarInventario);
            Assert.False(detalle.Value.PuedeEliminarse);
            Assert.Equal(
                MotivoBloqueoEliminacionCompraCafe.CostosLote,
                detalle.Value.MotivoBloqueoEliminacion);

            var bloqueado = await service.DeleteCompraAsync(
                compra.CompraCafeId,
                CancellationToken.None);
            Assert.Equal(OperationStatus.ValidationFailed, bloqueado.Status);
            Assert.True(bloqueado.Errors.TryGetValue("Compra", out var errores));
            Assert.Contains(
                errores!,
                mensaje => mensaje.Contains(
                    "costos",
                    StringComparison.OrdinalIgnoreCase));
        }

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        Assert.True(await db.ComprasCafe.AnyAsync(x =>
            x.CompraCafeId == compra.CompraCafeId));
        Assert.True(await db.CostosLote.AnyAsync(x =>
            x.LoteCafeId == loteCafeId));
    }

    [Fact]
    public async Task AjustarCompraYCrearLoteConcurrentes_SoloUnaOperacionConfirma()
    {
        var compra = await _factory.SeedCompraCafeConSaldoAsync(
            pesoInicialKg: 100m);
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var catalogos = await SeedCatalogosLoteAsync(suffix);
        var codigoLote = $"LOTE-CONC-AJUSTE-{suffix}";

        using var ajusteScope = _factory.Services.CreateScope();
        using var loteScope = _factory.Services.CreateScope();
        var compraService = ajusteScope.ServiceProvider
            .GetRequiredService<CompraCafeService>();
        var loteService = loteScope.ServiceProvider
            .GetRequiredService<LoteCafeService>();

        var start = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var ajusteTask = RunAsync(
            () => compraService.AjustarInventarioAsync(
                compra.CompraCafeId,
                new AjustarInventarioCompraCafeRequest
                {
                    PesoDisponibleObjetivoKg = 5m,
                    Observacion = "Ajuste concurrente con alta de lote",
                },
                usuarioId: null,
                CancellationToken.None),
            start);
        var loteTask = RunAsync(
            () => loteService.CreateLoteAsync(
                CreateLoteRequest(
                    codigoLote,
                    compra.TipoTuesteCafeId,
                    compra.CompraCafeId,
                    10m,
                    catalogos.PresentacionCafeId,
                    catalogos.TipoCafeId),
                CancellationToken.None),
            start);

        start.SetResult();
        var ajusteResult = await ajusteTask;
        var loteResult = await loteTask;

        Assert.False(
            ajusteResult.IsSuccess && loteResult.IsSuccess,
            $"Ambas operaciones confirmaron. Ajuste={ajusteResult.Status}, Lote={loteResult.Status}.");
        Assert.True(ajusteResult.IsSuccess || loteResult.IsSuccess);

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        await AssertLedgerInvariantsAsync(db, compra.CompraCafeId);
        var loteExiste = await db.LotesCafeTerminado
            .AsNoTracking()
            .AnyAsync(x => x.CodigoLote == codigoLote);
        Assert.Equal(loteResult.IsSuccess, loteExiste);
        if (ajusteResult.IsSuccess)
        {
            var inventario = await db.InventariosCompraCafe
                .AsNoTracking()
                .SingleAsync(x => x.CompraCafeId == compra.CompraCafeId);
            Assert.Equal(5m, inventario.PesoDisponibleKg);
            Assert.Equal(0m, inventario.PesoConsumidoKg);
        }
    }

    [Fact]
    public async Task RegularizarLoteYEliminarCompraConcurrentes_SoloUnaOperacionConfirma()
    {
        var compra = await _factory.SeedCompraCafeConSaldoAsync(
            pesoInicialKg: 100m);
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        int loteCafeId;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var lote = new LoteCafeTerminado
            {
                CodigoLote = $"LOTE-HIST-CONC-{suffix}",
                FechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
                Estado = EstadoLoteCafe.Activo,
                CreadoEn = DateTime.UtcNow,
            };
            db.LotesCafeTerminado.Add(lote);
            await db.SaveChangesAsync();
            loteCafeId = lote.LoteCafeId;
        }

        using var regularizarScope = _factory.Services.CreateScope();
        using var deleteScope = _factory.Services.CreateScope();
        var loteService = regularizarScope.ServiceProvider
            .GetRequiredService<LoteCafeService>();
        var compraService = deleteScope.ServiceProvider
            .GetRequiredService<CompraCafeService>();

        var start = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var regularizarTask = RunAsync(
            () => loteService.RegularizarTrazabilidadAsync(
                loteCafeId,
                new RegularizarTrazabilidadLoteCafeRequest
                {
                    Consumos =
                    [
                        new ConsumoLoteCafeRequest
                        {
                            CompraCafeId = compra.CompraCafeId,
                            PesoKg = 10m,
                        },
                    ],
                },
                usuarioId: null,
                CancellationToken.None),
            start);
        var deleteTask = RunAsync(
            () => compraService.DeleteCompraAsync(
                compra.CompraCafeId,
                CancellationToken.None),
            start);

        start.SetResult();
        var regularizarResult = await regularizarTask;
        var deleteResult = await deleteTask;

        Assert.False(
            regularizarResult.IsSuccess && deleteResult.IsSuccess,
            $"Ambas operaciones confirmaron. Regularizar={regularizarResult.Status}, Delete={deleteResult.Status}.");
        Assert.True(regularizarResult.IsSuccess || deleteResult.IsSuccess);

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider
            .GetRequiredService<ProyectoCafeDbContext>();
        var compraPersistida = await verifyDb.ComprasCafe
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompraCafeId == compra.CompraCafeId);
        var lotePersistido = await verifyDb.LotesCafeTerminado
            .AsNoTracking()
            .SingleAsync(x => x.LoteCafeId == loteCafeId);

        if (deleteResult.IsSuccess)
        {
            Assert.Null(compraPersistida);
            Assert.False(await verifyDb.MovimientosInventarioCompraCafe.AnyAsync(x =>
                x.CompraCafeId == compra.CompraCafeId));
            Assert.Null(lotePersistido.PesoMateriaPrimaKg);
        }
        else
        {
            Assert.NotNull(compraPersistida);
            await AssertLedgerInvariantsAsync(verifyDb, compra.CompraCafeId);
            Assert.Equal(10m, lotePersistido.PesoMateriaPrimaKg);
        }
    }

    [Fact]
    public async Task EditarCompraYCrearLoteConcurrentes_MantienenEstadoConsistente()
    {
        var compra = await _factory.SeedCompraCafeConSaldoAsync(
            pesoInicialKg: 100m);
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var catalogos = await SeedCatalogosLoteAsync(suffix);
        var codigoLote = $"LOTE-CONC-EDIT-{suffix}";

        using var editScope = _factory.Services.CreateScope();
        using var loteScope = _factory.Services.CreateScope();
        var compraService = editScope.ServiceProvider
            .GetRequiredService<CompraCafeService>();
        var loteService = loteScope.ServiceProvider
            .GetRequiredService<LoteCafeService>();

        var caficultorId = await GetCaficultorIdAsync(compra.CompraCafeId);
        var start = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var editTask = RunAsync(
            () => compraService.UpdateCompraAsync(
                compra.CompraCafeId,
                new UpdateCompraCafeRequest
                {
                    CaficultorId = caficultorId,
                    FechaCompra = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).ToDateOnly(),
                    TipoCompraCafeId = compra.TipoCompraCafeId,
                    VariedadCafeId = compra.VariedadCafeId,
                    PesoInicialKg = 80m,
                    PrecioCarga = 1000m,
                    Observacion = "Edición concurrente con alta de lote",
                },
                usuarioId: null,
                CancellationToken.None),
            start);
        var loteTask = RunAsync(
            () => loteService.CreateLoteAsync(
                CreateLoteRequest(
                    codigoLote,
                    compra.TipoTuesteCafeId,
                    compra.CompraCafeId,
                    50m,
                    catalogos.PresentacionCafeId,
                    catalogos.TipoCafeId),
                CancellationToken.None),
            start);

        start.SetResult();
        var editResult = await editTask;
        var loteResult = await loteTask;

        Assert.True(editResult.IsSuccess || loteResult.IsSuccess);

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        await AssertLedgerInvariantsAsync(db, compra.CompraCafeId);
        var inventario = await db.InventariosCompraCafe
            .AsNoTracking()
            .SingleAsync(x => x.CompraCafeId == compra.CompraCafeId);

        if (editResult.IsSuccess)
        {
            Assert.True(loteResult.IsSuccess);
            Assert.Equal(30m, inventario.PesoDisponibleKg);
            Assert.Equal(50m, inventario.PesoConsumidoKg);
        }
        else
        {
            Assert.True(loteResult.IsSuccess);
            Assert.Equal(50m, inventario.PesoDisponibleKg);
            Assert.Equal(50m, inventario.PesoConsumidoKg);
        }

        async Task<int> GetCaficultorIdAsync(int compraCafeId)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            return await db.ComprasCafe
                .AsNoTracking()
                .Where(x => x.CompraCafeId == compraCafeId)
                .Select(x => x.CaficultorId)
                .SingleAsync();
        }
    }

    private async Task<(int UsuarioPositivoId, int UsuarioNegativoId)>
        SeedUsuariosAjusteAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var suffix = Guid.NewGuid().ToString("N")[..8].ToLowerInvariant();
        var positivo = new Usuario
        {
            Email = $"ajuste-positivo-{suffix}@test.local",
            EmailNormalizado = $"ajuste-positivo-{suffix}@test.local",
            Nombre = "Usuario ajuste positivo",
            PasswordHash = "test",
            Estado = UsuarioEstado.Activo,
            CreadoEn = DateTime.UtcNow,
        };
        var negativo = new Usuario
        {
            Email = $"ajuste-negativo-{suffix}@test.local",
            EmailNormalizado = $"ajuste-negativo-{suffix}@test.local",
            Nombre = "Usuario ajuste negativo",
            PasswordHash = "test",
            Estado = UsuarioEstado.Activo,
            CreadoEn = DateTime.UtcNow,
        };
        db.Usuarios.AddRange(positivo, negativo);
        await db.SaveChangesAsync();
        return (positivo.UsuarioId, negativo.UsuarioId);
    }

    private async Task<(
        int PresentacionCafeId,
        int TipoCafeId)> SeedCatalogosLoteAsync(string suffix)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var presentacion = new PresentacionCafe
        {
            Codigo = $"P-{suffix}",
            Nombre = $"Presentación {suffix}",
            PesoUnitarioGramos = 250,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = DateTime.UtcNow,
        };
        var tipoCafe = new TipoCafe
        {
            Codigo = $"T-{suffix}",
            Nombre = $"Tipo {suffix}",
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = DateTime.UtcNow,
        };
        db.PresentacionesCafe.Add(presentacion);
        db.TiposCafe.Add(tipoCafe);
        await db.SaveChangesAsync();
        return (presentacion.PresentacionCafeId, tipoCafe.TipoCafeId);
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

    private static CreateLoteCafeRequest CreateLoteRequest(
        string codigoLote,
        int tipoTuesteCafeId,
        int compraCafeId,
        decimal pesoKg,
        int presentacionCafeId,
        int tipoCafeId) =>
        new()
        {
            CodigoLote = codigoLote,
            FechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            Observacion = "Concurrencia de ajuste de inventario.",
            TipoTuesteCafeId = tipoTuesteCafeId,
            Consumos =
            [
                new ConsumoLoteCafeRequest
                {
                    CompraCafeId = compraCafeId,
                    PesoKg = pesoKg,
                },
            ],
            Ingresos =
            [
                new IngresoLoteCafeRequest
                {
                    PresentacionCafeId = presentacionCafeId,
                    TipoCafeId = tipoCafeId,
                    CantidadPaquetes = 1,
                },
            ],
        };

    private static Task<OperationResult> RunAsync(
        Func<Task<OperationResult>> operation,
        TaskCompletionSource start)
    {
        return Task.Run(async () =>
        {
            await start.Task;
            try
            {
                return await operation();
            }
            catch (Exception)
            {
                return OperationResult.Conflict();
            }
        });
    }

    private static Task<OperationResult> RunAsync<T>(
        Func<Task<OperationResult<T>>> operation,
        TaskCompletionSource start)
    {
        return Task.Run(async () =>
        {
            await start.Task;
            try
            {
                return (OperationResult)await operation();
            }
            catch (Exception)
            {
                return OperationResult.Conflict();
            }
        });
    }
}
