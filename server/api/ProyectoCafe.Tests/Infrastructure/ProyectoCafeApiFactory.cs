using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Application.Security;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Tests.Infrastructure;

/// <summary>
/// Factory compartida por las pruebas de integración. Cada instancia usa una base de datos
/// en memoria aislada para que las pruebas puedan ejecutarse en paralelo sin compartir estado.
/// </summary>
public sealed class ProyectoCafeApiFactory : WebApplicationFactory<Program>
{
    public const string DefaultPassword = "SuperSecret123!";
    public const string DefaultSigningKey = "tests-signing-key-with-32-bytes-minimum!!";

    private static readonly IServiceProvider SharedInMemoryProvider = new ServiceCollection()
        .AddEntityFrameworkInMemoryDatabase()
        .BuildServiceProvider();

    // Los usuarios de prueba usan un hash legado (10 000 iteraciones) para que las pruebas
    // de rehash sigan siendo representativas. Se calcula una sola vez por proceso.
    private static readonly string LegacyTestPasswordHash =
        PasswordHasher.HashPassword(DefaultPassword, iterations: 10_000);

    private readonly string _databaseName = $"proyecto-cafe-tests-{Guid.NewGuid():N}";
    private readonly IReadOnlyDictionary<string, string?> _overrides;
    private readonly string _environment;
    private readonly bool _configureDefaultCorsOrigin;
    private readonly Action<IServiceCollection>? _configureServices;

    public ProyectoCafeApiFactory()
        : this(null, "Testing", true, null)
    {
    }

    internal ProyectoCafeApiFactory(
        IReadOnlyDictionary<string, string?>? overrides = null,
        string environment = "Testing",
        bool configureDefaultCorsOrigin = true,
        Action<IServiceCollection>? configureServices = null)
    {
        _overrides = overrides ?? new Dictionary<string, string?>();
        _environment = environment;
        _configureDefaultCorsOrigin = configureDefaultCorsOrigin;
        _configureServices = configureServices;

        // appsettings.json deja la cadena vacía para no versionar secretos; se
        // proporciona un valor no secreto para que AddInfrastructure valide al arrancar.
        Environment.SetEnvironmentVariable(
            "Database__ConnectionString",
            "Server=(localdb)\\mssqllocaldb;Database=ProyectoCafeTests;Trusted_Connection=True;TrustServerCertificate=True");
    }

    internal CapturingLoggerProvider Logs { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);

        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            var settings = new Dictionary<string, string?>
            {
                ["Database:ConnectionString"] = "Server=(localdb)\\mssqllocaldb;Database=ProyectoCafeTests;Trusted_Connection=True;TrustServerCertificate=True",
                ["Auth:Jwt:Issuer"] = "tests",
                ["Auth:Jwt:Audience"] = "tests",
                ["Auth:Jwt:SigningKey"] = DefaultSigningKey,
                ["Auth:Jwt:AccessTokenLifetimeMinutes"] = "60",
                ["Auth:Cookie:AccessTokenCookieName"] = "pc_at",
                ["Auth:Cookie:CsrfCookieName"] = "pc_csrf",
                ["Auth:Cookie:CsrfHeaderName"] = "X-CSRF",
                // Las pruebas de autenticación que necesitan el limitador lo habilitan explícitamente.
                ["Auth:RateLimit:Enabled"] = "false",
                ["Web:RateLimit:Enabled"] = "false",
            };

            if (_configureDefaultCorsOrigin)
            {
                settings["Cors:AllowedOrigins:0"] = "http://localhost:3010";
            }

            foreach (var (key, value) in _overrides)
            {
                settings[key] = value;
            }

