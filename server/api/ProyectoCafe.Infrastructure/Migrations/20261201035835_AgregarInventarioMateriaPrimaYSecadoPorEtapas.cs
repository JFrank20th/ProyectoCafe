using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <summary>
    /// Crea el inventario de materia prima por compra, su ledger de movimientos y
    /// convierte el secado en una colección 1:N con PesoEntradaKg.
    ///
    /// Backfill determinista:
    /// - compra sin secado requerido: saldo = PesoInicialKg + EntradaCompra;
    /// - compra con secado: saldo = PesoFinalKg + EntradaSecado y
    ///   PesoEntradaKg del secado = PesoInicialKg de la compra;
    /// - compra que requiere secado sin secado: saldo = 0, sin movimiento.
    ///
    /// No se inventan pesos para compras con estado inconsistente. El reporte de
    /// conciliación está en DOCS/MIGRACION-INVENTARIO-MATERIA-PRIMA.md.
    /// El rollback real requiere backup: el Down no puede fusionar varias etapas
    /// de secado sin pérdida de información.
    /// </summary>
    public partial class AgregarInventarioMateriaPrimaYSecadoPorEtapas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. El secado deja de ser 1:1. Se elimina el índice único.
            migrationBuilder.DropIndex(
                name: "UQ_Compras_SecadosCompraCafe_CompraCafeId",
                schema: "Compras",
                table: "SecadosCompraCafe");

            // 2. PesoEntradaKg se agrega nullable para poder backfillear, luego
            //    se hace NOT NULL. El único secado histórico procesó toda la
            //    compra, por eso su entrada es el PesoInicialKg de la compra.
            migrationBuilder.Sql(
                """
                ALTER TABLE [Compras].[SecadosCompraCafe]
                    ADD [PesoEntradaKg] decimal(18,3) NULL;
                """);

            migrationBuilder.Sql(
                """
                EXEC(N'UPDATE s
                SET s.[PesoEntradaKg] = c.[PesoInicialKg]
                FROM [Compras].[SecadosCompraCafe] s
                INNER JOIN [Compras].[ComprasCafe] c
                    ON c.[CompraCafeId] = s.[CompraCafeId]
                WHERE s.[PesoEntradaKg] IS NULL;');
                """);

            // Si por integridad referencial rota quedara un secado sin compra,
            // se detiene la migración en lugar de inventar un peso.
            migrationBuilder.Sql(
                """
                EXEC(N'IF EXISTS (
                    SELECT 1
                    FROM [Compras].[SecadosCompraCafe]
                    WHERE [PesoEntradaKg] IS NULL)
                    THROW 51000, ''Hay secados sin compra o sin peso inicial; revise la integridad antes de migrar.'', 1;');
                """);

            migrationBuilder.Sql(
                """
                EXEC(N'ALTER TABLE [Compras].[SecadosCompraCafe]
                    ALTER COLUMN [PesoEntradaKg] decimal(18,3) NOT NULL;');
                """);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Compras_SecadosCompraCafe_PesoEntradaKg",
                schema: "Compras",
                table: "SecadosCompraCafe",
                sql: "[PesoEntradaKg] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Compras_SecadosCompraCafe_PesoFinalNoMayorEntrada",
                schema: "Compras",
                table: "SecadosCompraCafe",
                sql: "[PesoFinalKg] <= [PesoEntradaKg]");

            migrationBuilder.CreateIndex(
                name: "IX_Compras_SecadosCompraCafe_CompraCafeId",
                schema: "Compras",
                table: "SecadosCompraCafe",
                column: "CompraCafeId");

            // 3. Inventario por compra.
            migrationBuilder.CreateTable(
                name: "InventarioCompraCafe",
                schema: "Compras",
                columns: table => new
                {
                    InventarioCompraCafeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompraCafeId = table.Column<int>(type: "int", nullable: false),
                    PesoDisponibleKg = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    PesoConsumidoKg = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventarioCompraCafe", x => x.InventarioCompraCafeId);
                    table.CheckConstraint("CK_Compras_InventarioCompraCafe_PesoConsumidoKg", "[PesoConsumidoKg] >= 0");
                    table.CheckConstraint("CK_Compras_InventarioCompraCafe_PesoDisponibleKg", "[PesoDisponibleKg] >= 0");
                    table.ForeignKey(
                        name: "FK_InventarioCompraCafe_ComprasCafe_CompraCafeId",
                        column: x => x.CompraCafeId,
                        principalSchema: "Compras",
                        principalTable: "ComprasCafe",
                        principalColumn: "CompraCafeId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "UQ_Compras_InventarioCompraCafe_CompraCafeId",
                schema: "Compras",
                table: "InventarioCompraCafe",
                column: "CompraCafeId",
                unique: true);

            // 4. Ledger de movimientos con checks e índices filtrados.
            migrationBuilder.CreateTable(
                name: "MovimientosInventarioCompraCafe",
                schema: "Compras",
                columns: table => new
                {
                    MovimientoInventarioCompraCafeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompraCafeId = table.Column<int>(type: "int", nullable: false),
                    TipoMovimiento = table.Column<int>(type: "int", nullable: false),
                    PesoKg = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    FechaMovimiento = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    SecadoCompraCafeId = table.Column<int>(type: "int", nullable: true),
                    LoteCafeId = table.Column<int>(type: "int", nullable: true),
                    Referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Observacion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    UsuarioId = table.Column<int>(type: "int", nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientosInventarioCompraCafe", x => x.MovimientoInventarioCompraCafeId);
                    table.CheckConstraint("CK_Compras_MovimientosInventarioCompraCafe_ConsumoLote", "[TipoMovimiento] NOT IN (3, 4) OR [LoteCafeId] IS NOT NULL");
                    table.CheckConstraint("CK_Compras_MovimientosInventarioCompraCafe_EntradaSecado", "[TipoMovimiento] <> 2 OR [SecadoCompraCafeId] IS NOT NULL");
                    table.CheckConstraint("CK_Compras_MovimientosInventarioCompraCafe_PesoKg", "[PesoKg] > 0");
                    table.ForeignKey(
                        name: "FK_MovimientosInventarioCompraCafe_ComprasCafe_CompraCafeId",
                        column: x => x.CompraCafeId,
                        principalSchema: "Compras",
                        principalTable: "ComprasCafe",
                        principalColumn: "CompraCafeId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MovimientosInventarioCompraCafe_LotesCafeTerminado_LoteCafeId",
                        column: x => x.LoteCafeId,
                        principalSchema: "Inventario",
                        principalTable: "LotesCafeTerminado",
                        principalColumn: "LoteCafeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientosInventarioCompraCafe_SecadosCompraCafe_SecadoCompraCafeId",
                        column: x => x.SecadoCompraCafeId,
                        principalSchema: "Compras",
                        principalTable: "SecadosCompraCafe",
                        principalColumn: "SecadoCompraCafeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientosInventarioCompraCafe_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Compras_MovimientosInventarioCompraCafe_CompraFecha",
                schema: "Compras",
                table: "MovimientosInventarioCompraCafe",
                columns: new[] { "CompraCafeId", "FechaMovimiento" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventarioCompraCafe_UsuarioId",
                schema: "Compras",
                table: "MovimientosInventarioCompraCafe",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "UQ_Compras_MovimientosInventarioCompraCafe_ConsumoLote",
                schema: "Compras",
                table: "MovimientosInventarioCompraCafe",
                columns: new[] { "LoteCafeId", "CompraCafeId" },
                unique: true,
                filter: "[TipoMovimiento] = 3");

            migrationBuilder.CreateIndex(
                name: "UQ_Compras_MovimientosInventarioCompraCafe_Secado",
                schema: "Compras",
                table: "MovimientosInventarioCompraCafe",
                column: "SecadoCompraCafeId",
                unique: true,
                filter: "[TipoMovimiento] = 2");

            // 5. Backfill de saldo. Una fila por compra, sin inventar datos:
            //    - sin secado requerido: peso inicial;
            //    - con secado: suma de pesos finales de las etapas existentes;
            //    - requiere secado sin secado: cero pendiente.
            migrationBuilder.Sql(
                """
                EXEC(N'INSERT INTO [Compras].[InventarioCompraCafe]
                    ([CompraCafeId], [PesoDisponibleKg], [PesoConsumidoKg], [CreadoEn])
                SELECT
                    c.[CompraCafeId],
                    CASE
                        WHEN c.[RequiereSecadoAplicado] = 0 THEN c.[PesoInicialKg]
                        WHEN secados.[PesoFinalTotal] IS NOT NULL THEN secados.[PesoFinalTotal]
                        ELSE CAST(0 AS decimal(18,3))
                    END,
                    CAST(0 AS decimal(18,3)),
                    COALESCE(c.[CreadoEn], SYSUTCDATETIME())
                FROM [Compras].[ComprasCafe] c
                OUTER APPLY (
                    SELECT SUM(s.[PesoFinalKg]) AS [PesoFinalTotal]
                    FROM [Compras].[SecadosCompraCafe] s
                    WHERE s.[CompraCafeId] = c.[CompraCafeId]
                ) secados;');
                """);

            // 6. Movimiento de entrada para compras sin secado requerido.
            migrationBuilder.Sql(
                """
                EXEC(N'INSERT INTO [Compras].[MovimientosInventarioCompraCafe]
                    ([CompraCafeId], [TipoMovimiento], [PesoKg], [FechaMovimiento],
                     [SecadoCompraCafeId], [LoteCafeId], [Referencia], [Observacion],
                     [UsuarioId], [CreadoEn])
                SELECT
                    c.[CompraCafeId],
                    1,
                    c.[PesoInicialKg],
                    CAST(c.[FechaCompra] AS datetime2(7)),
                    NULL,
                    NULL,
                    CONCAT(N''COMPRA-'', c.[NumeroCompra]),
                    N''Entrada inicial de la compra.'',
                    c.[RegistradoPorUsuarioId],
                    COALESCE(c.[CreadoEn], SYSUTCDATETIME())
                FROM [Compras].[ComprasCafe] c
                WHERE c.[RequiereSecadoAplicado] = 0;');
                """);

            // 7. Movimiento de entrada por cada secado histórico de compras que
            //    sí requieren secado. Cada etapa libera su peso final.
            migrationBuilder.Sql(
                """
                EXEC(N'INSERT INTO [Compras].[MovimientosInventarioCompraCafe]
                    ([CompraCafeId], [TipoMovimiento], [PesoKg], [FechaMovimiento],
                     [SecadoCompraCafeId], [LoteCafeId], [Referencia], [Observacion],
                     [UsuarioId], [CreadoEn])
                SELECT
                    s.[CompraCafeId],
                    2,
                    s.[PesoFinalKg],
                    COALESCE(
                        CAST(s.[FechaPesajeFinal] AS datetime2(7)),
                        CAST(s.[FechaRecoleccion] AS datetime2(7))),
                    s.[SecadoCompraCafeId],
                    NULL,
                    CONCAT(N''SECADO-'', c.[NumeroCompra]),
                    s.[Observacion],
                    s.[RegistradoPorUsuarioId],
                    COALESCE(s.[CreadoEn], SYSUTCDATETIME())
                FROM [Compras].[SecadosCompraCafe] s
                INNER JOIN [Compras].[ComprasCafe] c
                    ON c.[CompraCafeId] = s.[CompraCafeId]
                WHERE c.[RequiereSecadoAplicado] = 1;');
                """);

            // 8. Permisos: los roles que ven/crean compras o crean lotes pueden
            //    consultar el inventario de materia prima.
            migrationBuilder.Sql(
                """
                INSERT INTO [Seguridad].[RolesPermisos] ([RolId], [Modulo], [Accion])
                SELECT DISTINCT origen.[RolId], N'Compras.Inventario', N'Ver'
                FROM [Seguridad].[RolesPermisos] origen
                WHERE (
                        (origen.[Modulo] = N'Compras.Compras'
                         AND origen.[Accion] IN (N'Ver', N'Crear'))
                        OR
                        (origen.[Modulo] = N'Inventario.Lotes'
                         AND origen.[Accion] = N'Crear')
                      )
                  AND NOT EXISTS (
                      SELECT 1
                      FROM [Seguridad].[RolesPermisos] destino
                      WHERE destino.[RolId] = origen.[RolId]
                        AND destino.[Modulo] = N'Compras.Inventario'
                        AND destino.[Accion] = N'Ver');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InventarioCompraCafe",
                schema: "Compras");

            migrationBuilder.DropTable(
                name: "MovimientosInventarioCompraCafe",
                schema: "Compras");

            migrationBuilder.DropIndex(
                name: "IX_Compras_SecadosCompraCafe_CompraCafeId",
                schema: "Compras",
                table: "SecadosCompraCafe");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Compras_SecadosCompraCafe_PesoEntradaKg",
                schema: "Compras",
                table: "SecadosCompraCafe");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Compras_SecadosCompraCafe_PesoFinalNoMayorEntrada",
                schema: "Compras",
                table: "SecadosCompraCafe");

            migrationBuilder.DropColumn(
                name: "PesoEntradaKg",
                schema: "Compras",
                table: "SecadosCompraCafe");

            // Puede fallar si ya existen varias etapas por compra: el rollback
            // seguro es restaurar el backup.
            migrationBuilder.CreateIndex(
                name: "UQ_Compras_SecadosCompraCafe_CompraCafeId",
                schema: "Compras",
                table: "SecadosCompraCafe",
                column: "CompraCafeId",
                unique: true);

            migrationBuilder.Sql(
                """
                DELETE FROM [Seguridad].[RolesPermisos]
                WHERE [Modulo] = N'Compras.Inventario';
                """);
        }
    }
}
