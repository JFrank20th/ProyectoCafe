using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Application.DTOs.Inventario;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Integración y concurrencia real sobre SQL Server para la eliminación física
/// de compras de café. Valida el borrado en cascada de registros propios, el
/// bloqueo con dependencias externas y la carrera contra creación de lotes y
/// registro de secado.
/// </summary>
[Collection("SqlIntegration")]
public sealed class CompraCafeEliminacionConcurrenciaSqlTests
{
    private readonly ProyectoCafeSqlIntegrationFactory _factory;

    public CompraCafeEliminacionConcurrenciaSqlTests(
        ProyectoCafeSqlIntegrationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task EliminarCompraSinDependencias_EliminaEnCascadaEnSqlServer()
    {
        var compra = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);

        using (var scope = _factory.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<CompraCafeService>();
            var result = await service.DeleteCompraAsync(
                compra.CompraCafeId,
                CancellationToken.None);

            Assert.Equal(OperationStatus.Success, result.Status);
        }

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();

        Assert.False(await db.ComprasCafe.AnyAsync(x =>
            x.CompraCafeId == compra.CompraCafeId));
        Assert.False(await db.InventariosCompraCafe.AnyAsync(x =>
            x.CompraCafeId == compra.CompraCafeId));
        Assert.False(await db.MovimientosInventarioCompraCafe.AnyAsync(x =>
            x.CompraCafeId == compra.CompraCafeId));
        Assert.False(await db.EventosCompraCafe.AnyAsync(x =>
            x.CompraCafeId == compra.CompraCafeId));
        Assert.False(await db.ComprasCafeIncentivos.AnyAsync(x =>
            x.CompraCafeId == compra.CompraCafeId));
    }

    [Fact]
    public async Task EliminarCompraConConsumoDeLote_SeBloqueaInclusoTrasEliminarLote()
    {
        var compra = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var codigoLote = $"LOTE-BLOQUEA-COMPRA-{suffix}";
        int loteCafeId;

        using (var scope = _factory.Services.CreateScope())
        {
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

            var loteService = scope.ServiceProvider.GetRequiredService<LoteCafeService>();
            var lote = await loteService.CreateLoteAsync(
                CreateLoteRequest(
                    codigoLote,
                    compra.TipoTuesteCafeId,
                    compra.CompraCafeId,
                    10m,
                    presentacion.PresentacionCafeId,
                    tipoCafe.TipoCafeId),
                CancellationToken.None);
            Assert.True(lote.IsSuccess);
            loteCafeId = lote.Value;
        }

        using (var scope = _factory.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<CompraCafeService>();
            var detail = await service.GetCompraAsync(
                compra.CompraCafeId,
                CancellationToken.None);
            Assert.True(detail.IsSuccess);
            Assert.False(detail.Value!.PuedeEliminarse);
            Assert.Equal(
                MotivoBloqueoEliminacionCompraCafe.AsociadoLoteCafeTostado,
                detail.Value.MotivoBloqueoEliminacion);

            var blocked = await service.DeleteCompraAsync(
                compra.CompraCafeId,
                CancellationToken.None);
            Assert.Equal(OperationStatus.ValidationFailed, blocked.Status);
        }

        // Al eliminar el lote se revierte el saldo, pero se conservan los costos
        // anulados asociados a la compra, por lo que la eliminación sigue bloqueada
        // por costos históricos y no por el lote eliminado.
        using (var scope = _factory.Services.CreateScope())
        {
            var loteService = scope.ServiceProvider.GetRequiredService<LoteCafeService>();
            var deletedLote = await loteService.DeleteLoteAsync(
                loteCafeId,
                usuarioId: null,
                CancellationToken.None);
            Assert.Equal(OperationStatus.Success, deletedLote.Status);
        }

        using (var scope = _factory.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<CompraCafeService>();
            var detail = await service.GetCompraAsync(
                compra.CompraCafeId,
                CancellationToken.None);
            Assert.True(detail.IsSuccess);
            Assert.True(detail.Value!.PuedeEditarse);
            Assert.False(detail.Value.PuedeEliminarse);
            Assert.Equal(
                MotivoBloqueoEliminacionCompraCafe.CostosLote,
                detail.Value.MotivoBloqueoEliminacion);

            var blockedAgain = await service.DeleteCompraAsync(
                compra.CompraCafeId,
                CancellationToken.None);
            Assert.Equal(OperationStatus.ValidationFailed, blockedAgain.Status);
        }

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        Assert.True(await verifyDb.ComprasCafe.AnyAsync(x =>
            x.CompraCafeId == compra.CompraCafeId));
        Assert.True(await verifyDb.LotesCafeTerminado.AnyAsync(x =>
            x.LoteCafeId == loteCafeId));
        Assert.Equal(
            2,
            await verifyDb.MovimientosInventarioCompraCafe
                .AsNoTracking()
                .CountAsync(x =>
                    x.CompraCafeId == compra.CompraCafeId &&
                    (x.TipoMovimiento ==
                        TipoMovimientoInventarioCompraCafe.ConsumoLote ||
                     x.TipoMovimiento ==
                        TipoMovimientoInventarioCompraCafe.ReversaConsumo)));
    }

