using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Inventario;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Concurrencia real sobre SQL Server: dos altas de lote que intentan consumir
/// la misma compra solo pueden confirmar una; la otra no deja saldo negativo ni
/// consume dos veces.
/// </summary>
[Collection("SqlIntegration")]
public sealed class LoteCafeConcurrenciaSqlTests
{
    private readonly ProyectoCafeSqlIntegrationFactory _factory;

    public LoteCafeConcurrenciaSqlTests(ProyectoCafeSqlIntegrationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task DosAltasSimultaneas_SoloUnaConsumeLaCompra()
    {
        var compra = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var codigo1 = $"LOTE-CONCURRENTE-1-{suffix}";
        var codigo2 = $"LOTE-CONCURRENTE-2-{suffix}";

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

        using var scope1 = _factory.Services.CreateScope();
        using var scope2 = _factory.Services.CreateScope();
        var service1 = scope1.ServiceProvider.GetRequiredService<LoteCafeService>();
        var service2 = scope2.ServiceProvider.GetRequiredService<LoteCafeService>();

        var request1 = CreateRequest(
            codigo1,
            compra.TipoTuesteCafeId,
            compra.CompraCafeId,
            80m,
            presentacionCafeId,
            tipoCafeId);
        var request2 = CreateRequest(
            codigo2,
            compra.TipoTuesteCafeId,
            compra.CompraCafeId,
            80m,
            presentacionCafeId,
            tipoCafeId);

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var task1 = RunAsync(
            () => service1.CreateLoteAsync(request1, CancellationToken.None),
            start);
        var task2 = RunAsync(
            () => service2.CreateLoteAsync(request2, CancellationToken.None),
            start);

        start.SetResult();
        var results = await Task.WhenAll(task1, task2);

        Assert.Equal(1, results.Count(x => x.IsSuccess));

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var inventario = await db.InventariosCompraCafe
            .AsNoTracking()
            .SingleAsync(x => x.CompraCafeId == compra.CompraCafeId);

        Assert.Equal(20m, inventario.PesoDisponibleKg);
        Assert.Equal(80m, inventario.PesoConsumidoKg);
        Assert.True(inventario.PesoDisponibleKg >= 0m);
        Assert.Equal(
            1,
            await db.MovimientosInventarioCompraCafe
                .AsNoTracking()
                .CountAsync(x =>
                    x.CompraCafeId == compra.CompraCafeId &&
                    x.TipoMovimiento ==
                    TipoMovimientoInventarioCompraCafe.ConsumoLote));
        Assert.Equal(
            1,
            await db.LotesCafeTerminado
                .AsNoTracking()
                .CountAsync(x =>
                    x.CodigoLote == codigo1 ||
                    x.CodigoLote == codigo2));
    }

    private static CreateLoteCafeRequest CreateRequest(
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
            Observacion = "Concurrencia de consumo.",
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

    private static Task<OperationResult<int>> RunAsync(
        Func<Task<OperationResult<int>>> operation,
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
                return OperationResult<int>.Conflict();
            }
        });
    }
}
