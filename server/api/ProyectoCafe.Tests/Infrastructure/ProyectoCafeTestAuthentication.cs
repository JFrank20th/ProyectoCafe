using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Tests.Infrastructure;

/// <summary>
/// Construye clientes HTTP autenticados emitiendo la cookie JWT y la cookie CSRF
/// directamente con la configuraci�n de la API, sin ejecutar el flujo de login ni
/// PBKDF2. Se usa en pruebas que necesitan una sesi�n v�lida pero no validan
/// el endpoint de autenticaci�n.
/// </summary>
internal static class ProyectoCafeTestAuthentication
{
    public static async Task<HttpClient> CreateAuthenticatedClientAsync(
        IServiceProvider services,
        Func<CookieContainer, HttpClient> createClient,
        string email,
        string? csrfTokenOverride = null)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var baseUri = new Uri("https://localhost");

        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var user = await db.Usuarios.AsNoTracking()
            .SingleOrDefaultAsync(u => u.EmailNormalizado == normalizedEmail);

        if (user is null)
        {
            throw new InvalidOperationException($"No se pudo autenticar a '{email}': usuario inexistente.");
        }

        var roles = await (
                from ur in db.UsuariosRoles
                join role in db.Roles on ur.RolId equals role.RolId
                where ur.UsuarioId == user.UsuarioId && role.Estado == RolEstado.Activo
                select role.Nombre)
            .Distinct()
            .OrderBy(name => name)
            .ToArrayAsync();

        var tokenService = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<AuthOptions>>().Value;
        var token = tokenService.CreateToken(
            new JwtUser(user.UsuarioId, user.Email, user.Nombre, roles));
        var csrfToken = AuthCookies.CreateCsrfToken();

        var cookies = new CookieContainer();
        cookies.Add(baseUri, new Cookie(options.Cookie.AccessTokenCookieName, token, "/", "localhost")
        {
            HttpOnly = true,
            Secure = true,
        });
        cookies.Add(baseUri, new Cookie(options.Cookie.CsrfCookieName, csrfToken, "/", "localhost")
        {
            HttpOnly = false,
            Secure = true,
        });

        var client = createClient(cookies);
        client.BaseAddress = baseUri;
        client.DefaultRequestHeaders.TryAddWithoutValidation(
            options.Cookie.CsrfHeaderName,
            csrfTokenOverride ?? csrfToken);
        return client;
    }
}
