using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarDescuentoVentaDetalle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DescuentoMonto",
                schema: "Ventas",
                table: "VentaDetalles",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "DescuentoPorcentaje",
                schema: "Ventas",
                table: "VentaDetalles",
                type: "decimal(9,4)",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Ventas_VentaDetalles_DescuentoMontoNoNegativo",
                schema: "Ventas",
                table: "VentaDetalles",
                sql: "[DescuentoMonto] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Ventas_VentaDetalles_DescuentoMontoMenorSubtotal",
                schema: "Ventas",
                table: "VentaDetalles",
                sql: "[DescuentoMonto] = 0 OR [DescuentoMonto] < [Subtotal]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Ventas_VentaDetalles_DescuentoPorcentaje",
                schema: "Ventas",
                table: "VentaDetalles",
                sql: "[DescuentoPorcentaje] IS NULL OR ([DescuentoPorcentaje] > 0 AND [DescuentoPorcentaje] < 100)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Ventas_VentaDetalles_DescuentoObsequio",
                schema: "Ventas",
                table: "VentaDetalles",
                sql: "[EsObsequio] = 0 OR [DescuentoMonto] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Ventas_VentaDetalles_DescuentoObsequio",
                schema: "Ventas",
                table: "VentaDetalles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Ventas_VentaDetalles_DescuentoPorcentaje",
                schema: "Ventas",
                table: "VentaDetalles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Ventas_VentaDetalles_DescuentoMontoMenorSubtotal",
                schema: "Ventas",
                table: "VentaDetalles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Ventas_VentaDetalles_DescuentoMontoNoNegativo",
                schema: "Ventas",
                table: "VentaDetalles");

            migrationBuilder.DropColumn(
                name: "DescuentoMonto",
                schema: "Ventas",
                table: "VentaDetalles");

            migrationBuilder.DropColumn(
                name: "DescuentoPorcentaje",
                schema: "Ventas",
                table: "VentaDetalles");
        }
    }
}
