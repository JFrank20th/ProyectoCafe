using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Tests;

/// <summary>
/// Prueba la migración de consolidación de materia prima y retiro del catálogo
/// legado sobre una base temporal con datos históricos representativos.
/// </summary>
public sealed class ConsolidacionCostosMigracionSqlTests
{
    private const string PreviousMigration =
        "20261219050740_RetirarEstadoEntregaEnPreparacion";
    private const string PostEvolutionMigration =
        "20261220175600_EvolucionarCostosLoteClaseConceptoDetalleMateriaPrima";
    private const string LatestBeforeRemovingEstadoMigration =
        "20261225163021_UnificarPermisoConsultaCompras";
    private const string ObsConsolidado = "Consolidado en CostoLoteId ";

    [Fact]
    public async Task Migracion_ConsolidaMateriaPrimaConservaVendidosYPermiteRollback()
    {
        var baseConnection = Environment.GetEnvironmentVariable(
            "PROYECTOCAFE_INTEGRATION_CONNECTION_STRING")
            ?? "Server=localhost;Database=ProyectoCafe_IntegrationTests;" +
               "Trusted_Connection=True;TrustServerCertificate=True;";

        var databaseName = $"ProyectoCafe_Consolidacion_{Guid.NewGuid():N}";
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

            var totalsBefore = await ReadMateriaPrimaTotalsAsync(
                testConnection.ConnectionString);
            Assert.Equal(2, totalsBefore.Count);
            Assert.Equal(16_000m, totalsBefore["LOTE-MIG-A"].Monto);
            Assert.Equal(15m, totalsBefore["LOTE-MIG-A"].Base);
            Assert.Equal(8_000m, totalsBefore["LOTE-MIG-B"].Monto);
            Assert.Equal(8m, totalsBefore["LOTE-MIG-B"].Base);

            var snapshotBefore = await ReadSnapshotVentaAsync(
                testConnection.ConnectionString);

            await db.Database.MigrateAsync(LatestBeforeRemovingEstadoMigration);

            // Totales de materia prima antes/después intactos.
            var totalsAfter = await ReadMateriaPrimaTotalsAsync(
                testConnection.ConnectionString);
            Assert.Equal(2, totalsAfter.Count);
            Assert.Equal(totalsBefore["LOTE-MIG-A"], totalsAfter["LOTE-MIG-A"]);
            Assert.Equal(totalsBefore["LOTE-MIG-B"], totalsAfter["LOTE-MIG-B"]);

            var loteAId = await ScalarIntAsync(
                testConnection.ConnectionString,
                """
                SELECT [LoteCafeId]
                FROM [Inventario].[LotesCafeTerminado]
                WHERE [CodigoLote] = N'LOTE-MIG-A';
                """);
            var loteBId = await ScalarIntAsync(
                testConnection.ConnectionString,
                """
                SELECT [LoteCafeId]
                FROM [Inventario].[LotesCafeTerminado]
                WHERE [CodigoLote] = N'LOTE-MIG-B';
                """);

            var rowsA = await db.CostosLote
                .AsNoTracking()
                .Where(x => x.LoteCafeId == loteAId)
                .OrderBy(x => x.CostoLoteId)
                .ToListAsync();
            var activasMpA = rowsA.Where(x =>
                x.ClaseCostoLote == ClaseCostoLote.MateriaPrima &&
                x.EstadoCosto == EstadoCosto.Activo).ToList();
            var cabeceraA = Assert.Single(activasMpA);
            Assert.Equal(16_000m, cabeceraA.Monto);
            Assert.Equal(15m, cabeceraA.BaseCantidad);
            Assert.Equal(1_066.6667m, cabeceraA.TarifaAplicada);

            var consolidadaA = Assert.Single(rowsA, x =>
                x.Observacion == $"{ObsConsolidado}{cabeceraA.CostoLoteId}");
            Assert.Equal(EstadoCosto.Anulado, consolidadaA.EstadoCosto);
            Assert.Equal(6_000m, consolidadaA.Monto);
            Assert.Equal(5m, consolidadaA.BaseCantidad);
            Assert.True(consolidadaA.CostoLoteId > cabeceraA.CostoLoteId);
            Assert.Equal(ClaseCostoLote.MateriaPrima, consolidadaA.ClaseCostoLote);

            // Detalle por cada movimiento original y con datos de compra/secado.
            var detallesA = await db.CostosLoteMateriaPrimaDetalle
                .AsNoTracking()
                .Where(x => x.CostoLoteId == cabeceraA.CostoLoteId)
                .OrderBy(x => x.NumeroCompra)
                .ToListAsync();
            Assert.Equal(2, detallesA.Count);
            Assert.Equal(detallesA.Sum(x => x.Monto), cabeceraA.Monto);
            Assert.Equal(detallesA.Sum(x => x.PesoConsumidoKg), cabeceraA.BaseCantidad);

            Assert.Equal(1001, detallesA[0].NumeroCompra);
            Assert.Equal(10m, detallesA[0].PesoConsumidoKg);
            Assert.Equal(1_000m, detallesA[0].CostoKg);
            Assert.Equal(10_000m, detallesA[0].Monto);
            Assert.Equal(100m, detallesA[0].PesoInicialKg);
            Assert.Equal(80m, detallesA[0].PesoFinalKg);
            Assert.Equal(100_000m, detallesA[0].TotalPagar);
            Assert.True(detallesA[0].SecadoCompleto);

            Assert.Equal(1002, detallesA[1].NumeroCompra);
            Assert.Equal(5m, detallesA[1].PesoConsumidoKg);
            Assert.Equal(1_200m, detallesA[1].CostoKg);
            Assert.Equal(6_000m, detallesA[1].Monto);
            Assert.Equal(50m, detallesA[1].PesoInicialKg);
            Assert.Equal(0m, detallesA[1].PesoFinalKg);
            Assert.Equal(60_000m, detallesA[1].TotalPagar);
            Assert.False(detallesA[1].SecadoCompleto);

            // Ajuste remapeado a la cabecera; sin ajustes huérfanos.
            var ajuste = Assert.Single(rowsA, x =>
                x.ClaseCostoLote == ClaseCostoLote.Ajuste);
            Assert.Equal(EstadoCosto.Activo, ajuste.EstadoCosto);
            Assert.Equal(cabeceraA.CostoLoteId, ajuste.CostoRelacionadoId);

            // Backfill de clase y anulación de estimados solo sin ventas.
            var gasto = Assert.Single(rowsA, x => x.Concepto == "Maquila");
            Assert.Equal(ClaseCostoLote.GastoAdicional, gasto.ClaseCostoLote);
            Assert.Equal(EstadoCosto.Activo, gasto.EstadoCosto);

            var estimadoNoVendido = Assert.Single(rowsA, x =>
                x.TipoCosteo == TipoCosteo.Estimado);
            Assert.Equal(EstadoCosto.Anulado, estimadoNoVendido.EstadoCosto);
            Assert.Equal(ClaseCostoLote.GastoAdicional, estimadoNoVendido.ClaseCostoLote);
            Assert.Contains("estimado automático sin ventas", estimadoNoVendido.Observacion);

            // Lote vendido: estimado intacto y snapshot de venta intacto.
            var rowsB = await db.CostosLote
                .AsNoTracking()
                .Where(x => x.LoteCafeId == loteBId)
                .ToListAsync();
            var estimadoVendido = Assert.Single(rowsB, x =>
                x.TipoCosteo == TipoCosteo.Estimado);
            Assert.Equal(EstadoCosto.Activo, estimadoVendido.EstadoCosto);
            Assert.DoesNotContain("Anulado", estimadoVendido.Observacion ?? string.Empty);

            var cabeceraB = Assert.Single(rowsB, x =>
                x.ClaseCostoLote == ClaseCostoLote.MateriaPrima &&
                x.EstadoCosto == EstadoCosto.Activo);
            Assert.Equal(8_000m, cabeceraB.Monto);
            Assert.Equal(8m, cabeceraB.BaseCantidad);
            Assert.Equal(
                1,
                await db.CostosLoteMateriaPrimaDetalle
                    .AsNoTracking()
                    .CountAsync(x => x.CostoLoteId == cabeceraB.CostoLoteId));

            var snapshotAfter = await ReadSnapshotVentaAsync(
                testConnection.ConnectionString);
            Assert.Equal(snapshotBefore, snapshotAfter);

            // Estructura: índice único filtrado, catálogo legado retirado y
            // ConceptoCostoId nullable sin FK.
            Assert.Equal(
                1,
                await ScalarIntAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT COUNT(*)
                    FROM sys.indexes
                    WHERE name = N'UQ_Costos_CostosLote_MateriaPrimaActiva'
                      AND object_id = OBJECT_ID(N'[Costos].[CostosLote]')
                      AND is_unique = 1
                      AND has_filter = 1;
                    """));
            Assert.Null(await ScalarObjectAsync(
                testConnection.ConnectionString,
                "SELECT OBJECT_ID(N'[Costos].[ConceptosCosto]', N'U');"));
            Assert.Null(await ScalarObjectAsync(
                testConnection.ConnectionString,
                "SELECT OBJECT_ID(N'[Costos].[TarifasConcepto]', N'U');"));
            Assert.Equal(
                0,
                await ScalarIntAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT COUNT(*)
                    FROM sys.foreign_keys
                    WHERE name = N'FK_CostosLote_ConceptosCosto_ConceptoCostoId';
                    """));
            Assert.Equal(
                1,
                await ScalarIntAsync(
                    testConnection.ConnectionString,
                    """
                    SELECT is_nullable
                    FROM sys.columns
                    WHERE object_id = OBJECT_ID(N'[Costos].[CostosLote]')
                      AND name = N'ConceptoCostoId';
                    """));
            Assert.Null(await ScalarObjectAsync(
                testConnection.ConnectionString,
                """
                SELECT COL_LENGTH(N'Costos.ParametrosCosteo', N'UmbralVariacionPorcentaje');
                """));

