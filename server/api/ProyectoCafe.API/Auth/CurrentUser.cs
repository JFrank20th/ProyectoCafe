using ProyectoCafe.Application.Abstractions.Security;

namespace ProyectoCafe.API.Auth;

public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

    public int? UsuarioId
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.User?.FindFirst("uid")?.Value;
            return int.TryParse(value, out var userId) ? userId : null;
        }
    }
}
