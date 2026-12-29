using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarAnulacionPagosVenta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AnuladoEn",
                schema: "Ventas",
                table: "PagosVenta",
                type: "datetime2(7)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AnuladoPorUsuarioId",
                schema: "Ventas",
                table: "PagosVenta",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotivoAnulacion",
                schema: "Ventas",
                table: "PagosVenta",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PagosVenta_AnuladoPorUsuarioId",
                schema: "Ventas",
                table: "PagosVenta",
                column: "AnuladoPorUsuarioId");

            migrationBuilder.AddForeignKey(
                name: "FK_PagosVenta_Usuarios_AnuladoPorUsuarioId",
                schema: "Ventas",
                table: "PagosVenta",
                column: "AnuladoPorUsuarioId",
                principalSchema: "Seguridad",
                principalTable: "Usuarios",
                principalColumn: "UsuarioId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PagosVenta_Usuarios_AnuladoPorUsuarioId",
                schema: "Ventas",
                table: "PagosVenta");

            migrationBuilder.DropIndex(
                name: "IX_PagosVenta_AnuladoPorUsuarioId",
                schema: "Ventas",
                table: "PagosVenta");

            migrationBuilder.DropColumn(
                name: "AnuladoEn",
                schema: "Ventas",
                table: "PagosVenta");

            migrationBuilder.DropColumn(
                name: "AnuladoPorUsuarioId",
                schema: "Ventas",
                table: "PagosVenta");

            migrationBuilder.DropColumn(
                name: "MotivoAnulacion",
                schema: "Ventas",
                table: "PagosVenta");
        }
    }
}
