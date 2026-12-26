using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Abstractions.Security;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Infrastructure.Repositories;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class AdministrationAccessAuditReviewTests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    public AdministrationAccessAuditReviewTests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }
    [Fact]
    public async Task AccessMutations_RecordAuditInSameFlow_WithActorSnapshotsAndWithoutSecrets()
    {
        var factory = Factory;
        var adminId = await factory.SeedUserWithPermissionsAsync(
            "admin@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver),
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Crear),
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar),
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Eliminar),
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Ver),
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Crear),
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Editar),
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Eliminar),
            (Permissions.Modulos.AdministracionPermisos, Permissions.Actions.Ver),
            (Permissions.Modulos.AdministracionPermisos, Permissions.Actions.Editar));
        await factory.SeedRoleAsync(
            "Operador",
            RolEstado.Activo,
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver));
        var targetId = await factory.SeedUserAsync("target@test.local", UsuarioEstado.PendienteActivacion);

        using var client = await factory.CreateAuthenticatedClientAsync("admin@test.local");

        var createRole = await client.PostAsJsonAsync("/api/v1/admin/roles", new
        {
            nombre = "Soporte",
            descripcion = "Rol de soporte",
        });
        Assert.Equal(HttpStatusCode.Created, createRole.StatusCode);
        var roleId = await ReadRoleIdAsync(createRole);

        var updateRole = await client.PutAsJsonAsync($"/api/v1/admin/roles/{roleId}", new
        {
            nombre = "Soporte Nivel 2",
            descripcion = "Rol de soporte actualizado",
            estado = RolEstado.Activo,
        });
        Assert.Equal(HttpStatusCode.NoContent, updateRole.StatusCode);

        var updatePermissions = await client.PutAsJsonAsync(
            $"/api/v1/admin/roles/{roleId}/permissions",
            new
            {
                permissions = new[]
                {
                    new
                    {
                        modulo = Permissions.Modulos.VentasVentas,
                        accion = Permissions.Actions.Ver,
                    },
                },
            });
        Assert.Equal(HttpStatusCode.NoContent, updatePermissions.StatusCode);

        var duplicateRole = await client.PostAsJsonAsync($"/api/v1/admin/roles/{roleId}/duplicate", new
        {
            nombre = "Soporte Copia",
            descripcion = "Copia de soporte",
        });
        Assert.Equal(HttpStatusCode.Created, duplicateRole.StatusCode);

        var deleteRole = await client.DeleteAsync($"/api/v1/admin/roles/{roleId}");
        Assert.Equal(HttpStatusCode.NoContent, deleteRole.StatusCode);

        var updateRoles = await client.PutAsJsonAsync($"/api/v1/admin/users/{targetId}/roles", new
        {
            roles = new[] { "Operador" },
        });
        Assert.Equal(HttpStatusCode.NoContent, updateRoles.StatusCode);

        var updateAccess = await client.PutAsJsonAsync($"/api/v1/admin/users/{targetId}/access", new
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
        Assert.Equal(HttpStatusCode.NoContent, updateAccess.StatusCode);

        var activateWithAccess = await client.PostAsJsonAsync(
            $"/api/v1/admin/users/{targetId}/activate-with-access",
            new
            {
                roles = new[] { "Operador" },
                excepciones = new[]
                {
                    new
                    {
                        modulo = Permissions.Modulos.VentasVentas,
                        accion = Permissions.Actions.Editar,
                        permitido = true,
                    },
                },
            });
        Assert.Equal(HttpStatusCode.NoContent, activateWithAccess.StatusCode);

        var deactivate = await client.PostAsync(
            $"/api/v1/admin/users/{targetId}/deactivate",
            content: null);
        Assert.Equal(HttpStatusCode.NoContent, deactivate.StatusCode);

        var activate = await client.PostAsync(
            $"/api/v1/admin/users/{targetId}/activate",
            content: null);
        Assert.Equal(HttpStatusCode.NoContent, activate.StatusCode);

        var createInvitation = await client.PostAsJsonAsync("/api/v1/admin/users/invitations", new
        {
            email = "invitada@test.local",
            name = "Persona Invitada",
            roles = new[] { "Operador" },
            excepciones = new[]
            {
                new
                {
                    modulo = Permissions.Modulos.VentasVentas,
                    accion = Permissions.Actions.Crear,
                    permitido = false,
                },
            },
        });
        Assert.Equal(HttpStatusCode.Created, createInvitation.StatusCode);
        using var invitationJson = JsonDocument.Parse(await createInvitation.Content.ReadAsStringAsync());
        var invitationId = invitationJson.RootElement.GetProperty("invitacionId").GetInt32();
        var invitationToken = invitationJson.RootElement.GetProperty("token").GetString()!;
        var storedInvitation = await factory.GetInvitationAsync(invitationId);

        var cancelInvitation = await client.DeleteAsync(
            $"/api/v1/admin/users/invitations/{invitationId}");
        Assert.Equal(HttpStatusCode.NoContent, cancelInvitation.StatusCode);

        var deleteUser = await client.DeleteAsync($"/api/v1/admin/users/{targetId}");
        Assert.Equal(HttpStatusCode.NoContent, deleteUser.StatusCode);

        var audits = await LoadAuditsAsync(factory);
        var actions = audits.Select(a => a.Accion).ToArray();

        foreach (var expected in new[]
        {
            "RolCreado",
            "RolEditado",
            "RolPermisosActualizados",
            "RolDuplicado",
            "RolEliminado",
            "UsuarioRolesActualizados",
            "UsuarioAccesoActualizado",
            "UsuarioActivadoConAcceso",
            "UsuarioDesactivado",
            "UsuarioActivado",
            "UsuarioEliminado",
            "InvitacionCreada",
            "InvitacionCancelada",
        })
        {
            Assert.Contains(expected, actions);
        }

        Assert.All(audits, audit =>
        {
            Assert.Equal(adminId, audit.ActorUsuarioId);
            Assert.False(string.IsNullOrWhiteSpace(audit.Entidad));
            Assert.False(string.IsNullOrWhiteSpace(audit.Resumen));
            Assert.True(audit.EntidadId is not null && audit.EntidadId.Length > 0);
        });

        var roleEdit = Assert.Single(audits, a => a.Accion == "RolEditado");
        Assert.NotNull(roleEdit.DatosAntes);
        Assert.NotNull(roleEdit.DatosDespues);
        Assert.Contains("Soporte", roleEdit.DatosAntes, StringComparison.Ordinal);
        Assert.Contains("Soporte Nivel 2", roleEdit.DatosDespues, StringComparison.Ordinal);

        var permissionEdit = Assert.Single(audits, a => a.Accion == "RolPermisosActualizados");
        Assert.NotNull(permissionEdit.DatosAntes);
        Assert.NotNull(permissionEdit.DatosDespues);
        Assert.Contains(Permissions.Modulos.VentasVentas, permissionEdit.DatosDespues, StringComparison.Ordinal);

        var duplicated = Assert.Single(audits, a => a.Accion == "RolDuplicado");
        Assert.Contains("Soporte", duplicated.DatosAntes, StringComparison.Ordinal);
        Assert.Contains("Soporte Copia", duplicated.DatosDespues, StringComparison.Ordinal);

        var userRoles = Assert.Single(audits, a => a.Accion == "UsuarioRolesActualizados");
        Assert.Contains("Operador", userRoles.DatosDespues, StringComparison.Ordinal);

        var userAccess = Assert.Single(audits, a => a.Accion == "UsuarioAccesoActualizado");
        Assert.NotNull(userAccess.DatosAntes);
        Assert.NotNull(userAccess.DatosDespues);
        Assert.Contains("Operador", userAccess.DatosDespues, StringComparison.Ordinal);

        var serializedAudit = JsonSerializer.Serialize(audits);
        Assert.DoesNotContain(invitationToken, serializedAudit, StringComparison.Ordinal);
        Assert.DoesNotContain(storedInvitation.TokenHash, serializedAudit, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(ProyectoCafeApiFactory.DefaultPassword, serializedAudit, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AcceptInvitation_RecordsAuditWithNewUserActor_AndNoSecrets()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync(
            "inviter@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Crear));
        await factory.SeedRoleAsync("Ventas", RolEstado.Activo);

        using var adminClient = await factory.CreateAuthenticatedClientAsync("inviter@test.local");
        const string password = "InvitedSecret123!";
        var create = await adminClient.PostAsJsonAsync("/api/v1/admin/users/invitations", new
        {
            email = "accepted@test.local",
            name = "Acepta Invitacion",
            roles = new[] { "Ventas" },
            excepciones = Array.Empty<object>(),
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        using var created = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var token = created.RootElement.GetProperty("token").GetString()!;

        using var publicClient = factory.CreateClient();
        var accept = await publicClient.PostAsJsonAsync(
            $"/api/v1/auth/invitations/{token}/accept",
            new { password });
        Assert.Equal(HttpStatusCode.OK, accept.StatusCode);

        var acceptedUser = await factory.FindUserByEmailAsync("accepted@test.local");
        Assert.NotNull(acceptedUser);

        var audits = await LoadAuditsAsync(factory);
        var accepted = Assert.Single(audits, a => a.Accion == "InvitacionAceptada");
        Assert.Equal(acceptedUser!.UsuarioId, accepted.ActorUsuarioId);
        Assert.Equal("InvitacionUsuario", accepted.Entidad);
        Assert.Contains("accepted@test.local", accepted.Resumen, StringComparison.Ordinal);
        Assert.DoesNotContain(password, accepted.DatosAntes ?? string.Empty, StringComparison.Ordinal);
        Assert.DoesNotContain(password, accepted.DatosDespues ?? string.Empty, StringComparison.Ordinal);
        Assert.DoesNotContain(token, accepted.DatosDespues ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SyncPermissionCatalog_CreatesReviewedBaseline_ThenFlagsOnlyMissingKeys()
    {
        await using var db = CreateInMemoryDbContext();
        var store = new SecurityBootstrapStore(db);
        var firstTime = new DateTime(2026, 1, 10, 9, 0, 0, DateTimeKind.Utc);

        SecurityPermission[] initial =
        [
            new("Ventas.Ventas", "Ver"),
            new("Inventario.Lotes", "Ver"),
        ];

        await store.SyncPermissionCatalogAsync(initial, CancellationToken.None);

        var baseline = await db.PermisosCatalogo.AsNoTracking().ToListAsync();
        Assert.Equal(2, baseline.Count);
        Assert.All(baseline, row =>
        {
            Assert.NotNull(row.RevisadoEn);
            Assert.True(row.DetectadoEn >= firstTime.AddDays(-100));
        });

        var baselineReviewed = baseline.ToDictionary(
            p => $"{p.Modulo}:{p.Accion}",
            p => p.RevisadoEn,
            StringComparer.OrdinalIgnoreCase);

        SecurityPermission[] withNewKey =
        [
            new("Ventas.Ventas", "Ver"),
            new("Inventario.Lotes", "Ver"),
            new("Ventas.Ventas", "Crear"),
        ];

        await store.SyncPermissionCatalogAsync(withNewKey, CancellationToken.None);

        var afterNew = await db.PermisosCatalogo.AsNoTracking().ToListAsync();
        Assert.Equal(3, afterNew.Count);
        var newRow = Assert.Single(afterNew, p => p.Accion == "Crear");
        Assert.Null(newRow.RevisadoEn);
        foreach (var key in baselineReviewed.Keys)
        {
            var row = Assert.Single(
                afterNew,
                p => string.Equals($"{p.Modulo}:{p.Accion}", key, StringComparison.OrdinalIgnoreCase));
            Assert.Equal(baselineReviewed[key], row.RevisadoEn);
        }

        // Una clave retirada del catálogo no se elimina de la tabla.
        await store.SyncPermissionCatalogAsync(
            [new("Ventas.Ventas", "Ver"), new("Ventas.Ventas", "Crear")],
            CancellationToken.None);

        var afterRetirement = await db.PermisosCatalogo.AsNoTracking().ToListAsync();
        Assert.Equal(3, afterRetirement.Count);
        Assert.Contains(afterRetirement, p => p.Modulo == "Inventario.Lotes" && p.Accion == "Ver");

        // La sincronización es idempotente y no altera revisiones existentes.
        await store.SyncPermissionCatalogAsync(withNewKey, CancellationToken.None);
        var afterRepeat = await db.PermisosCatalogo.AsNoTracking().ToListAsync();
        Assert.Equal(3, afterRepeat.Count);
        Assert.Null(Assert.Single(afterRepeat, p => p.Accion == "Crear").RevisadoEn);
    }

    [Fact]
    public async Task Bootstrap_SeedsCatalogBaselineAndDetectsNewPermissionWithoutDeletingRetired()
    {
        var factory = Factory;
        using var client = factory.CreateClient();
        var service = CreateBootstrapService(factory);

        await service.StartAsync(CancellationToken.None);

        var catalog = factory.Services.GetRequiredService<IPermissionCatalog>().GetCatalog();
        var total = catalog.Sum(module => module.Acciones.Count);
        var firstRows = await LoadCatalogPermissionsAsync(factory);
        Assert.Equal(total, firstRows.Count);
        Assert.All(firstRows, row => Assert.NotNull(row.RevisadoEn));

        var removedKey = catalog[0];
        var removedAction = removedKey.Acciones[0];
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var removed = await db.PermisosCatalogo.SingleAsync(
                p => p.Modulo == removedKey.Modulo && p.Accion == removedAction);
            db.PermisosCatalogo.Remove(removed);
            db.PermisosCatalogo.Add(new PermisoCatalogo
            {
                Modulo = "Modulo.Retirado",
                Accion = "Ver",
                DetectadoEn = DateTime.UtcNow.AddDays(-1),
                RevisadoEn = null,
            });
            await db.SaveChangesAsync();
        }

        await service.StartAsync(CancellationToken.None);

        var secondRows = await LoadCatalogPermissionsAsync(factory);
        Assert.Equal(total + 1, secondRows.Count);
        var reinserted = Assert.Single(
            secondRows,
            p => p.Modulo == removedKey.Modulo && p.Accion == removedAction);
        Assert.Null(reinserted.RevisadoEn);
        var retired = Assert.Single(secondRows, p => p.Modulo == "Modulo.Retirado");
        Assert.Null(retired.RevisadoEn);

        await service.StartAsync(CancellationToken.None);
        Assert.Equal(total + 1, (await LoadCatalogPermissionsAsync(factory)).Count);
    }

    [Fact]
    public async Task ReviewEndpoints_RequireExpectedPermissions()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync(
            "viewer@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver));
        await factory.SeedUserWithPermissionsAsync(
            "permissions-editor@test.local",
            (Permissions.Modulos.AdministracionPermisos, Permissions.Actions.Editar));

        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/v1/admin/access/review")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await anonymous.PostAsync("/api/v1/admin/permissions/catalog/review", content: null)).StatusCode);

        using var viewer = await factory.CreateAuthenticatedClientAsync("viewer@test.local");
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync("/api/v1/admin/access/review")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await viewer.PostAsync("/api/v1/admin/permissions/catalog/review", content: null)).StatusCode);

        using var editor = await factory.CreateAuthenticatedClientAsync("permissions-editor@test.local");
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await editor.GetAsync("/api/v1/admin/access/review")).StatusCode);
        var review = await editor.PostAsync("/api/v1/admin/permissions/catalog/review", content: null);
        Assert.Equal(HttpStatusCode.OK, review.StatusCode);
        using var body = JsonDocument.Parse(await review.Content.ReadAsStringAsync());
        Assert.Equal(0, body.RootElement.GetProperty("actualizados").GetInt32());
    }

    [Fact]
    public async Task AccessReviewEndpoint_ReturnsSummaryListsNewPermissionsAndRecentChanges()
    {
        var factory = Factory;
        var viewerId = await factory.SeedUserWithPermissionsAsync(
            "reviewer@test.local",
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver),
            (Permissions.Modulos.AdministracionPermisos, Permissions.Actions.Editar));

        var activeRoleWithUser = await factory.SeedRoleAsync("Activo Con Usuario", RolEstado.Activo);
        var activeRoleWithoutUsers = await factory.SeedPredefinedRoleAsync(
            "Rol Base Vacio",
            RolEstado.Activo);
        await factory.SeedRoleAsync("Rol Inactivo", RolEstado.Inactivo);
        await factory.SeedRoleAsync("Rol Eliminado", RolEstado.Eliminado);

        var userWithoutRoleId = await factory.SeedUserAsync("sinrol@test.local", UsuarioEstado.Activo);
        var userWithRoleId = await factory.SeedUserAsync(
            "conrol@test.local",
            UsuarioEstado.Activo,
            roles: ["Activo Con Usuario"]);
        await factory.SeedUserAsync("inactivo@test.local", UsuarioEstado.Inactivo);
        await factory.SeedUserAsync("pendiente@test.local", UsuarioEstado.PendienteActivacion);
        var userWithAdjustmentsId = await factory.SeedUserAsync(
            "ajustes@test.local",
            UsuarioEstado.Activo,
            roles: ["Activo Con Usuario"]);
        await factory.SeedPermissionExceptionAsync(
            userWithAdjustmentsId,
            Permissions.Modulos.VentasVentas,
            Permissions.Actions.Crear,
            permitido: true);
        await factory.SeedPermissionExceptionAsync(
            userWithAdjustmentsId,
            Permissions.Modulos.VentasVentas,
            Permissions.Actions.Editar,
            permitido: false);
        await factory.SeedPermissionExceptionAsync(
            userWithoutRoleId,
            Permissions.Modulos.VentasVentas,
            Permissions.Actions.Ver,
            permitido: true);

        Assert.NotEqual(0, activeRoleWithUser);
        Assert.NotEqual(0, activeRoleWithoutUsers);
        Assert.NotEqual(0, userWithRoleId);

        var catalog = factory.Services.GetRequiredService<IPermissionCatalog>().GetCatalog();
        var newPermission = (Modulo: catalog[0].Modulo, Accion: catalog[0].Acciones[0]);
        var reviewedPermission = (Modulo: catalog[1].Modulo, Accion: catalog[1].Acciones[0]);
        var detectedAt = new DateTime(2026, 1, 5, 10, 0, 0, DateTimeKind.Utc);

        var baseTime = DateTime.UtcNow.AddDays(-1);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            db.PermisosCatalogo.AddRange(
                new PermisoCatalogo
                {
                    Modulo = newPermission.Modulo,
                    Accion = newPermission.Accion,
                    DetectadoEn = detectedAt,
                    RevisadoEn = null,
                },
                new PermisoCatalogo
                {
                    Modulo = reviewedPermission.Modulo,
                    Accion = reviewedPermission.Accion,
                    DetectadoEn = detectedAt.AddDays(-1),
                    RevisadoEn = detectedAt.AddDays(-1),
                },
                new PermisoCatalogo
                {
                    Modulo = "Modulo.Retirado",
                    Accion = "Ver",
                    DetectadoEn = detectedAt,
                    RevisadoEn = null,
                });

            for (var i = 1; i <= 30; i++)
            {
                db.AuditoriaAccesos.Add(new AuditoriaAcceso
                {
                    ActorUsuarioId = i == 30 ? viewerId : null,
                    Accion = $"Evento-{i:00}",
                    Entidad = "Prueba",
                    EntidadId = i.ToString(),
                    Resumen = $"Evento número {i}",
                    CreadoEn = baseTime.AddMinutes(i),
                });
            }

            await db.SaveChangesAsync();
        }

        using var viewer = await factory.CreateAuthenticatedClientAsync("reviewer@test.local");
        var response = await viewer.GetAsync("/api/v1/admin/access/review");
        response.EnsureSuccessStatusCode();

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;
        var summary = root.GetProperty("resumen");
        Assert.Equal(4, summary.GetProperty("usuariosActivos").GetInt32());
        Assert.Equal(3, summary.GetProperty("rolesActivos").GetInt32());
        Assert.Equal(1, summary.GetProperty("usuariosSinRolActivo").GetInt32());
        Assert.Equal(1, summary.GetProperty("rolesSinUsuariosActivos").GetInt32());
        Assert.Equal(2, summary.GetProperty("usuariosConAjustes").GetInt32());
        Assert.Equal(1, summary.GetProperty("rolesPredefinidos").GetInt32());

        var usersWithoutRole = root.GetProperty("usuariosSinRol").EnumerateArray().ToArray();
        var noRoleRow = Assert.Single(usersWithoutRole);
        Assert.Equal(userWithoutRoleId, noRoleRow.GetProperty("usuarioId").GetInt32());
        Assert.Equal("sinrol@test.local", noRoleRow.GetProperty("email").GetString());
        Assert.Equal("Test sinrol@test.local", noRoleRow.GetProperty("name").GetString());
        Assert.Equal((int)UsuarioEstado.Activo, noRoleRow.GetProperty("estado").GetInt32());

        var rolesWithoutUsers = root.GetProperty("rolesSinUsuarios").EnumerateArray().ToArray();
        var emptyRoleRow = Assert.Single(rolesWithoutUsers);
        Assert.Equal(activeRoleWithoutUsers, emptyRoleRow.GetProperty("rolId").GetInt32());
        Assert.Equal("Rol Base Vacio", emptyRoleRow.GetProperty("nombre").GetString());
        Assert.True(emptyRoleRow.GetProperty("esPredefinido").GetBoolean());

        var newPermissions = root.GetProperty("permisosNuevos").EnumerateArray().ToArray();
        var newPermissionRow = Assert.Single(newPermissions);
        Assert.Equal(newPermission.Modulo, newPermissionRow.GetProperty("modulo").GetString());
        Assert.Equal(newPermission.Accion, newPermissionRow.GetProperty("accion").GetString());
        Assert.Equal(detectedAt, newPermissionRow.GetProperty("detectadoEn").GetDateTime());

        var recentChanges = root.GetProperty("cambiosRecientes").EnumerateArray().ToArray();
        Assert.Equal(25, recentChanges.Length);
        Assert.Equal("Evento-30", recentChanges[0].GetProperty("accion").GetString());
        Assert.Equal("reviewer@test.local", recentChanges[0].GetProperty("actorEmail").GetString());
        Assert.Equal("Test reviewer@test.local", recentChanges[0].GetProperty("actorNombre").GetString());
        Assert.Equal("Evento-06", recentChanges[^1].GetProperty("accion").GetString());
        Assert.Equal(JsonValueKind.Null, recentChanges[^1].GetProperty("actorEmail").ValueKind);

        var markReviewed = await viewer.PostAsync(
            "/api/v1/admin/permissions/catalog/review",
            content: null);
        markReviewed.EnsureSuccessStatusCode();
        using var reviewBody = JsonDocument.Parse(await markReviewed.Content.ReadAsStringAsync());
        Assert.Equal(1, reviewBody.RootElement.GetProperty("actualizados").GetInt32());

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var terms = await db.PermisosCatalogo.AsNoTracking().ToListAsync();
            var reviewed = Assert.Single(
                terms,
                p => p.Modulo == newPermission.Modulo && p.Accion == newPermission.Accion);
            Assert.NotNull(reviewed.RevisadoEn);
            var stale = Assert.Single(terms, p => p.Modulo == "Modulo.Retirado");
            Assert.Null(stale.RevisadoEn);

            var audit = await db.AuditoriaAccesos
                .AsNoTracking()
                .OrderByDescending(a => a.AuditoriaAccesoId)
                .FirstAsync();
            Assert.Equal("PermisosCatalogoRevisados", audit.Accion);
            Assert.Equal("PermisoCatalogo", audit.Entidad);
            Assert.Equal(viewerId, audit.ActorUsuarioId);
            Assert.Contains("1", audit.Resumen, StringComparison.Ordinal);
        }

        var afterReview = await viewer.GetAsync("/api/v1/admin/access/review");
        afterReview.EnsureSuccessStatusCode();
        using var afterBody = JsonDocument.Parse(await afterReview.Content.ReadAsStringAsync());
        Assert.Empty(afterBody.RootElement.GetProperty("permisosNuevos").EnumerateArray());

        var secondReview = await viewer.PostAsync(
            "/api/v1/admin/permissions/catalog/review",
            content: null);
        secondReview.EnsureSuccessStatusCode();
        using var secondBody = JsonDocument.Parse(await secondReview.Content.ReadAsStringAsync());
        Assert.Equal(0, secondBody.RootElement.GetProperty("actualizados").GetInt32());
    }

    private static ProyectoCafeDbContext CreateInMemoryDbContext() =>
        new(new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseInMemoryDatabase($"access-audit-review-{Guid.NewGuid():N}")
            .Options);

    private static SecurityBootstrapHostedService CreateBootstrapService(ProyectoCafeApiFactory factory) =>
        new(
            factory.Services,
            factory.Services.GetRequiredService<IOptions<AuthOptions>>(),
            factory.Services.GetRequiredService<IHostEnvironment>(),
            factory.Services.GetRequiredService<IPermissionCatalog>(),
            factory.Services.GetRequiredService<ILogger<SecurityBootstrapHostedService>>());

    private static async Task<int> ReadRoleIdAsync(HttpResponseMessage response)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("rolId").GetInt32();
    }

    private static async Task<List<AuditoriaAcceso>> LoadAuditsAsync(ProyectoCafeApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        return await db.AuditoriaAccesos
            .AsNoTracking()
            .OrderBy(a => a.AuditoriaAccesoId)
            .ToListAsync();
    }

    private static async Task<List<PermisoCatalogo>> LoadCatalogPermissionsAsync(ProyectoCafeApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        return await db.PermisosCatalogo.AsNoTracking().ToListAsync();
    }
}
