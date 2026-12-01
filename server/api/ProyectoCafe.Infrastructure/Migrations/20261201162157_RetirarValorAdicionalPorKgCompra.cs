using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RetirarValorAdicionalPorKgCompra : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Compras_TiposCompraCafe_ValorAdicionalPorKg",
                schema: "Compras",
                table: "TiposCompraCafe");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Compras_ComprasCafe_ValorAdicionalPorKgAplicado",
                schema: "Compras",
                table: "ComprasCafe");

            migrationBuilder.DropColumn(
                name: "ValorAdicionalPorKg",
                schema: "Compras",
                table: "TiposCompraCafe");

            migrationBuilder.DropColumn(
                name: "ValorAdicionalPorKgAplicado",
                schema: "Compras",
                table: "ComprasCafe");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "ValorAdicionalPorKg",
                schema: "Compras",
                table: "TiposCompraCafe",
                type: "decimal(18,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ValorAdicionalPorKgAplicado",
                schema: "Compras",
                table: "ComprasCafe",
                type: "decimal(18,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Compras_TiposCompraCafe_ValorAdicionalPorKg",
                schema: "Compras",
                table: "TiposCompraCafe",
                sql: "[ValorAdicionalPorKg] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Compras_ComprasCafe_ValorAdicionalPorKgAplicado",
                schema: "Compras",
                table: "ComprasCafe",
                sql: "[ValorAdicionalPorKgAplicado] >= 0");
        }
    }
}
