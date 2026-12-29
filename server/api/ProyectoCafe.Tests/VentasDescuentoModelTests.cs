using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Tests;

public sealed class VentasDescuentoModelTests
{
    private const string SqlServerConnection =
        "Server=(localdb)\\mssqllocaldb;Database=ProyectoCafeModelTests;" +
        "Trusted_Connection=True;TrustServerCertificate=True";

    [Fact]
    public void Model_MapsDescuentoColumnsDefaultsAndCheckConstraints()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseSqlServer(SqlServerConnection)
            .Options;
        using var db = new ProyectoCafeDbContext(options);
        var model = db.GetService<IDesignTimeModel>().Model;

        var detalle = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(VentaDetalle)));

        var descuentoMonto = detalle.FindProperty(nameof(VentaDetalle.DescuentoMonto))!;
        Assert.Equal("decimal(18,2)", descuentoMonto.GetColumnType());
        Assert.False(descuentoMonto.IsNullable);
        Assert.Equal(0m, descuentoMonto.GetDefaultValue());

        var descuentoPorcentaje = detalle.FindProperty(
            nameof(VentaDetalle.DescuentoPorcentaje))!;
        Assert.Equal("decimal(9,4)", descuentoPorcentaje.GetColumnType());
        Assert.True(descuentoPorcentaje.IsNullable);

        var checks = detalle.GetCheckConstraints().ToArray();
        Assert.Contains(checks, x =>
            x.Name == "CK_Ventas_VentaDetalles_DescuentoMontoNoNegativo" &&
            x.Sql == "[DescuentoMonto] >= 0");
        Assert.Contains(checks, x =>
            x.Name == "CK_Ventas_VentaDetalles_DescuentoMontoMenorSubtotal" &&
            x.Sql == "[DescuentoMonto] = 0 OR [DescuentoMonto] < [Subtotal]");
        Assert.Contains(checks, x =>
            x.Name == "CK_Ventas_VentaDetalles_DescuentoPorcentaje" &&
            x.Sql == "[DescuentoPorcentaje] IS NULL OR ([DescuentoPorcentaje] > 0 AND [DescuentoPorcentaje] < 100)");
        Assert.Contains(checks, x =>
            x.Name == "CK_Ventas_VentaDetalles_DescuentoObsequio" &&
            x.Sql == "[EsObsequio] = 0 OR [DescuentoMonto] = 0");
    }
}

public sealed class VentasDescuentoMigrationSqlTests
{
    private const string PreviousMigration =
        "20261229171637_AgregarAnulacionPagosVenta";

