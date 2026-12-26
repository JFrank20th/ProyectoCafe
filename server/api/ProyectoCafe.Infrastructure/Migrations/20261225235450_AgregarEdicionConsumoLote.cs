using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarEdicionConsumoLote : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UQ_Compras_MovimientosInventarioCompraCafe_ConsumoLote",
                schema: "Compras",
                table: "MovimientosInventarioCompraCafe");

            migrationBuilder.AddColumn<bool>(
                name: "ConsumoVigente",
                schema: "Compras",
                table: "MovimientosInventarioCompraCafe",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "EdicionConsumoLoteId",
                schema: "Compras",
                table: "MovimientosInventarioCompraCafe",
                type: "int",
                nullable: true);

            // El valor por defecto `true` de ConsumoVigente backfillea los
            // movimientos existentes como vigentes. No se usa SQL adicional en
            // la misma migración porque el script idempotente lo ejecutaría en
            // el mismo lote que el ALTER TABLE y SQL Server compila el lote
            // completo antes de agregar la columna.

            migrationBuilder.CreateTable(
                name: "EdicionesConsumoLote",
                schema: "Compras",
                columns: table => new
                {
                    EdicionConsumoLoteId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LoteCafeId = table.Column<int>(type: "int", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    FechaEdicion = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                    Observacion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EdicionesConsumoLote", x => x.EdicionConsumoLoteId);
                    table.ForeignKey(
                        name: "FK_EdicionesConsumoLote_LotesCafeTerminado_LoteCafeId",
                        column: x => x.LoteCafeId,
                        principalSchema: "Inventario",
                        principalTable: "LotesCafeTerminado",
                        principalColumn: "LoteCafeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EdicionesConsumoLote_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EdicionesConsumoLoteDetalle",
                schema: "Compras",
                columns: table => new
                {
                    EdicionConsumoLoteDetalleId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EdicionConsumoLoteId = table.Column<int>(type: "int", nullable: false),
                    CompraCafeId = table.Column<int>(type: "int", nullable: false),
                    PesoAnteriorKg = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    PesoNuevoKg = table.Column<decimal>(type: "decimal(18,3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EdicionesConsumoLoteDetalle", x => x.EdicionConsumoLoteDetalleId);
                    table.CheckConstraint("CK_Compras_EdicionesConsumoLoteDetalle_PesoAnteriorKg", "[PesoAnteriorKg] >= 0");
                    table.CheckConstraint("CK_Compras_EdicionesConsumoLoteDetalle_PesoNuevoKg", "[PesoNuevoKg] >= 0");
                    table.ForeignKey(
                        name: "FK_EdicionesConsumoLoteDetalle_ComprasCafe_CompraCafeId",
                        column: x => x.CompraCafeId,
                        principalSchema: "Compras",
                        principalTable: "ComprasCafe",
                        principalColumn: "CompraCafeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EdicionesConsumoLoteDetalle_EdicionesConsumoLote_EdicionConsumoLoteId",
                        column: x => x.EdicionConsumoLoteId,
                        principalSchema: "Compras",
                        principalTable: "EdicionesConsumoLote",
                        principalColumn: "EdicionConsumoLoteId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Compras_MovimientosInventarioCompraCafe_EdicionConsumoLoteId",
                schema: "Compras",
                table: "MovimientosInventarioCompraCafe",
                column: "EdicionConsumoLoteId");

            migrationBuilder.CreateIndex(
                name: "UQ_Compras_MovimientosInventarioCompraCafe_ConsumoLote",
                schema: "Compras",
                table: "MovimientosInventarioCompraCafe",
                columns: new[] { "LoteCafeId", "CompraCafeId" },
                unique: true,
                filter: "[TipoMovimiento] = 3 AND [ConsumoVigente] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Compras_EdicionesConsumoLote_LoteFecha",
                schema: "Compras",
                table: "EdicionesConsumoLote",
                columns: new[] { "LoteCafeId", "FechaEdicion" });

            migrationBuilder.CreateIndex(
                name: "IX_Compras_EdicionesConsumoLote_UsuarioId",
                schema: "Compras",
                table: "EdicionesConsumoLote",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Compras_EdicionesConsumoLoteDetalle_CompraCafeId",
                schema: "Compras",
                table: "EdicionesConsumoLoteDetalle",
                column: "CompraCafeId");

            migrationBuilder.CreateIndex(
                name: "IX_Compras_EdicionesConsumoLoteDetalle_EdicionConsumoLoteId",
                schema: "Compras",
                table: "EdicionesConsumoLoteDetalle",
                column: "EdicionConsumoLoteId");

            migrationBuilder.AddForeignKey(
                name: "FK_MovimientosInventarioCompraCafe_EdicionesConsumoLote_EdicionConsumoLoteId",
                schema: "Compras",
                table: "MovimientosInventarioCompraCafe",
                column: "EdicionConsumoLoteId",
                principalSchema: "Compras",
                principalTable: "EdicionesConsumoLote",
                principalColumn: "EdicionConsumoLoteId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MovimientosInventarioCompraCafe_EdicionesConsumoLote_EdicionConsumoLoteId",
                schema: "Compras",
                table: "MovimientosInventarioCompraCafe");

            migrationBuilder.DropTable(
                name: "EdicionesConsumoLoteDetalle",
                schema: "Compras");

            migrationBuilder.DropTable(
                name: "EdicionesConsumoLote",
                schema: "Compras");

            migrationBuilder.DropIndex(
                name: "IX_Compras_MovimientosInventarioCompraCafe_EdicionConsumoLoteId",
                schema: "Compras",
                table: "MovimientosInventarioCompraCafe");

            migrationBuilder.DropIndex(
                name: "UQ_Compras_MovimientosInventarioCompraCafe_ConsumoLote",
                schema: "Compras",
                table: "MovimientosInventarioCompraCafe");

            migrationBuilder.DropColumn(
                name: "ConsumoVigente",
                schema: "Compras",
                table: "MovimientosInventarioCompraCafe");

            migrationBuilder.DropColumn(
                name: "EdicionConsumoLoteId",
                schema: "Compras",
                table: "MovimientosInventarioCompraCafe");

            migrationBuilder.CreateIndex(
                name: "UQ_Compras_MovimientosInventarioCompraCafe_ConsumoLote",
                schema: "Compras",
                table: "MovimientosInventarioCompraCafe",
                columns: new[] { "LoteCafeId", "CompraCafeId" },
                unique: true,
                filter: "[TipoMovimiento] = 3");
        }
    }
}
