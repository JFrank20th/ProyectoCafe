using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.DTOs.Dashboard;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class DashboardClientesEndpointTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private static int _numeroVenta;

    [Fact]
    public async Task ClientesDashboard_BaseVacia_DevuelveCerosYPeriodo()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-clientes-vacio@test.local");

        var dto = await GetClientesAsync(client);

        Assert.Equal("30d", dto.Periodo.Codigo);
        Assert.Equal(new DateOnly(2026, 11, 1), dto.Periodo.Desde);
        Assert.Equal(new DateOnly(2026, 11, 30), dto.Periodo.Hasta);
        Assert.Equal(0, dto.Activos);
        Assert.Equal(0, dto.NuevosPeriodo);
    }

    [Fact]
    public async Task ClientesDashboard_CalculaActivosYNuevosDelPeriodo()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-clientes-datos@test.local");

        await SeedClienteAsync(
            factory, "Activo nuevo", EstadoCatalogoCafe.Activo, new DateTime(2026, 11, 5));
        await SeedClienteAsync(
            factory, "Inactivo nuevo", EstadoCatalogoCafe.Inactivo, new DateTime(2026, 11, 10));
        await SeedClienteAsync(
            factory, "Activo anterior", EstadoCatalogoCafe.Activo, new DateTime(2026, 10, 15));
        await SeedClienteAsync(
            factory, "Eliminado nuevo", EstadoCatalogoCafe.Eliminado, new DateTime(2026, 11, 20));

        var dto = await GetClientesAsync(client);

        Assert.Equal(2, dto.Activos);
        Assert.Equal(3, dto.NuevosPeriodo);
    }

    [Fact]
    public async Task ClientesDashboard_RangoPersonalizadoYTodoElHistorial_FiltranNuevos()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-clientes-filtro@test.local");

        await SeedClienteAsync(
            factory, "Antiguo", EstadoCatalogoCafe.Activo, new DateTime(2026, 9, 1));
        await SeedClienteAsync(
            factory, "En rango", EstadoCatalogoCafe.Activo, new DateTime(2026, 11, 10));
        await SeedClienteAsync(
            factory, "Reciente", EstadoCatalogoCafe.Activo, new DateTime(2026, 11, 25));

        var personalizado = await client.GetFromJsonAsync<ClientesDashboardDto>(
            "/api/v1/dashboard/clientes?periodo=personalizado&desde=2026-11-05&hasta=2026-11-15");
        Assert.NotNull(personalizado);
        Assert.Equal("personalizado", personalizado!.Periodo.Codigo);
        Assert.Equal(new DateOnly(2026, 11, 5), personalizado.Periodo.Desde);
        Assert.Equal(new DateOnly(2026, 11, 15), personalizado.Periodo.Hasta);
        Assert.Equal(3, personalizado.Activos);
        Assert.Equal(1, personalizado.NuevosPeriodo);

        var todo = await client.GetFromJsonAsync<ClientesDashboardDto>(
            "/api/v1/dashboard/clientes?periodo=todo");
        Assert.NotNull(todo);
        Assert.Equal("todo", todo!.Periodo.Codigo);
        Assert.Equal(3, todo.Activos);
        Assert.Equal(3, todo.NuevosPeriodo);
    }

    [Fact]
    public async Task ClientesDashboard_NoExponeMontosNiDatosDeVentas()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-clientes-sin-ventas@test.local");

        var clienteId = await SeedClienteAsync(
            factory, "Cliente con venta", EstadoCatalogoCafe.Activo, new DateTime(2026, 11, 5));
        await SeedVentaAsync(
            factory, clienteId, 123456m, new DateTime(2026, 11, 10));

        var response = await client.GetAsync("/api/v1/dashboard/clientes");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        var propiedades = root.EnumerateObject().Select(propiedad => propiedad.Name).ToArray();
        Assert.Equal(3, propiedades.Length);
        Assert.Contains("periodo", propiedades);
        Assert.Contains("activos", propiedades);
        Assert.Contains("nuevosPeriodo", propiedades);
        Assert.DoesNotContain(
            propiedades,
            nombre => nombre.Contains("total", StringComparison.OrdinalIgnoreCase) ||
                      nombre.Contains("monto", StringComparison.OrdinalIgnoreCase) ||
                      nombre.Contains("venta", StringComparison.OrdinalIgnoreCase));

        Assert.DoesNotContain("123456", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ClientesDashboard_SinPermisoDeClientes_DevuelveForbidden()
    {
        await using var factory = CreateFactory();
        await factory.SeedUserWithPermissionsAsync(
            "dashboard-clientes-sin-permiso@test.local",
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync(
            "dashboard-clientes-sin-permiso@test.local");

        var response = await client.GetAsync("/api/v1/dashboard/clientes");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ClientesDashboard_SinSesion_DevuelveUnauthorized()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/dashboard/clientes");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ClientesDashboard_PeriodoInvalido_DevuelveValidationProblem()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-clientes-periodo@test.local");

        var response = await client.GetAsync("/api/v1/dashboard/clientes?periodo=siempre");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(problem!.Errors.ContainsKey("periodo"));
    }

    private static ProyectoCafeApiFactory CreateFactory() =>
        new(configureServices: services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new FixedTimeProvider(Now));
        });

    private static async Task<HttpClient> CreateClientAsync(
        ProyectoCafeApiFactory factory,
        string email)
    {
        await factory.SeedUserWithPermissionsAsync(
            email,
            (Permissions.Modulos.VentasClientes, Permissions.Actions.Ver));
        return await factory.CreateAuthenticatedClientAsync(email);
    }

    private static async Task<ClientesDashboardDto> GetClientesAsync(HttpClient client)
    {
        var dto = await client.GetFromJsonAsync<ClientesDashboardDto>(
            "/api/v1/dashboard/clientes");
        Assert.NotNull(dto);
        return dto!;
    }

    private static async Task<int> SeedClienteAsync(
        ProyectoCafeApiFactory factory,
        string nombre,
        EstadoCatalogoCafe estado,
        DateTime creadoEn)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var cliente = new Cliente
        {
            TipoIdentificacion = "CC",
            NumeroIdentificacion = Guid.NewGuid().ToString("N"),
            Nombre = nombre,
            Estado = estado,
            CreadoEn = creadoEn.Date,
        };

        db.Clientes.Add(cliente);
        await db.SaveChangesAsync();
        return cliente.ClienteId;
    }

    private static async Task SeedVentaAsync(
        ProyectoCafeApiFactory factory,
        int? clienteId,
        decimal total,
        DateTime fechaVenta)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        db.Ventas.Add(new Venta
        {
            NumeroVenta = Interlocked.Increment(ref _numeroVenta),
            FechaVenta = fechaVenta,
            ClienteId = clienteId,
            Estado = EstadoVenta.Registrada,
            EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
            Total = total,
            CreadoEn = Now.UtcDateTime,
        });
        await db.SaveChangesAsync();
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
