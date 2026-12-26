using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarObsequioVentaDetalle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EsObsequio",
                schema: "Ventas",
                table: "VentaDetalles",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "MotivoObsequio",
                schema: "Ventas",
                table: "VentaDetalles",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PrecioReferenciaUnitario",
                schema: "Ventas",
                table: "VentaDetalles",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Ventas_VentaDetalles_Obsequio",
                schema: "Ventas",
                table: "VentaDetalles",
                sql: "[EsObsequio] = 0 OR ([PrecioUnitario] = 0 AND [Subtotal] = 0 AND [MotivoObsequio] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Ventas_PreciosVenta_Precio",
                schema: "Ventas",
                table: "PreciosVenta",
                sql: "[Precio] > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Ventas_VentaDetalles_Obsequio",
                schema: "Ventas",
                table: "VentaDetalles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Ventas_PreciosVenta_Precio",
                schema: "Ventas",
                table: "PreciosVenta");

            migrationBuilder.DropColumn(
                name: "EsObsequio",
                schema: "Ventas",
                table: "VentaDetalles");

            migrationBuilder.DropColumn(
                name: "MotivoObsequio",
                schema: "Ventas",
                table: "VentaDetalles");

            migrationBuilder.DropColumn(
                name: "PrecioReferenciaUnitario",
                schema: "Ventas",
                table: "VentaDetalles");
        }
    }
}
