using System.Text.Json;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Abstractions.Security;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Administration;
using ProyectoCafe.Application.Security;
using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Services;

/// <summary>
/// Casos de uso del módulo de Administración (usuarios, roles y permisos).
/// Toda la persistencia se realiza a través de las abstracciones de la capa
/// Application, implementadas en Infrastructure.
/// </summary>
public sealed class AdministrationService(
    IUsuarioRepository usuarios,
    IRolRepository roles,
    IInvitacionUsuarioRepository invitaciones,
    IAuditoriaAccesoRepository auditorias,
    IPermisoCatalogoRepository permisosCatalogo,
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork,
    IPermissionCatalog permissionCatalog,
    TimeProvider timeProvider)
{
    private static readonly JsonSerializerOptions AuditJsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly IUsuarioRepository _usuarios = usuarios;
    private readonly IRolRepository _roles = roles;
    private readonly IInvitacionUsuarioRepository _invitaciones = invitaciones;
    private readonly IAuditoriaAccesoRepository _auditorias = auditorias;
    private readonly IPermisoCatalogoRepository _permisosCatalogo = permisosCatalogo;
    private readonly ICurrentUser _currentUser = currentUser;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IPermissionCatalog _permissionCatalog = permissionCatalog;
    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<IReadOnlyList<UserDto>> GetUsersAsync(CancellationToken ct)
    {
        var rows = await _usuarios.ListNotDeletedAsync(ct);

        return rows.Select(row => new UserDto
        {
            UsuarioId = row.UsuarioId,
            Email = row.Email,
            Name = row.Nombre,
            Estado = row.Estado,
            CreadoEn = row.CreadoEn,
            UltimoLoginEn = row.UltimoLoginEn,
            Roles = row.Roles,
            AjustesCount = row.AjustesCount,
        }).ToArray();
    }

    public async Task<UserAccessOptionsDto> GetUserAccessOptionsAsync(CancellationToken ct)
    {
        var validKeys = _permissionCatalog.GetPermissionKeys();
        var roles = await _roles.ListActiveWithPermissionsAsync(ct);

        return new UserAccessOptionsDto
        {
            Roles = roles
                .OrderBy(r => r.Nombre, StringComparer.OrdinalIgnoreCase)
                .Select(r => new UserAccessRoleOptionDto
                {
                    RolId = r.RolId,
                    Nombre = r.Nombre,
                    Descripcion = r.Descripcion,
                    EsPredefinido = r.EsPredefinido,
                    Permisos = ToPermissionDtos(
                        r.Permisos
                            .Where(p => validKeys.Count == 0 || validKeys.Contains(PermissionKey.Build(p.Modulo, p.Accion)))
                            .Select(p => (p.Modulo, p.Accion))),
                })
                .ToArray(),
            Catalogo = _permissionCatalog.GetCatalog()
                .Select(m => new PermissionCatalogOptionDto
                {
                    Modulo = m.Modulo,
                    Acciones = m.Acciones.ToArray(),
                })
                .ToArray(),
        };
    }

    public async Task<OperationResult<UserAccessDto>> GetUserAccessAsync(
        int usuarioId,
        CancellationToken ct)
    {
        var user = await _usuarios.FindNotDeletedByIdAsync(usuarioId, ct);
        if (user is null)
        {
            return OperationResult<UserAccessDto>.NotFound();
        }

        var roleNames = await _usuarios.GetActiveRoleNamesAsync(usuarioId, ct);
        var activeRoleNames = new HashSet<string>(roleNames, StringComparer.OrdinalIgnoreCase);
        var activeRoles = await _roles.ListActiveWithPermissionsAsync(ct);

        var inherited = activeRoles
            .Where(r => activeRoleNames.Contains(r.Nombre))
            .SelectMany(r => r.Permisos)
            .Select(p => (p.Modulo, p.Accion))
            .ToArray();

        var exceptions = await _usuarios.ListPermissionExceptionsAsync(usuarioId, ct);
        var granted = exceptions
            .Where(e => e.Permitido)
            .Select(e => (e.Modulo, e.Accion))
            .ToArray();
        var revoked = exceptions
            .Where(e => !e.Permitido)
            .Select(e => (e.Modulo, e.Accion))
            .ToArray();

        var effective = new Dictionary<string, (string Modulo, string Accion)>(StringComparer.OrdinalIgnoreCase);
        foreach (var permission in inherited)
        {
            effective.TryAdd(PermissionKey.Build(permission.Modulo, permission.Accion), permission);
        }

        foreach (var permission in granted)
        {
            effective[PermissionKey.Build(permission.Modulo, permission.Accion)] = permission;
        }

        foreach (var permission in revoked)
        {
            effective.Remove(PermissionKey.Build(permission.Modulo, permission.Accion));
        }

        return OperationResult<UserAccessDto>.Success(new UserAccessDto
        {
            UsuarioId = user.UsuarioId,
            Roles = roleNames,
            Excepciones = exceptions
                .Select(e => new UserPermissionExceptionDto
                {
                    Modulo = e.Modulo,
                    Accion = e.Accion,
                    Permitido = e.Permitido,
                })
                .ToArray(),
            PermisosHeredados = ToPermissionDtos(inherited),
            PermisosConcedidos = ToPermissionDtos(granted),
            PermisosRevocados = ToPermissionDtos(revoked),
            PermisosEfectivos = ToPermissionDtos(effective.Values),
        });
    }

    public async Task<OperationResult> UpdateUserAccessAsync(
        int usuarioId,
        UpdateUserAccessRequest request,
        CancellationToken ct)
    {
        var user = await _usuarios.FindNotDeletedByIdAsync(usuarioId, ct);
        if (user is null)
        {
            return OperationResult.NotFound();
        }

        var (selectedRoles, selectedExceptions, errors) = await ValidateAccessAsync(
            request.Roles,
            request.Excepciones,
            ct);

        if (errors.Count > 0)
        {
            return OperationResult.Validation(errors);
        }

        if (user.Estado == UsuarioEstado.Activo &&
            await IsActiveAdminAsync(user.UsuarioId, ct) &&
            !selectedRoles.Any(r => string.Equals(r.Nombre, "Admin", StringComparison.OrdinalIgnoreCase)))
        {
            var activeAdmins = await _usuarios.CountActiveUsersWithActiveRoleAsync("Admin", ct);
            if (activeAdmins <= 1)
            {
                return OperationResult.Conflict(
                    "No se puede quitar el rol Admin al último administrador activo.");
            }
        }

        var beforeRoles = await _usuarios.GetActiveRoleNamesAsync(user.UsuarioId, ct);
        var beforeExceptions = await _usuarios.ListPermissionExceptionsAsync(user.UsuarioId, ct);
        var beforeSnapshot = new
        {
            roles = beforeRoles,
            excepciones = ToExceptionSnapshot(beforeExceptions),
        };

        await _usuarios.ReplaceRolesAsync(
            user.UsuarioId,
            selectedRoles.Select(r => r.RolId).ToArray(),
            ct);
        await _usuarios.ReplacePermissionExceptionsAsync(user.UsuarioId, selectedExceptions, ct);

        var afterSnapshot = new
        {
            roles = selectedRoles.Select(r => r.Nombre).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray(),
            excepciones = ToExceptionSnapshot(selectedExceptions),
        };

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        user.ActualizadoEn = now;
        await AddAuditAsync(
            "UsuarioAccesoActualizado",
            "Usuario",
            user.UsuarioId.ToString(),
            $"Se actualizó el acceso de {user.Email} (roles: {FormatRoleList(afterSnapshot.roles)}; ajustes: {selectedExceptions.Count}).",
            beforeSnapshot,
            afterSnapshot,
            ct,
            now);
        await _unitOfWork.SaveChangesAsync(ct);

        return OperationResult.Success();
    }

    public async Task<OperationResult> ActivateUserWithAccessAsync(
        int usuarioId,
        UpdateUserAccessRequest request,
        CancellationToken ct)
    {
        var user = await _usuarios.FindByIdIncludingDeletedAsync(usuarioId, ct);
        if (user is null)
        {
            return OperationResult.NotFound();
        }

        if (user.Estado == UsuarioEstado.Eliminado)
        {
            return OperationResult.Conflict("No se puede activar un usuario eliminado.");
        }

        if (user.Estado == UsuarioEstado.Activo)
        {
            return OperationResult.Conflict("El usuario ya está activo.");
        }

        var (selectedRoles, selectedExceptions, errors) = await ValidateAccessAsync(
            request.Roles,
            request.Excepciones,
            ct);

        if (errors.Count > 0)
        {
            return OperationResult.Validation(errors);
        }

        var beforeState = user.Estado;
        var beforeRoles = await _usuarios.GetActiveRoleNamesAsync(user.UsuarioId, ct);
        var beforeExceptions = await _usuarios.ListPermissionExceptionsAsync(user.UsuarioId, ct);

        await _usuarios.ReplaceRolesAsync(
            user.UsuarioId,
            selectedRoles.Select(r => r.RolId).ToArray(),
            ct);
        await _usuarios.ReplacePermissionExceptionsAsync(user.UsuarioId, selectedExceptions, ct);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        user.Estado = UsuarioEstado.Activo;
        user.ActualizadoEn = now;
        var afterRoles = selectedRoles
            .Select(r => r.Nombre)
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        await AddAuditAsync(
            "UsuarioActivadoConAcceso",
            "Usuario",
            user.UsuarioId.ToString(),
            $"Se activó a {user.Email} con acceso (roles: {FormatRoleList(afterRoles)}; ajustes: {selectedExceptions.Count}).",
            new
            {
                estado = beforeState.ToString(),
                roles = beforeRoles,
                excepciones = ToExceptionSnapshot(beforeExceptions),
            },
            new
            {
                estado = user.Estado.ToString(),
                roles = afterRoles,
                excepciones = ToExceptionSnapshot(selectedExceptions),
            },
            ct,
            now);
        await _unitOfWork.SaveChangesAsync(ct);

        return OperationResult.Success();
    }

    public async Task<OperationResult<CreateUserInvitationResponse>> CreateInvitationAsync(
        CreateUserInvitationRequest request,
        CancellationToken ct)
    {
        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        var nombre = (request.Name ?? string.Empty).Trim();
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(email))
        {
            errors[nameof(CreateUserInvitationRequest.Email)] = ["Email es requerido."];
        }
        else if (email.Length > 100)
        {
            errors[nameof(CreateUserInvitationRequest.Email)] = ["Email no puede exceder 100 caracteres."];
        }
        else if (!email.Contains('@', StringComparison.Ordinal))
        {
            errors[nameof(CreateUserInvitationRequest.Email)] = ["Email no es válido."];
        }

        if (string.IsNullOrWhiteSpace(nombre))
        {
            errors[nameof(CreateUserInvitationRequest.Name)] = ["Nombre es requerido."];
        }
        else if (nombre.Length > 150)
        {
            errors[nameof(CreateUserInvitationRequest.Name)] = ["Nombre no puede exceder 150 caracteres."];
        }

        var (selectedRoles, selectedExceptions, accessErrors) = await ValidateAccessAsync(
            request.Roles,
            request.Excepciones,
            ct);

        foreach (var (key, value) in accessErrors)
        {
            errors[key] = value;
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;

        if (!errors.ContainsKey(nameof(CreateUserInvitationRequest.Email)))
        {
            if (await _usuarios.EmailExistsAsync(email, ct))
            {
                errors[nameof(CreateUserInvitationRequest.Email)] = ["Este email ya está registrado."];
            }
            else if (await _invitaciones.HasPendingActiveAsync(email, now, ct))
            {
                errors[nameof(CreateUserInvitationRequest.Email)] =
                    ["Ya existe una invitación vigente para este email."];
            }
        }

        if (errors.Count > 0)
        {
            return OperationResult<CreateUserInvitationResponse>.Validation(errors);
        }

        var (token, tokenHash) = InvitationToken.Create();
        var invitation = new InvitacionUsuario
        {
            Email = email,
            EmailNormalizado = email,
            Nombre = nombre,
            TokenHash = tokenHash,
            CreadoEn = now,
            ExpiraEn = now.AddHours(InvitationToken.ExpirationHours),
        };

        foreach (var role in selectedRoles)
        {
            invitation.Roles.Add(new InvitacionUsuarioRol { RolId = role.RolId });
        }

        foreach (var exception in selectedExceptions)
        {
            invitation.Permisos.Add(new InvitacionUsuarioPermiso
            {
                Modulo = exception.Modulo,
                Accion = exception.Accion,
                Permitido = exception.Permitido,
            });
        }

        return await _unitOfWork.ExecuteInTransactionAsync(
            async txCt =>
            {
                await _invitaciones.AddAsync(invitation, txCt);
                await _unitOfWork.SaveChangesAsync(txCt);

                var roleNames = selectedRoles
                    .Select(r => r.Nombre)
                    .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
                await AddAuditAsync(
                    "InvitacionCreada",
                    "InvitacionUsuario",
                    invitation.InvitacionUsuarioId.ToString(),
                    $"Se creó una invitación para {invitation.Email} (roles: {FormatRoleList(roleNames)}; ajustes: {selectedExceptions.Count}).",
                    null,
                    new
                    {
                        email = invitation.Email,
                        nombre = invitation.Nombre,
                        roles = roleNames,
                        excepciones = ToExceptionSnapshot(selectedExceptions),
                        expiraEn = invitation.ExpiraEn,
                    },
                    txCt,
                    now);
                await _unitOfWork.SaveChangesAsync(txCt);

                return OperationResult<CreateUserInvitationResponse>.Success(new CreateUserInvitationResponse
                {
                    InvitacionId = invitation.InvitacionUsuarioId,
                    Email = invitation.Email,
                    ExpiraEn = invitation.ExpiraEn,
                    Token = token,
                });
            },
            ct);
    }

    public async Task<IReadOnlyList<UserInvitationDto>> GetInvitationsAsync(CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var rows = await _invitaciones.ListAsync(ct);

        return rows.Select(invitation => new UserInvitationDto
        {
            InvitacionId = invitation.InvitacionUsuarioId,
            Email = invitation.Email,
            Name = invitation.Nombre,
            Roles = invitation.Roles
                .Select(r => r.Rol?.Nombre)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToArray(),
            Estado = ResolveInvitationState(invitation, now),
            CreadoEn = invitation.CreadoEn,
            ExpiraEn = invitation.ExpiraEn,
            UsadoEn = invitation.UsadoEn,
        }).ToArray();
    }

    public async Task<OperationResult> CancelInvitationAsync(int invitacionId, CancellationToken ct)
    {
        var invitation = await _invitaciones.FindByIdAsync(invitacionId, ct);
        if (invitation is null)
        {
            return OperationResult.NotFound();
        }

        if (invitation.UsadoEn is not null)
        {
            return OperationResult.Conflict("La invitación ya fue utilizada.");
        }

        if (invitation.CanceladaEn is not null)
        {
            return OperationResult.Conflict("La invitación ya fue cancelada.");
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        if (invitation.ExpiraEn <= now)
        {
            return OperationResult.Conflict("La invitación está expirada.");
        }

        invitation.CanceladaEn = now;
        await AddAuditAsync(
            "InvitacionCancelada",
            "InvitacionUsuario",
            invitation.InvitacionUsuarioId.ToString(),
            $"Se canceló la invitación de {invitation.Email}.",
            new { canceladaEn = (DateTime?)null, estado = "Pendiente" },
            new { canceladaEn = invitation.CanceladaEn, estado = "Cancelada" },
            ct,
            now);
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult.Success();
    }

    public async Task<bool> ActivateUserAsync(int usuarioId, CancellationToken ct) =>
        (await SetUserStateAsync(usuarioId, UsuarioEstado.Activo, ct)).IsSuccess;

    public Task<OperationResult> DeactivateUserAsync(int usuarioId, CancellationToken ct) =>
        SetUserStateAsync(usuarioId, UsuarioEstado.Inactivo, ct);

    public Task<OperationResult> DeleteUserAsync(int usuarioId, CancellationToken ct) =>
        SetUserStateAsync(usuarioId, UsuarioEstado.Eliminado, ct);

    public async Task<OperationResult> UpdateUserRolesAsync(
        int usuarioId,
        UpdateUserRolesRequest request,
        CancellationToken ct)
    {
        var user = await _usuarios.FindNotDeletedByIdAsync(usuarioId, ct);
        if (user is null)
        {
            return OperationResult.NotFound();
        }

        var roleNames = (request.Roles ?? Array.Empty<string>())
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var availableRoles = await _roles.ListNotDeletedAsync(ct);
        var rolesByName = availableRoles
            .GroupBy(r => r.Nombre, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var invalidNames = new List<string>();
        var selectedRoles = new List<Rol>();

        foreach (var roleName in roleNames)
        {
            if (!rolesByName.TryGetValue(roleName, out var role) || role.Estado != RolEstado.Activo)
            {
                invalidNames.Add(roleName);
                continue;
            }

            selectedRoles.Add(role);
        }

        if (invalidNames.Count > 0)
        {
            return OperationResult.Validation(new Dictionary<string, string[]>
            {
                [nameof(UpdateUserRolesRequest.Roles)] =
                [
                    $"Los siguientes roles no existen, están inactivos o fueron eliminados: {string.Join(", ", invalidNames)}."
                ]
            });
        }

        var selectedRoleIds = selectedRoles.Select(r => r.RolId).ToArray();

        if (user.Estado == UsuarioEstado.Activo &&
            await IsActiveAdminAsync(user.UsuarioId, ct) &&
            !selectedRoles.Any(r => string.Equals(r.Nombre, "Admin", StringComparison.OrdinalIgnoreCase)))
        {
            var activeAdmins = await _usuarios.CountActiveUsersWithActiveRoleAsync("Admin", ct);
            if (activeAdmins <= 1)
            {
                return OperationResult.Conflict(
                    "No se puede quitar el rol Admin al último administrador activo.");
            }
        }

        var beforeRoles = await _usuarios.GetActiveRoleNamesAsync(user.UsuarioId, ct);
        var afterRoles = selectedRoles
            .Select(r => r.Nombre)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        await _usuarios.ReplaceRolesAsync(user.UsuarioId, selectedRoleIds, ct);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        user.ActualizadoEn = now;
        await AddAuditAsync(
            "UsuarioRolesActualizados",
            "Usuario",
            user.UsuarioId.ToString(),
            $"Se actualizaron los roles de {user.Email}: {FormatRoleList(afterRoles)}.",
            new { roles = beforeRoles },
            new { roles = afterRoles },
            ct,
            now);
        await _unitOfWork.SaveChangesAsync(ct);

        return OperationResult.Success();
    }

    public async Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken ct)
    {
        var validKeys = _permissionCatalog.GetPermissionKeys();

        var roles = (await _roles.ListNotDeletedAsync(ct))
            .Select(r => new RoleDto
            {
                RolId = r.RolId,
                Nombre = r.Nombre,
                Descripcion = r.Descripcion,
                Estado = r.Estado,
                EsPredefinido = r.EsPredefinido,
            })
            .ToArray();

        var roleIds = roles.Select(r => r.RolId).ToArray();
        var permisos = await _roles.ListPermissionsByRoleIdsAsync(roleIds, ct);
        var activeUsersByRole = await _roles.CountActiveUsersByRoleIdsAsync(roleIds, ct);

        var countsByRole = permisos
            .Where(p => validKeys.Count == 0 || validKeys.Contains(PermissionKey.Build(p.Modulo, p.Accion)))
            .GroupBy(p => p.RolId)
            .ToDictionary(g => g.Key, g => g.Count());

        foreach (var role in roles)
        {
            role.PermisosCount = countsByRole.TryGetValue(role.RolId, out var count) ? count : 0;
            role.UsuariosActivosCount = activeUsersByRole.TryGetValue(role.RolId, out var userCount)
                ? userCount
                : 0;
        }

        return roles;
    }

    public async Task<OperationResult<int>> CreateRoleAsync(
        UpsertRoleRequest request,
        CancellationToken ct)
    {
        if (!TryNormalizeRole(request.Nombre, request.Descripcion, out var nombre, out var descripcion, out var errors))
        {
            return OperationResult<int>.Validation(errors);
        }

        if (await _roles.NameExistsAsync(nombre, excludeRolId: null, ct))
        {
            return OperationResult<int>.Validation(new Dictionary<string, string[]>
            {
                [nameof(UpsertRoleRequest.Nombre)] = ["Ya existe un rol con ese nombre."]
            });
        }

        var role = new Rol
        {
            Nombre = nombre,
            Descripcion = descripcion,
            Estado = RolEstado.Activo,
            EsPredefinido = false,
        };

        return await _unitOfWork.ExecuteInTransactionAsync(
            async txCt =>
            {
                await _roles.AddAsync(role, txCt);
                await _unitOfWork.SaveChangesAsync(txCt);

                var now = _timeProvider.GetUtcNow().UtcDateTime;
                await AddAuditAsync(
                    "RolCreado",
                    "Rol",
                    role.RolId.ToString(),
                    $"Se creó el rol {role.Nombre}.",
                    null,
                    new
                    {
                        rolId = role.RolId,
                        nombre = role.Nombre,
                        descripcion = role.Descripcion,
                        estado = role.Estado.ToString(),
                        esPredefinido = role.EsPredefinido,
                        permisos = Array.Empty<object>(),
                    },
                    txCt,
                    now);
                await _unitOfWork.SaveChangesAsync(txCt);

                return OperationResult<int>.Success(role.RolId);
            },
            ct);
    }

    public async Task<OperationResult<int>> DuplicateRoleAsync(
        int rolId,
        DuplicateRoleRequest request,
        CancellationToken ct)
    {
        var source = await _roles.FindNotDeletedAsync(rolId, ct);
        if (source is null)
        {
            return OperationResult<int>.NotFound();
        }

        if (!TryNormalizeRole(request.Nombre, request.Descripcion, out var nombre, out var descripcion, out var errors))
        {
            return OperationResult<int>.Validation(errors);
        }

        if (await _roles.NameExistsAsync(nombre, excludeRolId: null, ct))
        {
            return OperationResult<int>.Validation(new Dictionary<string, string[]>
            {
                [nameof(DuplicateRoleRequest.Nombre)] = ["Ya existe un rol con ese nombre."]
            });
        }

        var validKeys = _permissionCatalog.GetPermissionKeys();
        var sourcePermissions = await _roles.ListPermissionsAsync(rolId, ct);

        var copiedPermissions = sourcePermissions
            .Where(p => validKeys.Count == 0 || validKeys.Contains(PermissionKey.Build(p.Modulo, p.Accion)))
            .Select(p => (p.Modulo, p.Accion))
            .DistinctBy(
                p => $"{p.Modulo}:{p.Accion}",
                StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var role = new Rol
        {
            Nombre = nombre,
            Descripcion = descripcion,
            Estado = RolEstado.Activo,
            EsPredefinido = false,
        };

        foreach (var (modulo, accion) in copiedPermissions)
        {
            role.Permisos.Add(new RolPermiso
            {
                Modulo = modulo,
                Accion = accion,
            });
        }

        var beforeSnapshot = new
        {
            rolOrigenId = source.RolId,
            nombre = source.Nombre,
            descripcion = source.Descripcion,
            estado = source.Estado.ToString(),
            esPredefinido = source.EsPredefinido,
            permisos = ToPermissionSnapshot(copiedPermissions.Select(p => new PermissionDto
            {
                Modulo = p.Modulo,
                Accion = p.Accion,
            })),
        };

        return await _unitOfWork.ExecuteInTransactionAsync(
            async txCt =>
            {
                await _roles.AddAsync(role, txCt);
                await _unitOfWork.SaveChangesAsync(txCt);

                var now = _timeProvider.GetUtcNow().UtcDateTime;
                await AddAuditAsync(
                    "RolDuplicado",
                    "Rol",
                    role.RolId.ToString(),
                    $"Se duplicó el rol {source.Nombre} como {role.Nombre}.",
                    beforeSnapshot,
                    new
                    {
                        rolId = role.RolId,
                        nombre = role.Nombre,
                        descripcion = role.Descripcion,
                        estado = role.Estado.ToString(),
                        esPredefinido = role.EsPredefinido,
                        permisos = ToPermissionSnapshot(copiedPermissions.Select(p => new PermissionDto
                        {
                            Modulo = p.Modulo,
                            Accion = p.Accion,
                        })),
                    },
                    txCt,
                    now);
                await _unitOfWork.SaveChangesAsync(txCt);

                return OperationResult<int>.Success(role.RolId);
            },
            ct);
    }

    public async Task<OperationResult> UpdateRoleAsync(
        int rolId,
        UpsertRoleRequest request,
        CancellationToken ct)
    {
        var role = await _roles.FindNotDeletedAsync(rolId, ct);
        if (role is null)
        {
            return OperationResult.NotFound();
        }

        if (role.EsPredefinido)
        {
            return OperationResult.Conflict("No se puede editar un rol predefinido.");
        }

        if (!TryNormalizeRole(request.Nombre, request.Descripcion, out var nombre, out var descripcion, out var errors))
        {
            return OperationResult.Validation(errors);
        }

        if (await _roles.NameExistsAsync(nombre, rolId, ct))
        {
            return OperationResult.Validation(new Dictionary<string, string[]>
            {
                [nameof(UpsertRoleRequest.Nombre)] = ["Ya existe un rol con ese nombre."]
            });
        }

        var beforeSnapshot = new
        {
            nombre = role.Nombre,
            descripcion = role.Descripcion,
            estado = role.Estado.ToString(),
            esPredefinido = role.EsPredefinido,
        };

        role.Nombre = nombre;
        role.Descripcion = descripcion;
        role.Estado = request.Estado ?? role.Estado;

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        await AddAuditAsync(
            "RolEditado",
            "Rol",
            role.RolId.ToString(),
            $"Se editó el rol {role.Nombre} (estado: {role.Estado}).",
            beforeSnapshot,
            new
            {
                nombre = role.Nombre,
                descripcion = role.Descripcion,
                estado = role.Estado.ToString(),
                esPredefinido = role.EsPredefinido,
            },
            ct,
            now);
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult.Success();
    }

    public async Task<OperationResult> DeleteRoleAsync(int rolId, CancellationToken ct)
    {
        var role = await _roles.FindNotDeletedAsync(rolId, ct);
        if (role is null)
        {
            return OperationResult.NotFound();
        }

        if (role.EsPredefinido)
        {
            return OperationResult.Conflict("No se puede eliminar un rol predefinido.");
        }

        var beforeSnapshot = new
        {
            nombre = role.Nombre,
            descripcion = role.Descripcion,
            estado = role.Estado.ToString(),
            esPredefinido = role.EsPredefinido,
        };

        role.Estado = RolEstado.Eliminado;
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        await AddAuditAsync(
            "RolEliminado",
            "Rol",
            role.RolId.ToString(),
            $"Se eliminó el rol {role.Nombre}.",
            beforeSnapshot,
            new
            {
                nombre = role.Nombre,
                descripcion = role.Descripcion,
                estado = role.Estado.ToString(),
                esPredefinido = role.EsPredefinido,
            },
            ct,
            now);
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult.Success();
    }

    public async Task<OperationResult<IReadOnlyList<PermissionDto>>> GetRolePermissionsAsync(
        int rolId,
        CancellationToken ct)
    {
        var validKeys = _permissionCatalog.GetPermissionKeys();

        var roleExists = await _roles.FindNotDeletedAsync(rolId, ct) is not null;
        if (!roleExists)
        {
            return OperationResult<IReadOnlyList<PermissionDto>>.NotFound();
        }

        var permissions = await _roles.ListPermissionsAsync(rolId, ct);

        var available = permissions
            .Where(p => validKeys.Count == 0 || validKeys.Contains(PermissionKey.Build(p.Modulo, p.Accion)))
            .Select(p => new PermissionDto { Modulo = p.Modulo, Accion = p.Accion })
            .OrderBy(p => p.Modulo)
            .ThenBy(p => p.Accion)
            .ToArray();

        return OperationResult<IReadOnlyList<PermissionDto>>.Success(available);
    }

    public async Task<OperationResult> UpdateRolePermissionsAsync(
        int rolId,
        UpdateRolePermissionsRequest request,
        CancellationToken ct)
    {
        var role = await _roles.FindNotDeletedAsync(rolId, ct);
        if (role is null)
        {
            return OperationResult.NotFound();
        }

        if (role.EsPredefinido)
        {
            return OperationResult.Conflict("No se pueden modificar los permisos de un rol predefinido.");
        }

        var list = request.Permissions ?? Array.Empty<PermissionDto>();
        var normalized = list
            .Where(p => p is not null)
            .Select(p => new PermissionDto
            {
                Modulo = (p.Modulo ?? string.Empty).Trim(),
                Accion = (p.Accion ?? string.Empty).Trim(),
            })
            .Where(p => !string.IsNullOrWhiteSpace(p.Modulo) && !string.IsNullOrWhiteSpace(p.Accion))
            .DistinctBy(p => $"{p.Modulo}:{p.Accion}", StringComparer.OrdinalIgnoreCase)
            .ToArray();

        foreach (var p in normalized)
        {
            var modulo = p.Modulo ?? string.Empty;
            var accion = p.Accion ?? string.Empty;

            if (modulo.Length > 120)
            {
                return OperationResult.Validation(new Dictionary<string, string[]>
                {
                    [nameof(PermissionDto.Modulo)] = ["Modulo no puede exceder 120 caracteres."]
                });
            }

            if (accion.Length > 12)
            {
                return OperationResult.Validation(new Dictionary<string, string[]>
                {
                    [nameof(PermissionDto.Accion)] = ["Accion no puede exceder 12 caracteres."]
                });
            }
        }

        // Solo se persisten permisos que correspondan a pantallas/funcionalidades existentes.
        var validKeys = _permissionCatalog.GetPermissionKeys();
        if (validKeys.Count > 0)
        {
            normalized = normalized
                .Where(p => validKeys.Contains(PermissionKey.Build(p.Modulo, p.Accion)))
                .ToArray();
        }

        var selected = normalized
            .Select(p => (Modulo: p.Modulo ?? string.Empty, Accion: p.Accion ?? string.Empty))
            .ToArray();

        var beforePermissions = await _roles.ListPermissionsAsync(role.RolId, ct);
        var beforeSnapshot = ToPermissionSnapshot(beforePermissions.Select(p => new PermissionDto
        {
            Modulo = p.Modulo,
            Accion = p.Accion,
        }));
        var afterSnapshot = ToPermissionSnapshot(normalized);

        await _roles.ReplacePermissionsAsync(role.RolId, selected, ct);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        await AddAuditAsync(
            "RolPermisosActualizados",
            "Rol",
            role.RolId.ToString(),
            $"Se actualizaron los permisos del rol {role.Nombre} ({selected.Length} permisos).",
            new { rolId = role.RolId, nombre = role.Nombre, permisos = beforeSnapshot },
            new { rolId = role.RolId, nombre = role.Nombre, permisos = afterSnapshot },
            ct,
            now);
        await _unitOfWork.SaveChangesAsync(ct);

        return OperationResult.Success();
    }

    public async Task<AccessReviewDto> GetAccessReviewAsync(CancellationToken ct)
    {
        var users = await _usuarios.ListNotDeletedAsync(ct);
        var activeUsers = users
            .Where(u => u.Estado == UsuarioEstado.Activo)
            .ToArray();
        var usersWithoutRole = activeUsers
            .Where(u => u.Roles.Length == 0)
            .OrderBy(u => u.Email, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var activeRoles = await _roles.ListActiveAsync(ct);
        var activeRoleIds = activeRoles.Select(r => r.RolId).ToArray();
        var activeUsersByRole = await _roles.CountActiveUsersByRoleIdsAsync(activeRoleIds, ct);
        var rolesWithoutUsers = activeRoles
            .Where(role => !activeUsersByRole.TryGetValue(role.RolId, out var count) || count == 0)
            .OrderBy(role => role.Nombre, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var catalogKeys = _permissionCatalog.GetPermissionKeys();
        var storedPermissions = await _permisosCatalogo.ListAsync(ct);
        var newPermissions = storedPermissions
            .Where(p => p.RevisadoEn is null &&
                        catalogKeys.Contains(PermissionKey.Build(p.Modulo, p.Accion)))
            .OrderBy(p => p.Modulo, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.Accion, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var recentChanges = await _auditorias.ListRecentAsync(25, ct);

        return new AccessReviewDto
        {
            Resumen = new AccessReviewSummaryDto
            {
                UsuariosActivos = activeUsers.Length,
                RolesActivos = activeRoles.Count,
                UsuariosSinRolActivo = usersWithoutRole.Length,
                RolesSinUsuariosActivos = rolesWithoutUsers.Length,
                UsuariosConAjustes = activeUsers.Count(u => u.AjustesCount > 0),
                RolesPredefinidos = activeRoles.Count(r => r.EsPredefinido),
            },
            UsuariosSinRol = usersWithoutRole
                .Select(user => new AccessReviewUserDto
                {
                    UsuarioId = user.UsuarioId,
                    Email = user.Email,
                    Name = user.Nombre,
                    Estado = user.Estado,
                })
                .ToArray(),
            RolesSinUsuarios = rolesWithoutUsers
                .Select(role => new AccessReviewRoleDto
                {
                    RolId = role.RolId,
                    Nombre = role.Nombre,
                    EsPredefinido = role.EsPredefinido,
                })
                .ToArray(),
            PermisosNuevos = newPermissions
                .Select(permission => new AccessReviewNewPermissionDto
                {
                    Modulo = permission.Modulo,
                    Accion = permission.Accion,
                    DetectadoEn = permission.DetectadoEn,
                })
                .ToArray(),
            CambiosRecientes = recentChanges
                .Select(change => new AccessReviewChangeDto
                {
                    ActorEmail = change.ActorEmail,
                    ActorNombre = change.ActorNombre,
                    Accion = change.Accion,
                    Entidad = change.Entidad,
                    EntidadId = change.EntidadId,
                    Resumen = change.Resumen,
                    CreadoEn = change.CreadoEn,
                })
                .ToArray(),
        };
    }

    public async Task<ReviewPermissionCatalogResponse> ReviewPermissionCatalogAsync(CancellationToken ct)
    {
        var currentPermissions = _permissionCatalog.GetCatalog()
            .SelectMany(module => module.Acciones.Select(accion => (Modulo: module.Modulo, Accion: accion)))
            .DistinctBy(p => PermissionKey.Build(p.Modulo, p.Accion), StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var catalogKeys = _permissionCatalog.GetPermissionKeys();
        var storedPermissions = await _permisosCatalogo.ListAsync(ct);
        var pendingBefore = storedPermissions
            .Where(p => p.RevisadoEn is null &&
                        catalogKeys.Contains(PermissionKey.Build(p.Modulo, p.Accion)))
            .OrderBy(p => p.Modulo, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.Accion, StringComparer.OrdinalIgnoreCase)
            .Select(p => new { modulo = p.Modulo, accion = p.Accion })
            .ToArray();

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var updated = await _permisosCatalogo.MarkReviewedAsync(currentPermissions, now, ct);

        await AddAuditAsync(
            "PermisosCatalogoRevisados",
            "PermisoCatalogo",
            "catalogo",
            $"Se marcaron {updated} permisos nuevos del catálogo como revisados.",
            new { permisosNuevos = pendingBefore },
            new { actualizados = updated },
            ct,
            now);
        await _unitOfWork.SaveChangesAsync(ct);

        return new ReviewPermissionCatalogResponse { Actualizados = updated };
    }

    public IReadOnlyList<PermissionCatalogItem> GetPermissionCatalog() =>
        _permissionCatalog.GetCatalog();

    private async Task<OperationResult> SetUserStateAsync(
        int usuarioId,
        UsuarioEstado estado,
        CancellationToken ct)
    {
        var user = await _usuarios.FindNotDeletedByIdAsync(usuarioId, ct);
        if (user is null)
        {
            return OperationResult.NotFound();
        }

        var removesActiveUser = user.Estado == UsuarioEstado.Activo && estado != UsuarioEstado.Activo;
        if (removesActiveUser && await IsActiveAdminAsync(user.UsuarioId, ct))
        {
            var activeAdmins = await _usuarios.CountActiveUsersWithActiveRoleAsync("Admin", ct);
            if (activeAdmins <= 1)
            {
                var detail = estado == UsuarioEstado.Eliminado
                    ? "No se puede eliminar al último administrador activo."
                    : "No se puede desactivar al último administrador activo.";
                return OperationResult.Conflict(detail);
            }
        }

        var beforeState = user.Estado;
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        user.Estado = estado;
        user.ActualizadoEn = now;

        var (accion, resumen) = estado switch
        {
            UsuarioEstado.Activo => ("UsuarioActivado", $"Se activó al usuario {user.Email}."),
            UsuarioEstado.Inactivo => ("UsuarioDesactivado", $"Se desactivó al usuario {user.Email}."),
            UsuarioEstado.Eliminado => ("UsuarioEliminado", $"Se eliminó al usuario {user.Email}."),
            _ => ("UsuarioEstadoActualizado", $"Se actualizó el estado de {user.Email}."),
        };

        await AddAuditAsync(
            accion,
            "Usuario",
            user.UsuarioId.ToString(),
            resumen,
            new { estado = beforeState.ToString() },
            new { estado = user.Estado.ToString() },
            ct,
            now);
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult.Success();
    }

    private async Task<bool> IsActiveAdminAsync(int usuarioId, CancellationToken ct)
    {
        var roleNames = await _usuarios.GetActiveRoleNamesAsync(usuarioId, ct);
        return roleNames.Any(name => string.Equals(name, "Admin", StringComparison.OrdinalIgnoreCase));
    }

    private static string[] NormalizeRoleNames(IEnumerable<string>? roles) =>
        (roles ?? Array.Empty<string>())
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private async Task<(
        List<Rol> SelectedRoles,
        List<UserPermissionExceptionRow> SelectedExceptions,
        Dictionary<string, string[]> Errors)> ValidateAccessAsync(
        IEnumerable<string>? roles,
        IEnumerable<UserPermissionExceptionInputDto>? exceptions,
        CancellationToken ct)
    {
        var roleNames = NormalizeRoleNames(roles);
        var (selectedRoles, invalidRoleNames) = await ResolveActiveRolesAsync(roleNames, ct);

        var errors = new Dictionary<string, string[]>();

        if (invalidRoleNames.Count > 0)
        {
            errors[nameof(UpdateUserAccessRequest.Roles)] =
            [
                $"Los siguientes roles no existen, están inactivos o fueron eliminados: {string.Join(", ", invalidRoleNames)}."
            ];
        }

        var catalogLookup = BuildCatalogLookup();
        var inputs = exceptions ?? Array.Empty<UserPermissionExceptionInputDto>();
        var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var invalidKeys = new List<string>();
        var duplicateKeys = new List<string>();
        var selectedExceptions = new List<UserPermissionExceptionRow>();

        foreach (var input in inputs)
        {
            if (input is null)
            {
                invalidKeys.Add("(vacía)");
                continue;
            }

            var modulo = (input.Modulo ?? string.Empty).Trim();
            var accion = (input.Accion ?? string.Empty).Trim();
            var key = PermissionKey.Build(modulo, accion);

            if (string.IsNullOrWhiteSpace(modulo) ||
                string.IsNullOrWhiteSpace(accion) ||
                modulo.Length > 120 ||
                accion.Length > 12 ||
                !catalogLookup.TryGetValue(key, out var canonical))
            {
                invalidKeys.Add(key);
                continue;
            }

            if (!seenKeys.Add(key))
            {
                duplicateKeys.Add(key);
                continue;
            }

            selectedExceptions.Add(new UserPermissionExceptionRow(
                canonical.Modulo,
                canonical.Accion,
                input.Permitido));
        }

        if (invalidKeys.Count > 0 || duplicateKeys.Count > 0)
        {
            var messages = new List<string>();

            if (invalidKeys.Count > 0)
            {
                messages.Add(
                    $"Las siguientes claves de permiso no existen en el catálogo vigente: {string.Join(", ", invalidKeys)}.");
            }

            if (duplicateKeys.Count > 0)
            {
                messages.Add(
                    $"Las siguientes claves de permiso están duplicadas: {string.Join(", ", duplicateKeys)}.");
            }

            errors[nameof(UpdateUserAccessRequest.Excepciones)] = messages.ToArray();
        }

        return (selectedRoles, selectedExceptions, errors);
    }

    private static string ResolveInvitationState(InvitacionUsuario invitation, DateTime now)
    {
        if (invitation.UsadoEn is not null)
        {
            return "Aceptada";
        }

        if (invitation.CanceladaEn is not null)
        {
            return "Cancelada";
        }

        return invitation.ExpiraEn <= now ? "Expirada" : "Pendiente";
    }

    private async Task<(List<Rol> SelectedRoles, List<string> InvalidNames)> ResolveActiveRolesAsync(
        IReadOnlyCollection<string> roleNames,
        CancellationToken ct)
    {
        var availableRoles = await _roles.ListNotDeletedAsync(ct);
        var rolesByName = availableRoles
            .GroupBy(r => r.Nombre, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var selectedRoles = new List<Rol>();
        var invalidNames = new List<string>();

        foreach (var roleName in roleNames)
        {
            if (!rolesByName.TryGetValue(roleName, out var role) || role.Estado != RolEstado.Activo)
            {
                invalidNames.Add(roleName);
                continue;
            }

            selectedRoles.Add(role);
        }

        return (selectedRoles, invalidNames);
    }

    private Dictionary<string, (string Modulo, string Accion)> BuildCatalogLookup()
    {
        var lookup = new Dictionary<string, (string Modulo, string Accion)>(StringComparer.OrdinalIgnoreCase);

        foreach (var module in _permissionCatalog.GetCatalog())
        {
            foreach (var action in module.Acciones)
            {
                lookup.TryAdd(
                    PermissionKey.Build(module.Modulo, action),
                    (module.Modulo, action));
            }
        }

        return lookup;
    }

    private static PermissionDto[] ToPermissionDtos(
        IEnumerable<(string Modulo, string Accion)> permissions) =>
        permissions
            .GroupBy(p => PermissionKey.Build(p.Modulo, p.Accion), StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderBy(p => p.Modulo, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.Accion, StringComparer.OrdinalIgnoreCase)
            .Select(p => new PermissionDto
            {
                Modulo = p.Modulo,
                Accion = p.Accion,
            })
            .ToArray();

    private async Task AddAuditAsync(
        string accion,
        string entidad,
        string? entidadId,
        string resumen,
        object? datosAntes,
        object? datosDespues,
        CancellationToken ct,
        DateTime? creadoEn = null)
    {
        await _auditorias.AddAsync(
            new AuditoriaAcceso
            {
                ActorUsuarioId = _currentUser.UsuarioId,
                Accion = Truncate(accion, 60),
                Entidad = Truncate(entidad, 40),
                EntidadId = string.IsNullOrWhiteSpace(entidadId) ? null : Truncate(entidadId, 80),
                Resumen = Truncate(resumen, 500),
                DatosAntes = datosAntes is null
                    ? null
                    : JsonSerializer.Serialize(datosAntes, AuditJsonOptions),
                DatosDespues = datosDespues is null
                    ? null
                    : JsonSerializer.Serialize(datosDespues, AuditJsonOptions),
                CreadoEn = creadoEn ?? _timeProvider.GetUtcNow().UtcDateTime,
            },
            ct);
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];

    private static object[] ToPermissionSnapshot(IEnumerable<PermissionDto> permissions) =>
        permissions
            .Where(p => p is not null)
            .Select(p => new
            {
                Modulo = (p.Modulo ?? string.Empty).Trim(),
                Accion = (p.Accion ?? string.Empty).Trim(),
            })
            .Where(p => p.Modulo.Length > 0 && p.Accion.Length > 0)
            .DistinctBy(
                p => PermissionKey.Build(p.Modulo, p.Accion),
                StringComparer.OrdinalIgnoreCase)
            .OrderBy(p => p.Modulo, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.Accion, StringComparer.OrdinalIgnoreCase)
            .Select(p => (object)new { modulo = p.Modulo, accion = p.Accion })
            .ToArray();

    private static object[] ToExceptionSnapshot(IEnumerable<UserPermissionExceptionRow> exceptions) =>
        exceptions
            .OrderBy(e => e.Modulo, StringComparer.OrdinalIgnoreCase)
            .ThenBy(e => e.Accion, StringComparer.OrdinalIgnoreCase)
            .Select(e => (object)new
            {
                modulo = e.Modulo,
                accion = e.Accion,
                permitido = e.Permitido,
            })
            .ToArray();

    private static string FormatRoleList(IEnumerable<string> roles)
    {
        var list = roles
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return list.Length == 0 ? "sin roles" : string.Join(", ", list);
    }

    private static bool TryNormalizeRole(
        string? rawNombre,
        string? rawDescripcion,
        out string nombre,
        out string? descripcion,
        out Dictionary<string, string[]> errors)
    {
        nombre = (rawNombre ?? string.Empty).Trim();
        descripcion = null;
        errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(nombre))
        {
            errors[nameof(UpsertRoleRequest.Nombre)] = ["Nombre es requerido."];
            return false;
        }

        if (nombre.Length > 50)
        {
            errors[nameof(UpsertRoleRequest.Nombre)] = ["Nombre no puede exceder 50 caracteres."];
            return false;
        }

        var descripcionValue = (rawDescripcion ?? string.Empty).Trim();
        descripcion = string.IsNullOrWhiteSpace(descripcionValue) ? null : descripcionValue;

        if (descripcion is not null && descripcion.Length > 250)
        {
            errors[nameof(UpsertRoleRequest.Descripcion)] = ["Descripcion no puede exceder 250 caracteres."];
            return false;
        }

        return true;
    }
}
