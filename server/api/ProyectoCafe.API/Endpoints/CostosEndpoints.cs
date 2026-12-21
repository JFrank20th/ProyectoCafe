using Microsoft.AspNetCore.Mvc;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Application.Services;

namespace ProyectoCafe.API.Endpoints;

public static class CostosEndpoints
{
    public static IEndpointRouteBuilder MapCostosEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("/api/v1/costos")
            .WithTags("Costos");

        MapParametros(group);
        MapCostosLotes(group);
        MapRentabilidad(group);

        group.MapGet("/conceptos-sugeridos", () =>
            Results.Ok(CostoLoteService.ConceptosSugeridos))
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosLotes,
            Permissions.Actions.Ver));

        return endpoints;
    }

    private static void MapParametros(IEndpointRouteBuilder group)
    {
        var parametros = group.MapGroup("/parametros");

        parametros.MapGet("", async (
            [FromServices] ParametroCosteoService service,
            CancellationToken ct) =>
        {
            var result = await service.GetParametrosAsync(ct);
            return Results.Ok(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosLotes,
            Permissions.Actions.Ver));

        parametros.MapPut("", async (
            [FromBody] UpsertParametroCosteoRequest request,
            [FromServices] ParametroCosteoService service,
            HttpContext http,
            CancellationToken ct) =>
        {
            var result = await service.UpdateParametrosAsync(request, ct, GetUsuarioId(http));
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosLotes,
            Permissions.Actions.Editar));
    }

    private static void MapCostosLotes(IEndpointRouteBuilder group)
    {
        var lotes = group.MapGroup("/lotes/{loteId:int}");

        lotes.MapGet("/costos", async (
            int loteId,
            [FromServices] CostoLoteService service,
            CancellationToken ct) =>
        {
            var result = await service.ListarCostosAsync(loteId, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosLotes,
            Permissions.Actions.Ver));

        lotes.MapGet("/costeo", async (
            int loteId,
            [FromServices] CostoLoteCalculadora calculadora,
            CancellationToken ct) =>
        {
            var result = await calculadora.CalcularCosteoAsync(loteId, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosLotes,
            Permissions.Actions.Ver));

        lotes.MapPost("/costos", async (
            int loteId,
            [FromBody] RegistrarCostoLoteRequest request,
            [FromServices] CostoLoteService service,
            HttpContext http,
            CancellationToken ct) =>
        {
            var result = await service.RegistrarCostoAsync(
                loteId,
                request,
                GetUsuarioId(http),
                ct);

            if (!result.IsSuccess)
            {
                return Failure(result);
            }

            return Results.Created(
                $"/api/v1/costos/lotes/{loteId}/costos/{result.Value!.CostoLoteId}",
                result.Value);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosLotes,
            Permissions.Actions.Crear));

        lotes.MapPut("/costos/{id:int}", async (
            int loteId,
            int id,
            [FromBody] ActualizarCostoLoteRequest request,
            [FromServices] CostoLoteService service,
            HttpContext http,
            CancellationToken ct) =>
        {
            var result = await service.ActualizarCostoAsync(
                loteId,
                id,
                request,
                GetUsuarioId(http),
                ct);

            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosLotes,
            Permissions.Actions.Editar));

        lotes.MapDelete("/costos/{id:int}", async (
            int loteId,
            int id,
            [FromServices] CostoLoteService service,
            HttpContext http,
            CancellationToken ct) =>
        {
            var result = await service.AnularCostoAsync(
                loteId,
                id,
                GetUsuarioId(http),
                ct);

            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosLotes,
            Permissions.Actions.Eliminar));
    }

    private static void MapRentabilidad(IEndpointRouteBuilder group)
    {
        var rentabilidad = group.MapGroup("/rentabilidad");

        group.MapGet("/lotes/{loteId:int}/rentabilidad", async (
            int loteId,
            [FromQuery] string? periodo,
            [FromServices] RentabilidadService service,
            CancellationToken ct) =>
        {
            var result = await service.GetLoteAsync(loteId, periodo, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosRentabilidad,
            Permissions.Actions.Ver));

        rentabilidad.MapGet("/resumen", async (
            [FromQuery] string? periodo,
            [FromQuery] bool? incluirSinVentas,
            [FromServices] RentabilidadService service,
            CancellationToken ct) =>
        {
            var result = await service.GetResumenAsync(
                periodo,
                ct,
                incluirSinVentas ?? false);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosRentabilidad,
            Permissions.Actions.Ver));

        rentabilidad.MapPost("/simulacion", async (
            [FromBody] SimulacionRequest request,
            [FromServices] RentabilidadService service,
            CancellationToken ct) =>
        {
            var result = await service.SimularAsync(request, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosRentabilidad,
            Permissions.Actions.Ver));
    }

    private static int? GetUsuarioId(HttpContext http) =>
        int.TryParse(http.User.FindFirst("uid")?.Value, out var usuarioId)
            ? usuarioId
            : null;

    private static IResult Failure(OperationResult result) =>
        result.Status switch
        {
            OperationStatus.NotFound => Results.NotFound(),
            OperationStatus.ValidationFailed => Results.ValidationProblem(
                result.Errors.ToDictionary(pair => pair.Key, pair => pair.Value)),
            OperationStatus.Conflict => Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Conflicto de concurrencia",
                detail: "El registro fue modificado por otra operación. Vuelva a consultar e intentar de nuevo."),
            _ => Results.Problem(),
        };
}
