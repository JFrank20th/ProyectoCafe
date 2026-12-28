using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SepararInstantesUtcYFechasNegocio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Preserva el día calendario de las columnas de fecha de negocio antes
            // de convertir datetime2 -> date.
            migrationBuilder.Sql(
                """
                UPDATE [Ventas].[PagosVenta]
                SET [FechaPago] = CAST([FechaPago] AS date);

                UPDATE [Inventario].[LotesCafeTerminado]
                SET [FechaProduccion] = CAST([FechaProduccion] AS date),
                    [FechaEnvasado] = CAST([FechaEnvasado] AS date),
                    [FechaVencimiento] = CAST([FechaVencimiento] AS date);
                """);

            migrationBuilder.Sql(
                "ALTER TABLE [Inventario].[LotesCafeTerminado] DROP CONSTRAINT [CK_Inventario_LotesCafeTerminado_Fechas];");

            // Normaliza a 05:00 UTC (00:00 America/Bogota) las filas históricas
            // de columnas mixtas guardadas exactamente a las 00:00:00 como fecha
            // de negocio. La condición deja de cumplirse tras el ajuste, por lo
            // que es idempotente.
            migrationBuilder.Sql(
                """
                UPDATE [Compras].[MovimientosInventarioCompraCafe]
                SET [FechaMovimiento] = DATEADD(hour, 5, [FechaMovimiento])
                WHERE [FechaMovimiento] = CAST(CAST([FechaMovimiento] AS date) AS datetime2(7));

                UPDATE [Inventario].[MovimientosLoteCafe]
                SET [FechaMovimiento] = DATEADD(hour, 5, [FechaMovimiento])
                WHERE [FechaMovimiento] = CAST(CAST([FechaMovimiento] AS date) AS datetime2(7));
                """);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Ventas",
                table: "Ventas",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Ventas",
                table: "VentaDetalles",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Ventas",
                table: "Vendedores",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Compras",
                table: "VariedadesCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Seguridad",
                table: "Usuarios",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Inventario",
                table: "TiposTuesteCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Compras",
                table: "TiposCompraCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Inventario",
                table: "TiposCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Compras",
                table: "SecadosCompraCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Ventas",
                table: "ReglasComision",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Web",
                table: "RecursosMultimedia",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Web",
                table: "ProductosPublicoVariantes",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Web",
                table: "ProductosPublicos",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Inventario",
                table: "PresentacionesCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Ventas",
                table: "PreciosVenta",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Web",
                table: "PedidosPublicosItems",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Web",
                table: "PedidosPublicosEventos",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Web",
                table: "PedidosPublicos",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Costos",
                table: "ParametrosCosteo",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "FechaPago",
                schema: "Ventas",
                table: "PagosVenta",
                type: "date",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Ventas",
                table: "PagosVenta",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaMovimiento",
                schema: "Inventario",
                table: "MovimientosLoteCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Inventario",
                table: "MovimientosLoteCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaMovimiento",
                schema: "Compras",
                table: "MovimientosInventarioCompraCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Compras",
                table: "MovimientosInventarioCompraCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "FechaVencimiento",
                schema: "Inventario",
                table: "LotesCafeTerminado",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateOnly>(
                name: "FechaProduccion",
                schema: "Inventario",
                table: "LotesCafeTerminado",
                type: "date",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "FechaEnvasado",
                schema: "Inventario",
                table: "LotesCafeTerminado",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Inventario",
                table: "LotesCafeTerminado",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Inventario",
                table: "LotesCafeExistencias",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Seguridad",
                table: "InvitacionesUsuarios",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Compras",
                table: "InventarioCompraCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Compras",
                table: "EventosCompraCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Compras",
                table: "EdicionesConsumoLote",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Costos",
                table: "CostosLote",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Compras",
                table: "ComprasCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Ventas",
                table: "ComisionesVenta",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Ventas",
                table: "Clientes",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Compras",
                table: "Caficultores",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Web",
                table: "ArticulosHistoria",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Web",
                table: "AjustesSitio",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Costos",
                table: "AjustesCostoVenta",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysutcdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysdatetime()");

            migrationBuilder.Sql(
                "ALTER TABLE [Inventario].[LotesCafeTerminado] ADD CONSTRAINT [CK_Inventario_LotesCafeTerminado_Fechas] CHECK ([FechaVencimiento] IS NULL OR [FechaVencimiento] >= [FechaProduccion]);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "ALTER TABLE [Inventario].[LotesCafeTerminado] DROP CONSTRAINT [CK_Inventario_LotesCafeTerminado_Fechas];");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Ventas",
                table: "Ventas",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Ventas",
                table: "VentaDetalles",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Ventas",
                table: "Vendedores",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Compras",
                table: "VariedadesCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Seguridad",
                table: "Usuarios",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Inventario",
                table: "TiposTuesteCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Compras",
                table: "TiposCompraCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Inventario",
                table: "TiposCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Compras",
                table: "SecadosCompraCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Ventas",
                table: "ReglasComision",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Web",
                table: "RecursosMultimedia",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Web",
                table: "ProductosPublicoVariantes",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Web",
                table: "ProductosPublicos",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Inventario",
                table: "PresentacionesCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Ventas",
                table: "PreciosVenta",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Web",
                table: "PedidosPublicosItems",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Web",
                table: "PedidosPublicosEventos",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Web",
                table: "PedidosPublicos",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Costos",
                table: "ParametrosCosteo",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaPago",
                schema: "Ventas",
                table: "PagosVenta",
                type: "datetime2(7)",
                nullable: false,
                oldClrType: typeof(DateOnly),
                oldType: "date");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Ventas",
                table: "PagosVenta",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaMovimiento",
                schema: "Inventario",
                table: "MovimientosLoteCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Inventario",
                table: "MovimientosLoteCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaMovimiento",
                schema: "Compras",
                table: "MovimientosInventarioCompraCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Compras",
                table: "MovimientosInventarioCompraCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaVencimiento",
                schema: "Inventario",
                table: "LotesCafeTerminado",
                type: "datetime2(7)",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaProduccion",
                schema: "Inventario",
                table: "LotesCafeTerminado",
                type: "datetime2(7)",
                nullable: false,
                oldClrType: typeof(DateOnly),
                oldType: "date");

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaEnvasado",
                schema: "Inventario",
                table: "LotesCafeTerminado",
                type: "datetime2(7)",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Inventario",
                table: "LotesCafeTerminado",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Inventario",
                table: "LotesCafeExistencias",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Seguridad",
                table: "InvitacionesUsuarios",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Compras",
                table: "InventarioCompraCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Compras",
                table: "EventosCompraCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Compras",
                table: "EdicionesConsumoLote",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Costos",
                table: "CostosLote",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Compras",
                table: "ComprasCafe",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Ventas",
                table: "ComisionesVenta",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Ventas",
                table: "Clientes",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Compras",
                table: "Caficultores",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Web",
                table: "ArticulosHistoria",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Web",
                table: "AjustesSitio",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreadoEn",
                schema: "Costos",
                table: "AjustesCostoVenta",
                type: "datetime2(7)",
                nullable: false,
                defaultValueSql: "sysdatetime()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(7)",
                oldDefaultValueSql: "sysutcdatetime()");

            migrationBuilder.Sql(
                "ALTER TABLE [Inventario].[LotesCafeTerminado] ADD CONSTRAINT [CK_Inventario_LotesCafeTerminado_Fechas] CHECK ([FechaVencimiento] IS NULL OR [FechaVencimiento] >= [FechaProduccion]);");
        }
    }
}
