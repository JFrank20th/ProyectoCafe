using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Application.DTOs.Inventario;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Concurrencia real sobre SQL Server: dos solicitudes que intentan crear el
/// mismo estimado por lote/concepto/SKU solo pueden confirmar una; la otra
/// choca con el índice único filtrado.
/// </summary>
[Collection("SqlIntegration")]
public sealed class CostoLoteConcurrenciaSqlTests
{
    private readonly ProyectoCafeSqlIntegrationFactory _factory;

    public CostoLoteConcurrenciaSqlTests(ProyectoCafeSqlIntegrationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task DosGastosConcurrentesConMismoConcepto_SeRegistranAmbos()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var compra = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);

        int presentacionCafeId;
        int tipoCafeId;
        using (var catalogScope = _factory.Services.CreateScope())
        {
            var db = catalogScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var presentacion = new PresentacionCafe
            {
                Codigo = $"P-{suffix}",
                Nombre = $"Presentación {suffix}",
                PesoUnitarioGramos = 250,
                Estado = EstadoCatalogoCafe.Activo,
                CreadoEn = DateTime.UtcNow,
            };
            var tipo = new TipoCafe
            {
                Codigo = $"T-{suffix}",
                Nombre = $"Tipo {suffix}",
                Estado = EstadoCatalogoCafe.Activo,
                CreadoEn = DateTime.UtcNow,
            };
            db.PresentacionesCafe.Add(presentacion);
            db.TiposCafe.Add(tipo);
            await db.SaveChangesAsync();

            presentacionCafeId = presentacion.PresentacionCafeId;
            tipoCafeId = tipo.TipoCafeId;
        }

        int loteId;
        using (var loteScope = _factory.Services.CreateScope())
        {
            var service = loteScope.ServiceProvider.GetRequiredService<LoteCafeService>();
            var created = await service.CreateLoteAsync(
                new CreateLoteCafeRequest
                {
                    CodigoLote = $"LOTE-CONCURRENTE-{suffix}",
                    FechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
                    Observacion = "Lote de prueba de concurrencia de costos.",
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
            loteId = created.Value;
        }

        using var scope1 = _factory.Services.CreateScope();
        using var scope2 = _factory.Services.CreateScope();
        var service1 = scope1.ServiceProvider.GetRequiredService<CostoLoteService>();
        var service2 = scope2.ServiceProvider.GetRequiredService<CostoLoteService>();

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var task1 = RunAsync(
            () => service1.RegistrarCostoAsync(
                loteId,
                GastoRequest("Maquila", 200_000m),
                usuarioId: null,
                CancellationToken.None),
            start);
        var task2 = RunAsync(
            () => service2.RegistrarCostoAsync(
                loteId,
                GastoRequest("Maquila", 200_000m),
                usuarioId: null,
                CancellationToken.None),
            start);

        start.SetResult();
        var results = await Task.WhenAll(task1, task2);

        Assert.All(results, x => Assert.Equal(OperationStatus.Success, x.Status));

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var rows = await verifyDb.CostosLote
            .AsNoTracking()
            .Where(x => x.LoteCafeId == loteId &&
                        x.ClaseCostoLote == ClaseCostoLote.GastoAdicional &&
                        x.ConceptoNombreAplicado == "Maquila")
            .ToListAsync();

        Assert.Equal(2, rows.Count);
        Assert.All(rows, row =>
        {
            Assert.Null(row.ConceptoCostoId);
            Assert.Equal(200_000m, row.Monto);
        });
    }

    [Fact]
    public async Task DosSincronizacionesConcurrentesDeMateriaPrima_NoDuplicanFilaNiDetalles()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var compra = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);

