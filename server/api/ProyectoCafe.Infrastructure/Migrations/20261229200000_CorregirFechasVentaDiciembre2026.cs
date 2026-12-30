using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <summary>
    /// Corrección histórica de las 237 ventas activas registradas con fechas de
    /// negocio 27/28-dic-2026 en America/Bogota y CreadoEn anterior al
    /// 29-dic-2026 00:00 (05:00 UTC). Reasigna una FechaVenta aleatoria uniforme
    /// entre 00:00 Bogotá de la FechaProduccion del lote y el mínimo entre
    /// +1 mes calendario y el instante actual, y arrastra la fecha de negocio a
    /// pagos y movimientos de salida de venta. Registra los valores anteriores y
    /// nuevos por lote de corrección para una reversión exacta.
    /// </summary>
    public partial class CorregirFechasVentaDiciembre2026 : Migration
    {
        private const string NombreMigracion =
            "20261229200000_CorregirFechasVentaDiciembre2026";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                $$"""
                SET NOCOUNT ON;

                DECLARE @StartedTran bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
                IF @StartedTran = 1
                    BEGIN TRANSACTION;
                ELSE
                    SAVE TRANSACTION CorreccionFechasVenta20261229;

                BEGIN TRY
                    DECLARE @Migracion nvarchar(150) = N'{{NombreMigracion}}';
                    DECLARE @VentasEsperadas int = 237;
                    DECLARE @Ahora datetime2(7) = SYSUTCDATETIME();
                    DECLARE @VentasSeleccionadas int;
                    DECLARE @VentasSinLote int;
                    DECLARE @VentasConMultiplesLotes int;
                    DECLARE @VentasConDetalleSinLote int;
                    DECLARE @PagosEsperados int;
                    DECLARE @MovimientosEsperados int;
                    DECLARE @LoteCorreccion uniqueidentifier = NEWID();
                    DECLARE @CorreccionId int;

                    IF OBJECT_ID(N'tempdb..#VentasCorreccion', N'U') IS NOT NULL
                        DROP TABLE #VentasCorreccion;

                    CREATE TABLE #VentasCorreccion
                    (
                        VentaId int NOT NULL PRIMARY KEY,
                        NumeroVenta int NOT NULL,
                        FechaVentaAnterior datetime2(7) NOT NULL,
                        ActualizadoEnAnterior datetime2(7) NULL,
                        FechaProduccion date NULL,
                        FechaMinima datetime2(7) NULL,
                        FechaMaxima datetime2(7) NULL,
                        TotalMicros bigint NULL,
                        OffsetMicros bigint NULL,
                        FechaVentaNueva datetime2(7) NULL,
                        FechaPagoNueva date NULL
                    );

                    INSERT INTO #VentasCorreccion
                        (VentaId, NumeroVenta, FechaVentaAnterior, ActualizadoEnAnterior)
                    SELECT
                        v.[VentaId],
                        v.[NumeroVenta],
                        v.[FechaVenta],
                        v.[ActualizadoEn]
                    FROM [Ventas].[Ventas] AS v WITH (UPDLOCK, HOLDLOCK)
                    WHERE v.[Estado] = 1
                      AND v.[FechaVenta] >= CONVERT(datetime2(7), '2026-12-27T05:00:00', 126)
                      AND v.[FechaVenta] < CONVERT(datetime2(7), '2026-12-29T05:00:00', 126)
                      AND v.[CreadoEn] < CONVERT(datetime2(7), '2026-12-29T05:00:00', 126);

                    SET @VentasSeleccionadas = @@ROWCOUNT;

                    IF @VentasSeleccionadas <> 0 AND @VentasSeleccionadas <> @VentasEsperadas
                        BEGIN
                            THROW 52001, N'La corrección de fechas de venta esperaba exactamente 237 ventas activas de negocio 27/28-dic-2026 registradas antes del 29-dic-2026 00:00 Bogotá.', 1;
                        END;

                    SELECT @VentasSinLote = COUNT(*)
                    FROM #VentasCorreccion AS s
                    WHERE NOT EXISTS
                    (
                        SELECT 1
                        FROM [Ventas].[VentaDetalles] AS d
                        WHERE d.[VentaId] = s.[VentaId]
                          AND d.[LoteCafeId] IS NOT NULL
                    );

                    SELECT @VentasConMultiplesLotes = COUNT(*)
                    FROM #VentasCorreccion AS s
                    WHERE
                    (
                        SELECT COUNT(DISTINCT d.[LoteCafeId])
                        FROM [Ventas].[VentaDetalles] AS d
                        WHERE d.[VentaId] = s.[VentaId]
                          AND d.[LoteCafeId] IS NOT NULL
                    ) > 1;

                    SELECT @VentasConDetalleSinLote = COUNT(*)
                    FROM #VentasCorreccion AS s
                    WHERE EXISTS
                    (
                        SELECT 1
                        FROM [Ventas].[VentaDetalles] AS d
                        WHERE d.[VentaId] = s.[VentaId]
                          AND d.[LoteCafeId] IS NULL
                    );

                    IF @VentasSinLote > 0
                       OR @VentasConMultiplesLotes > 0
                       OR @VentasConDetalleSinLote > 0
                        BEGIN
                            THROW 52002, N'Cada venta seleccionada debe tener exactamente un lote asociado en sus detalles; hay ventas sin lote o con más de un lote.', 1;
                        END;

                    UPDATE s
                    SET
                        s.[FechaProduccion] = l.[FechaProduccion]
                    FROM #VentasCorreccion AS s
                    INNER JOIN
                    (
                        SELECT
                            d.[VentaId],
                            MIN(d.[LoteCafeId]) AS [LoteCafeId]
                        FROM [Ventas].[VentaDetalles] AS d
                        WHERE d.[LoteCafeId] IS NOT NULL
                        GROUP BY d.[VentaId]
                    ) AS loteVenta
                        ON loteVenta.[VentaId] = s.[VentaId]
                    INNER JOIN [Inventario].[LotesCafeTerminado] AS l
                        ON l.[LoteCafeId] = loteVenta.[LoteCafeId];

                    IF @@ROWCOUNT <> @VentasSeleccionadas
                        BEGIN
                            THROW 52003, N'No se pudo resolver el lote y la fecha de producción de todas las ventas seleccionadas.', 1;
                        END;

                    UPDATE #VentasCorreccion
                    SET [FechaMinima] = DATEADD(hour, 5, CAST([FechaProduccion] AS datetime2(7)));

                    UPDATE #VentasCorreccion
                    SET
                        [FechaMaxima] =
                            CASE
                                WHEN DATEADD(month, 1, [FechaMinima]) < @Ahora
                                    THEN DATEADD(month, 1, [FechaMinima])
                                ELSE @Ahora
                            END;

                    UPDATE #VentasCorreccion
                    SET [TotalMicros] = DATEDIFF_BIG(microsecond, [FechaMinima], [FechaMaxima]);

                    IF EXISTS
                    (
                        SELECT 1
                        FROM #VentasCorreccion
                        WHERE [TotalMicros] IS NULL OR [TotalMicros] < 0
                    )
                        BEGIN
                            THROW 52004, N'El rango de fechas aleatorias de al menos una venta es inválido: la fecha mínima supera el instante actual.', 1;
                        END;

                    UPDATE #VentasCorreccion
                    SET [OffsetMicros] = CAST(
                        FLOOR(
                            RAND(CHECKSUM(NEWID())) *
                            (CAST([TotalMicros] AS float) + 1.0)) AS bigint);

                    UPDATE #VentasCorreccion
                    SET [FechaVentaNueva] = DATEADD(
                        microsecond,
                        CAST([OffsetMicros] % 1000000 AS int),
                        DATEADD(
                            second,
                            CAST([OffsetMicros] / 1000000 AS int),
                            [FechaMinima]));

                    UPDATE #VentasCorreccion
                    SET [FechaPagoNueva] = CAST(
                        DATEADD(hour, -5, [FechaVentaNueva]) AS date);

                    IF EXISTS
                    (
                        SELECT 1
                        FROM #VentasCorreccion
                        WHERE [FechaVentaNueva] IS NULL
                           OR [FechaVentaNueva] < [FechaMinima]
                           OR [FechaVentaNueva] > [FechaMaxima]
                           OR [FechaVentaNueva] > @Ahora
                    )
                        BEGIN
                            THROW 52005, N'La fecha aleatoria asignada quedó fuera del rango permitido o superó el instante actual.', 1;
                        END;

                    SELECT @PagosEsperados = COUNT(*)
                    FROM [Ventas].[PagosVenta] AS p
                    INNER JOIN #VentasCorreccion AS s
                        ON s.[VentaId] = p.[VentaId];

                    SELECT @MovimientosEsperados = COUNT(*)
                    FROM [Inventario].[MovimientosLoteCafe] AS m
                    INNER JOIN #VentasCorreccion AS s
                        ON m.[Referencia] = N'VENTA-' + CAST(s.[NumeroVenta] AS nvarchar(20))
                    WHERE m.[OrigenMovimiento] = 2
                      AND m.[TipoMovimiento] = 2;

                    IF OBJECT_ID(N'[Ventas].[CorreccionesFechaVenta]', N'U') IS NULL
                    BEGIN
                        CREATE TABLE [Ventas].[CorreccionesFechaVenta]
                        (
                            [CorreccionFechaVentaId] int IDENTITY(1, 1) NOT NULL,
                            [LoteCorreccion] uniqueidentifier NOT NULL,
                            [Migracion] nvarchar(150) NOT NULL,
                            [EjecutadoEnUtc] datetime2(7) NOT NULL,
                            [RevertidoEnUtc] datetime2(7) NULL,
                            [VentasActualizadas] int NOT NULL,
                            [PagosActualizados] int NOT NULL,
                            [MovimientosActualizados] int NOT NULL,
                            CONSTRAINT [PK_Ventas_CorreccionesFechaVenta]
                                PRIMARY KEY ([CorreccionFechaVentaId]),
                            CONSTRAINT [UQ_Ventas_CorreccionesFechaVenta_Lote]
                                UNIQUE ([LoteCorreccion])
                        );
                    END;

                    IF OBJECT_ID(N'[Ventas].[CorreccionesFechaVentaVentas]', N'U') IS NULL
                    BEGIN
                        CREATE TABLE [Ventas].[CorreccionesFechaVentaVentas]
                        (
                            [CorreccionFechaVentaVentaId] bigint IDENTITY(1, 1) NOT NULL,
                            [CorreccionFechaVentaId] int NOT NULL,
                            [LoteCorreccion] uniqueidentifier NOT NULL,
                            [VentaId] int NOT NULL,
                            [FechaVentaAnterior] datetime2(7) NOT NULL,
                            [FechaVentaNueva] datetime2(7) NOT NULL,
                            [ActualizadoEnAnterior] datetime2(7) NULL,
                            [ActualizadoEnNuevo] datetime2(7) NOT NULL,
                            CONSTRAINT [PK_Ventas_CorreccionesFechaVentaVentas]
                                PRIMARY KEY ([CorreccionFechaVentaVentaId]),
                            CONSTRAINT [FK_Ventas_CorreccionesFechaVentaVentas_Correccion]
                                FOREIGN KEY ([CorreccionFechaVentaId])
                                REFERENCES [Ventas].[CorreccionesFechaVenta] ([CorreccionFechaVentaId])
                        );

                        CREATE INDEX [IX_Ventas_CorreccionesFechaVentaVentas_Correccion]
                            ON [Ventas].[CorreccionesFechaVentaVentas] ([CorreccionFechaVentaId]);
                    END;

                    IF OBJECT_ID(N'[Ventas].[CorreccionesFechaVentaPagos]', N'U') IS NULL
                    BEGIN
                        CREATE TABLE [Ventas].[CorreccionesFechaVentaPagos]
                        (
                            [CorreccionFechaVentaPagoId] bigint IDENTITY(1, 1) NOT NULL,
                            [CorreccionFechaVentaId] int NOT NULL,
                            [LoteCorreccion] uniqueidentifier NOT NULL,
                            [PagoVentaId] int NOT NULL,
                            [VentaId] int NOT NULL,
                            [FechaPagoAnterior] date NOT NULL,
                            [FechaPagoNueva] date NOT NULL,
                            CONSTRAINT [PK_Ventas_CorreccionesFechaVentaPagos]
                                PRIMARY KEY ([CorreccionFechaVentaPagoId]),
                            CONSTRAINT [FK_Ventas_CorreccionesFechaVentaPagos_Correccion]
                                FOREIGN KEY ([CorreccionFechaVentaId])
                                REFERENCES [Ventas].[CorreccionesFechaVenta] ([CorreccionFechaVentaId])
                        );

                        CREATE INDEX [IX_Ventas_CorreccionesFechaVentaPagos_Correccion]
                            ON [Ventas].[CorreccionesFechaVentaPagos] ([CorreccionFechaVentaId]);
                    END;

                    IF OBJECT_ID(N'[Ventas].[CorreccionesFechaVentaMovimientos]', N'U') IS NULL
                    BEGIN
                        CREATE TABLE [Ventas].[CorreccionesFechaVentaMovimientos]
                        (
                            [CorreccionFechaVentaMovimientoId] bigint IDENTITY(1, 1) NOT NULL,
                            [CorreccionFechaVentaId] int NOT NULL,
                            [LoteCorreccion] uniqueidentifier NOT NULL,
                            [MovimientoLoteCafeId] int NOT NULL,
                            [VentaId] int NOT NULL,
                            [Referencia] nvarchar(100) NULL,
                            [FechaMovimientoAnterior] datetime2(7) NOT NULL,
                            [FechaMovimientoNueva] datetime2(7) NOT NULL,
                            CONSTRAINT [PK_Ventas_CorreccionesFechaVentaMovimientos]
                                PRIMARY KEY ([CorreccionFechaVentaMovimientoId]),
                            CONSTRAINT [FK_Ventas_CorreccionesFechaVentaMovimientos_Correccion]
                                FOREIGN KEY ([CorreccionFechaVentaId])
                                REFERENCES [Ventas].[CorreccionesFechaVenta] ([CorreccionFechaVentaId])
                        );

                        CREATE INDEX [IX_Ventas_CorreccionesFechaVentaMovimientos_Correccion]
                            ON [Ventas].[CorreccionesFechaVentaMovimientos] ([CorreccionFechaVentaId]);
                    END;

                    INSERT INTO [Ventas].[CorreccionesFechaVenta]
                        (
                            [LoteCorreccion],
                            [Migracion],
                            [EjecutadoEnUtc],
                            [VentasActualizadas],
                            [PagosActualizados],
                            [MovimientosActualizados]
                        )
                    VALUES
                        (
                            @LoteCorreccion,
                            @Migracion,
                            @Ahora,
                            @VentasSeleccionadas,
                            @PagosEsperados,
                            @MovimientosEsperados
                        );

                    SET @CorreccionId = CONVERT(int, SCOPE_IDENTITY());

                    INSERT INTO [Ventas].[CorreccionesFechaVentaVentas]
                        (
                            [CorreccionFechaVentaId],
                            [LoteCorreccion],
                            [VentaId],
                            [FechaVentaAnterior],
                            [FechaVentaNueva],
                            [ActualizadoEnAnterior],
                            [ActualizadoEnNuevo]
                        )
                    SELECT
                        @CorreccionId,
                        @LoteCorreccion,
                        s.[VentaId],
                        s.[FechaVentaAnterior],
                        s.[FechaVentaNueva],
                        s.[ActualizadoEnAnterior],
                        @Ahora
                    FROM #VentasCorreccion AS s;

                    IF @@ROWCOUNT <> @VentasSeleccionadas
                        BEGIN
                            THROW 52010, N'La auditoría de ventas no registró todas las filas esperadas.', 1;
                        END;

                    INSERT INTO [Ventas].[CorreccionesFechaVentaPagos]
                        (
                            [CorreccionFechaVentaId],
                            [LoteCorreccion],
                            [PagoVentaId],
                            [VentaId],
                            [FechaPagoAnterior],
                            [FechaPagoNueva]
                        )
                    SELECT
                        @CorreccionId,
                        @LoteCorreccion,
                        p.[PagoVentaId],
                        p.[VentaId],
                        p.[FechaPago],
                        s.[FechaPagoNueva]
                    FROM [Ventas].[PagosVenta] AS p WITH (UPDLOCK, HOLDLOCK)
                    INNER JOIN #VentasCorreccion AS s
                        ON s.[VentaId] = p.[VentaId];

                    IF @@ROWCOUNT <> @PagosEsperados
                        BEGIN
                            THROW 52011, N'La auditoría de pagos no registró todas las filas esperadas.', 1;
                        END;

                    INSERT INTO [Ventas].[CorreccionesFechaVentaMovimientos]
                        (
                            [CorreccionFechaVentaId],
                            [LoteCorreccion],
                            [MovimientoLoteCafeId],
                            [VentaId],
                            [Referencia],
                            [FechaMovimientoAnterior],
                            [FechaMovimientoNueva]
                        )
                    SELECT
                        @CorreccionId,
                        @LoteCorreccion,
                        m.[MovimientoLoteCafeId],
                        s.[VentaId],
                        m.[Referencia],
                        m.[FechaMovimiento],
                        s.[FechaVentaNueva]
                    FROM [Inventario].[MovimientosLoteCafe] AS m WITH (UPDLOCK, HOLDLOCK)
                    INNER JOIN #VentasCorreccion AS s
                        ON m.[Referencia] = N'VENTA-' + CAST(s.[NumeroVenta] AS nvarchar(20))
                    WHERE m.[OrigenMovimiento] = 2
                      AND m.[TipoMovimiento] = 2;

                    IF @@ROWCOUNT <> @MovimientosEsperados
                        BEGIN
                            THROW 52012, N'La auditoría de movimientos no registró todas las filas esperadas.', 1;
                        END;

                    UPDATE v
                    SET
                        v.[FechaVenta] = a.[FechaVentaNueva],
                        v.[ActualizadoEn] = a.[ActualizadoEnNuevo]
                    FROM [Ventas].[Ventas] AS v
                    INNER JOIN [Ventas].[CorreccionesFechaVentaVentas] AS a
                        ON a.[VentaId] = v.[VentaId]
                       AND a.[CorreccionFechaVentaId] = @CorreccionId
                    WHERE v.[FechaVenta] = a.[FechaVentaAnterior];

                    IF @@ROWCOUNT <> @VentasSeleccionadas
                        BEGIN
                            THROW 52013, N'La actualización de fechas de ventas no afectó todas las filas esperadas.', 1;
                        END;

                    UPDATE p
                    SET p.[FechaPago] = a.[FechaPagoNueva]
                    FROM [Ventas].[PagosVenta] AS p
                    INNER JOIN [Ventas].[CorreccionesFechaVentaPagos] AS a
                        ON a.[PagoVentaId] = p.[PagoVentaId]
                       AND a.[CorreccionFechaVentaId] = @CorreccionId
                    WHERE p.[FechaPago] = a.[FechaPagoAnterior];

                    IF @@ROWCOUNT <> @PagosEsperados
                        BEGIN
                            THROW 52014, N'La actualización de fechas de pagos no afectó todas las filas esperadas.', 1;
                        END;

                    UPDATE m
                    SET m.[FechaMovimiento] = a.[FechaMovimientoNueva]
                    FROM [Inventario].[MovimientosLoteCafe] AS m
                    INNER JOIN [Ventas].[CorreccionesFechaVentaMovimientos] AS a
                        ON a.[MovimientoLoteCafeId] = m.[MovimientoLoteCafeId]
                       AND a.[CorreccionFechaVentaId] = @CorreccionId
                    WHERE m.[OrigenMovimiento] = 2
                      AND m.[TipoMovimiento] = 2
                      AND m.[FechaMovimiento] = a.[FechaMovimientoAnterior];

                    IF @@ROWCOUNT <> @MovimientosEsperados
                        BEGIN
                            THROW 52015, N'La actualización de fechas de movimientos no afectó todas las filas esperadas.', 1;
                        END;

                    DROP TABLE IF EXISTS #VentasCorreccion;

                    IF @StartedTran = 1
                        COMMIT TRANSACTION;
                END TRY
                BEGIN CATCH
                    IF OBJECT_ID(N'tempdb..#VentasCorreccion', N'U') IS NOT NULL
                        DROP TABLE #VentasCorreccion;

                    IF @StartedTran = 1
                    BEGIN
                        IF @@TRANCOUNT > 0
                            ROLLBACK TRANSACTION;
                    END
                    ELSE IF @@TRANCOUNT > 0
                    BEGIN
                        BEGIN TRY
                            ROLLBACK TRANSACTION CorreccionFechasVenta20261229;
                        END TRY
                        BEGIN CATCH
                            IF @@TRANCOUNT > 0
                                ROLLBACK TRANSACTION;
                        END CATCH;
                    END;

                    THROW;
                END CATCH;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                $$"""
                SET NOCOUNT ON;

                DECLARE @StartedTran bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
                IF @StartedTran = 1
                    BEGIN TRANSACTION;
                ELSE
                    SAVE TRANSACTION RestauracionFechasVenta20261229;

                BEGIN TRY
                    DECLARE @Migracion nvarchar(150) = N'{{NombreMigracion}}';
                    DECLARE @Ahora datetime2(7) = SYSUTCDATETIME();
                    DECLARE @CorreccionId int;
                    DECLARE @VentasAuditadas int;
                    DECLARE @PagosAuditados int;
                    DECLARE @MovimientosAuditados int;
                    DECLARE @VentasEsperadas int;
                    DECLARE @PagosEsperados int;
                    DECLARE @MovimientosEsperados int;

                    IF OBJECT_ID(N'[Ventas].[CorreccionesFechaVenta]', N'U') IS NULL
                       OR OBJECT_ID(N'[Ventas].[CorreccionesFechaVentaVentas]', N'U') IS NULL
                       OR OBJECT_ID(N'[Ventas].[CorreccionesFechaVentaPagos]', N'U') IS NULL
                       OR OBJECT_ID(N'[Ventas].[CorreccionesFechaVentaMovimientos]', N'U') IS NULL
                        BEGIN
                            THROW 52100, N'No existen las tablas de auditoría necesarias para revertir la corrección de fechas de venta.', 1;
                        END;

                    SELECT TOP (1)
                        @CorreccionId = c.[CorreccionFechaVentaId],
                        @VentasEsperadas = c.[VentasActualizadas],
                        @PagosEsperados = c.[PagosActualizados],
                        @MovimientosEsperados = c.[MovimientosActualizados]
                    FROM [Ventas].[CorreccionesFechaVenta] AS c WITH (UPDLOCK, HOLDLOCK)
                    WHERE c.[Migracion] = @Migracion
                      AND c.[RevertidoEnUtc] IS NULL
                    ORDER BY c.[CorreccionFechaVentaId] DESC;

                    IF @CorreccionId IS NULL
                        BEGIN
                            THROW 52101, N'No se encontró un lote de corrección pendiente de revertir para esta migración.', 1;
                        END;

                    SELECT @VentasAuditadas = COUNT(*)
                    FROM [Ventas].[CorreccionesFechaVentaVentas]
                    WHERE [CorreccionFechaVentaId] = @CorreccionId;

                    SELECT @PagosAuditados = COUNT(*)
                    FROM [Ventas].[CorreccionesFechaVentaPagos]
                    WHERE [CorreccionFechaVentaId] = @CorreccionId;

                    SELECT @MovimientosAuditados = COUNT(*)
                    FROM [Ventas].[CorreccionesFechaVentaMovimientos]
                    WHERE [CorreccionFechaVentaId] = @CorreccionId;

                    IF @VentasAuditadas <> @VentasEsperadas
                       OR @PagosAuditados <> @PagosEsperados
                       OR @MovimientosAuditados <> @MovimientosEsperados
                        BEGIN
                            THROW 52102, N'La auditoría de la corrección está incompleta y no permite una reversión exacta.', 1;
                        END;

                    UPDATE v
                    SET
                        v.[FechaVenta] = a.[FechaVentaAnterior],
                        v.[ActualizadoEn] = a.[ActualizadoEnAnterior]
                    FROM [Ventas].[Ventas] AS v
                    INNER JOIN [Ventas].[CorreccionesFechaVentaVentas] AS a
                        ON a.[VentaId] = v.[VentaId]
                    WHERE a.[CorreccionFechaVentaId] = @CorreccionId;

                    IF @@ROWCOUNT <> @VentasAuditadas
                        BEGIN
                            THROW 52103, N'No se pudieron restaurar todas las fechas de ventas desde la auditoría.', 1;
                        END;

                    UPDATE p
                    SET p.[FechaPago] = a.[FechaPagoAnterior]
                    FROM [Ventas].[PagosVenta] AS p
                    INNER JOIN [Ventas].[CorreccionesFechaVentaPagos] AS a
                        ON a.[PagoVentaId] = p.[PagoVentaId]
                    WHERE a.[CorreccionFechaVentaId] = @CorreccionId;

                    IF @@ROWCOUNT <> @PagosAuditados
                        BEGIN
                            THROW 52104, N'No se pudieron restaurar todas las fechas de pagos desde la auditoría.', 1;
                        END;

                    UPDATE m
                    SET m.[FechaMovimiento] = a.[FechaMovimientoAnterior]
                    FROM [Inventario].[MovimientosLoteCafe] AS m
                    INNER JOIN [Ventas].[CorreccionesFechaVentaMovimientos] AS a
                        ON a.[MovimientoLoteCafeId] = m.[MovimientoLoteCafeId]
                    WHERE a.[CorreccionFechaVentaId] = @CorreccionId;

                    IF @@ROWCOUNT <> @MovimientosAuditados
                        BEGIN
                            THROW 52105, N'No se pudieron restaurar todas las fechas de movimientos desde la auditoría.', 1;
                        END;

                    UPDATE [Ventas].[CorreccionesFechaVenta]
                    SET [RevertidoEnUtc] = @Ahora
                    WHERE [CorreccionFechaVentaId] = @CorreccionId;

                    IF @@ROWCOUNT <> 1
                        BEGIN
                            THROW 52106, N'No se pudo marcar el lote de corrección como revertido.', 1;
                        END;

                    IF @StartedTran = 1
                        COMMIT TRANSACTION;
                END TRY
                BEGIN CATCH
                    IF @StartedTran = 1
                    BEGIN
                        IF @@TRANCOUNT > 0
                            ROLLBACK TRANSACTION;
                    END
                    ELSE IF @@TRANCOUNT > 0
                    BEGIN
                        BEGIN TRY
                            ROLLBACK TRANSACTION RestauracionFechasVenta20261229;
                        END TRY
                        BEGIN CATCH
                            IF @@TRANCOUNT > 0
                                ROLLBACK TRANSACTION;
                        END CATCH;
                    END;

                    THROW;
                END CATCH;
                """);
        }
    }
}
