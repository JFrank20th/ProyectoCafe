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
            string? desde,
            string? hasta,
            [FromServices] DashboardService service,
            CancellationToken ct) =>
        {
            var result = await service.GetVentasAsync(periodo, desde, hasta, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.VentasVentas,
            Permissions.Actions.Ver));

        group.MapGet("/compras", async (
            string? periodo,
            string? desde,
            string? hasta,
            [FromServices] DashboardService service,
            CancellationToken ct) =>
        {
            var result = await service.GetComprasAsync(periodo, desde, hasta, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasCompras,
            Permissions.Actions.Ver));

        group.MapGet("/inventario", async (
            string? periodo,
            string? desde,
            string? hasta,
            [FromServices] DashboardService service,
            CancellationToken ct) =>
        {
            var result = await service.GetInventarioAsync(periodo, desde, hasta, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.InventarioLotes,
            Permissions.Actions.Ver))
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.InventarioExistencias,
            Permissions.Actions.Ver));

        group.MapGet("/inventario/movimientos", async (
            string? periodo,
            string? desde,
            string? hasta,
            [FromServices] DashboardService service,
            CancellationToken ct) =>
        {
            var result = await service.GetMovimientosAsync(periodo, desde, hasta, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.InventarioMovimientos,
            Permissions.Actions.Ver))
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.InventarioLotes,
            Permissions.Actions.Ver));

        group.MapGet("/clientes", async (
            string? periodo,
            string? desde,
            string? hasta,
            [FromServices] DashboardService service,
            CancellationToken ct) =>
        {
            var result = await service.GetClientesAsync(periodo, desde, hasta, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.VentasClientes,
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
