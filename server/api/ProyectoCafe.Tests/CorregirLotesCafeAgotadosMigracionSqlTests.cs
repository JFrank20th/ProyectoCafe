using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Tests;

/// <summary>
/// Verifica la migración de datos que pasa a Agotado los lotes Activo cuya
/// suma de existencias es cero, sin tocar otros estados ni lotes con stock.
/// </summary>
[Collection("SqlMigration")]
public sealed class CorregirLotesCafeAgotadosMigracionSqlTests
{
    private const string PreviousMigration = "20261226013634_AgregarObsequioVentaDetalle";
    private const string NewMigration = "20261226120000_CorregirLotesCafeAgotados";

    [Fact]
    public async Task Migracion_CorrigeActivosConCeroExistenciasSinTocarOtrosEstados()
    {
        var baseConnection = Environment.GetEnvironmentVariable(
            "PROYECTOCAFE_INTEGRATION_CONNECTION_STRING")
            ?? "Server=localhost;Database=ProyectoCafe_IntegrationTests;" +
               "Trusted_Connection=True;TrustServerCertificate=True;";

        var databaseName = $"ProyectoCafe_LoteAgotado_{Guid.NewGuid():N}";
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

            await db.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO [Inventario].[PresentacionesCafe]
                    ([Codigo], [Nombre], [PesoUnitarioGramos], [Estado], [CreadoEn])
                VALUES
                    (N'CA-250', N'Café 250 g', 250, 1, SYSUTCDATETIME()),
                    (N'CA-454', N'Café 454 g', 454, 1, SYSUTCDATETIME());

                DECLARE @P250 int = (SELECT [PresentacionCafeId] FROM [Inventario].[PresentacionesCafe] WHERE [Codigo] = N'CA-250');
                DECLARE @P454 int = (SELECT [PresentacionCafeId] FROM [Inventario].[PresentacionesCafe] WHERE [Codigo] = N'CA-454');

                INSERT INTO [Inventario].[TiposCafe]
                    ([Codigo], [Nombre], [Estado], [CreadoEn])
                VALUES (N'CA-GRANO', N'Grano de prueba', 1, SYSUTCDATETIME());

                DECLARE @Tipo int = (SELECT [TipoCafeId] FROM [Inventario].[TiposCafe] WHERE [Codigo] = N'CA-GRANO');

                INSERT INTO [Inventario].[LotesCafeTerminado]
                    ([CodigoLote], [FechaProduccion], [Estado], [Observacion], [EsMezcla], [CreadoEn])
                VALUES
                    (N'CA-ACTIVO-CERO', '2026-01-01', 1, N'Activo con existencia en cero', 0, SYSUTCDATETIME()),
                    (N'CA-ACTIVO-SIN-EXISTENCIAS', '2026-01-01', 1, N'Activo sin filas de existencia', 0, SYSUTCDATETIME()),
                    (N'CA-ACTIVO-SUMA-CERO-MULTI', '2026-01-01', 1, N'Activo con varias existencias en cero', 0, SYSUTCDATETIME()),
                    (N'CA-ACTIVO-CON-STOCK', '2026-01-01', 1, N'Activo con stock', 0, SYSUTCDATETIME()),
                    (N'CA-ACTIVO-MIXTO', '2026-01-01', 1, N'Activo con una fila en cero y otra con stock', 0, SYSUTCDATETIME()),
                    (N'CA-AGOTADO-CERO', '2026-01-01', 2, N'Agotado previo con cero', 0, SYSUTCDATETIME()),
                    (N'CA-AGOTADO-CON-STOCK', '2026-01-01', 2, N'Agotado previo con stock', 0, SYSUTCDATETIME()),
                    (N'CA-BLOQUEADO-CERO', '2026-01-01', 3, N'Bloqueado con cero', 0, SYSUTCDATETIME()),
                    (N'CA-ELIMINADO-CERO', '2026-01-01', 4, N'Eliminado con cero', 0, SYSUTCDATETIME());

                DECLARE @LoteActivoCero int = (SELECT [LoteCafeId] FROM [Inventario].[LotesCafeTerminado] WHERE [CodigoLote] = N'CA-ACTIVO-CERO');
                DECLARE @LoteActivoMulti int = (SELECT [LoteCafeId] FROM [Inventario].[LotesCafeTerminado] WHERE [CodigoLote] = N'CA-ACTIVO-SUMA-CERO-MULTI');
                DECLARE @LoteActivoStock int = (SELECT [LoteCafeId] FROM [Inventario].[LotesCafeTerminado] WHERE [CodigoLote] = N'CA-ACTIVO-CON-STOCK');
                DECLARE @LoteActivoMixto int = (SELECT [LoteCafeId] FROM [Inventario].[LotesCafeTerminado] WHERE [CodigoLote] = N'CA-ACTIVO-MIXTO');
                DECLARE @LoteAgotadoCero int = (SELECT [LoteCafeId] FROM [Inventario].[LotesCafeTerminado] WHERE [CodigoLote] = N'CA-AGOTADO-CERO');
                DECLARE @LoteAgotadoStock int = (SELECT [LoteCafeId] FROM [Inventario].[LotesCafeTerminado] WHERE [CodigoLote] = N'CA-AGOTADO-CON-STOCK');
                DECLARE @LoteBloqueado int = (SELECT [LoteCafeId] FROM [Inventario].[LotesCafeTerminado] WHERE [CodigoLote] = N'CA-BLOQUEADO-CERO');
                DECLARE @LoteEliminado int = (SELECT [LoteCafeId] FROM [Inventario].[LotesCafeTerminado] WHERE [CodigoLote] = N'CA-ELIMINADO-CERO');

                INSERT INTO [Inventario].[LotesCafeExistencias]
                    ([LoteCafeId], [PresentacionCafeId], [TipoCafeId], [CantidadPaquetes], [PesoUnitarioGramos], [CreadoEn])
                VALUES
                    (@LoteActivoCero, @P250, @Tipo, 0, 250, SYSUTCDATETIME()),
                    (@LoteActivoMulti, @P250, @Tipo, 0, 250, SYSUTCDATETIME()),
                    (@LoteActivoMulti, @P454, @Tipo, 0, 454, SYSUTCDATETIME()),
                    (@LoteActivoStock, @P250, @Tipo, 3, 250, SYSUTCDATETIME()),
                    (@LoteActivoMixto, @P250, @Tipo, 0, 250, SYSUTCDATETIME()),
                    (@LoteActivoMixto, @P454, @Tipo, 2, 454, SYSUTCDATETIME()),
                    (@LoteAgotadoCero, @P250, @Tipo, 0, 250, SYSUTCDATETIME()),
                    (@LoteAgotadoStock, @P250, @Tipo, 5, 250, SYSUTCDATETIME()),
                    (@LoteBloqueado, @P250, @Tipo, 0, 250, SYSUTCDATETIME()),
                    (@LoteEliminado, @P250, @Tipo, 0, 250, SYSUTCDATETIME());
                """);

            await db.Database.MigrateAsync();

            Assert.Contains(
                NewMigration,
                (await db.Database.GetAppliedMigrationsAsync()).ToArray());

            var estados = await db.LotesCafeTerminado
                .AsNoTracking()
                .ToDictionaryAsync(l => l.CodigoLote, l => l.Estado);

            Assert.Equal(EstadoLoteCafe.Agotado, estados["CA-ACTIVO-CERO"]);
            Assert.Equal(EstadoLoteCafe.Agotado, estados["CA-ACTIVO-SIN-EXISTENCIAS"]);
            Assert.Equal(EstadoLoteCafe.Agotado, estados["CA-ACTIVO-SUMA-CERO-MULTI"]);
            Assert.Equal(EstadoLoteCafe.Activo, estados["CA-ACTIVO-CON-STOCK"]);
            Assert.Equal(EstadoLoteCafe.Activo, estados["CA-ACTIVO-MIXTO"]);
            Assert.Equal(EstadoLoteCafe.Agotado, estados["CA-AGOTADO-CERO"]);
            Assert.Equal(EstadoLoteCafe.Agotado, estados["CA-AGOTADO-CON-STOCK"]);
            Assert.Equal(EstadoLoteCafe.Bloqueado, estados["CA-BLOQUEADO-CERO"]);
            Assert.Equal(EstadoLoteCafe.Eliminado, estados["CA-ELIMINADO-CERO"]);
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

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }
}
