using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class CostosCatalogoEndpointTests
{
    private static readonly (string Modulo, string Accion)[] AllCostosPermissions =
    [
        (Permissions.Modulos.CostosConceptos, Permissions.Actions.Ver),
        (Permissions.Modulos.CostosConceptos, Permissions.Actions.Crear),
        (Permissions.Modulos.CostosConceptos, Permissions.Actions.Editar),
        (Permissions.Modulos.CostosConceptos, Permissions.Actions.Eliminar),
    ];

    [Fact]
    public async Task ConceptosTarifasYParametros_CrudYContrato()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateCostosClientAsync(factory, "costos-crud@test.local");

        var conceptoId = await CreateConceptoAsync(
            client,
            "empaque",
            "Bolsa / empaque",
            requierePresentacion: true);
        var presentacionId = await factory.SeedPresentacionCafeAsync("250G", "250 g", 250);

        var tarifaPrimera = await client.PostAsJsonAsync(
            $"/api/v1/costos/conceptos/{conceptoId}/tarifas",
            new
            {
                presentacionCafeId = presentacionId,
                valor = 900m,
                porcentajeDesperdicio = 1.5m,
                vigenteDesde = "2026-01-01",
            });
        Assert.Equal(HttpStatusCode.Created, tarifaPrimera.StatusCode);

        var tarifaSegunda = await client.PostAsJsonAsync(
            $"/api/v1/costos/conceptos/{conceptoId}/tarifas",
            new
            {
                presentacionCafeId = presentacionId,
                valor = 1000m,
                vigenteDesde = "2026-06-01",
            });
        Assert.Equal(HttpStatusCode.Created, tarifaSegunda.StatusCode);
        var segundaBody = await tarifaSegunda.Content.ReadFromJsonAsync<IdResponse>();
        Assert.NotNull(segundaBody);

        var tarifas = await GetFromJsonAsync<TarifaConceptoDto[]>(
            client,
            $"/api/v1/costos/conceptos/{conceptoId}/tarifas");
        Assert.Equal(2, tarifas.Length);

        var anterior = tarifas.Single(x => x.VigenteDesde == new DateTime(2026, 1, 1));
        var vigente = tarifas.Single(x => x.VigenteDesde == new DateTime(2026, 6, 1));
        Assert.Equal(new DateTime(2026, 5, 31), anterior.VigenteHasta);
        Assert.Null(vigente.VigenteHasta);
        Assert.Equal("250G", vigente.PresentacionCodigo);

        var update = await client.PutAsJsonAsync(
            $"/api/v1/costos/tarifas/{segundaBody!.TarifaConceptoId}",
            new
            {
                presentacionCafeId = presentacionId,
                valor = 1100m,
                vigenteDesde = "2026-06-01",
                estado = (int)EstadoCatalogoCafe.Activo,
            });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var tarifaDetalle = await GetFromJsonAsync<TarifaConceptoDto>(
            client,
            $"/api/v1/costos/tarifas/{segundaBody.TarifaConceptoId}");
        Assert.Equal(1100m, tarifaDetalle.Valor);
        Assert.Equal("EMPAQUE", tarifaDetalle.ConceptoCodigo);

        var parametrosUpdate = await client.PutAsJsonAsync(
            "/api/v1/costos/parametros",
            new
            {
                margenObjetivoPorcentaje = 32.5m,
                diasAlertaCostoPendiente = 12,
                umbralVariacionPorcentaje = 8.25m,
                fechaInicioCosteo = "2026-12-01",
            });
        Assert.Equal(HttpStatusCode.NoContent, parametrosUpdate.StatusCode);

        var parametros = await GetFromJsonAsync<ParametroCosteoDto>(
            client,
            "/api/v1/costos/parametros");
        Assert.Equal(1, parametros.ParametroCosteoId);
        Assert.Equal(32.5m, parametros.MargenObjetivoPorcentaje);
        Assert.Equal(12, parametros.DiasAlertaCostoPendiente);
        Assert.Equal(8.25m, parametros.UmbralVariacionPorcentaje);
        Assert.Equal(new DateTime(2026, 12, 1), parametros.FechaInicioCosteo);

        var deleteTarifa = await client.DeleteAsync(
            $"/api/v1/costos/tarifas/{segundaBody.TarifaConceptoId}");
        Assert.Equal(HttpStatusCode.NoContent, deleteTarifa.StatusCode);

        var tarifasDespues = await GetFromJsonAsync<TarifaConceptoDto[]>(
            client,
            $"/api/v1/costos/conceptos/{conceptoId}/tarifas");
        Assert.DoesNotContain(
            tarifasDespues,
            x => x.TarifaConceptoId == segundaBody.TarifaConceptoId);

        var deleteConcepto = await client.DeleteAsync(
            $"/api/v1/costos/conceptos/{conceptoId}");
        Assert.Equal(HttpStatusCode.NoContent, deleteConcepto.StatusCode);

        var concepto = await GetFromJsonAsync<ConceptoCostoDto>(
            client,
            $"/api/v1/costos/conceptos/{conceptoId}");
        Assert.Equal(EstadoCatalogoCafe.Inactivo, concepto.Estado);
    }

    [Fact]
    public async Task Plantilla_EsIdempotenteYElConceptoDeSistemaEstaProtegido()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateCostosClientAsync(factory, "costos-plantilla@test.local");

        var first = await client.PostAsync("/api/v1/costos/conceptos/plantilla", null);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var firstBody = await first.Content.ReadFromJsonAsync<ResultadoPlantillaConceptosDto>();
        Assert.NotNull(firstBody);
        Assert.Equal(18, firstBody!.Creados);

        var second = await client.PostAsync("/api/v1/costos/conceptos/plantilla", null);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var secondBody = await second.Content.ReadFromJsonAsync<ResultadoPlantillaConceptosDto>();
        Assert.NotNull(secondBody);
        Assert.Equal(0, secondBody!.Creados);
        Assert.Equal(18, secondBody.Existentes);

        var conceptos = await GetFromJsonAsync<ConceptoCostoDto[]>(
            client,
            "/api/v1/costos/conceptos");
        var materiaPrima = Assert.Single(conceptos, x => x.Codigo == "MATERIA_PRIMA");
        Assert.True(materiaPrima.EsSistema);
        Assert.False(materiaPrima.GeneraEstimadoAutomatico);

        var delete = await client.DeleteAsync(
            $"/api/v1/costos/conceptos/{materiaPrima.ConceptoCostoId}");
        await AssertValidationProblemAsync(delete, nameof(ConceptoCosto.EsSistema));

        var tarifas = await GetFromJsonAsync<TarifaConceptoDto[]>(
            client,
            $"/api/v1/costos/conceptos/{materiaPrima.ConceptoCostoId}/tarifas");
        Assert.Empty(tarifas);
    }

    [Fact]
    public async Task Endpoints_RequierenAutenticacionPermisosYCsfr()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var anonymous = factory.CreateClient();

        var unauthorized = await anonymous.GetAsync("/api/v1/costos/conceptos");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

        await factory.SeedUserWithPermissionsAsync(
            "costos-viewer@test.local",
            (Permissions.Modulos.CostosConceptos, Permissions.Actions.Ver));
        using var viewer = await factory.CreateAuthenticatedClientAsync("costos-viewer@test.local");

        Assert.Equal(
            HttpStatusCode.OK,
            (await viewer.GetAsync("/api/v1/costos/conceptos")).StatusCode);
        Assert.Equal(
            HttpStatusCode.OK,
            (await viewer.GetAsync("/api/v1/costos/parametros")).StatusCode);

        var forbiddenCreate = await viewer.PostAsJsonAsync(
            "/api/v1/costos/conceptos",
            new { codigo = "SIN-PERMISO", nombre = "Sin permiso" });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenCreate.StatusCode);

        await factory.SeedUserWithPermissionsAsync(
            "costos-writer@test.local",
            (Permissions.Modulos.CostosConceptos, Permissions.Actions.Crear));
        using var writerWithoutCsrf = await factory.CreateAuthenticatedClientAsync(
            "costos-writer@test.local",
            csrfTokenOverride: string.Empty);

        var missingCsrf = await writerWithoutCsrf.PostAsJsonAsync(
            "/api/v1/costos/conceptos",
            new { codigo = "SIN-CSRF", nombre = "Sin CSRF" });
        Assert.Equal(HttpStatusCode.Forbidden, missingCsrf.StatusCode);
    }

    [Fact]
    public async Task Endpoints_ValidanPorcentajesPresentacionYSolapamiento()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateCostosClientAsync(factory, "costos-validaciones@test.local");

        var porcentajeEnProduccion = await client.PostAsJsonAsync(
            "/api/v1/costos/conceptos",
            new
            {
                codigo = "PUBLICIDAD",
                nombre = "Publicidad",
                etapa = (int)EtapaCosto.Produccion,
                categoria = (int)CategoriaCosto.Otro,
                baseCalculo = (int)BaseCalculoConcepto.PorcentajeVenta,
                metodoDistribucion = (int)MetodoDistribucionCosto.PorKgNeto,
            });
        await AssertValidationProblemAsync(
            porcentajeEnProduccion,
            nameof(UpsertConceptoCostoRequest.BaseCalculo));

        var conceptoId = await CreateConceptoAsync(
            client,
            "PASARELA_PAGO",
            "Pasarela",
            etapa: EtapaCosto.Comercializacion,
            categoria: CategoriaCosto.Financiero,
            baseCalculo: BaseCalculoConcepto.PorcentajeVenta);

        var porcentajeExcedido = await client.PostAsJsonAsync(
            $"/api/v1/costos/conceptos/{conceptoId}/tarifas",
            new { valor = 101m, vigenteDesde = "2026-01-01" });
        await AssertValidationProblemAsync(
            porcentajeExcedido,
            nameof(UpsertTarifaConceptoRequest.Valor));

        var vigenciaInvalida = await client.PostAsJsonAsync(
            $"/api/v1/costos/conceptos/{conceptoId}/tarifas",
            new
            {
                valor = 10m,
                vigenteDesde = "2026-06-01",
                vigenteHasta = "2026-05-01",
            });
        await AssertValidationProblemAsync(
            vigenciaInvalida,
            nameof(UpsertTarifaConceptoRequest.VigenteHasta));

        var primera = await client.PostAsJsonAsync(
            $"/api/v1/costos/conceptos/{conceptoId}/tarifas",
            new { valor = 10m, vigenteDesde = "2026-01-01" });
        Assert.Equal(HttpStatusCode.Created, primera.StatusCode);

        var solapada = await client.PostAsJsonAsync(
            $"/api/v1/costos/conceptos/{conceptoId}/tarifas",
            new { valor = 12m, vigenteDesde = "2026-01-01" });
        await AssertValidationProblemAsync(
            solapada,
            nameof(UpsertTarifaConceptoRequest.VigenteDesde));

        var empaqueId = await CreateConceptoAsync(
            client,
            "EMPAQUE",
            "Bolsa / empaque",
            requierePresentacion: true);

        var sinPresentacion = await client.PostAsJsonAsync(
            $"/api/v1/costos/conceptos/{empaqueId}/tarifas",
            new { valor = 100m, vigenteDesde = "2026-01-01" });
        await AssertValidationProblemAsync(
            sinPresentacion,
            nameof(UpsertTarifaConceptoRequest.PresentacionCafeId));

        var parametroInvalido = await client.PutAsJsonAsync(
            "/api/v1/costos/parametros",
            new { margenObjetivoPorcentaje = 150m });
        await AssertValidationProblemAsync(
            parametroInvalido,
            nameof(UpsertParametroCosteoRequest.MargenObjetivoPorcentaje));
    }

    private static async Task<HttpClient> CreateCostosClientAsync(
        ProyectoCafeApiFactory factory,
        string email)
    {
        await factory.SeedUserWithPermissionsAsync(email, AllCostosPermissions);
        return await factory.CreateAuthenticatedClientAsync(email);
    }

    private static async Task<int> CreateConceptoAsync(
        HttpClient client,
        string codigo,
        string nombre,
        bool requierePresentacion = false,
        EtapaCosto etapa = EtapaCosto.Produccion,
        CategoriaCosto categoria = CategoriaCosto.Otro,
        BaseCalculoConcepto baseCalculo = BaseCalculoConcepto.Manual)
    {
        var response = await client.PostAsJsonAsync("/api/v1/costos/conceptos", new
        {
            codigo,
            nombre,
            etapa = (int)etapa,
            categoria = (int)categoria,
            baseCalculo = (int)baseCalculo,
            metodoDistribucion = (int)MetodoDistribucionCosto.PorKgNeto,
            requierePresentacion,
            generaEstimadoAutomatico = true,
            orden = 1,
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<IdResponse>();
        Assert.NotNull(body);
        return body!.ConceptoCostoId;
    }

    private static async Task<T> GetFromJsonAsync<T>(HttpClient client, string url)
    {
        var value = await client.GetFromJsonAsync<T>(url);
        Assert.NotNull(value);
        return value!;
    }

    private static async Task AssertValidationProblemAsync(
        HttpResponseMessage response,
        string expectedErrorKey)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(
            problem!.Errors.ContainsKey(expectedErrorKey),
            $"Se esperaba el error '{expectedErrorKey}'. Errores: {string.Join(", ", problem.Errors.Keys)}");
    }

    private sealed class IdResponse
    {
        public int ConceptoCostoId { get; set; }
        public int TarifaConceptoId { get; set; }
    }
}
