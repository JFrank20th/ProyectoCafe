using System.Globalization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Tests;

/// <summary>
/// Verifica sobre SQL Server la corrección histórica de fechas de venta de
/// diciembre de 2026: selección exacta de las 237 ventas objetivo, fechas
/// aleatorias dentro del rango de negocio Bogotá, propagación a pagos y
/// movimientos de salida de venta, conservación del resto de datos, auditoría,
/// reversión exacta y fallo atómico si no se cumple el conjunto esperado.
/// </summary>
[Collection("SqlMigration")]
public sealed class CorregirFechasVentaDiciembre2026MigracionSqlTests
{
    private const string PreviousMigration =
        "20261229180313_AgregarDescuentoVentaDetalle";
    private const string NewMigration =
        "20261229200000_CorregirFechasVentaDiciembre2026";
    private const int ExpectedTargetCount = 237;

    private static readonly DateTime WindowStartUtc =
        new(2026, 12, 27, 5, 0, 0, DateTimeKind.Unspecified);
    private static readonly DateTime WindowEndExclusiveUtc =
        new(2026, 12, 29, 5, 0, 0, DateTimeKind.Unspecified);

    [Fact]
    public async Task Migracion_Corrige237VentasConRangoYAlectoriedad_PropagaFechas_AuditaYRevierteExacto()
    {
        var baseConnection = GetBaseConnectionString();
        var databaseName = $"ProyectoCafe_FechasVenta_{Guid.NewGuid():N}";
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
            await db.Database.ExecuteSqlRawAsync(BuildSeedSql(ExpectedTargetCount));

            var before = await CaptureSnapshotsAsync(testConnection.ConnectionString);
            var expectedTargetIds = FindExpectedTargetVentaIds(before.Ventas);
            Assert.Equal(ExpectedTargetCount, expectedTargetIds.Count);

            var targetNumeros = before.Ventas
                .Where(v => expectedTargetIds.Contains(Key(v, "VentaId")))
                .Select(v => Value<int>(v, "NumeroVenta"))
                .ToHashSet();
            Assert.Equal(
                Enumerable.Range(1001, ExpectedTargetCount).ToHashSet(),
                targetNumeros);

            var lotesBefore = ByKey(before.Lotes, "LoteCafeId");
            var fechaProduccionPorVenta = ResolveFechaProduccionPorVenta(
                before.Detalles,
                lotesBefore,
                expectedTargetIds);

            AssertSeedCoverage(
                before,
                expectedTargetIds,
                fechaProduccionPorVenta);

            await db.Database.MigrateAsync();

            var applied = (await db.Database.GetAppliedMigrationsAsync()).ToArray();
            Assert.Contains(NewMigration, applied);

            var after = await CaptureSnapshotsAsync(testConnection.ConnectionString);
            var auditHeader = Assert.Single(
                await QueryRowsAsync(
                    testConnection.ConnectionString,
                    "SELECT * FROM [Ventas].[CorreccionesFechaVenta] ORDER BY [CorreccionFechaVentaId];"));
            var migrationNowUtc = GetDateTime(auditHeader, "EjecutadoEnUtc");
            Assert.True(
                migrationNowUtc >= new DateTime(2026, 12, 29, 5, 0, 0),
                "El instante de migración debe ser posterior al corte de las ventas objetivo.");

            var ventasBefore = ByKey(before.Ventas, "VentaId");
            var ventasAfter = ByKey(after.Ventas, "VentaId");
            var newFechaVentaPorVenta = new Dictionary<int, DateTime>();

            Assert.Equal(ventasBefore.Keys.Order(), ventasAfter.Keys.Order());
            foreach (var ventaId in ventasBefore.Keys)
            {
                var ventaAntes = ventasBefore[ventaId];
                var ventaDespues = ventasAfter[ventaId];

                if (expectedTargetIds.Contains(ventaId))
                {
                    Assert.Equal(
                        CanonicalRow(ventaAntes, "FechaVenta", "ActualizadoEn"),
                        CanonicalRow(ventaDespues, "FechaVenta", "ActualizadoEn"));

                    var fechaNueva = GetDateTime(ventaDespues, "FechaVenta");
                    newFechaVentaPorVenta[ventaId] = fechaNueva;

                    var fechaProduccion = fechaProduccionPorVenta[ventaId];
                    var minimoUtc = fechaProduccion.ToDateTime(TimeOnly.MinValue)
                        .AddHours(5);
                    var maximoUtc = Min(
                        minimoUtc.AddMonths(1),
                        migrationNowUtc);

                    Assert.True(
                        fechaNueva >= minimoUtc,
                        $"Venta {ventaId}: FechaVenta {fechaNueva:O} menor que la fecha mínima {minimoUtc:O}.");
                    Assert.True(
                        fechaNueva <= maximoUtc,
                        $"Venta {ventaId}: FechaVenta {fechaNueva:O} supera el máximo {maximoUtc:O}.");
                    Assert.True(
                        fechaNueva <= migrationNowUtc,
                        $"Venta {ventaId}: FechaVenta {fechaNueva:O} quedó en el futuro.");
                    Assert.True(
                        fechaNueva <= DateTime.UtcNow.AddSeconds(5),
                        $"Venta {ventaId}: FechaVenta {fechaNueva:O} quedó en el futuro del reloj actual.");

                    var diaNegocioBogota = DateOnly.FromDateTime(
                        fechaNueva.AddHours(-5));
                    var diaMaximoBogota = DateOnly.FromDateTime(
                        maximoUtc.AddHours(-5));
                    Assert.True(
                        diaNegocioBogota >= fechaProduccion &&
                        diaNegocioBogota <= diaMaximoBogota,
                        $"Venta {ventaId}: día de negocio Bogotá {diaNegocioBogota} fuera de [{fechaProduccion}, {diaMaximoBogota}].");

                    var actualizadoDespues = GetNullableDateTime(
                        ventaDespues,
                        "ActualizadoEn");
                    Assert.Equal(migrationNowUtc, actualizadoDespues);
                }
                else
                {
                    Assert.Equal(
                        CanonicalRow(ventaAntes),
                        CanonicalRow(ventaDespues));
                }
            }

            Assert.True(
                newFechaVentaPorVenta.Values.Distinct().Count() > 200,
                "Las fechas nuevas deben ser aleatorias y no un valor constante.");

            // Fechas de pago, incluyendo múltiples pagos y pagos anulados.
            var pagosBefore = ByKey(before.Pagos, "PagoVentaId");
            var pagosAfter = ByKey(after.Pagos, "PagoVentaId");
            Assert.Equal(pagosBefore.Keys.Order(), pagosAfter.Keys.Order());

            var targetPaymentIds = new HashSet<int>();
            foreach (var pagoId in pagosBefore.Keys)
            {
                var pagoAntes = pagosBefore[pagoId];
                var pagoDespues = pagosAfter[pagoId];
                var ventaId = Value<int>(pagoAntes, "VentaId");

                Assert.Equal(
                    CanonicalRow(pagoAntes, "FechaPago"),
                    CanonicalRow(pagoDespues, "FechaPago"));

                if (expectedTargetIds.Contains(ventaId))
                {
                    targetPaymentIds.Add(pagoId);
                    var fechaPagoEsperada = DateOnly.FromDateTime(
                        newFechaVentaPorVenta[ventaId].AddHours(-5));
                    var fechaPagoDespues = DateOnly.FromDateTime(
                        GetDateTime(pagoDespues, "FechaPago"));
                    Assert.Equal(fechaPagoEsperada, fechaPagoDespues);
                    Assert.True(
                        fechaPagoEsperada >= fechaProduccionPorVenta[ventaId],
                        $"Venta {ventaId}: FechaPago {fechaPagoEsperada} quedó antes del tueste {fechaProduccionPorVenta[ventaId]}.");

                    var pagoAnteriorAntes = DateOnly.FromDateTime(
                        GetDateTime(pagoAntes, "FechaPago"));
                    Assert.True(
                        pagoAnteriorAntes <= DateOnly.FromDateTime(
                            GetDateTime(ventasBefore[ventaId], "FechaVenta")
                                .AddHours(-5)));
                }
                else
                {
                    Assert.Equal(
                        CanonicalRow(pagoAntes),
                        CanonicalRow(pagoDespues));
                }
            }

            Assert.Equal(
                pagosBefore.Values.Count(p => expectedTargetIds.Contains(Value<int>(p, "VentaId"))),
                targetPaymentIds.Count);
            Assert.True(
                pagosBefore.Values
                    .Where(p => expectedTargetIds.Contains(Value<int>(p, "VentaId")))
                    .GroupBy(p => Value<int>(p, "VentaId"))
                    .Any(g => g.Count() > 1),
                "Debe existir al menos una venta objetivo con múltiples pagos.");
            Assert.True(
                pagosBefore.Values.Any(p =>
                    expectedTargetIds.Contains(Value<int>(p, "VentaId")) &&
                    p["AnuladoEn"] is not null),
                "Debe existir al menos un pago anulado asociado a una venta objetivo.");

            // Movimientos: solo salidas de venta de las ventas objetivo cambian.
            var movimientosBefore = ByKey(before.Movimientos, "MovimientoLoteCafeId");
            var movimientosAfter = ByKey(after.Movimientos, "MovimientoLoteCafeId");
            Assert.Equal(
                movimientosBefore.Keys.Order(),
                movimientosAfter.Keys.Order());

            var numeroVentaPorId = ventasBefore.ToDictionary(
                kvp => kvp.Key,
                kvp => Value<int>(kvp.Value, "NumeroVenta"));
            var idPorNumeroVentaObjetivo = numeroVentaPorId
                .Where(kvp => expectedTargetIds.Contains(kvp.Key))
                .ToDictionary(kvp => kvp.Value, kvp => kvp.Key);

            var targetMovementIds = new HashSet<int>();
            foreach (var movimientoId in movimientosBefore.Keys)
            {
                var movimientoAntes = movimientosBefore[movimientoId];
                var movimientoDespues = movimientosAfter[movimientoId];

                Assert.Equal(
                    CanonicalRow(movimientoAntes, "FechaMovimiento"),
                    CanonicalRow(movimientoDespues, "FechaMovimiento"));

                var esSalidaVentaObjetivo = TryGetTargetVentaId(
                    movimientoAntes,
                    idPorNumeroVentaObjetivo,
                    out var ventaIdObjetivo);
                if (esSalidaVentaObjetivo)
                {
                    targetMovementIds.Add(movimientoId);
                    Assert.Equal(
                        newFechaVentaPorVenta[ventaIdObjetivo],
                        GetDateTime(movimientoDespues, "FechaMovimiento"));
                }
                else
                {
                    Assert.Equal(
                        GetDateTime(movimientoAntes, "FechaMovimiento"),
                        GetDateTime(movimientoDespues, "FechaMovimiento"));
                }
            }

            Assert.True(targetMovementIds.Count > 0);
            Assert.True(
                movimientosBefore.Values
                    .Where(m => targetMovementIds.Contains(Key(m, "MovimientoLoteCafeId")))
                    .GroupBy(m => Value<string>(m, "Referencia"))
                    .Any(g => g.Count() > 1),
                "Debe existir al menos una venta objetivo con múltiples movimientos de salida.");
            Assert.True(
                movimientosBefore.Values.Any(m =>
                    !targetMovementIds.Contains(Key(m, "MovimientoLoteCafeId")) &&
                    m["Referencia"] is string referencia &&
                    referencia.StartsWith("VENTA-", StringComparison.Ordinal) &&
                    int.TryParse(referencia[6..], out var numero) &&
                    idPorNumeroVentaObjetivo.ContainsKey(numero)),
                "Deben existir movimientos de otros orígenes con referencia de venta objetivo que permanezcan intactos.");

            // Todo lo demás permanece intacto.
            AssertRowsEqual(before.Detalles, after.Detalles);
            AssertRowsEqual(before.Precios, after.Precios);
            AssertRowsEqual(before.Lotes, after.Lotes);
            AssertRowsEqual(before.Existencias, after.Existencias);
            AssertRowsEqual(before.Comisiones, after.Comisiones);

            // Auditoría completa y consistente con los cambios aplicados.
            Assert.Equal(NewMigration, Value<string>(auditHeader, "Migracion"));
            Assert.Equal(ExpectedTargetCount, Value<int>(auditHeader, "VentasActualizadas"));
            Assert.Equal(targetPaymentIds.Count, Value<int>(auditHeader, "PagosActualizados"));
            Assert.Equal(targetMovementIds.Count, Value<int>(auditHeader, "MovimientosActualizados"));
            Assert.Null(auditHeader["RevertidoEnUtc"]);
            var loteCorreccion = Value<Guid>(auditHeader, "LoteCorreccion");
            Assert.NotEqual(Guid.Empty, loteCorreccion);
            var correccionId = Value<int>(auditHeader, "CorreccionFechaVentaId");

            var auditoriaVentas = await QueryRowsAsync(
                testConnection.ConnectionString,
                "SELECT * FROM [Ventas].[CorreccionesFechaVentaVentas] ORDER BY [VentaId];");
            Assert.Equal(ExpectedTargetCount, auditoriaVentas.Count);
            Assert.Equal(
                expectedTargetIds.Order(),
                auditoriaVentas.Select(r => Value<int>(r, "VentaId")).Order());
            foreach (var fila in auditoriaVentas)
            {
                var ventaId = Value<int>(fila, "VentaId");
                Assert.Equal(correccionId, Value<int>(fila, "CorreccionFechaVentaId"));
                Assert.Equal(loteCorreccion, Value<Guid>(fila, "LoteCorreccion"));
                Assert.Equal(
                    GetDateTime(ventasBefore[ventaId], "FechaVenta"),
                    GetDateTime(fila, "FechaVentaAnterior"));
                Assert.Equal(
                    GetDateTime(ventasAfter[ventaId], "FechaVenta"),
                    GetDateTime(fila, "FechaVentaNueva"));
                Assert.Equal(
                    GetNullableDateTime(ventasBefore[ventaId], "ActualizadoEn"),
                    GetNullableDateTime(fila, "ActualizadoEnAnterior"));
                Assert.Equal(
                    GetDateTime(fila, "ActualizadoEnNuevo"),
                    GetDateTime(ventasAfter[ventaId], "ActualizadoEn"));
            }

            var auditoriaPagos = await QueryRowsAsync(
                testConnection.ConnectionString,
                "SELECT * FROM [Ventas].[CorreccionesFechaVentaPagos] ORDER BY [PagoVentaId];");
            Assert.Equal(targetPaymentIds.Count, auditoriaPagos.Count);
            Assert.Equal(
                targetPaymentIds.Order(),
                auditoriaPagos.Select(r => Value<int>(r, "PagoVentaId")).Order());
            foreach (var fila in auditoriaPagos)
            {
                var pagoId = Value<int>(fila, "PagoVentaId");
                var pagoAntes = pagosBefore[pagoId];
                var pagoDespues = pagosAfter[pagoId];
                var ventaId = Value<int>(pagoAntes, "VentaId");
                Assert.Equal(correccionId, Value<int>(fila, "CorreccionFechaVentaId"));
                Assert.Equal(loteCorreccion, Value<Guid>(fila, "LoteCorreccion"));
                Assert.Equal(ventaId, Value<int>(fila, "VentaId"));
                Assert.Equal(
                    DateOnly.FromDateTime(GetDateTime(pagoAntes, "FechaPago")),
                    DateOnly.FromDateTime(GetDateTime(fila, "FechaPagoAnterior")));
                Assert.Equal(
                    DateOnly.FromDateTime(GetDateTime(pagoDespues, "FechaPago")),
                    DateOnly.FromDateTime(GetDateTime(fila, "FechaPagoNueva")));
            }

            var auditoriaMovimientos = await QueryRowsAsync(
                testConnection.ConnectionString,
                "SELECT * FROM [Ventas].[CorreccionesFechaVentaMovimientos] ORDER BY [MovimientoLoteCafeId];");
            Assert.Equal(targetMovementIds.Count, auditoriaMovimientos.Count);
            Assert.Equal(
                targetMovementIds.Order(),
                auditoriaMovimientos.Select(r => Value<int>(r, "MovimientoLoteCafeId")).Order());
            foreach (var fila in auditoriaMovimientos)
            {
                var movimientoId = Value<int>(fila, "MovimientoLoteCafeId");
                var movimientoAntes = movimientosBefore[movimientoId];
                Assert.Equal(correccionId, Value<int>(fila, "CorreccionFechaVentaId"));
                Assert.Equal(loteCorreccion, Value<Guid>(fila, "LoteCorreccion"));
                Assert.True(TryGetTargetVentaId(
                    movimientoAntes,
                    idPorNumeroVentaObjetivo,
                    out var ventaIdEsperado));
                Assert.Equal(ventaIdEsperado, Value<int>(fila, "VentaId"));
                Assert.Equal(
                    Value<string>(movimientoAntes, "Referencia"),
                    Value<string>(fila, "Referencia"));
                Assert.Equal(
                    GetDateTime(movimientoAntes, "FechaMovimiento"),
                    GetDateTime(fila, "FechaMovimientoAnterior"));
                Assert.Equal(
                    GetDateTime(movimientosAfter[movimientoId], "FechaMovimiento"),
                    GetDateTime(fila, "FechaMovimientoNueva"));
            }

            // Down restaura exactamente todas las fechas originales.
            await db.GetService<IMigrator>().MigrateAsync(PreviousMigration);

            var appliedAfterDown =
                (await db.Database.GetAppliedMigrationsAsync()).ToArray();
            Assert.DoesNotContain(NewMigration, appliedAfterDown);
            Assert.Contains(PreviousMigration, appliedAfterDown);

            var restored = await CaptureSnapshotsAsync(testConnection.ConnectionString);
            AssertRowsEqual(before.Ventas, restored.Ventas);
            AssertRowsEqual(before.Pagos, restored.Pagos);
            AssertRowsEqual(before.Movimientos, restored.Movimientos);
            AssertRowsEqual(before.Detalles, restored.Detalles);
            AssertRowsEqual(before.Precios, restored.Precios);
            AssertRowsEqual(before.Lotes, restored.Lotes);
            AssertRowsEqual(before.Existencias, restored.Existencias);
            AssertRowsEqual(before.Comisiones, restored.Comisiones);

            var auditHeaderAfterDown = Assert.Single(
                await QueryRowsAsync(
                    testConnection.ConnectionString,
                    "SELECT * FROM [Ventas].[CorreccionesFechaVenta] ORDER BY [CorreccionFechaVentaId];"));
            Assert.NotNull(auditHeaderAfterDown["RevertidoEnUtc"]);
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

    [Fact]
    public async Task Migracion_BaseVacia_SeAplicaSinCorregirVentas()
    {
        var baseConnection = GetBaseConnectionString();
        var databaseName = $"ProyectoCafe_FechasVentaVacia_{Guid.NewGuid():N}";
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
            await db.Database.MigrateAsync();

            var applied = await db.Database.GetAppliedMigrationsAsync();
            Assert.Contains(NewMigration, applied);
            Assert.Empty(
                await QueryRowsAsync(
                    testConnection.ConnectionString,
                    "SELECT * FROM [Ventas].[Ventas];"));

            var auditHeader = Assert.Single(
                await QueryRowsAsync(
                    testConnection.ConnectionString,
                    "SELECT * FROM [Ventas].[CorreccionesFechaVenta] ORDER BY [CorreccionFechaVentaId];"));
            Assert.Equal(0, Value<int>(auditHeader, "VentasActualizadas"));
            Assert.Equal(0, Value<int>(auditHeader, "PagosActualizados"));
            Assert.Equal(0, Value<int>(auditHeader, "MovimientosActualizados"));

            await db.GetService<IMigrator>().MigrateAsync(PreviousMigration);
            Assert.DoesNotContain(
                NewMigration,
                await db.Database.GetAppliedMigrationsAsync());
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

    [Theory]
    [InlineData(236)]
    [InlineData(238)]
    public async Task Migracion_FallaSinCambiosParciales_SiNoHayExactamente237Ventas(
        int targetCount)
    {
        var baseConnection = GetBaseConnectionString();
        var databaseName = $"ProyectoCafe_FechasVentaFallo_{Guid.NewGuid():N}";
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
            await db.Database.ExecuteSqlRawAsync(BuildSeedSql(targetCount));

            var before = await CaptureSnapshotsAsync(testConnection.ConnectionString);
            Assert.Equal(
                targetCount,
                FindExpectedTargetVentaIds(before.Ventas).Count);

            var exception = await Assert.ThrowsAnyAsync<Exception>(
                () => db.Database.MigrateAsync());
            var sqlException = FindSqlException(exception);
            Assert.NotNull(sqlException);
            Assert.Equal(52001, sqlException!.Number);

            var applied = (await db.Database.GetAppliedMigrationsAsync()).ToArray();
            Assert.DoesNotContain(NewMigration, applied);
            Assert.Contains(PreviousMigration, applied);

            var after = await CaptureSnapshotsAsync(testConnection.ConnectionString);
            AssertRowsEqual(before.Ventas, after.Ventas);
            AssertRowsEqual(before.Pagos, after.Pagos);
            AssertRowsEqual(before.Movimientos, after.Movimientos);
            AssertRowsEqual(before.Detalles, after.Detalles);
            AssertRowsEqual(before.Precios, after.Precios);
            AssertRowsEqual(before.Lotes, after.Lotes);
            AssertRowsEqual(before.Existencias, after.Existencias);
            AssertRowsEqual(before.Comisiones, after.Comisiones);

            await using var connection = new SqlConnection(testConnection.ConnectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText =
                """
                SELECT
                    CASE WHEN OBJECT_ID(N'[Ventas].[CorreccionesFechaVenta]', N'U') IS NULL
                         THEN 0 ELSE 1 END,
                    CASE WHEN OBJECT_ID(N'[Ventas].[CorreccionesFechaVentaVentas]', N'U') IS NULL
                         THEN 0 ELSE 1 END,
                    CASE WHEN OBJECT_ID(N'[Ventas].[CorreccionesFechaVentaPagos]', N'U') IS NULL
                         THEN 0 ELSE 1 END,
                    CASE WHEN OBJECT_ID(N'[Ventas].[CorreccionesFechaVentaMovimientos]', N'U') IS NULL
                         THEN 0 ELSE 1 END;
                """;
            await using var reader = await command.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            for (var i = 0; i < 4; i++)
            {
                Assert.Equal(0, reader.GetInt32(i));
            }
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

    private static string GetBaseConnectionString() =>
        Environment.GetEnvironmentVariable(
            "PROYECTOCAFE_INTEGRATION_CONNECTION_STRING")
        ?? "Server=localhost;Database=ProyectoCafe_IntegrationTests;" +
           "Trusted_Connection=True;TrustServerCertificate=True;";

    private static HashSet<int> FindExpectedTargetVentaIds(
        IReadOnlyList<Dictionary<string, object?>> ventas)
    {
        return ventas
            .Where(v =>
                Value<int>(v, "Estado") == 1 &&
                GetDateTime(v, "FechaVenta") >= WindowStartUtc &&
                GetDateTime(v, "FechaVenta") < WindowEndExclusiveUtc &&
                GetDateTime(v, "CreadoEn") < WindowEndExclusiveUtc)
            .Select(v => Value<int>(v, "VentaId"))
            .ToHashSet();
    }

    private static Dictionary<int, DateOnly> ResolveFechaProduccionPorVenta(
        IReadOnlyList<Dictionary<string, object?>> detalles,
        IReadOnlyDictionary<int, Dictionary<string, object?>> lotes,
        HashSet<int> targetVentaIds)
    {
        var result = new Dictionary<int, DateOnly>();
        foreach (var ventaId in targetVentaIds)
        {
            var lotesVenta = detalles
                .Where(d => Value<int>(d, "VentaId") == ventaId)
                .Select(d =>
                {
                    Assert.NotNull(d["LoteCafeId"]);
                    return Value<int>(d, "LoteCafeId");
                })
                .Distinct()
                .ToArray();
            var loteId = Assert.Single(lotesVenta);
            result[ventaId] = DateOnly.FromDateTime(
                GetDateTime(lotes[loteId], "FechaProduccion"));
        }

        return result;
    }

    private static void AssertSeedCoverage(
        TableSnapshots snapshots,
        HashSet<int> targetVentaIds,
        IReadOnlyDictionary<int, DateOnly> fechaProduccionPorVenta)
    {
        Assert.Equal(
            Enumerable.Range(1001, ExpectedTargetCount).ToHashSet(),
            snapshots.Ventas
                .Where(v => targetVentaIds.Contains(Key(v, "VentaId")))
                .Select(v => Value<int>(v, "NumeroVenta"))
                .ToHashSet());

        var pagosObjetivo = snapshots.Pagos
            .Where(p => targetVentaIds.Contains(Value<int>(p, "VentaId")))
            .ToArray();
        Assert.Contains(
            pagosObjetivo,
            p =>
            {
                var ventaId = Value<int>(p, "VentaId");
                return DateOnly.FromDateTime(GetDateTime(p, "FechaPago")) <
                    fechaProduccionPorVenta[ventaId];
            });
        Assert.Contains(pagosObjetivo, p => p["AnuladoEn"] is not null);
        Assert.Contains(
            pagosObjetivo.GroupBy(p => Value<int>(p, "VentaId")),
            g => g.Count() > 1);

        var referenciasObjetivo = snapshots.Ventas
            .Where(v => targetVentaIds.Contains(Key(v, "VentaId")))
            .ToDictionary(
                v => Value<int>(v, "NumeroVenta"),
                v => Key(v, "VentaId"));
        var movimientosObjetivo = snapshots.Movimientos
            .Where(m => TryGetTargetVentaId(
                m,
                referenciasObjetivo,
                out _))
            .ToArray();
        Assert.Contains(
            movimientosObjetivo.GroupBy(m => Value<string>(m, "Referencia")),
            g => g.Count() > 1);
        Assert.Contains(
            snapshots.Movimientos,
            m =>
                !TryGetTargetVentaId(m, referenciasObjetivo, out _) &&
                m["Referencia"] is string referencia &&
                referencia.StartsWith("VENTA-", StringComparison.Ordinal) &&
                int.TryParse(referencia[6..], out var numero) &&
                referenciasObjetivo.ContainsKey(numero));

        Assert.Contains(
            snapshots.Ventas,
            v =>
                !targetVentaIds.Contains(Key(v, "VentaId")) &&
                Value<int>(v, "Estado") == 3 &&
                GetDateTime(v, "FechaVenta") >= WindowStartUtc &&
                GetDateTime(v, "FechaVenta") < WindowEndExclusiveUtc &&
                GetDateTime(v, "CreadoEn") < WindowEndExclusiveUtc);
        Assert.Contains(
            snapshots.Ventas,
            v =>
                !targetVentaIds.Contains(Key(v, "VentaId")) &&
                Value<int>(v, "Estado") == 1 &&
                GetDateTime(v, "FechaVenta") >= WindowEndExclusiveUtc &&
                GetDateTime(v, "FechaVenta") < WindowEndExclusiveUtc.AddDays(1));
    }

    private static bool TryGetTargetVentaId(
        Dictionary<string, object?> movimiento,
        IReadOnlyDictionary<int, int> idPorNumeroVentaObjetivo,
        out int ventaId)
    {
        ventaId = 0;
        if (Value<int>(movimiento, "OrigenMovimiento") != 2 ||
            Value<int>(movimiento, "TipoMovimiento") != 2 ||
            movimiento["Referencia"] is not string referencia ||
            !referencia.StartsWith("VENTA-", StringComparison.Ordinal) ||
            !int.TryParse(referencia[6..], out var numeroVenta) ||
            !idPorNumeroVentaObjetivo.TryGetValue(numeroVenta, out ventaId))
        {
            return false;
        }

        return true;
    }

    private static async Task<TableSnapshots> CaptureSnapshotsAsync(string connectionString)
    {
        return new TableSnapshots(
            await QueryRowsAsync(
                connectionString,
                "SELECT * FROM [Ventas].[Ventas] ORDER BY [VentaId];"),
            await QueryRowsAsync(
                connectionString,
                "SELECT * FROM [Ventas].[PagosVenta] ORDER BY [PagoVentaId];"),
            await QueryRowsAsync(
                connectionString,
                "SELECT * FROM [Inventario].[MovimientosLoteCafe] ORDER BY [MovimientoLoteCafeId];"),
            await QueryRowsAsync(
                connectionString,
                "SELECT * FROM [Ventas].[VentaDetalles] ORDER BY [VentaDetalleId];"),
            await QueryRowsAsync(
                connectionString,
                "SELECT * FROM [Ventas].[PreciosVenta] ORDER BY [PrecioVentaId];"),
            await QueryRowsAsync(
                connectionString,
                "SELECT * FROM [Inventario].[LotesCafeTerminado] ORDER BY [LoteCafeId];"),
            await QueryRowsAsync(
                connectionString,
                "SELECT * FROM [Inventario].[LotesCafeExistencias] ORDER BY [LoteCafeExistenciaId];"),
            await QueryRowsAsync(
                connectionString,
                "SELECT * FROM [Ventas].[ComisionesVenta] ORDER BY [ComisionVentaId];"));
    }

    private static void AssertRowsEqual(
        IReadOnlyList<Dictionary<string, object?>> before,
        IReadOnlyList<Dictionary<string, object?>> after)
    {
        Assert.Equal(before.Count, after.Count);
        Assert.Equal(
            before.Select(r => CanonicalRow(r)).ToArray(),
            after.Select(r => CanonicalRow(r)).ToArray());
    }

    private static Dictionary<int, Dictionary<string, object?>> ByKey(
        IEnumerable<Dictionary<string, object?>> rows,
        string keyColumn)
    {
        return rows.ToDictionary(r => Value<int>(r, keyColumn));
    }

    private static int Key(
        Dictionary<string, object?> row,
        string keyColumn) =>
        Value<int>(row, keyColumn);

    private static T Value<T>(
        Dictionary<string, object?> row,
        string column) =>
        (T)row[column]!;

    private static DateTime GetDateTime(
        Dictionary<string, object?> row,
        string column) =>
        (DateTime)row[column]!;

    private static DateTime? GetNullableDateTime(
        Dictionary<string, object?> row,
        string column) =>
        row[column] is DateTime value ? value : null;

    private static string CanonicalRow(
        Dictionary<string, object?> row,
        params string[] excludedColumns)
    {
        var excluded = new HashSet<string>(
            excludedColumns.Append("RowVersion"),
            StringComparer.OrdinalIgnoreCase);
        return string.Join(
            "\u001f",
            row
                .Where(kvp => !excluded.Contains(kvp.Key))
                .OrderBy(kvp => kvp.Key, StringComparer.Ordinal)
                .Select(kvp => $"{kvp.Key}={FormatValue(kvp.Value)}"));
    }

    private static string FormatValue(object? value) =>
        value switch
        {
            null => "<null>",
            DateTime dt => dt.ToString(
                "yyyy-MM-ddTHH:mm:ss.fffffff",
                CultureInfo.InvariantCulture),
            byte[] bytes => Convert.ToHexString(bytes),
            IFormattable formattable => formattable.ToString(
                null,
                CultureInfo.InvariantCulture),
            _ => value.ToString() ?? string.Empty,
        };

    private static DateTime Min(DateTime left, DateTime right) =>
        left <= right ? left : right;

    private static SqlException? FindSqlException(Exception exception)
    {
        for (Exception? current = exception;
             current is not null;
             current = current.InnerException)
        {
            if (current is SqlException sqlException)
            {
                return sqlException;
            }
        }

        return null;
    }

    private static async Task<List<Dictionary<string, object?>>> QueryRowsAsync(
        string connectionString,
        string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync();

        var rows = new List<Dictionary<string, object?>>();
        while (await reader.ReadAsync())
        {
            var row = new Dictionary<string, object?>(
                StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < reader.FieldCount; i++)
            {
                row[reader.GetName(i)] = reader.IsDBNull(i)
                    ? null
                    : reader.GetValue(i);
            }

            rows.Add(row);
        }

        return rows;
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private sealed record TableSnapshots(
        List<Dictionary<string, object?>> Ventas,
        List<Dictionary<string, object?>> Pagos,
        List<Dictionary<string, object?>> Movimientos,
        List<Dictionary<string, object?>> Detalles,
        List<Dictionary<string, object?>> Precios,
        List<Dictionary<string, object?>> Lotes,
        List<Dictionary<string, object?>> Existencias,
        List<Dictionary<string, object?>> Comisiones);

    private static string BuildSeedSql(int targetCount) =>
        $$"""
        SET NOCOUNT ON;
        DECLARE @TargetCount int = {{targetCount}};
        DECLARE @TargetLast int = 1000 + @TargetCount;

        INSERT INTO [Inventario].[PresentacionesCafe]
            ([Codigo], [Nombre], [PesoUnitarioGramos], [Estado], [CreadoEn])
        VALUES (N'FV-250', N'Café 250 g', 250, 1, SYSUTCDATETIME());
        DECLARE @PresentacionId int = SCOPE_IDENTITY();

        INSERT INTO [Inventario].[TiposCafe]
            ([Codigo], [Nombre], [Estado], [CreadoEn])
        VALUES (N'FV-GRANO', N'Grano de prueba', 1, SYSUTCDATETIME());
        DECLARE @TipoCafeId int = SCOPE_IDENTITY();

        INSERT INTO [Ventas].[PreciosVenta]
            ([Nombre], [PresentacionCafeId], [Precio], [Estado], [CreadoEn])
        VALUES (N'Precio prueba', @PresentacionId, 10000, 1, SYSUTCDATETIME());
        DECLARE @PrecioVentaId int = SCOPE_IDENTITY();

        INSERT INTO [Ventas].[Vendedores]
            ([Nombre], [Documento], [Estado], [CreadoEn])
        VALUES (N'Vendedor prueba', N'DOC-FV', 1, SYSUTCDATETIME());
        DECLARE @VendedorId int = SCOPE_IDENTITY();

        INSERT INTO [Inventario].[LotesCafeTerminado]
            ([CodigoLote], [FechaProduccion], [FechaEnvasado], [FechaVencimiento],
             [Estado], [Observacion], [EsMezcla], [CreadoEn])
        VALUES
            (N'FV-LOTE-A', '2026-11-20', '2026-11-21', '2027-02-20', 1,
             N'Lote con tope de un mes', 0, SYSUTCDATETIME()),
            (N'FV-LOTE-B', '2026-12-15', '2026-12-16', '2027-03-15', 1,
             N'Lote reciente', 0, SYSUTCDATETIME()),
            (N'FV-LOTE-C', '2026-12-27', '2026-12-28', '2027-03-27', 1,
             N'Lote produccion 27-dic', 0, SYSUTCDATETIME()),
            (N'FV-LOTE-D', '2026-12-28', '2026-12-29', '2027-03-28', 1,
             N'Lote produccion 28-dic', 0, SYSUTCDATETIME());

        INSERT INTO [Inventario].[LotesCafeExistencias]
            ([LoteCafeId], [PresentacionCafeId], [TipoCafeId],
             [CantidadPaquetes], [PesoUnitarioGramos], [CreadoEn])
        SELECT
            [LoteCafeId], @PresentacionId, @TipoCafeId, 1000, 250,
            SYSUTCDATETIME()
        FROM [Inventario].[LotesCafeTerminado]
        WHERE [CodigoLote] LIKE N'FV-LOTE-%';

        ;WITH N AS
        (
            SELECT TOP (@TargetCount)
                ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS n
            FROM sys.all_objects AS a
            CROSS JOIN sys.all_objects AS b
        )
        INSERT INTO [Ventas].[Ventas]
            ([NumeroVenta], [FechaVenta], [ClienteId], [VendedorId],
             [Estado], [EstadoEntrega],
             [CanceladoEn], [CanceladoPorUsuarioId], [MotivoCancelacion],
             [AnuladoEn], [AnuladoPorUsuarioId], [MotivoAnulacion],
             [Observacion], [Total], [CreadoEn], [ActualizadoEn])
        SELECT
            1001 + n,
            CASE
                WHEN n = 0 THEN CONVERT(datetime2(7), '2026-12-27T05:00:00', 126)
                WHEN n = 1 THEN CONVERT(datetime2(7), '2026-12-29T04:59:59.9999999', 126)
                WHEN n % 2 = 0 THEN DATEADD(
                    minute, n % 600,
                    CONVERT(datetime2(7), '2026-12-27T05:00:00', 126))
                ELSE DATEADD(
                    minute, n % 600,
                    CONVERT(datetime2(7), '2026-12-28T05:00:00', 126))
            END,
            NULL,
            @VendedorId,
            1,
            1,
            NULL, NULL, NULL, NULL, NULL, NULL,
            N'Venta objetivo ' + CAST(1001 + n AS nvarchar(20)),
            CAST(20000 + (n % 7) * 1000 AS decimal(18,2)),
            CASE
                WHEN n = 1 THEN CONVERT(datetime2(7), '2026-12-29T04:59:59', 126)
                ELSE CONVERT(datetime2(7), '2026-12-28T20:00:00', 126)
            END,
            CASE
                WHEN n % 2 = 0 THEN CONVERT(datetime2(7), '2026-12-28T22:30:00', 126)
                ELSE NULL
            END
        FROM N;

        DECLARE @Controls TABLE
        (
            NumeroVenta int NOT NULL,
            FechaVenta datetime2(7) NOT NULL,
            Estado int NOT NULL,
            CreadoEn datetime2(7) NOT NULL,
            CodigoLote nvarchar(50) NOT NULL,
            Observacion nvarchar(250) NOT NULL
        );

        INSERT INTO @Controls
            (NumeroVenta, FechaVenta, Estado, CreadoEn, CodigoLote, Observacion)
        VALUES
            (2001, CONVERT(datetime2(7), '2026-12-27T15:00:00', 126), 3,
             CONVERT(datetime2(7), '2026-12-27T16:00:00', 126), N'FV-LOTE-A',
             N'Control anulada 27-dic'),
            (2002, CONVERT(datetime2(7), '2026-12-28T15:00:00', 126), 2,
             CONVERT(datetime2(7), '2026-12-28T16:00:00', 126), N'FV-LOTE-B',
             N'Control cancelada 28-dic'),
            (2003, CONVERT(datetime2(7), '2026-12-29T05:00:00', 126), 1,
             CONVERT(datetime2(7), '2026-12-29T05:00:01', 126), N'FV-LOTE-C',
             N'Control 29-dic inicio'),
            (2004, CONVERT(datetime2(7), '2026-12-29T15:00:00', 126), 1,
             CONVERT(datetime2(7), '2026-12-29T16:00:00', 126), N'FV-LOTE-C',
             N'Control 29-dic tarde'),
            (2005, CONVERT(datetime2(7), '2026-12-28T15:00:00', 126), 1,
             CONVERT(datetime2(7), '2026-12-29T05:00:00', 126), N'FV-LOTE-B',
             N'Control registrada en el corte 29-dic'),
            (2006, CONVERT(datetime2(7), '2026-12-27T04:59:59', 126), 1,
             CONVERT(datetime2(7), '2026-12-27T05:00:00', 126), N'FV-LOTE-A',
             N'Control 26-dic Bogota'),
            (2007, CONVERT(datetime2(7), '2026-12-20T15:00:00', 126), 1,
             CONVERT(datetime2(7), '2026-12-20T16:00:00', 126), N'FV-LOTE-A',
             N'Control ajeno diciembre'),
            (2008, CONVERT(datetime2(7), '2027-01-05T15:00:00', 126), 1,
             CONVERT(datetime2(7), '2027-01-05T16:00:00', 126), N'FV-LOTE-A',
             N'Control enero'),
            (2009, CONVERT(datetime2(7), '2026-12-28T04:59:59', 126), 3,
             CONVERT(datetime2(7), '2026-12-28T05:00:00', 126), N'FV-LOTE-B',
             N'Control anulada madrugada'),
            (2010, CONVERT(datetime2(7), '2026-12-28T15:00:00', 126), 1,
             CONVERT(datetime2(7), '2026-12-30T01:00:00', 126), N'FV-LOTE-B',
             N'Control creada despues del 29-dic');

        INSERT INTO [Ventas].[Ventas]
            ([NumeroVenta], [FechaVenta], [ClienteId], [VendedorId],
             [Estado], [EstadoEntrega],
             [CanceladoEn], [CanceladoPorUsuarioId], [MotivoCancelacion],
             [AnuladoEn], [AnuladoPorUsuarioId], [MotivoAnulacion],
             [Observacion], [Total], [CreadoEn], [ActualizadoEn])
        SELECT
            c.NumeroVenta,
            c.FechaVenta,
            NULL,
            @VendedorId,
            c.Estado,
            1,
            CASE WHEN c.Estado = 2
                THEN CONVERT(datetime2(7), '2026-12-28T16:30:00', 126)
                ELSE NULL END,
            NULL,
            CASE WHEN c.Estado = 2 THEN N'Cancelada de control' ELSE NULL END,
            CASE WHEN c.Estado = 3
                THEN CONVERT(datetime2(7), '2026-12-28T17:00:00', 126)
                ELSE NULL END,
            NULL,
            CASE WHEN c.Estado = 3 THEN N'Anulada de control' ELSE NULL END,
            c.Observacion,
            CAST(25000 AS decimal(18,2)),
            c.CreadoEn,
            CASE WHEN c.NumeroVenta % 2 = 1
                THEN CONVERT(datetime2(7), '2026-12-28T22:30:00', 126)
                ELSE NULL END
        FROM @Controls AS c;

        INSERT INTO [Ventas].[VentaDetalles]
            ([VentaId], [PresentacionCafeId], [TipoCafeId], [PrecioVentaId],
             [LoteCafeId], [CantidadPaquetes], [PrecioUnitario], [Subtotal],
             [DescuentoMonto], [DescuentoPorcentaje],
             [EsObsequio], [MotivoObsequio], [PrecioReferenciaUnitario],
             [CostoUnitarioMateriaPrimaAplicado], [CostoUnitarioProduccionAplicado],
             [CostoMateriaPrimaTotalAplicado], [CostoProduccionTotalAplicado],
             [TipoCosteoAplicado], [CreadoEn])
        SELECT
            v.VentaId,
            @PresentacionId,
            @TipoCafeId,
            @PrecioVentaId,
            l.LoteCafeId,
            1 + ((v.NumeroVenta - 1001) % 3),
            CAST(10000 + ((v.NumeroVenta - 1001) % 3) * 1000 AS decimal(18,2)),
            CAST(
                (1 + ((v.NumeroVenta - 1001) % 3)) *
                (10000 + ((v.NumeroVenta - 1001) % 3) * 1000)
                AS decimal(18,2)),
            CASE WHEN (v.NumeroVenta - 1001) % 6 = 0
                THEN CAST(500 AS decimal(18,2))
                ELSE CAST(0 AS decimal(18,2)) END,
            CASE WHEN (v.NumeroVenta - 1001) % 6 = 0
                THEN CAST(5.0000 AS decimal(9,4))
                ELSE NULL END,
            CAST(0 AS bit),
            NULL,
            CAST(
                10000 + ((v.NumeroVenta - 1001) % 3) * 1000 + 1000
                AS decimal(18,2)),
            CAST(3000.123456 AS decimal(18,6)),
            CAST(2000.654321 AS decimal(18,6)),
            CAST(3000.12 AS decimal(18,2)),
            CAST(2000.65 AS decimal(18,2)),
            2,
            v.CreadoEn
        FROM [Ventas].[Ventas] AS v
        INNER JOIN [Inventario].[LotesCafeTerminado] AS l
            ON l.CodigoLote =
                CASE (v.NumeroVenta - 1001) % 4
                    WHEN 0 THEN N'FV-LOTE-A'
                    WHEN 1 THEN N'FV-LOTE-B'
                    WHEN 2 THEN N'FV-LOTE-C'
                    ELSE N'FV-LOTE-D'
                END
        WHERE v.NumeroVenta BETWEEN 1001 AND @TargetLast;

        INSERT INTO [Ventas].[VentaDetalles]
            ([VentaId], [PresentacionCafeId], [TipoCafeId], [PrecioVentaId],
             [LoteCafeId], [CantidadPaquetes], [PrecioUnitario], [Subtotal],
             [DescuentoMonto], [DescuentoPorcentaje],
             [EsObsequio], [MotivoObsequio], [PrecioReferenciaUnitario],
             [CostoUnitarioMateriaPrimaAplicado], [CostoUnitarioProduccionAplicado],
             [CostoMateriaPrimaTotalAplicado], [CostoProduccionTotalAplicado],
             [TipoCosteoAplicado], [CreadoEn])
        SELECT
            v.VentaId, @PresentacionId, @TipoCafeId, @PrecioVentaId,
            d.LoteCafeId, 1, CAST(4500 AS decimal(18,2)),
            CAST(4500 AS decimal(18,2)),
            CAST(500 AS decimal(18,2)), CAST(10.0000 AS decimal(9,4)),
            CAST(0 AS bit), NULL, CAST(5000 AS decimal(18,2)),
            CAST(3100.111111 AS decimal(18,6)),
            CAST(2100.222222 AS decimal(18,6)),
            CAST(3100.11 AS decimal(18,2)),
            CAST(2100.22 AS decimal(18,2)),
            2, v.CreadoEn
        FROM [Ventas].[Ventas] AS v
        CROSS APPLY
        (
            SELECT TOP (1) d.LoteCafeId
            FROM [Ventas].[VentaDetalles] AS d
            WHERE d.VentaId = v.VentaId
            ORDER BY d.VentaDetalleId
        ) AS d
        WHERE v.NumeroVenta BETWEEN 1001 AND @TargetLast
          AND (v.NumeroVenta - 1001) % 11 = 0;

        INSERT INTO [Ventas].[VentaDetalles]
            ([VentaId], [PresentacionCafeId], [TipoCafeId], [PrecioVentaId],
             [LoteCafeId], [CantidadPaquetes], [PrecioUnitario], [Subtotal],
             [DescuentoMonto], [DescuentoPorcentaje],
             [EsObsequio], [MotivoObsequio], [PrecioReferenciaUnitario],
             [CostoUnitarioMateriaPrimaAplicado], [CostoUnitarioProduccionAplicado],
             [CostoMateriaPrimaTotalAplicado], [CostoProduccionTotalAplicado],
             [TipoCosteoAplicado], [CreadoEn])
        SELECT
            v.VentaId, @PresentacionId, @TipoCafeId, @PrecioVentaId,
            d.LoteCafeId, 1, CAST(0 AS decimal(18,2)),
            CAST(0 AS decimal(18,2)),
            CAST(0 AS decimal(18,2)), NULL,
            CAST(1 AS bit), N'Muestra de prueba', CAST(9000 AS decimal(18,2)),
            NULL, NULL, NULL, NULL,
            3, v.CreadoEn
        FROM [Ventas].[Ventas] AS v
        CROSS APPLY
        (
            SELECT TOP (1) d.LoteCafeId
            FROM [Ventas].[VentaDetalles] AS d
            WHERE d.VentaId = v.VentaId
            ORDER BY d.VentaDetalleId
        ) AS d
        WHERE v.NumeroVenta BETWEEN 1001 AND @TargetLast
          AND (v.NumeroVenta - 1001) % 13 = 0;

        INSERT INTO [Ventas].[VentaDetalles]
            ([VentaId], [PresentacionCafeId], [TipoCafeId], [PrecioVentaId],
             [LoteCafeId], [CantidadPaquetes], [PrecioUnitario], [Subtotal],
             [DescuentoMonto], [DescuentoPorcentaje],
             [EsObsequio], [MotivoObsequio], [PrecioReferenciaUnitario],
             [CostoUnitarioMateriaPrimaAplicado], [CostoUnitarioProduccionAplicado],
             [CostoMateriaPrimaTotalAplicado], [CostoProduccionTotalAplicado],
             [TipoCosteoAplicado], [CreadoEn])
        SELECT
            v.VentaId, @PresentacionId, @TipoCafeId, @PrecioVentaId,
            l.LoteCafeId, 1, CAST(10000 AS decimal(18,2)),
            CAST(10000 AS decimal(18,2)),
            CAST(0 AS decimal(18,2)), NULL,
            CAST(0 AS bit), NULL, CAST(11000 AS decimal(18,2)),
            CAST(3000.123456 AS decimal(18,6)),
            CAST(2000.654321 AS decimal(18,6)),
            CAST(3000.12 AS decimal(18,2)),
            CAST(2000.65 AS decimal(18,2)),
            2, v.CreadoEn
        FROM [Ventas].[Ventas] AS v
        INNER JOIN @Controls AS c
            ON c.NumeroVenta = v.NumeroVenta
        INNER JOIN [Inventario].[LotesCafeTerminado] AS l
            ON l.CodigoLote = c.CodigoLote;

        INSERT INTO [Ventas].[PagosVenta]
            ([VentaId], [Monto], [FechaPago], [MetodoPago], [Referencia],
             [UsuarioId], [CreadoEn], [AnuladoEn], [AnuladoPorUsuarioId],
             [MotivoAnulacion])
        SELECT
            v.VentaId,
            CAST(100 + ((v.NumeroVenta - 1001) % 4) * 10 AS decimal(18,2)),
            CASE
                WHEN (v.NumeroVenta - 1001) % 4 = 0
                    THEN CONVERT(date, '2026-11-01', 23)
                WHEN (v.NumeroVenta - 1001) % 4 = 1
                    THEN CONVERT(date, '2026-12-01', 23)
                ELSE CONVERT(date, DATEADD(hour, -5, v.FechaVenta))
            END,
            CASE WHEN v.NumeroVenta % 3 = 0
                THEN N'Transferencia' ELSE N'Efectivo' END,
            N'REF-' + CAST(v.NumeroVenta AS nvarchar(20)) + N'-1',
            NULL,
            DATEADD(hour, 2, v.CreadoEn),
            NULL, NULL, NULL
        FROM [Ventas].[Ventas] AS v
        WHERE v.NumeroVenta BETWEEN 1001 AND @TargetLast;

        INSERT INTO [Ventas].[PagosVenta]
            ([VentaId], [Monto], [FechaPago], [MetodoPago], [Referencia],
             [UsuarioId], [CreadoEn], [AnuladoEn], [AnuladoPorUsuarioId],
             [MotivoAnulacion])
        SELECT
            v.VentaId,
            CAST(50 AS decimal(18,2)),
            CASE WHEN (v.NumeroVenta - 1001) % 4 = 0
                THEN CONVERT(date, '2026-10-15', 23)
                ELSE CONVERT(date, '2026-12-26', 23) END,
            N'Tarjeta',
            N'REF-' + CAST(v.NumeroVenta AS nvarchar(20)) + N'-ANUL',
            NULL,
            DATEADD(hour, 3, v.CreadoEn),
            CONVERT(datetime2(7), '2026-12-28T18:00:00', 126),
            NULL,
            N'Pago duplicado anulado'
        FROM [Ventas].[Ventas] AS v
        WHERE v.NumeroVenta BETWEEN 1001 AND @TargetLast
          AND (v.NumeroVenta - 1001) % 5 = 0;

        INSERT INTO [Ventas].[PagosVenta]
            ([VentaId], [Monto], [FechaPago], [MetodoPago], [Referencia],
             [UsuarioId], [CreadoEn], [AnuladoEn], [AnuladoPorUsuarioId],
             [MotivoAnulacion])
        SELECT
            v.VentaId,
            CAST(25 AS decimal(18,2)),
            CONVERT(date, DATEADD(hour, -5, v.FechaVenta)),
            N'Efectivo',
            N'REF-' + CAST(v.NumeroVenta AS nvarchar(20)) + N'-2',
            NULL,
            DATEADD(hour, 4, v.CreadoEn),
            NULL, NULL, NULL
        FROM [Ventas].[Ventas] AS v
        WHERE v.NumeroVenta BETWEEN 1001 AND @TargetLast
          AND (v.NumeroVenta - 1001) % 7 = 0;

        INSERT INTO [Ventas].[PagosVenta]
            ([VentaId], [Monto], [FechaPago], [MetodoPago], [Referencia],
             [UsuarioId], [CreadoEn], [AnuladoEn], [AnuladoPorUsuarioId],
             [MotivoAnulacion])
        SELECT
            v.VentaId,
            CAST(120 AS decimal(18,2)),
            CONVERT(date, DATEADD(hour, -5, v.FechaVenta)),
            N'Efectivo',
            N'REF-CTRL-' + CAST(v.NumeroVenta AS nvarchar(20)),
            NULL,
            DATEADD(hour, 1, v.CreadoEn),
            NULL, NULL, NULL
        FROM [Ventas].[Ventas] AS v
        INNER JOIN @Controls AS c ON c.NumeroVenta = v.NumeroVenta;

        INSERT INTO [Ventas].[PagosVenta]
            ([VentaId], [Monto], [FechaPago], [MetodoPago], [Referencia],
             [UsuarioId], [CreadoEn], [AnuladoEn], [AnuladoPorUsuarioId],
             [MotivoAnulacion])
        SELECT
            v.VentaId,
            CAST(30 AS decimal(18,2)),
            CONVERT(date, '2026-12-27', 23),
            N'Tarjeta',
            N'REF-CTRL-2002-ANUL',
            NULL,
            CONVERT(datetime2(7), '2026-12-28T10:00:00', 126),
            CONVERT(datetime2(7), '2026-12-28T18:00:00', 126),
            NULL,
            N'Pago anulado de control'
        FROM [Ventas].[Ventas] AS v
        WHERE v.NumeroVenta = 2002;

        INSERT INTO [Inventario].[MovimientosLoteCafe]
            ([LoteCafeExistenciaId], [TipoMovimiento], [OrigenMovimiento],
             [CantidadPaquetes], [PesoNetoKg], [FechaMovimiento],
             [Referencia], [Observacion], [UsuarioId], [CreadoEn])
        SELECT
            e.LoteCafeExistenciaId,
            2,
            2,
            1,
            CAST(0.250 AS decimal(18,3)),
            v.FechaVenta,
            N'VENTA-' + CAST(v.NumeroVenta AS nvarchar(20)),
            N'Salida venta ' + CAST(v.NumeroVenta AS nvarchar(20)),
            NULL,
            v.CreadoEn
        FROM [Ventas].[Ventas] AS v
        CROSS APPLY
        (
            SELECT TOP (1) d.LoteCafeId
            FROM [Ventas].[VentaDetalles] AS d
            WHERE d.VentaId = v.VentaId
            ORDER BY d.VentaDetalleId
        ) AS d
        INNER JOIN [Inventario].[LotesCafeExistencias] AS e
            ON e.LoteCafeId = d.LoteCafeId
        WHERE v.NumeroVenta BETWEEN 1001 AND @TargetLast;

        INSERT INTO [Inventario].[MovimientosLoteCafe]
            ([LoteCafeExistenciaId], [TipoMovimiento], [OrigenMovimiento],
             [CantidadPaquetes], [PesoNetoKg], [FechaMovimiento],
             [Referencia], [Observacion], [UsuarioId], [CreadoEn])
        SELECT
            e.LoteCafeExistenciaId,
            2,
            2,
            1,
            CAST(0.500 AS decimal(18,3)),
            v.FechaVenta,
            N'VENTA-' + CAST(v.NumeroVenta AS nvarchar(20)),
            N'Segunda salida venta ' + CAST(v.NumeroVenta AS nvarchar(20)),
            NULL,
            v.CreadoEn
        FROM [Ventas].[Ventas] AS v
        CROSS APPLY
        (
            SELECT TOP (1) d.LoteCafeId
            FROM [Ventas].[VentaDetalles] AS d
            WHERE d.VentaId = v.VentaId
            ORDER BY d.VentaDetalleId
        ) AS d
        INNER JOIN [Inventario].[LotesCafeExistencias] AS e
            ON e.LoteCafeId = d.LoteCafeId
        WHERE v.NumeroVenta BETWEEN 1001 AND @TargetLast
          AND (v.NumeroVenta - 1001) % 6 = 0;

        INSERT INTO [Inventario].[MovimientosLoteCafe]
            ([LoteCafeExistenciaId], [TipoMovimiento], [OrigenMovimiento],
             [CantidadPaquetes], [PesoNetoKg], [FechaMovimiento],
             [Referencia], [Observacion], [UsuarioId], [CreadoEn])
        SELECT
            e.LoteCafeExistenciaId,
            1,
            3,
            1,
            CAST(0.250 AS decimal(18,3)),
            DATEADD(day, 1, v.FechaVenta),
            N'VENTA-' + CAST(v.NumeroVenta AS nvarchar(20)),
            N'Reversa por cancelacion de control',
            NULL,
            v.CreadoEn
        FROM [Ventas].[Ventas] AS v
        CROSS APPLY
        (
            SELECT TOP (1) d.LoteCafeId
            FROM [Ventas].[VentaDetalles] AS d
            WHERE d.VentaId = v.VentaId
            ORDER BY d.VentaDetalleId
        ) AS d
        INNER JOIN [Inventario].[LotesCafeExistencias] AS e
            ON e.LoteCafeId = d.LoteCafeId
        WHERE v.NumeroVenta BETWEEN 1001 AND @TargetLast
          AND (v.NumeroVenta - 1001) % 8 = 0;

        INSERT INTO [Inventario].[MovimientosLoteCafe]
            ([LoteCafeExistenciaId], [TipoMovimiento], [OrigenMovimiento],
             [CantidadPaquetes], [PesoNetoKg], [FechaMovimiento],
             [Referencia], [Observacion], [UsuarioId], [CreadoEn])
        SELECT
            e.LoteCafeExistenciaId,
            1,
            4,
            1,
            CAST(0.250 AS decimal(18,3)),
            DATEADD(day, 2, v.FechaVenta),
            N'VENTA-' + CAST(v.NumeroVenta AS nvarchar(20)),
            N'Reversa por anulacion de control',
            NULL,
            v.CreadoEn
        FROM [Ventas].[Ventas] AS v
        CROSS APPLY
        (
            SELECT TOP (1) d.LoteCafeId
            FROM [Ventas].[VentaDetalles] AS d
            WHERE d.VentaId = v.VentaId
            ORDER BY d.VentaDetalleId
        ) AS d
        INNER JOIN [Inventario].[LotesCafeExistencias] AS e
            ON e.LoteCafeId = d.LoteCafeId
        WHERE v.NumeroVenta BETWEEN 1001 AND @TargetLast
          AND (v.NumeroVenta - 1001) % 9 = 0;

        INSERT INTO [Inventario].[MovimientosLoteCafe]
            ([LoteCafeExistenciaId], [TipoMovimiento], [OrigenMovimiento],
             [CantidadPaquetes], [PesoNetoKg], [FechaMovimiento],
             [Referencia], [Observacion], [UsuarioId], [CreadoEn])
        SELECT TOP (1)
            e.LoteCafeExistenciaId,
            2,
            2,
            1,
            CAST(0.250 AS decimal(18,3)),
            CONVERT(datetime2(7), '2026-12-28T12:00:00', 126),
            N'AJUSTE-MANUAL-FV',
            N'Movimiento ajeno a ventas objetivo',
            NULL,
            SYSUTCDATETIME()
        FROM [Inventario].[LotesCafeExistencias] AS e
        INNER JOIN [Inventario].[LotesCafeTerminado] AS l
            ON l.LoteCafeId = e.LoteCafeId
        WHERE l.CodigoLote = N'FV-LOTE-A';

        INSERT INTO [Inventario].[MovimientosLoteCafe]
            ([LoteCafeExistenciaId], [TipoMovimiento], [OrigenMovimiento],
             [CantidadPaquetes], [PesoNetoKg], [FechaMovimiento],
             [Referencia], [Observacion], [UsuarioId], [CreadoEn])
        SELECT
            e.LoteCafeExistenciaId,
            2,
            2,
            1,
            CAST(0.250 AS decimal(18,3)),
            v.FechaVenta,
            N'VENTA-' + CAST(v.NumeroVenta AS nvarchar(20)),
            N'Salida venta control',
            NULL,
            v.CreadoEn
        FROM [Ventas].[Ventas] AS v
        INNER JOIN @Controls AS c ON c.NumeroVenta = v.NumeroVenta
        INNER JOIN [Inventario].[LotesCafeTerminado] AS l
            ON l.CodigoLote = c.CodigoLote
        INNER JOIN [Inventario].[LotesCafeExistencias] AS e
            ON e.LoteCafeId = l.LoteCafeId;

        INSERT INTO [Ventas].[ComisionesVenta]
            ([VentaId], [VendedorId], [ReglaComisionId],
             [VendedorNombreAplicado], [ModalidadAplicada], [ValorAplicado],
             [BaseCalculo], [Monto], [EstadoComision], [FechaCalculo],
             [FechaPago], [ReferenciaPago], [AnuladaEn], [MotivoAnulacion],
             [UsuarioId], [Observacion], [CreadoEn], [ActualizadoEn])
        SELECT
            v.VentaId,
            @VendedorId,
            NULL,
            N'Vendedor prueba',
            1,
            CAST(5 AS decimal(18,4)),
            v.Total,
            CAST(v.Total * 0.05 AS decimal(18,2)),
            1,
            v.CreadoEn,
            CASE WHEN (v.NumeroVenta - 1001) % 5 = 0
                THEN CONVERT(date, '2026-12-28', 23)
                ELSE NULL END,
            CASE WHEN (v.NumeroVenta - 1001) % 5 = 0
                THEN N'PAGO-COM-' + CAST(v.NumeroVenta AS nvarchar(20))
                ELSE NULL END,
            NULL,
            NULL,
            NULL,
            N'Comision venta objetivo',
            v.CreadoEn,
            NULL
        FROM [Ventas].[Ventas] AS v
        WHERE v.NumeroVenta BETWEEN 1001 AND @TargetLast;

        INSERT INTO [Ventas].[ComisionesVenta]
            ([VentaId], [VendedorId], [ReglaComisionId],
             [VendedorNombreAplicado], [ModalidadAplicada], [ValorAplicado],
             [BaseCalculo], [Monto], [EstadoComision], [FechaCalculo],
             [FechaPago], [ReferenciaPago], [AnuladaEn], [MotivoAnulacion],
             [UsuarioId], [Observacion], [CreadoEn], [ActualizadoEn])
        SELECT
            v.VentaId,
            @VendedorId,
            NULL,
            N'Vendedor prueba',
            2,
            CAST(1000 AS decimal(18,4)),
            v.Total,
            CAST(1000 AS decimal(18,2)),
            CASE WHEN v.Estado = 3 THEN 3 ELSE 1 END,
            v.CreadoEn,
            NULL,
            NULL,
            CASE WHEN v.Estado = 3
                THEN CONVERT(datetime2(7), '2026-12-28T18:00:00', 126)
                ELSE NULL END,
            CASE WHEN v.Estado = 3 THEN N'Comision anulada de control' ELSE NULL END,
            NULL,
            N'Comision venta control',
            v.CreadoEn,
            NULL
        FROM [Ventas].[Ventas] AS v
        INNER JOIN @Controls AS c ON c.NumeroVenta = v.NumeroVenta;
        """;
}
