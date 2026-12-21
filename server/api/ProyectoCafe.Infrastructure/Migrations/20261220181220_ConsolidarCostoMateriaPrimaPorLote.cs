using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ConsolidarCostoMateriaPrimaPorLote : Migration
    {
        private const string MarcaEstimadoAnulado =
            "Anulado por migración: estimado automático sin ventas";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Costos_CostosLote_LoteCafeId",
                schema: "Costos",
                table: "CostosLote");

            // 1. Asegurar el backfill de ClaseCostoLote aun si la migración
            //    anterior ya se aplicó sobre datos parciales.
            migrationBuilder.Sql(
                """
                UPDATE [Costos].[CostosLote]
                SET [ClaseCostoLote] = CASE
                    WHEN [OrigenCosto] = 1 THEN 1
                    WHEN [OrigenCosto] = 4 THEN 3
                    ELSE 2
                END
                WHERE [ClaseCostoLote] <> CASE
                    WHEN [OrigenCosto] = 1 THEN 1
                    WHEN [OrigenCosto] = 4 THEN 3
                    ELSE 2
                END;
                """);

            // 2. Consolidar la materia prima automática activa por lote:
            //    cabecera = menor CostoLoteId; se suman Monto y BaseCantidad y
            //    se conserva un detalle por cada movimiento/consumo original.
            migrationBuilder.Sql(
                """
                IF OBJECT_ID(N'tempdb..#ConsolidacionMateriaPrima', N'U') IS NOT NULL
                    DROP TABLE #ConsolidacionMateriaPrima;

                CREATE TABLE #ConsolidacionMateriaPrima
                (
                    CostoLoteId int NOT NULL PRIMARY KEY,
                    LoteCafeId int NOT NULL,
                    CabeceraId int NOT NULL
                );

                ;WITH MateriaPrimaActiva AS
                (
                    SELECT
                        [CostoLoteId],
                        [LoteCafeId],
                        MIN([CostoLoteId]) OVER (PARTITION BY [LoteCafeId]) AS [CabeceraId]
                    FROM [Costos].[CostosLote]
                    WHERE [ClaseCostoLote] = 1
                      AND [EstadoCosto] = 1
                )
                INSERT INTO #ConsolidacionMateriaPrima ([CostoLoteId], [LoteCafeId], [CabeceraId])
                SELECT [CostoLoteId], [LoteCafeId], [CabeceraId]
                FROM MateriaPrimaActiva;

                -- Detalle por cada movimiento original, usando los datos de la
                -- fila de CostoLote y de la compra/secado asociados al movimiento.
                INSERT INTO [Costos].[CostosLoteMateriaPrimaDetalle]
                (
                    [CostoLoteId],
                    [MovimientoInventarioCompraCafeId],
                    [CompraCafeId],
                    [PesoConsumidoKg],
                    [CostoKg],
                    [Monto],
                    [NumeroCompra],
                    [FechaCompra],
                    [PesoInicialKg],
                    [PesoFinalKg],
                    [TotalPagar],
                    [SecadoCompleto]
                )
                SELECT
                    m.[CabeceraId],
                    mov.[MovimientoInventarioCompraCafeId],
                    mov.[CompraCafeId],
                    CAST(COALESCE(c.[BaseCantidad], mov.[PesoKg], 0) AS decimal(18,3)),
                    CAST(
                        COALESCE(
                            c.[TarifaAplicada],
                            CASE
                                WHEN COALESCE(c.[BaseCantidad], mov.[PesoKg], 0) > 0
                                THEN c.[Monto] / COALESCE(c.[BaseCantidad], mov.[PesoKg], 0)
                                ELSE 0
                            END) AS decimal(18,4)),
                    CAST(c.[Monto] AS decimal(18,2)),
                    comp.[NumeroCompra],
                    CAST(comp.[FechaCompra] AS date),
                    CAST(comp.[PesoInicialKg] AS decimal(18,3)),
                    CAST(ISNULL(sec.[PesoFinalKg], 0) AS decimal(18,3)),
                    CAST(comp.[TotalPagar] AS decimal(18,2)),
                    CAST(
                        CASE
                            WHEN sec.[Completo] = 1 AND ISNULL(sec.[PesoFinalKg], 0) > 0
                            THEN 1
                            ELSE 0
                        END AS bit)
                FROM #ConsolidacionMateriaPrima AS m
                INNER JOIN [Costos].[CostosLote] AS c
                    ON c.[CostoLoteId] = m.[CostoLoteId]
                INNER JOIN [Compras].[MovimientosInventarioCompraCafe] AS mov
                    ON mov.[MovimientoInventarioCompraCafeId] = c.[MovimientoInventarioCompraCafeId]
                INNER JOIN [Compras].[ComprasCafe] AS comp
                    ON comp.[CompraCafeId] = mov.[CompraCafeId]
                OUTER APPLY
                (
                    SELECT TOP (1)
                        s.[PesoFinalKg],
                        s.[Completo]
                    FROM [Compras].[SecadosCompraCafe] AS s
                    WHERE s.[CompraCafeId] = comp.[CompraCafeId]
                    ORDER BY s.[SecadoCompraCafeId]
                ) AS sec
                WHERE NOT EXISTS
                (
                    SELECT 1
                    FROM [Costos].[CostosLoteMateriaPrimaDetalle] AS d
                    WHERE d.[MovimientoInventarioCompraCafeId] =
                        mov.[MovimientoInventarioCompraCafeId]
                );

                -- Cabecera: suma de montos y bases de todas las filas activas.
                ;WITH Totales AS
                (
                    SELECT
                        m.[CabeceraId],
                        SUM(c.[Monto]) AS [MontoTotal],
                        SUM(COALESCE(c.[BaseCantidad], mov.[PesoKg], 0)) AS [BaseTotal]
                    FROM #ConsolidacionMateriaPrima AS m
                    INNER JOIN [Costos].[CostosLote] AS c
                        ON c.[CostoLoteId] = m.[CostoLoteId]
                    LEFT JOIN [Compras].[MovimientosInventarioCompraCafe] AS mov
                        ON mov.[MovimientoInventarioCompraCafeId] = c.[MovimientoInventarioCompraCafeId]
                    GROUP BY m.[CabeceraId]
                    HAVING COUNT(*) > 1
                )
                UPDATE h
                SET h.[Monto] = t.[MontoTotal],
                    h.[BaseCantidad] = CAST(t.[BaseTotal] AS decimal(18,3)),
                    h.[TarifaAplicada] = CASE
                        WHEN t.[BaseTotal] > 0
                        THEN CAST(ROUND(t.[MontoTotal] / t.[BaseTotal], 4) AS decimal(18,4))
                        ELSE h.[TarifaAplicada]
                    END,
                    h.[ActualizadoEn] = SYSUTCDATETIME()
                FROM [Costos].[CostosLote] AS h
                INNER JOIN Totales AS t
                    ON t.[CabeceraId] = h.[CostoLoteId];

                -- Las filas de movimientos adicionales quedan anuladas y
                -- conservan su monto/base originales para auditoría.
                UPDATE c
                SET c.[EstadoCosto] = 2,
                    c.[Observacion] =
                        N'Consolidado en CostoLoteId ' + CONVERT(nvarchar(20), m.[CabeceraId]),
                    c.[ActualizadoEn] = SYSUTCDATETIME()
                FROM [Costos].[CostosLote] AS c
                INNER JOIN #ConsolidacionMateriaPrima AS m
                    ON m.[CostoLoteId] = c.[CostoLoteId]
                WHERE m.[CostoLoteId] <> m.[CabeceraId];

                -- Los ajustes que apuntaban a filas consolidadas se remapean a
                -- la cabecera para que no queden referencias a filas anuladas.
                UPDATE c
                SET c.[CostoRelacionadoId] = m.[CabeceraId],
                    c.[ActualizadoEn] = SYSUTCDATETIME()
                FROM [Costos].[CostosLote] AS c
                INNER JOIN #ConsolidacionMateriaPrima AS m
                    ON m.[CostoLoteId] = c.[CostoRelacionadoId]
                WHERE m.[CostoLoteId] <> m.[CabeceraId];

                DROP TABLE #ConsolidacionMateriaPrima;
                """);

            // 3. Anular estimados automáticos solo en lotes sin ventas. Los
            //    lotes vendidos y sus snapshots en VentaDetalles no se tocan.
            migrationBuilder.Sql(
                $"""
                UPDATE c
                SET c.[EstadoCosto] = 2,
                    c.[Observacion] = LEFT(
                        CASE
                            WHEN c.[Observacion] IS NULL OR LTRIM(RTRIM(c.[Observacion])) = N''
                            THEN N''
                            ELSE c.[Observacion] + N' | '
                        END + N'{MarcaEstimadoAnulado}',
                        250),
                    c.[ActualizadoEn] = SYSUTCDATETIME()
                FROM [Costos].[CostosLote] AS c
                WHERE c.[EstadoCosto] = 1
                  AND (c.[TipoCosteo] = 1 OR c.[OrigenCosto] = 2)
                  AND NOT EXISTS
                  (
                      SELECT 1
                      FROM [Ventas].[VentaDetalles] AS vd
                      WHERE vd.[LoteCafeId] = c.[LoteCafeId]
                  );
                """);

            migrationBuilder.CreateIndex(
                name: "UQ_Costos_CostosLote_MateriaPrimaActiva",
                schema: "Costos",
                table: "CostosLote",
                column: "LoteCafeId",
                unique: true,
                filter: "[ClaseCostoLote] = 1 AND [EstadoCosto] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UQ_Costos_CostosLote_MateriaPrimaActiva",
                schema: "Costos",
                table: "CostosLote");

            migrationBuilder.Sql(
                $"""
                IF OBJECT_ID(N'tempdb..#CabecerasConsolidadas', N'U') IS NOT NULL
                    DROP TABLE #CabecerasConsolidadas;

                -- Restaurar el monto/base original de cada cabecera usando el
                -- detalle de su propio movimiento original.
                ;WITH Cabeceras AS
                (
                    SELECT DISTINCT
                        TRY_CONVERT(
                            int,
                            SUBSTRING(
                                [Observacion],
                                LEN(N'Consolidado en CostoLoteId ') + 1,
                                20)) AS [CabeceraId]
                    FROM [Costos].[CostosLote]
                    WHERE [Observacion] LIKE N'Consolidado en CostoLoteId %'
                )
                SELECT [CabeceraId]
                INTO #CabecerasConsolidadas
                FROM Cabeceras
                WHERE [CabeceraId] IS NOT NULL;

                UPDATE h
                SET h.[Monto] = d.[Monto],
                    h.[BaseCantidad] = d.[PesoConsumidoKg],
                    h.[TarifaAplicada] = d.[CostoKg],
                    h.[ActualizadoEn] = SYSUTCDATETIME()
                FROM [Costos].[CostosLote] AS h
                INNER JOIN #CabecerasConsolidadas AS cab
                    ON cab.[CabeceraId] = h.[CostoLoteId]
                INNER JOIN [Costos].[CostosLoteMateriaPrimaDetalle] AS d
                    ON d.[CostoLoteId] = h.[CostoLoteId]
                   AND d.[MovimientoInventarioCompraCafeId] = h.[MovimientoInventarioCompraCafeId];

                UPDATE c
                SET c.[EstadoCosto] = 1,
                    c.[Observacion] = NULL,
                    c.[ActualizadoEn] = SYSUTCDATETIME()
                FROM [Costos].[CostosLote] AS c
                WHERE c.[EstadoCosto] = 2
                  AND c.[Observacion] LIKE N'Consolidado en CostoLoteId %';

                UPDATE c
                SET c.[EstadoCosto] = 1,
                    c.[Observacion] = CASE
                        WHEN c.[Observacion] = N'{MarcaEstimadoAnulado}' THEN NULL
                        WHEN c.[Observacion] LIKE N'% | {MarcaEstimadoAnulado}'
                        THEN NULLIF(
                            LEFT(
                                c.[Observacion],
                                LEN(c.[Observacion]) - LEN(N' | {MarcaEstimadoAnulado}')),
                            N'')
                        ELSE NULL
                    END,
                    c.[ActualizadoEn] = SYSUTCDATETIME()
                FROM [Costos].[CostosLote] AS c
                WHERE c.[EstadoCosto] = 2
                  AND c.[Observacion] LIKE N'%{MarcaEstimadoAnulado}%';

                DELETE d
                FROM [Costos].[CostosLoteMateriaPrimaDetalle] AS d
                INNER JOIN [Costos].[CostosLote] AS c
                    ON c.[CostoLoteId] = d.[CostoLoteId]
                WHERE c.[ClaseCostoLote] = 1;

                DROP TABLE #CabecerasConsolidadas;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Costos_CostosLote_LoteCafeId",
                schema: "Costos",
                table: "CostosLote",
                column: "LoteCafeId");
        }
    }
}
