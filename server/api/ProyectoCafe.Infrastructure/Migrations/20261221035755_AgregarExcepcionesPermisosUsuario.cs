using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarExcepcionesPermisosUsuario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ExcepcionesPermisosUsuario",
                schema: "Seguridad",
                columns: table => new
                {
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    Modulo = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Accion = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    Permitido = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExcepcionesPermisosUsuario", x => new { x.UsuarioId, x.Modulo, x.Accion });
                    table.ForeignKey(
                        name: "FK_ExcepcionesPermisosUsuario_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExcepcionesPermisosUsuario",
                schema: "Seguridad");
        }
    }
}
