using Microsoft.AspNetCore.Mvc;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.Services;

namespace ProyectoCafe.API.Endpoints;

public static class DashboardEndpoints
{
    public static IEndpointRouteBuilder MapDashboardEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("/api/v1/dashboard")
            .WithTags("Dashboard");

        group.MapGet("/ventas", async (
            string? periodo,
            [FromServices] DashboardService service,
            CancellationToken ct) =>
        {
            var result = await service.GetVentasAsync(periodo, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.VentasVentas,
            Permissions.Actions.Ver));

        return endpoints;
    }

    private static IResult Failure(OperationResult result) =>
        result.Status switch
        {
            OperationStatus.ValidationFailed => Results.ValidationProblem(
                result.Errors.ToDictionary(pair => pair.Key, pair => pair.Value)),
            _ => Results.Problem(),
        };
}
