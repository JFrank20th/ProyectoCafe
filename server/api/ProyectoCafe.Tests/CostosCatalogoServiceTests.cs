using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Infrastructure.Repositories;

namespace ProyectoCafe.Tests;

public sealed class CostosCatalogoServiceTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task CreateConcepto_PersisteYNormalizaElCodigo()
    {
        await using var db = CreateDbContext();
        var service = CreateService(db);

        var result = await service.CreateConceptoAsync(
            new UpsertConceptoCostoRequest
            {
                Codigo = " maquila_trilla ",
                Nombre = "Trilla",
                Etapa = EtapaCosto.Produccion,
                Categoria = CategoriaCosto.Maquila,
                BaseCalculo = BaseCalculoConcepto.PorKgMateriaPrima,
                MetodoDistribucion = MetodoDistribucionCosto.PorKgNeto,
                RequierePresentacion = false,
                GeneraEstimadoAutomatico = true,
                Orden = 2,
            },
            CancellationToken.None,
            usuarioId: 7);

        Assert.Equal(OperationStatus.Success, result.Status);

        var concepto = await db.ConceptosCosto.SingleAsync();
        Assert.Equal("MAQUILA_TRILLA", concepto.Codigo);
        Assert.Equal(7, concepto.CreadoPorUsuarioId);
        Assert.False(concepto.EsSistema);
        Assert.Equal(EstadoCatalogoCafe.Activo, concepto.Estado);
    }

    [Fact]
    public async Task CreateConcepto_CodigoDuplicado_DevuelveValidacion()
    {
        await using var db = CreateDbContext();
        var service = CreateService(db);

        await service.CreateConceptoAsync(
            ConceptoRequest("MAQUILA_TRILLA", "Trilla"),
            CancellationToken.None);

        var duplicate = await service.CreateConceptoAsync(
            ConceptoRequest("maquila_trilla", "Otra trilla"),
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, duplicate.Status);
        Assert.Contains(nameof(UpsertConceptoCostoRequest.Codigo), duplicate.Errors.Keys);
    }

    [Fact]
    public async Task CreateConcepto_PorcentajeVentaSoloEnComercializacion()
    {
        await using var db = CreateDbContext();
        var service = CreateService(db);

        var produccion = await service.CreateConceptoAsync(
            new UpsertConceptoCostoRequest
            {
                Codigo = "PUBLICIDAD",
                Nombre = "Publicidad",
                Etapa = EtapaCosto.Produccion,
                BaseCalculo = BaseCalculoConcepto.PorcentajeVenta,
                Categoria = CategoriaCosto.Otro,
                MetodoDistribucion = MetodoDistribucionCosto.PorKgNeto,
            },
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, produccion.Status);
        Assert.Contains(
            nameof(UpsertConceptoCostoRequest.BaseCalculo),
            produccion.Errors.Keys);

        var comercial = await service.CreateConceptoAsync(
            new UpsertConceptoCostoRequest
            {
                Codigo = "PUBLICIDAD",
                Nombre = "Publicidad",
                Etapa = EtapaCosto.Comercializacion,
                BaseCalculo = BaseCalculoConcepto.PorcentajeVenta,
                Categoria = CategoriaCosto.Otro,
                MetodoDistribucion = MetodoDistribucionCosto.PorKgNeto,
            },
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, comercial.Status);
    }

    [Fact]
    public async Task UpdateConcepto_ParcialConservaLaEstructuraActual()
    {
        await using var db = CreateDbContext();
        var service = CreateService(db);
        var created = await service.CreateConceptoAsync(
            ConceptoRequest("EMPAQUE", "Bolsa", requierePresentacion: true),
            CancellationToken.None);

        var update = await service.UpdateConceptoAsync(
            created.Value,
            new UpsertConceptoCostoRequest { Nombre = "Bolsa actualizada" },
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, update.Status);

        var concepto = await db.ConceptosCosto.SingleAsync();
        Assert.Equal("Bolsa actualizada", concepto.Nombre);
        Assert.True(concepto.RequierePresentacion);
        Assert.Equal(BaseCalculoConcepto.Manual, concepto.BaseCalculo);
    }

    [Fact]
    public async Task Tarifa_SinPresentacionCuandoElConceptoLaExige_DevuelveValidacion()
    {
        await using var db = CreateDbContext();
        var service = CreateService(db);
        var conceptoId = (await service.CreateConceptoAsync(
            ConceptoRequest("EMPAQUE", "Bolsa", requierePresentacion: true),
            CancellationToken.None)).Value;

        var result = await service.CreateTarifaAsync(
            conceptoId,
            TarifaRequest(new DateTime(2026, 12, 1), valor: 100m),
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.Contains(
            nameof(UpsertTarifaConceptoRequest.PresentacionCafeId),
            result.Errors.Keys);
    }

    [Fact]
    public async Task Tarifa_ConPresentacionInactiva_DevuelveValidacion()
    {
        await using var db = CreateDbContext();
        var service = CreateService(db);
        var presentacion = await SeedPresentacionAsync(db, EstadoCatalogoCafe.Inactivo);
        var conceptoId = (await service.CreateConceptoAsync(
            ConceptoRequest("EMPAQUE", "Bolsa", requierePresentacion: true),
            CancellationToken.None)).Value;

        var result = await service.CreateTarifaAsync(
            conceptoId,
            TarifaRequest(new DateTime(2026, 12, 1), valor: 100m, presentacion.PresentacionCafeId),
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.Contains(
            nameof(UpsertTarifaConceptoRequest.PresentacionCafeId),
            result.Errors.Keys);
    }

    [Fact]
    public async Task Tarifa_ValidaPorcentajesYRangos()
    {
        await using var db = CreateDbContext();
        var service = CreateService(db);
        var conceptoId = (await service.CreateConceptoAsync(
            new UpsertConceptoCostoRequest
            {
                Codigo = "PASARELA_PAGO",
                Nombre = "Pasarela",
                Etapa = EtapaCosto.Comercializacion,
                Categoria = CategoriaCosto.Financiero,
                BaseCalculo = BaseCalculoConcepto.PorcentajeVenta,
                MetodoDistribucion = MetodoDistribucionCosto.PorKgNeto,
            },
            CancellationToken.None)).Value;

        var cero = await service.CreateTarifaAsync(
            conceptoId,
            TarifaRequest(new DateTime(2026, 12, 1), valor: 0m),
            CancellationToken.None);
        Assert.Equal(OperationStatus.ValidationFailed, cero.Status);
        Assert.Contains(nameof(UpsertTarifaConceptoRequest.Valor), cero.Errors.Keys);

        var excede = await service.CreateTarifaAsync(
            conceptoId,
            TarifaRequest(new DateTime(2026, 12, 1), valor: 101m),
            CancellationToken.None);
        Assert.Equal(OperationStatus.ValidationFailed, excede.Status);

        var desperdicio = await service.CreateTarifaAsync(
            conceptoId,
            TarifaRequest(new DateTime(2026, 12, 1), valor: 10m, desperdicio: 101m),
            CancellationToken.None);
        Assert.Equal(OperationStatus.ValidationFailed, desperdicio.Status);

        var valido = await service.CreateTarifaAsync(
            conceptoId,
            TarifaRequest(new DateTime(2026, 12, 1), valor: 10m),
            CancellationToken.None);
        Assert.Equal(OperationStatus.Success, valido.Status);
    }

    [Fact]
    public async Task Tarifa_NoPorcentualPermiteCero()
    {
        await using var db = CreateDbContext();
        var service = CreateService(db);
        var conceptoId = (await service.CreateConceptoAsync(
            ConceptoRequest("TRANSPORTE_TOSTADORA", "Transporte"),
            CancellationToken.None)).Value;

        var result = await service.CreateTarifaAsync(
            conceptoId,
            TarifaRequest(new DateTime(2026, 12, 1), valor: 0m),
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);
    }

    [Fact]
    public async Task Tarifa_VigenteHastaAnterior_DevuelveValidacion()
    {
        await using var db = CreateDbContext();
        var service = CreateService(db);
        var conceptoId = (await service.CreateConceptoAsync(
            ConceptoRequest("MAQUILA_TRILLA", "Trilla"),
            CancellationToken.None)).Value;

        var result = await service.CreateTarifaAsync(
            conceptoId,
            TarifaRequest(
                new DateTime(2026, 12, 10),
                valor: 100m,
                vigenteHasta: new DateTime(2026, 12, 1)),
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.Contains(
            nameof(UpsertTarifaConceptoRequest.VigenteHasta),
            result.Errors.Keys);
    }

    [Fact]
    public async Task Tarifa_PosteriorCierraLaAnteriorElDiaAnterior()
    {
        await using var db = CreateDbContext();
        var service = CreateService(db);
        var conceptoId = (await service.CreateConceptoAsync(
            ConceptoRequest("MAQUILA_TOSTION", "Tostión"),
            CancellationToken.None)).Value;

        var primera = await service.CreateTarifaAsync(
            conceptoId,
            TarifaRequest(new DateTime(2026, 1, 1), valor: 1000m),
            CancellationToken.None);
        Assert.Equal(OperationStatus.Success, primera.Status);

        var segunda = await service.CreateTarifaAsync(
            conceptoId,
            TarifaRequest(new DateTime(2026, 6, 1), valor: 1200m),
            CancellationToken.None);
        Assert.Equal(OperationStatus.Success, segunda.Status);

        var tarifas = await db.TarifasConcepto
            .OrderBy(t => t.VigenteDesde)
            .ToListAsync();

        Assert.Equal(2, tarifas.Count);
        Assert.Equal(new DateTime(2026, 5, 31), tarifas[0].VigenteHasta);
        Assert.Null(tarifas[1].VigenteHasta);
    }

    [Fact]
    public async Task Tarifa_ActivaSolapada_DevuelveValidacion()
    {
        await using var db = CreateDbContext();
        var service = CreateService(db);
        var conceptoId = (await service.CreateConceptoAsync(
            ConceptoRequest("MAQUILA_TOSTION", "Tostión"),
            CancellationToken.None)).Value;

        await service.CreateTarifaAsync(
            conceptoId,
            TarifaRequest(new DateTime(2026, 6, 1), valor: 1000m),
            CancellationToken.None);

        var solapadaMismaFecha = await service.CreateTarifaAsync(
            conceptoId,
            TarifaRequest(new DateTime(2026, 6, 1), valor: 1200m),
            CancellationToken.None);
        Assert.Equal(OperationStatus.ValidationFailed, solapadaMismaFecha.Status);
        Assert.Contains(
            nameof(UpsertTarifaConceptoRequest.VigenteDesde),
            solapadaMismaFecha.Errors.Keys);

        var solapadaAnterior = await service.CreateTarifaAsync(
            conceptoId,
            TarifaRequest(
                new DateTime(2026, 5, 1),
                valor: 900m,
                vigenteHasta: new DateTime(2026, 6, 15)),
            CancellationToken.None);
        Assert.Equal(OperationStatus.ValidationFailed, solapadaAnterior.Status);
    }

    [Fact]
    public async Task DeleteConcepto_ConTarifas_LoDesactiva()
    {
        await using var db = CreateDbContext();
        var service = CreateService(db);
        var conceptoId = (await service.CreateConceptoAsync(
            ConceptoRequest("MAQUILA_TRILLA", "Trilla"),
            CancellationToken.None)).Value;
        await service.CreateTarifaAsync(
            conceptoId,
            TarifaRequest(new DateTime(2026, 1, 1), valor: 1000m),
            CancellationToken.None);

        var delete = await service.DeleteConceptoAsync(conceptoId, CancellationToken.None);

        Assert.Equal(OperationStatus.Success, delete.Status);
        var concepto = await db.ConceptosCosto.SingleAsync();
        Assert.Equal(EstadoCatalogoCafe.Inactivo, concepto.Estado);
    }

    [Fact]
    public async Task DeleteConcepto_SinRelaciones_LoEliminaLogicamente()
    {
        await using var db = CreateDbContext();
        var service = CreateService(db);
        var conceptoId = (await service.CreateConceptoAsync(
            ConceptoRequest("DEVOLUCIONES", "Devoluciones"),
            CancellationToken.None)).Value;

        var delete = await service.DeleteConceptoAsync(conceptoId, CancellationToken.None);

        Assert.Equal(OperationStatus.Success, delete.Status);
        var concepto = await db.ConceptosCosto.SingleAsync();
        Assert.Equal(EstadoCatalogoCafe.Eliminado, concepto.Estado);
    }

    [Fact]
    public async Task ConceptoDeSistema_NoSePuedeEliminarNiCambiarSuEstructura()
    {
        await using var db = CreateDbContext();
        var service = CreateService(db);
        var plantilla = await service.CreatePlantillaAsync(CancellationToken.None);
        var materiaPrima = plantilla.Value!.Conceptos
            .Single(x => x.Codigo == "MATERIA_PRIMA");

        Assert.True(materiaPrima.EsSistema);
        Assert.False(materiaPrima.GeneraEstimadoAutomatico);

        var delete = await service.DeleteConceptoAsync(
            materiaPrima.ConceptoCostoId,
            CancellationToken.None);
        Assert.Equal(OperationStatus.ValidationFailed, delete.Status);

        var update = await service.UpdateConceptoAsync(
            materiaPrima.ConceptoCostoId,
            new UpsertConceptoCostoRequest
            {
                Codigo = "MATERIA_PRIMA_EDITADA",
                Nombre = "Materia prima",
                Etapa = EtapaCosto.Comercializacion,
            },
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, update.Status);
        Assert.Contains(nameof(UpsertConceptoCostoRequest.Codigo), update.Errors.Keys);
        Assert.Contains(nameof(UpsertConceptoCostoRequest.Etapa), update.Errors.Keys);
    }

    [Fact]
    public async Task Plantilla_EsIdempotenteYNoCreaTarifas()
    {
        await using var db = CreateDbContext();
        var service = CreateService(db);

        var first = await service.CreatePlantillaAsync(CancellationToken.None);
        var second = await service.CreatePlantillaAsync(CancellationToken.None);

        Assert.Equal(OperationStatus.Success, first.Status);
        Assert.Equal(OperationStatus.Success, second.Status);
        Assert.Equal(18, first.Value!.Creados);
        Assert.Equal(0, second.Value!.Creados);
        Assert.Equal(18, second.Value!.Existentes);
        Assert.Equal(18, await db.ConceptosCosto.CountAsync());
        Assert.Equal(0, await db.TarifasConcepto.CountAsync());
        Assert.Contains(
            await db.ConceptosCosto.Select(x => x.Codigo).ToListAsync(),
            x => x == "EMPAQUE");
        Assert.Contains(
            await db.ConceptosCosto.Select(x => x.Codigo).ToListAsync(),
            x => x == "PASARELA_PAGO");
    }

    [Fact]
    public async Task Parametros_SonFilaUnicaYValidanRangos()
    {
        await using var db = CreateDbContext();
        var service = CreateService(db);

        var defaults = await service.GetParametrosAsync(CancellationToken.None);
        Assert.Equal(1, defaults.ParametroCosteoId);
        Assert.Equal(30m, defaults.MargenObjetivoPorcentaje);
        Assert.Equal(7, defaults.DiasAlertaCostoPendiente);
        Assert.Equal(10m, defaults.UmbralVariacionPorcentaje);

        var margenInvalido = await service.UpdateParametrosAsync(
            new UpsertParametroCosteoRequest { MargenObjetivoPorcentaje = 101m },
            CancellationToken.None);
        Assert.Equal(OperationStatus.ValidationFailed, margenInvalido.Status);

        var diasInvalido = await service.UpdateParametrosAsync(
            new UpsertParametroCosteoRequest { DiasAlertaCostoPendiente = 0 },
            CancellationToken.None);
        Assert.Equal(OperationStatus.ValidationFailed, diasInvalido.Status);

        var umbralInvalido = await service.UpdateParametrosAsync(
            new UpsertParametroCosteoRequest { UmbralVariacionPorcentaje = -1m },
            CancellationToken.None);
        Assert.Equal(OperationStatus.ValidationFailed, umbralInvalido.Status);

        var update = await service.UpdateParametrosAsync(
            new UpsertParametroCosteoRequest
            {
                MargenObjetivoPorcentaje = 35.5m,
                DiasAlertaCostoPendiente = 15,
                UmbralVariacionPorcentaje = 12.25m,
                FechaInicioCosteo = new DateTime(2026, 12, 1),
            },
            CancellationToken.None,
            usuarioId: 9);

        Assert.Equal(OperationStatus.Success, update.Status);
        Assert.Equal(1, await db.ParametrosCosteo.CountAsync());

        var stored = await db.ParametrosCosteo.SingleAsync();
        Assert.Equal(35.5m, stored.MargenObjetivoPorcentaje);
        Assert.Equal(15, stored.DiasAlertaCostoPendiente);
        Assert.Equal(12.25m, stored.UmbralVariacionPorcentaje);
        Assert.Equal(new DateTime(2026, 12, 1), stored.FechaInicioCosteo);
        Assert.Equal(9, stored.ActualizadoPorUsuarioId);

        var second = await service.UpdateParametrosAsync(
            new UpsertParametroCosteoRequest { MargenObjetivoPorcentaje = 40m },
            CancellationToken.None);
        Assert.Equal(OperationStatus.Success, second.Status);
        Assert.Equal(1, await db.ParametrosCosteo.CountAsync());
        Assert.Equal(40m, (await db.ParametrosCosteo.SingleAsync()).MargenObjetivoPorcentaje);
    }

    private static ProyectoCafeDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseInMemoryDatabase($"costos-service-tests-{Guid.NewGuid():N}")
            .Options;

        return new ProyectoCafeDbContext(options);
    }

    private static ConceptoCostoService CreateService(ProyectoCafeDbContext db) =>
        new(
            new CatalogoCostoRepository(db),
            new UnitOfWork(db),
            new FixedTimeProvider(Now));

    private static UpsertConceptoCostoRequest ConceptoRequest(
        string codigo,
        string nombre,
        bool requierePresentacion = false) =>
        new()
        {
            Codigo = codigo,
            Nombre = nombre,
            Etapa = EtapaCosto.Produccion,
            Categoria = CategoriaCosto.Otro,
            BaseCalculo = BaseCalculoConcepto.Manual,
            MetodoDistribucion = MetodoDistribucionCosto.PorKgNeto,
            RequierePresentacion = requierePresentacion,
            GeneraEstimadoAutomatico = false,
        };

    private static UpsertTarifaConceptoRequest TarifaRequest(
        DateTime vigenteDesde,
        decimal valor,
        int? presentacionCafeId = null,
        decimal desperdicio = 0m,
        DateTime? vigenteHasta = null) =>
        new()
        {
            PresentacionCafeId = presentacionCafeId,
            Valor = valor,
            PorcentajeDesperdicio = desperdicio,
            VigenteDesde = vigenteDesde,
            VigenteHasta = vigenteHasta,
        };

    private static async Task<PresentacionCafe> SeedPresentacionAsync(
        ProyectoCafeDbContext db,
        EstadoCatalogoCafe estado)
    {
        var presentacion = new PresentacionCafe
        {
            Codigo = "250G",
            Nombre = "250 g",
            PesoUnitarioGramos = 250,
            Estado = estado,
            CreadoEn = Now.UtcDateTime,
        };

        db.PresentacionesCafe.Add(presentacion);
        await db.SaveChangesAsync();
        return presentacion;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
