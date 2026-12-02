using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCostosCatalogos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Costos");

            migrationBuilder.CreateTable(
                name: "ConceptosCosto",
                schema: "Costos",
                columns: table => new
                {
                    ConceptoCostoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Etapa = table.Column<int>(type: "int", nullable: false),
                    Categoria = table.Column<int>(type: "int", nullable: false),
                    BaseCalculo = table.Column<int>(type: "int", nullable: false),
                    MetodoDistribucion = table.Column<int>(type: "int", nullable: false),
                    RequierePresentacion = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    GeneraEstimadoAutomatico = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    EsSistema = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    Estado = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Orden = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    ActualizadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConceptosCosto", x => x.ConceptoCostoId);
                    table.CheckConstraint("CK_Costos_ConceptosCosto_BaseCalculo", "[BaseCalculo] IN (1, 2, 3, 4, 5, 6, 7)");
                    table.CheckConstraint("CK_Costos_ConceptosCosto_Categoria", "[Categoria] IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 99)");
                    table.CheckConstraint("CK_Costos_ConceptosCosto_Estado", "[Estado] IN (1, 2, 3)");
                    table.CheckConstraint("CK_Costos_ConceptosCosto_Etapa", "[Etapa] IN (1, 2)");
                    table.CheckConstraint("CK_Costos_ConceptosCosto_MetodoDistribucion", "[MetodoDistribucion] IN (1, 2, 3, 4, 5, 6)");
                    table.CheckConstraint("CK_Costos_ConceptosCosto_Orden", "[Orden] >= 0");
                    table.ForeignKey(
                        name: "FK_ConceptosCosto_Usuarios_ActualizadoPorUsuarioId",
                        column: x => x.ActualizadoPorUsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ConceptosCosto_Usuarios_CreadoPorUsuarioId",
                        column: x => x.CreadoPorUsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ParametrosCosteo",
                schema: "Costos",
                columns: table => new
                {
                    ParametroCosteoId = table.Column<int>(type: "int", nullable: false),
                    MargenObjetivoPorcentaje = table.Column<decimal>(type: "decimal(9,4)", nullable: false, defaultValue: 30m),
                    DiasAlertaCostoPendiente = table.Column<int>(type: "int", nullable: false, defaultValue: 7),
                    UmbralVariacionPorcentaje = table.Column<decimal>(type: "decimal(9,4)", nullable: false, defaultValue: 10m),
                    FechaInicioCosteo = table.Column<DateTime>(type: "date", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    ActualizadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParametrosCosteo", x => x.ParametroCosteoId);
                    table.CheckConstraint("CK_Costos_ParametrosCosteo_DiasAlerta", "[DiasAlertaCostoPendiente] >= 1 AND [DiasAlertaCostoPendiente] <= 365");
                    table.CheckConstraint("CK_Costos_ParametrosCosteo_FilaUnica", "[ParametroCosteoId] = 1");
                    table.CheckConstraint("CK_Costos_ParametrosCosteo_MargenObjetivo", "[MargenObjetivoPorcentaje] >= 0 AND [MargenObjetivoPorcentaje] <= 100");
                    table.CheckConstraint("CK_Costos_ParametrosCosteo_UmbralVariacion", "[UmbralVariacionPorcentaje] >= 0 AND [UmbralVariacionPorcentaje] <= 100");
                    table.ForeignKey(
                        name: "FK_ParametrosCosteo_Usuarios_ActualizadoPorUsuarioId",
                        column: x => x.ActualizadoPorUsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParametrosCosteo_Usuarios_CreadoPorUsuarioId",
                        column: x => x.CreadoPorUsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TarifasConcepto",
                schema: "Costos",
                columns: table => new
                {
                    TarifaConceptoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConceptoCostoId = table.Column<int>(type: "int", nullable: false),
                    PresentacionCafeId = table.Column<int>(type: "int", nullable: true),
                    Valor = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    PorcentajeDesperdicio = table.Column<decimal>(type: "decimal(9,4)", nullable: false, defaultValue: 0m),
                    VigenteDesde = table.Column<DateTime>(type: "date", nullable: false),
                    VigenteHasta = table.Column<DateTime>(type: "date", nullable: true),
                    Estado = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Observacion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    ActualizadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TarifasConcepto", x => x.TarifaConceptoId);
                    table.CheckConstraint("CK_Costos_TarifasConcepto_Estado", "[Estado] IN (1, 2, 3)");
                    table.CheckConstraint("CK_Costos_TarifasConcepto_PorcentajeDesperdicio", "[PorcentajeDesperdicio] >= 0 AND [PorcentajeDesperdicio] <= 100");
                    table.CheckConstraint("CK_Costos_TarifasConcepto_Valor", "[Valor] >= 0");
                    table.CheckConstraint("CK_Costos_TarifasConcepto_Vigencia", "[VigenteHasta] IS NULL OR [VigenteHasta] >= [VigenteDesde]");
                    table.ForeignKey(
                        name: "FK_TarifasConcepto_ConceptosCosto_ConceptoCostoId",
                        column: x => x.ConceptoCostoId,
                        principalSchema: "Costos",
                        principalTable: "ConceptosCosto",
                        principalColumn: "ConceptoCostoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TarifasConcepto_PresentacionesCafe_PresentacionCafeId",
                        column: x => x.PresentacionCafeId,
                        principalSchema: "Inventario",
                        principalTable: "PresentacionesCafe",
                        principalColumn: "PresentacionCafeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TarifasConcepto_Usuarios_ActualizadoPorUsuarioId",
                        column: x => x.ActualizadoPorUsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TarifasConcepto_Usuarios_CreadoPorUsuarioId",
                        column: x => x.CreadoPorUsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConceptosCosto_ActualizadoPorUsuarioId",
                schema: "Costos",
                table: "ConceptosCosto",
                column: "ActualizadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_ConceptosCosto_CreadoPorUsuarioId",
                schema: "Costos",
                table: "ConceptosCosto",
                column: "CreadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Costos_ConceptosCosto_EsSistema",
                schema: "Costos",
                table: "ConceptosCosto",
                column: "EsSistema");

            migrationBuilder.CreateIndex(
                name: "IX_Costos_ConceptosCosto_Estado_Orden",
                schema: "Costos",
                table: "ConceptosCosto",
                columns: new[] { "Estado", "Orden" });

            migrationBuilder.CreateIndex(
                name: "UQ_Costos_ConceptosCosto_Codigo",
                schema: "Costos",
                table: "ConceptosCosto",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ParametrosCosteo_ActualizadoPorUsuarioId",
                schema: "Costos",
                table: "ParametrosCosteo",
                column: "ActualizadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_ParametrosCosteo_CreadoPorUsuarioId",
                schema: "Costos",
                table: "ParametrosCosteo",
                column: "CreadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Costos_TarifasConcepto_ConceptoPresentacion",
                schema: "Costos",
                table: "TarifasConcepto",
                columns: new[] { "ConceptoCostoId", "PresentacionCafeId" });

            migrationBuilder.CreateIndex(
                name: "IX_Costos_TarifasConcepto_PresentacionCafeId",
                schema: "Costos",
                table: "TarifasConcepto",
                column: "PresentacionCafeId");

            migrationBuilder.CreateIndex(
                name: "IX_TarifasConcepto_ActualizadoPorUsuarioId",
                schema: "Costos",
                table: "TarifasConcepto",
                column: "ActualizadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_TarifasConcepto_CreadoPorUsuarioId",
                schema: "Costos",
                table: "TarifasConcepto",
                column: "CreadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "UQ_Costos_TarifasConcepto_ConceptoPresentacionVigenteDesde",
                schema: "Costos",
                table: "TarifasConcepto",
                columns: new[] { "ConceptoCostoId", "PresentacionCafeId", "VigenteDesde" },
                unique: true,
                filter: "[Estado] = 1");

            // Concepto de sistema MATERIA_PRIMA: protegido, sin estimado automático.
            migrationBuilder.Sql(
                """
                INSERT INTO [Costos].[ConceptosCosto]
                    ([Codigo], [Nombre], [Descripcion], [Etapa], [Categoria],
                     [BaseCalculo], [MetodoDistribucion], [RequierePresentacion],
                     [GeneraEstimadoAutomatico], [EsSistema], [Estado], [Orden], [CreadoEn])
                VALUES
                    (N'MATERIA_PRIMA', N'Materia prima',
                     N'Costo real de las compras consumidas por el lote.',
                     1, 1, 7, 1, 0, 0, 1, 1, 1, SYSUTCDATETIME());
                """);

            // Fila única de parámetros con la fecha en que se aplica la migración.
            migrationBuilder.Sql(
                """
                INSERT INTO [Costos].[ParametrosCosteo]
                    ([ParametroCosteoId], [MargenObjetivoPorcentaje],
                     [DiasAlertaCostoPendiente], [UmbralVariacionPorcentaje],
                     [FechaInicioCosteo], [CreadoEn])
                VALUES
                    (1, 30, 7, 10, CAST(SYSUTCDATETIME() AS date), SYSUTCDATETIME());
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ParametrosCosteo",
                schema: "Costos");

            migrationBuilder.DropTable(
                name: "TarifasConcepto",
                schema: "Costos");

            migrationBuilder.DropTable(
                name: "ConceptosCosto",
                schema: "Costos");
        }
    }
}
