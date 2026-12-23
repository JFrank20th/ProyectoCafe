using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class AdministrationUserAccessTests
{
    [Fact]
    public async Task PermissionExceptionWithoutRoles_GrantsAuthorizationAndSessionPermission()
    {
        await using var factory = new ProyectoCafeApiFactory();
        var targetId = await factory.SeedUserAsync("extra@test.local");
        await factory.SeedPermissionExceptionAsync(
            targetId,
            Permissions.Modulos.AdministracionUsuarios,
            Permissions.Actions.Ver,
            permitido: true);

        using var client = await factory.CreateAuthenticatedClientAsync("extra@test.local");

        var users = await client.GetAsync("/api/v1/admin/users");
        Assert.Equal(HttpStatusCode.OK, users.StatusCode);

        var me = await client.GetAsync("/api/v1/auth/me");
        me.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await me.Content.ReadAsStringAsync());
        Assert.Equal(
            ["perm:Administracion.Usuarios:Ver"],
            ReadStrings(body.RootElement.GetProperty("permissions")));
    }

    [Fact]
    public async Task Revocation_PrevailsOverMultipleRoles_AndRemovingExceptionRestoresInheritedAccess()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "actor@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver),
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar));
        await factory.SeedRoleAsync(
            "RoleA",
            RolEstado.Activo,
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver));
        await factory.SeedRoleAsync(
            "RoleB",
            RolEstado.Activo,
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver));
        var targetId = await factory.SeedUserAsync("target@test.local", roles: ["RoleA", "RoleB"]);
        await factory.SeedPermissionExceptionAsync(
            targetId,
            Permissions.Modulos.AdministracionUsuarios,
            Permissions.Actions.Ver,
            permitido: false);

        using var targetClient = await factory.CreateAuthenticatedClientAsync("target@test.local");
        using var actorClient = await factory.CreateAuthenticatedClientAsync("actor@test.local");

        var forbidden = await targetClient.GetAsync("/api/v1/admin/users");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var meBefore = await targetClient.GetAsync("/api/v1/auth/me");
        meBefore.EnsureSuccessStatusCode();
        using (var body = JsonDocument.Parse(await meBefore.Content.ReadAsStringAsync()))
        {
            Assert.Empty(ReadStrings(body.RootElement.GetProperty("permissions")));
        }

        var update = await actorClient.PutAsJsonAsync($"/api/v1/admin/users/{targetId}/access", new
        {
            roles = new[] { "RoleA", "RoleB" },
            excepciones = Array.Empty<object>(),
        });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        Assert.Empty(await factory.GetPermissionExceptionsAsync(targetId));

        var allowed = await targetClient.GetAsync("/api/v1/admin/users");
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);

        var meAfter = await targetClient.GetAsync("/api/v1/auth/me");
        meAfter.EnsureSuccessStatusCode();
        using (var body = JsonDocument.Parse(await meAfter.Content.ReadAsStringAsync()))
        {
            Assert.Equal(
                ["perm:Administracion.Usuarios:Ver"],
                ReadStrings(body.RootElement.GetProperty("permissions")));
        }
    }

    [Fact]
    public async Task ListUsers_ReturnsAjustesCountPerUser()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "viewer@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver));
        var targetId = await factory.SeedUserAsync("target@test.local");
        var otherId = await factory.SeedUserAsync("other@test.local");
        await factory.SeedPermissionExceptionAsync(
            targetId,
            Permissions.Modulos.VentasVentas,
            Permissions.Actions.Ver,
            permitido: true);
        await factory.SeedPermissionExceptionAsync(
            targetId,
            Permissions.Modulos.VentasVentas,
            Permissions.Actions.Editar,
            permitido: false);

        using var client = await factory.CreateAuthenticatedClientAsync("viewer@test.local");
        var response = await client.GetAsync("/api/v1/admin/users");
        response.EnsureSuccessStatusCode();

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var users = body.RootElement.EnumerateArray().ToArray();
        var target = Assert.Single(users, u => u.GetProperty("usuarioId").GetInt32() == targetId);
        var other = Assert.Single(users, u => u.GetProperty("usuarioId").GetInt32() == otherId);

        Assert.Equal(2, target.GetProperty("ajustesCount").GetInt32());
        Assert.Equal(0, other.GetProperty("ajustesCount").GetInt32());
    }

    [Fact]
    public async Task GetAccessOptions_ReturnsOnlyActiveRolesOrderedWithValidPermissionsAndCatalog()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "viewer@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver));
        var alfaId = await factory.SeedRoleAsync(
            "Alfa",
            RolEstado.Activo,
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver));
        var zetaId = await factory.SeedPredefinedRoleAsync(
            "Zeta",
            RolEstado.Activo,
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            ("Modulo.Inexistente", Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, "NoExiste"));
        await factory.SeedRoleAsync(
            "BetaInactivo",
            RolEstado.Inactivo,
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver));
        await factory.SeedRoleAsync(
            "GammaEliminado",
            RolEstado.Eliminado,
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver));

        using var client = await factory.CreateAuthenticatedClientAsync("viewer@test.local");
        var response = await client.GetAsync("/api/v1/admin/users/access-options");
        response.EnsureSuccessStatusCode();

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var roles = body.RootElement.GetProperty("roles").EnumerateArray().ToArray();
        var names = roles.Select(r => r.GetProperty("nombre").GetString() ?? string.Empty).ToArray();
        Assert.Equal(names.OrderBy(n => n, StringComparer.OrdinalIgnoreCase), names);
        Assert.Contains("Alfa", names);
        Assert.Contains("Zeta", names);
        Assert.True(Array.IndexOf(names, "Alfa") < Array.IndexOf(names, "Zeta"));

        var alfa = Assert.Single(roles, r => r.GetProperty("rolId").GetInt32() == alfaId);
        Assert.False(alfa.GetProperty("esPredefinido").GetBoolean());
        Assert.Equal(
            [(Permissions.Modulos.VentasVentas, Permissions.Actions.Ver)],
            ReadPermissionObjects(alfa.GetProperty("permisos")));

        var zeta = Assert.Single(roles, r => r.GetProperty("rolId").GetInt32() == zetaId);
        Assert.True(zeta.GetProperty("esPredefinido").GetBoolean());
        Assert.Equal(
            [(Permissions.Modulos.VentasVentas, Permissions.Actions.Ver)],
            ReadPermissionObjects(zeta.GetProperty("permisos")));

        Assert.DoesNotContain(roles, r => r.GetProperty("nombre").GetString() == "BetaInactivo");
        Assert.DoesNotContain(roles, r => r.GetProperty("nombre").GetString() == "GammaEliminado");

        var catalog = body.RootElement.GetProperty("catalogo").EnumerateArray().ToArray();
        Assert.Equal(27, catalog.Length);
        var usuarios = Assert.Single(
            catalog,
            item => item.GetProperty("modulo").GetString() == Permissions.Modulos.AdministracionUsuarios);
        Assert.Contains(Permissions.Actions.Ver, ReadStrings(usuarios.GetProperty("acciones")));
    }

    [Fact]
    public async Task GetAccess_ReturnsEffectiveBreakdown_AndNotFoundForMissingOrDeletedUser()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "viewer@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver));
        await factory.SeedRoleAsync(
            "RoleA",
            RolEstado.Activo,
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear));
        var targetId = await factory.SeedUserAsync("target@test.local", roles: ["RoleA"]);
        await factory.SeedPermissionExceptionAsync(
            targetId,
            Permissions.Modulos.VentasVentas,
            Permissions.Actions.Editar,
            permitido: true);
        await factory.SeedPermissionExceptionAsync(
            targetId,
            Permissions.Modulos.VentasVentas,
            Permissions.Actions.Crear,
            permitido: false);
        var deletedId = await factory.SeedUserAsync("deleted@test.local", UsuarioEstado.Eliminado);

        using var client = await factory.CreateAuthenticatedClientAsync("viewer@test.local");

        var response = await client.GetAsync($"/api/v1/admin/users/{targetId}/access");
        response.EnsureSuccessStatusCode();

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;
        Assert.Equal(targetId, root.GetProperty("usuarioId").GetInt32());
        Assert.Equal(["RoleA"], ReadStrings(root.GetProperty("roles")));
        Assert.Equal(
            [
                (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear, false),
                (Permissions.Modulos.VentasVentas, Permissions.Actions.Editar, true),
            ],
            ReadExceptionObjects(root.GetProperty("excepciones")));
        Assert.Equal(
            [
                (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
                (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            ],
            ReadPermissionObjects(root.GetProperty("permisosHeredados")));
        Assert.Equal(
            [(Permissions.Modulos.VentasVentas, Permissions.Actions.Editar)],
            ReadPermissionObjects(root.GetProperty("permisosConcedidos")));
        Assert.Equal(
            [(Permissions.Modulos.VentasVentas, Permissions.Actions.Crear)],
            ReadPermissionObjects(root.GetProperty("permisosRevocados")));
        Assert.Equal(
            [
                (Permissions.Modulos.VentasVentas, Permissions.Actions.Editar),
                (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            ],
            ReadPermissionObjects(root.GetProperty("permisosEfectivos")));

        var missing = await client.GetAsync("/api/v1/admin/users/999999/access");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        var deleted = await client.GetAsync($"/api/v1/admin/users/{deletedId}/access");
        Assert.Equal(HttpStatusCode.NotFound, deleted.StatusCode);
    }

    [Fact]
    public async Task PutAccess_ReplacesRolesAndExceptionsAtomically()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "editor@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar));
        await factory.SeedRoleAsync(
            "OldRole",
            RolEstado.Activo,
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver));
        await factory.SeedRoleAsync(
            "NewRole",
            RolEstado.Activo,
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Editar));
        var targetId = await factory.SeedUserAsync("target@test.local", roles: ["OldRole"]);
        await factory.SeedPermissionExceptionAsync(
            targetId,
            Permissions.Modulos.VentasVentas,
            Permissions.Actions.Ver,
            permitido: false);

        using var client = await factory.CreateAuthenticatedClientAsync("editor@test.local");

        var update = await client.PutAsJsonAsync($"/api/v1/admin/users/{targetId}/access", new
        {
            roles = new[] { "NewRole" },
            excepciones = new[]
            {
                new
                {
                    modulo = Permissions.Modulos.VentasVentas,
                    accion = Permissions.Actions.Crear,
                    permitido = true,
                },
            },
        });

        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        Assert.Equal(["NewRole"], await factory.GetUserRolesAsync(targetId));
        Assert.Equal(
            [(Permissions.Modulos.VentasVentas, Permissions.Actions.Crear, true)],
            await factory.GetPermissionExceptionsAsync(targetId));

        var repeat = await client.PutAsJsonAsync($"/api/v1/admin/users/{targetId}/access", new
        {
            roles = new[] { "NewRole" },
            excepciones = new[]
            {
                new
                {
                    modulo = Permissions.Modulos.VentasVentas,
                    accion = Permissions.Actions.Crear,
                    permitido = true,
                },
            },
        });
        Assert.Equal(HttpStatusCode.NoContent, repeat.StatusCode);

        var invalid = await client.PutAsJsonAsync($"/api/v1/admin/users/{targetId}/access", new
        {
            roles = new[] { "OldRole" },
            excepciones = new[]
            {
                new { modulo = "Modulo.Inexistente", accion = Permissions.Actions.Ver, permitido = true },
            },
        });

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(["NewRole"], await factory.GetUserRolesAsync(targetId));
        Assert.Equal(
            [(Permissions.Modulos.VentasVentas, Permissions.Actions.Crear, true)],
            await factory.GetPermissionExceptionsAsync(targetId));
    }

    [Fact]
    public async Task PutAccess_ValidatesStrictRolesInvalidKeysAndDuplicates()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "editor@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar));
        await factory.SeedRoleAsync("ValidRole", RolEstado.Activo);
        await factory.SeedRoleAsync("InactiveRole", RolEstado.Inactivo);
        var targetId = await factory.SeedUserAsync("target@test.local", roles: ["ValidRole"]);
        await factory.SeedPermissionExceptionAsync(
            targetId,
            Permissions.Modulos.VentasVentas,
            Permissions.Actions.Ver,
            permitido: true);

        using var client = await factory.CreateAuthenticatedClientAsync("editor@test.local");

        var invalidRoles = await client.PutAsJsonAsync($"/api/v1/admin/users/{targetId}/access", new
        {
            roles = new[] { "InactiveRole", "Unknown" },
            excepciones = Array.Empty<object>(),
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidRoles.StatusCode);
        var rolesProblem = await invalidRoles.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(rolesProblem);
        Assert.Contains("InactiveRole", rolesProblem!.Errors["Roles"].Single(), StringComparison.Ordinal);
        Assert.Contains("Unknown", rolesProblem.Errors["Roles"].Single(), StringComparison.Ordinal);

        var invalidKey = await client.PutAsJsonAsync($"/api/v1/admin/users/{targetId}/access", new
        {
            roles = new[] { "ValidRole" },
            excepciones = new[]
            {
                new { modulo = Permissions.Modulos.VentasVentas, accion = "NoExiste", permitido = true },
            },
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidKey.StatusCode);
        var invalidProblem = await invalidKey.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(invalidProblem);
        Assert.True(invalidProblem!.Errors.ContainsKey("Excepciones"));

        var duplicates = await client.PutAsJsonAsync($"/api/v1/admin/users/{targetId}/access", new
        {
            roles = new[] { "ValidRole" },
            excepciones = new[]
            {
                new
                {
                    modulo = Permissions.Modulos.VentasVentas,
                    accion = Permissions.Actions.Ver,
                    permitido = true,
                },
                new
                {
                    modulo = Permissions.Modulos.VentasVentas.ToLowerInvariant(),
                    accion = Permissions.Actions.Ver.ToLowerInvariant(),
                    permitido = false,
                },
            },
        });
        Assert.Equal(HttpStatusCode.BadRequest, duplicates.StatusCode);
        var duplicateProblem = await duplicates.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(duplicateProblem);
        Assert.True(duplicateProblem!.Errors.ContainsKey("Excepciones"));

        Assert.Equal(["ValidRole"], await factory.GetUserRolesAsync(targetId));
        Assert.Equal(
            [(Permissions.Modulos.VentasVentas, Permissions.Actions.Ver, true)],
            await factory.GetPermissionExceptionsAsync(targetId));

        var missing = await client.PutAsJsonAsync("/api/v1/admin/users/999999/access", new
        {
            roles = Array.Empty<string>(),
            excepciones = Array.Empty<object>(),
        });
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task PutRoles_PreservesExistingPermissionExceptions()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "editor@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar));
        await factory.SeedRoleAsync("RoleA", RolEstado.Activo);
        await factory.SeedRoleAsync("RoleB", RolEstado.Activo);
        var targetId = await factory.SeedUserAsync("target@test.local", roles: ["RoleA"]);
        await factory.SeedPermissionExceptionAsync(
            targetId,
            Permissions.Modulos.VentasVentas,
            Permissions.Actions.Ver,
            permitido: true);

        using var client = await factory.CreateAuthenticatedClientAsync("editor@test.local");
        var response = await client.PutAsJsonAsync($"/api/v1/admin/users/{targetId}/roles", new
        {
            roles = new[] { "RoleB" },
        });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["RoleB"], await factory.GetUserRolesAsync(targetId));
        Assert.Equal(
            [(Permissions.Modulos.VentasVentas, Permissions.Actions.Ver, true)],
            await factory.GetPermissionExceptionsAsync(targetId));
    }

    [Fact]
    public async Task PutAccess_LastAdminSafeguard_AllowsRemovalWhenAnotherAdminExists()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "editor@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar));
        await factory.SeedRoleAsync("Admin", RolEstado.Activo);
        var adminId = await factory.SeedUserAsync("sole-admin@test.local", roles: ["Admin"]);

        using var client = await factory.CreateAuthenticatedClientAsync("editor@test.local");
        var blocked = await client.PutAsJsonAsync($"/api/v1/admin/users/{adminId}/access", new
        {
            roles = Array.Empty<string>(),
            excepciones = Array.Empty<object>(),
        });

        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        var problem = await blocked.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Contains("último administrador activo", problem!.Detail, StringComparison.Ordinal);
        Assert.Equal(["Admin"], await factory.GetUserRolesAsync(adminId));

        await factory.SeedUserAsync("second-admin@test.local", roles: ["Admin"]);
        var allowed = await client.PutAsJsonAsync($"/api/v1/admin/users/{adminId}/access", new
        {
            roles = Array.Empty<string>(),
            excepciones = Array.Empty<object>(),
        });

        Assert.Equal(HttpStatusCode.NoContent, allowed.StatusCode);
        Assert.Empty(await factory.GetUserRolesAsync(adminId));
    }

    [Fact]
    public async Task LoginRefreshAndMe_ReturnEffectivePermissionsWithExceptions()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedRoleAsync(
            "RolePermissions",
            RolEstado.Activo,
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear));
        var userId = await factory.SeedUserAsync("session@test.local", roles: ["RolePermissions"]);
        await factory.SeedPermissionExceptionAsync(
            userId,
            Permissions.Modulos.VentasVentas,
            Permissions.Actions.Editar,
            permitido: true);
        await factory.SeedPermissionExceptionAsync(
            userId,
            Permissions.Modulos.VentasVentas,
            Permissions.Actions.Crear,
            permitido: false);

        var expected = new[]
        {
            "perm:Ventas.Ventas:Editar",
            "perm:Ventas.Ventas:Ver",
        };

        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = true,
        });

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "session@test.local",
            password = ProyectoCafeApiFactory.DefaultPassword,
        });
        login.EnsureSuccessStatusCode();
        using (var body = JsonDocument.Parse(await login.Content.ReadAsStringAsync()))
        {
            Assert.Equal(
                expected,
                ReadStrings(body.RootElement.GetProperty("user").GetProperty("permissions")));
        }

        var csrfToken = ProyectoCafeApiFactory.ReadCookie(login, "pc_csrf");
        Assert.False(string.IsNullOrWhiteSpace(csrfToken));
        client.DefaultRequestHeaders.TryAddWithoutValidation("X-CSRF", csrfToken);

        var refresh = await client.PostAsync("/api/v1/auth/refresh", content: null);
        refresh.EnsureSuccessStatusCode();
        using (var body = JsonDocument.Parse(await refresh.Content.ReadAsStringAsync()))
        {
            Assert.Equal(
                expected,
                ReadStrings(body.RootElement.GetProperty("user").GetProperty("permissions")));
        }

        var me = await client.GetAsync("/api/v1/auth/me");
        me.EnsureSuccessStatusCode();
        using (var body = JsonDocument.Parse(await me.Content.ReadAsStringAsync()))
        {
            Assert.Equal(expected, ReadStrings(body.RootElement.GetProperty("permissions")));
        }
    }

    private static string[] ReadStrings(JsonElement array) =>
        array.EnumerateArray().Select(item => item.GetString() ?? string.Empty).ToArray();

    private static (string Modulo, string Accion)[] ReadPermissionObjects(JsonElement array) =>
        array.EnumerateArray()
            .Select(item => (
                item.GetProperty("modulo").GetString() ?? string.Empty,
                item.GetProperty("accion").GetString() ?? string.Empty))
            .ToArray();

    private static (string Modulo, string Accion, bool Permitido)[] ReadExceptionObjects(JsonElement array) =>
        array.EnumerateArray()
            .Select(item => (
                item.GetProperty("modulo").GetString() ?? string.Empty,
                item.GetProperty("accion").GetString() ?? string.Empty,
                item.GetProperty("permitido").GetBoolean()))
            .ToArray();
}
