using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Security;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class UsuarioRepository(ProyectoCafeDbContext db) : IUsuarioRepository
{
    private readonly ProyectoCafeDbContext _db = db;

    public Task<bool> EmailExistsAsync(string emailNormalizado, CancellationToken ct) =>
        _db.Usuarios.AnyAsync(
            u => u.EmailNormalizado == emailNormalizado && u.Estado != UsuarioEstado.Eliminado,
            ct);

    public Task<Usuario?> FindByNormalizedEmailAsync(string emailNormalizado, CancellationToken ct) =>
        _db.Usuarios.FirstOrDefaultAsync(
            u => u.EmailNormalizado == emailNormalizado && u.Estado != UsuarioEstado.Eliminado,
            ct);

    public Task<Usuario?> FindActiveByIdAsync(int usuarioId, CancellationToken ct) =>
        _db.Usuarios.FirstOrDefaultAsync(
            u => u.UsuarioId == usuarioId && u.Estado == UsuarioEstado.Activo,
            ct);

    public Task<Usuario?> FindNotDeletedByIdAsync(int usuarioId, CancellationToken ct) =>
        _db.Usuarios.FirstOrDefaultAsync(
            u => u.UsuarioId == usuarioId && u.Estado != UsuarioEstado.Eliminado,
            ct);

    public Task<Usuario?> FindByIdIncludingDeletedAsync(int usuarioId, CancellationToken ct) =>
        _db.Usuarios.FirstOrDefaultAsync(u => u.UsuarioId == usuarioId, ct);

    public Task<bool> IsActiveAsync(int usuarioId, CancellationToken ct) =>
        _db.Usuarios.AnyAsync(
            u => u.UsuarioId == usuarioId && u.Estado == UsuarioEstado.Activo,
            ct);

    public async Task<bool> HasPermissionAsync(
        int usuarioId,
        string modulo,
        string accion,
        CancellationToken ct)
    {
        var effective = await GetEffectivePermissionsAsync(usuarioId, ct);

        return effective.Any(p =>
            string.Equals(p.Modulo, modulo, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(p.Accion, accion, StringComparison.OrdinalIgnoreCase));
    }

    public Task AddAsync(Usuario usuario, CancellationToken ct)
    {
        _db.Usuarios.Add(usuario);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<UserListRow>> ListNotDeletedAsync(CancellationToken ct)
    {
        var users = await _db.Usuarios
            .Where(u => u.Estado != UsuarioEstado.Eliminado)
            .OrderByDescending(u => u.CreadoEn)
            .Select(u => new UserListRow
            {
                UsuarioId = u.UsuarioId,
                Email = u.Email,
                Nombre = u.Nombre,
                Estado = u.Estado,
                CreadoEn = u.CreadoEn,
                UltimoLoginEn = u.UltimoLoginEn,
            })
            .ToListAsync(ct);

        if (users.Count == 0)
        {
            return users;
        }

        var userIds = users.Select(u => u.UsuarioId).ToArray();
        var roles = await _db.UsuariosRoles
            .Where(ur => userIds.Contains(ur.UsuarioId))
            .Join(_db.Roles, ur => ur.RolId, r => r.RolId, (ur, r) => new { ur.UsuarioId, r.Nombre, r.Estado })
            .Where(x => x.Estado == RolEstado.Activo)
            .ToListAsync(ct);

        var rolesByUser = roles
            .GroupBy(x => x.UsuarioId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(x => x.Nombre).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToArray());

        var exceptionUserIds = await _db.ExcepcionesPermisosUsuario
            .Where(e => userIds.Contains(e.UsuarioId))
            .Select(e => e.UsuarioId)
            .ToListAsync(ct);

        var exceptionCounts = exceptionUserIds
            .GroupBy(id => id)
            .ToDictionary(g => g.Key, g => g.Count());

        foreach (var user in users)
        {
            user.Roles = rolesByUser.TryGetValue(user.UsuarioId, out var userRoles)
                ? userRoles
                : Array.Empty<string>();
            user.AjustesCount = exceptionCounts.TryGetValue(user.UsuarioId, out var count) ? count : 0;
        }

        return users;
    }

    public Task<string[]> GetActiveRoleNamesAsync(int usuarioId, CancellationToken ct) =>
        _db.UsuariosRoles
            .Where(ur => ur.UsuarioId == usuarioId)
            .Join(_db.Roles, ur => ur.RolId, r => r.RolId, (_, r) => r)
            .Where(r => r.Estado == RolEstado.Activo)
            .Select(r => r.Nombre)
            .Distinct()
            .OrderBy(x => x)
            .ToArrayAsync(ct);

    public async Task<string[]> GetActivePermissionPoliciesAsync(
        int usuarioId,
        string policyPrefix,
        CancellationToken ct)
    {
        var effective = await GetEffectivePermissionsAsync(usuarioId, ct);

        return effective
            .Select(p => policyPrefix + p.Modulo + ":" + p.Accion)
            .ToArray();
    }

    public Task<int> CountActiveUsersWithActiveRoleAsync(string roleName, CancellationToken ct)
    {
        var normalized = roleName.Trim().ToLowerInvariant();

        return _db.Usuarios
            .Where(u => u.Estado == UsuarioEstado.Activo)
            .Join(_db.UsuariosRoles, u => u.UsuarioId, ur => ur.UsuarioId, (u, ur) => new { u.UsuarioId, ur.RolId })
            .Join(_db.Roles, x => x.RolId, r => r.RolId, (x, r) => new
            {
                x.UsuarioId,
                RoleName = r.Nombre,
                RoleState = r.Estado,
            })
            .Where(x => x.RoleState == RolEstado.Activo && x.RoleName.ToLower() == normalized)
            .Select(x => x.UsuarioId)
            .Distinct()
            .CountAsync(ct);
    }

    public async Task ReplaceRolesAsync(
        int usuarioId,
        IReadOnlyCollection<int> roleIds,
        CancellationToken ct)
    {
        var existing = await _db.UsuariosRoles
            .Where(ur => ur.UsuarioId == usuarioId)
            .ToListAsync(ct);

        var desired = roleIds.ToHashSet();
        var existingIds = existing.Select(ur => ur.RolId).ToHashSet();

        _db.UsuariosRoles.RemoveRange(existing.Where(ur => !desired.Contains(ur.RolId)));

        foreach (var roleId in desired.Where(id => !existingIds.Contains(id)))
        {
            _db.UsuariosRoles.Add(new UsuarioRol { UsuarioId = usuarioId, RolId = roleId });
        }
    }

    public async Task<IReadOnlyList<UserPermissionExceptionRow>> ListPermissionExceptionsAsync(
        int usuarioId,
        CancellationToken ct)
    {
        var rows = await _db.ExcepcionesPermisosUsuario
            .AsNoTracking()
            .Where(e => e.UsuarioId == usuarioId)
            .Select(e => new { e.Modulo, e.Accion, e.Permitido })
            .ToListAsync(ct);

        return rows
            .Select(e => new UserPermissionExceptionRow(e.Modulo, e.Accion, e.Permitido))
            .OrderBy(e => e.Modulo, StringComparer.OrdinalIgnoreCase)
            .ThenBy(e => e.Accion, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public async Task ReplacePermissionExceptionsAsync(
        int usuarioId,
        IReadOnlyCollection<UserPermissionExceptionRow> exceptions,
        CancellationToken ct)
    {
        var existing = await _db.ExcepcionesPermisosUsuario
            .Where(e => e.UsuarioId == usuarioId)
            .ToListAsync(ct);

        var desired = new Dictionary<string, UserPermissionExceptionRow>(StringComparer.OrdinalIgnoreCase);
        foreach (var exception in exceptions)
        {
            desired[PermissionKey.Build(exception.Modulo, exception.Accion)] = exception;
        }

        var handled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var current in existing)
        {
            var key = PermissionKey.Build(current.Modulo, current.Accion);
            if (!desired.TryGetValue(key, out var target))
            {
                _db.ExcepcionesPermisosUsuario.Remove(current);
                continue;
            }

            current.Permitido = target.Permitido;
            handled.Add(key);
        }

        foreach (var (key, target) in desired)
        {
            if (handled.Contains(key))
            {
                continue;
            }

            _db.ExcepcionesPermisosUsuario.Add(new ExcepcionPermisoUsuario
            {
                UsuarioId = usuarioId,
                Modulo = target.Modulo,
                Accion = target.Accion,
                Permitido = target.Permitido,
            });
        }
    }

    private async Task<IReadOnlyList<(string Modulo, string Accion)>> GetEffectivePermissionsAsync(
        int usuarioId,
        CancellationToken ct)
    {
        var inherited = await _db.UsuariosRoles
            .Where(ur => ur.UsuarioId == usuarioId)
            .Join(_db.Roles, ur => ur.RolId, r => r.RolId, (_, r) => r)
            .Where(r => r.Estado == RolEstado.Activo)
            .Join(_db.RolesPermisos, r => r.RolId, rp => rp.RolId, (_, rp) => new { rp.Modulo, rp.Accion })
            .ToListAsync(ct);

        var exceptions = await _db.ExcepcionesPermisosUsuario
            .AsNoTracking()
            .Where(e => e.UsuarioId == usuarioId)
            .Select(e => new { e.Modulo, e.Accion, e.Permitido })
            .ToListAsync(ct);

        var effective = new Dictionary<string, (string Modulo, string Accion)>(StringComparer.OrdinalIgnoreCase);

        foreach (var permission in inherited)
        {
            effective.TryAdd(
                PermissionKey.Build(permission.Modulo, permission.Accion),
                (permission.Modulo, permission.Accion));
        }

        foreach (var exception in exceptions)
        {
            var key = PermissionKey.Build(exception.Modulo, exception.Accion);
            if (exception.Permitido)
            {
                effective[key] = (exception.Modulo, exception.Accion);
            }
            else
            {
                effective.Remove(key);
            }
        }

        return effective.Values
            .OrderBy(p => p.Modulo, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.Accion, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