    [Fact]
    public async Task Migration_AplicaDefaultsYChecksSobreDatosHistoricos()
    {
        var baseConnection = Environment.GetEnvironmentVariable(
            "PROYECTOCAFE_INTEGRATION_CONNECTION_STRING")
            ?? "Server=localhost;Database=ProyectoCafe_IntegrationTests;" +
               "Trusted_Connection=True;TrustServerCertificate=True;";
        var databaseName = $"ProyectoCafe_DescuentoVenta_{Guid.NewGuid():N}";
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
                1,
                await ScalarIntAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT COUNT(*)
                    FROM [Ventas].[VentaDetalles] d
                    INNER JOIN [Ventas].[Ventas] v ON v.[VentaId] = d.[VentaId]
                    WHERE v.[NumeroVenta] = 9002
                      AND d.[DescuentoMonto] = 0
                      AND d.[DescuentoPorcentaje] IS NULL;
                    """));
            Assert.Equal(
                4,
                await ScalarIntAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT COUNT(*)
                    FROM sys.check_constraints
                    WHERE name IN (
                        N'CK_Ventas_VentaDetalles_DescuentoMontoNoNegativo',
                        N'CK_Ventas_VentaDetalles_DescuentoMontoMenorSubtotal',
                        N'CK_Ventas_VentaDetalles_DescuentoPorcentaje',
                        N'CK_Ventas_VentaDetalles_DescuentoObsequio');
                    """));

            await ExecuteAsync(
                testConnection.ConnectionString,
                """
                INSERT INTO [Ventas].[VentaDetalles]
                    ([VentaId], [PresentacionCafeId], [TipoCafeId], [PrecioVentaId],
                     [CantidadPaquetes], [PrecioUnitario], [Subtotal], [DescuentoMonto],
                     [DescuentoPorcentaje], [EsObsequio], [CreadoEn])
                VALUES
                    (1, 1, 1, 1, 1, 4000, 4000, 1000, 20, 0, SYSUTCDATETIME());
                """);

            foreach (var invalidSql in InvalidInserts)
            {
                await Assert.ThrowsAsync<SqlException>(() => ExecuteAsync(
                    testConnection.ConnectionString,
                    invalidSql));
            }

            await db.GetService<IMigrator>().MigrateAsync(PreviousMigration);

            Assert.Equal(
                0,
                await ScalarIntAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT COUNT(*)
                    FROM sys.columns
                    WHERE object_id = OBJECT_ID(N'[Ventas].[VentaDetalles]')
                      AND name IN (N'DescuentoMonto', N'DescuentoPorcentaje');
                    """));
            Assert.Equal(
                0,
                await ScalarIntAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT COUNT(*)
                    FROM sys.check_constraints
                    WHERE name IN (
                        N'CK_Ventas_VentaDetalles_DescuentoMontoNoNegativo',
                        N'CK_Ventas_VentaDetalles_DescuentoMontoMenorSubtotal',
                        N'CK_Ventas_VentaDetalles_DescuentoPorcentaje',
                        N'CK_Ventas_VentaDetalles_DescuentoObsequio');
                    """));
            Assert.Equal(
                1,
                await ScalarIntAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT COUNT(*)
                    FROM [Ventas].[VentaDetalles] d
                    INNER JOIN [Ventas].[Ventas] v ON v.[VentaId] = d.[VentaId]
                    WHERE v.[NumeroVenta] = 9002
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

    private static readonly string[] InvalidInserts =
    [
        """
        INSERT INTO [Ventas].[VentaDetalles]
            ([VentaId], [PresentacionCafeId], [TipoCafeId], [PrecioVentaId],
             [CantidadPaquetes], [PrecioUnitario], [Subtotal], [DescuentoMonto],
             [DescuentoPorcentaje], [EsObsequio], [CreadoEn])
        VALUES
            (1, 1, 1, 1, 1, 5000, 5000, -1, NULL, 0, SYSUTCDATETIME());
        """,
        """
        INSERT INTO [Ventas].[VentaDetalles]
            ([VentaId], [PresentacionCafeId], [TipoCafeId], [PrecioVentaId],
             [CantidadPaquetes], [PrecioUnitario], [Subtotal], [DescuentoMonto],
             [DescuentoPorcentaje], [EsObsequio], [CreadoEn])
        VALUES
            (1, 1, 1, 1, 1, 5000, 5000, 5000, NULL, 0, SYSUTCDATETIME());
        """,
        """
        INSERT INTO [Ventas].[VentaDetalles]
            ([VentaId], [PresentacionCafeId], [TipoCafeId], [PrecioVentaId],
             [CantidadPaquetes], [PrecioUnitario], [Subtotal], [DescuentoMonto],
             [DescuentoPorcentaje], [EsObsequio], [CreadoEn])
        VALUES
            (1, 1, 1, 1, 1, 5000, 5000, 6000, NULL, 0, SYSUTCDATETIME());
        """,
        """
        INSERT INTO [Ventas].[VentaDetalles]
            ([VentaId], [PresentacionCafeId], [TipoCafeId], [PrecioVentaId],
             [CantidadPaquetes], [PrecioUnitario], [Subtotal], [DescuentoMonto],
             [DescuentoPorcentaje], [EsObsequio], [CreadoEn])
        VALUES
            (1, 1, 1, 1, 1, 5000, 5000, 1000, 0, 0, SYSUTCDATETIME());
        """,
        """
        INSERT INTO [Ventas].[VentaDetalles]
            ([VentaId], [PresentacionCafeId], [TipoCafeId], [PrecioVentaId],
             [CantidadPaquetes], [PrecioUnitario], [Subtotal], [DescuentoMonto],
             [DescuentoPorcentaje], [EsObsequio], [CreadoEn])
        VALUES
            (1, 1, 1, 1, 1, 5000, 5000, 1000, 100, 0, SYSUTCDATETIME());
        """,
        """
        INSERT INTO [Ventas].[VentaDetalles]
            ([VentaId], [PresentacionCafeId], [TipoCafeId], [PrecioVentaId],
             [CantidadPaquetes], [PrecioUnitario], [Subtotal], [DescuentoMonto],
             [DescuentoPorcentaje], [EsObsequio], [MotivoObsequio], [CreadoEn])
        VALUES
            (1, 1, 1, 1, 1, 0, 0, 1, NULL, 1, N'Obsequio inválido', SYSUTCDATETIME());
        """,
    ];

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
        VALUES (N'DES-250', N'Descuento 250 g', 250, 1, @Now);
        DECLARE @PresentacionId int = SCOPE_IDENTITY();

        INSERT INTO [Inventario].[TiposCafe]
            ([Codigo], [Nombre], [Estado], [CreadoEn])
        VALUES (N'DES-GRANO', N'Grano descuento', 1, @Now);
        DECLARE @TipoCafeId int = SCOPE_IDENTITY();

        INSERT INTO [Ventas].[PreciosVenta]
            ([Nombre], [PresentacionCafeId], [Precio], [Estado], [CreadoEn])
        VALUES (N'Precio histórico descuento', @PresentacionId, 5000, 1, @Now);
        DECLARE @PrecioId int = SCOPE_IDENTITY();

        INSERT INTO [Ventas].[Ventas]
            ([NumeroVenta], [FechaVenta], [Estado], [EstadoEntrega], [Total], [CreadoEn])
        VALUES (9002, @Now, 1, 1, 5000, @Now);
        DECLARE @VentaId int = SCOPE_IDENTITY();

        INSERT INTO [Ventas].[VentaDetalles]
            ([VentaId], [PresentacionCafeId], [TipoCafeId], [PrecioVentaId],
             [CantidadPaquetes], [PrecioUnitario], [Subtotal], [CreadoEn])
        VALUES
            (@VentaId, @PresentacionId, @TipoCafeId, @PrecioId,
             1, 5000, 5000, @Now);
        """;
}
