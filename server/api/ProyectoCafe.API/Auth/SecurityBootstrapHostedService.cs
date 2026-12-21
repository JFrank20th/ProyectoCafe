using Microsoft.Extensions.Options;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Abstractions.Security;

namespace ProyectoCafe.API.Auth;

public sealed class SecurityBootstrapHostedService(
    IServiceProvider serviceProvider,
    IOptions<AuthOptions> authOptions,
    IHostEnvironment environment,
    IPermissionCatalog permissionCatalog,
    ILogger<SecurityBootstrapHostedService> logger) : IHostedService
{
    private readonly IServiceProvider _serviceProvider = serviceProvider;
    private readonly AuthOptions _authOptions = authOptions.Value;
    private readonly IHostEnvironment _environment = environment;
    private readonly IPermissionCatalog _permissionCatalog = permissionCatalog;
    private readonly ILogger<SecurityBootstrapHostedService> _logger = logger;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        // Defensa en profundidad: el validador de opciones ya rechaza usuarios
        // iniciales fuera de Development. Si por cualquier motivo se omitiera,
        // el arranque falla en lugar de sembrar cuentas de prueba en producción.
        if (!_environment.IsDevelopment() && _authOptions.Users.Count > 0)
        {
            throw new InvalidOperationException(
                "Auth:Users solo está permitido en Development. " +
                "Elimina los usuarios de prueba de la configuración antes de iniciar en este entorno.");
        }

        try
        {
            using var scope = _serviceProvider.CreateScope();
            var store = scope.ServiceProvider.GetRequiredService<ISecurityBootstrapStore>();

            if (_environment.IsDevelopment())
            {
                await store.MigrateAsync(cancellationToken);
            }
            else
            {
                // En producción no se siembran cuentas de prueba, pero una base
                // de datos existente podría conservar admin@local/admin o
                // user@local/user. Detectarlo aborta el arranque.
                await EnsureNoDefaultCredentialsAsync(store, cancellationToken);
            }

            await EnsurePredefinedRolesAsync(store, cancellationToken);
            await EnsurePermissionCatalogAsync(store, cancellationToken);
            await EnsureBootstrapRolesAsync(store, cancellationToken);

            // Los usuarios de prueba (admin@local/user@local) solo se siembran
            // en Development. Nunca se crean credenciales conocidas en otros
            // entornos.
            if (_environment.IsDevelopment())
            {
                await EnsureBootstrapUsersAsync(store, cancellationToken);
            }
        }
        catch (InsecureConfigurationException ex)
        {
            _logger.LogCritical(ex, "Security bootstrap detectó credenciales inseguras. Se aborta el arranque.");
            throw;
        }
        catch (Exception ex)
        {
            // El bootstrap de seguridad es obligatorio: si falla (por ejemplo, por
            // un error de conexión a la base de datos), la API no debe quedar
            // disponible como si estuviera lista.
            _logger.LogCritical(ex, "Security bootstrap no pudo ejecutarse. Se aborta el arranque de la API.");
            throw;
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private static async Task EnsureNoDefaultCredentialsAsync(
        ISecurityBootstrapStore store,
        CancellationToken ct)
    {
        var candidates = await store.GetDefaultCredentialCandidatesAsync(ct);

        foreach (var candidate in candidates)
        {
            if (!SecurityDefaults.IsKnownDefaultCredential(candidate.EmailNormalizado, candidate.PasswordHash))
            {
                continue;
            }

            throw new InsecureConfigurationException(
                $"Se detectó la cuenta de prueba '{candidate.EmailNormalizado}' con una contraseña predeterminada. " +
                "Cambia su contraseña o elimina la cuenta antes de iniciar en producción.");
        }
    }

    private async Task EnsurePredefinedRolesAsync(ISecurityBootstrapStore store, CancellationToken ct)
    {
        var catalog = _permissionCatalog.GetCatalog();
        var catalogPermissions = DistinctPermissions(
            catalog.SelectMany(item => item.Acciones.Select(accion => new SecurityPermission(item.Modulo, accion))));

        // El rol Admin recibe todos los permisos que la API expone en este momento.
        // Si el catálogo aún no está disponible, se usa el catálogo CRUD base como respaldo.
        var adminPermissions = catalogPermissions.Length > 0
            ? catalogPermissions
            : DistinctPermissions(Permissions.AllCrudPermissions()
                .Select(p => new SecurityPermission(p.Modulo, p.Accion)));

        static bool StartsWith(string module, string prefix) =>
            module.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);

        static bool IsAdministrationModule(string module) =>
            StartsWith(module, "Administracion.");

        SecurityRoleTemplate[] templates =
        [
            new(
                "Admin",
                "Acceso completo a todos los módulos de la aplicación.",
                CompleteMissingPermissions: true,
                adminPermissions),
            new(
                "Supervisor",
                "Acceso operativo a los módulos fuera de Administración, sin acciones de eliminación.",
                CompleteMissingPermissions: false,
                catalogPermissions
                    .Where(p => !IsAdministrationModule(p.Modulo) &&
                                !string.Equals(p.Accion, Permissions.Actions.Eliminar, StringComparison.OrdinalIgnoreCase))
                    .ToArray()),
            new(
                "Ventas",
                "Acceso completo a los módulos de Ventas.",
                CompleteMissingPermissions: false,
                catalogPermissions
                    .Where(p => StartsWith(p.Modulo, "Ventas."))
                    .ToArray()),
            new(
                "Compras",
                "Acceso completo a los módulos de Compras.",
                CompleteMissingPermissions: false,
                catalogPermissions
                    .Where(p => StartsWith(p.Modulo, "Compras."))
                    .ToArray()),
            new(
                "Inventario y costos",
                "Acceso completo a los módulos de Inventario y Costos.",
                CompleteMissingPermissions: false,
                catalogPermissions
                    .Where(p => StartsWith(p.Modulo, "Inventario.") || StartsWith(p.Modulo, "Costos."))
                    .ToArray()),
            new(
                "Consulta",
                "Consulta de los módulos fuera de Administración.",
                CompleteMissingPermissions: false,
                catalogPermissions
                    .Where(p => !IsAdministrationModule(p.Modulo) &&
                                string.Equals(p.Accion, Permissions.Actions.Ver, StringComparison.OrdinalIgnoreCase))
                    .ToArray()),
        ];

        foreach (var template in templates)
        {
            var status = await store.EnsurePredefinedRoleAsync(template, ct);
            if (status == PredefinedRoleSeedStatus.SkippedExistingCustomRole)
            {
                _logger.LogWarning(
                    "No se configuró el rol predefinido '{Rol}' porque ya existe un rol personalizado con ese nombre. Se conservan sus permisos.",
                    template.Name);
            }
        }
    }

    private async Task EnsurePermissionCatalogAsync(ISecurityBootstrapStore store, CancellationToken ct)
    {
        var catalogPermissions = DistinctPermissions(
            _permissionCatalog.GetCatalog()
                .SelectMany(item => item.Acciones.Select(accion => new SecurityPermission(item.Modulo, accion))));

        if (catalogPermissions.Length == 0)
        {
            return;
        }

        await store.SyncPermissionCatalogAsync(catalogPermissions, ct);
    }

    private static SecurityPermission[] DistinctPermissions(IEnumerable<SecurityPermission> permissions) =>
        permissions
            .DistinctBy(
                p => $"{p.Modulo}:{p.Accion}",
                StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private async Task EnsureBootstrapRolesAsync(ISecurityBootstrapStore store, CancellationToken ct)
    {
        var roleNames = _authOptions.Users
            .SelectMany(u => u.Roles)
            .Concat(["Admin", "User"])
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (roleNames.Length == 0)
        {
            roleNames = ["Admin", "User"];
        }

        await store.EnsureRolesAsync(roleNames, ct);
    }

    private async Task EnsureBootstrapUsersAsync(ISecurityBootstrapStore store, CancellationToken ct)
    {
        var users = _authOptions.Users
            .Select(seed => new SecurityBootstrapUser(
                seed.Email,
                seed.Name,
                seed.PasswordHash,
                seed.Roles))
            .ToArray();

        await store.EnsureUsersAsync(users, ct);
    }
}
