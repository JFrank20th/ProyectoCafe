using ProyectoCafe.Application.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Security;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

/// <summary>
/// Persistencia del arranque de seguridad. La capa API decide qué sembrar y en
/// qué entornos; esta clase concentra las consultas y escrituras en la base.
/// Las operaciones de siembra son idempotentes y toleran que otra instancia
/// inserte el mismo rol, permiso o usuario al mismo tiempo.
/// </summary>
public sealed class SecurityBootstrapStore(
    ProyectoCafeDbContext db,
    TimeProvider? timeProvider = null) : ISecurityBootstrapStore
{
    private const int MaxBootstrapAttempts = 3;

    private readonly ProyectoCafeDbContext _db = db;
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    public Task MigrateAsync(CancellationToken ct) => _db.Database.MigrateAsync(ct);

    public async Task<IReadOnlyList<DefaultCredentialCandidate>> GetDefaultCredentialCandidatesAsync(
        CancellationToken ct)
    {
        var candidates = await _db.Usuarios
            .AsNoTracking()
            .Where(u => u.Estado != UsuarioEstado.Eliminado &&
                        (u.EmailNormalizado == "admin@local" || u.EmailNormalizado == "user@local"))
            .Select(u => new { u.EmailNormalizado, u.PasswordHash })
            .ToListAsync(ct);

        return candidates
            .Select(c => new DefaultCredentialCandidate(c.EmailNormalizado, c.PasswordHash))
            .ToArray();
    }

    public async Task EnsureRolesAsync(
        IReadOnlyCollection<string> roleNames,
        CancellationToken ct)
    {
        await ExecuteWithUniqueRetryAsync(
            () => EnsureRolesOnceAsync(roleNames, ct),
            ct);
    }

    public async Task<PredefinedRoleSeedStatus> EnsurePredefinedRoleAsync(
        SecurityRoleTemplate template,
        CancellationToken ct)
    {
        return await ExecuteWithUniqueRetryAsync(
            () => EnsurePredefinedRoleOnceAsync(template, ct),
            ct);
    }

    public async Task EnsureUsersAsync(
        IReadOnlyCollection<SecurityBootstrapUser> users,
        CancellationToken ct)
    {
        if (users.Count == 0)
        {
            return;
        }

        await ExecuteWithUniqueRetryAsync(
            () => EnsureUsersOnceAsync(users, ct),
            ct);
    }

    public async Task EnsureRolePermissionsAsync(
        string roleName,
        IReadOnlyCollection<SecurityPermission> permissions,
        CancellationToken ct)
    {
        await ExecuteWithUniqueRetryAsync(
            () => EnsureRolePermissionsOnceAsync(roleName, permissions, ct),
            ct);
    }

    public async Task SyncPermissionCatalogAsync(
        IReadOnlyCollection<SecurityPermission> permissions,
        CancellationToken ct)
    {
        var normalized = DistinctPermissions(permissions).ToArray();
        if (normalized.Length == 0)
        {
            return;
        }

        await ExecuteWithUniqueRetryAsync(
            () => SyncPermissionCatalogOnceAsync(normalized, ct),
            ct);
    }

    private async Task EnsureRolesOnceAsync(
        IReadOnlyCollection<string> roleNames,
        CancellationToken ct)
    {
        var existing = await _db.Roles
            .Select(r => r.Nombre)
            .ToListAsync(ct);

        foreach (var name in roleNames)
        {
            if (existing.Any(x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            _db.Roles.Add(new Rol { Nombre = name, Estado = RolEstado.Activo });
            existing.Add(name);
        }

        if (_db.ChangeTracker.HasChanges())
        {
            await _db.SaveChangesAsync(ct);
        }
    }

    private async Task<PredefinedRoleSeedStatus> EnsurePredefinedRoleOnceAsync(
        SecurityRoleTemplate template,
        CancellationToken ct)
    {
        var roles = await _db.Roles.ToListAsync(ct);
        var role = roles.FirstOrDefault(r =>
            string.Equals(r.Nombre, template.Name, StringComparison.OrdinalIgnoreCase));

        if (role is null)
        {
            role = new Rol
            {
                Nombre = template.Name,
                Descripcion = template.Description,
                Estado = RolEstado.Activo,
                EsPredefinido = true,
            };

            foreach (var permission in DistinctPermissions(template.Permissions))
            {
                role.Permisos.Add(new RolPermiso
                {
                    Modulo = permission.Modulo,
                    Accion = permission.Accion,
                });
            }

            _db.Roles.Add(role);
            await _db.SaveChangesAsync(ct);
            return PredefinedRoleSeedStatus.Created;
        }

        if (template.CompleteMissingPermissions)
        {
            var changed = false;

            if (!role.EsPredefinido)
            {
                role.EsPredefinido = true;
                changed = true;
            }

            if (role.Estado == RolEstado.Activo)
            {
                var existing = await _db.RolesPermisos
                    .Where(rp => rp.RolId == role.RolId)
                    .Select(rp => new { rp.Modulo, rp.Accion })
                    .ToListAsync(ct);

                foreach (var permission in DistinctPermissions(template.Permissions))
                {
                    var alreadyExists = existing.Any(x =>
                        string.Equals(x.Modulo, permission.Modulo, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(x.Accion, permission.Accion, StringComparison.OrdinalIgnoreCase));

                    if (alreadyExists) continue;

                    _db.RolesPermisos.Add(new RolPermiso
                    {
                        RolId = role.RolId,
                        Modulo = permission.Modulo,
                        Accion = permission.Accion,
                    });
                    changed = true;
                }
            }

            if (changed || _db.ChangeTracker.HasChanges())
            {
                await _db.SaveChangesAsync(ct);
            }

            return changed ? PredefinedRoleSeedStatus.Updated : PredefinedRoleSeedStatus.AlreadyConfigured;
        }

        if (role.EsPredefinido)
        {
            return PredefinedRoleSeedStatus.AlreadyConfigured;
        }

        return PredefinedRoleSeedStatus.SkippedExistingCustomRole;
    }

    private static IEnumerable<SecurityPermission> DistinctPermissions(
        IEnumerable<SecurityPermission> permissions)
    {
        return permissions
            .Where(p => !string.IsNullOrWhiteSpace(p.Modulo) && !string.IsNullOrWhiteSpace(p.Accion))
            .DistinctBy(
                p => $"{p.Modulo.Trim()}:{p.Accion.Trim()}",
                StringComparer.OrdinalIgnoreCase)
            .Select(p => new SecurityPermission(p.Modulo.Trim(), p.Accion.Trim()));
    }

    private async Task EnsureUsersOnceAsync(
        IReadOnlyCollection<SecurityBootstrapUser> users,
        CancellationToken ct)
    {
        var rolesByName = await _db.Roles
            .Where(r => r.Estado == RolEstado.Activo)
            .ToDictionaryAsync(r => r.Nombre, r => r, StringComparer.OrdinalIgnoreCase, ct);

        foreach (var seed in users)
        {
            var email = (seed.Email ?? string.Empty).Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(email)) continue;

            // El validador garantiza el formato; este chequeo evita que un
            // valor inválido llegue a la base de datos si se omite la validación.
            if (!PasswordHasher.TryParse(seed.PasswordHash, out _, out _, out _))
            {
                throw new InvalidOperationException(
                    $"Auth:Users[{email}]: PasswordHash no es válido. No se permiten contraseñas en texto plano.");
            }

            var existing = await _db.Usuarios
                .FirstOrDefaultAsync(u => u.EmailNormalizado == email, ct);

            // La baja lógica es intencional: si la cuenta ya existe como
            // Eliminado, se respeta y no se inserta, reactiva ni modifica,
            // aunque su correo siga configurado en las semillas.
            if (existing is not null && existing.Estado == UsuarioEstado.Eliminado)
            {
                continue;
            }

            if (existing is null)
            {
                existing = new Usuario
                {
                    Email = email,
                    EmailNormalizado = email,
                    Nombre = (seed.Name ?? email).Trim(),
                    PasswordHash = seed.PasswordHash.Trim(),
                    Estado = UsuarioEstado.Activo,
                    CreadoEn = BusinessTime.GetUtcNow(_timeProvider),
                };

                _db.Usuarios.Add(existing);
                await _db.SaveChangesAsync(ct);
            }
            else if (!string.Equals(existing.PasswordHash, seed.PasswordHash.Trim(), StringComparison.Ordinal))
            {
                // Mantiene sincronizadas las credenciales de desarrollo cuando
                // se rota el hash en appsettings.Development.json.
                existing.PasswordHash = seed.PasswordHash.Trim();
                existing.ActualizadoEn = BusinessTime.GetUtcNow(_timeProvider);
                await _db.SaveChangesAsync(ct);
            }

            var roleIds = seed.Roles
                .Where(r => !string.IsNullOrWhiteSpace(r))
                .Select(r => r.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(r => rolesByName.TryGetValue(r, out var role) ? role.RolId : (int?)null)
                .Where(id => id.HasValue)
                .Select(id => id!.Value)
                .ToArray();

            if (roleIds.Length == 0) continue;

            var already = await _db.UsuariosRoles
                .Where(ur => ur.UsuarioId == existing.UsuarioId)
                .Select(ur => ur.RolId)
                .ToListAsync(ct);

            var added = 0;
            foreach (var roleId in roleIds)
            {
                if (already.Contains(roleId)) continue;
                _db.UsuariosRoles.Add(new UsuarioRol { UsuarioId = existing.UsuarioId, RolId = roleId });
                added++;
            }

            if (added > 0)
            {
                await _db.SaveChangesAsync(ct);
            }
        }
    }

    private async Task EnsureRolePermissionsOnceAsync(
        string roleName,
        IReadOnlyCollection<SecurityPermission> permissions,
        CancellationToken ct)
    {
        var roles = await _db.Roles
            .Where(r => r.Estado == RolEstado.Activo)
            .ToListAsync(ct);

        var role = roles.FirstOrDefault(r => string.Equals(r.Nombre, roleName, StringComparison.OrdinalIgnoreCase));
        if (role is null) return;

        var existing = await _db.RolesPermisos
            .Where(rp => rp.RolId == role.RolId)
            .Select(rp => new { rp.Modulo, rp.Accion })
            .ToListAsync(ct);

        foreach (var (modulo, accion) in permissions.Select(p => (p.Modulo, p.Accion)))
        {
            var already = existing.Any(x =>
                string.Equals(x.Modulo, modulo, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(x.Accion, accion, StringComparison.OrdinalIgnoreCase));

            if (already) continue;

            _db.RolesPermisos.Add(new RolPermiso
            {
                RolId = role.RolId,
                Modulo = modulo,
                Accion = accion,
            });
        }

        if (_db.ChangeTracker.HasChanges())
        {
            await _db.SaveChangesAsync(ct);
        }
    }

    private async Task SyncPermissionCatalogOnceAsync(
        SecurityPermission[] permissions,
        CancellationToken ct)
    {
        var existing = await _db.PermisosCatalogo
            .AsNoTracking()
            .Select(p => new { p.Modulo, p.Accion })
            .ToListAsync(ct);

        var now = BusinessTime.GetUtcNow(_timeProvider);
        var isBaseline = existing.Count == 0;
        var existingKeys = existing
            .Select(p => PermissionKey.Build(p.Modulo, p.Accion))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var added = false;
        foreach (var permission in permissions)
        {
            var key = PermissionKey.Build(permission.Modulo, permission.Accion);
            if (!existingKeys.Add(key))
            {
                continue;
            }

            _db.PermisosCatalogo.Add(new PermisoCatalogo
            {
                Modulo = permission.Modulo,
                Accion = permission.Accion,
                DetectadoEn = now,
                RevisadoEn = isBaseline ? now : null,
            });
            added = true;
        }

        if (added)
        {
            await _db.SaveChangesAsync(ct);
        }
    }

    /// <summary>
    /// Ejecuta una siembra idempotente. Si otra instancia insertó el mismo rol,
    /// permiso o usuario entre la lectura y la escritura, SQL Server devuelve un
    /// error de índice único; se descarta el estado local y se vuelve a leer.
    /// </summary>
    private async Task ExecuteWithUniqueRetryAsync(
        Func<Task> operation,
        CancellationToken ct)
    {
        await ExecuteWithUniqueRetryAsync<object?>(
            async () =>
            {
                await operation();
                return null;
            },
            ct);
    }

    private async Task<T> ExecuteWithUniqueRetryAsync<T>(
        Func<Task<T>> operation,
        CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await operation();
            }
            catch (DbUpdateException ex)
                when (attempt < MaxBootstrapAttempts && IsUniqueConstraintViolation(ex))
            {
                ct.ThrowIfCancellationRequested();
                _db.ChangeTracker.Clear();
            }
        }
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };
}
