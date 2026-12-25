using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Tests;

/// <summary>
/// Verifica la migración de permisos que unifica la consulta de compras e
/// inventario de materia prima bajo <c>Compras.Compras:Ver</c>.
/// </summary>
[Collection("SqlIntegration")]
public sealed class UnificarPermisoConsultaComprasMigracionSqlTests
{
    private const string PreviousMigration = "20261222202607_AddWebSchema";

    [Fact]
    public async Task Migracion_MigraPermisosConservaDatosYEliminaSoloLaClaveAnterior()
    {
        var baseConnection = Environment.GetEnvironmentVariable(
            "PROYECTOCAFE_INTEGRATION_CONNECTION_STRING")
            ?? "Server=localhost;Database=ProyectoCafe_IntegrationTests;" +
               "Trusted_Connection=True;TrustServerCertificate=True;";

        var databaseName = $"ProyectoCafe_PermisoCompras_{Guid.NewGuid():N}";
        var masterConnection = new SqlConnectionStringBuilder(baseConnection)
        {
            InitialCatalog = "master",
        };
        var testConnection = new SqlConnectionStringBuilder(baseConnection)
        {
            InitialCatalog = databaseName,
        };

        await ExecuteAsync(
            masterConnection.ConnectionString,
            $"CREATE DATABASE [{databaseName}];");

        try
        {
            var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
                .UseSqlServer(testConnection.ConnectionString)
                .Options;

            await using var db = new ProyectoCafeDbContext(options);
            await db.GetService<IMigrator>().MigrateAsync(PreviousMigration);
            await db.Database.ExecuteSqlRawAsync(SeedSql);

            await db.Database.MigrateAsync();

            Assert.Equal(0, await ScalarIntAsync(
                testConnection.ConnectionString,
                """
                SELECT COUNT(*)
                FROM [Seguridad].[RolesPermisos]
                WHERE [Modulo] = N'Compras.Inventario' AND [Accion] = N'Ver';
                """));
            Assert.Equal(3, await ScalarIntAsync(
                testConnection.ConnectionString,
                """
                SELECT COUNT(*)
                FROM [Seguridad].[RolesPermisos]
                WHERE [Modulo] = N'Compras.Inventario' AND [Accion] = N'Crear';
                """));
            Assert.Equal(4, await ScalarIntAsync(
                testConnection.ConnectionString,
                """
                SELECT COUNT(*)
                FROM [Seguridad].[RolesPermisos]
                WHERE [Modulo] = N'Compras.Compras' AND [Accion] = N'Ver';
                """));
            Assert.Equal(1, await ScalarIntAsync(
                testConnection.ConnectionString,
                """
                SELECT COUNT(*)
                FROM [Seguridad].[RolesPermisos] destino
                INNER JOIN [Seguridad].[Roles] rol ON rol.[RolId] = destino.[RolId]
                WHERE rol.[Nombre] = N'R4'
                  AND destino.[Modulo] = N'Compras.Compras'
                  AND destino.[Accion] = N'Ver';
                """));

            Assert.Equal(0, await ScalarIntAsync(
                testConnection.ConnectionString,
                """
                SELECT COUNT(*)
                FROM [Seguridad].[ExcepcionesPermisosUsuario]
                WHERE [Modulo] = N'Compras.Inventario' AND [Accion] = N'Ver';
                """));
            Assert.Equal(4, await ScalarIntAsync(
                testConnection.ConnectionString,
                """
                SELECT COUNT(*)
                FROM [Seguridad].[ExcepcionesPermisosUsuario]
                WHERE [Modulo] = N'Compras.Compras' AND [Accion] = N'Ver';
                """));
            Assert.Equal(1, await ScalarIntAsync(
                testConnection.ConnectionString,
                """
                SELECT COUNT(*)
                FROM [Seguridad].[ExcepcionesPermisosUsuario] excepcion
                INNER JOIN [Seguridad].[Usuarios] usuario ON usuario.[UsuarioId] = excepcion.[UsuarioId]
                WHERE usuario.[Email] = N'u3@test.local'
                  AND excepcion.[Modulo] = N'Compras.Compras'
                  AND excepcion.[Accion] = N'Ver'
                  AND excepcion.[Permitido] = 0;
                """));
            Assert.Equal(1, await ScalarIntAsync(
                testConnection.ConnectionString,
                """
                SELECT COUNT(*)
                FROM [Seguridad].[ExcepcionesPermisosUsuario]
                WHERE [Modulo] = N'Compras.Inventario' AND [Accion] = N'Crear';
                """));

            Assert.Equal(0, await ScalarIntAsync(
                testConnection.ConnectionString,
                """
                SELECT COUNT(*)
                FROM [Seguridad].[InvitacionesUsuariosPermisos]
                WHERE [Modulo] = N'Compras.Inventario' AND [Accion] = N'Ver';
                """));
            Assert.Equal(3, await ScalarIntAsync(
                testConnection.ConnectionString,
                """
                SELECT COUNT(*)
                FROM [Seguridad].[InvitacionesUsuariosPermisos]
                WHERE [Modulo] = N'Compras.Compras' AND [Accion] = N'Ver';
                """));
            Assert.Equal(1, await ScalarIntAsync(
                testConnection.ConnectionString,
                """
                SELECT COUNT(*)
                FROM [Seguridad].[InvitacionesUsuariosPermisos] permiso
                INNER JOIN [Seguridad].[InvitacionesUsuarios] invitacion
                    ON invitacion.[InvitacionUsuarioId] = permiso.[InvitacionUsuarioId]
                WHERE invitacion.[TokenHash] = N'H3'
                  AND permiso.[Modulo] = N'Compras.Compras'
                  AND permiso.[Accion] = N'Ver'
                  AND permiso.[Permitido] = 0;
                """));
            Assert.Equal(1, await ScalarIntAsync(
                testConnection.ConnectionString,
                """
                SELECT COUNT(*)
                FROM [Seguridad].[InvitacionesUsuariosPermisos]
                WHERE [Modulo] = N'Compras.Inventario' AND [Accion] = N'Crear';
                """));

            Assert.Equal(0, await ScalarIntAsync(
                testConnection.ConnectionString,
                """
                SELECT COUNT(*)
                FROM [Seguridad].[PermisosCatalogo]
                WHERE [Modulo] = N'Compras.Inventario' AND [Accion] = N'Ver';
                """));
            Assert.Equal(1, await ScalarIntAsync(
                testConnection.ConnectionString,
                """
                SELECT COUNT(*)
                FROM [Seguridad].[PermisosCatalogo]
                WHERE [Modulo] = N'Compras.Inventario' AND [Accion] = N'Crear';
                """));
            Assert.Equal(1, await ScalarIntAsync(
                testConnection.ConnectionString,
                "SELECT COUNT(*) FROM [Seguridad].[AuditoriaAccesos];"));

            // El Down conservador repone la clave anterior sin borrar la nueva.
            await db.GetService<IMigrator>().MigrateAsync(PreviousMigration);

            Assert.Equal(4, await ScalarIntAsync(
                testConnection.ConnectionString,
                """
                SELECT COUNT(*)
                FROM [Seguridad].[RolesPermisos]
                WHERE [Modulo] = N'Compras.Inventario' AND [Accion] = N'Ver';
                """));
            Assert.Equal(4, await ScalarIntAsync(
                testConnection.ConnectionString,
                """
                SELECT COUNT(*)
                FROM [Seguridad].[RolesPermisos]
                WHERE [Modulo] = N'Compras.Compras' AND [Accion] = N'Ver';
                """));
            Assert.Equal(4, await ScalarIntAsync(
                testConnection.ConnectionString,
                """
                SELECT COUNT(*)
                FROM [Seguridad].[ExcepcionesPermisosUsuario]
                WHERE [Modulo] = N'Compras.Inventario' AND [Accion] = N'Ver';
                """));
            Assert.Equal(3, await ScalarIntAsync(
                testConnection.ConnectionString,
                """
                SELECT COUNT(*)
                FROM [Seguridad].[InvitacionesUsuariosPermisos]
                WHERE [Modulo] = N'Compras.Inventario' AND [Accion] = N'Ver';
                """));
            Assert.Equal(1, await ScalarIntAsync(
                testConnection.ConnectionString,
                """
                SELECT COUNT(*)
                FROM [Seguridad].[PermisosCatalogo]
                WHERE [Modulo] = N'Compras.Inventario' AND [Accion] = N'Ver';
                """));
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await ExecuteAsync(
                masterConnection.ConnectionString,
                $"""
                IF DB_ID(N'{databaseName}') IS NOT NULL
                BEGIN
                    ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{databaseName}];
                END
                """);
        }
    }

