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

            // Se usa SQL dinámico para que el script idempotente, que agrupa los
            // comandos de la migración en un solo lote, compile las columnas
            // recién agregadas en tiempo de ejecución.
            migrationBuilder.Sql(
                "EXEC(N'UPDATE [Compras].[TiposCompraCafe] SET [PorcentajePrecioCarga] = 100, [ValorAdicionalPorKg] = 0;');");

            migrationBuilder.Sql(
                "EXEC(N'UPDATE [Compras].[TiposCompraCafe] SET [PorcentajePrecioCarga] = 50, [ValorAdicionalPorKg] = 0 WHERE [Codigo] = N''LAVADO'';');");

            migrationBuilder.Sql(
                "EXEC(N'UPDATE [Compras].[TiposCompraCafe] SET [PorcentajePrecioCarga] = 50, [ValorAdicionalPorKg] = 500 WHERE [Codigo] = N''OREADO'';');");

            migrationBuilder.Sql(
                "EXEC(N'UPDATE [Compras].[ComprasCafe] SET [PorcentajePrecioCargaAplicado] = 100, [ValorAdicionalPorKgAplicado] = 0;');");

            migrationBuilder.Sql(
                """
                EXEC(N'ALTER TABLE [Compras].[TiposCompraCafe] ALTER COLUMN [PorcentajePrecioCarga] decimal(9,4) NOT NULL;');
                EXEC(N'ALTER TABLE [Compras].[TiposCompraCafe] ALTER COLUMN [ValorAdicionalPorKg] decimal(18,4) NOT NULL;');
                EXEC(N'ALTER TABLE [Compras].[ComprasCafe] ALTER COLUMN [PorcentajePrecioCargaAplicado] decimal(9,4) NOT NULL;');
                EXEC(N'ALTER TABLE [Compras].[ComprasCafe] ALTER COLUMN [ValorAdicionalPorKgAplicado] decimal(18,4) NOT NULL;');

                EXEC(N'ALTER TABLE [Compras].[TiposCompraCafe] ADD CONSTRAINT [CK_Compras_TiposCompraCafe_PorcentajePrecioCarga] CHECK ([PorcentajePrecioCarga] > 0 AND [PorcentajePrecioCarga] <= 100);');
                EXEC(N'ALTER TABLE [Compras].[TiposCompraCafe] ADD CONSTRAINT [CK_Compras_TiposCompraCafe_ValorAdicionalPorKg] CHECK ([ValorAdicionalPorKg] >= 0);');
                EXEC(N'ALTER TABLE [Compras].[ComprasCafe] ADD CONSTRAINT [CK_Compras_ComprasCafe_PorcentajePrecioCargaAplicado] CHECK ([PorcentajePrecioCargaAplicado] > 0 AND [PorcentajePrecioCargaAplicado] <= 100);');
                EXEC(N'ALTER TABLE [Compras].[ComprasCafe] ADD CONSTRAINT [CK_Compras_ComprasCafe_ValorAdicionalPorKgAplicado] CHECK ([ValorAdicionalPorKgAplicado] >= 0);');
                """);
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
