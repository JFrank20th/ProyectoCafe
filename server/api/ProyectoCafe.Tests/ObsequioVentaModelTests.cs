using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Tests;

public sealed class ObsequioVentaModelTests
{
    private const string SqlServerConnection =
        "Server=(localdb)\\mssqllocaldb;Database=ProyectoCafeModelTests;" +
        "Trusted_Connection=True;TrustServerCertificate=True";

    private static ProyectoCafeDbContext CreateRelationalContext()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseSqlServer(SqlServerConnection)
            .Options;

        return new ProyectoCafeDbContext(options);
    }

    [Fact]
    public void Model_MapsObsequioColumnsAndCheckConstraints()
    {
        using var db = CreateRelationalContext();
        var model = db.GetService<IDesignTimeModel>().Model;

        var detalle = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(VentaDetalle)));
        var precio = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(PrecioVenta)));

        var esObsequio = detalle.FindProperty(nameof(VentaDetalle.EsObsequio))!;
        Assert.Equal("bit", esObsequio.GetColumnType());
        Assert.False(esObsequio.IsNullable);
        Assert.Equal(false, esObsequio.GetDefaultValue());

        var motivo = detalle.FindProperty(nameof(VentaDetalle.MotivoObsequio))!;
        Assert.Equal(250, motivo.GetMaxLength());
        Assert.True(motivo.IsNullable);

        var precioReferencia = detalle.FindProperty(nameof(VentaDetalle.PrecioReferenciaUnitario))!;
        Assert.Equal("decimal(18,2)", precioReferencia.GetColumnType());
        Assert.True(precioReferencia.IsNullable);

        Assert.Contains(detalle.GetCheckConstraints(), x =>
            x.Name == "CK_Ventas_VentaDetalles_Obsequio" &&
            x.Sql == "[EsObsequio] = 0 OR ([PrecioUnitario] = 0 AND [Subtotal] = 0 AND [MotivoObsequio] IS NOT NULL)");
        Assert.Contains(precio.GetCheckConstraints(), x =>
            x.Name == "CK_Ventas_PreciosVenta_Precio" &&
            x.Sql == "[Precio] > 0");
    }
}

[Collection("SqlIntegration")]
public sealed class ObsequioVentaMigrationSqlTests
{
    private const string PreviousMigration =
        "20261225235450_AgregarEdicionConsumoLote";

