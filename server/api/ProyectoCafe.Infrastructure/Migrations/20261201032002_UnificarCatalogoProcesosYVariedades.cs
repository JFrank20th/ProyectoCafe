using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <summary>
    /// Unifica el catálogo de procesos dentro de Compras.TiposCompraCafe, mueve
    /// Inventario.VariedadesCafe al esquema Compras y agrega la variedad a las
    /// compras con snapshots. La tabla vieja de procesos se conserva como
    /// Compras.TiposProcesoCafeLegacy (no mapeada por EF) para auditoría.
    ///
    /// Regla de mapeo documentada:
    /// 1. se reutiliza un tipo de compra con el mismo código;
    /// 2. si no existe, se reutiliza uno con el mismo nombre;
    /// 3. si tampoco existe, se inserta con RequiereSecado = 1,
    ///    PorcentajePrecioCarga = 100, ValorAdicionalPorKg = 0 y el Estado
    ///    original.
    ///
    /// El rollback real requiere backup: el Down devuelve el esquema y recrea
    /// procesos desde la tabla legacy, pero no puede recuperar los tipos que se
    /// crearon después de la migración ni los que no existían en la tabla
    /// legacy. Los tipos insertados en TiposCompraCafe no se eliminan.
    /// </summary>
    public partial class UnificarCatalogoProcesosYVariedades : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Variedad y snapshots en la compra (nullable para históricas).
            migrationBuilder.Sql(
                """
                ALTER TABLE [Compras].[ComprasCafe] ADD [VariedadCafeId] int NULL;
                ALTER TABLE [Compras].[ComprasCafe] ADD [VariedadCodigoAplicado] nvarchar(20) NULL;
                ALTER TABLE [Compras].[ComprasCafe] ADD [VariedadNombreAplicado] nvarchar(80) NULL;
                """);

            // 2. Mapeo determinista de TiposProcesoCafe a TiposCompraCafe.
            migrationBuilder.Sql(
                """
                CREATE TABLE #MapTipoProceso
                (
                    [TipoProcesoCafeId] int NOT NULL PRIMARY KEY,
                    [TipoCompraCafeId] int NOT NULL
                );

                INSERT INTO #MapTipoProceso ([TipoProcesoCafeId], [TipoCompraCafeId])
                SELECT p.[TipoProcesoCafeId], c.[TipoCompraCafeId]
                FROM [Inventario].[TiposProcesoCafe] p
                INNER JOIN [Compras].[TiposCompraCafe] c
                    ON UPPER(LTRIM(RTRIM(c.[Codigo]))) = UPPER(LTRIM(RTRIM(p.[Codigo])));

                INSERT INTO #MapTipoProceso ([TipoProcesoCafeId], [TipoCompraCafeId])
                SELECT p.[TipoProcesoCafeId], c.[TipoCompraCafeId]
                FROM [Inventario].[TiposProcesoCafe] p
                INNER JOIN [Compras].[TiposCompraCafe] c
                    ON UPPER(LTRIM(RTRIM(c.[Nombre]))) = UPPER(LTRIM(RTRIM(p.[Nombre])))
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM #MapTipoProceso m
                    WHERE m.[TipoProcesoCafeId] = p.[TipoProcesoCafeId]);

                EXEC(N'INSERT INTO [Compras].[TiposCompraCafe]
                    ([Codigo], [Nombre], [RequiereSecado], [PorcentajePrecioCarga],
                     [ValorAdicionalPorKg], [Estado], [CreadoEn], [ActualizadoEn])
                SELECT
                    p.[Codigo],
                    p.[Nombre],
                    CAST(1 AS bit),
                    CAST(100 AS decimal(9,4)),
                    CAST(0 AS decimal(18,4)),
                    p.[Estado],
                    COALESCE(p.[CreadoEn], SYSUTCDATETIME()),
                    p.[ActualizadoEn]
                FROM [Inventario].[TiposProcesoCafe] p
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM #MapTipoProceso m
                    WHERE m.[TipoProcesoCafeId] = p.[TipoProcesoCafeId]);');

                INSERT INTO #MapTipoProceso ([TipoProcesoCafeId], [TipoCompraCafeId])
                SELECT p.[TipoProcesoCafeId], c.[TipoCompraCafeId]
                FROM [Inventario].[TiposProcesoCafe] p
                INNER JOIN [Compras].[TiposCompraCafe] c
                    ON UPPER(LTRIM(RTRIM(c.[Codigo]))) = UPPER(LTRIM(RTRIM(p.[Codigo])))
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM #MapTipoProceso m
                    WHERE m.[TipoProcesoCafeId] = p.[TipoProcesoCafeId]);
                """);

            // 3. Nuevo TipoCompraCafeId en el lote y backfill desde el proceso.
            migrationBuilder.Sql(
                "ALTER TABLE [Inventario].[LotesCafeTerminado] ADD [TipoCompraCafeId] int NULL;");

            migrationBuilder.Sql(
                """
                EXEC(N'UPDATE l
                SET l.[TipoCompraCafeId] = m.[TipoCompraCafeId]
                FROM [Inventario].[LotesCafeTerminado] l
                INNER JOIN #MapTipoProceso m
                    ON m.[TipoProcesoCafeId] = l.[TipoProcesoCafeId];');
                """);

            // 4. Retirar la FK, el índice y la columna vieja del lote.
            migrationBuilder.Sql(
                """
                IF OBJECT_ID(N'[Inventario].[FK_LotesCafeTerminado_TiposProcesoCafe_TipoProcesoCafeId]', N'F') IS NOT NULL
                    ALTER TABLE [Inventario].[LotesCafeTerminado]
                        DROP CONSTRAINT [FK_LotesCafeTerminado_TiposProcesoCafe_TipoProcesoCafeId];

                IF EXISTS (
                    SELECT 1
                    FROM sys.indexes
                    WHERE [name] = N'IX_Inventario_LotesCafeTerminado_TipoProcesoCafeId'
                      AND [object_id] = OBJECT_ID(N'[Inventario].[LotesCafeTerminado]'))
                    DROP INDEX [IX_Inventario_LotesCafeTerminado_TipoProcesoCafeId]
                        ON [Inventario].[LotesCafeTerminado];

                ALTER TABLE [Inventario].[LotesCafeTerminado] DROP COLUMN [TipoProcesoCafeId];
                """);

            // 5. Mover variedades a Compras conservando datos, FKs e índices.
            migrationBuilder.Sql(
                """
                ALTER SCHEMA [Compras] TRANSFER [Inventario].[VariedadesCafe];

                IF EXISTS (
                    SELECT 1
                    FROM sys.indexes
                    WHERE [name] = N'UQ_Inventario_VariedadesCafe_Codigo'
                      AND [object_id] = OBJECT_ID(N'[Compras].[VariedadesCafe]'))
                    EXEC sp_rename N'[Compras].[VariedadesCafe].[UQ_Inventario_VariedadesCafe_Codigo]',
                        N'UQ_Compras_VariedadesCafe_Codigo', N'INDEX';

                IF EXISTS (
                    SELECT 1
                    FROM sys.indexes
                    WHERE [name] = N'UQ_Inventario_VariedadesCafe_Nombre'
                      AND [object_id] = OBJECT_ID(N'[Compras].[VariedadesCafe]'))
                    EXEC sp_rename N'[Compras].[VariedadesCafe].[UQ_Inventario_VariedadesCafe_Nombre]',
                        N'UQ_Compras_VariedadesCafe_Nombre', N'INDEX';
                """);

            // 6. Conservar la tabla vieja de procesos como legacy de auditoría.
            migrationBuilder.Sql(
                """
                IF OBJECT_ID(N'[Inventario].[TiposProcesoCafe]', N'U') IS NOT NULL
                BEGIN
                    ALTER SCHEMA [Compras] TRANSFER [Inventario].[TiposProcesoCafe];
                    EXEC sp_rename N'[Compras].[TiposProcesoCafe]', N'TiposProcesoCafeLegacy';
                END
                """);

            // 7. FKs e índices nuevos.
            migrationBuilder.Sql(
                """
                EXEC(N'CREATE INDEX [IX_Inventario_LotesCafeTerminado_TipoCompraCafeId]
                    ON [Inventario].[LotesCafeTerminado] ([TipoCompraCafeId]);');

                EXEC(N'ALTER TABLE [Inventario].[LotesCafeTerminado]
                    ADD CONSTRAINT [FK_LotesCafeTerminado_TiposCompraCafe_TipoCompraCafeId]
                    FOREIGN KEY ([TipoCompraCafeId])
                    REFERENCES [Compras].[TiposCompraCafe] ([TipoCompraCafeId]);');

                EXEC(N'CREATE INDEX [IX_Compras_ComprasCafe_VariedadCafeId]
                    ON [Compras].[ComprasCafe] ([VariedadCafeId]);');

                EXEC(N'ALTER TABLE [Compras].[ComprasCafe]
                    ADD CONSTRAINT [FK_ComprasCafe_VariedadesCafe_VariedadCafeId]
                    FOREIGN KEY ([VariedadCafeId])
                    REFERENCES [Compras].[VariedadesCafe] ([VariedadCafeId]);');
                """);

            // 8. Migrar permisos de roles conservando las acciones equivalentes.
            migrationBuilder.Sql(
                """
                INSERT INTO [Seguridad].[RolesPermisos] ([RolId], [Modulo], [Accion])
                SELECT DISTINCT rp.[RolId], N'Compras.Variedades', rp.[Accion]
                FROM [Seguridad].[RolesPermisos] rp
                WHERE rp.[Modulo] = N'Inventario.Variedades'
                  AND NOT EXISTS (
                      SELECT 1
                      FROM [Seguridad].[RolesPermisos] destino
                      WHERE destino.[RolId] = rp.[RolId]
                        AND destino.[Modulo] = N'Compras.Variedades'
                        AND destino.[Accion] = rp.[Accion]);

                DELETE FROM [Seguridad].[RolesPermisos]
                WHERE [Modulo] = N'Inventario.Variedades';

                INSERT INTO [Seguridad].[RolesPermisos] ([RolId], [Modulo], [Accion])
                SELECT DISTINCT rp.[RolId], N'Compras.Tipos', rp.[Accion]
                FROM [Seguridad].[RolesPermisos] rp
                WHERE rp.[Modulo] = N'Inventario.TiposProceso'
                  AND NOT EXISTS (
                      SELECT 1
                      FROM [Seguridad].[RolesPermisos] destino
                      WHERE destino.[RolId] = rp.[RolId]
                        AND destino.[Modulo] = N'Compras.Tipos'
                        AND destino.[Accion] = rp.[Accion]);

                DELETE FROM [Seguridad].[RolesPermisos]
                WHERE [Modulo] = N'Inventario.TiposProceso';

                DROP TABLE #MapTipoProceso;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                IF OBJECT_ID(N'[Compras].[FK_ComprasCafe_VariedadesCafe_VariedadCafeId]', N'F') IS NOT NULL
                    ALTER TABLE [Compras].[ComprasCafe]
                        DROP CONSTRAINT [FK_ComprasCafe_VariedadesCafe_VariedadCafeId];

                IF OBJECT_ID(N'[Inventario].[FK_LotesCafeTerminado_TiposCompraCafe_TipoCompraCafeId]', N'F') IS NOT NULL
                    ALTER TABLE [Inventario].[LotesCafeTerminado]
                        DROP CONSTRAINT [FK_LotesCafeTerminado_TiposCompraCafe_TipoCompraCafeId];

                IF EXISTS (
                    SELECT 1
                    FROM sys.indexes
                    WHERE [name] = N'IX_Compras_ComprasCafe_VariedadCafeId'
                      AND [object_id] = OBJECT_ID(N'[Compras].[ComprasCafe]'))
                    DROP INDEX [IX_Compras_ComprasCafe_VariedadCafeId] ON [Compras].[ComprasCafe];

                IF EXISTS (
                    SELECT 1
                    FROM sys.indexes
                    WHERE [name] = N'IX_Inventario_LotesCafeTerminado_TipoCompraCafeId'
                      AND [object_id] = OBJECT_ID(N'[Inventario].[LotesCafeTerminado]'))
                    DROP INDEX [IX_Inventario_LotesCafeTerminado_TipoCompraCafeId]
                        ON [Inventario].[LotesCafeTerminado];
                """);

            // Restaurar el proceso del lote desde la tabla legacy.
            migrationBuilder.Sql(
                """
                IF OBJECT_ID(N'[Compras].[TiposProcesoCafeLegacy]', N'U') IS NOT NULL
                BEGIN
                    ALTER SCHEMA [Inventario] TRANSFER [Compras].[TiposProcesoCafeLegacy];
                    EXEC sp_rename N'[Inventario].[TiposProcesoCafeLegacy]', N'TiposProcesoCafe';
                END

                ALTER TABLE [Inventario].[LotesCafeTerminado] ADD [TipoProcesoCafeId] int NULL;
                """);

            migrationBuilder.Sql(
                """
                EXEC(N'UPDATE l
                SET l.[TipoProcesoCafeId] = p.[TipoProcesoCafeId]
                FROM [Inventario].[LotesCafeTerminado] l
                INNER JOIN [Compras].[TiposCompraCafe] c
                    ON c.[TipoCompraCafeId] = l.[TipoCompraCafeId]
                INNER JOIN [Inventario].[TiposProcesoCafe] p
                    ON UPPER(LTRIM(RTRIM(p.[Codigo]))) = UPPER(LTRIM(RTRIM(c.[Codigo])));');
                """);

            migrationBuilder.Sql(
                "ALTER TABLE [Inventario].[LotesCafeTerminado] DROP COLUMN [TipoCompraCafeId];");

            migrationBuilder.Sql(
                """
                EXEC(N'CREATE INDEX [IX_Inventario_LotesCafeTerminado_TipoProcesoCafeId]
                    ON [Inventario].[LotesCafeTerminado] ([TipoProcesoCafeId]);');

                EXEC(N'ALTER TABLE [Inventario].[LotesCafeTerminado]
                    ADD CONSTRAINT [FK_LotesCafeTerminado_TiposProcesoCafe_TipoProcesoCafeId]
                    FOREIGN KEY ([TipoProcesoCafeId])
                    REFERENCES [Inventario].[TiposProcesoCafe] ([TipoProcesoCafeId]);');
                """);

            // Devolver variedades a Inventario.
            migrationBuilder.Sql(
                """
                ALTER SCHEMA [Inventario] TRANSFER [Compras].[VariedadesCafe];

                IF EXISTS (
                    SELECT 1
                    FROM sys.indexes
                    WHERE [name] = N'UQ_Compras_VariedadesCafe_Codigo'
                      AND [object_id] = OBJECT_ID(N'[Inventario].[VariedadesCafe]'))
                    EXEC sp_rename N'[Inventario].[VariedadesCafe].[UQ_Compras_VariedadesCafe_Codigo]',
                        N'UQ_Inventario_VariedadesCafe_Codigo', N'INDEX';

                IF EXISTS (
                    SELECT 1
                    FROM sys.indexes
                    WHERE [name] = N'UQ_Compras_VariedadesCafe_Nombre'
                      AND [object_id] = OBJECT_ID(N'[Inventario].[VariedadesCafe]'))
                    EXEC sp_rename N'[Inventario].[VariedadesCafe].[UQ_Compras_VariedadesCafe_Nombre]',
                        N'UQ_Inventario_VariedadesCafe_Nombre', N'INDEX';
                """);

            // Retirar la variedad de la compra.
            migrationBuilder.Sql(
                """
                ALTER TABLE [Compras].[ComprasCafe] DROP COLUMN [VariedadCafeId];
                ALTER TABLE [Compras].[ComprasCafe] DROP COLUMN [VariedadCodigoAplicado];
                ALTER TABLE [Compras].[ComprasCafe] DROP COLUMN [VariedadNombreAplicado];
                """);

            // Devolver a los roles las filas viejas sin eliminar las nuevas.
            migrationBuilder.Sql(
                """
                INSERT INTO [Seguridad].[RolesPermisos] ([RolId], [Modulo], [Accion])
                SELECT DISTINCT rp.[RolId], N'Inventario.Variedades', rp.[Accion]
                FROM [Seguridad].[RolesPermisos] rp
                WHERE rp.[Modulo] = N'Compras.Variedades'
                  AND NOT EXISTS (
                      SELECT 1
                      FROM [Seguridad].[RolesPermisos] destino
                      WHERE destino.[RolId] = rp.[RolId]
                        AND destino.[Modulo] = N'Inventario.Variedades'
                        AND destino.[Accion] = rp.[Accion]);

                DELETE FROM [Seguridad].[RolesPermisos]
                WHERE [Modulo] = N'Compras.Variedades';

                INSERT INTO [Seguridad].[RolesPermisos] ([RolId], [Modulo], [Accion])
                SELECT DISTINCT rp.[RolId], N'Inventario.TiposProceso', rp.[Accion]
                FROM [Seguridad].[RolesPermisos] rp
                WHERE rp.[Modulo] = N'Compras.Tipos'
                  AND NOT EXISTS (
                      SELECT 1
                      FROM [Seguridad].[RolesPermisos] destino
                      WHERE destino.[RolId] = rp.[RolId]
                        AND destino.[Modulo] = N'Inventario.TiposProceso'
                        AND destino.[Accion] = rp.[Accion]);
                """);
        }
    }
}