            // El índice impide una segunda fila activa de materia prima por lote.
            await Assert.ThrowsAsync<SqlException>(() => ExecuteAsync(
                testConnection.ConnectionString,
                $"""
                INSERT INTO [Costos].[CostosLote]
                    ([LoteCafeId], [ClaseCostoLote], [Concepto], [TipoCosteo],
                     [OrigenCosto], [PorcentajeDesperdicioAplicado], [Monto],
                     [FechaCosto], [EstadoCosto], [CreadoEn])
                VALUES
                    ({loteAId}, 1, N'Duplicada', 2, 1, 0, 1,
                     '2026-11-15', 1, SYSUTCDATETIME());
                """));

            // Rollback hasta el estado posterior a la evolución de columnas:
            // debe restaurar filas activas y totales, y recrear la estructura
            // legada vacía/estructural.
            await db.GetService<IMigrator>().MigrateAsync(PostEvolutionMigration);

            var totalsRollback = await ReadMateriaPrimaTotalsAsync(
                testConnection.ConnectionString);
            Assert.Equal(totalsBefore["LOTE-MIG-A"], totalsRollback["LOTE-MIG-A"]);
            Assert.Equal(totalsBefore["LOTE-MIG-B"], totalsRollback["LOTE-MIG-B"]);
            Assert.Equal(
                2,
                await ScalarIntAsync(
                    testConnection.ConnectionString,
                    $"""
                    SELECT COUNT(*)
                    FROM [Costos].[CostosLote]
                    WHERE [LoteCafeId] = {loteAId}
                      AND [ClaseCostoLote] = 1
                      AND [EstadoCosto] = 1;
                    """));
            Assert.Equal(
                1,
                await ScalarIntAsync(
                    testConnection.ConnectionString,
                    $"""
                    SELECT COUNT(*)
                    FROM [Costos].[CostosLote]
                    WHERE [LoteCafeId] = {loteAId}
                      AND [TipoCosteo] = 1
                      AND [EstadoCosto] = 1;
                    """));
            Assert.NotNull(await ScalarObjectAsync(
                testConnection.ConnectionString,
                "SELECT OBJECT_ID(N'[Costos].[ConceptosCosto]', N'U');"));
            Assert.Equal(
                snapshotBefore,
                await ReadSnapshotVentaAsync(testConnection.ConnectionString));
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

