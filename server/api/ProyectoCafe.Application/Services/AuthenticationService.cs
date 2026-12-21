using System.Text.Json;
using Microsoft.Extensions.Logging;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Abstractions.Security;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Authentication;
using ProyectoCafe.Application.Security;
using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Services;

/// <summary>
/// Casos de uso de autenticación: registro, inicio de sesión, renovación de
/// sesión y datos de la sesión actual. La emisión del JWT y las cookies queda
/// en la capa API por ser un detalle de transporte.
/// </summary>
public sealed class AuthenticationService(
    IUsuarioRepository usuarios,
    IInvitacionUsuarioRepository invitaciones,
    IAuditoriaAccesoRepository auditorias,
    IPermissionCatalog permissionCatalog,
    IUnitOfWork unitOfWork,
    ILoginRateLimiter rateLimiter,
    ILoggerFactory loggerFactory,
    TimeProvider timeProvider)
{
    // Se conserva la categoría histórica para no romper las alertas ni las
    // pruebas que supervisan los eventos de seguridad del login.
    private const string LoginLogCategory = "ProyectoCafe.API.Auth.Login";

    private static readonly JsonSerializerOptions AuditJsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly IUsuarioRepository _usuarios = usuarios;
    private readonly IInvitacionUsuarioRepository _invitaciones = invitaciones;
    private readonly IAuditoriaAccesoRepository _auditorias = auditorias;
    private readonly IPermissionCatalog _permissionCatalog = permissionCatalog;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly ILoginRateLimiter _rateLimiter = rateLimiter;
    private readonly ILoggerFactory _loggerFactory = loggerFactory;
    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<OperationResult<RegisterResponse>> RegisterAsync(
        RegisterRequest request,
        CancellationToken ct)
    {
        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        var password = (request.Password ?? string.Empty).Trim();
        var nameRaw = (request.Name ?? string.Empty).Trim();

        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(email))
        {
            errors[nameof(request.Email)] = ["Email es requerido."];
        }
        else if (email.Length > 100)
        {
            errors[nameof(request.Email)] = ["Email no puede exceder 100 caracteres."];
        }
        else if (!email.Contains('@', StringComparison.Ordinal))
        {
            errors[nameof(request.Email)] = ["Email no es válido."];
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            errors[nameof(request.Password)] = ["Password es requerido."];
        }
        else if (password.Length < 8)
        {
            errors[nameof(request.Password)] = ["Password debe tener al menos 8 caracteres."];
        }
        else if (password.Length > 100)
        {
            errors[nameof(request.Password)] = ["Password no puede exceder 100 caracteres."];
        }

        if (errors.Count > 0)
        {
            return OperationResult<RegisterResponse>.Validation(errors);
        }

        var emailNormalizado = email;

        var exists = await _usuarios.EmailExistsAsync(emailNormalizado, ct);
        if (exists)
        {
            return OperationResult<RegisterResponse>.Validation(new Dictionary<string, string[]>
            {
                [nameof(request.Email)] = ["Este email ya está registrado."]
            });
        }

        var nombre = string.IsNullOrWhiteSpace(nameRaw) ? email : nameRaw;
        if (nombre.Length > 150) nombre = nombre[..150];

        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var user = new Usuario
        {
            Email = email,
            EmailNormalizado = emailNormalizado,
            Nombre = nombre,
            PasswordHash = PasswordHasher.HashPassword(password),
            Estado = UsuarioEstado.PendienteActivacion,
            CreadoEn = now,
        };

        await _usuarios.AddAsync(user, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return OperationResult<RegisterResponse>.Success(new RegisterResponse
        {
            Message = "Registro creado. Tu cuenta está pendiente de activación por un administrador."
        });
    }

    public async Task<OperationResult<InvitationInfoResponse>> GetInvitationInfoAsync(
        string token,
        CancellationToken ct)
    {
        var tokenHash = InvitationToken.Hash((token ?? string.Empty).Trim());
        var invitation = await _invitaciones.FindByTokenHashAsync(tokenHash, ct);
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        if (!IsInvitationPending(invitation, now))
        {
            return OperationResult<InvitationInfoResponse>.NotFound();
        }

        return OperationResult<InvitationInfoResponse>.Success(new InvitationInfoResponse
        {
            Email = invitation!.Email,
            Name = invitation.Nombre,
            ExpiraEn = invitation.ExpiraEn,
        });
    }

    public async Task<OperationResult<RegisterResponse>> AcceptInvitationAsync(
        string token,
        AcceptInvitationRequest request,
        CancellationToken ct)
    {
        var password = (request.Password ?? string.Empty).Trim();
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(password))
        {
            errors[nameof(request.Password)] = ["Password es requerido."];
        }
        else if (password.Length < 8)
        {
            errors[nameof(request.Password)] = ["Password debe tener al menos 8 caracteres."];
        }
        else if (password.Length > 100)
        {
            errors[nameof(request.Password)] = ["Password no puede exceder 100 caracteres."];
        }

        if (errors.Count > 0)
        {
            return OperationResult<RegisterResponse>.Validation(errors);
        }

        var tokenHash = InvitationToken.Hash((token ?? string.Empty).Trim());

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(
                async txCt =>
                {
                    var invitation = await _invitaciones.FindByTokenHashAsync(tokenHash, txCt);
                    var now = _timeProvider.GetUtcNow().UtcDateTime;

                    if (!IsInvitationPending(invitation, now))
                    {
                        return OperationResult<RegisterResponse>.NotFound();
                    }

                    if (invitation!.Roles.Any(r => r.Rol is null || r.Rol.Estado != RolEstado.Activo))
                    {
                        return OperationResult<RegisterResponse>.Conflict(
                            "La invitación contiene roles que ya no están activos o fueron eliminados.");
                    }

                    var validKeys = _permissionCatalog.GetPermissionKeys();
                    if (validKeys.Count > 0 &&
                        invitation.Permisos.Any(p =>
                            !validKeys.Contains(PermissionKey.Build(p.Modulo, p.Accion))))
                    {
                        return OperationResult<RegisterResponse>.Conflict(
                            "La invitación contiene permisos que ya no existen en el catálogo vigente.");
                    }

                    if (await _usuarios.EmailExistsAsync(invitation.EmailNormalizado, txCt))
                    {
                        return OperationResult<RegisterResponse>.Conflict(
                            "El email de la invitación ya está registrado.");
                    }

                    var user = new Usuario
                    {
                        Email = invitation.Email,
                        EmailNormalizado = invitation.EmailNormalizado,
                        Nombre = invitation.Nombre,
                        PasswordHash = PasswordHasher.HashPassword(password),
                        Estado = UsuarioEstado.Activo,
                        CreadoEn = now,
                    };

                    await _usuarios.AddAsync(user, txCt);
                    await _unitOfWork.SaveChangesAsync(txCt);

                    var roleIds = invitation.Roles
                        .Select(r => r.RolId)
                        .Distinct()
                        .ToArray();
                    var exceptions = invitation.Permisos
                        .Select(p => new UserPermissionExceptionRow(p.Modulo, p.Accion, p.Permitido))
                        .ToArray();

                    await _usuarios.ReplaceRolesAsync(user.UsuarioId, roleIds, txCt);
                    await _usuarios.ReplacePermissionExceptionsAsync(user.UsuarioId, exceptions, txCt);

                    invitation.UsadoEn = now;
                    invitation.UsuarioId = user.UsuarioId;

                    var roleNames = invitation.Roles
                        .Select(r => r.Rol?.Nombre)
                        .Where(nombre => !string.IsNullOrWhiteSpace(nombre))
                        .Select(nombre => nombre!)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(nombre => nombre, StringComparer.OrdinalIgnoreCase)
                        .ToArray();
                    var exceptionSnapshot = exceptions
                        .OrderBy(e => e.Modulo, StringComparer.OrdinalIgnoreCase)
                        .ThenBy(e => e.Accion, StringComparer.OrdinalIgnoreCase)
                        .Select(e => new
                        {
                            modulo = e.Modulo,
                            accion = e.Accion,
                            permitido = e.Permitido,
                        })
                        .ToArray();

                    await _auditorias.AddAsync(
                        new AuditoriaAcceso
                        {
                            ActorUsuarioId = user.UsuarioId,
                            Accion = "InvitacionAceptada",
                            Entidad = "InvitacionUsuario",
                            EntidadId = invitation.InvitacionUsuarioId.ToString(),
                            Resumen = $"La invitación de {invitation.Email} fue aceptada y la cuenta quedó activa.",
                            DatosAntes = JsonSerializer.Serialize(
                                new { estado = "Pendiente", usuarioId = (int?)null },
                                AuditJsonOptions),
                            DatosDespues = JsonSerializer.Serialize(
                                new
                                {
                                    estado = "Aceptada",
                                    usuarioId = (int?)user.UsuarioId,
                                    email = user.Email,
                                    nombre = user.Nombre,
                                    roles = roleNames,
                                    excepciones = exceptionSnapshot,
                                },
                                AuditJsonOptions),
                            CreadoEn = now,
                        },
                        txCt);

                    await _unitOfWork.SaveChangesAsync(txCt);

                    return OperationResult<RegisterResponse>.Success(new RegisterResponse
                    {
                        Message = "Invitación aceptada. Tu cuenta está activa; ya puedes iniciar sesión."
                    });
                },
                ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<RegisterResponse>.Conflict(
                "No se pudo completar la aceptación de la invitación. Inténtalo nuevamente.");
        }
    }

    public async Task<LoginOutcome> LoginAsync(
        LoginRequest request,
        string clientIp,
        CancellationToken ct)
    {
        var logger = _loggerFactory.CreateLogger(LoginLogCategory);
        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        var password = (request.Password ?? string.Empty).Trim();
        var maskedEmail = LoginSecurityLog.MaskEmail(email);

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return LoginOutcome.ValidationFailed(new Dictionary<string, string[]>
            {
                ["request"] = ["Email y password son requeridos."]
            });
        }

        // Mismo máximo que el registro y la columna EmailNormalizado.
        if (email.Length > 100 || password.Length > 100)
        {
            return InvalidCredentials();
        }

        var limit = _rateLimiter.Check(clientIp, email);
        if (!limit.IsAllowed)
        {
            logger.LogWarning(
                "Login bloqueado por rate limiting. Alcance={Alcance} Ip={Ip} Email={Email} IntentosFallidos={IntentosFallidos} ReintentarEnSegundos={ReintentarEnSegundos}",
                limit.Scope,
                clientIp,
                maskedEmail,
                limit.FailedAttempts,
                (int)Math.Ceiling(limit.RetryAfter.TotalSeconds));

            return TooManyRequests(limit.RetryAfter);
        }

        var user = await _usuarios.FindByNormalizedEmailAsync(email, ct);

        if (user is null)
        {
            _rateLimiter.RecordFailure(clientIp, email);
            logger.LogWarning(
                "Login fallido: usuario inexistente. Ip={Ip} Email={Email}",
                clientIp,
                maskedEmail);

            return InvalidCredentials();
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        if (user.LockoutFin is not null && user.LockoutFin > now)
        {
            var retryAfter = user.LockoutFin.Value - now;

            logger.LogWarning(
                "Login bloqueado: cuenta con bloqueo temporal vigente. Ip={Ip} Email={Email} UsuarioId={UsuarioId} BloqueadaHasta={BloqueadaHasta}",
                clientIp,
                maskedEmail,
                user.UsuarioId,
                user.LockoutFin);

            return TooManyRequests(retryAfter);
        }

        if (user.Estado != UsuarioEstado.Activo)
        {
            var message = user.Estado switch
            {
                UsuarioEstado.PendienteActivacion => "Tu cuenta está pendiente de activación por un administrador.",
                UsuarioEstado.Inactivo => "Tu cuenta está desactivada.",
                _ => "Tu cuenta no está activa."
            };

            logger.LogWarning(
                "Login rechazado por estado de cuenta. Ip={Ip} Email={Email} UsuarioId={UsuarioId} Estado={Estado}",
                clientIp,
                maskedEmail,
                user.UsuarioId,
                user.Estado);

            return LoginOutcome.UserNotActive("USER_NOT_ACTIVE", message);
        }

        var ok = PasswordHasher.Verify(password, user.PasswordHash);
        if (!ok)
        {
            _rateLimiter.RecordFailure(clientIp, email);

            user.IntentosFallidosLogin += 1;
            var lockoutTriggered = false;
            if (user.IntentosFallidosLogin >= 5)
            {
                user.LockoutFin = now.AddMinutes(15);
                lockoutTriggered = true;
            }
            user.ActualizadoEn = now;
            await _unitOfWork.SaveChangesAsync(ct);

            logger.LogWarning(
                "Login fallido: credenciales inválidas. Ip={Ip} Email={Email} UsuarioId={UsuarioId} IntentosFallidos={IntentosFallidos} CuentaBloqueada={CuentaBloqueada} BloqueadaHasta={BloqueadaHasta}",
                clientIp,
                maskedEmail,
                user.UsuarioId,
                user.IntentosFallidosLogin,
                lockoutTriggered,
                user.LockoutFin);

            return InvalidCredentials();
        }

        // Migra hashes antiguos (menos iteraciones o salt pequeño) al
        // esquema recomendado sin cambiar la contraseña del usuario.
        if (PasswordHasher.NeedsRehash(user.PasswordHash))
        {
            user.PasswordHash = PasswordHasher.HashPassword(password);
        }

        user.IntentosFallidosLogin = 0;
        user.LockoutFin = null;
        user.UltimoLoginEn = now;
        user.ActualizadoEn = now;

        var (roles, permissions) = await LoadUserAccessAsync(user.UsuarioId, ct);

        await _unitOfWork.SaveChangesAsync(ct);

        _rateLimiter.RecordSuccess(clientIp, email);

        logger.LogInformation(
            "Login exitoso. Ip={Ip} Email={Email} UsuarioId={UsuarioId}",
            clientIp,
            maskedEmail,
            user.UsuarioId);

        return LoginOutcome.Success(new UserInfo
        {
            Email = user.Email,
            Name = user.Nombre,
            Roles = roles,
            Permissions = permissions,
        }, user.UsuarioId);
    }

    public async Task<AuthenticatedSession?> RefreshAsync(int userId, CancellationToken ct)
    {
        var user = await _usuarios.FindActiveByIdAsync(userId, ct);
        if (user is null)
        {
            return null;
        }

        var (roles, permissions) = await LoadUserAccessAsync(user.UsuarioId, ct);

        return new AuthenticatedSession(user.UsuarioId, new UserInfo
        {
            Email = user.Email,
            Name = user.Nombre,
            Roles = roles,
            Permissions = permissions,
        });
    }

    public async Task<UserInfo> GetCurrentUserAsync(
        int userId,
        string email,
        string name,
        CancellationToken ct)
    {
        var (roles, permissions) = await LoadUserAccessAsync(userId, ct);

        return new UserInfo
        {
            Email = email,
            Name = name,
            Roles = roles,
            Permissions = permissions,
        };
    }

    private async Task<(string[] Roles, string[] Permissions)> LoadUserAccessAsync(
        int userId,
        CancellationToken ct)
    {
        var roles = await _usuarios.GetActiveRoleNamesAsync(userId, ct);
        var permissions = await _usuarios.GetActivePermissionPoliciesAsync(
            userId,
            PermissionKey.PolicyPrefix,
            ct);

        return (roles, permissions);
    }

    private static bool IsInvitationPending(InvitacionUsuario? invitation, DateTime now) =>
        invitation is not null &&
        invitation.UsadoEn is null &&
        invitation.CanceladaEn is null &&
        invitation.ExpiraEn > now;

    private static LoginOutcome InvalidCredentials() =>
        LoginOutcome.InvalidCredentials("INVALID_CREDENTIALS", "Email o contraseña incorrectos.");

    private static LoginOutcome TooManyRequests(TimeSpan retryAfter) =>
        LoginOutcome.TooManyRequests(
            retryAfter,
            "TOO_MANY_REQUESTS",
            "Demasiados intentos de inicio de sesión. Intenta nuevamente más tarde.");
}
