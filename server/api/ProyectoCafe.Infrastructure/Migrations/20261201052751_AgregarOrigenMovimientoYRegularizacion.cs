using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarOrigenMovimientoYRegularizacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "OrigenMovimiento",
                schema: "Inventario",
                table: "MovimientosLoteCafe",
                type: "int",
                nullable: false,
                defaultValue: 6);

            migrationBuilder.AddColumn<int>(
                name: "RegularizadoPorUsuarioId",
                schema: "Inventario",
                table: "LotesCafeTerminado",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "TrazabilidadRegularizadaEn",
                schema: "Inventario",
                table: "LotesCafeTerminado",
                type: "datetime2(7)",
                nullable: true);

            // Backfill del origen de los movimientos existentes. El valor por
            // defecto es Otro (6); las reglas se aplican de forma set-based y
            // los movimientos no clasificados conservan Otro.
            // Se usa SQL dinámico para que SQL Server compile las sentencias
            // después de agregar la columna en el mismo lote de migración.
            migrationBuilder.Sql(
                """
                EXEC(N'
                UPDATE movimiento
                SET movimiento.[OrigenMovimiento] = 1
                FROM [Inventario].[MovimientosLoteCafe] AS movimiento
                WHERE movimiento.[TipoMovimiento] = 1
                  AND movimiento.[Referencia] IS NULL;

                UPDATE movimiento
                SET movimiento.[OrigenMovimiento] = 2
                FROM [Inventario].[MovimientosLoteCafe] AS movimiento
                WHERE movimiento.[Referencia] LIKE N''VENTA-%'';

                UPDATE movimiento
                SET movimiento.[OrigenMovimiento] = 3
                FROM [Inventario].[MovimientosLoteCafe] AS movimiento
                WHERE movimiento.[Referencia] LIKE N''CANCELACION-%'';

                UPDATE movimiento
                SET movimiento.[OrigenMovimiento] = 4
                FROM [Inventario].[MovimientosLoteCafe] AS movimiento
                WHERE movimiento.[Referencia] LIKE N''ANULACION-%'';

                UPDATE movimiento
                SET movimiento.[OrigenMovimiento] = 5
                FROM [Inventario].[MovimientosLoteCafe] AS movimiento
                WHERE movimiento.[TipoMovimiento] IN (3, 4)
                  AND movimiento.[OrigenMovimiento] = 6;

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
                      AND movimiento.[OrigenMovimiento] = 1
                    GROUP BY existencia.[LoteCafeId]
                ) AS ingresos ON ingresos.[LoteCafeId] = lote.[LoteCafeId]
                WHERE lote.[PesoProducidoKg] IS NULL;
                ');
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Inventario_MovimientosLoteCafe_ExistenciaOrigen",
                schema: "Inventario",
                table: "MovimientosLoteCafe",
                columns: new[] { "LoteCafeExistenciaId", "OrigenMovimiento" });

            migrationBuilder.CreateIndex(
                name: "IX_LotesCafeTerminado_RegularizadoPorUsuarioId",
                schema: "Inventario",
                table: "LotesCafeTerminado",
                column: "RegularizadoPorUsuarioId");

            migrationBuilder.AddForeignKey(
                name: "FK_LotesCafeTerminado_Usuarios_RegularizadoPorUsuarioId",
                schema: "Inventario",
                table: "LotesCafeTerminado",
                column: "RegularizadoPorUsuarioId",
                principalSchema: "Seguridad",
                principalTable: "Usuarios",
                principalColumn: "UsuarioId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LotesCafeTerminado_Usuarios_RegularizadoPorUsuarioId",
                schema: "Inventario",
                table: "LotesCafeTerminado");

            migrationBuilder.DropIndex(
                name: "IX_Inventario_MovimientosLoteCafe_ExistenciaOrigen",
                schema: "Inventario",
                table: "MovimientosLoteCafe");

            migrationBuilder.DropIndex(
                name: "IX_LotesCafeTerminado_RegularizadoPorUsuarioId",
                schema: "Inventario",
                table: "LotesCafeTerminado");

            migrationBuilder.DropColumn(
                name: "OrigenMovimiento",
                schema: "Inventario",
                table: "MovimientosLoteCafe");

            migrationBuilder.DropColumn(
                name: "RegularizadoPorUsuarioId",
                schema: "Inventario",
                table: "LotesCafeTerminado");

            migrationBuilder.DropColumn(
                name: "TrazabilidadRegularizadaEn",
                schema: "Inventario",
                table: "LotesCafeTerminado");
        }
    }
}
