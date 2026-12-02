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
    : IClassFixture<ProyectoCafeSqlIntegrationFactory>
{
    private readonly ProyectoCafeSqlIntegrationFactory _factory;

    public CostoLoteConcurrenciaSqlTests(ProyectoCafeSqlIntegrationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task DosSolicitudesDelMismoEstimado_SoloUnaSeConfirma()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var compra = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);

        int presentacionCafeId;
        int tipoCafeId;
        int conceptoCostoId;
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
            var concepto = new ConceptoCosto
            {
                Codigo = $"CONCURRENTE_{suffix}",
                Nombre = $"Concepto concurrente {suffix}",
                Etapa = EtapaCosto.Produccion,
                Categoria = CategoriaCosto.Servicio,
                BaseCalculo = BaseCalculoConcepto.Manual,
                MetodoDistribucion = MetodoDistribucionCosto.PorKgNeto,
                GeneraEstimadoAutomatico = false,
                Estado = EstadoCatalogoCafe.Activo,
                CreadoEn = DateTime.UtcNow,
            };

            db.PresentacionesCafe.Add(presentacion);
            db.TiposCafe.Add(tipo);
            db.ConceptosCosto.Add(concepto);
            await db.SaveChangesAsync();

            presentacionCafeId = presentacion.PresentacionCafeId;
            tipoCafeId = tipo.TipoCafeId;
            conceptoCostoId = concepto.ConceptoCostoId;
        }

        int loteId;
        using (var loteScope = _factory.Services.CreateScope())
        {
            var service = loteScope.ServiceProvider.GetRequiredService<LoteCafeService>();
            var created = await service.CreateLoteAsync(
                new CreateLoteCafeRequest
                {
                    CodigoLote = $"LOTE-CONCURRENTE-{suffix}",
                    FechaProduccion = DateTime.UtcNow.AddDays(-1),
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
                EstimateRequest(conceptoCostoId),
                usuarioId: null,
                CancellationToken.None),
            start);
        var task2 = RunAsync(
            () => service2.RegistrarCostoAsync(
                loteId,
                EstimateRequest(conceptoCostoId),
                usuarioId: null,
                CancellationToken.None),
            start);

        start.SetResult();
        var results = await Task.WhenAll(task1, task2);

        Assert.Equal(1, results.Count(x => x.Status == OperationStatus.Success));
        Assert.Equal(1, results.Count(x => x.Status == OperationStatus.Conflict));

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var rows = await verifyDb.CostosLote
            .AsNoTracking()
            .Where(x => x.LoteCafeId == loteId &&
                        x.ConceptoCostoId == conceptoCostoId)
            .ToListAsync();

        Assert.Single(rows);
    }

    private static RegistrarCostoLoteRequest EstimateRequest(int conceptoCostoId) =>
        new()
        {
            ConceptoCostoId = conceptoCostoId,
            TipoCosteo = TipoCosteo.Estimado,
            Monto = 100m,
            FechaCosto = DateTime.UtcNow.Date,
        };

    private static async Task<T> RunAsync<T>(
        Func<Task<T>> operation,
        TaskCompletionSource start)
    {
        await start.Task;
        return await operation();
    }
}
