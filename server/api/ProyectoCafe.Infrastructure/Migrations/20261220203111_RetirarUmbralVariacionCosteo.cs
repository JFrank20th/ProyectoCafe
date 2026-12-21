using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RetirarUmbralVariacionCosteo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Costos_ParametrosCosteo_UmbralVariacion",
                schema: "Costos",
                table: "ParametrosCosteo");

            migrationBuilder.DropColumn(
                name: "UmbralVariacionPorcentaje",
                schema: "Costos",
                table: "ParametrosCosteo");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "UmbralVariacionPorcentaje",
                schema: "Costos",
                table: "ParametrosCosteo",
                type: "decimal(9,4)",
                nullable: false,
                defaultValue: 10m);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Costos_ParametrosCosteo_UmbralVariacion",
                schema: "Costos",
                table: "ParametrosCosteo",
                sql: "[UmbralVariacionPorcentaje] >= 0 AND [UmbralVariacionPorcentaje] <= 100");
        }
    }
}
