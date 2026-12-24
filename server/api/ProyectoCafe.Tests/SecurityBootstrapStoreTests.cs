using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Security;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Infrastructure.Repositories;

namespace ProyectoCafe.Tests;

/// <summary>
/// Verifica que el bootstrap de seguridad pueda ejecutarse de forma repetida
/// sin duplicar roles, permisos ni usuarios (idempotencia).
/// </summary>
public sealed class SecurityBootstrapStoreTests
{
    private static ProyectoCafeDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseInMemoryDatabase($"security-bootstrap-{Guid.NewGuid():N}")
            .Options);

    [Fact]
    public async Task EnsureRolesAsync_CanRunTwice_WithoutDuplicates()
    {
        await using var db = CreateDbContext();
        var store = new SecurityBootstrapStore(db);

        await store.EnsureRolesAsync(["Admin", "User"], CancellationToken.None);
        await store.EnsureRolesAsync(["Admin", "User"], CancellationToken.None);

        Assert.Equal(2, await db.Roles.CountAsync());
    }

    [Fact]
    public async Task EnsureRolePermissionsAsync_CanRunTwice_WithoutDuplicates()
    {
        await using var db = CreateDbContext();
        var store = new SecurityBootstrapStore(db);

        await store.EnsureRolesAsync(["Admin"], CancellationToken.None);

        SecurityPermission[] permissions =
        [
            new("Inventario.Presentaciones", "Ver"),
            new("Ventas.Ventas", "Crear"),
        ];

        await store.EnsureRolePermissionsAsync("Admin", permissions, CancellationToken.None);
        await store.EnsureRolePermissionsAsync("Admin", permissions, CancellationToken.None);

        Assert.Equal(2, await db.RolesPermisos.CountAsync());
    }

    [Fact]
    public async Task EnsureUsersAsync_CanRunTwice_WithoutDuplicates()
    {
        await using var db = CreateDbContext();
        var store = new SecurityBootstrapStore(db);

        await store.EnsureRolesAsync(["User"], CancellationToken.None);

        var passwordHash = PasswordHasher.HashPassword("A-strong-password!", iterations: 10_000);
        SecurityBootstrapUser[] users =
        [
            new("user@example.com", "Usuario", passwordHash, ["User"]),
        ];

        await store.EnsureUsersAsync(users, CancellationToken.None);
        await store.EnsureUsersAsync(users, CancellationToken.None);

        var user = await db.Usuarios.SingleAsync();
        Assert.Equal("user@example.com", user.EmailNormalizado);
        Assert.Single(await db.UsuariosRoles.ToListAsync());
    }

    [Fact]
    public async Task EnsureUsersAsync_CreatesSeed_WhenUserDoesNotExist()
    {
        await using var db = CreateDbContext();
        var store = new SecurityBootstrapStore(db);

        await store.EnsureRolesAsync(["User"], CancellationToken.None);

        var passwordHash = PasswordHasher.HashPassword("A-strong-password!", iterations: 10_000);
        SecurityBootstrapUser[] users =
        [
            new("nuevo@example.com", "Nuevo", passwordHash, ["User"]),
        ];

        await store.EnsureUsersAsync(users, CancellationToken.None);

        var user = await db.Usuarios.SingleAsync();
        Assert.Equal("nuevo@example.com", user.EmailNormalizado);
        Assert.Equal("Nuevo", user.Nombre);
        Assert.Equal(passwordHash, user.PasswordHash);
        Assert.Equal(UsuarioEstado.Activo, user.Estado);
        Assert.Single(await db.UsuariosRoles.ToListAsync());
    }

    [Fact]
    public async Task EnsureUsersAsync_PreservesActiveUserBehavior_SyncsHashAndRoles()
    {
        await using var db = CreateDbContext();
        var store = new SecurityBootstrapStore(db);

        await store.EnsureRolesAsync(["User"], CancellationToken.None);

        var oldHash = PasswordHasher.HashPassword("Old-password!", iterations: 10_000);
        var newHash = PasswordHasher.HashPassword("New-password!", iterations: 10_000);
        var active = new Usuario
        {
            Email = "activo@example.com",
            EmailNormalizado = "activo@example.com",
            Nombre = "Anterior",
            PasswordHash = oldHash,
            Estado = UsuarioEstado.Activo,
            CreadoEn = DateTime.UtcNow,
        };
        db.Usuarios.Add(active);
        await db.SaveChangesAsync();

        SecurityBootstrapUser[] users =
        [
            new("activo@example.com", "Actualizado", newHash, ["User"]),
        ];

        await store.EnsureUsersAsync(users, CancellationToken.None);

        var user = await db.Usuarios.SingleAsync();
        Assert.Equal("activo@example.com", user.EmailNormalizado);
        Assert.Equal(UsuarioEstado.Activo, user.Estado);
        Assert.Equal(newHash, user.PasswordHash);
        Assert.Single(await db.UsuariosRoles.Where(ur => ur.UsuarioId == active.UsuarioId).ToListAsync());
    }

    [Fact]
    public async Task EnsureUsersAsync_SkipsSoftDeletedUser_WithoutRecreatingOrModifyingIt()
    {
        await using var db = CreateDbContext();
        var store = new SecurityBootstrapStore(db);

        await store.EnsureRolesAsync(["User"], CancellationToken.None);

        var originalHash = PasswordHasher.HashPassword("Original-password!", iterations: 10_000);
        var seedHash = PasswordHasher.HashPassword("Seed-password!", iterations: 10_000);
        var updatedAt = new DateTime(2026, 12, 24, 15, 36, 20, DateTimeKind.Utc);
        var deleted = new Usuario
        {
            Email = "eliminado@example.com",
            EmailNormalizado = "eliminado@example.com",
            Nombre = "Eliminado",
            PasswordHash = originalHash,
            Estado = UsuarioEstado.Eliminado,
            CreadoEn = DateTime.UtcNow,
            ActualizadoEn = updatedAt,
        };
        db.Usuarios.Add(deleted);
        await db.SaveChangesAsync();

        SecurityBootstrapUser[] users =
        [
            new("eliminado@example.com", "Semilla", seedHash, ["User"]),
        ];

        await store.EnsureUsersAsync(users, CancellationToken.None);

        var user = await db.Usuarios.SingleAsync();
        Assert.Equal(deleted.UsuarioId, user.UsuarioId);
        Assert.Equal(UsuarioEstado.Eliminado, user.Estado);
        Assert.Equal("Eliminado", user.Nombre);
        Assert.Equal(originalHash, user.PasswordHash);
        Assert.Equal(updatedAt, user.ActualizadoEn);
        Assert.Empty(await db.UsuariosRoles.ToListAsync());
    }
}
