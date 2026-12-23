using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ProyectoCafe.Application.Web.Abstractions;

namespace ProyectoCafe.API.Web;

public static class WebRateLimitPolicyNames
{
    public const string PublicRead = "public-read";
    public const string PublicOrders = "public-orders";
    public const string PublicOrderQuery = "public-order-query";
}

public static class WebRateLimiting
{
    public static IServiceCollection AddWebRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<WebRateLimitOptions>(
            configuration.GetSection(WebRateLimitOptions.SectionName));

        services.AddRateLimiter(rateLimiter =>
        {
            rateLimiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            rateLimiter.OnRejected = async (context, ct) =>
            {
                context.HttpContext.Response.Headers.RetryAfter = "60";
                context.HttpContext.Response.ContentType = "application/problem+json";
                await context.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = "Demasiadas solicitudes",
                    Detail = "Has realizado demasiadas solicitudes. Intenta nuevamente más tarde.",
                }, cancellationToken: ct);
            };

            rateLimiter.AddPolicy(WebRateLimitPolicyNames.PublicRead, httpContext =>
            {
                var options = GetOptions(httpContext);
                var key = GetClientKey(httpContext);
                return !options.Enabled
                    ? RateLimitPartition.GetNoLimiter(key)
                    : RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = Math.Max(1, options.PublicReadPermitLimit),
                        Window = TimeSpan.FromSeconds(Math.Max(1, options.PublicReadWindowSeconds)),
                        QueueLimit = 0,
                        AutoReplenishment = true,
                    });
            });

            rateLimiter.AddPolicy(WebRateLimitPolicyNames.PublicOrders, httpContext =>
            {
                var options = GetOptions(httpContext);
                var key = GetClientKey(httpContext);
                return !options.Enabled
                    ? RateLimitPartition.GetNoLimiter(key)
                    : RateLimitPartition.Get(key, _ => new DualWindowRateLimiter(
                        Math.Max(1, options.PublicOrdersMinutePermitLimit),
                        TimeSpan.FromMinutes(1),
                        Math.Max(1, options.PublicOrdersHourPermitLimit),
                        TimeSpan.FromHours(1)));
            });

            rateLimiter.AddPolicy(WebRateLimitPolicyNames.PublicOrderQuery, httpContext =>
            {
                var options = GetOptions(httpContext);
                var key = GetClientKey(httpContext);
                return !options.Enabled
                    ? RateLimitPartition.GetNoLimiter(key)
                    : RateLimitPartition.Get(key, _ => new DualWindowRateLimiter(
                        Math.Max(1, options.PublicOrderQueryMinutePermitLimit),
                        TimeSpan.FromMinutes(1),
                        Math.Max(1, options.PublicOrderQueryHourPermitLimit),
                        TimeSpan.FromHours(1)));
            });
        });

        return services;
    }

    private static WebRateLimitOptions GetOptions(HttpContext context) =>
        context.RequestServices.GetRequiredService<IOptions<WebRateLimitOptions>>().Value;

    private static string GetClientKey(HttpContext context)
    {
        var ip = context.Connection.RemoteIpAddress?.ToString();
        return string.IsNullOrWhiteSpace(ip) ? "unknown" : ip;
    }
}

/// <summary>
/// Aplica simultáneamente dos ventanas fijas (por ejemplo 5/minuto y
/// 20/hora) sobre la misma partición. Es en memoria y por réplica, igual que
/// el resto del rate limiting nativo.
/// </summary>
internal sealed class DualWindowRateLimiter : RateLimiter
{
    private readonly FixedWindowRateLimiter _short;
    private readonly FixedWindowRateLimiter _long;

    public DualWindowRateLimiter(
        int shortPermitLimit,
        TimeSpan shortWindow,
        int longPermitLimit,
        TimeSpan longWindow)
    {
        _short = new FixedWindowRateLimiter(new FixedWindowRateLimiterOptions
        {
            PermitLimit = shortPermitLimit,
            Window = shortWindow,
            QueueLimit = 0,
            AutoReplenishment = true,
        });
        _long = new FixedWindowRateLimiter(new FixedWindowRateLimiterOptions
        {
            PermitLimit = longPermitLimit,
            Window = longWindow,
            QueueLimit = 0,
            AutoReplenishment = true,
        });
    }

    public override TimeSpan? IdleDuration => null;

    protected override RateLimitLease AttemptAcquireCore(int permitCount)
    {
        var shortLease = _short.AttemptAcquire(permitCount);
        if (!shortLease.IsAcquired)
        {
            return shortLease;
        }

        var longLease = _long.AttemptAcquire(permitCount);
        if (!longLease.IsAcquired)
        {
            shortLease.Dispose();
            return longLease;
        }

        return new CombinedRateLimitLease(shortLease, longLease);
    }

    protected override async ValueTask<RateLimitLease> AcquireAsyncCore(
        int permitCount,
        CancellationToken cancellationToken)
    {
        var shortLease = await _short.AcquireAsync(permitCount, cancellationToken);
        if (!shortLease.IsAcquired)
        {
            return shortLease;
        }

        var longLease = await _long.AcquireAsync(permitCount, cancellationToken);
        if (!longLease.IsAcquired)
        {
            shortLease.Dispose();
            return longLease;
        }

        return new CombinedRateLimitLease(shortLease, longLease);
    }

    public override RateLimiterStatistics? GetStatistics() => _short.GetStatistics();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _short.Dispose();
            _long.Dispose();
        }

        base.Dispose(disposing);
    }

    private sealed class CombinedRateLimitLease(RateLimitLease first, RateLimitLease second) : RateLimitLease
    {
        private readonly RateLimitLease _first = first;
        private readonly RateLimitLease _second = second;

        public override bool IsAcquired => true;

        public override IEnumerable<string> MetadataNames =>
            _first.MetadataNames.Concat(_second.MetadataNames).Distinct(StringComparer.Ordinal);

        public override bool TryGetMetadata(string metadataName, out object? metadata) =>
            _first.TryGetMetadata(metadataName, out metadata) ||
            _second.TryGetMetadata(metadataName, out metadata);

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _first.Dispose();
                _second.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
