using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EvolucionarCostosLoteClaseConceptoDetalleMateriaPrima : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Costos_CostosLote_Categoria",
                schema: "Costos",
                table: "CostosLote");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Costos_CostosLote_Etapa",
                schema: "Costos",
                table: "CostosLote");

            migrationBuilder.AlterColumn<int>(
                name: "EtapaAplicada",
                schema: "Costos",
                table: "CostosLote",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<string>(
                name: "ConceptoNombreAplicado",
                schema: "Costos",
                table: "CostosLote",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<int>(
                name: "ConceptoCostoId",
                schema: "Costos",
                table: "CostosLote",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<string>(
                name: "ConceptoCodigoAplicado",
                schema: "Costos",
                table: "CostosLote",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<int>(
                name: "CategoriaAplicada",
                schema: "Costos",
                table: "CostosLote",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "ClaseCostoLote",
                schema: "Costos",
                table: "CostosLote",
                type: "int",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.AddColumn<string>(
                name: "Concepto",
                schema: "Costos",
                table: "CostosLote",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            // Se usa EXEC dinámico para que el script idempotente pueda compilar
            // el lote antes de que existan las columnas recién agregadas.
            migrationBuilder.Sql(
                """
                EXEC(N'UPDATE [Costos].[CostosLote]
                SET [ClaseCostoLote] = CASE
                    WHEN [OrigenCosto] = 1 THEN 1
                    WHEN [OrigenCosto] = 4 THEN 3
                    ELSE 2
                END;');

                EXEC(N'UPDATE [Costos].[CostosLote]
                SET [Concepto] = COALESCE([ConceptoNombreAplicado], [ConceptoCodigoAplicado])
                WHERE [Concepto] IS NULL;');
                """);

            migrationBuilder.CreateTable(
                name: "CostosLoteMateriaPrimaDetalle",
                schema: "Costos",
                columns: table => new
                {
                    CostoLoteMateriaPrimaDetalleId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CostoLoteId = table.Column<int>(type: "int", nullable: false),
                    MovimientoInventarioCompraCafeId = table.Column<int>(type: "int", nullable: false),
                    CompraCafeId = table.Column<int>(type: "int", nullable: false),
                    PesoConsumidoKg = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    CostoKg = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Monto = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    NumeroCompra = table.Column<int>(type: "int", nullable: false),
                    FechaCompra = table.Column<DateTime>(type: "date", nullable: false),
                    PesoInicialKg = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    PesoFinalKg = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    TotalPagar = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    SecadoCompleto = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CostosLoteMateriaPrimaDetalle", x => x.CostoLoteMateriaPrimaDetalleId);
                    table.CheckConstraint("CK_Costos_CostosLoteMateriaPrimaDetalle_CostoKg", "[CostoKg] >= 0");
                    table.CheckConstraint("CK_Costos_CostosLoteMateriaPrimaDetalle_Monto", "[Monto] >= 0");
                    table.CheckConstraint("CK_Costos_CostosLoteMateriaPrimaDetalle_PesoConsumidoKg", "[PesoConsumidoKg] > 0");
                    table.ForeignKey(
                        name: "FK_CostosLoteMateriaPrimaDetalle_ComprasCafe_CompraCafeId",
                        column: x => x.CompraCafeId,
                        principalSchema: "Compras",
                        principalTable: "ComprasCafe",
                        principalColumn: "CompraCafeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CostosLoteMateriaPrimaDetalle_CostosLote_CostoLoteId",
                        column: x => x.CostoLoteId,
                        principalSchema: "Costos",
                        principalTable: "CostosLote",
                        principalColumn: "CostoLoteId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CostosLoteMateriaPrimaDetalle_MovimientosInventarioCompraCafe_MovimientoInventarioCompraCafeId",
                        column: x => x.MovimientoInventarioCompraCafeId,
                        principalSchema: "Compras",
                        principalTable: "MovimientosInventarioCompraCafe",
                        principalColumn: "MovimientoInventarioCompraCafeId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Costos_CostosLote_Categoria",
                schema: "Costos",
                table: "CostosLote",
                sql: "[CategoriaAplicada] IS NULL OR [CategoriaAplicada] IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 99)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Costos_CostosLote_ClaseCostoLote",
                schema: "Costos",
                table: "CostosLote",
                sql: "[ClaseCostoLote] IN (1, 2, 3)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Costos_CostosLote_Etapa",
                schema: "Costos",
                table: "CostosLote",
                sql: "[EtapaAplicada] IS NULL OR [EtapaAplicada] IN (1, 2)");

            migrationBuilder.CreateIndex(
                name: "IX_Costos_CostosLoteMateriaPrimaDetalle_CompraCafeId",
                schema: "Costos",
                table: "CostosLoteMateriaPrimaDetalle",
                column: "CompraCafeId");

            migrationBuilder.CreateIndex(
                name: "IX_Costos_CostosLoteMateriaPrimaDetalle_CostoLoteId",
                schema: "Costos",
                table: "CostosLoteMateriaPrimaDetalle",
                column: "CostoLoteId");

            migrationBuilder.CreateIndex(
                name: "UQ_Costos_CostosLoteMateriaPrimaDetalle_Movimiento",
                schema: "Costos",
                table: "CostosLoteMateriaPrimaDetalle",
                column: "MovimientoInventarioCompraCafeId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CostosLoteMateriaPrimaDetalle",
                schema: "Costos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Costos_CostosLote_Categoria",
                schema: "Costos",
                table: "CostosLote");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Costos_CostosLote_ClaseCostoLote",
                schema: "Costos",
                table: "CostosLote");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Costos_CostosLote_Etapa",
                schema: "Costos",
                table: "CostosLote");

            migrationBuilder.DropColumn(
                name: "ClaseCostoLote",
                schema: "Costos",
                table: "CostosLote");

            migrationBuilder.DropColumn(
                name: "Concepto",
                schema: "Costos",
                table: "CostosLote");

            migrationBuilder.AlterColumn<int>(
                name: "EtapaAplicada",
                schema: "Costos",
                table: "CostosLote",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ConceptoNombreAplicado",
                schema: "Costos",
                table: "CostosLote",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "ConceptoCostoId",
                schema: "Costos",
                table: "CostosLote",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ConceptoCodigoAplicado",
                schema: "Costos",
                table: "CostosLote",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CategoriaAplicada",
                schema: "Costos",
                table: "CostosLote",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Costos_CostosLote_Categoria",
                schema: "Costos",
                table: "CostosLote",
                sql: "[CategoriaAplicada] IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 99)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Costos_CostosLote_Etapa",
                schema: "Costos",
                table: "CostosLote",
                sql: "[EtapaAplicada] IN (1, 2)");
        }
    }
}
