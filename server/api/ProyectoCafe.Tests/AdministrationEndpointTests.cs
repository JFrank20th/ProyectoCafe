using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class AdministrationEndpointTests
{
    [Fact]
    public async Task ListUsers_ReturnsNonDeletedUsersWithOnlyActiveRoles()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "viewer@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver));
        await factory.SeedRoleAsync("ActiveRole", RolEstado.Activo);
        await factory.SeedRoleAsync("InactiveRole", RolEstado.Inactivo);
        await factory.SeedUserAsync("target@test.local", roles: ["ActiveRole", "InactiveRole"]);
        await factory.SeedUserAsync("deleted@test.local", UsuarioEstado.Eliminado);

        using var client = await factory.CreateAuthenticatedClientAsync("viewer@test.local");
        var response = await client.GetAsync("/api/v1/admin/users");

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var users = body.RootElement.EnumerateArray().ToArray();

        Assert.DoesNotContain(users, user => user.GetProperty("email").GetString() == "deleted@test.local");

        var target = Assert.Single(users, user => user.GetProperty("email").GetString() == "target@test.local");
        Assert.Equal(
            ["ActiveRole"],
            target.GetProperty("roles").EnumerateArray().Select(x => x.GetString() ?? string.Empty).ToArray());
    }

    [Fact]
    public async Task ActivateAndDeactivateUser_UpdatesPersistedState()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "editor@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar));
        var targetId = await factory.SeedUserAsync("target@test.local", UsuarioEstado.PendienteActivacion);
        using var client = await factory.CreateAuthenticatedClientAsync("editor@test.local");

        var activate = await client.PostAsync($"/api/v1/admin/users/{targetId}/activate", content: null);
        Assert.Equal(HttpStatusCode.NoContent, activate.StatusCode);
        Assert.Equal(UsuarioEstado.Activo, (await factory.GetUserAsync(targetId)).Estado);

        var deactivate = await client.PostAsync($"/api/v1/admin/users/{targetId}/deactivate", content: null);
        Assert.Equal(HttpStatusCode.NoContent, deactivate.StatusCode);
        Assert.Equal(UsuarioEstado.Inactivo, (await factory.GetUserAsync(targetId)).Estado);
    }

    [Fact]
    public async Task ActivateUser_WhenMissing_ReturnsNotFound()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "editor@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar));
        using var client = await factory.CreateAuthenticatedClientAsync("editor@test.local");

        var response = await client.PostAsync("/api/v1/admin/users/999999/activate", content: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteUser_PerformsSoftDeleteAndHidesUserFromList()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "deleter@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver),
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Eliminar));
        var targetId = await factory.SeedUserAsync("target@test.local");
        using var client = await factory.CreateAuthenticatedClientAsync("deleter@test.local");

        var delete = await client.DeleteAsync($"/api/v1/admin/users/{targetId}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(UsuarioEstado.Eliminado, (await factory.GetUserAsync(targetId)).Estado);

        var list = await client.GetAsync("/api/v1/admin/users");
        list.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await list.Content.ReadAsStringAsync());
        Assert.DoesNotContain(
            body.RootElement.EnumerateArray(),
            user => user.GetProperty("usuarioId").GetInt32() == targetId);
    }

    [Fact]
    public async Task UpdateUserRoles_WithUnknownInactiveOrDeletedRoles_ReturnsValidationProblemAndKeepsRoles()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "editor@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar));
        await factory.SeedRoleAsync("Alpha", RolEstado.Activo);
        await factory.SeedRoleAsync("Beta", RolEstado.Inactivo);
        await factory.SeedRoleAsync("Gamma", RolEstado.Activo);
        await factory.SeedRoleAsync("Eliminado", RolEstado.Eliminado);
        var targetId = await factory.SeedUserAsync("target@test.local", roles: ["Alpha"]);
        using var client = await factory.CreateAuthenticatedClientAsync("editor@test.local");

        var response = await client.PutAsJsonAsync($"/api/v1/admin/users/{targetId}/roles", new
        {
            roles = new[] { "Gamma", "Beta", "Unknown", "Eliminado" },
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        var message = problem!.Errors["Roles"].Single();
        Assert.Contains("Beta", message, StringComparison.Ordinal);
        Assert.Contains("Unknown", message, StringComparison.Ordinal);
        Assert.Contains("Eliminado", message, StringComparison.Ordinal);
        Assert.Equal(["Alpha"], await factory.GetUserRolesAsync(targetId));

        var empty = await client.PutAsJsonAsync($"/api/v1/admin/users/{targetId}/roles", new
        {
            roles = Array.Empty<string>(),
        });

        Assert.Equal(HttpStatusCode.NoContent, empty.StatusCode);
        Assert.Empty(await factory.GetUserRolesAsync(targetId));
    }

    [Fact]
    public async Task UpdateUserRoles_AcceptsCaseInsensitiveDuplicateRoleNames()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "editor@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar));
        await factory.SeedRoleAsync("Ventas", RolEstado.Activo);
        var targetId = await factory.SeedUserAsync("target@test.local");
        using var client = await factory.CreateAuthenticatedClientAsync("editor@test.local");

        var response = await client.PutAsJsonAsync($"/api/v1/admin/users/{targetId}/roles", new
        {
            roles = new[] { "Ventas", "ventas", "VENTAS" },
        });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Ventas"], await factory.GetUserRolesAsync(targetId));
    }

    [Fact]
    public async Task DeactivateAndDeleteUser_WhenSoleActiveAdmin_ReturnsConflict()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "operator@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar),
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Eliminar));
        var adminId = await factory.SeedUserAsync("sole-admin@test.local", roles: ["Admin"]);
        var inactiveAdminId = await factory.SeedUserAsync(
            "inactive-admin@test.local",
            UsuarioEstado.Inactivo,
            roles: ["Admin"]);
        using var client = await factory.CreateAuthenticatedClientAsync("operator@test.local");

        var deactivate = await client.PostAsync($"/api/v1/admin/users/{adminId}/deactivate", content: null);
        Assert.Equal(HttpStatusCode.Conflict, deactivate.StatusCode);
        var deactivateProblem = await deactivate.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Contains("último administrador activo", deactivateProblem!.Detail, StringComparison.Ordinal);

        var delete = await client.DeleteAsync($"/api/v1/admin/users/{adminId}");
        Assert.Equal(HttpStatusCode.Conflict, delete.StatusCode);
        var deleteProblem = await delete.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Contains("último administrador activo", deleteProblem!.Detail, StringComparison.Ordinal);

        var roleRemoval = await client.PutAsJsonAsync($"/api/v1/admin/users/{adminId}/roles", new
        {
            roles = Array.Empty<string>(),
        });
        Assert.Equal(HttpStatusCode.Conflict, roleRemoval.StatusCode);
        var roleProblem = await roleRemoval.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Contains("último administrador activo", roleProblem!.Detail, StringComparison.Ordinal);

        var admin = await factory.GetUserAsync(adminId);
        Assert.Equal(UsuarioEstado.Activo, admin.Estado);
        Assert.Equal(["Admin"], await factory.GetUserRolesAsync(adminId));

        var inactiveAdmin = await factory.GetUserAsync(inactiveAdminId);
        Assert.Equal(UsuarioEstado.Inactivo, inactiveAdmin.Estado);
    }

    [Fact]
    public async Task UpdateUserRoles_AdminCanRemoveOwnAdminRole_WhenAnotherActiveAdminExists()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedRoleAsync(
            "Admin",
            RolEstado.Activo,
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar));
        await factory.SeedRoleAsync("Ventas", RolEstado.Activo);
        var firstAdminId = await factory.SeedUserAsync("admin-one@test.local", roles: ["Admin"]);
        await factory.SeedUserAsync("admin-two@test.local", roles: ["Admin"]);
        using var client = await factory.CreateAuthenticatedClientAsync("admin-one@test.local");

        var response = await client.PutAsJsonAsync($"/api/v1/admin/users/{firstAdminId}/roles", new
        {
            roles = new[] { "Ventas" },
        });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Ventas"], await factory.GetUserRolesAsync(firstAdminId));
    }

    [Fact]
    public async Task RoleCrud_LifecyclePersistsChangesAndSoftDeletes()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "roles-admin@test.local",
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Ver),
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Crear),
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Editar),
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Eliminar));
        using var client = await factory.CreateAuthenticatedClientAsync("roles-admin@test.local");

        var create = await client.PostAsJsonAsync("/api/v1/admin/roles", new
        {
            nombre = "Operador",
            descripcion = "Rol de prueba",
        });

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        using var createdBody = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var roleId = createdBody.RootElement.GetProperty("rolId").GetInt32();

        var update = await client.PutAsJsonAsync($"/api/v1/admin/roles/{roleId}", new
        {
            nombre = "Operador Senior",
            descripcion = "Actualizado",
            estado = (int)RolEstado.Inactivo,
        });

        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        var role = await factory.GetRoleAsync(roleId);
        Assert.Equal("Operador Senior", role.Nombre);
        Assert.Equal("Actualizado", role.Descripcion);
        Assert.Equal(RolEstado.Inactivo, role.Estado);

        var list = await client.GetAsync("/api/v1/admin/roles");
        list.EnsureSuccessStatusCode();
        using var listBody = JsonDocument.Parse(await list.Content.ReadAsStringAsync());
        Assert.Contains(
            listBody.RootElement.EnumerateArray(),
            item => item.GetProperty("rolId").GetInt32() == roleId);

        var delete = await client.DeleteAsync($"/api/v1/admin/roles/{roleId}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(RolEstado.Eliminado, (await factory.GetRoleAsync(roleId)).Estado);

        var listAfterDelete = await client.GetAsync("/api/v1/admin/roles");
        listAfterDelete.EnsureSuccessStatusCode();
        using var listAfterDeleteBody = JsonDocument.Parse(await listAfterDelete.Content.ReadAsStringAsync());
        Assert.DoesNotContain(
            listAfterDeleteBody.RootElement.EnumerateArray(),
            item => item.GetProperty("rolId").GetInt32() == roleId);
    }

    [Theory]
    [InlineData("", "Nombre es requerido.")]
    [InlineData("   ", "Nombre es requerido.")]
    public async Task CreateRole_WithEmptyName_ReturnsValidationProblem(string name, string expectedMessage)
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "roles-admin@test.local",
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Crear));
        using var client = await factory.CreateAuthenticatedClientAsync("roles-admin@test.local");

        var response = await client.PostAsJsonAsync("/api/v1/admin/roles", new { nombre = name });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Contains(expectedMessage, problem!.Errors["Nombre"].Single(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task CreateRole_WithDuplicateName_ReturnsValidationProblem()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "roles-admin@test.local",
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Crear));
        await factory.SeedRoleAsync("Duplicado", RolEstado.Activo);
        using var client = await factory.CreateAuthenticatedClientAsync("roles-admin@test.local");

        var response = await client.PostAsJsonAsync("/api/v1/admin/roles", new { nombre = "Duplicado" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Contains("Ya existe un rol con ese nombre.", problem!.Errors["Nombre"].Single(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task CreateRole_WithOversizedName_ReturnsValidationProblem()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "roles-admin@test.local",
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Crear));
        using var client = await factory.CreateAuthenticatedClientAsync("roles-admin@test.local");

        var response = await client.PostAsJsonAsync("/api/v1/admin/roles", new
        {
            nombre = new string('R', 51),
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateRole_WhenRenamingToExistingName_ReturnsValidationProblem()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "roles-admin@test.local",
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Editar));
        await factory.SeedRoleAsync("Uno", RolEstado.Activo);
        var roleId = await factory.SeedRoleAsync("Dos", RolEstado.Activo);
        using var client = await factory.CreateAuthenticatedClientAsync("roles-admin@test.local");

        var response = await client.PutAsJsonAsync($"/api/v1/admin/roles/{roleId}", new
        {
            nombre = "Uno",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateRolePermissions_PersistsOnlyKeysFromCatalog()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "permissions-admin@test.local",
            (Permissions.Modulos.AdministracionPermisos, Permissions.Actions.Ver),
            (Permissions.Modulos.AdministracionPermisos, Permissions.Actions.Editar));
        var roleId = await factory.SeedRoleAsync("Operador", RolEstado.Activo);
        using var client = await factory.CreateAuthenticatedClientAsync("permissions-admin@test.local");

        var update = await client.PutAsJsonAsync($"/api/v1/admin/roles/{roleId}/permissions", new
        {
            permissions = new[]
            {
                new { modulo = Permissions.Modulos.AdministracionRoles, accion = Permissions.Actions.Ver },
                new { modulo = Permissions.Modulos.AdministracionUsuarios, accion = Permissions.Actions.Editar },
                new { modulo = "Modulo.Inexistente", accion = Permissions.Actions.Ver },
                new { modulo = Permissions.Modulos.AdministracionRoles, accion = "NoExiste" },
            },
        });

        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var persisted = await factory.GetRolePermissionsAsync(roleId);
        Assert.Equal(
            [
                (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Ver),
                (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar),
            ],
            persisted);

        var get = await client.GetAsync($"/api/v1/admin/roles/{roleId}/permissions");
        get.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await get.Content.ReadAsStringAsync());
        var returned = body.RootElement.EnumerateArray()
            .Select(item => (
                item.GetProperty("modulo").GetString() ?? string.Empty,
                item.GetProperty("accion").GetString() ?? string.Empty))
            .ToArray();

        Assert.Equal(persisted, returned);
    }

    [Fact]
    public async Task UpdateRolePermissions_WithOversizedAction_ReturnsValidationProblem()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "permissions-admin@test.local",
            (Permissions.Modulos.AdministracionPermisos, Permissions.Actions.Editar));
        var roleId = await factory.SeedRoleAsync("Operador", RolEstado.Activo);
        using var client = await factory.CreateAuthenticatedClientAsync("permissions-admin@test.local");

        var response = await client.PutAsJsonAsync($"/api/v1/admin/roles/{roleId}/permissions", new
        {
            permissions = new[]
            {
                new { modulo = Permissions.Modulos.AdministracionRoles, accion = new string('A', 13) },
            },
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await factory.GetRolePermissionsAsync(roleId));
    }

    [Fact]
    public async Task UpdateRolePermissions_WhenRoleMissing_ReturnsNotFound()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "permissions-admin@test.local",
            (Permissions.Modulos.AdministracionPermisos, Permissions.Actions.Editar));
        using var client = await factory.CreateAuthenticatedClientAsync("permissions-admin@test.local");

        var response = await client.PutAsJsonAsync("/api/v1/admin/roles/999999/permissions", new
        {
            permissions = Array.Empty<object>(),
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PredefinedRole_CannotBeUpdatedDeletedOrHavePermissionsChanged()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "roles-admin@test.local",
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Editar),
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Eliminar),
            (Permissions.Modulos.AdministracionPermisos, Permissions.Actions.Ver),
            (Permissions.Modulos.AdministracionPermisos, Permissions.Actions.Editar));
        var roleId = await factory.SeedPredefinedRoleAsync(
            "Admin",
            RolEstado.Activo,
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync("roles-admin@test.local");

        var update = await client.PutAsJsonAsync($"/api/v1/admin/roles/{roleId}", new
        {
            nombre = "Admin modificado",
        });
        Assert.Equal(HttpStatusCode.Conflict, update.StatusCode);
        var updateProblem = await update.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Contains("predefinido", updateProblem!.Detail, StringComparison.OrdinalIgnoreCase);

        var delete = await client.DeleteAsync($"/api/v1/admin/roles/{roleId}");
        Assert.Equal(HttpStatusCode.Conflict, delete.StatusCode);
        var deleteProblem = await delete.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Contains("predefinido", deleteProblem!.Detail, StringComparison.OrdinalIgnoreCase);

        var permissionsUpdate = await client.PutAsJsonAsync($"/api/v1/admin/roles/{roleId}/permissions", new
        {
            permissions = Array.Empty<object>(),
        });
        Assert.Equal(HttpStatusCode.Conflict, permissionsUpdate.StatusCode);
        var permissionsProblem = await permissionsUpdate.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Contains("predefinido", permissionsProblem!.Detail, StringComparison.OrdinalIgnoreCase);

        var getPermissions = await client.GetAsync($"/api/v1/admin/roles/{roleId}/permissions");
        Assert.Equal(HttpStatusCode.OK, getPermissions.StatusCode);

        var role = await factory.GetRoleAsync(roleId);
        Assert.Equal("Admin", role.Nombre);
        Assert.Equal(RolEstado.Activo, role.Estado);
        Assert.True(role.EsPredefinido);
        Assert.Equal(
            [
                (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Ver),
                (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            ],
            await factory.GetRolePermissionsAsync(roleId));
    }

    [Fact]
    public async Task ListRoles_IncludesPredefinedFlagAndActiveUsersCount()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "roles-viewer@test.local",
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Ver));
        var roleId = await factory.SeedPredefinedRoleAsync(
            "Supervisor",
            RolEstado.Activo,
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver));
        await factory.SeedUserAsync("active-one@test.local", roles: ["Supervisor", "Conteo"]);
        await factory.SeedUserAsync("active-two@test.local", roles: ["Conteo"]);
        await factory.SeedUserAsync("inactive@test.local", UsuarioEstado.Inactivo, roles: ["Conteo"]);
        await factory.SeedUserAsync("deleted@test.local", UsuarioEstado.Eliminado, roles: ["Conteo"]);
        await factory.SeedRoleAsync("Conteo", RolEstado.Activo);
        using var client = await factory.CreateAuthenticatedClientAsync("roles-viewer@test.local");

        var response = await client.GetAsync("/api/v1/admin/roles");
        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var roles = body.RootElement.EnumerateArray().ToArray();

        var supervisor = Assert.Single(roles, item => item.GetProperty("rolId").GetInt32() == roleId);
        Assert.True(supervisor.GetProperty("esPredefinido").GetBoolean());
        Assert.Equal(1, supervisor.GetProperty("usuariosActivosCount").GetInt32());
        Assert.Equal(1, supervisor.GetProperty("permisosCount").GetInt32());

        var conteo = Assert.Single(
            roles,
            item => item.GetProperty("nombre").GetString() == "Conteo");
        Assert.False(conteo.GetProperty("esPredefinido").GetBoolean());
        Assert.Equal(2, conteo.GetProperty("usuariosActivosCount").GetInt32());
    }

    [Fact]
    public async Task DuplicateRole_CopiesValidPermissionsAndCreatesCustomRole()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "roles-admin@test.local",
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Crear),
            (Permissions.Modulos.AdministracionPermisos, Permissions.Actions.Editar));
        var sourceId = await factory.SeedRoleAsync(
            "Origen",
            RolEstado.Activo,
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            ("Modulo.Inexistente", Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, "NoExiste"));
        using var client = await factory.CreateAuthenticatedClientAsync("roles-admin@test.local");

        var response = await client.PostAsJsonAsync($"/api/v1/admin/roles/{sourceId}/duplicate", new
        {
            nombre = "Copia de Origen",
            descripcion = "Rol duplicado de prueba",
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var roleId = body.RootElement.GetProperty("rolId").GetInt32();
        Assert.NotEqual(sourceId, roleId);

        var role = await factory.GetRoleAsync(roleId);
        Assert.Equal("Copia de Origen", role.Nombre);
        Assert.Equal("Rol duplicado de prueba", role.Descripcion);
        Assert.Equal(RolEstado.Activo, role.Estado);
        Assert.False(role.EsPredefinido);
        Assert.Equal(
            [
                (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Ver),
                (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            ],
            await factory.GetRolePermissionsAsync(roleId));

        var duplicateName = await client.PostAsJsonAsync($"/api/v1/admin/roles/{sourceId}/duplicate", new
        {
            nombre = "Copia de Origen",
        });
        Assert.Equal(HttpStatusCode.BadRequest, duplicateName.StatusCode);
    }

    [Fact]
    public async Task DuplicatePredefinedRole_IsAllowed()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "roles-admin@test.local",
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Crear),
            (Permissions.Modulos.AdministracionPermisos, Permissions.Actions.Editar));
        var sourceId = await factory.SeedPredefinedRoleAsync(
            "Consulta",
            RolEstado.Activo,
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync("roles-admin@test.local");

        var response = await client.PostAsJsonAsync($"/api/v1/admin/roles/{sourceId}/duplicate", new
        {
            nombre = "Consulta personalizada",
            descripcion = (string?)null,
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var roleId = body.RootElement.GetProperty("rolId").GetInt32();
        var role = await factory.GetRoleAsync(roleId);
        Assert.False(role.EsPredefinido);
        Assert.Equal(
            [(Permissions.Modulos.VentasVentas, Permissions.Actions.Ver)],
            await factory.GetRolePermissionsAsync(roleId));
    }

    [Fact]
    public async Task DuplicateRole_WithInvalidRequest_ReturnsValidationOrNotFound()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "roles-admin@test.local",
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Crear),
            (Permissions.Modulos.AdministracionPermisos, Permissions.Actions.Editar));
        var sourceId = await factory.SeedRoleAsync("Origen", RolEstado.Activo);
        await factory.SeedRoleAsync("Existente", RolEstado.Activo);
        using var client = await factory.CreateAuthenticatedClientAsync("roles-admin@test.local");

        var emptyName = await client.PostAsJsonAsync($"/api/v1/admin/roles/{sourceId}/duplicate", new
        {
            nombre = "   ",
        });
        Assert.Equal(HttpStatusCode.BadRequest, emptyName.StatusCode);
        var emptyProblem = await emptyName.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("Nombre", emptyProblem!.Errors.Keys);

        var oversized = await client.PostAsJsonAsync($"/api/v1/admin/roles/{sourceId}/duplicate", new
        {
            nombre = new string('R', 51),
        });
        Assert.Equal(HttpStatusCode.BadRequest, oversized.StatusCode);

        var duplicateName = await client.PostAsJsonAsync($"/api/v1/admin/roles/{sourceId}/duplicate", new
        {
            nombre = "Existente",
        });
        Assert.Equal(HttpStatusCode.BadRequest, duplicateName.StatusCode);
        var duplicateProblem = await duplicateName.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("Ya existe un rol con ese nombre.", duplicateProblem!.Errors["Nombre"].Single());

        var missing = await client.PostAsJsonAsync("/api/v1/admin/roles/999999/duplicate", new
        {
            nombre = "Nuevo",
        });
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }
}