        int presentacionCafeId;
        int tipoCafeId;
        using (var catalogScope = _factory.Services.CreateScope())
        {
            var db = catalogScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var presentacion = new PresentacionCafe
            {
                Codigo = $"P-{suffix}",
                Nombre = $"Presentación {suffix}",
                PesoUnitarioGramos = 250,
                Estado = EstadoCatalogoCafe.Activo,
                CreadoEn = DateTime.UtcNow,
            };
            var tipo = new TipoCafe
            {
                Codigo = $"T-{suffix}",
                Nombre = $"Tipo {suffix}",
                Estado = EstadoCatalogoCafe.Activo,
                CreadoEn = DateTime.UtcNow,
            };
            db.PresentacionesCafe.Add(presentacion);
            db.TiposCafe.Add(tipo);
            await db.SaveChangesAsync();
            presentacionCafeId = presentacion.PresentacionCafeId;
            tipoCafeId = tipo.TipoCafeId;
        }

        using (var parametrosScope = _factory.Services.CreateScope())
        {
            var db = parametrosScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var parametros = await db.ParametrosCosteo.SingleOrDefaultAsync();
            if (parametros is not null)
            {
                parametros.FechaInicioCosteo = new DateOnly(2020, 1, 1);
                await db.SaveChangesAsync();
            }
        }

        int loteId;
        using (var loteScope = _factory.Services.CreateScope())
        {
            var service = loteScope.ServiceProvider.GetRequiredService<LoteCafeService>();
            var created = await service.CreateLoteAsync(
                new CreateLoteCafeRequest
                {
                    CodigoLote = $"LOTE-CONC-MP-{suffix}",
                    FechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
                    Observacion = "Lote de prueba de concurrencia de materia prima.",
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
            loteId = created.Value;
        }

        // Se retira la materia prima generada en el alta para simular dos
        // solicitudes que intentan sincronizarla por primera vez a la vez.
        using (var clearScope = _factory.Services.CreateScope())
        {
            var db = clearScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var materia = await db.CostosLote
                .Include(x => x.DetallesMateriaPrima)
                .SingleAsync(x =>
                    x.LoteCafeId == loteId &&
                    x.ClaseCostoLote == ClaseCostoLote.MateriaPrima);
            db.CostosLoteMateriaPrimaDetalle.RemoveRange(materia.DetallesMateriaPrima);
            db.CostosLote.Remove(materia);
            await db.SaveChangesAsync();
        }

        using var scope1 = _factory.Services.CreateScope();
        using var scope2 = _factory.Services.CreateScope();
        var service1 = scope1.ServiceProvider.GetRequiredService<CostoLoteService>();
        var service2 = scope2.ServiceProvider.GetRequiredService<CostoLoteService>();

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var task1 = RunAsync(
            () => service1.SincronizarMateriaPrimaAsync(loteId, CancellationToken.None),
            start);
        var task2 = RunAsync(
            () => service2.SincronizarMateriaPrimaAsync(loteId, CancellationToken.None),
            start);

        start.SetResult();
        var resultados = await Task.WhenAll(task1, task2);

        Assert.Equal(1, resultados.Sum());

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var rows = await verifyDb.CostosLote
            .AsNoTracking()
            .Where(x => x.LoteCafeId == loteId &&
                        x.ClaseCostoLote == ClaseCostoLote.MateriaPrima &&
                        x.EstadoCosto == EstadoCosto.Activo)
            .ToListAsync();
        var row = Assert.Single(rows);
        var detalles = await verifyDb.CostosLoteMateriaPrimaDetalle
            .AsNoTracking()
            .Where(x => x.CostoLoteId == row.CostoLoteId)
            .ToListAsync();
        var detalle = Assert.Single(detalles);
        Assert.Equal(row.Monto, detalle.Monto);
        Assert.Equal(row.BaseCantidad, detalle.PesoConsumidoKg);
    }

    private static RegistrarCostoLoteRequest GastoRequest(
        string concepto,
        decimal monto) =>
        new()
        {
            Concepto = concepto,
            Monto = monto,
        };

    private static async Task<T> RunAsync<T>(
        Func<Task<T>> operation,
        TaskCompletionSource start)
    {
        await start.Task;
        return await operation();
    }
}
