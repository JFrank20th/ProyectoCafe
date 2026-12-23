using Microsoft.Extensions.Options;
using NLog.Web;
using ProyectoCafe.API.Extensions;
using ProyectoCafe.API.Auth;
using ProyectoCafe.API.Configuration;
using ProyectoCafe.API.Web;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Host.UseNLog();

builder.Services.AddProyectoCafeApi(builder.Configuration);

var app = builder.Build();

// Falla antes de aceptar tráfico si la configuración de autenticación es
// insegura (SigningKey ausente/provisional o usuarios de prueba fuera de
// Development). No se registra el valor de la clave.
_ = app.Services.GetRequiredService<IOptions<AuthOptions>>().Value;

// Valida CORS al arrancar (ya con todos los proveedores de configuración cargados).
// Falla si no hay orígenes, si hay comodines o si algún origen no es válido.
CorsOrigins.Resolve(app.Configuration);

// Debe ejecutarse antes que autenticación, CORS y cualquier middleware que
// dependa del esquema o de la IP del cliente. Si el hosting ya lo habilitó con
// ASPNETCORE_FORWARDEDHEADERS_ENABLED, no se registra dos veces (eso aplicaría
// ForwardLimit dos veces y permitiría que el cliente inyecte valores).
var forwardedHeadersFromEnvironment = string.Equals(
    app.Configuration["ASPNETCORE_FORWARDEDHEADERS_ENABLED"],
    "true",
    StringComparison.OrdinalIgnoreCase);

if (!forwardedHeadersFromEnvironment)
{
    app.UseForwardedHeaders();
}

app.UseExceptionHandler();
app.UseWebRequestBodyLimits();

// Rate limiting público después de forwarded headers (IP real del cliente) y
// antes de la caché de salida. La caché es en memoria y por réplica.
app.UseRateLimiter();
app.UseOutputCache();

app.UseCors(CorsPolicyNames.Portal);

app.UseAuthentication();
app.UseAuthorization();

app.UseMiddleware<CsrfMiddleware>();

if (app.Environment.IsDevelopment())
{
	app.UseSwagger();
	app.UseSwaggerUI();
}

app.MapApiEndpoints();

app.Run();

public partial class Program { }