    private static async Task<Dictionary<string, (decimal Monto, decimal Base)>> ReadMateriaPrimaTotalsAsync(
        string connectionString)
    {
        var result = new Dictionary<string, (decimal, decimal)>();
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT l.CodigoLote, SUM(c.Monto), SUM(ISNULL(c.BaseCantidad, 0))
            FROM [Costos].[CostosLote] AS c
            INNER JOIN [Inventario].[LotesCafeTerminado] AS l
                ON l.LoteCafeId = c.LoteCafeId
            WHERE c.OrigenCosto = 1
              AND c.EstadoCosto = 1
            GROUP BY l.CodigoLote;
            """;
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            result[reader.GetString(0)] = (
                reader.GetDecimal(1),
                reader.GetDecimal(2));
        }

        return result;
    }

    private static async Task<string> ReadSnapshotVentaAsync(string connectionString)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT TOP (1)
                CONCAT(
                    ISNULL(CONVERT(varchar(50), d.CostoUnitarioMateriaPrimaAplicado), '<null>'), '|',
                    ISNULL(CONVERT(varchar(50), d.CostoUnitarioProduccionAplicado), '<null>'), '|',
                    ISNULL(CONVERT(varchar(50), d.CostoMateriaPrimaTotalAplicado), '<null>'), '|',
                    ISNULL(CONVERT(varchar(50), d.CostoProduccionTotalAplicado), '<null>'), '|',
                    ISNULL(CONVERT(varchar(50), d.TipoCosteoAplicado), '<null>'), '|',
                    ISNULL(CONVERT(varchar(50), d.PrecioUnitario), '<null>'))
            FROM [Ventas].[VentaDetalles] AS d
            WHERE d.LoteCafeId IS NOT NULL;
            """;
        return (string)(await command.ExecuteScalarAsync())!;
    }

