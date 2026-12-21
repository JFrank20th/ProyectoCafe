using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <summary>
    /// Permite conservar múltiples ajustes de costo de venta por fila de costo
    /// y línea de venta. Cada edición o eliminación de un costo posterior a la
    /// venta agrega un ajuste compensatorio en lugar de sobrescribir el anterior.
    /// </summary>
    public partial class AjustesCostoVentaHistorialEdicionCostos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UQ_Costos_AjustesCostoVenta_CostoLoteDetalle",
                schema: "Costos",
                table: "AjustesCostoVenta");

            migrationBuilder.CreateIndex(
                name: "IX_Costos_AjustesCostoVenta_CostoLoteDetalle",
                schema: "Costos",
                table: "AjustesCostoVenta",
                columns: new[] { "CostoLoteId", "VentaDetalleId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Costos_AjustesCostoVenta_CostoLoteDetalle",
                schema: "Costos",
                table: "AjustesCostoVenta");

            migrationBuilder.CreateIndex(
                name: "UQ_Costos_AjustesCostoVenta_CostoLoteDetalle",
                schema: "Costos",
                table: "AjustesCostoVenta",
                columns: new[] { "CostoLoteId", "VentaDetalleId" },
                unique: true);
        }
    }
}
