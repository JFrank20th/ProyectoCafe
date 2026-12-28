using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Inventario;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Concurrencia real sobre SQL Server entre la eliminación de un lote y una
/// venta del mismo lote. Solo una operación puede confirmar y el inventario debe
/// quedar consistente.
/// </summary>
[Collection("SqlIntegration")]
public sealed class LoteCafeEliminacionConcurrenciaSqlTests
{
    private readonly ProyectoCafeSqlIntegrationFactory _factory;

    public LoteCafeEliminacionConcurrenciaSqlTests(
        ProyectoCafeSqlIntegrationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task EliminacionYVentaConcurrentes_NoDejanEstadoInconsistente()
    {
        var compra = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var codigoLote = $"LOTE-CONC-ELIM-{suffix}";

        int presentacionCafeId;
        int tipoCafeId;
        int precioVentaId;
        int loteCafeId;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var now = DateTime.UtcNow;

            var presentacion = new PresentacionCafe
            {
                Codigo = $"C-ELIM-{suffix}",
                Nombre = $"Presentación concurrencia {suffix}",
                PesoUnitarioGramos = 250,
                Estado = EstadoCatalogoCafe.Activo,
                CreadoEn = now,
            };
            var tipoCafe = new TipoCafe
            {
                Codigo = $"T-ELIM-{suffix}",
                Nombre = $"Café concurrencia {suffix}",
                Estado = EstadoCatalogoCafe.Activo,
                CreadoEn = now,
            };
            db.PresentacionesCafe.Add(presentacion);
            db.TiposCafe.Add(tipoCafe);
            await db.SaveChangesAsync();

            presentacionCafeId = presentacion.PresentacionCafeId;
            tipoCafeId = tipoCafe.TipoCafeId;

            var precio = new PrecioVenta
            {
                Nombre = $"Tarifa concurrencia {suffix}",
                PresentacionCafeId = presentacionCafeId,
                Precio = 25_000m,
                Estado = EstadoCatalogoCafe.Activo,
                CreadoEn = now,
            };
            db.PreciosVenta.Add(precio);
            await db.SaveChangesAsync();
            precioVentaId = precio.PrecioVentaId;

            var service = scope.ServiceProvider.GetRequiredService<LoteCafeService>();
            var created = await service.CreateLoteAsync(
                new CreateLoteCafeRequest
                {
                    CodigoLote = codigoLote,
                    FechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
                    Observacion = "Concurrencia de eliminación y venta.",
                    TipoTuesteCafeId = compra.TipoTuesteCafeId,
                    Consumos =
                    [
                        new ConsumoLoteCafeRequest
                        {
                            CompraCafeId = compra.CompraCafeId,
                            PesoKg = 10m,
                        },
                    ],
                    Ingresos =
                    [
                        new IngresoLoteCafeRequest
                        {
                            PresentacionCafeId = presentacionCafeId,
                            TipoCafeId = tipoCafeId,
                            CantidadPaquetes = 10,
                        },
                    ],
                },
                CancellationToken.None);

            Assert.True(created.IsSuccess);
            loteCafeId = created.Value;
        }

        using var deleteScope = _factory.Services.CreateScope();
        using var saleScope = _factory.Services.CreateScope();
        var loteService = deleteScope.ServiceProvider.GetRequiredService<LoteCafeService>();
        var ventaService = saleScope.ServiceProvider.GetRequiredService<VentaService>();

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var deleteTask = RunAsync(
            () => loteService.DeleteLoteAsync(loteCafeId, null, CancellationToken.None),
            start);
        var saleTask = RunAsync(
            () => ventaService.CreateVentaAsync(
                new CreateVentaRequest
                {
                    Detalles =
                    [
                        new CreateVentaDetalleRequest
                        {
                            LoteCafeId = loteCafeId,
                            PresentacionCafeId = presentacionCafeId,
                            TipoCafeId = tipoCafeId,
                            PrecioVentaId = precioVentaId,
                            CantidadPaquetes = 1,
                        },
                    ],
                },
                usuarioId: null,
                CancellationToken.None),
            start);

        start.SetResult();
        var deleteResult = await deleteTask;
        var saleResult = await saleTask;

        Assert.False(
            deleteResult.IsSuccess && saleResult.IsSuccess,
            $"Ambas operaciones confirmaron. Delete={deleteResult.Status}, Venta={saleResult.Status}.");
        Assert.True(deleteResult.IsSuccess || saleResult.IsSuccess);

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var lote = await verifyDb.LotesCafeTerminado
            .AsNoTracking()
            .SingleAsync(x => x.LoteCafeId == loteCafeId);
        var inventario = await verifyDb.InventariosCompraCafe
            .AsNoTracking()
            .SingleAsync(x => x.CompraCafeId == compra.CompraCafeId);

        var movimientosVenta = await verifyDb.MovimientosLoteCafe
            .AsNoTracking()
            .CountAsync(x =>
                x.LoteCafeExistencia!.LoteCafeId == loteCafeId &&
                x.OrigenMovimiento == OrigenMovimientoLoteCafe.Venta);
        var reversas = await verifyDb.MovimientosInventarioCompraCafe
            .AsNoTracking()
            .CountAsync(x =>
                x.LoteCafeId == loteCafeId &&
                x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ReversaConsumo);

        if (deleteResult.IsSuccess)
        {
            Assert.Equal(EstadoLoteCafe.Eliminado, lote.Estado);
            Assert.Equal(100m, inventario.PesoDisponibleKg);
            Assert.Equal(0m, inventario.PesoConsumidoKg);
            Assert.Equal(0, movimientosVenta);
            Assert.Equal(1, reversas);
        }
        else
        {
            Assert.NotEqual(EstadoLoteCafe.Eliminado, lote.Estado);
            Assert.Equal(90m, inventario.PesoDisponibleKg);
            Assert.Equal(10m, inventario.PesoConsumidoKg);
            Assert.Equal(1, movimientosVenta);
            Assert.Equal(0, reversas);
        }
    }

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
