using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.Abstractions.Security;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class AdministrationPredefinedRolesBootstrapTests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    public AdministrationPredefinedRolesBootstrapTests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }
    private static readonly string[] ExpectedPredefinedRoles =
    [
        "Admin",
        "Supervisor",
        "Ventas",
        "Compras",
        "Inventario y costos",
        "Consulta",
    ];

    [Fact]
    public async Task Bootstrap_SeedsSixPredefinedRolesWithCatalogPermissions_AndIsIdempotent()
    {
        var factory = Factory;
        using var client = factory.CreateClient();

        var catalog = factory.Services.GetRequiredService<IPermissionCatalog>().GetCatalog();
        var allPermissions = catalog
            .SelectMany(module => module.Acciones.Select(accion => (Modulo: module.Modulo, Accion: accion)))
            .ToArray();
        Assert.Equal(86, allPermissions.Length);

        var expectedByRole = new Dictionary<string, HashSet<(string Modulo, string Accion)>>
        {
            ["Admin"] = allPermissions.ToHashSet(),
            ["Supervisor"] = allPermissions
                .Where(p => !p.Modulo.StartsWith("Administracion.", StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(p.Accion, "Eliminar", StringComparison.OrdinalIgnoreCase))
                .ToHashSet(),
            ["Ventas"] = allPermissions
                .Where(p => p.Modulo.StartsWith("Ventas.", StringComparison.OrdinalIgnoreCase))
                .ToHashSet(),
            ["Compras"] = allPermissions
                .Where(p => p.Modulo.StartsWith("Compras.", StringComparison.OrdinalIgnoreCase))
                .ToHashSet(),
            ["Inventario y costos"] = allPermissions
                .Where(p => p.Modulo.StartsWith("Inventario.", StringComparison.OrdinalIgnoreCase) ||
                            p.Modulo.StartsWith("Costos.", StringComparison.OrdinalIgnoreCase))
                .ToHashSet(),
            ["Consulta"] = allPermissions
                .Where(p => !p.Modulo.StartsWith("Administracion.", StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(p.Accion, "Ver", StringComparison.OrdinalIgnoreCase))
                .ToHashSet(),
        };

        Assert.Equal(86, expectedByRole["Admin"].Count);
        Assert.Equal(63, expectedByRole["Supervisor"].Count);
        Assert.Equal(19, expectedByRole["Ventas"].Count);
        Assert.Equal(18, expectedByRole["Compras"].Count);
        Assert.Equal(24, expectedByRole["Inventario y costos"].Count);
        Assert.Equal(22, expectedByRole["Consulta"].Count);

        var service = CreateService(factory);
        await service.StartAsync(CancellationToken.None);

        var roles = await LoadRolesAsync(factory);
        Assert.Equal(7, roles.Count);
        Assert.Equal(
            ExpectedPredefinedRoles.OrderBy(x => x),
            roles.Where(r => r.EsPredefinido).Select(r => r.Nombre).OrderBy(x => x));
        Assert.All(
            roles.Where(r => ExpectedPredefinedRoles.Contains(r.Nombre)),
            role =>
            {
                Assert.True(role.EsPredefinido);
                Assert.Equal(RolEstado.Activo, role.Estado);
            });

        var userRole = Assert.Single(roles, r => r.Nombre == "User");
        Assert.False(userRole.EsPredefinido);
        Assert.Empty(userRole.Permisos);

        foreach (var roleName in ExpectedPredefinedRoles)
        {
            var role = Assert.Single(roles, r => r.Nombre == roleName);
            var actual = role.Permisos
                .Select(p => (p.Modulo, p.Accion))
                .ToHashSet();
            Assert.Equal(expectedByRole[roleName], actual);
        }

        var totalPermissions = roles.Sum(r => r.Permisos.Count);

        await service.StartAsync(CancellationToken.None);
        var rolesAfterSecondRun = await LoadRolesAsync(factory);
        Assert.Equal(7, rolesAfterSecondRun.Count);
        Assert.Equal(totalPermissions, rolesAfterSecondRun.Sum(r => r.Permisos.Count));
        Assert.Equal(ExpectedPredefinedRoles.OrderBy(x => x), rolesAfterSecondRun
            .Where(r => r.EsPredefinido)
            .Select(r => r.Nombre)
            .OrderBy(x => x));
    }

    [Fact]
    public async Task Bootstrap_PreservesCustomTemplateRoles_MarksExistingAdmin_AndLogsWarning()
    {
        var factory = Factory;
        using var client = factory.CreateClient();

        await factory.SeedRoleAsync(
            "Admin",
            RolEstado.Activo,
            (Permissions.Modulos.AdministracionRoles, Permissions.Actions.Ver));
        await factory.SeedRoleAsync(
            "Ventas",
            RolEstado.Activo,
            (Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver));
        await factory.SeedRoleAsync(
            "User",
            RolEstado.Activo,
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver));

        var service = CreateService(factory);
        await service.StartAsync(CancellationToken.None);

        var roles = await LoadRolesAsync(factory);
        var admin = Assert.Single(roles, r => r.Nombre == "Admin");
        Assert.True(admin.EsPredefinido);
        Assert.Equal(86, admin.Permisos.Count);

        var customVentas = Assert.Single(roles, r => r.Nombre == "Ventas");
        Assert.False(customVentas.EsPredefinido);
        Assert.Equal(
            [(Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver)],
            customVentas.Permisos.Select(p => (p.Modulo, p.Accion)).ToArray());

        var user = Assert.Single(roles, r => r.Nombre == "User");
        Assert.False(user.EsPredefinido);
        Assert.Equal(
            [(Permissions.Modulos.VentasVentas, Permissions.Actions.Ver)],
            user.Permisos.Select(p => (p.Modulo, p.Accion)).ToArray());

        var supervisor = Assert.Single(roles, r => r.Nombre == "Supervisor");
        Assert.True(supervisor.EsPredefinido);
        Assert.Equal(63, supervisor.Permisos.Count);

        Assert.Contains(
            factory.Logs.Entries,
            entry => entry.Level == LogLevel.Warning &&
                     entry.Message.Contains("Ventas", StringComparison.Ordinal) &&
                     entry.Message.Contains("personalizado", StringComparison.OrdinalIgnoreCase));
    }

    private static SecurityBootstrapHostedService CreateService(ProyectoCafeApiFactory factory) =>
        new(
            factory.Services,
            factory.Services.GetRequiredService<IOptions<AuthOptions>>(),
            factory.Services.GetRequiredService<IHostEnvironment>(),
            factory.Services.GetRequiredService<IPermissionCatalog>(),
            factory.Services.GetRequiredService<ILogger<SecurityBootstrapHostedService>>());

    private static async Task<List<Rol>> LoadRolesAsync(ProyectoCafeApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        return await db.Roles
            .AsNoTracking()
            .Include(r => r.Permisos)
            .ToListAsync();
    }
}
