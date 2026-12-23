using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class AuthorizationEndpointTests
{
    [Fact]
    public async Task AdminUsers_WithoutAuthentication_ReturnsUnauthorized()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/admin/users");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AdminUsers_WithAuthenticatedUserWithoutPermission_ReturnsForbidden()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserAsync("no-permissions@test.local");
        using var client = await factory.CreateAuthenticatedClientAsync("no-permissions@test.local");

        var response = await client.GetAsync("/api/v1/admin/users");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task RolePermission_DoesNotGrantAccessToUsersModule()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "roles-viewer@test.local",
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync("roles-viewer@test.local");

        var users = await client.GetAsync("/api/v1/admin/users");
        var roles = await client.GetAsync("/api/v1/admin/roles");

        Assert.Equal(HttpStatusCode.Forbidden, users.StatusCode);
        Assert.Equal(HttpStatusCode.OK, roles.StatusCode);
    }

    [Fact]
    public async Task InactiveRole_DoesNotGrantPermissions()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedRoleAsync("Inactive", ProyectoCafe.Domain.Entities.RolEstado.Inactivo,
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver));
        await factory.SeedUserAsync("inactive-role@test.local", roles: ["Inactive"]);
        using var client = await factory.CreateAuthenticatedClientAsync("inactive-role@test.local");

        var response = await client.GetAsync("/api/v1/admin/users");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task PermissionCatalog_RequiresPermissionsViewPermission()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "roles-viewer@test.local",
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync("roles-viewer@test.local");

        var forbidden = await client.GetAsync("/api/v1/admin/permissions/catalog");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }

    [Fact]
    public async Task PermissionCatalog_WithPermission_ReturnsExposedModules()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "permissions-viewer@test.local",
            (Permissions.Modulos.AdministracionPermisos, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync("permissions-viewer@test.local");

        var response = await client.GetAsync("/api/v1/admin/permissions/catalog");

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var modules = body.RootElement.EnumerateArray()
            .Select(item => item.GetProperty("modulo").GetString() ?? string.Empty)
            .ToArray();

        Assert.Equal(
            [
                Permissions.Modulos.AdministracionPermisos,
                Permissions.Modulos.AdministracionRoles,
                Permissions.Modulos.AdministracionUsuarios,
                Permissions.Modulos.ComprasCaficultores,
                Permissions.Modulos.ComprasCompras,
                Permissions.Modulos.ComprasInventario,
                Permissions.Modulos.ComprasSecado,
                Permissions.Modulos.ComprasTipos,
                Permissions.Modulos.ComprasVariedades,
                Permissions.Modulos.CostosLotes,
                Permissions.Modulos.CostosRentabilidad,
                Permissions.Modulos.InventarioExistencias,
                Permissions.Modulos.InventarioLotes,
                Permissions.Modulos.InventarioMovimientos,
                Permissions.Modulos.InventarioPresentaciones,
                Permissions.Modulos.InventarioTiposCafe,
                Permissions.Modulos.InventarioTiposTueste,
                Permissions.Modulos.VentasClientes,
                Permissions.Modulos.VentasComisiones,
                Permissions.Modulos.VentasPrecios,
                Permissions.Modulos.VentasVendedores,
                Permissions.Modulos.VentasVentas,
                Permissions.Modulos.WebAjustes,
                Permissions.Modulos.WebHistorias,
                Permissions.Modulos.WebMedios,
                Permissions.Modulos.WebPedidos,
                Permissions.Modulos.WebProductos,
            ],
            modules);
    }

    [Fact]
    public async Task CreateRole_WithoutCreatePermission_ReturnsForbidden()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "roles-viewer@test.local",
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync("roles-viewer@test.local");

        var response = await client.PostAsJsonAsync("/api/v1/admin/roles", new { nombre = "Nuevo" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task UpdateUserRoles_WithoutEditPermission_ReturnsForbidden()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "users-viewer@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver));
        var targetId = await factory.SeedUserAsync("target@test.local");
        using var client = await factory.CreateAuthenticatedClientAsync("users-viewer@test.local");

        var response = await client.PutAsJsonAsync($"/api/v1/admin/users/{targetId}/roles", new
        {
            roles = new[] { "Admin" },
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DeleteUser_WithoutDeletePermission_ReturnsForbidden()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "users-editor@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar));
        var targetId = await factory.SeedUserAsync("target@test.local");
        using var client = await factory.CreateAuthenticatedClientAsync("users-editor@test.local");

        var response = await client.DeleteAsync($"/api/v1/admin/users/{targetId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task UpdateRolePermissions_WithoutEditPermission_ReturnsForbidden()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "permissions-viewer@test.local",
            (Permissions.Modulos.AdministracionPermisos, Permissions.Actions.Ver));
        var roleId = await factory.SeedRoleAsync("Operador");
        using var client = await factory.CreateAuthenticatedClientAsync("permissions-viewer@test.local");

        var response = await client.PutAsJsonAsync($"/api/v1/admin/roles/{roleId}/permissions", new
        {
            permissions = Array.Empty<object>(),
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task UserAccessEndpoints_RequireViewAndEditPermissions()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "users-viewer@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver));
        await factory.SeedUserAsync("no-permissions@test.local");
        var targetId = await factory.SeedUserAsync("target@test.local");
        using var viewerClient = await factory.CreateAuthenticatedClientAsync("users-viewer@test.local");
        using var noPermissionsClient = await factory.CreateAuthenticatedClientAsync("no-permissions@test.local");

        var optionsForbidden = await noPermissionsClient.GetAsync("/api/v1/admin/users/access-options");
        Assert.Equal(HttpStatusCode.Forbidden, optionsForbidden.StatusCode);

        var options = await viewerClient.GetAsync("/api/v1/admin/users/access-options");
        Assert.Equal(HttpStatusCode.OK, options.StatusCode);

        var accessForbidden = await noPermissionsClient.GetAsync($"/api/v1/admin/users/{targetId}/access");
        Assert.Equal(HttpStatusCode.Forbidden, accessForbidden.StatusCode);

        var access = await viewerClient.GetAsync($"/api/v1/admin/users/{targetId}/access");
        Assert.Equal(HttpStatusCode.OK, access.StatusCode);

        var update = await viewerClient.PutAsJsonAsync($"/api/v1/admin/users/{targetId}/access", new
        {
            roles = Array.Empty<string>(),
            excepciones = Array.Empty<object>(),
        });
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
    }

    [Fact]
    public async Task DuplicateRole_RequiresBothCreateRoleAndEditPermissions()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "roles-creator@test.local",
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Crear));
        await factory.SeedUserWithPermissionsAsync(
            "permissions-editor@test.local",
            (Permissions.Modulos.AdministracionPermisos, Permissions.Actions.Editar));
        var roleId = await factory.SeedRoleAsync("Operador");

        using var creatorClient = await factory.CreateAuthenticatedClientAsync("roles-creator@test.local");
        var withoutPermissionsEdit = await creatorClient.PostAsJsonAsync(
            $"/api/v1/admin/roles/{roleId}/duplicate",
            new { nombre = "Copia sin editar permisos" });
        Assert.Equal(HttpStatusCode.Forbidden, withoutPermissionsEdit.StatusCode);

        using var editorClient = await factory.CreateAuthenticatedClientAsync("permissions-editor@test.local");
        var withoutRolesCreate = await editorClient.PostAsJsonAsync(
            $"/api/v1/admin/roles/{roleId}/duplicate",
            new { nombre = "Copia sin crear roles" });
        Assert.Equal(HttpStatusCode.Forbidden, withoutRolesCreate.StatusCode);
    }
}
