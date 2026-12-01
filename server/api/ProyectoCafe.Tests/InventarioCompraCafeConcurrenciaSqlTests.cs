using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Concurrencia real sobre SQL Server: dos secados o dos ajustes simultáneos
/// sobre la misma compra no pueden dejar el saldo negativo ni duplicar el ledger.
/// </summary>
[Collection("SqlIntegration")]
public sealed class InventarioCompraCafeConcurrenciaSqlTests
    : IClassFixture<ProyectoCafeSqlIntegrationFactory>
{
    private readonly ProyectoCafeSqlIntegrationFactory _factory;

    public InventarioCompraCafeConcurrenciaSqlTests(
        ProyectoCafeSqlIntegrationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task DosSecadosSimultaneos_SoloUnoConsumeElPendiente()
    {
        var compraId = await SeedCompraAsync(requiereSecado: true);

        using var scope1 = _factory.Services.CreateScope();
        using var scope2 = _factory.Services.CreateScope();
        var service1 = scope1.ServiceProvider.GetRequiredService<CompraCafeService>();
        var service2 = scope2.ServiceProvider.GetRequiredService<CompraCafeService>();

        var request = new RegistrarSecadoCompraCafeRequest
        {
            FechaRecoleccion = DateTime.UtcNow.Date.AddDays(-2),
            PesoEntradaKg = 250m,
            PesoFinalKg = 200m,
            FechaPesajeFinal = DateTime.UtcNow.Date.AddDays(-1),
            Observacion = "Concurrencia de secado.",
        };

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var task1 = RunAsync(() => service1.RegistrarSecadoAsync(
            compraId, request, null, CancellationToken.None), start);
        var task2 = RunAsync(() => service2.RegistrarSecadoAsync(
            compraId, request, null, CancellationToken.None), start);

        start.SetResult();
        var results = await Task.WhenAll(task1, task2);

        Assert.Equal(1, results.Count(r => r.IsSuccess));

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var compra = await db.ComprasCafe
            .AsNoTracking()
            .Include(x => x.Secados)
            .Include(x => x.Inventario)
            .SingleAsync(x => x.CompraCafeId == compraId);

        Assert.Single(compra.Secados);
        Assert.Equal(200m, compra.Inventario!.PesoDisponibleKg);
        Assert.Equal(
            1,
            await db.MovimientosInventarioCompraCafe
                .AsNoTracking()
                .CountAsync(x =>
                    x.CompraCafeId == compraId &&
                    x.TipoMovimiento ==
                    TipoMovimientoInventarioCompraCafe.EntradaSecado));
    }

    [Fact]
    public async Task DosAjustesNegativosSimultaneos_NoDejanSaldoNegativo()
    {
        var compraId = await SeedCompraAsync(requiereSecado: false);

        using var scope1 = _factory.Services.CreateScope();
        using var scope2 = _factory.Services.CreateScope();
        var service1 = scope1.ServiceProvider
            .GetRequiredService<InventarioCompraCafeService>();
        var service2 = scope2.ServiceProvider
            .GetRequiredService<InventarioCompraCafeService>();

        var request = new AjusteInventarioCompraCafeRequest
        {
            TipoMovimiento = TipoMovimientoInventarioCompraCafe.AjusteNegativo,
            PesoKg = 250m,
            Observacion = "Ajuste concurrente.",
        };

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var task1 = RunAsync(() => service1.RegistrarAjusteAsync(
            compraId, request, null, CancellationToken.None), start);
        var task2 = RunAsync(() => service2.RegistrarAjusteAsync(
            compraId, request, null, CancellationToken.None), start);

        start.SetResult();
        var results = await Task.WhenAll(task1, task2);

        Assert.Equal(1, results.Count(r => r.IsSuccess));

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var inventario = await db.InventariosCompraCafe
            .AsNoTracking()
            .SingleAsync(x => x.CompraCafeId == compraId);

        Assert.Equal(0m, inventario.PesoDisponibleKg);
        Assert.True(inventario.PesoDisponibleKg >= 0m);
        Assert.Equal(
            1,
            await db.MovimientosInventarioCompraCafe
                .AsNoTracking()
                .CountAsync(x =>
                    x.CompraCafeId == compraId &&
                    x.TipoMovimiento ==
                    TipoMovimientoInventarioCompraCafe.AjusteNegativo));
    }

    private async Task<int> SeedCompraAsync(bool requiereSecado)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var suffix = Guid.NewGuid().ToString("N")[..8];

        var caficultor = new Caficultor
        {
            TipoIdentificacion = "CC",
            NumeroIdentificacion = $"C-{suffix}",
            Nombre = $"Caficultor {suffix}",
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = DateTime.UtcNow,
        };

        var variedad = new VariedadCafe
        {
            Codigo = $"V-{suffix}",
            Nombre = $"Variedad {suffix}",
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = DateTime.UtcNow,
        };

        var tipo = new TipoCompraCafe
        {
            Codigo = $"T-{suffix}",
            Nombre = $"Tipo {suffix}",
            RequiereSecado = requiereSecado,
            PorcentajePrecioCarga = 100m,
            ValorAdicionalPorKg = 0m,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = DateTime.UtcNow,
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
                FechaCompra = DateTime.UtcNow.Date,
                TipoCompraCafeId = tipo.TipoCompraCafeId,
                VariedadCafeId = variedad.VariedadCafeId,
                PesoInicialKg = 250m,
                PrecioCarga = 1000m,
                IncentivoIds = [],
            },
            usuarioId: null,
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        return result.Value!.CompraCafeId;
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
