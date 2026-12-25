using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <summary>
    /// Retira la columna física <c>Estado</c> de <c>Compras.ComprasCafe</c> y su
    /// índice. El estado pasa a derivarse de <c>RequiereSecadoAplicado</c> y del
    /// secado completo de la compra.
    ///
    /// Antes de eliminar la columna, la migración valida que los valores
    /// almacenados coincidan con el estado derivado; si hay filas inconsistentes
    /// se aborta con un error explícito para no perder información.
    ///
    /// El Down restaura la columna con su tipo y valor por defecto originales,
    /// recalcula los valores derivados y recrea el índice.
    /// </summary>
    public partial class EliminarEstadoCompraCafe : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                -- Ejecución dinámica para que el lote compile también cuando la
                -- columna Estado ya fue retirada en una ejecución anterior.
                EXEC(N'
                IF EXISTS
                (
                    SELECT 1
                    FROM [Compras].[ComprasCafe] AS c
                    LEFT JOIN [Compras].[SecadosCompraCafe] AS s
                        ON s.[CompraCafeId] = c.[CompraCafeId]
                    WHERE c.[Estado] NOT IN (1, 2)
                       OR (c.[Estado] = 2
                           AND NOT (c.[RequiereSecadoAplicado] = 1
                                    AND ISNULL(s.[Completo], 0) = 1))
                       OR (c.[Estado] = 1
                           AND c.[RequiereSecadoAplicado] = 1
                           AND ISNULL(s.[Completo], 0) = 1)
                )
                BEGIN
                    THROW 51200, N''No se puede retirar Compras.ComprasCafe.Estado: existen filas cuyo estado almacenado no coincide con el estado derivado de RequiereSecadoAplicado y del secado completo. Regularice los datos antes de migrar.'', 1;
                END;');
                """);

            migrationBuilder.DropIndex(
                name: "IX_Compras_ComprasCafe_Estado",
                schema: "Compras",
                table: "ComprasCafe");

            migrationBuilder.DropColumn(
                name: "Estado",
                schema: "Compras",
                table: "ComprasCafe");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Estado",
                schema: "Compras",
                table: "ComprasCafe",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.Sql(
                """
                UPDATE c
                SET c.[Estado] = 2
                FROM [Compras].[ComprasCafe] AS c
                WHERE c.[RequiereSecadoAplicado] = 1
                  AND EXISTS
                  (
                      SELECT 1
                      FROM [Compras].[SecadosCompraCafe] AS s
                      WHERE s.[CompraCafeId] = c.[CompraCafeId]
                        AND s.[Completo] = 1
                  );

                UPDATE c
                SET c.[Estado] = 1
                FROM [Compras].[ComprasCafe] AS c
                WHERE NOT (
                    c.[RequiereSecadoAplicado] = 1
                    AND EXISTS
                    (
                        SELECT 1
                        FROM [Compras].[SecadosCompraCafe] AS s
                        WHERE s.[CompraCafeId] = c.[CompraCafeId]
                          AND s.[Completo] = 1
                    ));
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Compras_ComprasCafe_Estado",
                schema: "Compras",
                table: "ComprasCafe",
                column: "Estado");
        }
    }
}
