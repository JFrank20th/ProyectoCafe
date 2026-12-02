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

        MapConceptos(group);
        MapTarifas(group);
        MapParametros(group);
        MapCostosLotes(group);
        MapRentabilidad(group);

        return endpoints;
    }

    private static void MapConceptos(IEndpointRouteBuilder group)
    {
        var conceptos = group.MapGroup("/conceptos");

        conceptos.MapGet("", async (
            [FromServices] ConceptoCostoService service,
            CancellationToken ct) =>
        {
            var list = await service.GetConceptosAsync(ct);
            return Results.Ok(list);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosConceptos,
            Permissions.Actions.Ver));

        conceptos.MapGet("/{id:int}", async (
            int id,
            [FromServices] ConceptoCostoService service,
            CancellationToken ct) =>
        {
            var result = await service.GetConceptoAsync(id, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosConceptos,
            Permissions.Actions.Ver));

        conceptos.MapPost("", async (
            [FromBody] UpsertConceptoCostoRequest request,
            [FromServices] ConceptoCostoService service,
            HttpContext http,
            CancellationToken ct) =>
        {
            var result = await service.CreateConceptoAsync(request, ct, GetUsuarioId(http));
            if (!result.IsSuccess)
            {
                return Failure(result);
            }

            return Results.Created(
                $"/api/v1/costos/conceptos/{result.Value}",
                new { conceptoCostoId = result.Value });
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosConceptos,
            Permissions.Actions.Crear));

        conceptos.MapPut("/{id:int}", async (
            int id,
            [FromBody] UpsertConceptoCostoRequest request,
            [FromServices] ConceptoCostoService service,
            HttpContext http,
            CancellationToken ct) =>
        {
            var result = await service.UpdateConceptoAsync(id, request, ct, GetUsuarioId(http));
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosConceptos,
            Permissions.Actions.Editar));

        conceptos.MapDelete("/{id:int}", async (
            int id,
            [FromServices] ConceptoCostoService service,
            HttpContext http,
            CancellationToken ct) =>
        {
            var result = await service.DeleteConceptoAsync(id, ct, GetUsuarioId(http));
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosConceptos,
            Permissions.Actions.Eliminar));

        conceptos.MapPost("/plantilla", async (
            [FromServices] ConceptoCostoService service,
            HttpContext http,
            CancellationToken ct) =>
        {
            var result = await service.CreatePlantillaAsync(ct, GetUsuarioId(http));
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosConceptos,
            Permissions.Actions.Crear));

        conceptos.MapGet("/{id:int}/tarifas", async (
            int id,
            [FromServices] ConceptoCostoService service,
            CancellationToken ct) =>
        {
            var list = await service.GetTarifasAsync(id, ct);
            return Results.Ok(list);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosConceptos,
            Permissions.Actions.Ver));

        conceptos.MapPost("/{id:int}/tarifas", async (
            int id,
            [FromBody] UpsertTarifaConceptoRequest request,
            [FromServices] ConceptoCostoService service,
            HttpContext http,
            CancellationToken ct) =>
        {
            var result = await service.CreateTarifaAsync(id, request, ct, GetUsuarioId(http));
            if (!result.IsSuccess)
            {
                return Failure(result);
            }

            return Results.Created(
                $"/api/v1/costos/tarifas/{result.Value}",
                new { tarifaConceptoId = result.Value });
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosConceptos,
            Permissions.Actions.Crear));
    }

    private static void MapTarifas(IEndpointRouteBuilder group)
    {
        var tarifas = group.MapGroup("/tarifas");

        tarifas.MapGet("/{id:int}", async (
            int id,
            [FromServices] ConceptoCostoService service,
            CancellationToken ct) =>
        {
            var result = await service.GetTarifaAsync(id, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosConceptos,
            Permissions.Actions.Ver));

        tarifas.MapPut("/{id:int}", async (
            int id,
            [FromBody] UpsertTarifaConceptoRequest request,
            [FromServices] ConceptoCostoService service,
            HttpContext http,
            CancellationToken ct) =>
        {
            var result = await service.UpdateTarifaAsync(id, request, ct, GetUsuarioId(http));
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosConceptos,
            Permissions.Actions.Editar));

        tarifas.MapDelete("/{id:int}", async (
            int id,
            [FromServices] ConceptoCostoService service,
            HttpContext http,
            CancellationToken ct) =>
        {
            var result = await service.DeleteTarifaAsync(id, ct, GetUsuarioId(http));
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosConceptos,
            Permissions.Actions.Eliminar));
    }

    private static void MapParametros(IEndpointRouteBuilder group)
    {
        var parametros = group.MapGroup("/parametros");

        parametros.MapGet("", async (
            [FromServices] ConceptoCostoService service,
            CancellationToken ct) =>
        {
            var result = await service.GetParametrosAsync(ct);
            return Results.Ok(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosConceptos,
            Permissions.Actions.Ver));

        parametros.MapPut("", async (
            [FromBody] UpsertParametroCosteoRequest request,
            [FromServices] ConceptoCostoService service,
            HttpContext http,
            CancellationToken ct) =>
        {
            var result = await service.UpdateParametrosAsync(request, ct, GetUsuarioId(http));
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosConceptos,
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

        lotes.MapPost("/ajustes", async (
            int loteId,
            [FromBody] RegistrarAjusteCostoLoteRequest request,
            [FromServices] CostoLoteService service,
            HttpContext http,
            CancellationToken ct) =>
        {
            var result = await service.RegistrarAjusteAsync(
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
            [FromServices] RentabilidadService service,
            CancellationToken ct) =>
        {
            var result = await service.GetResumenAsync(periodo, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.CostosRentabilidad,
            Permissions.Actions.Ver));

        rentabilidad.MapGet("/alertas", async (
            [FromServices] RentabilidadService service,
            CancellationToken ct) =>
        {
            var alertas = await service.GetAlertasAsync(ct);
            return Results.Ok(alertas);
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
