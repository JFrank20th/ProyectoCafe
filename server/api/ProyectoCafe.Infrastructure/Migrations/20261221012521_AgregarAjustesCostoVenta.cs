using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarAjustesCostoVenta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AjustesCostoVenta",
                schema: "Costos",
                columns: table => new
                {
                    AjusteCostoVentaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CostoLoteId = table.Column<int>(type: "int", nullable: false),
                    VentaId = table.Column<int>(type: "int", nullable: false),
                    VentaDetalleId = table.Column<int>(type: "int", nullable: false),
                    CantidadPaquetes = table.Column<int>(type: "int", nullable: false),
                    CostoUnitarioAnterior = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    CostoUnitarioNuevo = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    Monto = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    FechaAjuste = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: true),
                    Observacion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AjustesCostoVenta", x => x.AjusteCostoVentaId);
                    table.CheckConstraint("CK_Costos_AjustesCostoVenta_CantidadPaquetes", "[CantidadPaquetes] > 0");
                    table.CheckConstraint("CK_Costos_AjustesCostoVenta_CostosUnitarios", "[CostoUnitarioAnterior] >= 0 AND [CostoUnitarioNuevo] >= 0");
                    table.CheckConstraint("CK_Costos_AjustesCostoVenta_Monto", "[Monto] <> 0");
                    table.ForeignKey(
                        name: "FK_AjustesCostoVenta_CostosLote_CostoLoteId",
                        column: x => x.CostoLoteId,
                        principalSchema: "Costos",
                        principalTable: "CostosLote",
                        principalColumn: "CostoLoteId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AjustesCostoVenta_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AjustesCostoVenta_VentaDetalles_VentaDetalleId",
                        column: x => x.VentaDetalleId,
                        principalSchema: "Ventas",
                        principalTable: "VentaDetalles",
                        principalColumn: "VentaDetalleId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AjustesCostoVenta_Ventas_VentaId",
                        column: x => x.VentaId,
                        principalSchema: "Ventas",
                        principalTable: "Ventas",
                        principalColumn: "VentaId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AjustesCostoVenta_UsuarioId",
                schema: "Costos",
                table: "AjustesCostoVenta",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Costos_AjustesCostoVenta_VentaDetalleId",
                schema: "Costos",
                table: "AjustesCostoVenta",
                column: "VentaDetalleId");

            migrationBuilder.CreateIndex(
                name: "IX_Costos_AjustesCostoVenta_VentaId",
                schema: "Costos",
                table: "AjustesCostoVenta",
                column: "VentaId");

            migrationBuilder.CreateIndex(
                name: "UQ_Costos_AjustesCostoVenta_CostoLoteDetalle",
                schema: "Costos",
                table: "AjustesCostoVenta",
                columns: new[] { "CostoLoteId", "VentaDetalleId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AjustesCostoVenta",
                schema: "Costos");
        }
    }
}
