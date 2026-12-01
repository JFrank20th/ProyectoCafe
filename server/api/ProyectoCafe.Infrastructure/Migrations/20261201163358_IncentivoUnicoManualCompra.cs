using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class IncentivoUnicoManualCompra : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Limpieza histórica aprobada: se borran los incentivos aplicados
            // sin recalcular ValorBase, ValorIncentivos ni TotalPagar.
            migrationBuilder.Sql(
                "DELETE FROM [Compras].[ComprasCafeIncentivos];");

            migrationBuilder.DropForeignKey(
                name: "FK_ComprasCafeIncentivos_IncentivosCompraCafe_IncentivoCompraCafeId",
                schema: "Compras",
                table: "ComprasCafeIncentivos");

            migrationBuilder.DropIndex(
                name: "IX_ComprasCafeIncentivos_IncentivoCompraCafeId",
                schema: "Compras",
                table: "ComprasCafeIncentivos");

            migrationBuilder.DropIndex(
                name: "UQ_Compras_ComprasCafeIncentivos_CompraIncentivo",
                schema: "Compras",
                table: "ComprasCafeIncentivos");

            migrationBuilder.DropColumn(
                name: "CodigoAplicado",
                schema: "Compras",
                table: "ComprasCafeIncentivos");

            migrationBuilder.DropColumn(
                name: "IncentivoCompraCafeId",
                schema: "Compras",
                table: "ComprasCafeIncentivos");

            migrationBuilder.DropColumn(
                name: "NombreAplicado",
                schema: "Compras",
                table: "ComprasCafeIncentivos");

            migrationBuilder.CreateIndex(
                name: "UQ_Compras_ComprasCafeIncentivos_CompraCafeId",
                schema: "Compras",
                table: "ComprasCafeIncentivos",
                column: "CompraCafeId",
                unique: true);

            migrationBuilder.DropTable(
                name: "IncentivosCompraCafe",
                schema: "Compras");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UQ_Compras_ComprasCafeIncentivos_CompraCafeId",
                schema: "Compras",
                table: "ComprasCafeIncentivos");

            migrationBuilder.AddColumn<string>(
                name: "CodigoAplicado",
                schema: "Compras",
                table: "ComprasCafeIncentivos",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "IncentivoCompraCafeId",
                schema: "Compras",
                table: "ComprasCafeIncentivos",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "NombreAplicado",
                schema: "Compras",
                table: "ComprasCafeIncentivos",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "IncentivosCompraCafe",
                schema: "Compras",
                columns: table => new
                {
                    IncentivoCompraCafeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    Estado = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Modalidad = table.Column<int>(type: "int", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    Valor = table.Column<decimal>(type: "decimal(18,4)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IncentivosCompraCafe", x => x.IncentivoCompraCafeId);
                    table.CheckConstraint("CK_Compras_IncentivosCompraCafe_Valor", "[Valor] > 0");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ComprasCafeIncentivos_IncentivoCompraCafeId",
                schema: "Compras",
                table: "ComprasCafeIncentivos",
                column: "IncentivoCompraCafeId");

            migrationBuilder.CreateIndex(
                name: "UQ_Compras_ComprasCafeIncentivos_CompraIncentivo",
                schema: "Compras",
                table: "ComprasCafeIncentivos",
                columns: new[] { "CompraCafeId", "IncentivoCompraCafeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Compras_IncentivosCompraCafe_Codigo",
                schema: "Compras",
                table: "IncentivosCompraCafe",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Compras_IncentivosCompraCafe_Nombre",
                schema: "Compras",
                table: "IncentivosCompraCafe",
                column: "Nombre",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ComprasCafeIncentivos_IncentivosCompraCafe_IncentivoCompraCafeId",
                schema: "Compras",
                table: "ComprasCafeIncentivos",
                column: "IncentivoCompraCafeId",
                principalSchema: "Compras",
                principalTable: "IncentivosCompraCafe",
                principalColumn: "IncentivoCompraCafeId",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