    private static async Task<int> ScalarIntAsync(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private const string SeedSql =
        """
        DECLARE @Now datetime2 = SYSUTCDATETIME();

        INSERT INTO [Seguridad].[Roles] ([Nombre], [Estado]) VALUES (N'R1', 1);
        DECLARE @R1 int = SCOPE_IDENTITY();
        INSERT INTO [Seguridad].[Roles] ([Nombre], [Estado]) VALUES (N'R2', 1);
        DECLARE @R2 int = SCOPE_IDENTITY();
        INSERT INTO [Seguridad].[Roles] ([Nombre], [Estado]) VALUES (N'R3', 1);
        DECLARE @R3 int = SCOPE_IDENTITY();
        INSERT INTO [Seguridad].[Roles] ([Nombre], [Estado]) VALUES (N'R4', 1);
        DECLARE @R4 int = SCOPE_IDENTITY();
        INSERT INTO [Seguridad].[Roles] ([Nombre], [Estado]) VALUES (N'R5', 1);
        DECLARE @R5 int = SCOPE_IDENTITY();

        INSERT INTO [Seguridad].[RolesPermisos] ([RolId], [Modulo], [Accion]) VALUES
            (@R1, N'Compras.Inventario', N'Ver'),
            (@R1, N'Compras.Inventario', N'Crear'),
            (@R1, N'Compras.Compras', N'Ver'),
            (@R2, N'Compras.Inventario', N'Crear'),
            (@R3, N'Compras.Inventario', N'Ver'),
            (@R4, N'Compras.Compras', N'Ver'),
            (@R4, N'Compras.Inventario', N'Crear'),
            (@R5, N'Ventas.Ventas', N'Ver');

        INSERT INTO [Seguridad].[Usuarios]
            ([Email], [EmailNormalizado], [Nombre], [PasswordHash], [Estado], [CreadoEn])
        VALUES (N'u1@test.local', N'u1@test.local', N'U1', N'hash', 1, @Now);
        DECLARE @U1 int = SCOPE_IDENTITY();
        INSERT INTO [Seguridad].[Usuarios]
            ([Email], [EmailNormalizado], [Nombre], [PasswordHash], [Estado], [CreadoEn])
        VALUES (N'u2@test.local', N'u2@test.local', N'U2', N'hash', 1, @Now);
        DECLARE @U2 int = SCOPE_IDENTITY();
        INSERT INTO [Seguridad].[Usuarios]
            ([Email], [EmailNormalizado], [Nombre], [PasswordHash], [Estado], [CreadoEn])
        VALUES (N'u3@test.local', N'u3@test.local', N'U3', N'hash', 1, @Now);
        DECLARE @U3 int = SCOPE_IDENTITY();
        INSERT INTO [Seguridad].[Usuarios]
            ([Email], [EmailNormalizado], [Nombre], [PasswordHash], [Estado], [CreadoEn])
        VALUES (N'u4@test.local', N'u4@test.local', N'U4', N'hash', 1, @Now);
        DECLARE @U4 int = SCOPE_IDENTITY();

        INSERT INTO [Seguridad].[ExcepcionesPermisosUsuario]
            ([UsuarioId], [Modulo], [Accion], [Permitido])
        VALUES
            (@U1, N'Compras.Inventario', N'Ver', 1),
            (@U2, N'Compras.Inventario', N'Ver', 0),
            (@U3, N'Compras.Inventario', N'Ver', 1),
            (@U3, N'Compras.Compras', N'Ver', 0),
            (@U4, N'Compras.Inventario', N'Ver', 1),
            (@U4, N'Compras.Inventario', N'Crear', 0);

        INSERT INTO [Seguridad].[InvitacionesUsuarios]
            ([Email], [EmailNormalizado], [Nombre], [TokenHash], [CreadoEn], [ExpiraEn])
        VALUES (N'i1@test.local', N'i1@test.local', N'I1', N'H1', @Now, DATEADD(hour, 1, @Now));
        DECLARE @I1 int = SCOPE_IDENTITY();
        INSERT INTO [Seguridad].[InvitacionesUsuarios]
            ([Email], [EmailNormalizado], [Nombre], [TokenHash], [CreadoEn], [ExpiraEn])
        VALUES (N'i2@test.local', N'i2@test.local', N'I2', N'H2', @Now, DATEADD(hour, 1, @Now));
        DECLARE @I2 int = SCOPE_IDENTITY();
        INSERT INTO [Seguridad].[InvitacionesUsuarios]
            ([Email], [EmailNormalizado], [Nombre], [TokenHash], [CreadoEn], [ExpiraEn])
        VALUES (N'i3@test.local', N'i3@test.local', N'I3', N'H3', @Now, DATEADD(hour, 1, @Now));
        DECLARE @I3 int = SCOPE_IDENTITY();
        INSERT INTO [Seguridad].[InvitacionesUsuarios]
            ([Email], [EmailNormalizado], [Nombre], [TokenHash], [CreadoEn], [ExpiraEn], [UsadoEn])
        VALUES (N'i4@test.local', N'i4@test.local', N'I4', N'H4', @Now, DATEADD(hour, 1, @Now), @Now);
        DECLARE @I4 int = SCOPE_IDENTITY();
        INSERT INTO [Seguridad].[InvitacionesUsuarios]
            ([Email], [EmailNormalizado], [Nombre], [TokenHash], [CreadoEn], [ExpiraEn])
        VALUES (N'i5@test.local', N'i5@test.local', N'I5', N'H5', @Now, DATEADD(hour, -1, @Now));
        DECLARE @I5 int = SCOPE_IDENTITY();
        INSERT INTO [Seguridad].[InvitacionesUsuarios]
            ([Email], [EmailNormalizado], [Nombre], [TokenHash], [CreadoEn], [ExpiraEn], [CanceladaEn])
        VALUES (N'i6@test.local', N'i6@test.local', N'I6', N'H6', @Now, DATEADD(hour, 1, @Now), @Now);
        DECLARE @I6 int = SCOPE_IDENTITY();
        INSERT INTO [Seguridad].[InvitacionesUsuarios]
            ([Email], [EmailNormalizado], [Nombre], [TokenHash], [CreadoEn], [ExpiraEn])
        VALUES (N'i7@test.local', N'i7@test.local', N'I7', N'H7', @Now, DATEADD(hour, 1, @Now));
        DECLARE @I7 int = SCOPE_IDENTITY();

        INSERT INTO [Seguridad].[InvitacionesUsuariosPermisos]
            ([InvitacionUsuarioId], [Modulo], [Accion], [Permitido])
        VALUES
            (@I1, N'Compras.Inventario', N'Ver', 1),
            (@I2, N'Compras.Inventario', N'Ver', 0),
            (@I3, N'Compras.Inventario', N'Ver', 1),
            (@I3, N'Compras.Compras', N'Ver', 0),
            (@I4, N'Compras.Inventario', N'Ver', 1),
            (@I5, N'Compras.Inventario', N'Ver', 1),
            (@I6, N'Compras.Inventario', N'Ver', 1),
            (@I7, N'Compras.Inventario', N'Crear', 0);

        INSERT INTO [Seguridad].[PermisosCatalogo]
            ([Modulo], [Accion], [DetectadoEn])
        VALUES
            (N'Compras.Inventario', N'Ver', @Now),
            (N'Compras.Inventario', N'Crear', @Now),
            (N'Compras.Compras', N'Ver', @Now);

        INSERT INTO [Seguridad].[AuditoriaAccesos]
            ([Accion], [Entidad], [Resumen], [CreadoEn])
        VALUES (N'Prueba', N'Permiso', N'Auditoría previa', @Now);
        """;
}
