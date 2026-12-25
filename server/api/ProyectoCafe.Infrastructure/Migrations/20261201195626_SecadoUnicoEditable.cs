using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SecadoUnicoEditable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Compras_SecadosCompraCafe_CompraCafeId",
                schema: "Compras",
                table: "SecadosCompraCafe");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Compras_SecadosCompraCafe_PesoEntradaKg",
                schema: "Compras",
                table: "SecadosCompraCafe");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Compras_SecadosCompraCafe_PesoFinalNoMayorEntrada",
                schema: "Compras",
                table: "SecadosCompraCafe");

            migrationBuilder.DropColumn(
                name: "PesoEntradaKg",
                schema: "Compras",
                table: "SecadosCompraCafe");

            migrationBuilder.AddColumn<bool>(
                name: "Completo",
                schema: "Compras",
                table: "SecadosCompraCafe",
                type: "bit",
                nullable: false,
                defaultValue: false);

            // Consolida las antiguas etapas en un único secado por compra antes
            // de crear el índice único. Conserva la fila más antigua, suma los
            // kilogramos secados, recalcula la reducción contra el peso inicial
            // y deja un solo movimiento EntradaSecado con el total.
            migrationBuilder.Sql(
                """
                CREATE TABLE #SecadoConsolidado
                (
                    CompraCafeId int NOT NULL PRIMARY KEY,
                    KeepId int NOT NULL,
                    TotalFinal decimal(18,3) NOT NULL,
                    PesoInicial decimal(18,3) NOT NULL,
                    Estado int NOT NULL
                );

                -- Se ejecuta dinámicamente porque una migración posterior retira
                -- Compras.ComprasCafe.Estado; así el lote compila aunque la columna
                -- ya no exista en una base de datos actualizada.
                EXEC(N'
                INSERT INTO #SecadoConsolidado
                    (CompraCafeId, KeepId, TotalFinal, PesoInicial, Estado)
                SELECT
                    s.[CompraCafeId],
                    MIN(s.[SecadoCompraCafeId]),
                    SUM(s.[PesoFinalKg]),
                    c.[PesoInicialKg],
                    c.[Estado]
                FROM [Compras].[SecadosCompraCafe] s
                INNER JOIN [Compras].[ComprasCafe] c
                    ON c.[CompraCafeId] = s.[CompraCafeId]
                GROUP BY s.[CompraCafeId], c.[PesoInicialKg], c.[Estado];');

                UPDATE s
                SET
                    s.[PesoFinalKg] = k.[TotalFinal],
                    s.[ReduccionKg] = CASE
                        WHEN k.[PesoInicial] > k.[TotalFinal]
                            THEN k.[PesoInicial] - k.[TotalFinal]
                        ELSE CAST(0 AS decimal(18,3))
                    END,
                    s.[ReduccionPorcentaje] = CASE
                        WHEN k.[PesoInicial] > 0
                             AND k.[PesoInicial] > k.[TotalFinal]
                            THEN CAST(
                                (k.[PesoInicial] - k.[TotalFinal]) * 100.0 /
                                k.[PesoInicial] AS decimal(9,4))
                        ELSE CAST(0 AS decimal(9,4))
                    END,
                    s.[Completo] = CASE
                        WHEN k.[Estado] = 2 THEN CAST(1 AS bit)
                        ELSE CAST(0 AS bit)
                    END
                FROM [Compras].[SecadosCompraCafe] s
                INNER JOIN #SecadoConsolidado k
                    ON k.[KeepId] = s.[SecadoCompraCafeId];

                -- Los movimientos de las filas que se eliminan también se
                -- retiran para poder borrar los secados sobrantes.
                DELETE m
                FROM [Compras].[MovimientosInventarioCompraCafe] m
                INNER JOIN [Compras].[SecadosCompraCafe] s
                    ON s.[SecadoCompraCafeId] = m.[SecadoCompraCafeId]
                INNER JOIN #SecadoConsolidado k
                    ON k.[CompraCafeId] = s.[CompraCafeId]
                WHERE s.[SecadoCompraCafeId] <> k.[KeepId];

                -- El movimiento que quedó vinculado a la fila conservada toma
                -- el peso total consolidado.
                UPDATE m
                SET m.[PesoKg] = k.[TotalFinal]
                FROM [Compras].[MovimientosInventarioCompraCafe] m
                INNER JOIN #SecadoConsolidado k
                    ON k.[KeepId] = m.[SecadoCompraCafeId]
                WHERE m.[TipoMovimiento] = 2;

                -- Si la fila conservada no tenía movimiento, se crea uno con el
                -- total para que el ledger refleje el secado consolidado.
                INSERT INTO [Compras].[MovimientosInventarioCompraCafe]
                    ([CompraCafeId], [TipoMovimiento], [PesoKg], [FechaMovimiento],
                     [SecadoCompraCafeId], [LoteCafeId], [Referencia], [Observacion],
                     [UsuarioId], [CreadoEn])
                SELECT
                    k.[CompraCafeId],
                    2,
                    k.[TotalFinal],
                    COALESCE(
                        CAST(s.[FechaPesajeFinal] AS datetime2(7)),
                        CAST(s.[FechaRecoleccion] AS datetime2(7)),
                        CAST(SYSUTCDATETIME() AS datetime2(7))),
                    k.[KeepId],
                    NULL,
                    CONCAT(N'SECADO-', c.[NumeroCompra]),
                    s.[Observacion],
                    s.[RegistradoPorUsuarioId],
                    COALESCE(s.[CreadoEn], SYSUTCDATETIME())
                FROM #SecadoConsolidado k
                INNER JOIN [Compras].[SecadosCompraCafe] s
                    ON s.[SecadoCompraCafeId] = k.[KeepId]
                INNER JOIN [Compras].[ComprasCafe] c
                    ON c.[CompraCafeId] = k.[CompraCafeId]
                WHERE c.[RequiereSecadoAplicado] = 1
                  AND NOT EXISTS (
                      SELECT 1
                      FROM [Compras].[MovimientosInventarioCompraCafe] m
                      WHERE m.[SecadoCompraCafeId] = k.[KeepId]
                        AND m.[TipoMovimiento] = 2);

                DELETE s
                FROM [Compras].[SecadosCompraCafe] s
                INNER JOIN #SecadoConsolidado k
                    ON k.[CompraCafeId] = s.[CompraCafeId]
                WHERE s.[SecadoCompraCafeId] <> k.[KeepId];

                DROP TABLE #SecadoConsolidado;
                """);

            migrationBuilder.CreateIndex(
                name: "UQ_Compras_SecadosCompraCafe_CompraCafeId",
                schema: "Compras",
                table: "SecadosCompraCafe",
                column: "CompraCafeId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UQ_Compras_SecadosCompraCafe_CompraCafeId",
                schema: "Compras",
                table: "SecadosCompraCafe");

            migrationBuilder.DropColumn(
                name: "Completo",
                schema: "Compras",
                table: "SecadosCompraCafe");

            migrationBuilder.AddColumn<decimal>(
                name: "PesoEntradaKg",
                schema: "Compras",
                table: "SecadosCompraCafe",
                type: "decimal(18,3)",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE s
                SET s.[PesoEntradaKg] = c.[PesoInicialKg]
                FROM [Compras].[SecadosCompraCafe] s
                INNER JOIN [Compras].[ComprasCafe] c
                    ON c.[CompraCafeId] = s.[CompraCafeId];

                ALTER TABLE [Compras].[SecadosCompraCafe]
                    ALTER COLUMN [PesoEntradaKg] decimal(18,3) NOT NULL;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Compras_SecadosCompraCafe_CompraCafeId",
                schema: "Compras",
                table: "SecadosCompraCafe",
                column: "CompraCafeId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Compras_SecadosCompraCafe_PesoEntradaKg",
                schema: "Compras",
                table: "SecadosCompraCafe",
                sql: "[PesoEntradaKg] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Compras_SecadosCompraCafe_PesoFinalNoMayorEntrada",
                schema: "Compras",
                table: "SecadosCompraCafe",
                sql: "[PesoFinalKg] <= [PesoEntradaKg]");
        }
    }
}
