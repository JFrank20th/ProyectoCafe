using Microsoft.AspNetCore.Mvc;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Application.Services;

namespace ProyectoCafe.API.Endpoints;

public static class ComprasCafeEndpoints
{
    public static IEndpointRouteBuilder MapComprasCafeEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("/api/v1/compras")
            .WithTags("Compras");

        MapCaficultores(group);
        MapTiposCompra(group);
        MapVariedades(group);
        MapIncentivos(group);
        MapCompras(group);
        MapInventario(group);

        return endpoints;
    }

    private static void MapCaficultores(IEndpointRouteBuilder group)
    {
        var caficultores = group.MapGroup("/caficultores");

        caficultores.MapGet("", async (
            [FromServices] CaficultorService service,
            CancellationToken ct) =>
        {
            var list = await service.GetCaficultoresAsync(ct);
            return Results.Ok(list);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasCaficultores,
            Permissions.Actions.Ver));

        caficultores.MapGet("/{id:int}", async (
            int id,
            [FromServices] CaficultorService service,
            CancellationToken ct) =>
        {
            var result = await service.GetCaficultorAsync(id, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasCaficultores,
            Permissions.Actions.Ver));

        caficultores.MapPost("", async (
            [FromBody] UpsertCaficultorRequest request,
            [FromServices] CaficultorService service,
            CancellationToken ct) =>
        {
            var result = await service.CreateCaficultorAsync(request, ct);
            if (!result.IsSuccess)
            {
                return Failure(result);
            }

            return Results.Created(
                $"/api/v1/compras/caficultores/{result.Value}",
                new { caficultorId = result.Value });
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasCaficultores,
            Permissions.Actions.Crear));

        caficultores.MapPut("/{id:int}", async (
            int id,
            [FromBody] UpsertCaficultorRequest request,
            [FromServices] CaficultorService service,
            CancellationToken ct) =>
        {
            var result = await service.UpdateCaficultorAsync(id, request, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasCaficultores,
            Permissions.Actions.Editar));

        caficultores.MapDelete("/{id:int}", async (
            int id,
            [FromServices] CaficultorService service,
            CancellationToken ct) =>
        {
            var result = await service.DeleteCaficultorAsync(id, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasCaficultores,
            Permissions.Actions.Eliminar));
    }

    private static void MapTiposCompra(IEndpointRouteBuilder group)
    {
        var tipos = group.MapGroup("/tipos-compra");

        tipos.MapGet("", async (
            [FromServices] CompraCafeCatalogoService service,
            CancellationToken ct) =>
        {
            var list = await service.GetTiposAsync(ct);
            return Results.Ok(list);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasTipos,
            Permissions.Actions.Ver));

        tipos.MapGet("/{id:int}", async (
            int id,
            [FromServices] CompraCafeCatalogoService service,
            CancellationToken ct) =>
        {
            var result = await service.GetTipoAsync(id, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasTipos,
            Permissions.Actions.Ver));

        tipos.MapPost("", async (
            [FromBody] UpsertTipoCompraCafeRequest request,
            [FromServices] CompraCafeCatalogoService service,
            CancellationToken ct) =>
        {
            var result = await service.CreateTipoAsync(request, ct);
            if (!result.IsSuccess)
            {
                return Failure(result);
            }

            return Results.Created(
                $"/api/v1/compras/tipos-compra/{result.Value}",
                new { tipoCompraCafeId = result.Value });
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasTipos,
            Permissions.Actions.Crear));

        tipos.MapPut("/{id:int}", async (
            int id,
            [FromBody] UpsertTipoCompraCafeRequest request,
            [FromServices] CompraCafeCatalogoService service,
            CancellationToken ct) =>
        {
            var result = await service.UpdateTipoAsync(id, request, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasTipos,
            Permissions.Actions.Editar));

        tipos.MapDelete("/{id:int}", async (
            int id,
            [FromServices] CompraCafeCatalogoService service,
            CancellationToken ct) =>
        {
            var result = await service.DeleteTipoAsync(id, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasTipos,
            Permissions.Actions.Eliminar));
    }

    private static void MapVariedades(IEndpointRouteBuilder group)
    {
        var variedades = group.MapGroup("/variedades");

        variedades.MapGet("", async (
            [FromServices] CompraCafeCatalogoService service,
            CancellationToken ct) =>
        {
            var list = await service.GetVariedadesAsync(ct);
            return Results.Ok(list);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasVariedades,
            Permissions.Actions.Ver));

        variedades.MapGet("/{id:int}", async (
            int id,
            [FromServices] CompraCafeCatalogoService service,
            CancellationToken ct) =>
        {
            var result = await service.GetVariedadAsync(id, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasVariedades,
            Permissions.Actions.Ver));

        variedades.MapPost("", async (
            [FromBody] UpsertVariedadCafeRequest request,
            [FromServices] CompraCafeCatalogoService service,
            CancellationToken ct) =>
        {
            var result = await service.CreateVariedadAsync(request, ct);
            if (!result.IsSuccess)
            {
                return Failure(result);
            }

            return Results.Created(
                $"/api/v1/compras/variedades/{result.Value}",
                new { variedadCafeId = result.Value });
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasVariedades,
            Permissions.Actions.Crear));

        variedades.MapPut("/{id:int}", async (
            int id,
            [FromBody] UpsertVariedadCafeRequest request,
            [FromServices] CompraCafeCatalogoService service,
            CancellationToken ct) =>
        {
            var result = await service.UpdateVariedadAsync(id, request, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasVariedades,
            Permissions.Actions.Editar));

        variedades.MapDelete("/{id:int}", async (
            int id,
            [FromServices] CompraCafeCatalogoService service,
            CancellationToken ct) =>
        {
            var result = await service.DeleteVariedadAsync(id, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasVariedades,
            Permissions.Actions.Eliminar));
    }

    private static void MapIncentivos(IEndpointRouteBuilder group)
    {
        var incentivos = group.MapGroup("/incentivos");

        incentivos.MapGet("", async (
            [FromServices] CompraCafeCatalogoService service,
            CancellationToken ct) =>
        {
            var list = await service.GetIncentivosAsync(ct);
            return Results.Ok(list);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasIncentivos,
            Permissions.Actions.Ver));

        incentivos.MapGet("/{id:int}", async (
            int id,
            [FromServices] CompraCafeCatalogoService service,
            CancellationToken ct) =>
        {
            var result = await service.GetIncentivoAsync(id, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasIncentivos,
            Permissions.Actions.Ver));

        incentivos.MapPost("", async (
            [FromBody] UpsertIncentivoCompraCafeRequest request,
            [FromServices] CompraCafeCatalogoService service,
            CancellationToken ct) =>
        {
            var result = await service.CreateIncentivoAsync(request, ct);
            if (!result.IsSuccess)
            {
                return Failure(result);
            }

            return Results.Created(
                $"/api/v1/compras/incentivos/{result.Value}",
                new { incentivoCompraCafeId = result.Value });
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasIncentivos,
            Permissions.Actions.Crear));

        incentivos.MapPut("/{id:int}", async (
            int id,
            [FromBody] UpsertIncentivoCompraCafeRequest request,
            [FromServices] CompraCafeCatalogoService service,
            CancellationToken ct) =>
        {
            var result = await service.UpdateIncentivoAsync(id, request, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasIncentivos,
            Permissions.Actions.Editar));

        incentivos.MapDelete("/{id:int}", async (
            int id,
            [FromServices] CompraCafeCatalogoService service,
            CancellationToken ct) =>
        {
            var result = await service.DeleteIncentivoAsync(id, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasIncentivos,
            Permissions.Actions.Eliminar));
    }

    private static void MapCompras(IEndpointRouteBuilder group)
    {
        var compras = group.MapGroup("/compras");

        compras.MapGet("", async (
            int? numeroCompra,
            int? caficultorId,
            int? tipoCompraCafeId,
            int? estado,
            DateTime? fechaDesde,
            DateTime? fechaHasta,
            [FromServices] CompraCafeService service,
            CancellationToken ct) =>
        {
            var filtro = new CompraCafeFiltro
            {
                NumeroCompra = numeroCompra,
                CaficultorId = caficultorId,
                TipoCompraCafeId = tipoCompraCafeId,
                Estado = estado,
                FechaDesde = fechaDesde,
                FechaHasta = fechaHasta,
            };

            var list = await service.GetComprasAsync(filtro, ct);
            return Results.Ok(list);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasCompras,
            Permissions.Actions.Ver));

        compras.MapGet("/{id:int}", async (
            int id,
            [FromServices] CompraCafeService service,
            CancellationToken ct) =>
        {
            var result = await service.GetCompraAsync(id, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasCompras,
            Permissions.Actions.Ver));

        compras.MapPost("", async (
            [FromBody] CreateCompraCafeRequest request,
            [FromServices] CompraCafeService service,
            HttpContext http,
            CancellationToken ct) =>
        {
            var uid = http.User.FindFirst("uid")?.Value;
            if (!int.TryParse(uid, out var usuarioId))
            {
                return Results.Unauthorized();
            }

            var result = await service.CreateCompraAsync(request, usuarioId, ct);
            if (!result.IsSuccess)
            {
                return Failure(result);
            }

            return Results.Created(
                $"/api/v1/compras/compras/{result.Value!.CompraCafeId}",
                result.Value);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasCompras,
            Permissions.Actions.Crear));

        compras.MapPost("/{id:int}/secado", async (
            int id,
            [FromBody] RegistrarSecadoCompraCafeRequest request,
            [FromServices] CompraCafeService service,
            HttpContext http,
            CancellationToken ct) =>
        {
            var uid = http.User.FindFirst("uid")?.Value;
            if (!int.TryParse(uid, out var usuarioId))
            {
                return Results.Unauthorized();
            }

            var result = await service.RegistrarSecadoAsync(id, request, usuarioId, ct);
            if (!result.IsSuccess)
            {
                return Failure(result);
            }

            return Results.Created(
                $"/api/v1/compras/compras/{id}",
                result.Value);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasSecado,
            Permissions.Actions.Crear));
    }

    private static void MapInventario(IEndpointRouteBuilder group)
    {
        var inventario = group.MapGroup("/inventario");

        inventario.MapGet("", async (
            int? numeroCompra,
            int? caficultorId,
            int? variedadCafeId,
            int? tipoCompraCafeId,
            int? estado,
            bool? soloDisponibles,
            [FromServices] InventarioCompraCafeService service,
            CancellationToken ct) =>
        {
            var filtro = new InventarioCompraCafeFiltro
            {
                NumeroCompra = numeroCompra,
                CaficultorId = caficultorId,
                VariedadCafeId = variedadCafeId,
                TipoCompraCafeId = tipoCompraCafeId,
                Estado = estado,
                SoloDisponibles = soloDisponibles,
            };

            var list = await service.GetInventarioAsync(filtro, ct);
            return Results.Ok(list);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasInventario,
            Permissions.Actions.Ver));

        inventario.MapGet("/{compraCafeId:int}", async (
            int compraCafeId,
            [FromServices] InventarioCompraCafeService service,
            CancellationToken ct) =>
        {
            var result = await service.GetDetalleAsync(compraCafeId, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasInventario,
            Permissions.Actions.Ver));

        inventario.MapGet("/{compraCafeId:int}/movimientos", async (
            int compraCafeId,
            [FromServices] InventarioCompraCafeService service,
            CancellationToken ct) =>
        {
            var result = await service.GetMovimientosAsync(compraCafeId, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasInventario,
            Permissions.Actions.Ver));

        inventario.MapPost("/{compraCafeId:int}/ajustes", async (
            int compraCafeId,
            [FromBody] AjusteInventarioCompraCafeRequest request,
            [FromServices] InventarioCompraCafeService service,
            HttpContext http,
            CancellationToken ct) =>
        {
            var uid = http.User.FindFirst("uid")?.Value;
            if (!int.TryParse(uid, out var usuarioId))
            {
                return Results.Unauthorized();
            }

            var result = await service.RegistrarAjusteAsync(
                compraCafeId,
                request,
                usuarioId,
                ct);

            if (!result.IsSuccess)
            {
                return Failure(result);
            }

            return Results.Created(
                $"/api/v1/compras/inventario/{compraCafeId}",
                result.Value);
        })
        .RequireAuthorization(Permissions.Policy(
            Permissions.Modulos.ComprasInventario,
            Permissions.Actions.Crear));
    }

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
