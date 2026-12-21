using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.DTOs.Administration;

public sealed class UserDto
{
    public required int UsuarioId { get; set; }
    public required string Email { get; set; }
    public required string Name { get; set; }
    public required UsuarioEstado Estado { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? UltimoLoginEn { get; set; }
    public string[] Roles { get; set; } = Array.Empty<string>();
    public int AjustesCount { get; set; }
}

public sealed class UserAccessOptionsDto
{
    public required IReadOnlyList<UserAccessRoleOptionDto> Roles { get; set; }
    public required IReadOnlyList<PermissionCatalogOptionDto> Catalogo { get; set; }
}

public sealed class UserAccessRoleOptionDto
{
    public required int RolId { get; set; }
    public required string Nombre { get; set; }
    public string? Descripcion { get; set; }
    public required bool EsPredefinido { get; set; }
    public IReadOnlyList<PermissionDto> Permisos { get; set; } = Array.Empty<PermissionDto>();
}

public sealed class PermissionCatalogOptionDto
{
    public required string Modulo { get; set; }
    public required string[] Acciones { get; set; }
}

public sealed class UserAccessDto
{
    public required int UsuarioId { get; set; }
    public string[] Roles { get; set; } = Array.Empty<string>();
    public IReadOnlyList<UserPermissionExceptionDto> Excepciones { get; set; } = Array.Empty<UserPermissionExceptionDto>();
    public IReadOnlyList<PermissionDto> PermisosHeredados { get; set; } = Array.Empty<PermissionDto>();
    public IReadOnlyList<PermissionDto> PermisosConcedidos { get; set; } = Array.Empty<PermissionDto>();
    public IReadOnlyList<PermissionDto> PermisosRevocados { get; set; } = Array.Empty<PermissionDto>();
    public IReadOnlyList<PermissionDto> PermisosEfectivos { get; set; } = Array.Empty<PermissionDto>();
}

public sealed class UserPermissionExceptionDto
{
    public required string Modulo { get; set; }
    public required string Accion { get; set; }
    public required bool Permitido { get; set; }
}

public sealed class UpdateUserAccessRequest
{
    public string[]? Roles { get; set; }
    public UserPermissionExceptionInputDto[]? Excepciones { get; set; }
}

public sealed class UserPermissionExceptionInputDto
{
    public string? Modulo { get; set; }
    public string? Accion { get; set; }
    public bool Permitido { get; set; }
}

public sealed class UpdateUserRolesRequest
{
    public string[]? Roles { get; set; }
}

public sealed class RoleDto
{
    public required int RolId { get; set; }
    public required string Nombre { get; set; }
    public string? Descripcion { get; set; }
    public required RolEstado Estado { get; set; }
    public bool EsPredefinido { get; set; }
    public int PermisosCount { get; set; }
    public int UsuariosActivosCount { get; set; }
}

public sealed class UpsertRoleRequest
{
    public string? Nombre { get; set; }
    public string? Descripcion { get; set; }
    public RolEstado? Estado { get; set; }
}

public sealed class DuplicateRoleRequest
{
    public string? Nombre { get; set; }
    public string? Descripcion { get; set; }
}

public sealed class PermissionDto
{
    public string? Modulo { get; set; }
    public string? Accion { get; set; }
}

public sealed class UpdateRolePermissionsRequest
{
    public PermissionDto[]? Permissions { get; set; }
}

public sealed class CreateUserInvitationRequest
{
    public string? Email { get; set; }
    public string? Name { get; set; }
    public string[]? Roles { get; set; }
    public UserPermissionExceptionInputDto[]? Excepciones { get; set; }
}

public sealed class CreateUserInvitationResponse
{
    public required int InvitacionId { get; set; }
    public required string Email { get; set; }
    public required DateTime ExpiraEn { get; set; }
    public required string Token { get; set; }
}

public sealed class UserInvitationDto
{
    public required int InvitacionId { get; set; }
    public required string Email { get; set; }
    public required string Name { get; set; }
    public string[] Roles { get; set; } = Array.Empty<string>();
    public required string Estado { get; set; }
    public required DateTime CreadoEn { get; set; }
    public required DateTime ExpiraEn { get; set; }
    public DateTime? UsadoEn { get; set; }
}

public sealed class AccessReviewDto
{
    public required AccessReviewSummaryDto Resumen { get; set; }
    public IReadOnlyList<AccessReviewUserDto> UsuariosSinRol { get; set; } = Array.Empty<AccessReviewUserDto>();
    public IReadOnlyList<AccessReviewRoleDto> RolesSinUsuarios { get; set; } = Array.Empty<AccessReviewRoleDto>();
    public IReadOnlyList<AccessReviewNewPermissionDto> PermisosNuevos { get; set; } =
        Array.Empty<AccessReviewNewPermissionDto>();
    public IReadOnlyList<AccessReviewChangeDto> CambiosRecientes { get; set; } =
        Array.Empty<AccessReviewChangeDto>();
}

public sealed class AccessReviewSummaryDto
{
    public required int UsuariosActivos { get; set; }
    public required int RolesActivos { get; set; }
    public required int UsuariosSinRolActivo { get; set; }
    public required int RolesSinUsuariosActivos { get; set; }
    public required int UsuariosConAjustes { get; set; }
    public required int RolesPredefinidos { get; set; }
}

public sealed class AccessReviewUserDto
{
    public required int UsuarioId { get; set; }
    public required string Email { get; set; }
    public required string Name { get; set; }
    public required UsuarioEstado Estado { get; set; }
}

public sealed class AccessReviewRoleDto
{
    public required int RolId { get; set; }
    public required string Nombre { get; set; }
    public required bool EsPredefinido { get; set; }
}

public sealed class AccessReviewNewPermissionDto
{
    public required string Modulo { get; set; }
    public required string Accion { get; set; }
    public required DateTime DetectadoEn { get; set; }
}

public sealed class AccessReviewChangeDto
{
    public string? ActorEmail { get; set; }
    public string? ActorNombre { get; set; }
    public required string Accion { get; set; }
    public required string Entidad { get; set; }
    public string? EntidadId { get; set; }
    public required string Resumen { get; set; }
    public required DateTime CreadoEn { get; set; }
}

public sealed class ReviewPermissionCatalogResponse
{
    public required int Actualizados { get; set; }
}