    [Fact]
    public async Task Migration_AplicaYRevierteColumnasYChecksSobreDatosHistoricos()
    {
        var baseConnection = Environment.GetEnvironmentVariable(
            "PROYECTOCAFE_INTEGRATION_CONNECTION_STRING")
            ?? "Server=localhost;Database=ProyectoCafe_IntegrationTests;" +
               "Trusted_Connection=True;TrustServerCertificate=True;";

        var databaseName = $"ProyectoCafe_ObsequioVenta_{Guid.NewGuid():N}";
        var masterConnection = new SqlConnectionStringBuilder(baseConnection)
        {
            InitialCatalog = "master",
        };
        var testConnection = new SqlConnectionStringBuilder(baseConnection)
        {
            InitialCatalog = databaseName,
        };

        await ExecuteAsync(
            masterConnection.ConnectionString,
            $"CREATE DATABASE [{databaseName}];");

        try
        {
            var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
                .UseSqlServer(testConnection.ConnectionString)
                .Options;

            await using var db = new ProyectoCafeDbContext(options);
            await db.GetService<IMigrator>().MigrateAsync(PreviousMigration);
            await db.Database.ExecuteSqlRawAsync(SeedHistoricSql);

            await db.Database.MigrateAsync();

            Assert.Equal(
                0,
                await ScalarIntAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT COUNT(*)
                    FROM [Ventas].[VentaDetalles]
                    WHERE [EsObsequio] = 1;
                    """));
            Assert.Equal(
                1,
                await ScalarIntAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT COUNT(*)
                    FROM [Ventas].[VentaDetalles] d
                    INNER JOIN [Ventas].[Ventas] v ON v.[VentaId] = d.[VentaId]
                    WHERE v.[NumeroVenta] = 9001
                      AND d.[EsObsequio] = 0
                      AND d.[MotivoObsequio] IS NULL
                      AND d.[PrecioReferenciaUnitario] IS NULL;
                    """));
            Assert.Equal(
                2,
                await ScalarIntAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT COUNT(*)
                    FROM sys.check_constraints
                    WHERE name IN (
                        N'CK_Ventas_VentaDetalles_Obsequio',
                        N'CK_Ventas_PreciosVenta_Precio');
                    """));

            await ExecuteAsync(
                testConnection.ConnectionString,
                """
                INSERT INTO [Ventas].[VentaDetalles]
                    ([VentaId], [PresentacionCafeId], [TipoCafeId], [PrecioVentaId],
                     [CantidadPaquetes], [PrecioUnitario], [Subtotal], [EsObsequio],
                     [MotivoObsequio], [PrecioReferenciaUnitario], [CreadoEn])
                VALUES
                    (1, 1, 1, 1, 1, 0, 0, 1, N'Obsequio de bienvenida', 5000, SYSUTCDATETIME());
                """);

            await Assert.ThrowsAsync<SqlException>(() => ExecuteAsync(
                testConnection.ConnectionString,
                """
                INSERT INTO [Ventas].[VentaDetalles]
                    ([VentaId], [PresentacionCafeId], [TipoCafeId], [PrecioVentaId],
                     [CantidadPaquetes], [PrecioUnitario], [Subtotal], [EsObsequio],
                     [MotivoObsequio], [CreadoEn])
                VALUES
                    (1, 1, 1, 1, 1, 0, 0, 1, NULL, SYSUTCDATETIME());
                """));

            await Assert.ThrowsAsync<SqlException>(() => ExecuteAsync(
                testConnection.ConnectionString,
                """
                INSERT INTO [Ventas].[VentaDetalles]
                    ([VentaId], [PresentacionCafeId], [TipoCafeId], [PrecioVentaId],
                     [CantidadPaquetes], [PrecioUnitario], [Subtotal], [EsObsequio],
                     [MotivoObsequio], [CreadoEn])
                VALUES
                    (1, 1, 1, 1, 1, 0, 5000, 1, N'Obsequio inválido', SYSUTCDATETIME());
                """));

            await Assert.ThrowsAsync<SqlException>(() => ExecuteAsync(
                testConnection.ConnectionString,
                """
                INSERT INTO [Ventas].[PreciosVenta]
                    ([Nombre], [PresentacionCafeId], [Precio], [Estado], [CreadoEn])
                VALUES
                    (N'Precio cero', 1, 0, 1, SYSUTCDATETIME());
                """));

            await db.GetService<IMigrator>().MigrateAsync(PreviousMigration);

            Assert.Equal(
                0,
                await ScalarIntAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT COUNT(*)
                    FROM sys.columns
                    WHERE object_id = OBJECT_ID(N'[Ventas].[VentaDetalles]')
                      AND name IN (N'EsObsequio', N'MotivoObsequio', N'PrecioReferenciaUnitario');
                    """));
            Assert.Equal(
                0,
                await ScalarIntAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT COUNT(*)
                    FROM sys.check_constraints
                    WHERE name IN (
                        N'CK_Ventas_VentaDetalles_Obsequio',
                        N'CK_Ventas_PreciosVenta_Precio');
                    """));
            Assert.Equal(
                1,
                await ScalarIntAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT COUNT(*)
                    FROM [Ventas].[VentaDetalles] d
                    INNER JOIN [Ventas].[Ventas] v ON v.[VentaId] = d.[VentaId]
                    WHERE v.[NumeroVenta] = 9001
                      AND d.[PrecioUnitario] = 5000
                      AND d.[Subtotal] = 5000;
                    """));
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await ExecuteAsync(
                masterConnection.ConnectionString,
                $"""
                IF DB_ID(N'{databaseName}') IS NOT NULL
                BEGIN
                    ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{databaseName}];
                END
                """);
        }
    }

    private static async Task<int> ScalarIntAsync(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private const string SeedHistoricSql =
        """
        DECLARE @Now datetime2(7) = SYSUTCDATETIME();

        INSERT INTO [Inventario].[PresentacionesCafe]
            ([Codigo], [Nombre], [PesoUnitarioGramos], [Estado], [CreadoEn])
        VALUES (N'OB-250', N'Obsequio 250 g', 250, 1, @Now);
        DECLARE @PresentacionId int = SCOPE_IDENTITY();

        INSERT INTO [Inventario].[TiposCafe]
            ([Codigo], [Nombre], [Estado], [CreadoEn])
        VALUES (N'OB-GRANO', N'Grano obsequio', 1, @Now);
        DECLARE @TipoCafeId int = SCOPE_IDENTITY();

        INSERT INTO [Ventas].[PreciosVenta]
            ([Nombre], [PresentacionCafeId], [Precio], [Estado], [CreadoEn])
        VALUES (N'Precio histórico', @PresentacionId, 5000, 1, @Now);
        DECLARE @PrecioId int = SCOPE_IDENTITY();

        INSERT INTO [Ventas].[Ventas]
            ([NumeroVenta], [FechaVenta], [Estado], [EstadoEntrega], [Total], [CreadoEn])
        VALUES (9001, @Now, 1, 1, 5000, @Now);
        DECLARE @VentaId int = SCOPE_IDENTITY();

        INSERT INTO [Ventas].[VentaDetalles]
            ([VentaId], [PresentacionCafeId], [TipoCafeId], [PrecioVentaId],
             [CantidadPaquetes], [PrecioUnitario], [Subtotal], [CreadoEn])
        VALUES
            (@VentaId, @PresentacionId, @TipoCafeId, @PrecioId,
             1, 5000, 5000, @Now);
        """;
}
