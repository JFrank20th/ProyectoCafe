using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <summary>
    /// Retira el estado de entrega "En preparación" (valor 2).
    /// Las ventas históricas en ese estado pasan a "Pendiente de preparación" (1)
    /// para no marcarlas como listas para entregar sin confirmación; los valores
    /// 1, 3 y 4 se conservan para no alterar las demás ventas.
    /// El Down solo retira la restricción: no reasigna datos porque ya no es
    /// posible distinguir las ventas que estaban en estado 2 de las que estaban
    /// en estado 1.
    /// </summary>
    public partial class RetirarEstadoEntregaEnPreparacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE [Ventas].[Ventas]
                SET [EstadoEntrega] = 1
                WHERE [EstadoEntrega] = 2;
                """);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Ventas_Ventas_EstadoEntrega",
                schema: "Ventas",
                table: "Ventas",
                sql: "[EstadoEntrega] IN (1, 3, 4)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Ventas_Ventas_EstadoEntrega",
                schema: "Ventas",
                table: "Ventas");
        }
    }
}
