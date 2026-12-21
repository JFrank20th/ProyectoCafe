using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class AdministrationInvitationTests
{
    private const string InvitedPassword = "InvitedSecret123!";

    [Fact]
    public async Task InvitationLifecycle_CreateListCancel_AndNeverExposesTokenAfterCreation()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "inviter@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver),
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Crear),
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar));
        await factory.SeedRoleAsync(
            "Ventas",
            RolEstado.Activo,
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver));

        using var client = await factory.CreateAuthenticatedClientAsync("inviter@test.local");

        var before = DateTime.UtcNow;
        var create = await client.PostAsJsonAsync("/api/v1/admin/users/invitations", new
        {
            email = "Invited@Test.Local ",
            name = "Persona Invitada",
            roles = new[] { "Ventas" },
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

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        using var createdBody = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var created = createdBody.RootElement;
        var invitationId = created.GetProperty("invitacionId").GetInt32();
        var token = created.GetProperty("token").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.DoesNotContain('+', token!);
        Assert.DoesNotContain('/', token);
        Assert.DoesNotContain('=', token);
        Assert.Equal("invited@test.local", created.GetProperty("email").GetString());
        var expiraEn = created.GetProperty("expiraEn").GetDateTime();
        Assert.InRange(expiraEn, before.AddHours(71), DateTime.UtcNow.AddHours(73));

        var stored = await factory.GetInvitationAsync(invitationId);
        Assert.NotEqual(token, stored.TokenHash);
        Assert.Equal(64, stored.TokenHash.Length);
        Assert.Equal("invited@test.local", stored.Email);
        Assert.Equal("invited@test.local", stored.EmailNormalizado);
        Assert.Equal("Persona Invitada", stored.Nombre);
        Assert.Null(stored.UsadoEn);
        Assert.Null(stored.CanceladaEn);
        Assert.Null(stored.UsuarioId);
        Assert.Single(stored.Roles);
        var storedException = Assert.Single(stored.Permisos);
        Assert.Equal(Permissions.Modulos.VentasVentas, storedException.Modulo);
        Assert.Equal(Permissions.Actions.Crear, storedException.Accion);
        Assert.True(storedException.Permitido);

        var list = await client.GetAsync("/api/v1/admin/users/invitations");
        list.EnsureSuccessStatusCode();
        var listJson = await list.Content.ReadAsStringAsync();
        Assert.DoesNotContain(token!, listJson, StringComparison.Ordinal);
        Assert.DoesNotContain(stored.TokenHash, listJson, StringComparison.OrdinalIgnoreCase);
        using var listBody = JsonDocument.Parse(listJson);
        var listed = Assert.Single(
            listBody.RootElement.EnumerateArray(),
            item => item.GetProperty("invitacionId").GetInt32() == invitationId);
        Assert.Equal("invited@test.local", listed.GetProperty("email").GetString());
        Assert.Equal("Persona Invitada", listed.GetProperty("name").GetString());
        Assert.Equal(["Ventas"], ReadStrings(listed.GetProperty("roles")));
        Assert.Equal("Pendiente", listed.GetProperty("estado").GetString());
        Assert.Equal(JsonValueKind.Null, listed.GetProperty("usadoEn").ValueKind);
        Assert.False(listed.TryGetProperty("token", out _));

        var cancel = await client.DeleteAsync($"/api/v1/admin/users/invitations/{invitationId}");
        Assert.Equal(HttpStatusCode.NoContent, cancel.StatusCode);
        var canceled = await factory.GetInvitationAsync(invitationId);
        Assert.NotNull(canceled.CanceladaEn);
        Assert.Null(canceled.UsadoEn);

        var listAfterCancel = await client.GetAsync("/api/v1/admin/users/invitations");
        listAfterCancel.EnsureSuccessStatusCode();
        using var canceledBody = JsonDocument.Parse(await listAfterCancel.Content.ReadAsStringAsync());
        var canceledRow = Assert.Single(
            canceledBody.RootElement.EnumerateArray(),
            item => item.GetProperty("invitacionId").GetInt32() == invitationId);
        Assert.Equal("Cancelada", canceledRow.GetProperty("estado").GetString());

        var cancelAgain = await client.DeleteAsync($"/api/v1/admin/users/invitations/{invitationId}");
        Assert.Equal(HttpStatusCode.Conflict, cancelAgain.StatusCode);

        var missing = await client.DeleteAsync("/api/v1/admin/users/invitations/999999");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task InvitationEndpoints_RequireExpectedPermissions()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "viewer@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver));
        await factory.SeedUserWithPermissionsAsync(
            "creator@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Crear));
        await factory.SeedRoleAsync("Ventas", RolEstado.Activo);
        var targetId = await factory.SeedUserAsync("pending@test.local", UsuarioEstado.PendienteActivacion);

        using var anonymous = factory.CreateClient();
        var anonymousCreate = await anonymous.PostAsJsonAsync("/api/v1/admin/users/invitations", new
        {
            email = "anon@test.local",
            name = "Anon",
            roles = Array.Empty<string>(),
            excepciones = Array.Empty<object>(),
        });
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousCreate.StatusCode);

        using var viewerClient = await factory.CreateAuthenticatedClientAsync("viewer@test.local");
        var viewerCreate = await viewerClient.PostAsJsonAsync("/api/v1/admin/users/invitations", new
        {
            email = "viewer-created@test.local",
            name = "No permitido",
            roles = Array.Empty<string>(),
            excepciones = Array.Empty<object>(),
        });
        Assert.Equal(HttpStatusCode.Forbidden, viewerCreate.StatusCode);

        var viewerList = await viewerClient.GetAsync("/api/v1/admin/users/invitations");
        Assert.Equal(HttpStatusCode.OK, viewerList.StatusCode);

        var viewerCancel = await viewerClient.DeleteAsync("/api/v1/admin/users/invitations/1");
        Assert.Equal(HttpStatusCode.Forbidden, viewerCancel.StatusCode);

        var viewerActivate = await viewerClient.PostAsJsonAsync(
            $"/api/v1/admin/users/{targetId}/activate-with-access",
            new { roles = Array.Empty<string>(), excepciones = Array.Empty<object>() });
        Assert.Equal(HttpStatusCode.Forbidden, viewerActivate.StatusCode);

        using var creatorClient = await factory.CreateAuthenticatedClientAsync("creator@test.local");
        var creatorCreate = await creatorClient.PostAsJsonAsync("/api/v1/admin/users/invitations", new
        {
            email = "created@test.local",
            name = "Creado",
            roles = new[] { "Ventas" },
            excepciones = Array.Empty<object>(),
        });
        Assert.Equal(HttpStatusCode.Created, creatorCreate.StatusCode);

        var creatorList = await creatorClient.GetAsync("/api/v1/admin/users/invitations");
        Assert.Equal(HttpStatusCode.Forbidden, creatorList.StatusCode);
    }

    [Fact]
    public async Task CreateInvitation_ValidatesEmailNameRolesExceptionsAndPendingDuplicates()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "inviter@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Crear));
        await factory.SeedRoleAsync("Activo", RolEstado.Activo);
        await factory.SeedRoleAsync("Inactivo", RolEstado.Inactivo);
        await factory.SeedUserAsync("existing@test.local");

        using var client = await factory.CreateAuthenticatedClientAsync("inviter@test.local");

        var invalidBasics = await client.PostAsJsonAsync("/api/v1/admin/users/invitations", new
        {
            email = "no-es-email",
            name = "   ",
            roles = new[] { "Inactivo", "Desconocido" },
            excepciones = new[]
            {
                new { modulo = "Modulo.Inexistente", accion = Permissions.Actions.Ver, permitido = true },
            },
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidBasics.StatusCode);
        var basicsProblem = await invalidBasics.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(basicsProblem);
        Assert.True(basicsProblem!.Errors.ContainsKey("Email"));
        Assert.True(basicsProblem.Errors.ContainsKey("Name"));
        Assert.True(basicsProblem.Errors.ContainsKey("Roles"));
        Assert.True(basicsProblem.Errors.ContainsKey("Excepciones"));

        var duplicateExceptions = await client.PostAsJsonAsync("/api/v1/admin/users/invitations", new
        {
            email = "duplicate-exceptions@test.local",
            name = "Duplicadas",
            roles = new[] { "Activo" },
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
        Assert.Equal(HttpStatusCode.BadRequest, duplicateExceptions.StatusCode);
        var duplicateProblem = await duplicateExceptions.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(duplicateProblem);
        Assert.True(duplicateProblem!.Errors.ContainsKey("Excepciones"));

        var existing = await client.PostAsJsonAsync("/api/v1/admin/users/invitations", new
        {
            email = "existing@test.local",
            name = "Existente",
            roles = Array.Empty<string>(),
            excepciones = Array.Empty<object>(),
        });
        Assert.Equal(HttpStatusCode.BadRequest, existing.StatusCode);
        var existingProblem = await existing.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(existingProblem);
        Assert.True(existingProblem!.Errors.ContainsKey("Email"));

        var first = await client.PostAsJsonAsync("/api/v1/admin/users/invitations", new
        {
            email = "pending@test.local",
            name = "Pendiente",
            roles = new[] { "Activo" },
            excepciones = Array.Empty<object>(),
        });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        using var firstBody = JsonDocument.Parse(await first.Content.ReadAsStringAsync());
        var firstId = firstBody.RootElement.GetProperty("invitacionId").GetInt32();

        var duplicatePending = await client.PostAsJsonAsync("/api/v1/admin/users/invitations", new
        {
            email = "PENDING@test.local",
            name = "Otra",
            roles = Array.Empty<string>(),
            excepciones = Array.Empty<object>(),
        });
        Assert.Equal(HttpStatusCode.BadRequest, duplicatePending.StatusCode);

        await factory.SetInvitationExpirationAsync(firstId, DateTime.UtcNow.AddMinutes(-1));

        var afterExpired = await client.PostAsJsonAsync("/api/v1/admin/users/invitations", new
        {
            email = "pending@test.local",
            name = "Renovada",
            roles = Array.Empty<string>(),
            excepciones = Array.Empty<object>(),
        });
        Assert.Equal(HttpStatusCode.Created, afterExpired.StatusCode);
    }

    [Fact]
    public async Task AcceptInvitation_CreatesActiveUserWithAccess_AndAllowsSubsequentLogin()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "inviter@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver),
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Crear));
        await factory.SeedRoleAsync(
            "Ventas",
            RolEstado.Activo,
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear));

        using var adminClient = await factory.CreateAuthenticatedClientAsync("inviter@test.local");
        var create = await adminClient.PostAsJsonAsync("/api/v1/admin/users/invitations", new
        {
            email = "new.user@test.local",
            name = "Nuevo Usuario",
            roles = new[] { "Ventas" },
            excepciones = new[]
            {
                new
                {
                    modulo = Permissions.Modulos.VentasVentas,
                    accion = Permissions.Actions.Crear,
                    permitido = false,
                },
                new
                {
                    modulo = Permissions.Modulos.VentasVentas,
                    accion = Permissions.Actions.Editar,
                    permitido = true,
                },
            },
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        using var createdBody = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var invitationId = createdBody.RootElement.GetProperty("invitacionId").GetInt32();
        var token = createdBody.RootElement.GetProperty("token").GetString()!;

        using var publicClient = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = true,
        });

        var info = await publicClient.GetAsync($"/api/v1/auth/invitations/{token}");
        info.EnsureSuccessStatusCode();
        using (var infoBody = JsonDocument.Parse(await info.Content.ReadAsStringAsync()))
        {
            Assert.Equal("new.user@test.local", infoBody.RootElement.GetProperty("email").GetString());
            Assert.Equal("Nuevo Usuario", infoBody.RootElement.GetProperty("name").GetString());
            Assert.True(infoBody.RootElement.TryGetProperty("expiraEn", out _));
            Assert.False(infoBody.RootElement.TryGetProperty("token", out _));
        }

        var accept = await publicClient.PostAsJsonAsync($"/api/v1/auth/invitations/{token}/accept", new
        {
            password = InvitedPassword,
        });
        Assert.Equal(HttpStatusCode.OK, accept.StatusCode);
        Assert.False(accept.Headers.Contains("Set-Cookie"));
        using (var acceptBody = JsonDocument.Parse(await accept.Content.ReadAsStringAsync()))
        {
            Assert.False(string.IsNullOrWhiteSpace(acceptBody.RootElement.GetProperty("message").GetString()));
        }

        var user = await factory.FindUserByEmailAsync("new.user@test.local");
        Assert.NotNull(user);
        Assert.Equal(UsuarioEstado.Activo, user!.Estado);
        Assert.Equal("Nuevo Usuario", user.Nombre);
        Assert.Equal(["Ventas"], await factory.GetUserRolesAsync(user.UsuarioId));
        Assert.Equal(
            [
                (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear, false),
                (Permissions.Modulos.VentasVentas, Permissions.Actions.Editar, true),
            ],
            await factory.GetPermissionExceptionsAsync(user.UsuarioId));

        var storedInvitation = await factory.GetInvitationAsync(invitationId);
        Assert.Equal(user.UsuarioId, storedInvitation.UsuarioId);
        Assert.NotNull(storedInvitation.UsadoEn);

        var reuseInfo = await publicClient.GetAsync($"/api/v1/auth/invitations/{token}");
        Assert.Equal(HttpStatusCode.NotFound, reuseInfo.StatusCode);
        var reuseAccept = await publicClient.PostAsJsonAsync($"/api/v1/auth/invitations/{token}/accept", new
        {
            password = InvitedPassword,
        });
        Assert.Equal(HttpStatusCode.NotFound, reuseAccept.StatusCode);

        using var loginClient = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = true,
        });
        var login = await loginClient.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "new.user@test.local",
            password = InvitedPassword,
        });
        login.EnsureSuccessStatusCode();
        using var loginBody = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var userInfo = loginBody.RootElement.GetProperty("user");
        Assert.Equal(["Ventas"], ReadStrings(userInfo.GetProperty("roles")));
        Assert.Equal(
            ["perm:Ventas.Ventas:Editar", "perm:Ventas.Ventas:Ver"],
            ReadStrings(userInfo.GetProperty("permissions")));

        var me = await loginClient.GetAsync("/api/v1/auth/me");
        me.EnsureSuccessStatusCode();
        using var meBody = JsonDocument.Parse(await me.Content.ReadAsStringAsync());
        Assert.Equal(
            ["perm:Ventas.Ventas:Editar", "perm:Ventas.Ventas:Ver"],
            ReadStrings(meBody.RootElement.GetProperty("permissions")));
    }

    [Fact]
    public async Task PublicInvitationEndpoints_ReturnNotFoundForExpiredCanceledUsedAndUnknownTokens()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "inviter@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver),
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Crear),
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar));
        await factory.SeedRoleAsync("Ventas", RolEstado.Activo);

        using var adminClient = await factory.CreateAuthenticatedClientAsync("inviter@test.local");
        using var publicClient = factory.CreateClient();

        var unknownGet = await publicClient.GetAsync("/api/v1/auth/invitations/token-inexistente");
        Assert.Equal(HttpStatusCode.NotFound, unknownGet.StatusCode);
        var unknownAccept = await publicClient.PostAsJsonAsync(
            "/api/v1/auth/invitations/token-inexistente/accept",
            new { password = InvitedPassword });
        Assert.Equal(HttpStatusCode.NotFound, unknownAccept.StatusCode);

        var (expiredId, expiredToken) = await CreateInvitationAsync(
            adminClient,
            "expired@test.local",
            "Expirada");
        await factory.SetInvitationExpirationAsync(expiredId, DateTime.UtcNow.AddMinutes(-5));

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await publicClient.GetAsync($"/api/v1/auth/invitations/{expiredToken}")).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await publicClient.PostAsJsonAsync(
                $"/api/v1/auth/invitations/{expiredToken}/accept",
                new { password = InvitedPassword })).StatusCode);

        var (canceledId, canceledToken) = await CreateInvitationAsync(
            adminClient,
            "canceled@test.local",
            "Cancelada");
        var cancel = await adminClient.DeleteAsync($"/api/v1/admin/users/invitations/{canceledId}");
        Assert.Equal(HttpStatusCode.NoContent, cancel.StatusCode);

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await publicClient.GetAsync($"/api/v1/auth/invitations/{canceledToken}")).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await publicClient.PostAsJsonAsync(
                $"/api/v1/auth/invitations/{canceledToken}/accept",
                new { password = InvitedPassword })).StatusCode);

        var (usedId, usedToken) = await CreateInvitationAsync(adminClient, "used@test.local", "Usada");
        var accept = await publicClient.PostAsJsonAsync(
            $"/api/v1/auth/invitations/{usedToken}/accept",
            new { password = InvitedPassword });
        Assert.Equal(HttpStatusCode.OK, accept.StatusCode);

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await publicClient.GetAsync($"/api/v1/auth/invitations/{usedToken}")).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await publicClient.PostAsJsonAsync(
                $"/api/v1/auth/invitations/{usedToken}/accept",
                new { password = InvitedPassword })).StatusCode);

        var list = await adminClient.GetAsync("/api/v1/admin/users/invitations");
        list.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await list.Content.ReadAsStringAsync());
        var rows = body.RootElement.EnumerateArray().ToArray();
        Assert.Equal(
            "Expirada",
            Assert.Single(rows, r => r.GetProperty("invitacionId").GetInt32() == expiredId)
                .GetProperty("estado").GetString());
        Assert.Equal(
            "Cancelada",
            Assert.Single(rows, r => r.GetProperty("invitacionId").GetInt32() == canceledId)
                .GetProperty("estado").GetString());
        var usedRow = Assert.Single(rows, r => r.GetProperty("invitacionId").GetInt32() == usedId);
        Assert.Equal("Aceptada", usedRow.GetProperty("estado").GetString());
        Assert.NotEqual(JsonValueKind.Null, usedRow.GetProperty("usadoEn").ValueKind);
    }

    [Fact]
    public async Task AcceptInvitation_WithInvalidPassword_ReturnsValidationAndDoesNotConsumeInvitation()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "inviter@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Crear));
        await factory.SeedRoleAsync("Ventas", RolEstado.Activo);

        using var adminClient = await factory.CreateAuthenticatedClientAsync("inviter@test.local");
        var (invitationId, token) = await CreateInvitationAsync(
            adminClient,
            "password@test.local",
            "Password");
        using var publicClient = factory.CreateClient();

        foreach (var invalidPassword in new[] { "", "   ", "short", new string('p', 101) })
        {
            var response = await publicClient.PostAsJsonAsync(
                $"/api/v1/auth/invitations/{token}/accept",
                new { password = invalidPassword });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
            Assert.NotNull(problem);
            Assert.True(problem!.Errors.ContainsKey("Password"));
        }

        var stored = await factory.GetInvitationAsync(invitationId);
        Assert.Null(stored.UsadoEn);
        Assert.Null(stored.UsuarioId);
        Assert.Null(await factory.FindUserByEmailAsync("password@test.local"));

        var accept = await publicClient.PostAsJsonAsync(
            $"/api/v1/auth/invitations/{token}/accept",
            new { password = InvitedPassword });
        Assert.Equal(HttpStatusCode.OK, accept.StatusCode);
    }

    [Fact]
    public async Task AcceptInvitation_WhenEmailBecomesTaken_ReturnsConflictAndDoesNotConsumeInvitation()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "inviter@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Crear));
        await factory.SeedRoleAsync("Ventas", RolEstado.Activo);

        using var adminClient = await factory.CreateAuthenticatedClientAsync("inviter@test.local");
        var (invitationId, token) = await CreateInvitationAsync(
            adminClient,
            "taken@test.local",
            "Tomado");
        await factory.SeedUserAsync("taken@test.local");

        using var publicClient = factory.CreateClient();
        var accept = await publicClient.PostAsJsonAsync(
            $"/api/v1/auth/invitations/{token}/accept",
            new { password = InvitedPassword });

        Assert.Equal(HttpStatusCode.Conflict, accept.StatusCode);
        var stored = await factory.GetInvitationAsync(invitationId);
        Assert.Null(stored.UsadoEn);
        Assert.Null(stored.UsuarioId);
    }

    [Fact]
    public async Task AcceptInvitation_WhenRoleWasInactivated_ReturnsConflictWithoutConsumingInvitation()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "inviter@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Crear));
        var roleId = await factory.SeedRoleAsync("Temporal", RolEstado.Activo);

        using var adminClient = await factory.CreateAuthenticatedClientAsync("inviter@test.local");
        var create = await adminClient.PostAsJsonAsync("/api/v1/admin/users/invitations", new
        {
            email = "inactive-role@test.local",
            name = "Rol Inactivo",
            roles = new[] { "Temporal" },
            excepciones = Array.Empty<object>(),
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        using var body = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var invitationId = body.RootElement.GetProperty("invitacionId").GetInt32();
        var token = body.RootElement.GetProperty("token").GetString()!;

        await factory.SetRoleStateAsync(roleId, RolEstado.Inactivo);

        using var publicClient = factory.CreateClient();
        var rejected = await publicClient.PostAsJsonAsync(
            $"/api/v1/auth/invitations/{token}/accept",
            new { password = InvitedPassword });
        Assert.Equal(HttpStatusCode.Conflict, rejected.StatusCode);

        var stored = await factory.GetInvitationAsync(invitationId);
        Assert.Null(stored.UsadoEn);
        Assert.Null(stored.UsuarioId);
        Assert.Null(await factory.FindUserByEmailAsync("inactive-role@test.local"));

        await factory.SetRoleStateAsync(roleId, RolEstado.Activo);
        var accepted = await publicClient.PostAsJsonAsync(
            $"/api/v1/auth/invitations/{token}/accept",
            new { password = InvitedPassword });
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
    }

    [Fact]
    public async Task AcceptInvitation_WhenPreconfiguredPermissionLeavesCatalog_ReturnsConflictWithoutConsumingInvitation()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "inviter@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Crear));

        using var adminClient = await factory.CreateAuthenticatedClientAsync("inviter@test.local");
        var create = await adminClient.PostAsJsonAsync("/api/v1/admin/users/invitations", new
        {
            email = "stale-permission@test.local",
            name = "Permiso Retirado",
            roles = Array.Empty<string>(),
            excepciones = new[]
            {
                new
                {
                    modulo = Permissions.Modulos.VentasVentas,
                    accion = Permissions.Actions.Ver,
                    permitido = true,
                },
            },
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        using var body = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var invitationId = body.RootElement.GetProperty("invitacionId").GetInt32();
        var token = body.RootElement.GetProperty("token").GetString()!;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var invitation = await db.InvitacionesUsuarios
                .Include(i => i.Permisos)
                .SingleAsync(i => i.InvitacionUsuarioId == invitationId);
            db.InvitacionesUsuariosPermisos.RemoveRange(invitation.Permisos);
            db.InvitacionesUsuariosPermisos.Add(new InvitacionUsuarioPermiso
            {
                InvitacionUsuarioId = invitationId,
                Modulo = "Modulo.Inexistente",
                Accion = Permissions.Actions.Ver,
                Permitido = true,
            });
            await db.SaveChangesAsync();
        }

        using var publicClient = factory.CreateClient();
        var rejected = await publicClient.PostAsJsonAsync(
            $"/api/v1/auth/invitations/{token}/accept",
            new { password = InvitedPassword });
        Assert.Equal(HttpStatusCode.Conflict, rejected.StatusCode);

        var stored = await factory.GetInvitationAsync(invitationId);
        Assert.Null(stored.UsadoEn);
        Assert.Null(stored.UsuarioId);
        Assert.Null(await factory.FindUserByEmailAsync("stale-permission@test.local"));
    }

    [Fact]
    public async Task ActivateWithAccess_ActivatesPendingUserAndSavesAccessAtomically()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "editor@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar));
        await factory.SeedRoleAsync("Operador", RolEstado.Activo);
        await factory.SeedRoleAsync("Existente", RolEstado.Activo);
        var targetId = await factory.SeedUserAsync("pending@test.local", UsuarioEstado.PendienteActivacion);
        await factory.SeedPermissionExceptionAsync(
            targetId,
            Permissions.Modulos.VentasVentas,
            Permissions.Actions.Ver,
            permitido: true);

        using var client = await factory.CreateAuthenticatedClientAsync("editor@test.local");

        var invalid = await client.PostAsJsonAsync($"/api/v1/admin/users/{targetId}/activate-with-access", new
        {
            roles = new[] { "Operador", "RolInexistente" },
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
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        var stillPending = await factory.GetUserAsync(targetId);
        Assert.Equal(UsuarioEstado.PendienteActivacion, stillPending.Estado);
        Assert.Empty(await factory.GetUserRolesAsync(targetId));
        Assert.Equal(
            [(Permissions.Modulos.VentasVentas, Permissions.Actions.Ver, true)],
            await factory.GetPermissionExceptionsAsync(targetId));

        var activate = await client.PostAsJsonAsync($"/api/v1/admin/users/{targetId}/activate-with-access", new
        {
            roles = new[] { "Operador" },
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
        Assert.Equal(HttpStatusCode.NoContent, activate.StatusCode);

        var activated = await factory.GetUserAsync(targetId);
        Assert.Equal(UsuarioEstado.Activo, activated.Estado);
        Assert.Equal(["Operador"], await factory.GetUserRolesAsync(targetId));
        Assert.Equal(
            [(Permissions.Modulos.VentasVentas, Permissions.Actions.Crear, true)],
            await factory.GetPermissionExceptionsAsync(targetId));

        var secondActivation = await client.PostAsJsonAsync(
            $"/api/v1/admin/users/{targetId}/activate-with-access",
            new
            {
                roles = new[] { "Existente" },
                excepciones = Array.Empty<object>(),
            });
        Assert.Equal(HttpStatusCode.Conflict, secondActivation.StatusCode);
        Assert.Equal(["Operador"], await factory.GetUserRolesAsync(targetId));

        var deletedId = await factory.SeedUserAsync("deleted@test.local", UsuarioEstado.Eliminado);
        var deleted = await client.PostAsJsonAsync($"/api/v1/admin/users/{deletedId}/activate-with-access", new
        {
            roles = Array.Empty<string>(),
            excepciones = Array.Empty<object>(),
        });
        Assert.Equal(HttpStatusCode.Conflict, deleted.StatusCode);

        var missing = await client.PostAsJsonAsync("/api/v1/admin/users/999999/activate-with-access", new
        {
            roles = Array.Empty<string>(),
            excepciones = Array.Empty<object>(),
        });
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    private static async Task<(int InvitationId, string Token)> CreateInvitationAsync(
        HttpClient adminClient,
        string email,
        string name)
    {
        var response = await adminClient.PostAsJsonAsync("/api/v1/admin/users/invitations", new
        {
            email,
            name,
            roles = new[] { "Ventas" },
            excepciones = Array.Empty<object>(),
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return (
            body.RootElement.GetProperty("invitacionId").GetInt32(),
            body.RootElement.GetProperty("token").GetString()!);
    }

    private static string[] ReadStrings(JsonElement array) =>
        array.EnumerateArray().Select(item => item.GetString() ?? string.Empty).ToArray();
}
