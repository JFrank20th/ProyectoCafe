using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.RateLimiting;
using ProyectoCafe.API.Web;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.Web.Abstractions;
using ProyectoCafe.Application.Web.Dtos;
using ProyectoCafe.Application.Web.Services;
using ProyectoCafe.Domain.Entities.Web;

namespace ProyectoCafe.API.Endpoints;

public static class WebPublicEndpoints
{
    public static IEndpointRouteBuilder MapWebPublicEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("/api/public/v1")
            .WithTags("WebPublic");

        MapSite(group);
        MapProducts(group);
        MapStories(group);
        MapOrders(group);

        return endpoints;
    }

    private static void MapSite(IEndpointRouteBuilder group)
    {
        group.MapGet("/site", async (
            [FromServices] PublicCatalogService service,
            CancellationToken ct) =>
        {
            var site = await service.GetPublicSiteAsync(ct);
            return Results.Ok(site);
        })
        .AllowAnonymous()
        .RequireRateLimiting(WebRateLimitPolicyNames.PublicRead)
        .WithMetadata(new OutputCacheAttribute
        {
            PolicyName = OutputCachePolicyNames.PublicContent,
            Tags = [WebCacheTags.Site],
        });
    }

    private static void MapProducts(IEndpointRouteBuilder group)
    {
        group.MapGet("/products", async (
            int? page,
            int? pageSize,
            string? proceso,
            string? busqueda,
            bool? destacado,
            [FromServices] PublicCatalogService service,
            CancellationToken ct) =>
        {
            ProcesoPublicoCafe? parsedProceso = null;
            if (!string.IsNullOrWhiteSpace(proceso))
            {
                if (!Enum.TryParse<ProcesoPublicoCafe>(proceso.Trim(), ignoreCase: true, out var value) ||
                    !Enum.IsDefined(value))
                {
                    return Results.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["proceso"] = ["El proceso debe ser Lavado, Honey o Natural."],
                    });
                }

                parsedProceso = value;
            }

            var result = await service.GetPublicProductsAsync(new PublicProductFilter
            {
                Page = page ?? 1,
                PageSize = pageSize ?? 12,
                Proceso = parsedProceso,
                Busqueda = busqueda,
                Destacado = destacado,
            }, ct);
            return Results.Ok(result);
        })
        .AllowAnonymous()
        .RequireRateLimiting(WebRateLimitPolicyNames.PublicRead)
        .WithMetadata(new OutputCacheAttribute
        {
            PolicyName = OutputCachePolicyNames.PublicContent,
            Tags = [WebCacheTags.Products],
        });

        group.MapGet("/products/{slug}", async (
            string slug,
            [FromServices] PublicCatalogService service,
            CancellationToken ct) =>
        {
            var result = await service.GetPublicProductBySlugAsync(slug, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Results.NotFound();
        })
        .AllowAnonymous()
        .RequireRateLimiting(WebRateLimitPolicyNames.PublicRead)
        .WithMetadata(new OutputCacheAttribute
        {
            PolicyName = OutputCachePolicyNames.PublicContent,
            Tags = [WebCacheTags.Products],
        });
    }

    private static void MapStories(IEndpointRouteBuilder group)
    {
        group.MapGet("/stories", async (
            int? page,
            int? pageSize,
            string? categoria,
            string? tag,
            [FromServices] PublicStoriesService service,
            CancellationToken ct) =>
        {
            var result = await service.GetPublicStoriesAsync(new PublicStoryFilter
            {
                Page = page ?? 1,
                PageSize = pageSize ?? 12,
                Categoria = categoria,
                Tag = tag,
            }, ct);
            return Results.Ok(result);
        })
        .AllowAnonymous()
        .RequireRateLimiting(WebRateLimitPolicyNames.PublicRead)
        .WithMetadata(new OutputCacheAttribute
        {
            PolicyName = OutputCachePolicyNames.PublicContent,
            Tags = [WebCacheTags.Stories],
        });

        group.MapGet("/stories/{slug}", async (
            string slug,
            [FromServices] PublicStoriesService service,
            CancellationToken ct) =>
        {
            var result = await service.GetPublicStoryBySlugAsync(slug, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Results.NotFound();
        })
        .AllowAnonymous()
        .RequireRateLimiting(WebRateLimitPolicyNames.PublicRead)
        .WithMetadata(new OutputCacheAttribute
        {
            PolicyName = OutputCachePolicyNames.PublicContent,
            Tags = [WebCacheTags.Stories],
        });
    }

    private static void MapOrders(IEndpointRouteBuilder group)
    {
        group.MapPost("/orders", async (
            HttpContext http,
            [FromBody] CreatePublicOrderRequest request,
            [FromServices] PublicOrdersService service,
            CancellationToken ct) =>
        {
            SetSensitiveResponseHeaders(http.Response);
            var idempotencyKey = http.Request.Headers["Idempotency-Key"].ToString();
            var result = await service.CreateOrderAsync(request, idempotencyKey, ct);
            if (!result.IsSuccess)
            {
                return Failure(result);
            }

            var value = result.Value!;
            return value.EsReintentoIdempotente
                ? Results.Ok(value)
                : Results.Created($"/api/public/v1/orders/{value.CodigoPublico}", value);
        })
        .AllowAnonymous()
        .RequireRateLimiting(WebRateLimitPolicyNames.PublicOrders)
        .WithMetadata(new RequestSizeLimitAttribute(64 * 1024))
        .WithMetadata(new OutputCacheAttribute { NoStore = true });

        group.MapGet("/orders/{code}", async (
            string code,
            HttpContext http,
            [FromServices] PublicOrdersService service,
            CancellationToken ct) =>
        {
            SetSensitiveResponseHeaders(http.Response);
            var token = http.Request.Headers["X-Order-Token"].ToString();
            var result = await service.GetOrderStatusAsync(code, token, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Results.NotFound();
        })
        .AllowAnonymous()
        .RequireRateLimiting(WebRateLimitPolicyNames.PublicOrderQuery)
        .WithMetadata(new OutputCacheAttribute { NoStore = true });
    }

    private static void SetSensitiveResponseHeaders(HttpResponse response)
    {
        response.Headers.CacheControl = "no-store";
        response.Headers["Referrer-Policy"] = "no-referrer";
        response.Headers["X-Content-Type-Options"] = "nosniff";
        response.Headers.Pragma = "no-cache";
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
                detail: result.Detail ?? "La solicitud no se pudo completar."),
            _ => Results.Problem(),
        };
}
