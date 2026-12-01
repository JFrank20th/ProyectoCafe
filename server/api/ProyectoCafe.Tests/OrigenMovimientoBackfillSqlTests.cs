using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Tests;

/// <summary>
/// Verifica el backfill de OrigenMovimiento y PesoProducidoKg de la migración
/// de regularización sobre una base temporal.
/// </summary>
[Collection("SqlIntegration")]
public sealed class OrigenMovimientoBackfillSqlTests
{
    private const string PreviousMigration =
        "20261201044809_AgregarTrazabilidadConsumoLote";

    [Fact]
    public async Task Migracion_BackfilleaOrigenYOrigenDesconocidoQuedaOtro()
    {
        var baseConnection = Environment.GetEnvironmentVariable(
            "PROYECTOCAFE_INTEGRATION_CONNECTION_STRING")
            ?? "Server=localhost;Database=ProyectoCafe_IntegrationTests;" +
               "Trusted_Connection=True;TrustServerCertificate=True;";

        var databaseName = $"ProyectoCafe_OrigenBackfill_{Guid.NewGuid():N}";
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
                VALUES (N'ORI-250', N'Origen 250 g', 250, 1, SYSUTCDATETIME());

                DECLARE @PresentacionId int = SCOPE_IDENTITY();

                INSERT INTO [Inventario].[TiposCafe]
                    ([Codigo], [Nombre], [Estado], [CreadoEn])
                VALUES (N'ORI-GRANO', N'Origen grano', 1, SYSUTCDATETIME());

                DECLARE @TipoCafeId int = SCOPE_IDENTITY();

                INSERT INTO [Inventario].[LotesCafeTerminado]
                    ([CodigoLote], [FechaProduccion], [Estado], [Observacion],
                     [EsMezcla], [CreadoEn])
                VALUES (N'LOTE-ORIGEN-BACKFILL', '2026-01-01', 1,
                        N'Lote para backfill de origen', 0, SYSUTCDATETIME());

                DECLARE @LoteId int = SCOPE_IDENTITY();

                INSERT INTO [Inventario].[LotesCafeExistencias]
                    ([LoteCafeId], [PresentacionCafeId], [TipoCafeId],
                     [CantidadPaquetes], [PesoUnitarioGramos], [CreadoEn])
                VALUES (@LoteId, @PresentacionId, @TipoCafeId, 10, 250,
                        SYSUTCDATETIME());

                DECLARE @ExistenciaId int = SCOPE_IDENTITY();

                INSERT INTO [Inventario].[MovimientosLoteCafe]
                    ([LoteCafeExistenciaId], [TipoMovimiento], [CantidadPaquetes],
                     [PesoNetoKg], [FechaMovimiento], [Referencia],
                     [Observacion], [CreadoEn])
                VALUES
                    (@ExistenciaId, 1, 10, 2.5, '2026-01-01', NULL,
                     N'Producción inicial', SYSUTCDATETIME()),
                    (@ExistenciaId, 2, 1, 0.25, '2026-01-02', N'VENTA-1',
                     N'Venta', SYSUTCDATETIME()),
                    (@ExistenciaId, 3, 1, 0.25, '2026-01-03', N'CANCELACION-VENTA-1',
                     N'Cancelación', SYSUTCDATETIME()),
                    (@ExistenciaId, 3, 1, 0.25, '2026-01-04', N'ANULACION-VENTA-1',
                     N'Anulación', SYSUTCDATETIME()),
                    (@ExistenciaId, 3, 1, 0.25, '2026-01-05', NULL,
                     N'Ajuste positivo', SYSUTCDATETIME()),
                    (@ExistenciaId, 4, 1, 0.25, '2026-01-06', NULL,
                     N'Ajuste negativo', SYSUTCDATETIME()),
                    (@ExistenciaId, 2, 1, 0.25, '2026-01-07', N'MANUAL-X',
                     N'Movimiento no clasificable', SYSUTCDATETIME());
                """);

            await db.Database.MigrateAsync();

            var movimientos = await db.MovimientosLoteCafe
                .AsNoTracking()
                .OrderBy(x => x.MovimientoLoteCafeId)
                .ToListAsync();

            Assert.Equal(7, movimientos.Count);
            Assert.All(movimientos, x => Assert.True(
                Enum.IsDefined(x.OrigenMovimiento),
                $"Origen inválido: {(int)x.OrigenMovimiento}"));

            Assert.Equal(
                OrigenMovimientoLoteCafe.ProduccionInicial,
                movimientos[0].OrigenMovimiento);
            Assert.Equal(OrigenMovimientoLoteCafe.Venta, movimientos[1].OrigenMovimiento);
            Assert.Equal(
                OrigenMovimientoLoteCafe.CancelacionVenta,
                movimientos[2].OrigenMovimiento);
            Assert.Equal(
                OrigenMovimientoLoteCafe.AnulacionVenta,
                movimientos[3].OrigenMovimiento);
            Assert.Equal(OrigenMovimientoLoteCafe.Ajuste, movimientos[4].OrigenMovimiento);
            Assert.Equal(OrigenMovimientoLoteCafe.Ajuste, movimientos[5].OrigenMovimiento);
            Assert.Equal(OrigenMovimientoLoteCafe.Otro, movimientos[6].OrigenMovimiento);

            var lote = await db.LotesCafeTerminado
                .AsNoTracking()
                .SingleAsync(x => x.CodigoLote == "LOTE-ORIGEN-BACKFILL");
            Assert.Equal(2.5m, lote.PesoProducidoKg);
            Assert.Null(lote.PesoMateriaPrimaKg);
            Assert.Null(lote.TrazabilidadRegularizadaEn);
        }
        finally
        {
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
