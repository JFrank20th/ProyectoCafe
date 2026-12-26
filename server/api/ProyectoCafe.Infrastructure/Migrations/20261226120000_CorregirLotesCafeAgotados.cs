using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <summary>
    /// Corrección de datos: los lotes en estado <c>Activo</c> cuya suma de
    /// existencias es cero pasan a <c>Agotado</c>. No se modifican lotes
    /// <c>Eliminado</c> ni estados válidos ya existentes.
    /// </summary>
    public partial class CorregirLotesCafeAgotados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE lote
                SET [Estado] = 2
                FROM [Inventario].[LotesCafeTerminado] AS lote
                WHERE lote.[Estado] = 1
                  AND ISNULL(
                      (
                          SELECT SUM(existencia.[CantidadPaquetes])
                          FROM [Inventario].[LotesCafeExistencias] AS existencia
                          WHERE existencia.[LoteCafeId] = lote.[LoteCafeId]
                      ),
                      0) = 0;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // No se revierte: un lote Agotado puede ser un estado legítimo
            // anterior a la migración y restaurarlo alteraría datos válidos.
        }
    }
}
