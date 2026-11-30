using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarParametrosLiquidacionTipoCompra : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "PorcentajePrecioCarga",
                schema: "Compras",
                table: "TiposCompraCafe",
                type: "decimal(9,4)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ValorAdicionalPorKg",
                schema: "Compras",
                table: "TiposCompraCafe",
                type: "decimal(18,4)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PorcentajePrecioCargaAplicado",
                schema: "Compras",
                table: "ComprasCafe",
                type: "decimal(9,4)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ValorAdicionalPorKgAplicado",
                schema: "Compras",
                table: "ComprasCafe",
                type: "decimal(18,4)",
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE [Compras].[TiposCompraCafe] SET [PorcentajePrecioCarga] = 100, [ValorAdicionalPorKg] = 0;");

            migrationBuilder.Sql(
                "UPDATE [Compras].[TiposCompraCafe] SET [PorcentajePrecioCarga] = 50, [ValorAdicionalPorKg] = 0 WHERE [Codigo] = N'LAVADO';");

            migrationBuilder.Sql(
                "UPDATE [Compras].[TiposCompraCafe] SET [PorcentajePrecioCarga] = 50, [ValorAdicionalPorKg] = 500 WHERE [Codigo] = N'OREADO';");

            migrationBuilder.Sql(
                "UPDATE [Compras].[ComprasCafe] SET [PorcentajePrecioCargaAplicado] = 100, [ValorAdicionalPorKgAplicado] = 0;");

            migrationBuilder.AlterColumn<decimal>(
                name: "PorcentajePrecioCarga",
                schema: "Compras",
                table: "TiposCompraCafe",
                type: "decimal(9,4)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(9,4)",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "ValorAdicionalPorKg",
                schema: "Compras",
                table: "TiposCompraCafe",
                type: "decimal(18,4)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "PorcentajePrecioCargaAplicado",
                schema: "Compras",
                table: "ComprasCafe",
                type: "decimal(9,4)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(9,4)",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "ValorAdicionalPorKgAplicado",
                schema: "Compras",
                table: "ComprasCafe",
                type: "decimal(18,4)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)",
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Compras_TiposCompraCafe_PorcentajePrecioCarga",
                schema: "Compras",
                table: "TiposCompraCafe",
                sql: "[PorcentajePrecioCarga] > 0 AND [PorcentajePrecioCarga] <= 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Compras_TiposCompraCafe_ValorAdicionalPorKg",
                schema: "Compras",
                table: "TiposCompraCafe",
                sql: "[ValorAdicionalPorKg] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Compras_ComprasCafe_PorcentajePrecioCargaAplicado",
                schema: "Compras",
                table: "ComprasCafe",
                sql: "[PorcentajePrecioCargaAplicado] > 0 AND [PorcentajePrecioCargaAplicado] <= 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Compras_ComprasCafe_ValorAdicionalPorKgAplicado",
                schema: "Compras",
                table: "ComprasCafe",
                sql: "[ValorAdicionalPorKgAplicado] >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Compras_TiposCompraCafe_PorcentajePrecioCarga",
                schema: "Compras",
                table: "TiposCompraCafe");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Compras_TiposCompraCafe_ValorAdicionalPorKg",
                schema: "Compras",
                table: "TiposCompraCafe");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Compras_ComprasCafe_PorcentajePrecioCargaAplicado",
                schema: "Compras",
                table: "ComprasCafe");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Compras_ComprasCafe_ValorAdicionalPorKgAplicado",
                schema: "Compras",
                table: "ComprasCafe");

            migrationBuilder.DropColumn(
                name: "PorcentajePrecioCarga",
                schema: "Compras",
                table: "TiposCompraCafe");

            migrationBuilder.DropColumn(
                name: "ValorAdicionalPorKg",
                schema: "Compras",
                table: "TiposCompraCafe");

            migrationBuilder.DropColumn(
                name: "PorcentajePrecioCargaAplicado",
                schema: "Compras",
                table: "ComprasCafe");

            migrationBuilder.DropColumn(
                name: "ValorAdicionalPorKgAplicado",
                schema: "Compras",
                table: "ComprasCafe");
        }
    }
}
