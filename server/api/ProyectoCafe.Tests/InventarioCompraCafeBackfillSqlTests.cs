using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Tests;

/// <summary>
/// Prueba la migración de backfill sobre una base temporal: aplica el esquema
/// anterior, inserta compras y secados históricos, aplica la migración nueva y
/// concilia saldos y movimientos.
/// </summary>
[Collection("SqlIntegration")]
public sealed class InventarioCompraCafeBackfillSqlTests
{
    private const string PreviousMigration =
        "20261201032002_UnificarCatalogoProcesosYVariedades";

    private const string PreSecadoUnicoMigration =
        "20261201163358_IncentivoUnicoManualCompra";

    private const string LatestBeforeRemovingEstadoMigration =
        "20261225163021_UnificarPermisoConsultaCompras";

    [Fact]
    public async Task Migracion_BackfilleaInventarioSinInventarDatos()
    {
        var baseConnection = Environment.GetEnvironmentVariable(
            "PROYECTOCAFE_INTEGRATION_CONNECTION_STRING")
            ?? "Server=localhost;Database=ProyectoCafe_IntegrationTests;" +
               "Trusted_Connection=True;TrustServerCertificate=True;";

        var databaseName = $"ProyectoCafe_Backfill_{Guid.NewGuid():N}";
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
                INSERT INTO [Compras].[Caficultores]
                    ([TipoIdentificacion], [NumeroIdentificacion], [Nombre], [Estado], [CreadoEn])
                VALUES (N'CC', N'BF-001', N'Backfill Test', 1, SYSUTCDATETIME());

                DECLARE @CaficultorId int = SCOPE_IDENTITY();

                INSERT INTO [Compras].[TiposCompraCafe]
                    ([Codigo], [Nombre], [RequiereSecado], [PorcentajePrecioCarga],
                     [ValorAdicionalPorKg], [Estado], [CreadoEn])
                VALUES (N'BFS', N'Backfill seco', 0, 100, 0, 1, SYSUTCDATETIME());

                DECLARE @TipoSecoId int = SCOPE_IDENTITY();

                INSERT INTO [Compras].[TiposCompraCafe]
                    ([Codigo], [Nombre], [RequiereSecado], [PorcentajePrecioCarga],
                     [ValorAdicionalPorKg], [Estado], [CreadoEn])
                VALUES (N'BFL', N'Backfill lavado', 1, 100, 0, 1, SYSUTCDATETIME());

                DECLARE @TipoLavadoId int = SCOPE_IDENTITY();

                INSERT INTO [Compras].[ComprasCafe]
                    ([NumeroCompra], [FechaCompra], [CaficultorId], [TipoCompraCafeId],
                     [PesoInicialKg], [CaficultorNombreAplicado],
                     [CaficultorIdentificacionAplicada], [TipoCompraCodigoAplicado],
                     [TipoCompraNombreAplicado], [RequiereSecadoAplicado],
                     [PrecioCargaAplicado], [PesoCargaKgAplicado],
                     [PorcentajePrecioCargaAplicado], [ValorAdicionalPorKgAplicado],
                     [ValorBase], [ValorIncentivos], [TotalPagar], [Estado], [CreadoEn])
                VALUES
                    (9001, '2026-01-01', @CaficultorId, @TipoSecoId, 25,
                     N'Backfill Test', N'BF-001', N'BFS', N'Backfill seco', 0,
                     1000, 125, 100, 0, 200, 0, 200, 1, SYSUTCDATETIME());

                DECLARE @CompraSecoId int = SCOPE_IDENTITY();

                INSERT INTO [Compras].[ComprasCafe]
                    ([NumeroCompra], [FechaCompra], [CaficultorId], [TipoCompraCafeId],
                     [PesoInicialKg], [CaficultorNombreAplicado],
                     [CaficultorIdentificacionAplicada], [TipoCompraCodigoAplicado],
                     [TipoCompraNombreAplicado], [RequiereSecadoAplicado],
                     [PrecioCargaAplicado], [PesoCargaKgAplicado],
                     [PorcentajePrecioCargaAplicado], [ValorAdicionalPorKgAplicado],
                     [ValorBase], [ValorIncentivos], [TotalPagar], [Estado], [CreadoEn])
                VALUES
                    (9002, '2026-01-02', @CaficultorId, @TipoLavadoId, 120,
                     N'Backfill Test', N'BF-001', N'BFL', N'Backfill lavado', 1,
                     1000, 125, 100, 0, 960, 0, 960, 2, SYSUTCDATETIME());

                DECLARE @CompraLavadoId int = SCOPE_IDENTITY();

                INSERT INTO [Compras].[SecadosCompraCafe]
                    ([CompraCafeId], [FechaRecoleccion], [PesoFinalKg],
                     [FechaPesajeFinal], [ReduccionKg], [ReduccionPorcentaje], [CreadoEn])
                VALUES
                    (@CompraLavadoId, '2026-01-05', 70, '2026-01-10', 50, 41.6667,
                     SYSUTCDATETIME());

                INSERT INTO [Compras].[ComprasCafe]
                    ([NumeroCompra], [FechaCompra], [CaficultorId], [TipoCompraCafeId],
                     [PesoInicialKg], [CaficultorNombreAplicado],
                     [CaficultorIdentificacionAplicada], [TipoCompraCodigoAplicado],
                     [TipoCompraNombreAplicado], [RequiereSecadoAplicado],
                     [PrecioCargaAplicado], [PesoCargaKgAplicado],
                     [PorcentajePrecioCargaAplicado], [ValorAdicionalPorKgAplicado],
                     [ValorBase], [ValorIncentivos], [TotalPagar], [Estado], [CreadoEn])
                VALUES
                    (9003, '2026-01-03', @CaficultorId, @TipoLavadoId, 50,
                     N'Backfill Test', N'BF-001', N'BFL', N'Backfill lavado', 1,
                     1000, 125, 100, 0, 400, 0, 400, 1, SYSUTCDATETIME());

                INSERT INTO [Compras].[ComprasCafe]
                    ([NumeroCompra], [FechaCompra], [CaficultorId], [TipoCompraCafeId],
                     [PesoInicialKg], [CaficultorNombreAplicado],
                     [CaficultorIdentificacionAplicada], [TipoCompraCodigoAplicado],
                     [TipoCompraNombreAplicado], [RequiereSecadoAplicado],
                     [PrecioCargaAplicado], [PesoCargaKgAplicado],
                     [PorcentajePrecioCargaAplicado], [ValorAdicionalPorKgAplicado],
                     [ValorBase], [ValorIncentivos], [TotalPagar], [Estado], [CreadoEn])
                VALUES
                    (9004, '2026-01-04', @CaficultorId, @TipoLavadoId, 40,
                     N'Backfill Test', N'BF-001', N'BFL', N'Backfill lavado', 1,
                     1000, 125, 100, 0, 320, 0, 320, 2, SYSUTCDATETIME());
                """);

            await db.Database.MigrateAsync(PreSecadoUnicoMigration);

            // El esquema previo permitía varias etapas por compra. Se agrega una
            // segunda etapa para verificar la consolidación de la migración final.
            await db.Database.ExecuteSqlRawAsync(
                """
                DECLARE @CompraLavadoId int =
                    (SELECT [CompraCafeId] FROM [Compras].[ComprasCafe]
                     WHERE [NumeroCompra] = 9002);

                INSERT INTO [Compras].[SecadosCompraCafe]
                    ([CompraCafeId], [FechaRecoleccion], [PesoEntradaKg], [PesoFinalKg],
                     [FechaPesajeFinal], [ReduccionKg], [ReduccionPorcentaje], [CreadoEn])
                VALUES
                    (@CompraLavadoId, '2026-01-06', 120, 20, '2026-01-12', 100, 83.3333,
                     SYSUTCDATETIME());

                DECLARE @SecadoEtapa2Id int = SCOPE_IDENTITY();

                INSERT INTO [Compras].[MovimientosInventarioCompraCafe]
                    ([CompraCafeId], [TipoMovimiento], [PesoKg], [FechaMovimiento],
                     [SecadoCompraCafeId], [Referencia], [CreadoEn])
                VALUES
                    (@CompraLavadoId, 2, 20, '2026-01-12', @SecadoEtapa2Id,
                     N'SECADO-9002', SYSUTCDATETIME());

                UPDATE [Compras].[InventarioCompraCafe]
                SET [PesoDisponibleKg] = 90
                WHERE [CompraCafeId] = @CompraLavadoId;
                """);

            await db.Database.MigrateAsync(LatestBeforeRemovingEstadoMigration);

            var inventarios = await db.InventariosCompraCafe
                .AsNoTracking()
                .Include(x => x.CompraCafe)
                    .ThenInclude(x => x!.Secados)
                .OrderBy(x => x.CompraCafe!.NumeroCompra)
                .ToListAsync();

            // La prueba se detiene antes de retirar ComprasCafe.Estado, por lo que
            // el esquema aún no tiene las columnas agregadas por migraciones
            // posteriores. Se leen solo las columnas existentes en ese punto.
            await db.Database.OpenConnectionAsync();
            List<MovimientoBackfillRow> movimientos;
            try
            {
                using var command = db.Database.GetDbConnection().CreateCommand();
                command.CommandText =
                    """
                    SELECT [MovimientoInventarioCompraCafeId], [CompraCafeId],
                           [TipoMovimiento], [PesoKg], [SecadoCompraCafeId]
                    FROM [Compras].[MovimientosInventarioCompraCafe]
                    ORDER BY [MovimientoInventarioCompraCafeId];
                    """;
                await using var reader = await command.ExecuteReaderAsync();
                movimientos = [];
                while (await reader.ReadAsync())
                {
                    movimientos.Add(new MovimientoBackfillRow
                    {
                        MovimientoInventarioCompraCafeId = reader.GetInt32(0),
                        CompraCafeId = reader.GetInt32(1),
                        TipoMovimiento = (TipoMovimientoInventarioCompraCafe)reader.GetInt32(2),
                        PesoKg = reader.GetDecimal(3),
                        SecadoCompraCafeId = reader.IsDBNull(4)
                            ? null
                            : reader.GetInt32(4),
                    });
                }
            }
            finally
            {
                await db.Database.CloseConnectionAsync();
            }

            Assert.Equal(4, inventarios.Count);
            Assert.All(inventarios, x => Assert.Equal(0m, x.PesoConsumidoKg));

            var seco = inventarios.Single(x => x.CompraCafe!.NumeroCompra == 9001);
            Assert.Equal(25m, seco.PesoDisponibleKg);
            Assert.Equal(
                TipoMovimientoInventarioCompraCafe.EntradaCompra,
                movimientos.Single(m => m.CompraCafeId == seco.CompraCafeId)
                    .TipoMovimiento);

            var conSecado = inventarios.Single(x => x.CompraCafe!.NumeroCompra == 9002);
            var secado = Assert.Single(conSecado.CompraCafe!.Secados);
            Assert.Equal(90m, secado.PesoFinalKg);
            Assert.True(secado.Completo);
            Assert.Equal(30m, secado.ReduccionKg);
            Assert.Equal(25m, secado.ReduccionPorcentaje);
            Assert.Equal(90m, conSecado.PesoDisponibleKg);
            var entradasSecado = movimientos
                .Where(m => m.CompraCafeId == conSecado.CompraCafeId)
                .ToArray();
            var entradaSecado = Assert.Single(entradasSecado);
            Assert.Equal(
                TipoMovimientoInventarioCompraCafe.EntradaSecado,
                entradaSecado.TipoMovimiento);
            Assert.Equal(90m, entradaSecado.PesoKg);
            Assert.Equal(secado.SecadoCompraCafeId, entradaSecado.SecadoCompraCafeId);

            var pendiente = inventarios.Single(x => x.CompraCafe!.NumeroCompra == 9003);
            Assert.Equal(0m, pendiente.PesoDisponibleKg);
            Assert.DoesNotContain(movimientos, m => m.CompraCafeId == pendiente.CompraCafeId);

            // Estado inconsistente: requiere secado, se declaró completada pero
            // no existe fila de secado. No se inventa saldo.
            var inconsistente = inventarios.Single(x => x.CompraCafe!.NumeroCompra == 9004);
            Assert.Equal(0m, inconsistente.PesoDisponibleKg);
            Assert.DoesNotContain(
                movimientos,
                m => m.CompraCafeId == inconsistente.CompraCafeId);

            Assert.Equal(2, movimientos.Count);
            Assert.All(inventarios, x => Assert.True(x.PesoDisponibleKg >= 0m));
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

    private sealed class MovimientoBackfillRow
    {
        public required int MovimientoInventarioCompraCafeId { get; init; }
        public required int CompraCafeId { get; init; }
        public required TipoMovimientoInventarioCompraCafe TipoMovimiento { get; init; }
        public required decimal PesoKg { get; init; }
        public required int? SecadoCompraCafeId { get; init; }
    }
}
