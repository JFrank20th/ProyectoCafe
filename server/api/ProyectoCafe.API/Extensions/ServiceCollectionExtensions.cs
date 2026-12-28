using Microsoft.Extensions.DependencyInjection;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Authorization;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Abstractions.Security;
using ProyectoCafe.Application.Extensions;
using ProyectoCafe.API.Auth;
using ProyectoCafe.API.Configuration;
using ProyectoCafe.API.Health;
using ProyectoCafe.API.Serialization;
using ProyectoCafe.API.Web;
using ProyectoCafe.Application.Web.Abstractions;
using ProyectoCafe.Infrastructure.Extensions;

namespace ProyectoCafe.API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddProyectoCafeApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddProblemDetails();

        services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
            options.SerializerOptions.Converters.Add(new UtcNullableDateTimeJsonConverter());
        });

        // La API puede ejecutarse detrás del ingress de Azure Container Apps u
        // otro proxy: acepta X-Forwarded-For y X-Forwarded-Proto para que
        // RemoteIpAddress y Request.Scheme reflejen al cliente. ForwardLimit=1
        // toma solo el valor más a la derecha de X-Forwarded-For (el único que
        // garantiza ACA); los valores anteriores los controla el cliente.
        // Ver DOCS/ENV.md: solo es seguro si el contenedor no es accesible
        // directamente sin pasar por el ingress.
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders =
                ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 1;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });

        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database");

        // La API es la única autoridad CORS. El Portal no debe emitir cabeceras
        // Access-Control-*: si lo hiciera, se duplicarían o contradirían estas.
        // La lista se resuelve al construir la política (después de que todos los
        // proveedores de configuración estén cargados) y se valida al arrancar en
        // Program.cs para fallar rápido ante una configuración inválida.
        services.AddCors(options =>
        {
            options.AddPolicy(CorsPolicyNames.Portal, policy =>
            {
                var allowedOrigins = CorsOrigins.Resolve(configuration);

                // WithOrigins + AllowCredentials: Access-Control-Allow-Origin recibe
                // el origen exacto autorizado, nunca "*".
                policy.WithOrigins(allowedOrigins)
                    .AllowCredentials()
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .SetPreflightMaxAge(TimeSpan.FromMinutes(10));
            });
        });

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo { Title = "ProyectoCafe API", Version = "v1" });

            var scheme = new OpenApiSecurityScheme
            {
                Name = "pc_at",
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Cookie,
                Description = "Cookie HttpOnly emitida por POST /api/v1/auth/login. El JWT no se acepta por cabecera Authorization."
            };
            c.AddSecurityDefinition("CookieAuth", scheme);
            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "CookieAuth" } },
                    Array.Empty<string>()
                }
            });
        });

        services.AddOptions<AuthOptions>()
            .Bind(configuration.GetSection("Auth"))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<AuthOptions>, AuthOptionsValidator>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<AuthOptions>>((options, authOptions) =>
            {
                var auth = authOptions.Value;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateIssuerSigningKey = true,
                    ValidateLifetime = true,
                    ValidIssuer = auth.Jwt.Issuer,
                    ValidAudience = auth.Jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(auth.Jwt.SigningKey))
                };

                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = ctx =>
                    {
                        // La única fuente aceptada del JWT es la cookie HttpOnly.
                        // No se permite el fallback a la cabecera Authorization.
                        if (ctx.Request.Cookies.TryGetValue(auth.Cookie.AccessTokenCookieName, out var token) &&
                            !string.IsNullOrWhiteSpace(token))
                        {
                            ctx.Token = token;
                        }
                        else
                        {
                            ctx.NoResult();
                        }

                        return Task.CompletedTask;
                    },
                    OnTokenValidated = async ctx =>
                    {
                        var uid = ctx.Principal?.FindFirst("uid")?.Value;
                        if (!int.TryParse(uid, out var userId))
                        {
                            ctx.Fail("Missing uid");
                            return;
                        }

                        var usuarios = ctx.HttpContext.RequestServices.GetRequiredService<IUsuarioRepository>();
                        var isActive = await usuarios.IsActiveAsync(userId, ctx.HttpContext.RequestAborted);

                        if (!isActive)
                        {
                            ctx.Fail("User inactive");
                        }
                    },
                };
            });

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();

        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });

        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
        services.AddScoped<IAuthorizationHandler, PermissionAnyAuthorizationHandler>();
        services.AddSingleton<PermissionCatalogService>();
        services.AddSingleton<IPermissionCatalog>(sp => sp.GetRequiredService<PermissionCatalogService>());

        services.AddScoped<IJwtTokenService, JwtTokenService>();

        services.AddSingleton<ILoginRateLimiter, LoginRateLimiter>();

        services.AddHostedService<SecurityBootstrapHostedService>();

        // Caché de salida en memoria por réplica (sin Redis) para contenido público.
        services.AddOutputCache(options =>
        {
            options.AddPolicy(OutputCachePolicyNames.PublicContent, builder =>
            {
                builder
                    .Expire(TimeSpan.FromSeconds(90))
                    .SetVaryByQuery("*");
            });
        });

        services.AddWebRateLimiting(configuration);

        services.AddApplication();
        services.AddInfrastructure(configuration);
        services.AddSingleton<IContentCacheInvalidator, OutputCacheInvalidator>();

        return services;
    }
}
