/*
  ============================================================================
  ProyectoCafe - Reinicio de datos operativos (SQL Server / Azure SQL)
  ============================================================================

  Objetivo
  --------
  Vaciar las tablas operativas y de negocio, conservar la estructura
  (esquemas, tablas, relaciones, PK, FK, indices, restricciones, triggers y
  columnas calculadas) y restablecer los contadores IDENTITY de las tablas
  vaciadas para que el siguiente registro vuelva a comenzar en 1.

  Se conservan (14 tablas):
  - dbo.__EFMigrationsHistory (historial de migraciones de EF Core).
  - Seguridad.Usuarios, Seguridad.Roles, Seguridad.UsuariosRoles y
    Seguridad.RolesPermisos (acceso y autorizacion).
  - Catalogos base de inventario: Inventario.PresentacionesCafe,
    Inventario.TiposCafe, Inventario.TiposTuesteCafe.
  - Catalogos base de compras: Compras.VariedadesCafe, Compras.TiposCompraCafe.
  - Auditoria de correcciones de fechas de venta:
    Ventas.CorreccionesFechaVenta, Ventas.CorreccionesFechaVentaVentas,
    Ventas.CorreccionesFechaVentaPagos y
    Ventas.CorreccionesFechaVentaMovimientos.

  Se vacian (24 tablas); se reinicia su IDENTITY (23 tablas con IDENTITY;
  Costos.ParametrosCosteo no tiene IDENTITY):
  - Ventas: ComisionesVenta, VentaDetalles, PagosVenta, Ventas, Clientes,
    PreciosVenta, Vendedores, ReglasComision.
  - Costos: AjustesCostoVenta, CostosLoteMateriaPrimaDetalle, CostosLote,
    ParametrosCosteo.
    Las tablas legadas TarifasConcepto y ConceptosCosto ya no existen tras la
    migracion RetirarCatalogoCostoLegacy.
  - Compras: EdicionesConsumoLoteDetalle, EdicionesConsumoLote,
    ComprasCafeIncentivos, EventosCompraCafe,
    MovimientosInventarioCompraCafe, InventarioCompraCafe, SecadosCompraCafe,
    ComprasCafe, Caficultores.
  - Inventario: MovimientosLoteCafe, LotesCafeExistencias,
    LotesCafeTerminado.

  La vista previa ejecuta el mismo plan completo (eliminaciones, verificacion
  de conteos y reinicio/verificacion de IDENTITY) dentro de una transaccion y
  termina con ROLLBACK, por lo que valida el script sin dejar cambios.

  El script falla de forma segura y revierte todo si:
  - la base no tiene el esquema esperado o aparece una tabla no contemplada;
  - queda alguna fila en una tabla a vaciar;
  - cambian los conteos de las tablas preservadas;
  - DBCC CHECKCONSTRAINTS detecta violaciones;
  - un contador IDENTITY no queda en el valor inicial.

  Uso
  ---
  Vista previa (ejecuta todo y hace ROLLBACK):
    sqlcmd -S "<servidor>" -d "<base>" -U "<usuario>" -P "<clave>" ^
           -N -C -b -v ApplyChanges=0 -i tools\sqlserver-reset-datos-operativos.sql

  Aplicar y confirmar:
    sqlcmd -S "<servidor>" -d "<base>" -U "<usuario>" -P "<clave>" ^
           -N -C -b -v ApplyChanges=1 -i tools\sqlserver-reset-datos-operativos.sql

  En SSMS: habilitar modo SQLCMD y ejecutar con el boton "SQLCMD Mode", o
  reemplazar $(ApplyChanges) por 0 (vista previa) o 1 (aplicar).

  Si se desea exigir un nombre de base concreto, asignar @ExpectedDatabase
  (por ejemplo, N'coffee.dev'). Por defecto se valida por el esquema,
  no por el nombre de la base.

  Nota: si una migracion futura agrega o retira tablas, este script aborta
  hasta que se actualice el plan de tablas. Para alinear el esquema usar
  tools/sqlserver-migrate-current.sql.
  ============================================================================
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;

DECLARE @ApplyChanges bit = ISNULL(TRY_CONVERT(bit, '$(ApplyChanges)'), 0);
DECLARE @ExpectedDatabase sysname = NULL;

IF @ExpectedDatabase IS NOT NULL AND DB_NAME() <> @ExpectedDatabase
BEGIN
    THROW 50100, N'Abortado: la base actual no coincide con la base esperada por este script.', 1;
END;

IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
BEGIN
    THROW 50101, N'Abortado: no existe dbo.__EFMigrationsHistory. La base no parece ser la correcta.', 1;
END;

IF OBJECT_ID(N'tempdb..#ResetPlan', N'U') IS NOT NULL DROP TABLE #ResetPlan;
CREATE TABLE #ResetPlan
(
    SchemaName sysname NOT NULL,
    TableName sysname NOT NULL,
    Action varchar(12) NOT NULL,
    DeleteOrder int NULL,
    CONSTRAINT PK_ResetPlan PRIMARY KEY (SchemaName, TableName),
    CONSTRAINT CK_ResetPlan_Action CHECK (Action IN ('PRESERVAR', 'ELIMINAR')),
    CONSTRAINT CK_ResetPlan_Order CHECK
    (
        (Action = 'PRESERVAR' AND DeleteOrder IS NULL)
        OR (Action = 'ELIMINAR' AND DeleteOrder IS NOT NULL)
    )
);

-- Tablas que nunca se vacian: historial, seguridad y catalogos base.
INSERT INTO #ResetPlan (SchemaName, TableName, Action, DeleteOrder)
VALUES
    (N'dbo',        N'__EFMigrationsHistory', N'PRESERVAR', NULL),
    (N'Seguridad',  N'Usuarios',              N'PRESERVAR', NULL),
    (N'Seguridad',  N'Roles',                 N'PRESERVAR', NULL),
    (N'Seguridad',  N'UsuariosRoles',         N'PRESERVAR', NULL),
    (N'Seguridad',  N'RolesPermisos',         N'PRESERVAR', NULL),
    (N'Inventario', N'PresentacionesCafe',    N'PRESERVAR', NULL),
    (N'Inventario', N'TiposCafe',             N'PRESERVAR', NULL),
    (N'Inventario', N'TiposTuesteCafe',       N'PRESERVAR', NULL),
    (N'Compras',    N'VariedadesCafe',        N'PRESERVAR', NULL),
    (N'Compras',    N'TiposCompraCafe',       N'PRESERVAR', NULL),
    (N'Ventas',     N'CorreccionesFechaVenta',             N'PRESERVAR', NULL),
    (N'Ventas',     N'CorreccionesFechaVentaVentas',       N'PRESERVAR', NULL),
    (N'Ventas',     N'CorreccionesFechaVentaPagos',        N'PRESERVAR', NULL),
    (N'Ventas',     N'CorreccionesFechaVentaMovimientos',  N'PRESERVAR', NULL);

-- Tablas operativas y de configuracion a vaciar, en orden hijo -> padre.
INSERT INTO #ResetPlan (SchemaName, TableName, Action, DeleteOrder)
VALUES
    (N'Ventas',     N'ComisionesVenta',                N'ELIMINAR',  10),
    (N'Costos',     N'AjustesCostoVenta',              N'ELIMINAR',  15),
    (N'Ventas',     N'VentaDetalles',                  N'ELIMINAR',  20),
    (N'Ventas',     N'PagosVenta',                     N'ELIMINAR',  30),
    (N'Ventas',     N'Ventas',                         N'ELIMINAR',  40),
    (N'Ventas',     N'Clientes',                       N'ELIMINAR',  50),
    (N'Ventas',     N'PreciosVenta',                   N'ELIMINAR',  60),
    (N'Ventas',     N'Vendedores',                     N'ELIMINAR',  70),
    (N'Ventas',     N'ReglasComision',                 N'ELIMINAR',  80),
    (N'Costos',     N'CostosLoteMateriaPrimaDetalle',  N'ELIMINAR',  85),
    (N'Costos',     N'CostosLote',                     N'ELIMINAR',  90),
    (N'Costos',     N'ParametrosCosteo',               N'ELIMINAR', 120),
    (N'Compras',    N'ComprasCafeIncentivos',          N'ELIMINAR', 130),
    (N'Compras',    N'EventosCompraCafe',              N'ELIMINAR', 140),
    (N'Compras',    N'MovimientosInventarioCompraCafe',N'ELIMINAR', 150),
    (N'Compras',    N'EdicionesConsumoLoteDetalle',    N'ELIMINAR', 151),
    (N'Compras',    N'EdicionesConsumoLote',           N'ELIMINAR', 152),
    (N'Compras',    N'InventarioCompraCafe',           N'ELIMINAR', 160),
    (N'Compras',    N'SecadosCompraCafe',              N'ELIMINAR', 170),
    (N'Compras',    N'ComprasCafe',                    N'ELIMINAR', 180),
    (N'Compras',    N'Caficultores',                   N'ELIMINAR', 190),
    (N'Inventario', N'MovimientosLoteCafe',            N'ELIMINAR', 200),
    (N'Inventario', N'LotesCafeExistencias',           N'ELIMINAR', 210),
    (N'Inventario', N'LotesCafeTerminado',             N'ELIMINAR', 220);

-- Validar que todas las tablas esperadas existan.
IF EXISTS
(
    SELECT 1
    FROM #ResetPlan AS p
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM sys.tables AS t
        INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
        WHERE s.name = p.SchemaName
          AND t.name = p.TableName
          AND t.is_ms_shipped = 0
    )
)
BEGIN
    PRINT N'Tablas esperadas que no existen:';
    SELECT p.SchemaName + N'.' + p.TableName AS TablaFaltante
    FROM #ResetPlan AS p
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM sys.tables AS t
        INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
        WHERE s.name = p.SchemaName
          AND t.name = p.TableName
          AND t.is_ms_shipped = 0
    )
    ORDER BY p.SchemaName, p.TableName;

    THROW 50102, N'Abortado: faltan tablas esperadas. Revise el esquema antes de continuar.', 1;
END;

-- Cualquier tabla no contemplada aborta el proceso: evita vaciar o dejar datos
-- operativos por alto o preservar tablas nuevas sin revision.
IF EXISTS
(
    SELECT 1
    FROM sys.tables AS t
    INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
    WHERE t.is_ms_shipped = 0
      AND NOT EXISTS
      (
          SELECT 1
          FROM #ResetPlan AS p
          WHERE p.SchemaName = s.name
            AND p.TableName = t.name
      )
)
BEGIN
    PRINT N'Tablas no contempladas por el script:';
    SELECT s.name + N'.' + t.name AS TablaNoContemplada
    FROM sys.tables AS t
    INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
    WHERE t.is_ms_shipped = 0
      AND NOT EXISTS
      (
          SELECT 1
          FROM #ResetPlan AS p
          WHERE p.SchemaName = s.name
            AND p.TableName = t.name
      )
    ORDER BY s.name, t.name;

    THROW 50103, N'Abortado: hay tablas no contempladas. Actualice el plan del script antes de ejecutarlo.', 1;
END;

IF OBJECT_ID(N'tempdb..#Counts', N'U') IS NOT NULL DROP TABLE #Counts;
CREATE TABLE #Counts
(
    Phase varchar(10) NOT NULL,
    SchemaName sysname NOT NULL,
    TableName sysname NOT NULL,
    Rows bigint NOT NULL
);

DECLARE @CountsSql nvarchar(max);
DECLARE @Phase varchar(10);

SET @Phase = 'BEFORE';
SELECT @CountsSql = STRING_AGG
(
    CAST
    (
        N'INSERT INTO #Counts (Phase, SchemaName, TableName, Rows) '
        + N'SELECT N''' + @Phase + N''', N'''
        + REPLACE(p.SchemaName, N'''', N'''''') + N''', N'''
        + REPLACE(p.TableName, N'''', N'''''') + N''', COUNT_BIG(*) FROM '
        + QUOTENAME(p.SchemaName) + N'.' + QUOTENAME(p.TableName) + N';'
        AS nvarchar(max)
    ),
    CHAR(10)
) WITHIN GROUP (ORDER BY p.SchemaName, p.TableName)
FROM #ResetPlan AS p;

IF @CountsSql IS NULL
BEGIN
    THROW 50104, N'Abortado: no fue posible construir los conteos iniciales.', 1;
END;

EXEC sys.sp_executesql @CountsSql;

PRINT N'============================================================================';
PRINT N'MODO: ' + CASE WHEN @ApplyChanges = 1 THEN N'APLICAR CAMBIOS' ELSE N'VISTA PREVIA (ROLLBACK)' END;
PRINT N'Base de datos: ' + CONVERT(nvarchar(200), DB_NAME());
PRINT N'Seguridad y catalogos base: CONSERVAR';
PRINT N'============================================================================';

PRINT N'Resumen por accion (conteo actual):';
SELECT
    p.Action AS Accion,
    COUNT(*) AS Tablas,
    SUM(c.Rows) AS Registros
FROM #ResetPlan AS p
INNER JOIN #Counts AS c
    ON c.Phase = 'BEFORE'
   AND c.SchemaName = p.SchemaName
   AND c.TableName = p.TableName
GROUP BY p.Action
ORDER BY p.Action DESC;

PRINT N'Detalle del plan:';
SELECT
    p.DeleteOrder AS Orden,
    p.Action AS Accion,
    p.SchemaName + N'.' + p.TableName AS Tabla,
    c.Rows AS Registros
FROM #ResetPlan AS p
INNER JOIN #Counts AS c
    ON c.Phase = 'BEFORE'
   AND c.SchemaName = p.SchemaName
   AND c.TableName = p.TableName
ORDER BY
    CASE WHEN p.Action = 'ELIMINAR' THEN 0 ELSE 1 END,
    p.DeleteOrder,
    p.SchemaName,
    p.TableName;

DECLARE @DeleteSql nvarchar(max);
SELECT @DeleteSql = STRING_AGG
(
    CAST
    (
        N'DELETE FROM ' + QUOTENAME(p.SchemaName) + N'.' + QUOTENAME(p.TableName)
        + N' WITH (TABLOCKX, HOLDLOCK);'
        AS nvarchar(max)
    ),
    CHAR(10)
) WITHIN GROUP (ORDER BY p.DeleteOrder)
FROM #ResetPlan AS p
WHERE p.Action = 'ELIMINAR';

IF @DeleteSql IS NULL
BEGIN
    THROW 50105, N'Abortado: el plan no contiene tablas para eliminar.', 1;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    PRINT N'Eliminando datos operativos en orden hijo -> padre...';
    EXEC sys.sp_executesql @DeleteSql;

    -- Conteos posteriores dentro de la misma transaccion.
    SET @Phase = 'AFTER';
    SET @CountsSql = NULL;

    SELECT @CountsSql = STRING_AGG
    (
        CAST
        (
            N'INSERT INTO #Counts (Phase, SchemaName, TableName, Rows) '
            + N'SELECT N''' + @Phase + N''', N'''
            + REPLACE(p.SchemaName, N'''', N'''''') + N''', N'''
            + REPLACE(p.TableName, N'''', N'''''') + N''', COUNT_BIG(*) FROM '
            + QUOTENAME(p.SchemaName) + N'.' + QUOTENAME(p.TableName) + N';'
            AS nvarchar(max)
        ),
        CHAR(10)
    ) WITHIN GROUP (ORDER BY p.SchemaName, p.TableName)
    FROM #ResetPlan AS p;

    IF @CountsSql IS NULL
    BEGIN
        THROW 50106, N'Abortado: no fue posible construir los conteos posteriores.', 1;
    END;

    EXEC sys.sp_executesql @CountsSql;

    -- Ninguna tabla a vaciar puede conservar filas.
    IF EXISTS
    (
        SELECT 1
        FROM #ResetPlan AS p
        INNER JOIN #Counts AS c
            ON c.Phase = 'AFTER'
           AND c.SchemaName = p.SchemaName
           AND c.TableName = p.TableName
        WHERE p.Action = 'ELIMINAR'
          AND c.Rows <> 0
    )
    BEGIN
        PRINT N'Tablas que no quedaron vacias:';
        SELECT
            p.SchemaName + N'.' + p.TableName AS Tabla,
            c.Rows AS RegistrosRestantes
        FROM #ResetPlan AS p
        INNER JOIN #Counts AS c
            ON c.Phase = 'AFTER'
           AND c.SchemaName = p.SchemaName
           AND c.TableName = p.TableName
        WHERE p.Action = 'ELIMINAR'
          AND c.Rows <> 0
        ORDER BY p.SchemaName, p.TableName;

        THROW 50107, N'Abortado: quedaron registros en tablas operativas.', 1;
    END;

    -- Las tablas preservadas deben conservar exactamente el mismo conteo.
    IF EXISTS
    (
        SELECT 1
        FROM #ResetPlan AS p
        INNER JOIN #Counts AS b
            ON b.Phase = 'BEFORE'
           AND b.SchemaName = p.SchemaName
           AND b.TableName = p.TableName
        INNER JOIN #Counts AS a
            ON a.Phase = 'AFTER'
           AND a.SchemaName = p.SchemaName
           AND a.TableName = p.TableName
        WHERE p.Action = 'PRESERVAR'
          AND a.Rows <> b.Rows
    )
    BEGIN
        PRINT N'Tablas preservadas cuyo conteo cambio:';
        SELECT
            p.SchemaName + N'.' + p.TableName AS Tabla,
            b.Rows AS Antes,
            a.Rows AS Despues
        FROM #ResetPlan AS p
        INNER JOIN #Counts AS b
            ON b.Phase = 'BEFORE'
           AND b.SchemaName = p.SchemaName
           AND b.TableName = p.TableName
        INNER JOIN #Counts AS a
            ON a.Phase = 'AFTER'
           AND a.SchemaName = p.SchemaName
           AND a.TableName = p.TableName
        WHERE p.Action = 'PRESERVAR'
          AND a.Rows <> b.Rows
        ORDER BY p.SchemaName, p.TableName;

        THROW 50108, N'Abortado: cambiaron los conteos de tablas que debian conservarse.', 1;
    END;

    -- Verificacion de llaves foraneas y restricciones CHECK.
    IF OBJECT_ID(N'tempdb..#FKViolations', N'U') IS NOT NULL DROP TABLE #FKViolations;
    CREATE TABLE #FKViolations
    (
        TableName nvarchar(300) NULL,
        ConstraintName nvarchar(300) NULL,
        WhereClause nvarchar(4000) NULL
    );

    INSERT INTO #FKViolations
    EXEC (N'DBCC CHECKCONSTRAINTS WITH ALL_CONSTRAINTS');

    IF EXISTS (SELECT 1 FROM #FKViolations)
    BEGIN
        PRINT N'Violaciones de restricciones detectadas:';
        SELECT * FROM #FKViolations;
        THROW 50109, N'Abortado: DBCC CHECKCONSTRAINTS detecto violaciones.', 1;
    END;

    -- Reiniciar y verificar IDENTITY en las tablas vaciadas. Se ejecuta tambien
    -- en vista previa: el ROLLBACK revierte el reseed, pero valida el plan.
    -- En SQL Server, DBCC CHECKIDENT(..., RESEED, x) sobre una tabla que nunca
    -- genero identidades deja el siguiente valor en x. Esas tablas se omiten:
    -- su siguiente valor ya es el seed. Las que si tuvieron filas se reinician
    -- con seed - increment para que el siguiente insert reciba el seed.
    DECLARE @ReseedSql nvarchar(max);
    SELECT @ReseedSql = STRING_AGG
    (
        CAST
        (
            N'DBCC CHECKIDENT (N'''
            + REPLACE(QUOTENAME(p.SchemaName) + N'.' + QUOTENAME(p.TableName), N'''', N'''''')
            + N''', RESEED, '
            + CONVERT(nvarchar(40), CONVERT(decimal(38, 0), ic.seed_value)
                                      - CONVERT(decimal(38, 0), ic.increment_value))
            + N') WITH NO_INFOMSGS;'
            AS nvarchar(max)
        ),
        CHAR(10)
    ) WITHIN GROUP (ORDER BY p.DeleteOrder)
    FROM #ResetPlan AS p
    INNER JOIN sys.tables AS t
        ON t.name = p.TableName
       AND t.is_ms_shipped = 0
    INNER JOIN sys.schemas AS s
        ON s.schema_id = t.schema_id
       AND s.name = p.SchemaName
    INNER JOIN sys.identity_columns AS ic
        ON ic.object_id = t.object_id
    WHERE p.Action = 'ELIMINAR'
      AND ic.last_value IS NOT NULL;

    IF @ReseedSql IS NOT NULL
    BEGIN
        PRINT N'Reiniciando contadores IDENTITY...';
        EXEC sys.sp_executesql @ReseedSql;
    END;

    -- Verificar el valor esperado: seed - increment en tablas que ya generaron
    -- identidades (el siguiente insert recibe el seed) y el seed en tablas que
    -- nunca tuvieron filas (no se tocaron).
    IF OBJECT_ID(N'tempdb..#IdentityAfter', N'U') IS NOT NULL DROP TABLE #IdentityAfter;
    CREATE TABLE #IdentityAfter
    (
        SchemaName sysname NOT NULL,
        TableName sysname NOT NULL,
        CurrentValue decimal(38, 0) NULL,
        ExpectedValue decimal(38, 0) NOT NULL
    );

    DECLARE @IdentitySql nvarchar(max);
    SELECT @IdentitySql = STRING_AGG
    (
        CAST
        (
            N'INSERT INTO #IdentityAfter (SchemaName, TableName, CurrentValue, ExpectedValue) '
            + N'SELECT N''' + REPLACE(p.SchemaName, N'''', N'''''') + N''', N'''
            + REPLACE(p.TableName, N'''', N'''''') + N''', IDENT_CURRENT(N'''
            + REPLACE(QUOTENAME(p.SchemaName) + N'.' + QUOTENAME(p.TableName), N'''', N'''''')
            + N'''), '
            + CASE
                  WHEN ic.last_value IS NULL
                      THEN CONVERT(nvarchar(40), CONVERT(decimal(38, 0), ic.seed_value))
                  ELSE CONVERT(nvarchar(40), CONVERT(decimal(38, 0), ic.seed_value)
                                            - CONVERT(decimal(38, 0), ic.increment_value))
              END
            + N';'
            AS nvarchar(max)
        ),
        CHAR(10)
    ) WITHIN GROUP (ORDER BY p.DeleteOrder)
    FROM #ResetPlan AS p
    INNER JOIN sys.tables AS t
        ON t.name = p.TableName
       AND t.is_ms_shipped = 0
    INNER JOIN sys.schemas AS s
        ON s.schema_id = t.schema_id
       AND s.name = p.SchemaName
    INNER JOIN sys.identity_columns AS ic
        ON ic.object_id = t.object_id
    WHERE p.Action = 'ELIMINAR';

    IF @IdentitySql IS NOT NULL
    BEGIN
        EXEC sys.sp_executesql @IdentitySql;
    END;

    IF EXISTS
    (
        SELECT 1
        FROM #IdentityAfter
        WHERE ISNULL(CurrentValue, -1) <> ExpectedValue
    )
    BEGIN
        PRINT N'Contadores IDENTITY que no quedaron en el valor inicial:';
        SELECT
            SchemaName + N'.' + TableName AS Tabla,
            CurrentValue AS ValorActual,
            ExpectedValue AS ValorEsperado
        FROM #IdentityAfter
        WHERE ISNULL(CurrentValue, -1) <> ExpectedValue
        ORDER BY SchemaName, TableName;

        THROW 50110, N'Abortado: un contador IDENTITY no quedo en el valor inicial.', 1;
    END;

    PRINT N'Verificacion posterior (dentro de la transaccion):';
    SELECT
        p.Action AS Accion,
        COUNT(*) AS Tablas,
        SUM(a.Rows) AS Registros
    FROM #ResetPlan AS p
    INNER JOIN #Counts AS a
        ON a.Phase = 'AFTER'
       AND a.SchemaName = p.SchemaName
       AND a.TableName = p.TableName
    GROUP BY p.Action
    ORDER BY p.Action DESC;

    IF @ApplyChanges = 1
    BEGIN
        COMMIT TRANSACTION;
        PRINT N'Reinicio confirmado. Estructura, seguridad y catalogos base conservados.';
    END
    ELSE
    BEGIN
        ROLLBACK TRANSACTION;
        PRINT N'Vista previa completada. Se ejecuto ROLLBACK; la base no fue modificada.';
    END;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
    BEGIN
        ROLLBACK TRANSACTION;
    END;

    THROW;
END CATCH;
