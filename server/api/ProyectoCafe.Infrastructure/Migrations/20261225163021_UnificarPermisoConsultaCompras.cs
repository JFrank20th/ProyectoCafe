using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <summary>
    /// Unifica la consulta de compras e inventario de materia prima bajo el
    /// permiso <c>Compras.Compras:Ver</c>. Los roles que podían consultar o crear
    /// inventario reciben el permiso nuevo antes de retirar el anterior. Las
    /// excepciones de usuario y las invitaciones pendientes conservan su efecto
    /// permitido/denegado al migrar la clave. No se modifica
    /// <c>Compras.Inventario:Crear</c> ni la auditoría.
    ///
    /// El Down es conservador y aditivo: no elimina <c>Compras.Compras:Ver</c>
    /// porque no puede distinguir qué concesiones existían antes de esta
    /// migración, y restaura <c>Compras.Inventario:Ver</c> donde actualmente hay
    /// <c>Compras.Compras:Ver</c>, conservando el efecto permitido/denegado y sin
    /// duplicar claves. Si hubiera una excepción previa con efecto contrario, el
    /// rollback exacto requiere reconciliación manual o restaurar el backup.
    /// </summary>
    public partial class UnificarPermisoConsultaCompras : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Roles con consulta o creación de inventario reciben consulta de compras.
            migrationBuilder.Sql(
                """
                INSERT INTO [Seguridad].[RolesPermisos] ([RolId], [Modulo], [Accion])
                SELECT DISTINCT origen.[RolId], N'Compras.Compras', N'Ver'
                FROM [Seguridad].[RolesPermisos] origen
                WHERE origen.[Modulo] = N'Compras.Inventario'
                  AND origen.[Accion] IN (N'Ver', N'Crear')
                  AND NOT EXISTS (
                      SELECT 1
                      FROM [Seguridad].[RolesPermisos] destino
                      WHERE destino.[RolId] = origen.[RolId]
                        AND destino.[Modulo] = N'Compras.Compras'
                        AND destino.[Accion] = N'Ver');
                """);

            // 2. Excepciones de usuario: conserva Permitido y evita duplicar la clave nueva.
            migrationBuilder.Sql(
                """
                INSERT INTO [Seguridad].[ExcepcionesPermisosUsuario]
                    ([UsuarioId], [Modulo], [Accion], [Permitido])
                SELECT DISTINCT origen.[UsuarioId], N'Compras.Compras', N'Ver', origen.[Permitido]
                FROM [Seguridad].[ExcepcionesPermisosUsuario] origen
                WHERE origen.[Modulo] = N'Compras.Inventario'
                  AND origen.[Accion] = N'Ver'
                  AND NOT EXISTS (
                      SELECT 1
                      FROM [Seguridad].[ExcepcionesPermisosUsuario] destino
                      WHERE destino.[UsuarioId] = origen.[UsuarioId]
                        AND destino.[Modulo] = N'Compras.Compras'
                        AND destino.[Accion] = N'Ver');
                """);

            // 3. Invitaciones pendientes: conserva Permitido y evita duplicar la clave nueva.
            migrationBuilder.Sql(
                """
                INSERT INTO [Seguridad].[InvitacionesUsuariosPermisos]
                    ([InvitacionUsuarioId], [Modulo], [Accion], [Permitido])
                SELECT DISTINCT origen.[InvitacionUsuarioId], N'Compras.Compras', N'Ver', origen.[Permitido]
                FROM [Seguridad].[InvitacionesUsuariosPermisos] origen
                INNER JOIN [Seguridad].[InvitacionesUsuarios] invitacion
                    ON invitacion.[InvitacionUsuarioId] = origen.[InvitacionUsuarioId]
                WHERE origen.[Modulo] = N'Compras.Inventario'
                  AND origen.[Accion] = N'Ver'
                  AND invitacion.[UsadoEn] IS NULL
                  AND invitacion.[CanceladaEn] IS NULL
                  AND invitacion.[ExpiraEn] > SYSUTCDATETIME()
                  AND NOT EXISTS (
                      SELECT 1
                      FROM [Seguridad].[InvitacionesUsuariosPermisos] destino
                      WHERE destino.[InvitacionUsuarioId] = origen.[InvitacionUsuarioId]
                        AND destino.[Modulo] = N'Compras.Compras'
                        AND destino.[Accion] = N'Ver');
                """);

            // 4. Retira únicamente la clave antigua de consulta. Compras.Inventario:Crear
            //    y los registros de auditoría permanecen intactos.
            migrationBuilder.Sql(
                """
                DELETE FROM [Seguridad].[RolesPermisos]
                WHERE [Modulo] = N'Compras.Inventario'
                  AND [Accion] = N'Ver';

                DELETE FROM [Seguridad].[ExcepcionesPermisosUsuario]
                WHERE [Modulo] = N'Compras.Inventario'
                  AND [Accion] = N'Ver';

                DELETE FROM [Seguridad].[InvitacionesUsuariosPermisos]
                WHERE [Modulo] = N'Compras.Inventario'
                  AND [Accion] = N'Ver';

                DELETE FROM [Seguridad].[PermisosCatalogo]
                WHERE [Modulo] = N'Compras.Inventario'
                  AND [Accion] = N'Ver';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Restauración aditiva y conservadora: no elimina las concesiones
            // nuevas de Compras.Compras:Ver y repone Compras.Inventario:Ver donde
            // hoy existe la clave nueva, conservando Permitido y evitando duplicados.
            migrationBuilder.Sql(
                """
                INSERT INTO [Seguridad].[RolesPermisos] ([RolId], [Modulo], [Accion])
                SELECT DISTINCT origen.[RolId], N'Compras.Inventario', N'Ver'
                FROM [Seguridad].[RolesPermisos] origen
                WHERE origen.[Modulo] = N'Compras.Compras'
                  AND origen.[Accion] = N'Ver'
                  AND NOT EXISTS (
                      SELECT 1
                      FROM [Seguridad].[RolesPermisos] destino
                      WHERE destino.[RolId] = origen.[RolId]
                        AND destino.[Modulo] = N'Compras.Inventario'
                        AND destino.[Accion] = N'Ver');

                INSERT INTO [Seguridad].[ExcepcionesPermisosUsuario]
                    ([UsuarioId], [Modulo], [Accion], [Permitido])
                SELECT DISTINCT origen.[UsuarioId], N'Compras.Inventario', N'Ver', origen.[Permitido]
                FROM [Seguridad].[ExcepcionesPermisosUsuario] origen
                WHERE origen.[Modulo] = N'Compras.Compras'
                  AND origen.[Accion] = N'Ver'
                  AND NOT EXISTS (
                      SELECT 1
                      FROM [Seguridad].[ExcepcionesPermisosUsuario] destino
                      WHERE destino.[UsuarioId] = origen.[UsuarioId]
                        AND destino.[Modulo] = N'Compras.Inventario'
                        AND destino.[Accion] = N'Ver');

                INSERT INTO [Seguridad].[InvitacionesUsuariosPermisos]
                    ([InvitacionUsuarioId], [Modulo], [Accion], [Permitido])
                SELECT DISTINCT origen.[InvitacionUsuarioId], N'Compras.Inventario', N'Ver', origen.[Permitido]
                FROM [Seguridad].[InvitacionesUsuariosPermisos] origen
                INNER JOIN [Seguridad].[InvitacionesUsuarios] invitacion
                    ON invitacion.[InvitacionUsuarioId] = origen.[InvitacionUsuarioId]
                WHERE origen.[Modulo] = N'Compras.Compras'
                  AND origen.[Accion] = N'Ver'
                  AND invitacion.[UsadoEn] IS NULL
                  AND invitacion.[CanceladaEn] IS NULL
                  AND invitacion.[ExpiraEn] > SYSUTCDATETIME()
                  AND NOT EXISTS (
                      SELECT 1
                      FROM [Seguridad].[InvitacionesUsuariosPermisos] destino
                      WHERE destino.[InvitacionUsuarioId] = origen.[InvitacionUsuarioId]
                        AND destino.[Modulo] = N'Compras.Inventario'
                        AND destino.[Accion] = N'Ver');

                INSERT INTO [Seguridad].[PermisosCatalogo]
                    ([Modulo], [Accion], [DetectadoEn], [RevisadoEn])
                SELECT N'Compras.Inventario', N'Ver', SYSUTCDATETIME(), NULL
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM [Seguridad].[PermisosCatalogo]
                    WHERE [Modulo] = N'Compras.Inventario'
                      AND [Accion] = N'Ver');
                """);
        }
    }
}
