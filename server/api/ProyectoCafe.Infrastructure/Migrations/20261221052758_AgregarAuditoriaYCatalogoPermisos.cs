using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarAuditoriaYCatalogoPermisos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AuditoriaAccesos",
                schema: "Seguridad",
                columns: table => new
                {
                    AuditoriaAccesoId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Accion = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Entidad = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    EntidadId = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    Resumen = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DatosAntes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DatosDespues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysutcdatetime()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditoriaAccesos", x => x.AuditoriaAccesoId);
                    table.ForeignKey(
                        name: "FK_AuditoriaAccesos_Usuarios_ActorUsuarioId",
                        column: x => x.ActorUsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "PermisosCatalogo",
                schema: "Seguridad",
                columns: table => new
                {
                    Modulo = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Accion = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    DetectadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                    RevisadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PermisosCatalogo", x => new { x.Modulo, x.Accion });
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuditoriaAccesos_ActorUsuarioId",
                schema: "Seguridad",
                table: "AuditoriaAccesos",
                column: "ActorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Seguridad_AuditoriaAccesos_CreadoEn",
                schema: "Seguridad",
                table: "AuditoriaAccesos",
                column: "CreadoEn");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditoriaAccesos",
                schema: "Seguridad");

            migrationBuilder.DropTable(
                name: "PermisosCatalogo",
                schema: "Seguridad");
        }
    }
}
