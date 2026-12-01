using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarTrazabilidadConsumoLote : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EsMezcla",
                schema: "Inventario",
                table: "LotesCafeTerminado",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "PesoMateriaPrimaKg",
                schema: "Inventario",
                table: "LotesCafeTerminado",
                type: "decimal(18,3)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PesoProducidoKg",
                schema: "Inventario",
                table: "LotesCafeTerminado",
                type: "decimal(18,3)",
                nullable: true);

            // Backfill del peso producido con los ingresos históricos del lote.
            // No se crean consumos históricos: PesoMateriaPrimaKg queda nulo
            // hasta la regularización de trazabilidad.
            // Se usa SQL dinámico para que SQL Server compile la sentencia
            // después de agregar la columna en el mismo lote de la migración.
            migrationBuilder.Sql(
                """
                EXEC(N'
                UPDATE lote
                SET lote.[PesoProducidoKg] = ingresos.[PesoProducidoKg]
                FROM [Inventario].[LotesCafeTerminado] AS lote
                INNER JOIN (
                    SELECT existencia.[LoteCafeId],
                           SUM(movimiento.[PesoNetoKg]) AS [PesoProducidoKg]
                    FROM [Inventario].[MovimientosLoteCafe] AS movimiento
                    INNER JOIN [Inventario].[LotesCafeExistencias] AS existencia
                        ON existencia.[LoteCafeExistenciaId] =
                           movimiento.[LoteCafeExistenciaId]
                    WHERE movimiento.[TipoMovimiento] = 1
                    GROUP BY existencia.[LoteCafeId]
                ) AS ingresos ON ingresos.[LoteCafeId] = lote.[LoteCafeId];
                ');
                """);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Inventario_LotesCafeTerminado_Pesos",
                schema: "Inventario",
                table: "LotesCafeTerminado",
                sql: "([PesoMateriaPrimaKg] IS NULL OR [PesoMateriaPrimaKg] >= 0) AND ([PesoProducidoKg] IS NULL OR [PesoProducidoKg] >= 0)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Inventario_LotesCafeTerminado_Pesos",
                schema: "Inventario",
                table: "LotesCafeTerminado");

            migrationBuilder.DropColumn(
                name: "EsMezcla",
                schema: "Inventario",
                table: "LotesCafeTerminado");

            migrationBuilder.DropColumn(
                name: "PesoMateriaPrimaKg",
                schema: "Inventario",
                table: "LotesCafeTerminado");

            migrationBuilder.DropColumn(
                name: "PesoProducidoKg",
                schema: "Inventario",
                table: "LotesCafeTerminado");
        }
    }
}
