using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Tests;

/// <summary>
/// Evita que el script oficial de despliegue vuelva a quedar desactualizado
/// respecto de las migraciones compiladas en Infrastructure.
/// </summary>
public sealed class MigrationScriptTests
{
    private const string ScriptRelativePath = "tools/sqlserver-migrate-current.sql";

    [Fact]
    public void OfficialScript_ContainsEveryKnownMigration()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseSqlServer(
                "Server=(localdb)\\mssqllocaldb;Database=ProyectoCafeDesignTime;" +
                "Trusted_Connection=True;TrustServerCertificate=True")
            .Options;

        using var db = new ProyectoCafeDbContext(options);
        var migrations = db.Database.GetMigrations().ToArray();

        Assert.NotEmpty(migrations);

        var scriptPath = FindRepositoryFile(ScriptRelativePath);
        var script = File.ReadAllText(scriptPath);

        foreach (var migration in migrations)
        {
            Assert.Contains(migration, script, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void ScriptsSql_SoloUsanDefaultsUtc()
    {
        var script = File.ReadAllText(FindRepositoryFile(ScriptRelativePath));
        var createScript = File.ReadAllText(
            FindRepositoryFile("tools/sqlserver-create-current.sql"));

        Assert.DoesNotContain("sysdatetime()", script, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(
            "sysdatetime()",
            createScript,
            StringComparison.OrdinalIgnoreCase);
        Assert.Contains("sysutcdatetime()", script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("sysutcdatetime()", createScript, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void OfficialScript_ContieneMigracionDeFechasYNormalizacionIdempotente()
    {
        var script = File.ReadAllText(FindRepositoryFile(ScriptRelativePath));

        Assert.Contains(
            "20261228004635_SepararInstantesUtcYFechasNegocio",
            script,
            StringComparison.Ordinal);
        Assert.Contains("CAST([FechaPago] AS date)", script, StringComparison.Ordinal);
        Assert.Contains("CAST([FechaProduccion] AS date)", script, StringComparison.Ordinal);
        Assert.Contains("CAST([FechaEnvasado] AS date)", script, StringComparison.Ordinal);
        Assert.Contains("CAST([FechaVencimiento] AS date)", script, StringComparison.Ordinal);
        Assert.Contains(
            "DATEADD(hour, 5, [FechaMovimiento])",
            script,
            StringComparison.Ordinal);
        Assert.Contains(
            "WHERE [FechaMovimiento] = CAST(CAST([FechaMovimiento] AS date) AS datetime2(7))",
            script,
            StringComparison.Ordinal);
        Assert.Contains(
            "DROP CONSTRAINT [CK_Inventario_LotesCafeTerminado_Fechas]",
            script,
            StringComparison.Ordinal);
        Assert.Contains(
            "ADD CONSTRAINT [CK_Inventario_LotesCafeTerminado_Fechas]",
            script,
            StringComparison.Ordinal);
        Assert.Contains(
            "ALTER TABLE [Ventas].[PagosVenta] ALTER COLUMN [FechaPago] date NOT NULL",
            script,
            StringComparison.Ordinal);
        Assert.Contains(
            "ALTER TABLE [Inventario].[LotesCafeTerminado] ALTER COLUMN [FechaProduccion] date NOT NULL",
            script,
            StringComparison.Ordinal);
    }

    [Fact]
    public void OfficialScript_ContieneMigracionDeAnulacionPagosVenta()
    {
        var script = File.ReadAllText(FindRepositoryFile(ScriptRelativePath));

        Assert.Contains(
            "AgregarAnulacionPagosVenta",
            script,
            StringComparison.Ordinal);
        Assert.Contains(
            "ALTER TABLE [Ventas].[PagosVenta] ADD [AnuladoEn] datetime2(7) NULL;",
            script,
            StringComparison.Ordinal);
        Assert.Contains(
            "ALTER TABLE [Ventas].[PagosVenta] ADD [AnuladoPorUsuarioId] int NULL;",
            script,
            StringComparison.Ordinal);
        Assert.Contains(
            "ALTER TABLE [Ventas].[PagosVenta] ADD [MotivoAnulacion] nvarchar(250) NULL;",
            script,
            StringComparison.Ordinal);
        Assert.Contains(
            "FK_PagosVenta_Usuarios_AnuladoPorUsuarioId",
            script,
            StringComparison.Ordinal);
    }

    [Fact]
    public void CreateCurrentScript_UsaDateParaFechasDeNegocioDeLotes()
    {
        var createScript = File.ReadAllText(
            FindRepositoryFile("tools/sqlserver-create-current.sql"));

        Assert.Contains("FechaProduccion date NOT NULL", createScript, StringComparison.Ordinal);
        Assert.Contains("FechaEnvasado date NULL", createScript, StringComparison.Ordinal);
        Assert.Contains("FechaVencimiento date NULL", createScript, StringComparison.Ordinal);
    }

    private static string FindRepositoryFile(string relativePath)
    {
        var normalized = relativePath.Replace('/', Path.DirectorySeparatorChar);
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, normalized);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(
            $"No se encontró '{relativePath}' partiendo de '{AppContext.BaseDirectory}'.");
    }
}
