using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class CostosLoteEndpointTests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    public CostosLoteEndpointTests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }
    private static readonly string[] ConceptosSugeridosEsperados =
    [
        "Trilla",
        "Tostión",
        "Transporte",
        "Bolsas",
        "Cajas",
        "Etiquetas",
        "Selección",
        "Maquila",
        "Mano de obra",
        "Energía / gas",
        "Mantenimiento",
        "Depreciación",
        "Catación / calidad",
        "Administrativos",
        "Otros gastos",
    ];

    private static readonly (string Modulo, string Accion)[] AllCostosLotePermissions =
    [
        (Permissions.Modulos.CostosLotes, Permissions.Actions.Ver),
        (Permissions.Modulos.CostosLotes, Permissions.Actions.Crear),
        (Permissions.Modulos.CostosLotes, Permissions.Actions.Editar),
        (Permissions.Modulos.CostosLotes, Permissions.Actions.Eliminar),
    ];

    [Fact]
    public async Task CostosLote_CrudYContrato()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(
            factory,
            "costos-lote-crud@test.local",
            AllCostosLotePermissions);
        var escenario = await SeedEscenarioAsync(factory);
        var loteId = escenario.Lote.Lote.LoteCafeId;

        var listado = await GetCostosAsync(client, loteId);
        Assert.Equal(loteId, listado.LoteCafeId);
        Assert.Equal("LOTE-ENDPOINT", listado.CodigoLote);
        Assert.False(listado.LoteTieneVentas);
        Assert.Equal(2, listado.Costos.Count);
        Assert.Contains(
            listado.Costos,
            x => x.OrigenCosto == OrigenCosto.MateriaPrimaAutomatica);
        Assert.DoesNotContain(listado.Costos, x => x.TipoCosteo == TipoCosteo.Estimado);

        var create = await client.PostAsJsonAsync(
            $"/api/v1/costos/lotes/{loteId}/costos",
            new
            {
                concepto = "  Maquila  ",
                monto = 200_000m,
            });

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.NotNull(create.Headers.Location);
        var created = await create.Content.ReadFromJsonAsync<CostoLoteDto>();
        Assert.NotNull(created);
        Assert.Equal(ClaseCostoLote.GastoAdicional, created!.ClaseCostoLote);
        Assert.Equal(TipoCosteo.Real, created.TipoCosteo);
        Assert.Equal(OrigenCosto.Manual, created.OrigenCosto);
        Assert.Null(created.ConceptoCostoId);
        Assert.Null(created.PresentacionCafeId);
        Assert.Null(created.TipoCafeId);
        Assert.Equal("Maquila", created.Concepto);
        Assert.Equal("Maquila", created.ConceptoNombreAplicado);
        Assert.Equal(string.Empty, created.ConceptoCodigoAplicado);
        Assert.Equal(EtapaCosto.Produccion, created.EtapaAplicada);
        Assert.Equal(CategoriaCosto.Otro, created.CategoriaAplicada);
        Assert.Null(created.BaseCantidad);
        Assert.Null(created.TarifaAplicada);
        Assert.Equal(0m, created.PorcentajeDesperdicioAplicado);
        Assert.Equal(200_000m, created.Monto);
        Assert.Equal(ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow), created.FechaCosto);
        Assert.Equal(EstadoCosto.Activo, created.EstadoCosto);
        Assert.Equal(1, created.UsuarioId);

        var repetido = await client.PostAsJsonAsync(
            $"/api/v1/costos/lotes/{loteId}/costos",
            new { concepto = "Maquila", monto = 100m });
        Assert.Equal(HttpStatusCode.Created, repetido.StatusCode);

        var nuevo = await client.PostAsJsonAsync(
            $"/api/v1/costos/lotes/{loteId}/costos",
            new { concepto = "Concepto nuevo sin catálogo", monto = 50.25m });
        Assert.Equal(HttpStatusCode.Created, nuevo.StatusCode);

        var update = await client.PutAsJsonAsync(
            $"/api/v1/costos/lotes/{loteId}/costos/{created.CostoLoteId}",
            new
            {
                concepto = "Maquila actualizada",
                monto = 1_250.50m,
            });

        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var despues = await GetCostosAsync(client, loteId);
        var updated = Assert.Single(
            despues.Costos,
            x => x.CostoLoteId == created.CostoLoteId);
        Assert.Equal("Maquila actualizada", updated.Concepto);
        Assert.Equal("Maquila actualizada", updated.ConceptoNombreAplicado);
        Assert.Equal(1_250.50m, updated.Monto);
        Assert.Equal(4, despues.Costos.Count(c =>
            c.ClaseCostoLote == ClaseCostoLote.GastoAdicional));

        var ajusteRetirado = await client.PostAsJsonAsync(
            $"/api/v1/costos/lotes/{loteId}/ajustes",
            new
            {
                costoRelacionadoId = created.CostoLoteId,
                monto = -100m,
                motivo = "Descuento del proveedor",
                fechaCosto = "2026-11-16",
            });
        Assert.Equal(HttpStatusCode.NotFound, ajusteRetirado.StatusCode);

        var delete = await client.DeleteAsync(
            $"/api/v1/costos/lotes/{loteId}/costos/{created.CostoLoteId}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var final = await GetCostosAsync(client, loteId);
        var anulado = Assert.Single(
            final.Costos,
            x => x.CostoLoteId == created.CostoLoteId);
        Assert.Equal(EstadoCosto.Anulado, anulado.EstadoCosto);
    }

    [Fact]
    public async Task ConceptosSugeridos_ListaEstaticaSoloLectura()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(
            factory,
            "costos-sugeridos@test.local",
            [(Permissions.Modulos.CostosLotes, Permissions.Actions.Ver)]);

        var response = await client.GetAsync("/api/v1/costos/conceptos-sugeridos");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var conceptos = await response.Content.ReadFromJsonAsync<string[]>();
        Assert.NotNull(conceptos);
        Assert.Equal(ConceptosSugeridosEsperados, conceptos);

        var post = await client.PostAsJsonAsync(
            "/api/v1/costos/conceptos-sugeridos",
            new { concepto = "Nuevo" });
        Assert.Equal(HttpStatusCode.MethodNotAllowed, post.StatusCode);

        var put = await client.PutAsJsonAsync(
            "/api/v1/costos/conceptos-sugeridos",
            new { concepto = "Nuevo" });
        Assert.Equal(HttpStatusCode.MethodNotAllowed, put.StatusCode);

        var delete = await client.DeleteAsync(
            "/api/v1/costos/conceptos-sugeridos");
        Assert.Equal(HttpStatusCode.MethodNotAllowed, delete.StatusCode);
    }

    [Fact]
    public async Task Endpoints_RequierenPermisoCostosLotes()
    {
        var factory = Factory;
        var escenario = await SeedEscenarioAsync(factory);
        var loteId = escenario.Lote.Lote.LoteCafeId;

        await factory.SeedUserWithPermissionsAsync(
            "costos-lote-ver@test.local",
            (Permissions.Modulos.CostosLotes, Permissions.Actions.Ver));
        using var ver = await factory.CreateAuthenticatedClientAsync("costos-lote-ver@test.local");

        Assert.Equal(
            HttpStatusCode.OK,
            (await ver.GetAsync($"/api/v1/costos/lotes/{loteId}/costos")).StatusCode);
        Assert.Equal(
            HttpStatusCode.OK,
            (await ver.GetAsync("/api/v1/costos/conceptos-sugeridos")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await ver.PostAsJsonAsync(
                $"/api/v1/costos/lotes/{loteId}/costos",
                new { concepto = "Maquila", monto = 10m })).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await ver.PutAsJsonAsync(
                $"/api/v1/costos/lotes/{loteId}/costos/{escenario.CostoManualId}",
                new { concepto = "Maquila", monto = 10m })).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await ver.DeleteAsync(
                $"/api/v1/costos/lotes/{loteId}/costos/{escenario.CostoManualId}")).StatusCode);

        await factory.SeedUserWithPermissionsAsync(
            "costos-lote-crear@test.local",
            (Permissions.Modulos.CostosLotes, Permissions.Actions.Crear));
        using var crear = await factory.CreateAuthenticatedClientAsync("costos-lote-crear@test.local");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await crear.GetAsync($"/api/v1/costos/lotes/{loteId}/costos")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await crear.GetAsync("/api/v1/costos/conceptos-sugeridos")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Created,
            (await crear.PostAsJsonAsync(
                $"/api/v1/costos/lotes/{loteId}/costos",
                new { concepto = "Maquila", monto = 10m })).StatusCode);

        await factory.SeedUserWithPermissionsAsync(
            "costos-lote-editar@test.local",
            (Permissions.Modulos.CostosLotes, Permissions.Actions.Editar));
        using var editar = await factory.CreateAuthenticatedClientAsync("costos-lote-editar@test.local");

        Assert.Equal(
            HttpStatusCode.NoContent,
            (await editar.PutAsJsonAsync(
                $"/api/v1/costos/lotes/{loteId}/costos/{escenario.CostoManualId}",
                new { concepto = "Servicio editado", monto = 20m })).StatusCode);

        await factory.SeedUserWithPermissionsAsync(
            "costos-lote-eliminar@test.local",
            (Permissions.Modulos.CostosLotes, Permissions.Actions.Eliminar));
        using var eliminar = await factory.CreateAuthenticatedClientAsync("costos-lote-eliminar@test.local");

        Assert.Equal(
            HttpStatusCode.NoContent,
            (await eliminar.DeleteAsync(
                $"/api/v1/costos/lotes/{loteId}/costos/{escenario.CostoManualId}")).StatusCode);
    }

    [Fact]
    public async Task ValidacionesYNoEncontrados()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(
            factory,
            "costos-lote-validaciones@test.local",
            AllCostosLotePermissions);
        var escenario = await SeedEscenarioAsync(factory);
        var loteId = escenario.Lote.Lote.LoteCafeId;
        var loteFuturoId = await SeedLoteFuturoAsync(factory);

        var inexistente = await client.GetAsync("/api/v1/costos/lotes/999999/costos");
        Assert.Equal(HttpStatusCode.NotFound, inexistente.StatusCode);

        var loteInexistente = await client.PostAsJsonAsync(
            "/api/v1/costos/lotes/999999/costos",
            new { concepto = "Maquila", monto = 100m });
        Assert.Equal(HttpStatusCode.NotFound, loteInexistente.StatusCode);

        var sinConcepto = await client.PostAsJsonAsync(
            $"/api/v1/costos/lotes/{loteId}/costos",
            new { monto = 100m });
        await AssertValidationAsync(sinConcepto, "Concepto");

        var conceptoVacio = await client.PostAsJsonAsync(
            $"/api/v1/costos/lotes/{loteId}/costos",
            new { concepto = "   ", monto = 100m });
        await AssertValidationAsync(conceptoVacio, "Concepto");

        var conceptoLargo = await client.PostAsJsonAsync(
            $"/api/v1/costos/lotes/{loteId}/costos",
            new { concepto = new string('A', 151), monto = 100m });
        await AssertValidationAsync(conceptoLargo, "Concepto");

        var sinMonto = await client.PostAsJsonAsync(
            $"/api/v1/costos/lotes/{loteId}/costos",
            new { concepto = "Maquila" });
        await AssertValidationAsync(sinMonto, "Monto");

        var montoCero = await client.PostAsJsonAsync(
            $"/api/v1/costos/lotes/{loteId}/costos",
            new { concepto = "Maquila", monto = 0m });
        await AssertValidationAsync(montoCero, "Monto");

        var montoNegativo = await client.PostAsJsonAsync(
            $"/api/v1/costos/lotes/{loteId}/costos",
            new { concepto = "Maquila", monto = -5m });
        await AssertValidationAsync(montoNegativo, "Monto");

        var montoDecimales = await client.PostAsJsonAsync(
            $"/api/v1/costos/lotes/{loteId}/costos",
            new { concepto = "Maquila", monto = 100.001m });
        await AssertValidationAsync(montoDecimales, "Monto");

        var fechaInvalida = await client.PostAsJsonAsync(
            $"/api/v1/costos/lotes/{loteFuturoId}/costos",
            new { concepto = "Maquila", monto = 100m });
        await AssertValidationAsync(fechaInvalida, nameof(CostoLote.FechaCosto));

        var putInexistente = await client.PutAsJsonAsync(
            $"/api/v1/costos/lotes/{loteId}/costos/999999",
            new { concepto = "Maquila", monto = 10m });
        Assert.Equal(HttpStatusCode.NotFound, putInexistente.StatusCode);

        var putInvalido = await client.PutAsJsonAsync(
            $"/api/v1/costos/lotes/{loteId}/costos/{escenario.CostoManualId}",
            new { concepto = "", monto = 10.123m });
        Assert.Equal(HttpStatusCode.BadRequest, putInvalido.StatusCode);
        var putProblem = await putInvalido.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(putProblem);
        Assert.True(putProblem!.Errors.ContainsKey("Concepto"));
        Assert.True(putProblem.Errors.ContainsKey("Monto"));

        var deleteInexistente = await client.DeleteAsync(
            $"/api/v1/costos/lotes/{loteId}/costos/999999");
        Assert.Equal(HttpStatusCode.NotFound, deleteInexistente.StatusCode);

        var deleteMateria = await client.DeleteAsync(
            $"/api/v1/costos/lotes/{loteId}/costos/{escenario.CostoMateriaPrimaId}");
        await AssertValidationAsync(deleteMateria, nameof(CostoLote.CostoLoteId));

        await SeedVentaAsync(factory, escenario.Lote);

        var updatePostVenta = await client.PutAsJsonAsync(
            $"/api/v1/costos/lotes/{loteId}/costos/{escenario.CostoManualId}",
            new { concepto = "Maquila", monto = 500m });
        Assert.Equal(HttpStatusCode.NoContent, updatePostVenta.StatusCode);

        var deletePostVenta = await client.DeleteAsync(
            $"/api/v1/costos/lotes/{loteId}/costos/{escenario.CostoManualId}");
        Assert.Equal(HttpStatusCode.NoContent, deletePostVenta.StatusCode);

        var gastoPostVenta = await client.PostAsJsonAsync(
            $"/api/v1/costos/lotes/{loteId}/costos",
            new
            {
                concepto = "Flete posterior a la venta",
                monto = 75.50m,
            });
        Assert.Equal(HttpStatusCode.Created, gastoPostVenta.StatusCode);
        var gastoPostVentaBody = await gastoPostVenta.Content.ReadFromJsonAsync<CostoLoteDto>();
        Assert.NotNull(gastoPostVentaBody);
        Assert.Equal(ClaseCostoLote.GastoAdicional, gastoPostVentaBody!.ClaseCostoLote);
        Assert.Equal(TipoCosteo.Real, gastoPostVentaBody.TipoCosteo);
        Assert.Equal(OrigenCosto.Manual, gastoPostVentaBody.OrigenCosto);
        Assert.Null(gastoPostVentaBody.CostoRelacionadoId);
        Assert.Equal("Flete posterior a la venta", gastoPostVentaBody.Concepto);
        Assert.Equal("Flete posterior a la venta", gastoPostVentaBody.ConceptoNombreAplicado);
        Assert.Equal(75.50m, gastoPostVentaBody.Monto);
        Assert.Equal(EstadoCosto.Activo, gastoPostVentaBody.EstadoCosto);

        var finalPostVenta = await GetCostosAsync(client, loteId);
        Assert.True(finalPostVenta.LoteTieneVentas);
        Assert.Contains(
            finalPostVenta.Costos,
            x => x.CostoLoteId == gastoPostVentaBody.CostoLoteId &&
                 x.Concepto == "Flete posterior a la venta" &&
                 x.CostoRelacionadoId == null);
    }

    private static async Task<Escenario> SeedEscenarioAsync(ProyectoCafeApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();

        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 100_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-ENDPOINT",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 10)]);

        var service = scope.ServiceProvider.GetRequiredService<CostoLoteService>();
        await service.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);

        var materia = await db.CostosLote.SingleAsync(
            x => x.ClaseCostoLote == ClaseCostoLote.MateriaPrima &&
                 x.OrigenCosto == OrigenCosto.MateriaPrimaAutomatica);

        var creado = await service.RegistrarCostoAsync(
            lote.Lote.LoteCafeId,
            new RegistrarCostoLoteRequest
            {
                Concepto = "Servicio manual",
                Monto = 1_000m,
            },
            usuarioId: 1,
            default);

        if (!creado.IsSuccess)
        {
            throw new InvalidOperationException(
                string.Join("; ", creado.Errors.SelectMany(x => x.Value)));
        }

        return new Escenario(
            lote,
            creado.Value!.CostoLoteId,
            materia.CostoLoteId);
    }

    private static async Task<int> SeedLoteFuturoAsync(ProyectoCafeApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        if (!await db.ParametrosCosteo.AnyAsync())
        {
            await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        }

        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "454G", 454);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "MOLIDO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-FUTURO",
            DateTime.UtcNow.Date.AddDays(1),
            null,
            [new IngresoLoteSeed(presentacion, tipo, 5)]);
        return lote.Lote.LoteCafeId;
    }

    private static async Task SeedVentaAsync(
        ProyectoCafeApiFactory factory,
        LoteSeedResult lote)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        await CostoLoteTestData.SeedVentaAsync(
            db,
            lote,
            lote.Existencias[0],
            cantidadPaquetes: 1,
            precioUnitario: 10_000m);
    }

    private static async Task<CostosLoteDto> GetCostosAsync(
        HttpClient client,
        int loteId)
    {
        var response = await client.GetAsync($"/api/v1/costos/lotes/{loteId}/costos");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<CostosLoteDto>();
        Assert.NotNull(dto);
        return dto!;
    }

    private static async Task<HttpClient> CreateClientAsync(
        ProyectoCafeApiFactory factory,
        string email,
        IReadOnlyList<(string Modulo, string Accion)> permissions)
    {
        await factory.SeedUserWithPermissionsAsync(email, permissions.ToArray());
        return await factory.CreateAuthenticatedClientAsync(email);
    }

    private static async Task AssertValidationAsync(
        HttpResponseMessage response,
        string expectedKey)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(
            problem!.Errors.ContainsKey(expectedKey),
            $"Se esperaba el error '{expectedKey}'. Errores: {string.Join(", ", problem.Errors.Keys)}");
    }

    private sealed record Escenario(
        LoteSeedResult Lote,
        int CostoManualId,
        int CostoMateriaPrimaId);
}
