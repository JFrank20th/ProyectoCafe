using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ProyectoCafe.API.Web;

public static class RequestBodyLimitMiddleware
{
    private const long OrderBodyLimit = 64 * 1024;
    private const long MediaUploadLimit = 9 * 1024 * 1024;

    public static IApplicationBuilder UseWebRequestBodyLimits(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var limit = ResolveLimit(context.Request);
            if (limit is null)
            {
                await next();
                return;
            }

            if (context.Request.ContentLength is { } length && length > limit.Value)
            {
                context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
                context.Response.ContentType = "application/problem+json";
                await context.Response.WriteAsJsonAsync(new ProblemDetails
                {
                    Status = StatusCodes.Status413PayloadTooLarge,
                    Title = "Solicitud demasiado grande",
                    Detail = "El tamaño del cuerpo supera el límite permitido.",
                });
                return;
            }

            var sizeFeature = context.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>();
            if (sizeFeature is { IsReadOnly: false })
            {
                sizeFeature.MaxRequestBodySize = limit.Value;
            }

            await next();
        });

    private static long? ResolveLimit(HttpRequest request)
    {
        if (!HttpMethods.IsPost(request.Method))
        {
            return null;
        }

        if (request.Path.StartsWithSegments("/api/public/v1/orders", StringComparison.OrdinalIgnoreCase))
        {
            return OrderBodyLimit;
        }

        if (request.Path.StartsWithSegments("/api/v1/web/media/upload", StringComparison.OrdinalIgnoreCase))
        {
            return MediaUploadLimit;
        }

        return null;
    }
}
