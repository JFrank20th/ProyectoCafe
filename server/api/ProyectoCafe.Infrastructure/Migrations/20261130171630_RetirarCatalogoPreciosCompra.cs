using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RetirarCatalogoPreciosCompra : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ComprasCafe_PreciosCompraCafe_PrecioCompraCafeId",
                schema: "Compras",
                table: "ComprasCafe");

            migrationBuilder.DropIndex(
                name: "IX_ComprasCafe_PrecioCompraCafeId",
                schema: "Compras",
                table: "ComprasCafe");

            migrationBuilder.DropColumn(
                name: "PrecioCompraCafeId",
                schema: "Compras",
                table: "ComprasCafe");

            migrationBuilder.DropTable(
                name: "PreciosCompraCafe",
                schema: "Compras");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PrecioCompraCafeId",
                schema: "Compras",
                table: "ComprasCafe",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "PreciosCompraCafe",
                schema: "Compras",
                columns: table => new
                {
                    PrecioCompraCafeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    Estado = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    FechaVigencia = table.Column<DateTime>(type: "date", nullable: false),
                    PrecioCarga = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PreciosCompraCafe", x => x.PrecioCompraCafeId);
                    table.CheckConstraint("CK_Compras_PreciosCompraCafe_PrecioCarga", "[PrecioCarga] > 0");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ComprasCafe_PrecioCompraCafeId",
                schema: "Compras",
                table: "ComprasCafe",
                column: "PrecioCompraCafeId");

            migrationBuilder.CreateIndex(
                name: "UQ_Compras_PreciosCompraCafe_FechaVigencia",
                schema: "Compras",
                table: "PreciosCompraCafe",
                column: "FechaVigencia",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ComprasCafe_PreciosCompraCafe_PrecioCompraCafeId",
                schema: "Compras",
                table: "ComprasCafe",
                column: "PrecioCompraCafeId",
                principalSchema: "Compras",
                principalTable: "PreciosCompraCafe",
                principalColumn: "PrecioCompraCafeId",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