    private static async Task<int> ScalarIntAsync(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    private static async Task<object?> ScalarObjectAsync(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        var value = await command.ExecuteScalarAsync();
        return value is DBNull ? null : value;
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private const string SeedSql =
        """
        DECLARE @Now datetime2 = SYSUTCDATETIME();

        DECLARE @PresentacionId int =
            (SELECT TOP (1) PresentacionCafeId FROM [Inventario].[PresentacionesCafe]
             ORDER BY PresentacionCafeId);
        IF @PresentacionId IS NULL
        BEGIN
            INSERT INTO [Inventario].[PresentacionesCafe]
                ([Codigo], [Nombre], [PesoUnitarioGramos], [Estado], [CreadoEn])
            VALUES (N'MIG-250', N'Migración 250 g', 250, 1, @Now);
            SET @PresentacionId = SCOPE_IDENTITY();
        END;

        DECLARE @TipoCafeId int =
            (SELECT TOP (1) TipoCafeId FROM [Inventario].[TiposCafe]
             ORDER BY TipoCafeId);
        IF @TipoCafeId IS NULL
        BEGIN
            INSERT INTO [Inventario].[TiposCafe]
                ([Codigo], [Nombre], [Estado], [CreadoEn])
            VALUES (N'MIG-GRANO', N'Grano migración', 1, @Now);
            SET @TipoCafeId = SCOPE_IDENTITY();
        END;

        DECLARE @ConceptoCostoId int =
            (SELECT TOP (1) ConceptoCostoId FROM [Costos].[ConceptosCosto]
             WHERE [Codigo] = N'MATERIA_PRIMA');
        IF @ConceptoCostoId IS NULL
        BEGIN
            INSERT INTO [Costos].[ConceptosCosto]
                ([Codigo], [Nombre], [Etapa], [Categoria], [BaseCalculo],
                 [MetodoDistribucion], [RequierePresentacion],
                 [GeneraEstimadoAutomatico], [EsSistema], [Estado], [Orden],
                 [CreadoEn])
            VALUES (N'MATERIA_PRIMA', N'Materia prima', 1, 1, 7, 1, 0, 0, 1, 1, 1, @Now);
            SET @ConceptoCostoId = SCOPE_IDENTITY();
        END;

        INSERT INTO [Compras].[Caficultores]
            ([TipoIdentificacion], [NumeroIdentificacion], [Nombre], [Estado], [CreadoEn])
        VALUES ('CC', N'MIG-CC-1', N'Caficultor migración', 1, @Now);
        DECLARE @CaficultorId int = SCOPE_IDENTITY();

        INSERT INTO [Compras].[TiposCompraCafe]
            ([Codigo], [Nombre], [RequiereSecado], [Estado], [CreadoEn],
             [PorcentajePrecioCarga])
        VALUES (N'MIG-TC', N'Tipo compra migración', 1, 1, @Now, 100);
        DECLARE @TipoCompraId int = SCOPE_IDENTITY();

        INSERT INTO [Compras].[VariedadesCafe]
            ([Codigo], [Nombre], [Estado], [CreadoEn])
        VALUES (N'MIG-VAR', N'Variedad migración', 1, @Now);
        DECLARE @VariedadId int = SCOPE_IDENTITY();

        INSERT INTO [Compras].[ComprasCafe]
            ([NumeroCompra], [FechaCompra], [CaficultorId], [TipoCompraCafeId],
             [VariedadCafeId], [PesoInicialKg], [CaficultorNombreAplicado],
             [CaficultorIdentificacionAplicada], [TipoCompraCodigoAplicado],
             [TipoCompraNombreAplicado], [VariedadCodigoAplicado],
             [VariedadNombreAplicado], [RequiereSecadoAplicado],
             [PrecioCargaAplicado], [PesoCargaKgAplicado],
             [PorcentajePrecioCargaAplicado], [ValorBase], [ValorIncentivos],
             [TotalPagar], [Estado], [CreadoEn])
        VALUES
            (1001, '2026-11-01', @CaficultorId, @TipoCompraId,
             @VariedadId, 100, N'Caficultor migración', N'MIG-CC-1', N'MIG-TC',
             N'Tipo compra migración', N'MIG-VAR', N'Variedad migración', 1,
             1000, 100, 100, 100000, 0, 100000, 1, @Now);
        DECLARE @CompraA int = SCOPE_IDENTITY();

        INSERT INTO [Compras].[SecadosCompraCafe]
            ([CompraCafeId], [FechaRecoleccion], [PesoFinalKg],
             [FechaPesajeFinal], [ReduccionKg], [ReduccionPorcentaje],
             [Completo], [CreadoEn])
        VALUES (@CompraA, '2026-11-01', 80, '2026-11-02', 20, 20, 1, @Now);

        INSERT INTO [Compras].[InventarioCompraCafe]
            ([CompraCafeId], [PesoDisponibleKg], [PesoConsumidoKg], [CreadoEn])
        VALUES (@CompraA, 85, 15, @Now);

        INSERT INTO [Compras].[ComprasCafe]
            ([NumeroCompra], [FechaCompra], [CaficultorId], [TipoCompraCafeId],
             [VariedadCafeId], [PesoInicialKg], [CaficultorNombreAplicado],
             [CaficultorIdentificacionAplicada], [TipoCompraCodigoAplicado],
             [TipoCompraNombreAplicado], [VariedadCodigoAplicado],
             [VariedadNombreAplicado], [RequiereSecadoAplicado],
             [PrecioCargaAplicado], [PesoCargaKgAplicado],
             [PorcentajePrecioCargaAplicado], [ValorBase], [ValorIncentivos],
             [TotalPagar], [Estado], [CreadoEn])
        VALUES
            (1002, '2026-11-03', @CaficultorId, @TipoCompraId,
             @VariedadId, 50, N'Caficultor migración', N'MIG-CC-1', N'MIG-TC',
             N'Tipo compra migración', N'MIG-VAR', N'Variedad migración', 0,
             1000, 50, 100, 60000, 0, 60000, 1, @Now);
        DECLARE @CompraB int = SCOPE_IDENTITY();

        INSERT INTO [Compras].[InventarioCompraCafe]
            ([CompraCafeId], [PesoDisponibleKg], [PesoConsumidoKg], [CreadoEn])
        VALUES (@CompraB, 45, 5, @Now);

        INSERT INTO [Inventario].[LotesCafeTerminado]
            ([CodigoLote], [FechaProduccion], [Estado], [Observacion],
             [EsMezcla], [CreadoEn])
        VALUES (N'LOTE-MIG-A', '2026-11-15', 1, N'Lote migración sin ventas', 1, @Now);
        DECLARE @LoteA int = SCOPE_IDENTITY();

        INSERT INTO [Inventario].[LotesCafeTerminado]
            ([CodigoLote], [FechaProduccion], [Estado], [Observacion],
             [EsMezcla], [CreadoEn])
        VALUES (N'LOTE-MIG-B', '2026-11-16', 1, N'Lote migración vendido', 0, @Now);
        DECLARE @LoteB int = SCOPE_IDENTITY();

        INSERT INTO [Compras].[MovimientosInventarioCompraCafe]
            ([CompraCafeId], [TipoMovimiento], [PesoKg], [FechaMovimiento],
             [LoteCafeId], [Referencia], [CreadoEn])
        VALUES (@CompraA, 3, 10, '2026-11-15', @LoteA, N'LOTE-MIG-A', @Now);
        DECLARE @MovA1 int = SCOPE_IDENTITY();

        INSERT INTO [Compras].[MovimientosInventarioCompraCafe]
            ([CompraCafeId], [TipoMovimiento], [PesoKg], [FechaMovimiento],
             [LoteCafeId], [Referencia], [CreadoEn])
        VALUES (@CompraB, 3, 5, '2026-11-15', @LoteA, N'LOTE-MIG-A', @Now);
        DECLARE @MovA2 int = SCOPE_IDENTITY();

        INSERT INTO [Compras].[MovimientosInventarioCompraCafe]
            ([CompraCafeId], [TipoMovimiento], [PesoKg], [FechaMovimiento],
             [LoteCafeId], [Referencia], [CreadoEn])
        VALUES (@CompraA, 3, 8, '2026-11-16', @LoteB, N'LOTE-MIG-B', @Now);
        DECLARE @MovB1 int = SCOPE_IDENTITY();

        -- Lote A: dos filas activas de materia prima automática por movimiento.
        INSERT INTO [Costos].[CostosLote]
            ([LoteCafeId], [ConceptoCostoId], [EtapaAplicada], [CategoriaAplicada],
             [ConceptoCodigoAplicado], [ConceptoNombreAplicado], [TipoCosteo],
             [OrigenCosto], [MovimientoInventarioCompraCafeId], [BaseCantidad],
             [TarifaAplicada], [Monto], [FechaCosto], [EstadoCosto],
             [Observacion], [CreadoEn])
        VALUES
            (@LoteA, @ConceptoCostoId, 1, 1, N'MATERIA_PRIMA', N'Materia prima',
             2, 1, @MovA1, 10, 1000, 10000, '2026-11-15', 1,
             N'Costo real de materia prima del consumo.', @Now);
        DECLARE @MpA1 int = SCOPE_IDENTITY();

        INSERT INTO [Costos].[CostosLote]
            ([LoteCafeId], [ConceptoCostoId], [EtapaAplicada], [CategoriaAplicada],
             [ConceptoCodigoAplicado], [ConceptoNombreAplicado], [TipoCosteo],
             [OrigenCosto], [MovimientoInventarioCompraCafeId], [BaseCantidad],
             [TarifaAplicada], [Monto], [FechaCosto], [EstadoCosto],
             [Observacion], [CreadoEn])
        VALUES
            (@LoteA, @ConceptoCostoId, 1, 1, N'MATERIA_PRIMA', N'Materia prima',
             2, 1, @MovA2, 5, 1200, 6000, '2026-11-15', 1,
             N'Costo real de materia prima del consumo.', @Now);
        DECLARE @MpA2 int = SCOPE_IDENTITY();

        -- Ajuste que apunta a la segunda fila de materia prima (no cabecera).
        INSERT INTO [Costos].[CostosLote]
            ([LoteCafeId], [ConceptoCostoId], [EtapaAplicada], [CategoriaAplicada],
             [ConceptoCodigoAplicado], [ConceptoNombreAplicado], [TipoCosteo],
             [OrigenCosto], [CostoRelacionadoId], [Monto], [FechaCosto],
             [EstadoCosto], [CreadoEn])
        VALUES
            (@LoteA, @ConceptoCostoId, 1, 1, N'AJUSTE', N'Ajuste de materia prima',
             3, 4, @MpA2, 500, '2026-11-15', 1, @Now);

        -- Estimado automático en lote sin ventas: debe anularse.
        INSERT INTO [Costos].[CostosLote]
            ([LoteCafeId], [ConceptoCostoId], [PresentacionCafeId], [TipoCafeId],
             [EtapaAplicada], [CategoriaAplicada], [ConceptoCodigoAplicado],
             [ConceptoNombreAplicado], [TipoCosteo], [OrigenCosto], [Monto],
             [FechaCosto], [EstadoCosto], [CreadoEn])
        VALUES
            (@LoteA, @ConceptoCostoId, @PresentacionId, @TipoCafeId,
             1, 3, N'EMPAQUE_LEGADO', N'Empaque legado', 1, 2, 1000,
             '2026-11-15', 1, @Now);

        -- Gasto manual: debe conservarse activo con clase GastoAdicional.
        INSERT INTO [Costos].[CostosLote]
            ([LoteCafeId], [ConceptoCostoId], [EtapaAplicada], [CategoriaAplicada],
             [ConceptoCodigoAplicado], [ConceptoNombreAplicado], [TipoCosteo],
             [OrigenCosto], [Monto], [FechaCosto], [EstadoCosto], [CreadoEn])
        VALUES
            (@LoteA, @ConceptoCostoId, 1, 2, N'MAQUILA', N'Maquila',
             2, 3, 250, '2026-11-15', 1, @Now);

        -- Lote B: materia prima y estimado automático de lote vendido.
        INSERT INTO [Costos].[CostosLote]
            ([LoteCafeId], [ConceptoCostoId], [EtapaAplicada], [CategoriaAplicada],
             [ConceptoCodigoAplicado], [ConceptoNombreAplicado], [TipoCosteo],
             [OrigenCosto], [MovimientoInventarioCompraCafeId], [BaseCantidad],
             [TarifaAplicada], [Monto], [FechaCosto], [EstadoCosto],
             [Observacion], [CreadoEn])
        VALUES
            (@LoteB, @ConceptoCostoId, 1, 1, N'MATERIA_PRIMA', N'Materia prima',
             2, 1, @MovB1, 8, 1000, 8000, '2026-11-16', 1,
             N'Costo real de materia prima del consumo.', @Now);

        INSERT INTO [Costos].[CostosLote]
            ([LoteCafeId], [ConceptoCostoId], [PresentacionCafeId], [TipoCafeId],
             [EtapaAplicada], [CategoriaAplicada], [ConceptoCodigoAplicado],
             [ConceptoNombreAplicado], [TipoCosteo], [OrigenCosto], [Monto],
             [FechaCosto], [EstadoCosto], [CreadoEn])
        VALUES
            (@LoteB, @ConceptoCostoId, @PresentacionId, @TipoCafeId,
             1, 3, N'EMPAQUE_LEGADO', N'Empaque legado', 1, 2, 2000,
             '2026-11-16', 1, @Now);

        -- Venta con snapshot de costos para el lote B.
        INSERT INTO [Ventas].[PreciosVenta]
            ([Nombre], [PresentacionCafeId], [Precio], [Estado], [CreadoEn])
        VALUES (N'Precio migración', @PresentacionId, 5000, 1, @Now);
        DECLARE @PrecioId int = SCOPE_IDENTITY();

        INSERT INTO [Ventas].[Ventas]
            ([NumeroVenta], [FechaVenta], [Estado], [Total], [CreadoEn],
             [EstadoEntrega])
        VALUES (7001, '2026-11-17', 1, 5000, @Now, 1);
        DECLARE @VentaId int = SCOPE_IDENTITY();

        INSERT INTO [Ventas].[VentaDetalles]
            ([VentaId], [PresentacionCafeId], [TipoCafeId], [PrecioVentaId],
             [CantidadPaquetes], [PrecioUnitario], [Subtotal], [CreadoEn],
             [CostoMateriaPrimaTotalAplicado], [CostoProduccionTotalAplicado],
             [CostoUnitarioMateriaPrimaAplicado], [CostoUnitarioProduccionAplicado],
             [LoteCafeId], [TipoCosteoAplicado])
        VALUES
            (@VentaId, @PresentacionId, @TipoCafeId, @PrecioId,
             1, 5000, 5000, @Now,
             1234.50, 2345.60, 123.45, 234.56, @LoteB, 2);
        """;
}
