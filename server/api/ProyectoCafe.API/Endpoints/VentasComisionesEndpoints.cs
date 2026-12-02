using Microsoft.AspNetCore.Mvc;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Application.Services;

namespace ProyectoCafe.API.Endpoints;

public static partial class VentasEndpoints
{
    private static void MapVentasComisiones(IEndpointRouteBuilder group)
    {
        MapVendedores(group);
        MapReglasComision(group);
        MapComisiones(group);
    }

    private static void MapVendedores(IEndpointRouteBuilder group)
    {
        var vendedores = group.MapGroup("/vendedores");

        vendedores.MapGet("", async (
            [FromServices] VendedorService service,
            CancellationToken ct) =>
        {
            var list = await service.GetVendedoresAsync(ct);
            return Results.Ok(list);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.VentasVendedores,
            Permissions.Actions.Ver));

        vendedores.MapGet("/{id:int}", async (
            int id,
            [FromServices] VendedorService service,
            CancellationToken ct) =>
        {
            var result = await service.GetVendedorAsync(id, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.VentasVendedores,
            Permissions.Actions.Ver));

        vendedores.MapPost("", async (
            [FromBody] UpsertVendedorRequest request,
            [FromServices] VendedorService service,
            CancellationToken ct) =>
        {
            var result = await service.CreateVendedorAsync(request, ct);
            if (!result.IsSuccess)
            {
                return Failure(result);
            }

            return Results.Created(
                $"/api/v1/ventas/vendedores/{result.Value}",
                new { vendedorId = result.Value });
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.VentasVendedores,
            Permissions.Actions.Crear));

        vendedores.MapPut("/{id:int}", async (
            int id,
            [FromBody] UpsertVendedorRequest request,
            [FromServices] VendedorService service,
            CancellationToken ct) =>
        {
            var result = await service.UpdateVendedorAsync(id, request, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.VentasVendedores,
            Permissions.Actions.Editar));

        vendedores.MapDelete("/{id:int}", async (
            int id,
            [FromServices] VendedorService service,
            CancellationToken ct) =>
        {
            var result = await service.DeleteVendedorAsync(id, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.VentasVendedores,
            Permissions.Actions.Eliminar));
    }

    private static void MapReglasComision(IEndpointRouteBuilder group)
    {
        var reglas = group.MapGroup("/reglas-comision");

        reglas.MapGet("", async (
            [FromServices] ReglaComisionService service,
            CancellationToken ct) =>
        {
            var list = await service.GetReglasAsync(ct);
            return Results.Ok(list);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.VentasComisiones,
            Permissions.Actions.Ver));

        reglas.MapGet("/{id:int}", async (
            int id,
            [FromServices] ReglaComisionService service,
            CancellationToken ct) =>
        {
            var result = await service.GetReglaAsync(id, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.VentasComisiones,
            Permissions.Actions.Ver));

        reglas.MapPost("", async (
            [FromBody] UpsertReglaComisionRequest request,
            [FromServices] ReglaComisionService service,
            CancellationToken ct) =>
        {
            var result = await service.CreateReglaAsync(request, ct);
            if (!result.IsSuccess)
            {
                return Failure(result);
            }

            return Results.Created(
                $"/api/v1/ventas/reglas-comision/{result.Value}",
                new { reglaComisionId = result.Value });
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.VentasComisiones,
            Permissions.Actions.Editar));

        reglas.MapPut("/{id:int}", async (
            int id,
            [FromBody] UpsertReglaComisionRequest request,
            [FromServices] ReglaComisionService service,
            CancellationToken ct) =>
        {
            var result = await service.UpdateReglaAsync(id, request, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.VentasComisiones,
            Permissions.Actions.Editar));

        reglas.MapDelete("/{id:int}", async (
            int id,
            [FromServices] ReglaComisionService service,
            CancellationToken ct) =>
        {
            // No existe Ventas.Comisiones:Eliminar; retirar una regla es una
            // edición de estado.
            var result = await service.DeleteReglaAsync(id, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.VentasComisiones,
            Permissions.Actions.Editar));
    }

    private static void MapComisiones(IEndpointRouteBuilder group)
    {
        var comisiones = group.MapGroup("/comisiones");

        comisiones.MapGet("", async (
            int? vendedorId,
            int? estado,
            DateTime? fechaDesde,
            DateTime? fechaHasta,
            [FromServices] ComisionVentaService service,
            CancellationToken ct) =>
        {
            var filtro = new ComisionVentaFiltro
            {
                VendedorId = vendedorId,
                EstadoComision = estado,
                FechaDesde = fechaDesde,
                FechaHasta = fechaHasta,
            };

            var list = await service.GetComisionesAsync(filtro, ct);
            return Results.Ok(list);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.VentasComisiones,
            Permissions.Actions.Ver));

        comisiones.MapGet("/{id:int}", async (
            int id,
            [FromServices] ComisionVentaService service,
            CancellationToken ct) =>
        {
            var result = await service.GetComisionAsync(id, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.VentasComisiones,
            Permissions.Actions.Ver));

        comisiones.MapPost("/{id:int}/pagar", async (
            int id,
            [FromBody] PagarComisionVentaRequest request,
            [FromServices] ComisionVentaService service,
            HttpContext http,
            CancellationToken ct) =>
        {
            var result = await service.MarcarPagadaAsync(
                id,
                request,
                GetUsuarioId(http),
                ct);

            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.VentasComisiones,
            Permissions.Actions.Editar));

        comisiones.MapPost("/{id:int}/anular", async (
            int id,
            [FromBody] AnularComisionVentaRequest request,
            [FromServices] ComisionVentaService service,
            HttpContext http,
            CancellationToken ct) =>
        {
            var result = await service.AnularAsync(
                id,
                request.Motivo ?? string.Empty,
                GetUsuarioId(http),
                ct);

            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.VentasComisiones,
            Permissions.Actions.Anular));
    }

    private static int? GetUsuarioId(HttpContext http) =>
        int.TryParse(http.User.FindFirst("uid")?.Value, out var usuarioId)
            ? usuarioId
            : null;
}
