using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <summary>
    /// Fase 7: retira la tabla temporal Compras.TiposProcesoCafeLegacy creada en
    /// la Fase 1 para auditoría y rollback lógico.
    ///
    /// Antes de eliminarla se valida que cada fila legacy tenga un equivalente
    /// vigente en Compras.TiposCompraCafe por código o por nombre. Si alguna no
    /// lo tiene, la migración falla: no se elimina información de auditoría que
    /// todavía no esté representada en el catálogo único. Los datos de negocio
    /// (compras, lotes, inventario y ledger) no se tocan.
    ///
    /// Esta migración no es reversible con datos: el Down falla de forma
    /// explícita. El rollback real es restaurar el backup completo previo,
    /// conforme al runbook de despliegue.
    /// </summary>
    public partial class EliminarTiposProcesoCafeLegacy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                IF OBJECT_ID(N'[Compras].[TiposProcesoCafeLegacy]', N'U') IS NOT NULL
                BEGIN
                    -- 1. No debe haber dependencias de esquema (FKs) sobre la tabla.
                    IF EXISTS (
                        SELECT 1
                        FROM sys.foreign_keys
                        WHERE referenced_object_id = OBJECT_ID(N'[Compras].[TiposProcesoCafeLegacy]'))
                    BEGIN
                        THROW 50001, N'No se puede retirar Compras.TiposProcesoCafeLegacy: existen claves foráneas que la referencian.', 1;
                    END;

                    -- 2. Cada fila legacy debe estar representada en el catálogo único.
                    IF EXISTS (
                        SELECT 1
                        FROM [Compras].[TiposProcesoCafeLegacy] p
                        WHERE NOT EXISTS (
                            SELECT 1
                            FROM [Compras].[TiposCompraCafe] c
                            WHERE UPPER(LTRIM(RTRIM(c.[Codigo]))) = UPPER(LTRIM(RTRIM(p.[Codigo])))
                               OR UPPER(LTRIM(RTRIM(c.[Nombre]))) = UPPER(LTRIM(RTRIM(p.[Nombre])))))
                    BEGIN
                        THROW 50002, N'No se puede retirar Compras.TiposProcesoCafeLegacy: hay tipos legacy sin equivalente en Compras.TiposCompraCafe. Regularice el catálogo y vuelva a ejecutar.', 1;
                    END;

                    DROP TABLE [Compras].[TiposProcesoCafeLegacy];
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                THROW 50003, N'La Fase 7 elimina Compras.TiposProcesoCafeLegacy y no puede reconstruir sus datos. El rollback es restaurar el backup completo previo a la migración.', 1;
                """);
        }
    }
}