    [Fact]
    public async Task EliminarCompraYCrearLoteConcurrentes_NoDejanEstadoInconsistente()
    {
        var compra = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var codigoLote = $"LOTE-CONC-COMPRA-{suffix}";

        int presentacionCafeId;
        int tipoCafeId;
        using (var catalogScope = _factory.Services.CreateScope())
        {
            var catalogDb = catalogScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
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
            catalogDb.PresentacionesCafe.Add(presentacion);
            catalogDb.TiposCafe.Add(tipoCafe);
            await catalogDb.SaveChangesAsync();
            presentacionCafeId = presentacion.PresentacionCafeId;
            tipoCafeId = tipoCafe.TipoCafeId;
        }

        using var deleteScope = _factory.Services.CreateScope();
        using var loteScope = _factory.Services.CreateScope();
        var compraService = deleteScope.ServiceProvider.GetRequiredService<CompraCafeService>();
        var loteService = loteScope.ServiceProvider.GetRequiredService<LoteCafeService>();

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var deleteTask = RunAsync(
            () => compraService.DeleteCompraAsync(
                compra.CompraCafeId,
                CancellationToken.None),
            start);
        var loteTask = RunAsync(
            () => loteService.CreateLoteAsync(
                CreateLoteRequest(
                    codigoLote,
                    compra.TipoTuesteCafeId,
                    compra.CompraCafeId,
                    10m,
                    presentacionCafeId,
                    tipoCafeId),
                CancellationToken.None),
            start);

        start.SetResult();
        var deleteResult = await deleteTask;
        var loteResult = await loteTask;

        Assert.False(
            deleteResult.IsSuccess && loteResult.IsSuccess,
            $"Ambas operaciones confirmaron. Delete={deleteResult.Status}, Lote={loteResult.Status}.");
        Assert.True(deleteResult.IsSuccess || loteResult.IsSuccess);

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var compraPersistida = await db.ComprasCafe
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompraCafeId == compra.CompraCafeId);
        var lotePersistido = await db.LotesCafeTerminado
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.CodigoLote == codigoLote);

        if (deleteResult.IsSuccess)
        {
            Assert.Null(compraPersistida);
            Assert.Null(lotePersistido);
            Assert.False(await db.InventariosCompraCafe.AnyAsync(x =>
                x.CompraCafeId == compra.CompraCafeId));
            Assert.False(await db.MovimientosInventarioCompraCafe.AnyAsync(x =>
                x.CompraCafeId == compra.CompraCafeId));
        }
        else
        {
            Assert.NotNull(compraPersistida);
            Assert.NotNull(lotePersistido);
            var inventario = await db.InventariosCompraCafe
                .AsNoTracking()
                .SingleAsync(x => x.CompraCafeId == compra.CompraCafeId);
            Assert.Equal(90m, inventario.PesoDisponibleKg);
            Assert.Equal(10m, inventario.PesoConsumidoKg);
            Assert.Equal(
                1,
                await db.MovimientosInventarioCompraCafe
                    .AsNoTracking()
                    .CountAsync(x =>
                        x.CompraCafeId == compra.CompraCafeId &&
                        x.TipoMovimiento ==
                        TipoMovimientoInventarioCompraCafe.ConsumoLote));
        }
    }

    [Fact]
    public async Task EliminarCompraYRegistrarSecadoConcurrentes_NoDejanEstadoInconsistente()
    {
        var compraId = await SeedCompraRequiereSecadoSinSecadoAsync();

        using var deleteScope = _factory.Services.CreateScope();
        using var secadoScope = _factory.Services.CreateScope();
        var compraService = deleteScope.ServiceProvider.GetRequiredService<CompraCafeService>();
        var secadoService = secadoScope.ServiceProvider.GetRequiredService<CompraCafeService>();

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var deleteTask = RunAsync(
            () => compraService.DeleteCompraAsync(compraId, CancellationToken.None),
            start);
        var secadoTask = RunAsync(
            () => secadoService.RegistrarSecadoAsync(
                compraId,
                new RegistrarSecadoCompraCafeRequest
                {
                    FechaRecoleccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-2).ToDateOnly(),
                    PesoFinalKg = 200m,
                    Completo = true,
                    Observacion = "Concurrencia con eliminación.",
                },
                usuarioId: null,
                CancellationToken.None),
            start);

        start.SetResult();
        var deleteResult = await deleteTask;
        var secadoResult = await secadoTask;

        Assert.True(deleteResult.IsSuccess || secadoResult.IsSuccess);

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var compraPersistida = await db.ComprasCafe
            .AsNoTracking()
            .Include(x => x.Secados)
            .Include(x => x.Inventario)
            .SingleOrDefaultAsync(x => x.CompraCafeId == compraId);

        if (deleteResult.IsSuccess)
        {
            Assert.Null(compraPersistida);
            Assert.False(await db.SecadosCompraCafe.AnyAsync(x =>
                x.CompraCafeId == compraId));
            Assert.False(await db.MovimientosInventarioCompraCafe.AnyAsync(x =>
                x.CompraCafeId == compraId));
        }
        else
        {
            Assert.NotNull(compraPersistida);
            var secado = Assert.Single(compraPersistida!.Secados);
            Assert.True(secado.Completo);
            Assert.Equal(
                EstadoInventarioCompraCafe.Disponible,
                ProyectoCafe.Domain.Rules.InventarioCompraCafeReglas.CalcularEstado(
                    compraPersistida.RequiereSecadoAplicado,
                    compraPersistida.Secados.Count > 0,
                    compraPersistida.Secados.Any(x => x.Completo),
                    compraPersistida.Inventario?.PesoDisponibleKg ?? 0m,
                    compraPersistida.Inventario?.PesoConsumidoKg ?? 0m));
            Assert.Equal(
                1,
                await db.MovimientosInventarioCompraCafe
                    .AsNoTracking()
                    .CountAsync(x =>
                        x.CompraCafeId == compraId &&
                        x.TipoMovimiento ==
                        TipoMovimientoInventarioCompraCafe.EntradaSecado));
        }
    }

    private async Task<int> SeedCompraRequiereSecadoSinSecadoAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var now = DateTime.UtcNow;

        var caficultor = new Caficultor
        {
            TipoIdentificacion = "CC",
            NumeroIdentificacion = $"C-{suffix}",
            Nombre = $"Caficultor {suffix}",
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        var variedad = new VariedadCafe
        {
            Codigo = $"V-{suffix}",
            Nombre = $"Variedad {suffix}",
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        var tipo = new TipoCompraCafe
        {
            Codigo = $"T-{suffix}",
            Nombre = $"Tipo {suffix}",
            RequiereSecado = true,
            PorcentajePrecioCarga = 100m,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        db.Caficultores.Add(caficultor);
        db.VariedadesCafe.Add(variedad);
        db.TiposCompraCafe.Add(tipo);
        await db.SaveChangesAsync();

        var service = scope.ServiceProvider.GetRequiredService<CompraCafeService>();
        var result = await service.CreateCompraAsync(
            new CreateCompraCafeRequest
            {
                CaficultorId = caficultor.CaficultorId,
                FechaCompra = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(now).ToDateOnly(),
                TipoCompraCafeId = tipo.TipoCompraCafeId,
                VariedadCafeId = variedad.VariedadCafeId,
                PesoInicialKg = 250m,
                PrecioCarga = 1000m,
                Observacion = "Compra para concurrencia de eliminación y secado.",
            },
            usuarioId: null,
            CancellationToken.None);
        Assert.True(result.IsSuccess);
        return result.Value!.CompraCafeId;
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
            Observacion = "Concurrencia de eliminación de compra.",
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
