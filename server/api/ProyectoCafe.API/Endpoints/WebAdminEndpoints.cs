using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using ProyectoCafe.API.Auth;
using ProyectoCafe.API.Web;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.Web.Dtos;
using ProyectoCafe.Application.Web.Services;
using ProyectoCafe.Domain.Entities.Web;

namespace ProyectoCafe.API.Endpoints;

public static class WebAdminEndpoints
{
    public static IEndpointRouteBuilder MapWebAdminEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("/api/v1/web")
            .WithTags("WebAdmin");

        MapProducts(group);
        MapStories(group);
        MapMedia(group);
        MapOrders(group);
        MapSettings(group);

        return endpoints;
    }

    private static void MapProducts(IEndpointRouteBuilder group)
    {
        var products = group.MapGroup("/products");

        products.MapGet("", async (
            [FromServices] PublicCatalogService service,
            CancellationToken ct) =>
        {
            var list = await service.GetAdminProductsAsync(ct);
            return Results.Ok(list);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebProductos, Permissions.Actions.Ver));

        products.MapGet("/{id:int}", async (
            int id,
            [FromServices] PublicCatalogService service,
            CancellationToken ct) =>
        {
            var result = await service.GetAdminProductAsync(id, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebProductos, Permissions.Actions.Ver));

        products.MapPost("", async (
            [FromBody] UpsertProductRequest request,
            [FromServices] PublicCatalogService service,
            CancellationToken ct) =>
        {
            var result = await service.CreateProductAsync(request, ct);
            if (!result.IsSuccess)
            {
                return Failure(result);
            }

            return Results.Created(
                $"/api/v1/web/products/{result.Value}",
                new { productoPublicoId = result.Value });
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebProductos, Permissions.Actions.Crear));

        products.MapPut("/{id:int}", async (
            int id,
            [FromBody] UpsertProductRequest request,
            [FromServices] PublicCatalogService service,
            CancellationToken ct) =>
        {
            var result = await service.UpdateProductAsync(id, request, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebProductos, Permissions.Actions.Editar));

        products.MapPost("/{id:int}/estado", async (
            int id,
            [FromBody] ChangePublishStateRequest request,
            [FromServices] PublicCatalogService service,
            CancellationToken ct) =>
        {
            var result = await service.ChangeProductStateAsync(id, request.Estado, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebProductos, Permissions.Actions.Editar));

        products.MapDelete("/{id:int}", async (
            int id,
            [FromServices] PublicCatalogService service,
            CancellationToken ct) =>
        {
            var result = await service.DeleteProductAsync(id, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebProductos, Permissions.Actions.Eliminar));
    }

    private static void MapStories(IEndpointRouteBuilder group)
    {
        var stories = group.MapGroup("/stories");

        stories.MapGet("", async (
            [FromServices] PublicStoriesService service,
            CancellationToken ct) =>
        {
            var list = await service.GetAdminStoriesAsync(ct);
            return Results.Ok(list);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebHistorias, Permissions.Actions.Ver));

        stories.MapGet("/{id:int}", async (
            int id,
            [FromServices] PublicStoriesService service,
            CancellationToken ct) =>
        {
            var result = await service.GetAdminStoryAsync(id, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebHistorias, Permissions.Actions.Ver));

        stories.MapPost("", async (
            [FromBody] UpsertStoryRequest request,
            [FromServices] PublicStoriesService service,
            CancellationToken ct) =>
        {
            var result = await service.CreateStoryAsync(request, ct);
            if (!result.IsSuccess)
            {
                return Failure(result);
            }

            return Results.Created(
                $"/api/v1/web/stories/{result.Value}",
                new { articuloHistoriaId = result.Value });
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebHistorias, Permissions.Actions.Crear));

        stories.MapPut("/{id:int}", async (
            int id,
            [FromBody] UpsertStoryRequest request,
            [FromServices] PublicStoriesService service,
            CancellationToken ct) =>
        {
            var result = await service.UpdateStoryAsync(id, request, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebHistorias, Permissions.Actions.Editar));

        stories.MapPost("/{id:int}/estado", async (
            int id,
            [FromBody] ChangePublishStateRequest request,
            [FromServices] PublicStoriesService service,
            CancellationToken ct) =>
        {
            var result = await service.ChangeStoryStateAsync(id, request.Estado, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebHistorias, Permissions.Actions.Editar));

        stories.MapDelete("/{id:int}", async (
            int id,
            [FromServices] PublicStoriesService service,
            CancellationToken ct) =>
        {
            var result = await service.DeleteStoryAsync(id, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebHistorias, Permissions.Actions.Eliminar));
    }

    private static void MapMedia(IEndpointRouteBuilder group)
    {
        var media = group.MapGroup("/media");

        media.MapGet("", async (
            int? take,
            [FromServices] MediaService service,
            CancellationToken ct) =>
        {
            var list = await service.ListAsync(take ?? 100, ct);
            return Results.Ok(list);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebMedios, Permissions.Actions.Ver));

        media.MapPost("/upload", async (
            HttpContext http,
            [FromServices] MediaService service,
            CancellationToken ct) =>
        {
            var (content, metadata, error) = await ReadUploadAsync(http, ct);
            if (error is not null)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["Archivo"] = [error],
                });
            }

            var result = await service.UploadAsync(content, metadata!, ct);
            if (!result.IsSuccess)
            {
                return Failure(result);
            }

            return Results.Created("/api/v1/web/media/upload", result.Value);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebMedios, Permissions.Actions.Crear))
        .WithMetadata(new RequestSizeLimitAttribute(9 * 1024 * 1024));

        media.MapDelete("/{id:int}", async (
            int id,
            [FromServices] MediaService service,
            CancellationToken ct) =>
        {
            var result = await service.DeleteAsync(id, ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebMedios, Permissions.Actions.Eliminar));
    }

    private static void MapOrders(IEndpointRouteBuilder group)
    {
        var orders = group.MapGroup("/orders");

        orders.MapGet("", async (
            string? estado,
            string? estadoPago,
            DateTime? fechaDesde,
            DateTime? fechaHasta,
            string? codigo,
            int? page,
            int? pageSize,
            [FromServices] PublicOrdersService service,
            CancellationToken ct) =>
        {
            EstadoPedidoPublico? parsedEstado = null;
            if (!string.IsNullOrWhiteSpace(estado))
            {
                if (!Enum.TryParse<EstadoPedidoPublico>(estado.Trim(), ignoreCase: true, out var value) ||
                    !Enum.IsDefined(value))
                {
                    return Results.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["estado"] = ["Estado de pedido no válido."],
                    });
                }

                parsedEstado = value;
            }

            EstadoPagoPedidoPublico? parsedEstadoPago = null;
            if (!string.IsNullOrWhiteSpace(estadoPago))
            {
                if (!Enum.TryParse<EstadoPagoPedidoPublico>(estadoPago.Trim(), ignoreCase: true, out var value) ||
                    !Enum.IsDefined(value))
                {
                    return Results.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["estadoPago"] = ["Estado de pago no válido."],
                    });
                }

                parsedEstadoPago = value;
            }

            var result = await service.GetAdminOrdersAsync(new AdminOrderFilter
            {
                Estado = parsedEstado,
                EstadoPago = parsedEstadoPago,
                FechaDesde = fechaDesde,
                FechaHasta = fechaHasta,
                Codigo = codigo,
                Page = page ?? 1,
                PageSize = pageSize ?? 50,
            }, ct);
            return Results.Ok(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebPedidos, Permissions.Actions.Ver));

        orders.MapGet("/{id:int}", async (
            int id,
            [FromServices] PublicOrdersService service,
            CancellationToken ct) =>
        {
            var result = await service.GetAdminOrderAsync(id, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebPedidos, Permissions.Actions.Ver));

        orders.MapPost("/{id:int}/estado", async (
            int id,
            [FromBody] ChangeOrderStateRequest request,
            HttpContext http,
            [FromServices] PublicOrdersService service,
            CancellationToken ct) =>
        {
            var result = await service.ChangeOrderStateAsync(
                id,
                request.Estado,
                request.Nota,
                GetUserId(http),
                ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebPedidos, Permissions.Actions.Editar));

        orders.MapPost("/{id:int}/pago", async (
            int id,
            [FromBody] MarkOrderPaymentRequest request,
            HttpContext http,
            [FromServices] PublicOrdersService service,
            CancellationToken ct) =>
        {
            var result = await service.MarkPaymentAsync(
                id,
                request.EstadoPago,
                request.Nota,
                GetUserId(http),
                ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebPedidos, Permissions.Actions.Editar));

        orders.MapPost("/{id:int}/convertir-venta", async (
            int id,
            [FromBody] ConvertOrderToSaleRequest request,
            HttpContext http,
            [FromServices] PublicOrdersService service,
            CancellationToken ct) =>
        {
            var result = await service.ConvertToSaleAsync(
                id,
                request.VentaId,
                GetUserId(http),
                ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebPedidos, Permissions.Actions.Editar));

        orders.MapPost("/{id:int}/notas", async (
            int id,
            [FromBody] AddOrderNoteRequest request,
            HttpContext http,
            [FromServices] PublicOrdersService service,
            CancellationToken ct) =>
        {
            var result = await service.AddInternalNoteAsync(
                id,
                request.Nota,
                GetUserId(http),
                ct);
            return result.IsSuccess ? Results.NoContent() : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebPedidos, Permissions.Actions.Editar));
    }

    private static void MapSettings(IEndpointRouteBuilder group)
    {
        var settings = group.MapGroup("/settings");

        settings.MapGet("", async (
            [FromServices] PublicCatalogService service,
            CancellationToken ct) =>
        {
            var dto = await service.GetAdminSiteSettingsAsync(ct);
            return Results.Ok(dto);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebAjustes, Permissions.Actions.Ver));

        settings.MapPut("", async (
            [FromBody] UpsertSiteSettingsRequest request,
            [FromServices] PublicCatalogService service,
            CancellationToken ct) =>
        {
            var result = await service.UpdateSiteSettingsAsync(request, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Failure(result);
        })
        .RequireAuthorization(Permissions.Policy(Permissions.Modulos.WebAjustes, Permissions.Actions.Editar));
    }

    private static async Task<(ReadOnlyMemory<byte> Content, MediaUploadMetadata? Metadata, string? Error)> ReadUploadAsync(

        HttpContext http,
        CancellationToken ct)
    {
        string? contexto = http.Request.Query["contexto"].FirstOrDefault();
        string? slug = http.Request.Query["slug"].FirstOrDefault();
        string? alt = http.Request.Query["alt"].FirstOrDefault();
        string? credito = http.Request.Query["credito"].FirstOrDefault();
        string? puntoFocal = http.Request.Query["puntoFocal"].FirstOrDefault();
        var generarOg = bool.TryParse(http.Request.Query["generarOg"].FirstOrDefault(), out var parsedOg) && parsedOg;

        byte[] bytes;
        if (http.Request.HasFormContentType)
        {
            var form = await http.Request.ReadFormAsync(ct);
            var file = form.Files.FirstOrDefault();
            if (file is null)
            {
                return (ReadOnlyMemory<byte>.Empty, null, "El archivo es requerido.");
            }

            if (!string.IsNullOrWhiteSpace(form["contexto"].FirstOrDefault()))
            {
                contexto = form["contexto"].FirstOrDefault();
            }

            if (!string.IsNullOrWhiteSpace(form["slug"].FirstOrDefault()))
            {
                slug = form["slug"].FirstOrDefault();
            }

            if (!string.IsNullOrWhiteSpace(form["alt"].FirstOrDefault()))
            {
                alt = form["alt"].FirstOrDefault();
            }

            if (!string.IsNullOrWhiteSpace(form["credito"].FirstOrDefault()))
            {
                credito = form["credito"].FirstOrDefault();
            }

            if (!string.IsNullOrWhiteSpace(form["puntoFocal"].FirstOrDefault()))
            {
                puntoFocal = form["puntoFocal"].FirstOrDefault();
            }

            await using var formStream = file.OpenReadStream();
            using var formBuffer = new MemoryStream();
            await formStream.CopyToAsync(formBuffer, ct);
            bytes = formBuffer.ToArray();
        }
        else
        {
            using var buffer = new MemoryStream();
            await http.Request.Body.CopyToAsync(buffer, ct);
            bytes = buffer.ToArray();
        }

        if (bytes.Length == 0)
        {
            return (ReadOnlyMemory<byte>.Empty, null, "El archivo es requerido.");
        }

        return (
            bytes,
            new MediaUploadMetadata
            {
                Contexto = string.IsNullOrWhiteSpace(contexto) ? "products" : contexto,
                Slug = slug ?? string.Empty,
                Alt = alt,
                Credito = credito,
                PuntoFocal = puntoFocal,
                GenerarOg = generarOg,
            },
            null);
    }

    private static int? GetUserId(HttpContext http)
    {
        var uid = http.User.FindFirst("uid")?.Value
            ?? http.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(uid, out var userId) ? userId : null;
    }

    private static IResult Failure(OperationResult result) =>
        result.Status switch
        {
            OperationStatus.NotFound => Results.NotFound(),
            OperationStatus.ValidationFailed => Results.ValidationProblem(
                result.Errors.ToDictionary(pair => pair.Key, pair => pair.Value)),
            OperationStatus.Conflict => Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Conflicto",
                detail: result.Detail ?? "La operación no se pudo completar."),
            _ => Results.Problem(),
        };
}
