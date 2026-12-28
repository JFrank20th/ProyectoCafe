using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Tests;

/// <summary>
/// Verifica sobre SQL Server la migración de fechas de negocio a date, el
/// cambio de defaults a UTC, la normalización de movimientos históricos a
/// 05:00 UTC y que la condición de normalización sea idempotente.
/// </summary>
[Collection("SqlMigration")]
public sealed class SepararInstantesUtcYFechasNegocioMigracionSqlTests
{
    private const string PreviousMigration = "20261226120000_CorregirLotesCafeAgotados";
    private const string NewMigration = "20261228004635_SepararInstantesUtcYFechasNegocio";

    [Fact]
    public async Task Migracion_ConvierteFechasDefaultsYNormalizaMovimientosDeFormaIdempotente()
    {
        var baseConnection = Environment.GetEnvironmentVariable(
            "PROYECTOCAFE_INTEGRATION_CONNECTION_STRING")
            ?? "Server=localhost;Database=ProyectoCafe_IntegrationTests;" +
               "Trusted_Connection=True;TrustServerCertificate=True;";

        var databaseName = $"ProyectoCafe_FechasUtc_{Guid.NewGuid():N}";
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
            await db.Database.ExecuteSqlRawAsync(SeedSql);

            await db.Database.MigrateAsync();

            Assert.Contains(
                NewMigration,
                (await db.Database.GetAppliedMigrationsAsync()).ToArray());

            Assert.Equal(
                "date",
                await ScalarStringAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT DATA_TYPE
                    FROM INFORMATION_SCHEMA.COLUMNS
                    WHERE TABLE_SCHEMA = N'Ventas'
                      AND TABLE_NAME = N'PagosVenta'
                      AND COLUMN_NAME = N'FechaPago';
                    """));
            Assert.Equal(
                "date",
                await ScalarStringAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT DATA_TYPE
                    FROM INFORMATION_SCHEMA.COLUMNS
                    WHERE TABLE_SCHEMA = N'Inventario'
                      AND TABLE_NAME = N'LotesCafeTerminado'
                      AND COLUMN_NAME = N'FechaProduccion';
                    """));

