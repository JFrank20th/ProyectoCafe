using Microsoft.AspNetCore.Mvc;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Administration;
using ProyectoCafe.Application.Services;

namespace ProyectoCafe.API.Endpoints;

public static class AdminEndpoints
{
    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("/api/v1/admin")
            .WithTags("Admin");

        group.MapGet("/users", async (
            [FromServices] AdministrationService administration,
            CancellationToken ct) =>
        {
            var users = await administration.GetUsersAsync(ct);
            return Results.Ok(users);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver));

        group.MapGet("/users/access-options", async (
            [FromServices] AdministrationService administration,
            CancellationToken ct) =>
        {
            var options = await administration.GetUserAccessOptionsAsync(ct);
            return Results.Ok(options);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver));

        group.MapGet("/users/{id:int}/access", async (
            int id,
            [FromServices] AdministrationService administration,
            CancellationToken ct) =>
        {
            var result = await administration.GetUserAccessAsync(id, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver));

        group.MapPut("/users/{id:int}/access", async (
            int id,
            [FromBody] UpdateUserAccessRequest request,
            [FromServices] AdministrationService administration,
            CancellationToken ct) =>
        {
            var result = await administration.UpdateUserAccessAsync(id, request, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar));

        group.MapPost("/users/{id:int}/activate", async (
            int id,
            [FromServices] AdministrationService administration,
            CancellationToken ct) =>
        {
            var updated = await administration.ActivateUserAsync(id, ct);
            return updated ? Results.NoContent() : Results.NotFound();
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar));

        group.MapPost("/users/{id:int}/activate-with-access", async (
            int id,
            [FromBody] UpdateUserAccessRequest request,
            [FromServices] AdministrationService administration,
            CancellationToken ct) =>
        {
            var result = await administration.ActivateUserWithAccessAsync(id, request, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar));

        group.MapPost("/users/invitations", async (
            [FromBody] CreateUserInvitationRequest request,
            [FromServices] AdministrationService administration,
            CancellationToken ct) =>
        {
            var result = await administration.CreateInvitationAsync(request, ct);
            if (!result.IsSuccess)
            {
                return Failure(result);
            }

            return Results.Created(
                $"/api/v1/admin/users/invitations/{result.Value!.InvitacionId}",
                result.Value);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Crear));

        group.MapGet("/users/invitations", async (
            [FromServices] AdministrationService administration,
            CancellationToken ct) =>
        {
            var invitations = await administration.GetInvitationsAsync(ct);
            return Results.Ok(invitations);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver));

        group.MapDelete("/users/invitations/{id:int}", async (
            int id,
            [FromServices] AdministrationService administration,
            CancellationToken ct) =>
        {
            var result = await administration.CancelInvitationAsync(id, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar));

        group.MapPost("/users/{id:int}/deactivate", async (
            int id,
            [FromServices] AdministrationService administration,
            CancellationToken ct) =>
        {
            var result = await administration.DeactivateUserAsync(id, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar));

        group.MapDelete("/users/{id:int}", async (
            int id,
            [FromServices] AdministrationService administration,
            CancellationToken ct) =>
        {
            var result = await administration.DeleteUserAsync(id, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Eliminar));

        group.MapPut("/users/{id:int}/roles", async (
            int id,
            [FromBody] UpdateUserRolesRequest request,
            [FromServices] AdministrationService administration,
            CancellationToken ct) =>
        {
            var result = await administration.UpdateUserRolesAsync(id, request, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Editar));

        group.MapGet("/roles", async (
            [FromServices] AdministrationService administration,
            CancellationToken ct) =>
        {
            var roles = await administration.GetRolesAsync(ct);
            return Results.Ok(roles);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.AdministracionRoles, Permissions.Actions.Ver));

        group.MapPost("/roles", async (
            [FromBody] UpsertRoleRequest request,
            [FromServices] AdministrationService administration,
            HttpContext http,
            CancellationToken ct) =>
        {
            var result = await administration.CreateRoleAsync(request, ct);
            if (!result.IsSuccess)
            {
                return Failure(result);
            }

            var basePath = http.Request.Path.Value?.TrimEnd('/') ?? string.Empty;
            return Results.Created($"{basePath}/{result.Value}", new { rolId = result.Value });
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.AdministracionRoles, Permissions.Actions.Crear));

        group.MapPost("/roles/{id:int}/duplicate", async (
            int id,
            [FromBody] DuplicateRoleRequest request,
            [FromServices] AdministrationService administration,
            CancellationToken ct) =>
        {
            var result = await administration.DuplicateRoleAsync(id, request, ct);
            if (!result.IsSuccess)
            {
                return Failure(result);
            }

            return Results.Created($"/api/v1/admin/roles/{result.Value}", new { rolId = result.Value });
        })
        .RequireAuthorization(
            Permissions.Policy(Permissions.Modulos.AdministracionRoles, Permissions.Actions.Crear),
            Permissions.Policy(Permissions.Modulos.AdministracionPermisos, Permissions.Actions.Editar));

        group.MapPut("/roles/{id:int}", async (
            int id,
            [FromBody] UpsertRoleRequest request,
            [FromServices] AdministrationService administration,
            CancellationToken ct) =>
        {
            var result = await administration.UpdateRoleAsync(id, request, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.AdministracionRoles, Permissions.Actions.Editar));

        group.MapDelete("/roles/{id:int}", async (
            int id,
            [FromServices] AdministrationService administration,
            CancellationToken ct) =>
        {
            var result = await administration.DeleteRoleAsync(id, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.AdministracionRoles, Permissions.Actions.Eliminar));

        group.MapGet("/roles/{id:int}/permissions", async (
            int id,
            [FromServices] AdministrationService administration,
            CancellationToken ct) =>
        {
            var result = await administration.GetRolePermissionsAsync(id, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.AdministracionPermisos, Permissions.Actions.Ver));

        group.MapPut("/roles/{id:int}/permissions", async (
            int id,
            [FromBody] UpdateRolePermissionsRequest request,
            [FromServices] AdministrationService administration,
            CancellationToken ct) =>
        {
            var result = await administration.UpdateRolePermissionsAsync(id, request, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.AdministracionPermisos, Permissions.Actions.Editar));

        group.MapGet("/access/review", async (
            [FromServices] AdministrationService administration,
            CancellationToken ct) =>
        {
            var review = await administration.GetAccessReviewAsync(ct);
            return Results.Ok(review);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.AdministracionUsuarios, Permissions.Actions.Ver));

        group.MapPost("/permissions/catalog/review", async (
            [FromServices] AdministrationService administration,
            CancellationToken ct) =>
        {
            var result = await administration.ReviewPermissionCatalogAsync(ct);
            return Results.Ok(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.AdministracionPermisos, Permissions.Actions.Editar));

        group.MapGet("/permissions/catalog", (
            [FromServices] AdministrationService administration) =>
        {
            var data = administration.GetPermissionCatalog()
                .Select(m => new
                {
                    modulo = m.Modulo,
                    acciones = m.Acciones
                })
                .ToArray();

            return Results.Ok(data);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.AdministracionPermisos, Permissions.Actions.Ver));

        return endpoints;
    }

    private static IResult Failure(OperationResult result) =>
        result.Status switch
        {
            OperationStatus.NotFound => Results.NotFound(),
            OperationStatus.ValidationFailed => Results.ValidationProblem(
                result.Errors.ToDictionary(pair => pair.Key, pair => pair.Value)),
            OperationStatus.Conflict => Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: string.IsNullOrWhiteSpace(result.Detail) ? "Conflicto de concurrencia" : "Conflicto",
                detail: string.IsNullOrWhiteSpace(result.Detail)
                    ? "El registro fue modificado por otra operación. Vuelva a consultar e intentar de nuevo."
                    : result.Detail),
            _ => Results.Problem(),
        };
}
