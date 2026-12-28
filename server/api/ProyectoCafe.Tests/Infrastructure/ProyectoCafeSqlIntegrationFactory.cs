using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Tests.Infrastructure;

/// <summary>
/// Factory de integración con SQL Server local.
/// Solo permite la base de datos ProyectoCafe_IntegrationTests.
/// </summary>
public class ProyectoCafeSqlIntegrationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AuthorizedDatabaseName = "ProyectoCafe_IntegrationTests";

    private readonly string _connectionString;

    public ProyectoCafeSqlIntegrationFactory()
    {
        var configured = Environment.GetEnvironmentVariable("PROYECTOCAFE_INTEGRATION_CONNECTION_STRING");
        _connectionString = string.IsNullOrWhiteSpace(configured)
            ? $"Server=localhost;Database={AuthorizedDatabaseName};Trusted_Connection=True;TrustServerCertificate=True;"
            : configured;

        ValidateConnectionString(_connectionString);

        // Asegura que AddInfrastructure (que se ejecuta al arrancar el host) vea la
        // cadena de conexión aunque appsettings.json la deje vacía para no versionar secretos.
        Environment.SetEnvironmentVariable("Database__ConnectionString", _connectionString);
    }

    public string ConnectionString => _connectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureLogging(logging =>
        {
            // Evita la salida de NLog/consola durante las pruebas SQL.
            logging.ClearProviders();
        });

        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            var settings = new Dictionary<string, string?>
            {
                ["Database:ConnectionString"] = _connectionString,
                ["Auth:Jwt:Issuer"] = "tests",
                ["Auth:Jwt:Audience"] = "tests",
                ["Auth:Jwt:SigningKey"] = ProyectoCafeApiFactory.DefaultSigningKey,
                ["Auth:Jwt:AccessTokenLifetimeMinutes"] = "60",
                ["Auth:Cookie:AccessTokenCookieName"] = "pc_at",
                ["Auth:Cookie:CsrfCookieName"] = "pc_csrf",
                ["Auth:Cookie:CsrfHeaderName"] = "X-CSRF",
                ["Auth:RateLimit:Enabled"] = "false",
                ["Cors:AllowedOrigins:0"] = "http://localhost:3010",
            };

            configBuilder.AddInMemoryCollection(settings);
        });

        builder.ConfigureServices(services =>
        {
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
            services.RemoveAll<DbContextOptions<ProyectoCafeDbContext>>();
            services.RemoveAll<ProyectoCafeDbContext>();

            services.AddDbContext<ProyectoCafeDbContext>(options =>
                options.UseSqlServer(_connectionString));
        });
    }

    public Task<HttpClient> CreateAuthenticatedClientAsync(string email)
    {
        return ProyectoCafeTestAuthentication.CreateAuthenticatedClientAsync(
            Services,
            cookies => CreateDefaultClient(new CookieContainerHandler(cookies)),
            email);
    }

    public async Task InitializeAsync()
    {
        // Aplica migraciones antes de arrancar el host: el bootstrap de
        // seguridad se ejecuta al iniciar y consulta el esquema actual, por lo
        // que la base debe estar al día antes de resolver los servicios.
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseSqlServer(_connectionString)
            .Options;

        await using (var migrationDb = new ProyectoCafeDbContext(options))
        {
            await migrationDb.Database.MigrateAsync();
        }

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var parametros = await db.ParametrosCosteo.SingleOrDefaultAsync();
        if (parametros is not null &&
            parametros.FechaInicioCosteo > new DateOnly(2020, 1, 1))
        {
            // La migración inicial fija la fecha de inicio al día en que se crea
            // la base. Los lotes de prueba usan fechas relativas al día actual,
            // así que se habilita el costeo histórico para evitar pruebas
            // dependientes del día de ejecución.
            parametros.FechaInicioCosteo = new DateOnly(2020, 1, 1);
            await db.SaveChangesAsync();
        }
    }

    public async Task<(int VariedadCafeId, int TipoTuesteCafeId, int TipoCompraCafeId)>
        SeedLoteCafeCatalogsAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        return await CatalogoCafeTestData.SeedLoteCafeAsync(db);
    }

    public async Task<(
        int CompraCafeId,
        int VariedadCafeId,
        int TipoTuesteCafeId,
        int TipoCompraCafeId)> SeedCompraCafeConSaldoAsync(
        decimal pesoInicialKg = 1000m,
        bool requiereSecado = false)
    {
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

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
    }

    private static void ValidateConnectionString(string connectionString)
    {
        var builder = new SqlConnectionStringBuilder(connectionString);
        if (!string.Equals(builder.InitialCatalog, AuthorizedDatabaseName, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"La base de datos de integración debe ser '{AuthorizedDatabaseName}'.");
        }
    }
}