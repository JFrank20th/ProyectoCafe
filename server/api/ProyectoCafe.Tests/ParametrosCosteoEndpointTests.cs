using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class ParametrosCosteoEndpointTests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    public ParametrosCosteoEndpointTests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }
    private static readonly (string Modulo, string Accion)[] AllCostosLotesPermissions =
    [
        (Permissions.Modulos.CostosLotes, Permissions.Actions.Ver),
        (Permissions.Modulos.CostosLotes, Permissions.Actions.Crear),
        (Permissions.Modulos.CostosLotes, Permissions.Actions.Editar),
        (Permissions.Modulos.CostosLotes, Permissions.Actions.Eliminar),
    ];

    [Fact]
    public async Task Parametros_CrudYContrato()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(
            factory,
            "parametros-crud@test.local",
            AllCostosLotesPermissions);

        var inicial = await GetFromJsonAsync<ParametroCosteoDto>(
            client,
            "/api/v1/costos/parametros");
        Assert.Equal(1, inicial.ParametroCosteoId);
        Assert.Equal(30m, inicial.MargenObjetivoPorcentaje);
        Assert.Equal(7, inicial.DiasAlertaCostoPendiente);

        var update = await client.PutAsJsonAsync(
            "/api/v1/costos/parametros",
            new
            {
                margenObjetivoPorcentaje = 32.5m,
                diasAlertaCostoPendiente = 12,
                fechaInicioCosteo = "2026-12-01",
            });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var parametros = await GetFromJsonAsync<ParametroCosteoDto>(
            client,
            "/api/v1/costos/parametros");
        Assert.Equal(1, parametros.ParametroCosteoId);
        Assert.Equal(32.5m, parametros.MargenObjetivoPorcentaje);
        Assert.Equal(12, parametros.DiasAlertaCostoPendiente);
        Assert.Equal(new DateTime(2026, 12, 1), parametros.FechaInicioCosteo);
    }

    [Fact]
    public async Task Parametros_RequierenAutenticacionPermisosYCsfr()
    {
        var factory = Factory;
        using var anonymous = factory.CreateClient();

        var unauthorized = await anonymous.GetAsync("/api/v1/costos/parametros");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

        await factory.SeedUserWithPermissionsAsync(
            "parametros-viewer@test.local",
            (Permissions.Modulos.CostosLotes, Permissions.Actions.Ver));
        using var viewer = await factory.CreateAuthenticatedClientAsync("parametros-viewer@test.local");

        Assert.Equal(
            HttpStatusCode.OK,
            (await viewer.GetAsync("/api/v1/costos/parametros")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await viewer.PutAsJsonAsync(
                "/api/v1/costos/parametros",
                new { margenObjetivoPorcentaje = 30m })).StatusCode);

        await factory.SeedUserWithPermissionsAsync(
            "parametros-editor@test.local",
            (Permissions.Modulos.CostosLotes, Permissions.Actions.Editar));
        using var editorWithoutCsrf = await factory.CreateAuthenticatedClientAsync(
            "parametros-editor@test.local",
            csrfTokenOverride: string.Empty);

        var missingCsrf = await editorWithoutCsrf.PutAsJsonAsync(
            "/api/v1/costos/parametros",
            new { margenObjetivoPorcentaje = 30m });
        Assert.Equal(HttpStatusCode.Forbidden, missingCsrf.StatusCode);
    }

    [Fact]
    public async Task Parametros_ValidanRangos()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(
            factory,
            "parametros-validaciones@test.local",
            AllCostosLotesPermissions);

        var parametroInvalido = await client.PutAsJsonAsync(
            "/api/v1/costos/parametros",
            new { margenObjetivoPorcentaje = 150m });
        await AssertValidationProblemAsync(
            parametroInvalido,
            nameof(UpsertParametroCosteoRequest.MargenObjetivoPorcentaje));
    }

    private static async Task<HttpClient> CreateClientAsync(
        ProyectoCafeApiFactory factory,
        string email,
        IReadOnlyList<(string Modulo, string Accion)> permissions)
    {
        await factory.SeedUserWithPermissionsAsync(email, permissions.ToArray());
        return await factory.CreateAuthenticatedClientAsync(email);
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
}
