using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCostosLote : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CostosLote",
                schema: "Costos",
                columns: table => new
                {
                    CostoLoteId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LoteCafeId = table.Column<int>(type: "int", nullable: false),
                    ConceptoCostoId = table.Column<int>(type: "int", nullable: false),
                    PresentacionCafeId = table.Column<int>(type: "int", nullable: true),
                    TipoCafeId = table.Column<int>(type: "int", nullable: true),
                    EtapaAplicada = table.Column<int>(type: "int", nullable: false),
                    CategoriaAplicada = table.Column<int>(type: "int", nullable: false),
                    ConceptoCodigoAplicado = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ConceptoNombreAplicado = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    TipoCosteo = table.Column<int>(type: "int", nullable: false),
                    OrigenCosto = table.Column<int>(type: "int", nullable: false),
                    MovimientoInventarioCompraCafeId = table.Column<int>(type: "int", nullable: true),
                    CostoRelacionadoId = table.Column<int>(type: "int", nullable: true),
                    BaseCantidad = table.Column<decimal>(type: "decimal(18,3)", nullable: true),
                    TarifaAplicada = table.Column<decimal>(type: "decimal(18,4)", nullable: true),
                    PorcentajeDesperdicioAplicado = table.Column<decimal>(type: "decimal(9,4)", nullable: false, defaultValue: 0m),
                    Monto = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    FechaCosto = table.Column<DateTime>(type: "date", nullable: false),
                    EstadoCosto = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    ProveedorNombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReferenciaDocumento = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Observacion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    UsuarioId = table.Column<int>(type: "int", nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CostosLote", x => x.CostoLoteId);
                    table.CheckConstraint("CK_Costos_CostosLote_BaseCantidad", "[BaseCantidad] IS NULL OR [BaseCantidad] >= 0");
                    table.CheckConstraint("CK_Costos_CostosLote_Categoria", "[CategoriaAplicada] IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 99)");
                    table.CheckConstraint("CK_Costos_CostosLote_EstadoCosto", "[EstadoCosto] IN (1, 2)");
                    table.CheckConstraint("CK_Costos_CostosLote_Etapa", "[EtapaAplicada] IN (1, 2)");
                    table.CheckConstraint("CK_Costos_CostosLote_Monto", "([TipoCosteo] = 3 AND [Monto] <> 0) OR ([TipoCosteo] IN (1, 2) AND [Monto] >= 0)");
                    table.CheckConstraint("CK_Costos_CostosLote_OrigenCosto", "[OrigenCosto] IN (1, 2, 3, 4)");
                    table.CheckConstraint("CK_Costos_CostosLote_PorcentajeDesperdicio", "[PorcentajeDesperdicioAplicado] >= 0 AND [PorcentajeDesperdicioAplicado] <= 100");
                    table.CheckConstraint("CK_Costos_CostosLote_TarifaAplicada", "[TarifaAplicada] IS NULL OR [TarifaAplicada] >= 0");
                    table.CheckConstraint("CK_Costos_CostosLote_TipoCosteo", "[TipoCosteo] IN (1, 2, 3)");
                    table.ForeignKey(
                        name: "FK_CostosLote_ConceptosCosto_ConceptoCostoId",
                        column: x => x.ConceptoCostoId,
                        principalSchema: "Costos",
                        principalTable: "ConceptosCosto",
                        principalColumn: "ConceptoCostoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CostosLote_CostosLote_CostoRelacionadoId",
                        column: x => x.CostoRelacionadoId,
                        principalSchema: "Costos",
                        principalTable: "CostosLote",
                        principalColumn: "CostoLoteId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CostosLote_LotesCafeTerminado_LoteCafeId",
                        column: x => x.LoteCafeId,
                        principalSchema: "Inventario",
                        principalTable: "LotesCafeTerminado",
                        principalColumn: "LoteCafeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CostosLote_MovimientosInventarioCompraCafe_MovimientoInventarioCompraCafeId",
                        column: x => x.MovimientoInventarioCompraCafeId,
                        principalSchema: "Compras",
                        principalTable: "MovimientosInventarioCompraCafe",
                        principalColumn: "MovimientoInventarioCompraCafeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CostosLote_PresentacionesCafe_PresentacionCafeId",
                        column: x => x.PresentacionCafeId,
                        principalSchema: "Inventario",
                        principalTable: "PresentacionesCafe",
                        principalColumn: "PresentacionCafeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CostosLote_TiposCafe_TipoCafeId",
                        column: x => x.TipoCafeId,
                        principalSchema: "Inventario",
                        principalTable: "TiposCafe",
                        principalColumn: "TipoCafeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CostosLote_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Costos_CostosLote_ConceptoCostoId",
                schema: "Costos",
                table: "CostosLote",
                column: "ConceptoCostoId");

            migrationBuilder.CreateIndex(
                name: "IX_Costos_CostosLote_CostoRelacionadoId",
                schema: "Costos",
                table: "CostosLote",
                column: "CostoRelacionadoId");

            migrationBuilder.CreateIndex(
                name: "IX_Costos_CostosLote_LoteCafeId",
                schema: "Costos",
                table: "CostosLote",
                column: "LoteCafeId");

            migrationBuilder.CreateIndex(
                name: "IX_Costos_CostosLote_PresentacionTipo",
                schema: "Costos",
                table: "CostosLote",
                columns: new[] { "PresentacionCafeId", "TipoCafeId" });

            migrationBuilder.CreateIndex(
                name: "IX_CostosLote_TipoCafeId",
                schema: "Costos",
                table: "CostosLote",
                column: "TipoCafeId");

            migrationBuilder.CreateIndex(
                name: "IX_CostosLote_UsuarioId",
                schema: "Costos",
                table: "CostosLote",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "UQ_Costos_CostosLote_Estimado",
                schema: "Costos",
                table: "CostosLote",
                columns: new[] { "LoteCafeId", "ConceptoCostoId", "PresentacionCafeId", "TipoCafeId" },
                unique: true,
                filter: "[TipoCosteo] = 1 AND [EstadoCosto] = 1");

            migrationBuilder.CreateIndex(
                name: "UQ_Costos_CostosLote_MovimientoMateriaPrima",
                schema: "Costos",
                table: "CostosLote",
                column: "MovimientoInventarioCompraCafeId",
                unique: true,
                filter: "[MovimientoInventarioCompraCafeId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CostosLote",
                schema: "Costos");
        }
    }
}