            Assert.Equal(
                "2026-11-16",
                await ScalarStringAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT CONVERT(char(10), [FechaPago], 23)
                    FROM [Ventas].[PagosVenta]
                    WHERE [Monto] = 100;
                    """));
            Assert.Equal(
                "2026-11-15|2026-11-16|2027-02-15",
                await ScalarStringAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT CONCAT(
                        CONVERT(char(10), [FechaProduccion], 23), '|',
                        CONVERT(char(10), [FechaEnvasado], 23), '|',
                        CONVERT(char(10), [FechaVencimiento], 23))
                    FROM [Inventario].[LotesCafeTerminado]
                    WHERE [CodigoLote] = N'LOTE-FECHAS';
                    """));

            Assert.Equal(
                0,
                await ScalarIntAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT COUNT(*)
                    FROM sys.default_constraints
                    WHERE LOWER([definition]) LIKE N'%sysdatetime()%';
                    """));
            Assert.True(await ScalarIntAsync(
                testConnection.ConnectionString,
                """
                SELECT COUNT(*)
                FROM sys.default_constraints
                WHERE LOWER([definition]) LIKE N'%sysutcdatetime()%';
                """) > 0);
            Assert.Contains(
                "sysutcdatetime()",
                await ScalarStringAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT LOWER([definition])
                    FROM sys.default_constraints dc
                    INNER JOIN sys.columns c
                        ON c.[object_id] = dc.[parent_object_id]
                       AND c.[column_id] = dc.[parent_column_id]
                    WHERE dc.[parent_object_id] = OBJECT_ID(N'[Inventario].[LotesCafeTerminado]')
                      AND c.[name] = N'CreadoEn';
                    """));
            Assert.Contains(
                "sysutcdatetime()",
                await ScalarStringAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT LOWER([definition])
                    FROM sys.default_constraints dc
                    INNER JOIN sys.columns c
                        ON c.[object_id] = dc.[parent_object_id]
                       AND c.[column_id] = dc.[parent_column_id]
                    WHERE dc.[parent_object_id] = OBJECT_ID(N'[Compras].[MovimientosInventarioCompraCafe]')
                      AND c.[name] = N'FechaMovimiento';
                    """));

            var movimientosCompra = await ReadMovementTimesAsync(
                testConnection.ConnectionString,
                """
                SELECT [FechaMovimiento]
                FROM [Compras].[MovimientosInventarioCompraCafe]
                ORDER BY [PesoKg];
                """);
            Assert.Equal(
                [
                    new DateTime(2026, 11, 15, 5, 0, 0),
                    new DateTime(2026, 11, 15, 5, 0, 0),
                    new DateTime(2026, 11, 15, 10, 30, 0),
                ],
                movimientosCompra);

            var movimientosLote = await ReadMovementTimesAsync(
                testConnection.ConnectionString,
                """
                SELECT [FechaMovimiento]
                FROM [Inventario].[MovimientosLoteCafe]
                ORDER BY [PesoNetoKg];
                """);
            Assert.Equal(
                [
                    new DateTime(2026, 11, 15, 5, 0, 0),
                    new DateTime(2026, 11, 15, 5, 0, 0),
                    new DateTime(2026, 11, 15, 10, 30, 0),
                ],
                movimientosLote);

            // Repetir la condición de normalización no debe volver a mover las
            // filas que ya quedaron en 05:00 UTC.
            await ExecuteAsync(
                testConnection.ConnectionString,
                NormalizeSql);
            Assert.Equal(
                movimientosCompra,
                await ReadMovementTimesAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT [FechaMovimiento]
                    FROM [Compras].[MovimientosInventarioCompraCafe]
                    ORDER BY [PesoKg];
                    """));
            Assert.Equal(
                movimientosLote,
                await ReadMovementTimesAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT [FechaMovimiento]
                    FROM [Inventario].[MovimientosLoteCafe]
                    ORDER BY [PesoNetoKg];
                    """));

            // Reaplicar migraciones no duplica el historial ni repite cambios.
            await db.Database.MigrateAsync();
            Assert.Equal(
                1,
                await ScalarIntAsync(
                    testConnection.ConnectionString,
                    $"""
                    SELECT COUNT(*)
                    FROM [__EFMigrationsHistory]
                    WHERE [MigrationId] = N'{NewMigration}';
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

    private static async Task<DateTime[]> ReadMovementTimesAsync(
        string connectionString,
        string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        var result = new List<DateTime>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            result.Add(reader.GetDateTime(0));
        }

        return result.ToArray();
    }

    private static async Task<int> ScalarIntAsync(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    private static async Task<string> ScalarStringAsync(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToString(await command.ExecuteScalarAsync()) ?? string.Empty;
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private const string NormalizeSql =
        """
        UPDATE [Compras].[MovimientosInventarioCompraCafe]
        SET [FechaMovimiento] = DATEADD(hour, 5, [FechaMovimiento])
        WHERE [FechaMovimiento] = CAST(CAST([FechaMovimiento] AS date) AS datetime2(7));

        UPDATE [Inventario].[MovimientosLoteCafe]
        SET [FechaMovimiento] = DATEADD(hour, 5, [FechaMovimiento])
        WHERE [FechaMovimiento] = CAST(CAST([FechaMovimiento] AS date) AS datetime2(7));
        """;

    private const string SeedSql =
        """
        INSERT INTO [Compras].[Caficultores]
            ([TipoIdentificacion], [NumeroIdentificacion], [Nombre], [Estado], [CreadoEn])
        VALUES (N'CC', N'CC-UTC-1', N'Caficultor UTC', 1, SYSUTCDATETIME());
        DECLARE @CaficultorId int = SCOPE_IDENTITY();

        INSERT INTO [Compras].[TiposCompraCafe]
            ([Codigo], [Nombre], [RequiereSecado], [PorcentajePrecioCarga], [Estado], [CreadoEn])
        VALUES (N'LAV-UTC', N'Lavado UTC', 0, 100, 1, SYSUTCDATETIME());
        DECLARE @TipoCompraId int = SCOPE_IDENTITY();

        INSERT INTO [Compras].[ComprasCafe]
            ([NumeroCompra], [FechaCompra], [CaficultorId], [TipoCompraCafeId],
             [PesoInicialKg], [CaficultorNombreAplicado],
             [CaficultorIdentificacionAplicada], [TipoCompraCodigoAplicado],
             [TipoCompraNombreAplicado], [RequiereSecadoAplicado],
             [PrecioCargaAplicado], [PesoCargaKgAplicado],
             [PorcentajePrecioCargaAplicado], [ValorBase], [ValorIncentivos],
             [TotalPagar], [CreadoEn])
        VALUES
            (9001, '2026-11-15', @CaficultorId, @TipoCompraId,
             100, N'Caficultor UTC', N'CC-UTC-1', N'LAV-UTC',
             N'Lavado UTC', 0, 1000, 100, 100, 1000, 0, 1000,
             SYSUTCDATETIME());
        DECLARE @CompraId int = SCOPE_IDENTITY();

        INSERT INTO [Compras].[MovimientosInventarioCompraCafe]
            ([CompraCafeId], [TipoMovimiento], [PesoKg], [FechaMovimiento], [CreadoEn])
        VALUES
            (@CompraId, 1, 10, '2026-11-15T00:00:00', SYSUTCDATETIME()),
            (@CompraId, 1, 20, '2026-11-15T05:00:00', SYSUTCDATETIME()),
            (@CompraId, 1, 30, '2026-11-15T10:30:00', SYSUTCDATETIME());

        INSERT INTO [Inventario].[PresentacionesCafe]
            ([Codigo], [Nombre], [PesoUnitarioGramos], [Estado], [CreadoEn])
        VALUES (N'UTC-250', N'UTC 250 g', 250, 1, SYSUTCDATETIME());
        DECLARE @PresentacionId int = SCOPE_IDENTITY();

        INSERT INTO [Inventario].[TiposCafe]
            ([Codigo], [Nombre], [Estado], [CreadoEn])
        VALUES (N'UTC-GRANO', N'UTC grano', 1, SYSUTCDATETIME());
        DECLARE @TipoCafeId int = SCOPE_IDENTITY();

        INSERT INTO [Inventario].[LotesCafeTerminado]
            ([CodigoLote], [FechaProduccion], [FechaEnvasado], [FechaVencimiento],
             [Estado], [EsMezcla], [CreadoEn])
        VALUES
            (N'LOTE-FECHAS', '2026-11-15T00:00:00', '2026-11-16T23:00:00',
             '2027-02-15T00:00:00', 1, 0, SYSUTCDATETIME());
        DECLARE @LoteId int = SCOPE_IDENTITY();

        INSERT INTO [Inventario].[LotesCafeExistencias]
            ([LoteCafeId], [PresentacionCafeId], [TipoCafeId],
             [CantidadPaquetes], [PesoUnitarioGramos], [CreadoEn])
        VALUES (@LoteId, @PresentacionId, @TipoCafeId, 3, 250, SYSUTCDATETIME());
        DECLARE @ExistenciaId int = SCOPE_IDENTITY();

        INSERT INTO [Inventario].[MovimientosLoteCafe]
            ([LoteCafeExistenciaId], [TipoMovimiento], [CantidadPaquetes],
             [PesoNetoKg], [FechaMovimiento], [CreadoEn])
        VALUES
            (@ExistenciaId, 1, 1, 0.250, '2026-11-15T00:00:00', SYSUTCDATETIME()),
            (@ExistenciaId, 1, 1, 0.500, '2026-11-15T05:00:00', SYSUTCDATETIME()),
            (@ExistenciaId, 1, 1, 0.750, '2026-11-15T10:30:00', SYSUTCDATETIME());

        INSERT INTO [Ventas].[Ventas]
            ([NumeroVenta], [FechaVenta], [Estado], [EstadoEntrega], [Total], [CreadoEn])
        VALUES (9001, '2026-11-16T10:00:00', 1, 1, 100, SYSUTCDATETIME());
        DECLARE @VentaId int = SCOPE_IDENTITY();

        INSERT INTO [Ventas].[PagosVenta]
            ([VentaId], [Monto], [FechaPago], [MetodoPago], [CreadoEn])
        VALUES (@VentaId, 100, '2026-11-16T23:45:00', N'Efectivo', SYSUTCDATETIME());
        """;
}
