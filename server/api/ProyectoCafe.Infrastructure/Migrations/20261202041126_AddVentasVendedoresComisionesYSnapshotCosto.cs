using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddVentasVendedoresComisionesYSnapshotCosto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "VendedorId",
                schema: "Ventas",
                table: "Ventas",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CostoMateriaPrimaTotalAplicado",
                schema: "Ventas",
                table: "VentaDetalles",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CostoProduccionTotalAplicado",
                schema: "Ventas",
                table: "VentaDetalles",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CostoUnitarioMateriaPrimaAplicado",
                schema: "Ventas",
                table: "VentaDetalles",
                type: "decimal(18,6)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CostoUnitarioProduccionAplicado",
                schema: "Ventas",
                table: "VentaDetalles",
                type: "decimal(18,6)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LoteCafeId",
                schema: "Ventas",
                table: "VentaDetalles",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TipoCosteoAplicado",
                schema: "Ventas",
                table: "VentaDetalles",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ReglasComision",
                schema: "Ventas",
                columns: table => new
                {
                    ReglaComisionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Modalidad = table.Column<int>(type: "int", nullable: false),
                    Valor = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    VigenteDesde = table.Column<DateTime>(type: "date", nullable: false),
                    VigenteHasta = table.Column<DateTime>(type: "date", nullable: true),
                    Estado = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Observacion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReglasComision", x => x.ReglaComisionId);
                    table.CheckConstraint("CK_Ventas_ReglasComision_Estado", "[Estado] IN (1, 2, 3)");
                    table.CheckConstraint("CK_Ventas_ReglasComision_Modalidad", "[Modalidad] IN (1, 2, 3, 4)");
                    table.CheckConstraint("CK_Ventas_ReglasComision_Valor", "[Valor] >= 0 AND ([Modalidad] NOT IN (1, 4) OR [Valor] <= 100)");
                    table.CheckConstraint("CK_Ventas_ReglasComision_Vigencia", "[VigenteHasta] IS NULL OR [VigenteHasta] >= [VigenteDesde]");
                });

            migrationBuilder.CreateTable(
                name: "Vendedores",
                schema: "Ventas",
                columns: table => new
                {
                    VendedorId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Documento = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    UsuarioId = table.Column<int>(type: "int", nullable: true),
                    ReglaComisionId = table.Column<int>(type: "int", nullable: true),
                    Estado = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vendedores", x => x.VendedorId);
                    table.CheckConstraint("CK_Ventas_Vendedores_Estado", "[Estado] IN (1, 2, 3)");
                    table.ForeignKey(
                        name: "FK_Vendedores_ReglasComision_ReglaComisionId",
                        column: x => x.ReglaComisionId,
                        principalSchema: "Ventas",
                        principalTable: "ReglasComision",
                        principalColumn: "ReglaComisionId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Vendedores_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ComisionesVenta",
                schema: "Ventas",
                columns: table => new
                {
                    ComisionVentaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VentaId = table.Column<int>(type: "int", nullable: false),
                    VendedorId = table.Column<int>(type: "int", nullable: false),
                    ReglaComisionId = table.Column<int>(type: "int", nullable: true),
                    VendedorNombreAplicado = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ModalidadAplicada = table.Column<int>(type: "int", nullable: false),
                    ValorAplicado = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    BaseCalculo = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Monto = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    EstadoComision = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    FechaCalculo = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                    FechaPago = table.Column<DateTime>(type: "date", nullable: true),
                    ReferenciaPago = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AnuladaEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    MotivoAnulacion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    UsuarioId = table.Column<int>(type: "int", nullable: true),
                    Observacion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComisionesVenta", x => x.ComisionVentaId);
                    table.CheckConstraint("CK_Ventas_ComisionesVenta_Estado", "[EstadoComision] IN (1, 2, 3)");
                    table.CheckConstraint("CK_Ventas_ComisionesVenta_Modalidad", "[ModalidadAplicada] IN (1, 2, 3, 4)");
                    table.CheckConstraint("CK_Ventas_ComisionesVenta_Monto", "[Monto] >= 0");
                    table.CheckConstraint("CK_Ventas_ComisionesVenta_ValorAplicado", "[ValorAplicado] >= 0");
                    table.ForeignKey(
                        name: "FK_ComisionesVenta_ReglasComision_ReglaComisionId",
                        column: x => x.ReglaComisionId,
                        principalSchema: "Ventas",
                        principalTable: "ReglasComision",
                        principalColumn: "ReglaComisionId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComisionesVenta_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComisionesVenta_Vendedores_VendedorId",
                        column: x => x.VendedorId,
                        principalSchema: "Ventas",
                        principalTable: "Vendedores",
                        principalColumn: "VendedorId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComisionesVenta_Ventas_VentaId",
                        column: x => x.VentaId,
                        principalSchema: "Ventas",
                        principalTable: "Ventas",
                        principalColumn: "VentaId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_Ventas_VendedorId",
                schema: "Ventas",
                table: "Ventas",
                column: "VendedorId");

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_VentaDetalles_LoteCafeId",
                schema: "Ventas",
                table: "VentaDetalles",
                column: "LoteCafeId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Ventas_VentaDetalles_Costos",
                schema: "Ventas",
                table: "VentaDetalles",
                sql: "([CostoUnitarioMateriaPrimaAplicado] IS NULL OR [CostoUnitarioMateriaPrimaAplicado] >= 0) AND ([CostoUnitarioProduccionAplicado] IS NULL OR [CostoUnitarioProduccionAplicado] >= 0) AND ([CostoMateriaPrimaTotalAplicado] IS NULL OR [CostoMateriaPrimaTotalAplicado] >= 0) AND ([CostoProduccionTotalAplicado] IS NULL OR [CostoProduccionTotalAplicado] >= 0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Ventas_VentaDetalles_TipoCosteoAplicado",
                schema: "Ventas",
                table: "VentaDetalles",
                sql: "[TipoCosteoAplicado] IS NULL OR [TipoCosteoAplicado] IN (1, 2, 3, 4)");

            migrationBuilder.CreateIndex(
                name: "IX_ComisionesVenta_ReglaComisionId",
                schema: "Ventas",
                table: "ComisionesVenta",
                column: "ReglaComisionId");

            migrationBuilder.CreateIndex(
                name: "IX_ComisionesVenta_UsuarioId",
                schema: "Ventas",
                table: "ComisionesVenta",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_ComisionesVenta_EstadoComision",
                schema: "Ventas",
                table: "ComisionesVenta",
                column: "EstadoComision");

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_ComisionesVenta_FechaCalculo",
                schema: "Ventas",
                table: "ComisionesVenta",
                column: "FechaCalculo");

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_ComisionesVenta_VendedorId",
                schema: "Ventas",
                table: "ComisionesVenta",
                column: "VendedorId");

            migrationBuilder.CreateIndex(
                name: "UQ_Ventas_ComisionesVenta_VentaId",
                schema: "Ventas",
                table: "ComisionesVenta",
                column: "VentaId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_ReglasComision_NombreVigenteDesde",
                schema: "Ventas",
                table: "ReglasComision",
                columns: new[] { "Nombre", "VigenteDesde" });

            migrationBuilder.CreateIndex(
                name: "IX_Vendedores_UsuarioId",
                schema: "Ventas",
                table: "Vendedores",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_Vendedores_Estado",
                schema: "Ventas",
                table: "Vendedores",
                column: "Estado");

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_Vendedores_Nombre",
                schema: "Ventas",
                table: "Vendedores",
                column: "Nombre");

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_Vendedores_ReglaComisionId",
                schema: "Ventas",
                table: "Vendedores",
                column: "ReglaComisionId");

            migrationBuilder.AddForeignKey(
                name: "FK_VentaDetalles_LotesCafeTerminado_LoteCafeId",
                schema: "Ventas",
                table: "VentaDetalles",
                column: "LoteCafeId",
                principalSchema: "Inventario",
                principalTable: "LotesCafeTerminado",
                principalColumn: "LoteCafeId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Ventas_Vendedores_VendedorId",
                schema: "Ventas",
                table: "Ventas",
                column: "VendedorId",
                principalSchema: "Ventas",
                principalTable: "Vendedores",
                principalColumn: "VendedorId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_VentaDetalles_LotesCafeTerminado_LoteCafeId",
                schema: "Ventas",
                table: "VentaDetalles");

            migrationBuilder.DropForeignKey(
                name: "FK_Ventas_Vendedores_VendedorId",
                schema: "Ventas",
                table: "Ventas");

            migrationBuilder.DropTable(
                name: "ComisionesVenta",
                schema: "Ventas");

            migrationBuilder.DropTable(
                name: "Vendedores",
                schema: "Ventas");

            migrationBuilder.DropTable(
                name: "ReglasComision",
                schema: "Ventas");

            migrationBuilder.DropIndex(
                name: "IX_Ventas_Ventas_VendedorId",
                schema: "Ventas",
                table: "Ventas");

            migrationBuilder.DropIndex(
                name: "IX_Ventas_VentaDetalles_LoteCafeId",
                schema: "Ventas",
                table: "VentaDetalles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Ventas_VentaDetalles_Costos",
                schema: "Ventas",
                table: "VentaDetalles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Ventas_VentaDetalles_TipoCosteoAplicado",
                schema: "Ventas",
                table: "VentaDetalles");

            migrationBuilder.DropColumn(
                name: "VendedorId",
                schema: "Ventas",
                table: "Ventas");

            migrationBuilder.DropColumn(
                name: "CostoMateriaPrimaTotalAplicado",
                schema: "Ventas",
                table: "VentaDetalles");

            migrationBuilder.DropColumn(
                name: "CostoProduccionTotalAplicado",
                schema: "Ventas",
                table: "VentaDetalles");

            migrationBuilder.DropColumn(
                name: "CostoUnitarioMateriaPrimaAplicado",
                schema: "Ventas",
                table: "VentaDetalles");

            migrationBuilder.DropColumn(
                name: "CostoUnitarioProduccionAplicado",
                schema: "Ventas",
                table: "VentaDetalles");

            migrationBuilder.DropColumn(
                name: "LoteCafeId",
                schema: "Ventas",
                table: "VentaDetalles");

            migrationBuilder.DropColumn(
                name: "TipoCosteoAplicado",
                schema: "Ventas",
                table: "VentaDetalles");
        }
    }
}