            configBuilder.AddInMemoryCollection(settings);
        });

        builder.ConfigureLogging(logging =>
        {
            // En pruebas se sustituye NLog/consola por el capturador en memoria para
            // evitar E/S y ruido de logs; las pruebas que inspeccionan logs siguen viendo
            // los mismos eventos a trav�s de Logs.
            logging.ClearProviders();
            logging.AddProvider(Logs);
        });

        builder.ConfigureServices(services =>
        {
            RemoveHostedService<SecurityBootstrapHostedService>(services);

            // Data Protection ef�mero evita leer/escribir el llavero del perfil de usuario
            // (y el acceso a DPAPI en Windows) en cada host de pruebas.
            services.AddDataProtection().UseEphemeralDataProtectionProvider();

            services.RemoveAll<DbContextOptions<ProyectoCafeDbContext>>();
            services.RemoveAll<ProyectoCafeDbContext>();

            services.AddDbContext<ProyectoCafeDbContext>(options =>
            {
                options.UseInMemoryDatabase(_databaseName);
                options.UseInternalServiceProvider(SharedInMemoryProvider);
            });

            _configureServices?.Invoke(services);
        });
    }

    /// <summary>
    /// Deja la base en memoria vac�a antes de cada prueba para que un mismo host pueda
    /// reutilizarse dentro de una clase sin compartir estado entre pruebas.
    /// </summary>
    public async Task ResetAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        await db.Database.EnsureDeletedAsync();
        Logs.Clear();
    }

    public async Task<int> SeedUserAsync(
        string email,
        UsuarioEstado state = UsuarioEstado.Activo,
        string? password = null,
        params string[] roles)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();

        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = new Usuario
        {
            Email = normalizedEmail,
            EmailNormalizado = normalizedEmail,
            Nombre = $"Test {normalizedEmail}",
            PasswordHash = password is null
                ? LegacyTestPasswordHash
                : PasswordHasher.HashPassword(password, iterations: 10_000),
            Estado = state,
            CreadoEn = DateTime.UtcNow,
        };

        db.Usuarios.Add(user);
        await db.SaveChangesAsync();

        foreach (var roleName in roles.Where(name => !string.IsNullOrWhiteSpace(name)))
        {
            var role = await db.Roles.SingleOrDefaultAsync(r => r.Nombre == roleName.Trim());
            if (role is null)
            {
                role = new Rol { Nombre = roleName.Trim(), Estado = RolEstado.Activo };
                db.Roles.Add(role);
                await db.SaveChangesAsync();
            }

            db.UsuariosRoles.Add(new UsuarioRol { UsuarioId = user.UsuarioId, RolId = role.RolId });
        }

        await db.SaveChangesAsync();
        return user.UsuarioId;
    }

    public async Task<int> SeedUserWithPermissionsAsync(
        string email,
        params (string Modulo, string Accion)[] permissions)
    {
        var roleName = $"Role-{Guid.NewGuid():N}";
        await SeedRoleAsync(roleName, RolEstado.Activo, permissions);
        return await SeedUserAsync(email, roles: roleName);
    }

    public async Task<int> SeedRoleAsync(
        string name,
        RolEstado state = RolEstado.Activo,
        params (string Modulo, string Accion)[] permissions)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();

        var role = await db.Roles.SingleOrDefaultAsync(r => r.Nombre == name);
        if (role is null)
        {
            role = new Rol { Nombre = name, Estado = state };
            db.Roles.Add(role);
            await db.SaveChangesAsync();
        }

        foreach (var (modulo, accion) in permissions)
        {
            db.RolesPermisos.Add(new RolPermiso
            {
                RolId = role.RolId,
                Modulo = modulo,
                Accion = accion,
            });
        }

        await db.SaveChangesAsync();
        return role.RolId;
    }

    public async Task<int> SeedPredefinedRoleAsync(
        string name,
        RolEstado state = RolEstado.Activo,
        params (string Modulo, string Accion)[] permissions)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();

        var role = await db.Roles.SingleOrDefaultAsync(r => r.Nombre == name);
        if (role is null)
        {
            role = new Rol { Nombre = name, Estado = state, EsPredefinido = true };
            db.Roles.Add(role);
            await db.SaveChangesAsync();
        }
        else
        {
            role.EsPredefinido = true;
            role.Estado = state;
            await db.SaveChangesAsync();
        }

        foreach (var (modulo, accion) in permissions)
        {
            db.RolesPermisos.Add(new RolPermiso
            {
                RolId = role.RolId,
                Modulo = modulo,
                Accion = accion,
            });
        }

        await db.SaveChangesAsync();
        return role.RolId;
    }

    /// <summary>
    /// Crea un cliente autenticado emitiendo directamente la cookie JWT y la cookie CSRF
    /// con la misma configuraci�n de la API, sin ejecutar PBKDF2 del endpoint de login.
    /// Las pruebas que validan el flujo real de login deben usar
    /// <see cref="CreateAuthenticatedClientViaLoginAsync"/>.
    /// </summary>
    public Task<HttpClient> CreateAuthenticatedClientAsync(
        string email,
        string? password = null,
        string? csrfTokenOverride = null)
    {
        _ = password;
        return ProyectoCafeTestAuthentication.CreateAuthenticatedClientAsync(
            Services,
            cookies => CreateDefaultClient(new CookieContainerHandler(cookies)),
            email,
            csrfTokenOverride);
    }

    /// <summary>
    /// Flujo completo de login por HTTP. Se reserva para pruebas que verifican
    /// autenticaci�n, rotaci�n de cookies, rate limiting o rehash de contrase�as.
    /// </summary>
    public async Task<HttpClient> CreateAuthenticatedClientViaLoginAsync(
        string email,
        string? password = null,
        string? csrfTokenOverride = null)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = true,
        });

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email,
            password = password ?? DefaultPassword,
        });

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"No se pudo autenticar a '{email}'. HTTP {(int)response.StatusCode}: {body}");
        }

        var csrfToken = csrfTokenOverride ?? ReadCookie(response, "pc_csrf");
        if (!string.IsNullOrWhiteSpace(csrfToken))
        {
            client.DefaultRequestHeaders.TryAddWithoutValidation("X-CSRF", csrfToken);
        }

        return client;
    }

    public async Task<Usuario> GetUserAsync(int userId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        return await db.Usuarios.AsNoTracking().SingleAsync(u => u.UsuarioId == userId);
    }

    public async Task SetUserStateAsync(int userId, UsuarioEstado state)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var user = await db.Usuarios.SingleAsync(u => u.UsuarioId == userId);
        user.Estado = state;
        await db.SaveChangesAsync();
    }

    public async Task<Usuario?> FindUserByEmailAsync(string email)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var normalizedEmail = email.Trim().ToLowerInvariant();
        return await db.Usuarios.AsNoTracking().SingleOrDefaultAsync(u => u.EmailNormalizado == normalizedEmail);
    }

    public async Task<Rol> GetRoleAsync(int roleId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        return await db.Roles.AsNoTracking().SingleAsync(r => r.RolId == roleId);
    }

    public async Task<string[]> GetUserRolesAsync(int userId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        return await db.UsuariosRoles
            .Where(ur => ur.UsuarioId == userId)
            .Join(db.Roles, ur => ur.RolId, r => r.RolId, (_, r) => r.Nombre)
            .OrderBy(name => name)
            .ToArrayAsync();
    }

    public async Task<(string Modulo, string Accion)[]> GetRolePermissionsAsync(int roleId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        return await db.RolesPermisos
            .Where(rp => rp.RolId == roleId)
            .OrderBy(rp => rp.Modulo)
            .ThenBy(rp => rp.Accion)
            .Select(rp => new ValueTuple<string, string>(rp.Modulo, rp.Accion))
            .ToArrayAsync();
    }

    public async Task SeedPermissionExceptionAsync(
        int userId,
        string modulo,
        string accion,
        bool permitido)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        db.ExcepcionesPermisosUsuario.Add(new ExcepcionPermisoUsuario
        {
            UsuarioId = userId,
            Modulo = modulo,
            Accion = accion,
            Permitido = permitido,
        });
        await db.SaveChangesAsync();
    }

    public async Task<(string Modulo, string Accion, bool Permitido)[]> GetPermissionExceptionsAsync(int userId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        return await db.ExcepcionesPermisosUsuario
            .AsNoTracking()
            .Where(e => e.UsuarioId == userId)
            .OrderBy(e => e.Modulo)
            .ThenBy(e => e.Accion)
            .Select(e => new ValueTuple<string, string, bool>(e.Modulo, e.Accion, e.Permitido))
            .ToArrayAsync();
    }

    public async Task<InvitacionUsuario> GetInvitationAsync(int invitationId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        return await db.InvitacionesUsuarios
            .AsNoTracking()
            .Include(i => i.Roles)
            .Include(i => i.Permisos)
            .SingleAsync(i => i.InvitacionUsuarioId == invitationId);
    }

    public async Task SetInvitationExpirationAsync(int invitationId, DateTime expiresAt)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var invitation = await db.InvitacionesUsuarios.SingleAsync(i => i.InvitacionUsuarioId == invitationId);
        invitation.ExpiraEn = expiresAt;
        await db.SaveChangesAsync();
    }

    public async Task SetRoleStateAsync(int roleId, RolEstado state)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var role = await db.Roles.SingleAsync(r => r.RolId == roleId);
        role.Estado = state;
        await db.SaveChangesAsync();
    }

    public async Task<int> SeedPresentacionCafeAsync(
        string codigo,
        string nombre,
        int pesoUnitarioGramos,
        EstadoCatalogoCafe estado = EstadoCatalogoCafe.Activo)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();

        var presentacion = new PresentacionCafe
        {
            Codigo = codigo.Trim().ToUpperInvariant(),
            Nombre = nombre.Trim(),
            PesoUnitarioGramos = pesoUnitarioGramos,
            Estado = estado,
            CreadoEn = DateTime.UtcNow,
        };

        db.PresentacionesCafe.Add(presentacion);
        await db.SaveChangesAsync();
        return presentacion.PresentacionCafeId;
    }

    public async Task<int> SeedTipoCafeAsync(
        string codigo,
        string nombre,
        EstadoCatalogoCafe estado = EstadoCatalogoCafe.Activo)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();

        var tipo = new TipoCafe
        {
            Codigo = codigo.Trim().ToUpperInvariant(),
            Nombre = nombre.Trim(),
            Estado = estado,
            CreadoEn = DateTime.UtcNow,
        };

        db.TiposCafe.Add(tipo);
        await db.SaveChangesAsync();
        return tipo.TipoCafeId;
    }

    public async Task<(
        int Presentacion250Id,
        int Presentacion454Id,
        int TipoGranoId,
        int TipoMolidoId,
        int VariedadCafeId,
        int TipoTuesteCafeId,
        int TipoCompraCafeId)> SeedInventarioCafeCatalogsAsync()
    {
        await EnsureCosteoBaseAsync();
        var presentacion250 = await SeedPresentacionCafeAsync("250G", "250 g", 250);
        var presentacion454 = await SeedPresentacionCafeAsync("454G", "454 g", 454);
        var tipoGrano = await SeedTipoCafeAsync("GRANO", "Grano");
        var tipoMolido = await SeedTipoCafeAsync("MOLIDO", "Molido");
        var loteCatalogs = await SeedLoteCafeCatalogsAsync();

        return (
            presentacion250,
            presentacion454,
            tipoGrano,
            tipoMolido,
            loteCatalogs.VariedadCafeId,
            loteCatalogs.TipoTuesteCafeId,
            loteCatalogs.TipoCompraCafeId);
    }

    public async Task<(int VariedadCafeId, int TipoTuesteCafeId, int TipoCompraCafeId)>
        SeedLoteCafeCatalogsAsync()
    {
        await EnsureCosteoBaseAsync();
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        return await CatalogoCafeTestData.SeedLoteCafeAsync(db);
    }

    /// <summary>
    /// Garantiza el mínimo del módulo de costos que la migración crea en SQL
    /// Server pero que la base en memoria de las pruebas no ejecuta.
    /// </summary>
    private async Task EnsureCosteoBaseAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var now = DateTime.UtcNow;

        if (!await db.ParametrosCosteo.AnyAsync())
        {
            db.ParametrosCosteo.Add(new ParametroCosteo
            {
                ParametroCosteoId = ParametroCosteo.FilaUnicaId,
                FechaInicioCosteo = new DateOnly(2020, 1, 1),
                CreadoEn = now,
            });
        }

        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Crea una compra con inventario disponible para las pruebas de consumo
    /// transaccional de lotes tostados.
    /// </summary>
    public async Task<(
        int CompraCafeId,
        int VariedadCafeId,
        int TipoTuesteCafeId,
        int TipoCompraCafeId)> SeedCompraCafeConSaldoAsync(
        decimal pesoInicialKg = 1000m,
        bool requiereSecado = false)
    {
        await EnsureCosteoBaseAsync();
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var now = DateTime.UtcNow;

        var caficultor = new Caficultor
        {
            TipoIdentificacion = "CC",
            NumeroIdentificacion = $"C-{suffix}",
            Nombre = $"Caficultor {suffix}",
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        var variedad = new VariedadCafe
        {
            Codigo = $"VAR-{suffix}",
            Nombre = $"Variedad {suffix}",
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        var tueste = new TipoTuesteCafe
        {
            Codigo = $"TUE-{suffix}",
            Nombre = $"Tueste {suffix}",
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        var tipoCompra = new TipoCompraCafe
        {
            Codigo = $"PRO-{suffix}",
            Nombre = $"Proceso {suffix}",
            RequiereSecado = requiereSecado,
            PorcentajePrecioCarga = 100m,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };

        db.Caficultores.Add(caficultor);
        db.VariedadesCafe.Add(variedad);
        db.TiposTuesteCafe.Add(tueste);
        db.TiposCompraCafe.Add(tipoCompra);
        await db.SaveChangesAsync();

        var service = scope.ServiceProvider.GetRequiredService<CompraCafeService>();
        var result = await service.CreateCompraAsync(
            new CreateCompraCafeRequest
            {
                CaficultorId = caficultor.CaficultorId,
                FechaCompra = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(now),
                TipoCompraCafeId = tipoCompra.TipoCompraCafeId,
                VariedadCafeId = variedad.VariedadCafeId,
                PesoInicialKg = pesoInicialKg,
                PrecioCarga = 1000m,
                Observacion = "Compra de prueba de trazabilidad.",
            },
            usuarioId: null,
            CancellationToken.None);

        if (!result.IsSuccess)
        {
            throw new InvalidOperationException(
                $"No se pudo crear la compra de prueba: {string.Join("; ", result.Errors.SelectMany(x => x.Value))}");
        }

        if (requiereSecado)
        {
            var secado = await service.RegistrarSecadoAsync(
                result.Value!.CompraCafeId,
                new RegistrarSecadoCompraCafeRequest
                {
                    FechaRecoleccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(now).AddDays(-2),
                    PesoFinalKg = pesoInicialKg,
                    FechaPesajeFinal = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(now).AddDays(-1),
                    Completo = true,
                    Observacion = "Secado de prueba.",
                },
                usuarioId: null,
                CancellationToken.None);

            if (!secado.IsSuccess)
            {
                throw new InvalidOperationException(
                    $"No se pudo registrar el secado de prueba: {string.Join("; ", secado.Errors.SelectMany(x => x.Value))}");
            }
        }

        return (
            result.Value!.CompraCafeId,
            variedad.VariedadCafeId,
            tueste.TipoTuesteCafeId,
            tipoCompra.TipoCompraCafeId);
    }

    public async Task SetLoteCafeEstadoAsync(int loteCafeId, EstadoLoteCafe estado)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var lote = await db.LotesCafeTerminado.SingleAsync(l => l.LoteCafeId == loteCafeId);
        lote.Estado = estado;
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Crea un lote histórico como los existentes antes de la trazabilidad:
    /// sin materia prima vinculada, con su ingreso inicial de producto terminado.
    /// </summary>
    public async Task<(
        int LoteCafeId,
        int PresentacionCafeId,
        int TipoCafeId)> SeedLoteCafeHistoricoAsync(
        string codigoLote,
        int cantidadPaquetes = 20,
        int pesoUnitarioGramos = 250)
    {
        await EnsureCosteoBaseAsync();
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var now = DateTime.UtcNow;
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();

        var presentacion = new PresentacionCafe
        {
            Codigo = $"HIS-{suffix}",
            Nombre = $"Presentación histórica {suffix}",
            PesoUnitarioGramos = pesoUnitarioGramos,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        var tipoCafe = new TipoCafe
        {
            Codigo = $"HIST-{suffix}",
            Nombre = $"Café histórico {suffix}",
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };

        db.PresentacionesCafe.Add(presentacion);
        db.TiposCafe.Add(tipoCafe);
        await db.SaveChangesAsync();

        var fechaProduccion = ProyectoCafe.Application.Common.BusinessTime
            .ToBusinessDate(now).AddDays(-10);
        var lote = new LoteCafeTerminado
        {
            CodigoLote = codigoLote.Trim().ToUpperInvariant(),
            FechaProduccion = fechaProduccion.ToDateOnly(),
            FechaVencimiento = fechaProduccion.AddMonths(3).ToDateOnly(),
            Estado = EstadoLoteCafe.Activo,
            Observacion = "Lote histórico sin trazabilidad.",
            EsMezcla = false,
            PesoMateriaPrimaKg = null,
            PesoProducidoKg = null,
            CreadoEn = now,
        };

        db.LotesCafeTerminado.Add(lote);
        await db.SaveChangesAsync();

        var existencia = new LoteCafeExistencia
        {
            LoteCafeId = lote.LoteCafeId,
            PresentacionCafeId = presentacion.PresentacionCafeId,
            TipoCafeId = tipoCafe.TipoCafeId,
            CantidadPaquetes = cantidadPaquetes,
            PesoUnitarioGramos = pesoUnitarioGramos,
            CreadoEn = now,
        };

        db.LotesCafeExistencias.Add(existencia);
        await db.SaveChangesAsync();

        db.MovimientosLoteCafe.Add(new MovimientoLoteCafe
        {
            LoteCafeExistenciaId = existencia.LoteCafeExistenciaId,
            TipoMovimiento = TipoMovimientoLoteCafe.Ingreso,
            OrigenMovimiento = OrigenMovimientoLoteCafe.ProduccionInicial,
            CantidadPaquetes = cantidadPaquetes,
            PesoNetoKg = Math.Round(
                cantidadPaquetes * (decimal)pesoUnitarioGramos / 1000m,
                3,
                MidpointRounding.AwayFromZero),
            FechaMovimiento = ProyectoCafe.Application.Common.BusinessTime
                .ToUtcStartOfBusinessDay(lote.FechaProduccion),
            Observacion = "Producción inicial del lote.",
            CreadoEn = now,
        });
        await db.SaveChangesAsync();

        return (lote.LoteCafeId, presentacion.PresentacionCafeId, tipoCafe.TipoCafeId);
    }

    public static string ReadCookie(HttpResponseMessage response, string cookieName)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var headers))
        {
            return string.Empty;
        }

        foreach (var header in headers)
        {
            var parts = header.Split(';', 2);
            var index = parts[0].IndexOf('=', StringComparison.Ordinal);
            if (index <= 0)
            {
                continue;
            }

            if (string.Equals(parts[0][..index], cookieName, StringComparison.Ordinal))
            {
                return Uri.UnescapeDataString(parts[0][(index + 1)..]);
            }
        }

        return string.Empty;
    }

    private static void RemoveHostedService<TService>(IServiceCollection services)
        where TService : class, IHostedService
    {
        var descriptors = services
            .Where(descriptor => descriptor.ServiceType == typeof(IHostedService)
                && descriptor.ImplementationType == typeof(TService))
            .ToArray();

        foreach (var descriptor in descriptors)
        {
            services.Remove(descriptor);
        }
    }

    internal sealed class CapturingLoggerProvider : ILoggerProvider
    {
        private readonly ConcurrentQueue<CapturedLog> _entries = new();

        public IReadOnlyCollection<CapturedLog> Entries => _entries;

        public void Clear()
        {
            while (_entries.TryDequeue(out _))
            {
            }
        }

        public ILogger CreateLogger(string categoryName) => new CapturingLogger(categoryName, _entries);

        public void Dispose()
        {
        }

        public sealed record CapturedLog(string Category, LogLevel Level, string Message);

        private sealed class CapturingLogger(string category, ConcurrentQueue<CapturedLog> entries) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                entries.Enqueue(new CapturedLog(category, logLevel, formatter(state, exception)));
            }
        }
    }
}
