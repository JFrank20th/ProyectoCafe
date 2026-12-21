using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RetirarCatalogoCostoLegacy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                -- La columna histórica ConceptoCostoId se conserva nullable y sin
                -- navegación, pero sin clave foránea hacia el catálogo retirado.
                IF EXISTS
                (
                    SELECT 1
                    FROM [sys].[foreign_keys]
                    WHERE [name] = N'FK_CostosLote_ConceptosCosto_ConceptoCostoId'
                      AND [parent_object_id] = OBJECT_ID(N'[Costos].[CostosLote]')
                )
                BEGIN
                    ALTER TABLE [Costos].[CostosLote]
                        DROP CONSTRAINT [FK_CostosLote_ConceptosCosto_ConceptoCostoId];
                END;

                IF EXISTS
                (
                    SELECT 1
                    FROM [sys].[indexes]
                    WHERE [name] = N'IX_Costos_CostosLote_ConceptoCostoId'
                      AND [object_id] = OBJECT_ID(N'[Costos].[CostosLote]')
                )
                BEGIN
                    DROP INDEX [IX_Costos_CostosLote_ConceptoCostoId]
                        ON [Costos].[CostosLote];
                END;

                -- Guarda: no retirar las tablas si otra tabla externa las referencia.
                IF EXISTS
                (
                    SELECT 1
                    FROM [sys].[foreign_keys] AS fk
                    WHERE fk.[referenced_object_id] IN
                          (
                              OBJECT_ID(N'[Costos].[ConceptosCosto]'),
                              OBJECT_ID(N'[Costos].[TarifasConcepto]')
                          )
                      AND fk.[parent_object_id] NOT IN
                          (
                              OBJECT_ID(N'[Costos].[ConceptosCosto]'),
                              OBJECT_ID(N'[Costos].[TarifasConcepto]')
                          )
                )
                BEGIN
                    THROW 51100, N'No se pueden retirar Costos.ConceptosCosto y Costos.TarifasConcepto: existen claves foráneas externas que las referencian.', 1;
                END;

                IF OBJECT_ID(N'[Costos].[TarifasConcepto]', N'U') IS NOT NULL
                BEGIN
                    DROP TABLE [Costos].[TarifasConcepto];
                END;

                IF OBJECT_ID(N'[Costos].[ConceptosCosto]', N'U') IS NOT NULL
                BEGIN
                    DROP TABLE [Costos].[ConceptosCosto];
                END;

                -- Asegurar que la columna legada permanezca nullable.
                IF COL_LENGTH(N'Costos.CostosLote', N'ConceptoCostoId') IS NOT NULL
                   AND EXISTS
                   (
                       SELECT 1
                       FROM [sys].[columns] AS c
                       WHERE c.[object_id] = OBJECT_ID(N'[Costos].[CostosLote]')
                         AND c.[name] = N'ConceptoCostoId'
                         AND c.[is_nullable] = 0
                   )
                BEGIN
                    DECLARE @defaultConcepto sysname;
                    SELECT @defaultConcepto = d.[name]
                    FROM [sys].[default_constraints] AS d
                    INNER JOIN [sys].[columns] AS c
                        ON c.[column_id] = d.[parent_column_id]
                       AND c.[object_id] = d.[parent_object_id]
                    WHERE d.[parent_object_id] = OBJECT_ID(N'[Costos].[CostosLote]')
                      AND c.[name] = N'ConceptoCostoId';

                    IF @defaultConcepto IS NOT NULL
                    BEGIN
                        EXEC(N'ALTER TABLE [Costos].[CostosLote] DROP CONSTRAINT '
                            + @defaultConcepto + N';');
                    END;

                    ALTER TABLE [Costos].[CostosLote]
                        ALTER COLUMN [ConceptoCostoId] int NULL;
                END;

                -- Retirar el umbral de variación si aún existiera en bases parciales.
                IF COL_LENGTH(N'Costos.ParametrosCosteo', N'UmbralVariacionPorcentaje') IS NOT NULL
                BEGIN
                    IF EXISTS
                    (
                        SELECT 1
                        FROM [sys].[check_constraints]
                        WHERE [name] = N'CK_Costos_ParametrosCosteo_UmbralVariacion'
                          AND [parent_object_id] = OBJECT_ID(N'[Costos].[ParametrosCosteo]')
                    )
                    BEGIN
                        ALTER TABLE [Costos].[ParametrosCosteo]
                            DROP CONSTRAINT [CK_Costos_ParametrosCosteo_UmbralVariacion];
                    END;

                    DECLARE @defaultUmbral sysname;
                    SELECT @defaultUmbral = d.[name]
                    FROM [sys].[default_constraints] AS d
                    INNER JOIN [sys].[columns] AS c
                        ON c.[column_id] = d.[parent_column_id]
                       AND c.[object_id] = d.[parent_object_id]
                    WHERE d.[parent_object_id] = OBJECT_ID(N'[Costos].[ParametrosCosteo]')
                      AND c.[name] = N'UmbralVariacionPorcentaje';

                    IF @defaultUmbral IS NOT NULL
                    BEGIN
                        EXEC(N'ALTER TABLE [Costos].[ParametrosCosteo] DROP CONSTRAINT '
                            + @defaultUmbral + N';');
                    END;

                    EXEC(N'ALTER TABLE [Costos].[ParametrosCosteo]
                        DROP COLUMN [UmbralVariacionPorcentaje];');
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConceptosCosto",
                schema: "Costos",
                columns: table => new
                {
                    ConceptoCostoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    ActualizadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    BaseCalculo = table.Column<int>(type: "int", nullable: false),
                    Categoria = table.Column<int>(type: "int", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    EsSistema = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    Estado = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Etapa = table.Column<int>(type: "int", nullable: false),
                    GeneraEstimadoAutomatico = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    MetodoDistribucion = table.Column<int>(type: "int", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    RequierePresentacion = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConceptosCosto", x => x.ConceptoCostoId);
                    table.CheckConstraint("CK_Costos_ConceptosCosto_BaseCalculo", "[BaseCalculo] IN (1, 2, 3, 4, 5, 6, 7)");
                    table.CheckConstraint("CK_Costos_ConceptosCosto_Categoria", "[Categoria] IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 99)");
                    table.CheckConstraint("CK_Costos_ConceptosCosto_Estado", "[Estado] IN (1, 2, 3)");
                    table.CheckConstraint("CK_Costos_ConceptosCosto_Etapa", "[Etapa] IN (1, 2)");
                    table.CheckConstraint("CK_Costos_ConceptosCosto_MetodoDistribucion", "[MetodoDistribucion] IN (1, 2, 3, 4, 5, 6)");
                    table.CheckConstraint("CK_Costos_ConceptosCosto_Orden", "[Orden] >= 0");
                    table.ForeignKey(
                        name: "FK_ConceptosCosto_Usuarios_ActualizadoPorUsuarioId",
                        column: x => x.ActualizadoPorUsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ConceptosCosto_Usuarios_CreadoPorUsuarioId",
                        column: x => x.CreadoPorUsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TarifasConcepto",
                schema: "Costos",
                columns: table => new
                {
                    TarifaConceptoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConceptoCostoId = table.Column<int>(type: "int", nullable: false),
                    PresentacionCafeId = table.Column<int>(type: "int", nullable: true),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    ActualizadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Estado = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Observacion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    PorcentajeDesperdicio = table.Column<decimal>(type: "decimal(9,4)", nullable: false, defaultValue: 0m),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    Valor = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    VigenteDesde = table.Column<DateTime>(type: "date", nullable: false),
                    VigenteHasta = table.Column<DateTime>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TarifasConcepto", x => x.TarifaConceptoId);
                    table.CheckConstraint("CK_Costos_TarifasConcepto_Estado", "[Estado] IN (1, 2, 3)");
                    table.CheckConstraint("CK_Costos_TarifasConcepto_PorcentajeDesperdicio", "[PorcentajeDesperdicio] >= 0 AND [PorcentajeDesperdicio] <= 100");
                    table.CheckConstraint("CK_Costos_TarifasConcepto_Valor", "[Valor] >= 0");
                    table.CheckConstraint("CK_Costos_TarifasConcepto_Vigencia", "[VigenteHasta] IS NULL OR [VigenteHasta] >= [VigenteDesde]");
                    table.ForeignKey(
                        name: "FK_TarifasConcepto_ConceptosCosto_ConceptoCostoId",
                        column: x => x.ConceptoCostoId,
                        principalSchema: "Costos",
                        principalTable: "ConceptosCosto",
                        principalColumn: "ConceptoCostoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TarifasConcepto_PresentacionesCafe_PresentacionCafeId",
                        column: x => x.PresentacionCafeId,
                        principalSchema: "Inventario",
                        principalTable: "PresentacionesCafe",
                        principalColumn: "PresentacionCafeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TarifasConcepto_Usuarios_ActualizadoPorUsuarioId",
                        column: x => x.ActualizadoPorUsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TarifasConcepto_Usuarios_CreadoPorUsuarioId",
                        column: x => x.CreadoPorUsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Costos_CostosLote_ConceptoCostoId",
                schema: "Costos",
                table: "CostosLote",
                column: "ConceptoCostoId");

            migrationBuilder.CreateIndex(
                name: "IX_ConceptosCosto_ActualizadoPorUsuarioId",
                schema: "Costos",
                table: "ConceptosCosto",
                column: "ActualizadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_ConceptosCosto_CreadoPorUsuarioId",
                schema: "Costos",
                table: "ConceptosCosto",
                column: "CreadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Costos_ConceptosCosto_EsSistema",
                schema: "Costos",
                table: "ConceptosCosto",
                column: "EsSistema");

            migrationBuilder.CreateIndex(
                name: "IX_Costos_ConceptosCosto_Estado_Orden",
                schema: "Costos",
                table: "ConceptosCosto",
                columns: new[] { "Estado", "Orden" });

            migrationBuilder.CreateIndex(
                name: "UQ_Costos_ConceptosCosto_Codigo",
                schema: "Costos",
                table: "ConceptosCosto",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Costos_TarifasConcepto_ConceptoPresentacion",
                schema: "Costos",
                table: "TarifasConcepto",
                columns: new[] { "ConceptoCostoId", "PresentacionCafeId" });

            migrationBuilder.CreateIndex(
                name: "IX_Costos_TarifasConcepto_PresentacionCafeId",
                schema: "Costos",
                table: "TarifasConcepto",
                column: "PresentacionCafeId");

            migrationBuilder.CreateIndex(
                name: "IX_TarifasConcepto_ActualizadoPorUsuarioId",
                schema: "Costos",
                table: "TarifasConcepto",
                column: "ActualizadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_TarifasConcepto_CreadoPorUsuarioId",
                schema: "Costos",
                table: "TarifasConcepto",
                column: "CreadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "UQ_Costos_TarifasConcepto_ConceptoPresentacionVigenteDesde",
                schema: "Costos",
                table: "TarifasConcepto",
                columns: new[] { "ConceptoCostoId", "PresentacionCafeId", "VigenteDesde" },
                unique: true,
                filter: "[Estado] = 1");

            // Los ids legados de CostosLote pueden apuntar al catálogo retirado.
            // Para que el rollback estructural pueda restaurar la FK, se crean
            // filas de concepto de respaldo para esos ids (los datos exactos se
            // recuperan con el backup previo a la migración).
            migrationBuilder.Sql(
                """
                INSERT INTO [Costos].[ConceptosCosto]
                    ([Codigo], [Nombre], [Etapa], [Categoria], [BaseCalculo],
                     [MetodoDistribucion], [RequierePresentacion],
                     [GeneraEstimadoAutomatico], [EsSistema], [Estado], [Orden],
                     [CreadoEn])
                SELECT
                    N'MATERIA_PRIMA', N'Materia prima', 1, 1, 7, 1, 0, 0, 1, 1, 1,
                    SYSUTCDATETIME()
                WHERE NOT EXISTS
                (
                    SELECT 1 FROM [Costos].[ConceptosCosto]
                    WHERE [Codigo] = N'MATERIA_PRIMA'
                );

                SET IDENTITY_INSERT [Costos].[ConceptosCosto] ON;

                INSERT INTO [Costos].[ConceptosCosto]
                    ([ConceptoCostoId], [Codigo], [Nombre], [Etapa], [Categoria],
                     [BaseCalculo], [MetodoDistribucion], [RequierePresentacion],
                     [GeneraEstimadoAutomatico], [EsSistema], [Estado], [Orden],
                     [CreadoEn])
                SELECT DISTINCT
                    c.[ConceptoCostoId],
                    LEFT(N'LEGADO_' + CONVERT(nvarchar(30), c.[ConceptoCostoId]), 50),
                    N'Concepto legado restaurado',
                    1, 99, 7, 1, 0, 0, 0, 1, 0,
                    SYSUTCDATETIME()
                FROM [Costos].[CostosLote] AS c
                WHERE c.[ConceptoCostoId] IS NOT NULL
                  AND NOT EXISTS
                  (
                      SELECT 1
                      FROM [Costos].[ConceptosCosto] AS cc
                      WHERE cc.[ConceptoCostoId] = c.[ConceptoCostoId]
                  )
                  AND NOT EXISTS
                  (
                      SELECT 1
                      FROM [Costos].[ConceptosCosto] AS cc
                      WHERE cc.[Codigo] =
                          LEFT(N'LEGADO_' + CONVERT(nvarchar(30), c.[ConceptoCostoId]), 50)
                  );

                SET IDENTITY_INSERT [Costos].[ConceptosCosto] OFF;
                """);

            migrationBuilder.AddForeignKey(
                name: "FK_CostosLote_ConceptosCosto_ConceptoCostoId",
                schema: "Costos",
                table: "CostosLote",
                column: "ConceptoCostoId",
                principalSchema: "Costos",
                principalTable: "ConceptosCosto",
                principalColumn: "ConceptoCostoId",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
