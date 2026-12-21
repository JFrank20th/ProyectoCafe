using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarInvitacionesUsuario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InvitacionesUsuarios",
                schema: "Seguridad",
                columns: table => new
                {
                    InvitacionUsuarioId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EmailNormalizado = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    ExpiraEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                    UsadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    CanceladaEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    UsuarioId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvitacionesUsuarios", x => x.InvitacionUsuarioId);
                    table.ForeignKey(
                        name: "FK_InvitacionesUsuarios_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InvitacionesUsuariosPermisos",
                schema: "Seguridad",
                columns: table => new
                {
                    InvitacionUsuarioId = table.Column<int>(type: "int", nullable: false),
                    Modulo = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Accion = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    Permitido = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvitacionesUsuariosPermisos", x => new { x.InvitacionUsuarioId, x.Modulo, x.Accion });
                    table.ForeignKey(
                        name: "FK_InvitacionesUsuariosPermisos_InvitacionesUsuarios_InvitacionUsuarioId",
                        column: x => x.InvitacionUsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "InvitacionesUsuarios",
                        principalColumn: "InvitacionUsuarioId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InvitacionesUsuariosRoles",
                schema: "Seguridad",
                columns: table => new
                {
                    InvitacionUsuarioId = table.Column<int>(type: "int", nullable: false),
                    RolId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvitacionesUsuariosRoles", x => new { x.InvitacionUsuarioId, x.RolId });
                    table.ForeignKey(
                        name: "FK_InvitacionesUsuariosRoles_InvitacionesUsuarios_InvitacionUsuarioId",
                        column: x => x.InvitacionUsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "InvitacionesUsuarios",
                        principalColumn: "InvitacionUsuarioId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InvitacionesUsuariosRoles_Roles_RolId",
                        column: x => x.RolId,
                        principalSchema: "Seguridad",
                        principalTable: "Roles",
                        principalColumn: "RolId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InvitacionesUsuarios_UsuarioId",
                schema: "Seguridad",
                table: "InvitacionesUsuarios",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Seguridad_InvitacionesUsuarios_EmailNormalizado",
                schema: "Seguridad",
                table: "InvitacionesUsuarios",
                column: "EmailNormalizado");

            migrationBuilder.CreateIndex(
                name: "UQ_Seguridad_InvitacionesUsuarios_TokenHash",
                schema: "Seguridad",
                table: "InvitacionesUsuarios",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InvitacionesUsuariosRoles_RolId",
                schema: "Seguridad",
                table: "InvitacionesUsuariosRoles",
                column: "RolId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InvitacionesUsuariosPermisos",
                schema: "Seguridad");

            migrationBuilder.DropTable(
                name: "InvitacionesUsuariosRoles",
                schema: "Seguridad");

            migrationBuilder.DropTable(
                name: "InvitacionesUsuarios",
                schema: "Seguridad");
        }
    }
}
