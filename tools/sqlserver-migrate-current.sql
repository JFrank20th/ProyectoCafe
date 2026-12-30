IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023012804_InitialAdministration'
)
BEGIN
    IF SCHEMA_ID(N'Seguridad') IS NULL EXEC(N'CREATE SCHEMA [Seguridad];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023012804_InitialAdministration'
)
BEGIN
    CREATE TABLE [Seguridad].[Roles] (
        [RolId] int NOT NULL IDENTITY,
        [Nombre] nvarchar(50) NOT NULL,
        [Descripcion] nvarchar(250) NULL,
        [Estado] int NOT NULL DEFAULT 0,
        CONSTRAINT [PK_Roles] PRIMARY KEY ([RolId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023012804_InitialAdministration'
)
BEGIN
    CREATE TABLE [Seguridad].[Usuarios] (
        [UsuarioId] int NOT NULL IDENTITY,
        [Email] nvarchar(100) NOT NULL,
        [EmailNormalizado] nvarchar(100) NOT NULL,
        [Nombre] nvarchar(150) NOT NULL,
        [PasswordHash] nvarchar(500) NOT NULL,
        [Estado] int NOT NULL DEFAULT 1,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2 NULL,
        [UltimoLoginEn] datetime2 NULL,
        [IntentosFallidosLogin] int NOT NULL DEFAULT 0,
        [LockoutFin] datetime2 NULL,
        CONSTRAINT [PK_Usuarios] PRIMARY KEY ([UsuarioId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023012804_InitialAdministration'
)
BEGIN
    CREATE TABLE [Seguridad].[RolesPermisos] (
        [RolId] int NOT NULL,
        [Modulo] nvarchar(120) NOT NULL,
        [Accion] nvarchar(12) NOT NULL,
        CONSTRAINT [PK_RolesPermisos] PRIMARY KEY ([RolId], [Modulo], [Accion]),
        CONSTRAINT [FK_RolesPermisos_Roles_RolId] FOREIGN KEY ([RolId]) REFERENCES [Seguridad].[Roles] ([RolId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023012804_InitialAdministration'
)
BEGIN
    CREATE TABLE [Seguridad].[UsuariosRoles] (
        [UsuarioId] int NOT NULL,
        [RolId] int NOT NULL,
        CONSTRAINT [PK_UsuariosRoles] PRIMARY KEY ([UsuarioId], [RolId]),
        CONSTRAINT [FK_UsuariosRoles_Roles_RolId] FOREIGN KEY ([RolId]) REFERENCES [Seguridad].[Roles] ([RolId]) ON DELETE CASCADE,
        CONSTRAINT [FK_UsuariosRoles_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023012804_InitialAdministration'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Seguridad_Roles_Nombre] ON [Seguridad].[Roles] ([Nombre]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023012804_InitialAdministration'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Seguridad_Usuarios_EmailNormalizado] ON [Seguridad].[Usuarios] ([EmailNormalizado]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023012804_InitialAdministration'
)
BEGIN
    CREATE INDEX [IX_UsuariosRoles_RolId] ON [Seguridad].[UsuariosRoles] ([RolId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023012804_InitialAdministration'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261023012804_InitialAdministration', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028025431_AddInventarioCafeTerminado'
)
BEGIN
    IF SCHEMA_ID(N'Inventario') IS NULL EXEC(N'CREATE SCHEMA [Inventario];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028025431_AddInventarioCafeTerminado'
)
BEGIN
    CREATE TABLE [Inventario].[LotesCafeTerminado] (
        [LoteCafeId] int NOT NULL IDENTITY,
        [CodigoLote] nvarchar(50) NOT NULL,
        [FechaProduccion] datetime2(7) NOT NULL,
        [FechaEnvasado] datetime2(7) NULL,
        [FechaVencimiento] datetime2(7) NULL,
        [Estado] int NOT NULL DEFAULT 1,
        [Observacion] nvarchar(250) NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_LotesCafeTerminado] PRIMARY KEY ([LoteCafeId]),
        CONSTRAINT [CK_Inventario_LotesCafeTerminado_Fechas] CHECK ([FechaVencimiento] IS NULL OR [FechaVencimiento] >= [FechaProduccion])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028025431_AddInventarioCafeTerminado'
)
BEGIN
    CREATE TABLE [Inventario].[PresentacionesCafe] (
        [PresentacionCafeId] int NOT NULL IDENTITY,
        [Codigo] nvarchar(20) NOT NULL,
        [Nombre] nvarchar(80) NOT NULL,
        [PesoUnitarioGramos] int NOT NULL,
        [Estado] int NOT NULL DEFAULT 1,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_PresentacionesCafe] PRIMARY KEY ([PresentacionCafeId]),
        CONSTRAINT [CK_Inventario_PresentacionesCafe_PesoUnitarioGramos] CHECK ([PesoUnitarioGramos] > 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028025431_AddInventarioCafeTerminado'
)
BEGIN
    CREATE TABLE [Inventario].[TiposCafe] (
        [TipoCafeId] int NOT NULL IDENTITY,
        [Codigo] nvarchar(20) NOT NULL,
        [Nombre] nvarchar(80) NOT NULL,
        [Estado] int NOT NULL DEFAULT 1,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_TiposCafe] PRIMARY KEY ([TipoCafeId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028025431_AddInventarioCafeTerminado'
)
BEGIN
    CREATE TABLE [Inventario].[LotesCafeExistencias] (
        [LoteCafeExistenciaId] int NOT NULL IDENTITY,
        [LoteCafeId] int NOT NULL,
        [PresentacionCafeId] int NOT NULL,
        [TipoCafeId] int NOT NULL,
        [CantidadPaquetes] int NOT NULL DEFAULT 0,
        [PesoUnitarioGramos] int NOT NULL,
        [PesoNetoKg] AS CAST((CAST([CantidadPaquetes] AS decimal(18,3)) * [PesoUnitarioGramos]) / 1000.0 AS decimal(18,3)) PERSISTED,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_LotesCafeExistencias] PRIMARY KEY ([LoteCafeExistenciaId]),
        CONSTRAINT [CK_Inventario_LotesCafeExistencias_CantidadPaquetes] CHECK ([CantidadPaquetes] >= 0),
        CONSTRAINT [CK_Inventario_LotesCafeExistencias_PesoUnitarioGramos] CHECK ([PesoUnitarioGramos] > 0),
        CONSTRAINT [FK_LotesCafeExistencias_LotesCafeTerminado_LoteCafeId] FOREIGN KEY ([LoteCafeId]) REFERENCES [Inventario].[LotesCafeTerminado] ([LoteCafeId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_LotesCafeExistencias_PresentacionesCafe_PresentacionCafeId] FOREIGN KEY ([PresentacionCafeId]) REFERENCES [Inventario].[PresentacionesCafe] ([PresentacionCafeId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_LotesCafeExistencias_TiposCafe_TipoCafeId] FOREIGN KEY ([TipoCafeId]) REFERENCES [Inventario].[TiposCafe] ([TipoCafeId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028025431_AddInventarioCafeTerminado'
)
BEGIN
    CREATE TABLE [Inventario].[MovimientosLoteCafe] (
        [MovimientoLoteCafeId] int NOT NULL IDENTITY,
        [LoteCafeExistenciaId] int NOT NULL,
        [TipoMovimiento] int NOT NULL,
        [CantidadPaquetes] int NOT NULL,
        [PesoNetoKg] decimal(18,3) NOT NULL,
        [FechaMovimiento] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [Referencia] nvarchar(100) NULL,
        [Observacion] nvarchar(250) NULL,
        [UsuarioId] int NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        CONSTRAINT [PK_MovimientosLoteCafe] PRIMARY KEY ([MovimientoLoteCafeId]),
        CONSTRAINT [CK_Inventario_MovimientosLoteCafe_CantidadPaquetes] CHECK ([CantidadPaquetes] > 0),
        CONSTRAINT [CK_Inventario_MovimientosLoteCafe_PesoNetoKg] CHECK ([PesoNetoKg] > 0),
        CONSTRAINT [FK_MovimientosLoteCafe_LotesCafeExistencias_LoteCafeExistenciaId] FOREIGN KEY ([LoteCafeExistenciaId]) REFERENCES [Inventario].[LotesCafeExistencias] ([LoteCafeExistenciaId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MovimientosLoteCafe_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028025431_AddInventarioCafeTerminado'
)
BEGIN
    CREATE INDEX [IX_Inventario_LotesCafeExistencias_PresentacionTipo] ON [Inventario].[LotesCafeExistencias] ([PresentacionCafeId], [TipoCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028025431_AddInventarioCafeTerminado'
)
BEGIN
    CREATE INDEX [IX_LotesCafeExistencias_TipoCafeId] ON [Inventario].[LotesCafeExistencias] ([TipoCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028025431_AddInventarioCafeTerminado'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Inventario_LotesCafeExistencias_LotePresentacionTipo] ON [Inventario].[LotesCafeExistencias] ([LoteCafeId], [PresentacionCafeId], [TipoCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028025431_AddInventarioCafeTerminado'
)
BEGIN
    CREATE INDEX [IX_Inventario_LotesCafeTerminado_Estado_FechaProduccion] ON [Inventario].[LotesCafeTerminado] ([Estado], [FechaProduccion]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028025431_AddInventarioCafeTerminado'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Inventario_LotesCafeTerminado_CodigoLote] ON [Inventario].[LotesCafeTerminado] ([CodigoLote]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028025431_AddInventarioCafeTerminado'
)
BEGIN
    CREATE INDEX [IX_Inventario_MovimientosLoteCafe_ExistenciaFecha] ON [Inventario].[MovimientosLoteCafe] ([LoteCafeExistenciaId], [FechaMovimiento]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028025431_AddInventarioCafeTerminado'
)
BEGIN
    CREATE INDEX [IX_MovimientosLoteCafe_UsuarioId] ON [Inventario].[MovimientosLoteCafe] ([UsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028025431_AddInventarioCafeTerminado'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Inventario_PresentacionesCafe_Codigo] ON [Inventario].[PresentacionesCafe] ([Codigo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028025431_AddInventarioCafeTerminado'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Inventario_PresentacionesCafe_Nombre] ON [Inventario].[PresentacionesCafe] ([Nombre]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028025431_AddInventarioCafeTerminado'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Inventario_TiposCafe_Codigo] ON [Inventario].[TiposCafe] ([Codigo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028025431_AddInventarioCafeTerminado'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Inventario_TiposCafe_Nombre] ON [Inventario].[TiposCafe] ([Nombre]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028025431_AddInventarioCafeTerminado'
)
BEGIN
    IF NOT EXISTS (SELECT 1 FROM [Inventario].[PresentacionesCafe] WHERE [Codigo] = N'250G')
    BEGIN
        INSERT INTO [Inventario].[PresentacionesCafe] ([Codigo], [Nombre], [PesoUnitarioGramos], [Estado])
        VALUES (N'250G', N'250 g', 250, 1);
    END;

    IF NOT EXISTS (SELECT 1 FROM [Inventario].[PresentacionesCafe] WHERE [Codigo] = N'454G')
    BEGIN
        INSERT INTO [Inventario].[PresentacionesCafe] ([Codigo], [Nombre], [PesoUnitarioGramos], [Estado])
        VALUES (N'454G', N'454 g', 454, 1);
    END;

    IF NOT EXISTS (SELECT 1 FROM [Inventario].[TiposCafe] WHERE [Codigo] = N'GRANO')
    BEGIN
        INSERT INTO [Inventario].[TiposCafe] ([Codigo], [Nombre], [Estado])
        VALUES (N'GRANO', N'Grano', 1);
    END;

    IF NOT EXISTS (SELECT 1 FROM [Inventario].[TiposCafe] WHERE [Codigo] = N'MOLIDO')
    BEGIN
        INSERT INTO [Inventario].[TiposCafe] ([Codigo], [Nombre], [Estado])
        VALUES (N'MOLIDO', N'Molido', 1);
    END;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028025431_AddInventarioCafeTerminado'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261028025431_AddInventarioCafeTerminado', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030233633_AddVentasPrecios'
)
BEGIN
    IF SCHEMA_ID(N'Ventas') IS NULL EXEC(N'CREATE SCHEMA [Ventas];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030233633_AddVentasPrecios'
)
BEGIN
    CREATE TABLE [Ventas].[PreciosVenta] (
        [PrecioVentaId] int NOT NULL IDENTITY,
        [Nombre] nvarchar(80) NOT NULL,
        [PresentacionCafeId] int NOT NULL,
        [Precio] decimal(18,2) NOT NULL,
        [Estado] int NOT NULL DEFAULT 1,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_PreciosVenta] PRIMARY KEY ([PrecioVentaId]),
        CONSTRAINT [FK_PreciosVenta_PresentacionesCafe_PresentacionCafeId] FOREIGN KEY ([PresentacionCafeId]) REFERENCES [Inventario].[PresentacionesCafe] ([PresentacionCafeId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030233633_AddVentasPrecios'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Ventas_PreciosVenta_PresentacionNombre] ON [Ventas].[PreciosVenta] ([PresentacionCafeId], [Nombre]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030233633_AddVentasPrecios'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261030233633_AddVentasPrecios', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030234522_AddVentasClientes'
)
BEGIN
    CREATE TABLE [Ventas].[Clientes] (
        [ClienteId] int NOT NULL IDENTITY,
        [TipoIdentificacion] nvarchar(10) NOT NULL,
        [NumeroIdentificacion] nvarchar(30) NOT NULL,
        [Nombre] nvarchar(150) NOT NULL,
        [Telefono] nvarchar(30) NULL,
        [Email] nvarchar(100) NULL,
        [Direccion] nvarchar(200) NULL,
        [Observacion] nvarchar(250) NULL,
        [Estado] int NOT NULL DEFAULT 1,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Clientes] PRIMARY KEY ([ClienteId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030234522_AddVentasClientes'
)
BEGIN
    CREATE INDEX [IX_Ventas_Clientes_Nombre] ON [Ventas].[Clientes] ([Nombre]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030234522_AddVentasClientes'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Ventas_Clientes_NumeroIdentificacion] ON [Ventas].[Clientes] ([NumeroIdentificacion]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030234522_AddVentasClientes'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261030234522_AddVentasClientes', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030235506_AddVentas'
)
BEGIN
    CREATE TABLE [Ventas].[Ventas] (
        [VentaId] int NOT NULL IDENTITY,
        [NumeroVenta] int NOT NULL,
        [FechaVenta] datetime2(7) NOT NULL,
        [ClienteId] int NULL,
        [Estado] int NOT NULL DEFAULT 1,
        [Observacion] nvarchar(250) NULL,
        [Total] decimal(18,2) NOT NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Ventas] PRIMARY KEY ([VentaId]),
        CONSTRAINT [FK_Ventas_Clientes_ClienteId] FOREIGN KEY ([ClienteId]) REFERENCES [Ventas].[Clientes] ([ClienteId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030235506_AddVentas'
)
BEGIN
    CREATE TABLE [Ventas].[VentaDetalles] (
        [VentaDetalleId] int NOT NULL IDENTITY,
        [VentaId] int NOT NULL,
        [PresentacionCafeId] int NOT NULL,
        [TipoCafeId] int NOT NULL,
        [PrecioVentaId] int NOT NULL,
        [CantidadPaquetes] int NOT NULL,
        [PrecioUnitario] decimal(18,2) NOT NULL,
        [Subtotal] decimal(18,2) NOT NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        CONSTRAINT [PK_VentaDetalles] PRIMARY KEY ([VentaDetalleId]),
        CONSTRAINT [FK_VentaDetalles_PreciosVenta_PrecioVentaId] FOREIGN KEY ([PrecioVentaId]) REFERENCES [Ventas].[PreciosVenta] ([PrecioVentaId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_VentaDetalles_PresentacionesCafe_PresentacionCafeId] FOREIGN KEY ([PresentacionCafeId]) REFERENCES [Inventario].[PresentacionesCafe] ([PresentacionCafeId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_VentaDetalles_TiposCafe_TipoCafeId] FOREIGN KEY ([TipoCafeId]) REFERENCES [Inventario].[TiposCafe] ([TipoCafeId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_VentaDetalles_Ventas_VentaId] FOREIGN KEY ([VentaId]) REFERENCES [Ventas].[Ventas] ([VentaId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030235506_AddVentas'
)
BEGIN
    CREATE INDEX [IX_VentaDetalles_PrecioVentaId] ON [Ventas].[VentaDetalles] ([PrecioVentaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030235506_AddVentas'
)
BEGIN
    CREATE INDEX [IX_VentaDetalles_PresentacionCafeId] ON [Ventas].[VentaDetalles] ([PresentacionCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030235506_AddVentas'
)
BEGIN
    CREATE INDEX [IX_VentaDetalles_TipoCafeId] ON [Ventas].[VentaDetalles] ([TipoCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030235506_AddVentas'
)
BEGIN
    CREATE INDEX [IX_VentaDetalles_VentaId] ON [Ventas].[VentaDetalles] ([VentaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030235506_AddVentas'
)
BEGIN
    CREATE INDEX [IX_Ventas_ClienteId] ON [Ventas].[Ventas] ([ClienteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030235506_AddVentas'
)
BEGIN
    CREATE INDEX [IX_Ventas_Ventas_FechaVenta] ON [Ventas].[Ventas] ([FechaVenta]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030235506_AddVentas'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Ventas_Ventas_NumeroVenta] ON [Ventas].[Ventas] ([NumeroVenta]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030235506_AddVentas'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261030235506_AddVentas', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101003126_AddVariedadesCafe'
)
BEGIN
    CREATE TABLE [Inventario].[VariedadesCafe] (
        [VariedadCafeId] int NOT NULL IDENTITY,
        [Codigo] nvarchar(20) NOT NULL,
        [Nombre] nvarchar(80) NOT NULL,
        [Estado] int NOT NULL DEFAULT 1,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_VariedadesCafe] PRIMARY KEY ([VariedadCafeId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101003126_AddVariedadesCafe'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Inventario_VariedadesCafe_Codigo] ON [Inventario].[VariedadesCafe] ([Codigo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101003126_AddVariedadesCafe'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Inventario_VariedadesCafe_Nombre] ON [Inventario].[VariedadesCafe] ([Nombre]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101003126_AddVariedadesCafe'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261101003126_AddVariedadesCafe', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101004027_AddTiposTuesteCafe'
)
BEGIN
    CREATE TABLE [Inventario].[TiposTuesteCafe] (
        [TipoTuesteCafeId] int NOT NULL IDENTITY,
        [Codigo] nvarchar(20) NOT NULL,
        [Nombre] nvarchar(80) NOT NULL,
        [Estado] int NOT NULL DEFAULT 1,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_TiposTuesteCafe] PRIMARY KEY ([TipoTuesteCafeId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101004027_AddTiposTuesteCafe'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Inventario_TiposTuesteCafe_Codigo] ON [Inventario].[TiposTuesteCafe] ([Codigo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101004027_AddTiposTuesteCafe'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Inventario_TiposTuesteCafe_Nombre] ON [Inventario].[TiposTuesteCafe] ([Nombre]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101004027_AddTiposTuesteCafe'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261101004027_AddTiposTuesteCafe', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101004801_AddTiposProcesoCafe'
)
BEGIN
    CREATE TABLE [Inventario].[TiposProcesoCafe] (
        [TipoProcesoCafeId] int NOT NULL IDENTITY,
        [Codigo] nvarchar(20) NOT NULL,
        [Nombre] nvarchar(80) NOT NULL,
        [Estado] int NOT NULL DEFAULT 1,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_TiposProcesoCafe] PRIMARY KEY ([TipoProcesoCafeId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101004801_AddTiposProcesoCafe'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Inventario_TiposProcesoCafe_Codigo] ON [Inventario].[TiposProcesoCafe] ([Codigo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101004801_AddTiposProcesoCafe'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Inventario_TiposProcesoCafe_Nombre] ON [Inventario].[TiposProcesoCafe] ([Nombre]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101004801_AddTiposProcesoCafe'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261101004801_AddTiposProcesoCafe', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101005741_AddLoteCatalogos'
)
BEGIN
    ALTER TABLE [Inventario].[LotesCafeTerminado] ADD [TipoProcesoCafeId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101005741_AddLoteCatalogos'
)
BEGIN
    ALTER TABLE [Inventario].[LotesCafeTerminado] ADD [TipoTuesteCafeId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101005741_AddLoteCatalogos'
)
BEGIN
    ALTER TABLE [Inventario].[LotesCafeTerminado] ADD [VariedadCafeId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101005741_AddLoteCatalogos'
)
BEGIN
    CREATE INDEX [IX_Inventario_LotesCafeTerminado_TipoProcesoCafeId] ON [Inventario].[LotesCafeTerminado] ([TipoProcesoCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101005741_AddLoteCatalogos'
)
BEGIN
    CREATE INDEX [IX_Inventario_LotesCafeTerminado_TipoTuesteCafeId] ON [Inventario].[LotesCafeTerminado] ([TipoTuesteCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101005741_AddLoteCatalogos'
)
BEGIN
    CREATE INDEX [IX_Inventario_LotesCafeTerminado_VariedadCafeId] ON [Inventario].[LotesCafeTerminado] ([VariedadCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101005741_AddLoteCatalogos'
)
BEGIN
    ALTER TABLE [Inventario].[LotesCafeTerminado] ADD CONSTRAINT [FK_LotesCafeTerminado_TiposProcesoCafe_TipoProcesoCafeId] FOREIGN KEY ([TipoProcesoCafeId]) REFERENCES [Inventario].[TiposProcesoCafe] ([TipoProcesoCafeId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101005741_AddLoteCatalogos'
)
BEGIN
    ALTER TABLE [Inventario].[LotesCafeTerminado] ADD CONSTRAINT [FK_LotesCafeTerminado_TiposTuesteCafe_TipoTuesteCafeId] FOREIGN KEY ([TipoTuesteCafeId]) REFERENCES [Inventario].[TiposTuesteCafe] ([TipoTuesteCafeId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101005741_AddLoteCatalogos'
)
BEGIN
    ALTER TABLE [Inventario].[LotesCafeTerminado] ADD CONSTRAINT [FK_LotesCafeTerminado_VariedadesCafe_VariedadCafeId] FOREIGN KEY ([VariedadCafeId]) REFERENCES [Inventario].[VariedadesCafe] ([VariedadCafeId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101005741_AddLoteCatalogos'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261101005741_AddLoteCatalogos', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101015121_AddPagosYEstadosEntrega'
)
BEGIN
    ALTER TABLE [Ventas].[Ventas] ADD [EstadoEntrega] int NOT NULL DEFAULT 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101015121_AddPagosYEstadosEntrega'
)
BEGIN
    CREATE TABLE [Ventas].[PagosVenta] (
        [PagoVentaId] int NOT NULL IDENTITY,
        [VentaId] int NOT NULL,
        [Monto] decimal(18,2) NOT NULL,
        [FechaPago] datetime2(7) NOT NULL,
        [MetodoPago] nvarchar(50) NOT NULL,
        [Referencia] nvarchar(100) NULL,
        [UsuarioId] int NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        CONSTRAINT [PK_PagosVenta] PRIMARY KEY ([PagoVentaId]),
        CONSTRAINT [CK_Ventas_PagosVenta_Monto] CHECK ([Monto] > 0),
        CONSTRAINT [FK_PagosVenta_Ventas_VentaId] FOREIGN KEY ([VentaId]) REFERENCES [Ventas].[Ventas] ([VentaId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101015121_AddPagosYEstadosEntrega'
)
BEGIN
    CREATE INDEX [IX_Ventas_PagosVenta_VentaId] ON [Ventas].[PagosVenta] ([VentaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101015121_AddPagosYEstadosEntrega'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261101015121_AddPagosYEstadosEntrega', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101021158_AddTrazabilidadCancelacionAnulacion'
)
BEGIN
    ALTER TABLE [Ventas].[Ventas] ADD [AnuladoEn] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101021158_AddTrazabilidadCancelacionAnulacion'
)
BEGIN
    ALTER TABLE [Ventas].[Ventas] ADD [AnuladoPorUsuarioId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101021158_AddTrazabilidadCancelacionAnulacion'
)
BEGIN
    ALTER TABLE [Ventas].[Ventas] ADD [CanceladoEn] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101021158_AddTrazabilidadCancelacionAnulacion'
)
BEGIN
    ALTER TABLE [Ventas].[Ventas] ADD [CanceladoPorUsuarioId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101021158_AddTrazabilidadCancelacionAnulacion'
)
BEGIN
    ALTER TABLE [Ventas].[Ventas] ADD [MotivoAnulacion] nvarchar(250) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101021158_AddTrazabilidadCancelacionAnulacion'
)
BEGIN
    ALTER TABLE [Ventas].[Ventas] ADD [MotivoCancelacion] nvarchar(250) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101021158_AddTrazabilidadCancelacionAnulacion'
)
BEGIN
    CREATE INDEX [IX_Ventas_AnuladoPorUsuarioId] ON [Ventas].[Ventas] ([AnuladoPorUsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101021158_AddTrazabilidadCancelacionAnulacion'
)
BEGIN
    CREATE INDEX [IX_Ventas_CanceladoPorUsuarioId] ON [Ventas].[Ventas] ([CanceladoPorUsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101021158_AddTrazabilidadCancelacionAnulacion'
)
BEGIN
    ALTER TABLE [Ventas].[Ventas] ADD CONSTRAINT [FK_Ventas_Usuarios_AnuladoPorUsuarioId] FOREIGN KEY ([AnuladoPorUsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101021158_AddTrazabilidadCancelacionAnulacion'
)
BEGIN
    ALTER TABLE [Ventas].[Ventas] ADD CONSTRAINT [FK_Ventas_Usuarios_CanceladoPorUsuarioId] FOREIGN KEY ([CanceladoPorUsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101021158_AddTrazabilidadCancelacionAnulacion'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261101021158_AddTrazabilidadCancelacionAnulacion', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    IF SCHEMA_ID(N'Compras') IS NULL EXEC(N'CREATE SCHEMA [Compras];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE TABLE [Compras].[Caficultores] (
        [CaficultorId] int NOT NULL IDENTITY,
        [TipoIdentificacion] nvarchar(10) NOT NULL,
        [NumeroIdentificacion] nvarchar(30) NOT NULL,
        [Nombre] nvarchar(150) NOT NULL,
        [Telefono] nvarchar(30) NULL,
        [Vereda] nvarchar(120) NULL,
        [Finca] nvarchar(120) NULL,
        [Observacion] nvarchar(250) NULL,
        [Estado] int NOT NULL DEFAULT 1,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Caficultores] PRIMARY KEY ([CaficultorId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE TABLE [Compras].[IncentivosCompraCafe] (
        [IncentivoCompraCafeId] int NOT NULL IDENTITY,
        [Codigo] nvarchar(20) NOT NULL,
        [Nombre] nvarchar(80) NOT NULL,
        [Modalidad] int NOT NULL,
        [Valor] decimal(18,4) NOT NULL,
        [Estado] int NOT NULL DEFAULT 1,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_IncentivosCompraCafe] PRIMARY KEY ([IncentivoCompraCafeId]),
        CONSTRAINT [CK_Compras_IncentivosCompraCafe_Valor] CHECK ([Valor] > 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE TABLE [Compras].[PreciosCompraCafe] (
        [PrecioCompraCafeId] int NOT NULL IDENTITY,
        [FechaVigencia] date NOT NULL,
        [PrecioCarga] decimal(18,2) NOT NULL,
        [Estado] int NOT NULL DEFAULT 1,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_PreciosCompraCafe] PRIMARY KEY ([PrecioCompraCafeId]),
        CONSTRAINT [CK_Compras_PreciosCompraCafe_PrecioCarga] CHECK ([PrecioCarga] > 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE TABLE [Compras].[TiposCompraCafe] (
        [TipoCompraCafeId] int NOT NULL IDENTITY,
        [Codigo] nvarchar(20) NOT NULL,
        [Nombre] nvarchar(80) NOT NULL,
        [RequiereSecado] bit NOT NULL,
        [Estado] int NOT NULL DEFAULT 1,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_TiposCompraCafe] PRIMARY KEY ([TipoCompraCafeId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE TABLE [Compras].[ComprasCafe] (
        [CompraCafeId] int NOT NULL IDENTITY,
        [NumeroCompra] int NOT NULL,
        [FechaCompra] date NOT NULL,
        [CaficultorId] int NOT NULL,
        [TipoCompraCafeId] int NOT NULL,
        [PesoInicialKg] decimal(18,3) NOT NULL,
        [CaficultorNombreAplicado] nvarchar(150) NOT NULL,
        [CaficultorIdentificacionAplicada] nvarchar(30) NOT NULL,
        [TipoCompraCodigoAplicado] nvarchar(20) NOT NULL,
        [TipoCompraNombreAplicado] nvarchar(80) NOT NULL,
        [RequiereSecadoAplicado] bit NOT NULL,
        [PrecioCompraCafeId] int NOT NULL,
        [PrecioCargaAplicado] decimal(18,2) NOT NULL,
        [PesoCargaKgAplicado] decimal(18,3) NOT NULL,
        [ValorBase] decimal(18,2) NOT NULL,
        [ValorIncentivos] decimal(18,2) NOT NULL,
        [TotalPagar] decimal(18,2) NOT NULL,
        [Estado] int NOT NULL DEFAULT 1,
        [Observacion] nvarchar(250) NULL,
        [RegistradoPorUsuarioId] int NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ComprasCafe] PRIMARY KEY ([CompraCafeId]),
        CONSTRAINT [CK_Compras_ComprasCafe_PesoCargaKgAplicado] CHECK ([PesoCargaKgAplicado] > 0),
        CONSTRAINT [CK_Compras_ComprasCafe_PesoInicialKg] CHECK ([PesoInicialKg] > 0),
        CONSTRAINT [CK_Compras_ComprasCafe_PrecioCargaAplicado] CHECK ([PrecioCargaAplicado] > 0),
        CONSTRAINT [CK_Compras_ComprasCafe_TotalPagar] CHECK ([TotalPagar] >= 0),
        CONSTRAINT [CK_Compras_ComprasCafe_TotalPagarFormula] CHECK ([TotalPagar] = [ValorBase] + [ValorIncentivos]),
        CONSTRAINT [CK_Compras_ComprasCafe_ValorBase] CHECK ([ValorBase] >= 0),
        CONSTRAINT [CK_Compras_ComprasCafe_ValorIncentivos] CHECK ([ValorIncentivos] >= 0),
        CONSTRAINT [FK_ComprasCafe_Caficultores_CaficultorId] FOREIGN KEY ([CaficultorId]) REFERENCES [Compras].[Caficultores] ([CaficultorId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ComprasCafe_PreciosCompraCafe_PrecioCompraCafeId] FOREIGN KEY ([PrecioCompraCafeId]) REFERENCES [Compras].[PreciosCompraCafe] ([PrecioCompraCafeId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ComprasCafe_TiposCompraCafe_TipoCompraCafeId] FOREIGN KEY ([TipoCompraCafeId]) REFERENCES [Compras].[TiposCompraCafe] ([TipoCompraCafeId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ComprasCafe_Usuarios_RegistradoPorUsuarioId] FOREIGN KEY ([RegistradoPorUsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE TABLE [Compras].[ComprasCafeIncentivos] (
        [CompraCafeIncentivoId] int NOT NULL IDENTITY,
        [CompraCafeId] int NOT NULL,
        [IncentivoCompraCafeId] int NOT NULL,
        [CodigoAplicado] nvarchar(20) NOT NULL,
        [NombreAplicado] nvarchar(80) NOT NULL,
        [ModalidadAplicada] int NOT NULL,
        [ValorAplicado] decimal(18,4) NOT NULL,
        [MontoCalculado] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_ComprasCafeIncentivos] PRIMARY KEY ([CompraCafeIncentivoId]),
        CONSTRAINT [CK_Compras_ComprasCafeIncentivos_MontoCalculado] CHECK ([MontoCalculado] >= 0),
        CONSTRAINT [CK_Compras_ComprasCafeIncentivos_ValorAplicado] CHECK ([ValorAplicado] > 0),
        CONSTRAINT [FK_ComprasCafeIncentivos_ComprasCafe_CompraCafeId] FOREIGN KEY ([CompraCafeId]) REFERENCES [Compras].[ComprasCafe] ([CompraCafeId]) ON DELETE CASCADE,
        CONSTRAINT [FK_ComprasCafeIncentivos_IncentivosCompraCafe_IncentivoCompraCafeId] FOREIGN KEY ([IncentivoCompraCafeId]) REFERENCES [Compras].[IncentivosCompraCafe] ([IncentivoCompraCafeId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE TABLE [Compras].[EventosCompraCafe] (
        [CompraCafeEventoId] int NOT NULL IDENTITY,
        [CompraCafeId] int NOT NULL,
        [TipoEvento] int NOT NULL,
        [FechaEvento] datetime2(7) NOT NULL,
        [Descripcion] nvarchar(250) NULL,
        [UsuarioId] int NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        CONSTRAINT [PK_EventosCompraCafe] PRIMARY KEY ([CompraCafeEventoId]),
        CONSTRAINT [FK_EventosCompraCafe_ComprasCafe_CompraCafeId] FOREIGN KEY ([CompraCafeId]) REFERENCES [Compras].[ComprasCafe] ([CompraCafeId]) ON DELETE CASCADE,
        CONSTRAINT [FK_EventosCompraCafe_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE TABLE [Compras].[SecadosCompraCafe] (
        [SecadoCompraCafeId] int NOT NULL IDENTITY,
        [CompraCafeId] int NOT NULL,
        [FechaRecoleccion] date NOT NULL,
        [PesoFinalKg] decimal(18,3) NOT NULL,
        [FechaPesajeFinal] date NULL,
        [ReduccionKg] decimal(18,3) NOT NULL,
        [ReduccionPorcentaje] decimal(9,4) NOT NULL,
        [Observacion] nvarchar(250) NULL,
        [RegistradoPorUsuarioId] int NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_SecadosCompraCafe] PRIMARY KEY ([SecadoCompraCafeId]),
        CONSTRAINT [CK_Compras_SecadosCompraCafe_PesoFinalKg] CHECK ([PesoFinalKg] > 0),
        CONSTRAINT [CK_Compras_SecadosCompraCafe_ReduccionKg] CHECK ([ReduccionKg] >= 0),
        CONSTRAINT [CK_Compras_SecadosCompraCafe_ReduccionPorcentaje] CHECK ([ReduccionPorcentaje] >= 0 AND [ReduccionPorcentaje] <= 100),
        CONSTRAINT [FK_SecadosCompraCafe_ComprasCafe_CompraCafeId] FOREIGN KEY ([CompraCafeId]) REFERENCES [Compras].[ComprasCafe] ([CompraCafeId]) ON DELETE CASCADE,
        CONSTRAINT [FK_SecadosCompraCafe_Usuarios_RegistradoPorUsuarioId] FOREIGN KEY ([RegistradoPorUsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE INDEX [IX_Compras_Caficultores_Nombre] ON [Compras].[Caficultores] ([Nombre]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Compras_Caficultores_NumeroIdentificacion] ON [Compras].[Caficultores] ([NumeroIdentificacion]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE INDEX [IX_Compras_ComprasCafe_CaficultorId] ON [Compras].[ComprasCafe] ([CaficultorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE INDEX [IX_Compras_ComprasCafe_Estado] ON [Compras].[ComprasCafe] ([Estado]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE INDEX [IX_Compras_ComprasCafe_FechaCompra] ON [Compras].[ComprasCafe] ([FechaCompra]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE INDEX [IX_Compras_ComprasCafe_TipoCompraCafeId] ON [Compras].[ComprasCafe] ([TipoCompraCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE INDEX [IX_ComprasCafe_PrecioCompraCafeId] ON [Compras].[ComprasCafe] ([PrecioCompraCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE INDEX [IX_ComprasCafe_RegistradoPorUsuarioId] ON [Compras].[ComprasCafe] ([RegistradoPorUsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Compras_ComprasCafe_NumeroCompra] ON [Compras].[ComprasCafe] ([NumeroCompra]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE INDEX [IX_ComprasCafeIncentivos_IncentivoCompraCafeId] ON [Compras].[ComprasCafeIncentivos] ([IncentivoCompraCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Compras_ComprasCafeIncentivos_CompraIncentivo] ON [Compras].[ComprasCafeIncentivos] ([CompraCafeId], [IncentivoCompraCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE INDEX [IX_Compras_EventosCompraCafe_CompraFecha] ON [Compras].[EventosCompraCafe] ([CompraCafeId], [FechaEvento]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE INDEX [IX_EventosCompraCafe_UsuarioId] ON [Compras].[EventosCompraCafe] ([UsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Compras_IncentivosCompraCafe_Codigo] ON [Compras].[IncentivosCompraCafe] ([Codigo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Compras_IncentivosCompraCafe_Nombre] ON [Compras].[IncentivosCompraCafe] ([Nombre]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Compras_PreciosCompraCafe_FechaVigencia] ON [Compras].[PreciosCompraCafe] ([FechaVigencia]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE INDEX [IX_SecadosCompraCafe_RegistradoPorUsuarioId] ON [Compras].[SecadosCompraCafe] ([RegistradoPorUsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Compras_SecadosCompraCafe_CompraCafeId] ON [Compras].[SecadosCompraCafe] ([CompraCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Compras_TiposCompraCafe_Codigo] ON [Compras].[TiposCompraCafe] ([Codigo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Compras_TiposCompraCafe_Nombre] ON [Compras].[TiposCompraCafe] ([Nombre]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130132557_AddComprasCafe'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130132557_AddComprasCafe', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130170844_AgregarParametrosLiquidacionTipoCompra'
)
BEGIN
    ALTER TABLE [Compras].[TiposCompraCafe] ADD [PorcentajePrecioCarga] decimal(9,4) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130170844_AgregarParametrosLiquidacionTipoCompra'
)
BEGIN
    ALTER TABLE [Compras].[TiposCompraCafe] ADD [ValorAdicionalPorKg] decimal(18,4) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130170844_AgregarParametrosLiquidacionTipoCompra'
)
BEGIN
    ALTER TABLE [Compras].[ComprasCafe] ADD [PorcentajePrecioCargaAplicado] decimal(9,4) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130170844_AgregarParametrosLiquidacionTipoCompra'
)
BEGIN
    ALTER TABLE [Compras].[ComprasCafe] ADD [ValorAdicionalPorKgAplicado] decimal(18,4) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130170844_AgregarParametrosLiquidacionTipoCompra'
)
BEGIN
    EXEC(N'UPDATE [Compras].[TiposCompraCafe] SET [PorcentajePrecioCarga] = 100, [ValorAdicionalPorKg] = 0;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130170844_AgregarParametrosLiquidacionTipoCompra'
)
BEGIN
    EXEC(N'UPDATE [Compras].[TiposCompraCafe] SET [PorcentajePrecioCarga] = 50, [ValorAdicionalPorKg] = 0 WHERE [Codigo] = N''LAVADO'';');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130170844_AgregarParametrosLiquidacionTipoCompra'
)
BEGIN
    EXEC(N'UPDATE [Compras].[TiposCompraCafe] SET [PorcentajePrecioCarga] = 50, [ValorAdicionalPorKg] = 500 WHERE [Codigo] = N''OREADO'';');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130170844_AgregarParametrosLiquidacionTipoCompra'
)
BEGIN
    EXEC(N'UPDATE [Compras].[ComprasCafe] SET [PorcentajePrecioCargaAplicado] = 100, [ValorAdicionalPorKgAplicado] = 0;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130170844_AgregarParametrosLiquidacionTipoCompra'
)
BEGIN
    EXEC(N'ALTER TABLE [Compras].[TiposCompraCafe] ALTER COLUMN [PorcentajePrecioCarga] decimal(9,4) NOT NULL;');
    EXEC(N'ALTER TABLE [Compras].[TiposCompraCafe] ALTER COLUMN [ValorAdicionalPorKg] decimal(18,4) NOT NULL;');
    EXEC(N'ALTER TABLE [Compras].[ComprasCafe] ALTER COLUMN [PorcentajePrecioCargaAplicado] decimal(9,4) NOT NULL;');
    EXEC(N'ALTER TABLE [Compras].[ComprasCafe] ALTER COLUMN [ValorAdicionalPorKgAplicado] decimal(18,4) NOT NULL;');

    EXEC(N'ALTER TABLE [Compras].[TiposCompraCafe] ADD CONSTRAINT [CK_Compras_TiposCompraCafe_PorcentajePrecioCarga] CHECK ([PorcentajePrecioCarga] > 0 AND [PorcentajePrecioCarga] <= 100);');
    EXEC(N'ALTER TABLE [Compras].[TiposCompraCafe] ADD CONSTRAINT [CK_Compras_TiposCompraCafe_ValorAdicionalPorKg] CHECK ([ValorAdicionalPorKg] >= 0);');
    EXEC(N'ALTER TABLE [Compras].[ComprasCafe] ADD CONSTRAINT [CK_Compras_ComprasCafe_PorcentajePrecioCargaAplicado] CHECK ([PorcentajePrecioCargaAplicado] > 0 AND [PorcentajePrecioCargaAplicado] <= 100);');
    EXEC(N'ALTER TABLE [Compras].[ComprasCafe] ADD CONSTRAINT [CK_Compras_ComprasCafe_ValorAdicionalPorKgAplicado] CHECK ([ValorAdicionalPorKgAplicado] >= 0);');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130170844_AgregarParametrosLiquidacionTipoCompra'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130170844_AgregarParametrosLiquidacionTipoCompra', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130171630_RetirarCatalogoPreciosCompra'
)
BEGIN
    ALTER TABLE [Compras].[ComprasCafe] DROP CONSTRAINT [FK_ComprasCafe_PreciosCompraCafe_PrecioCompraCafeId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130171630_RetirarCatalogoPreciosCompra'
)
BEGIN
    DROP INDEX [IX_ComprasCafe_PrecioCompraCafeId] ON [Compras].[ComprasCafe];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130171630_RetirarCatalogoPreciosCompra'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Compras].[ComprasCafe]') AND [c].[name] = N'PrecioCompraCafeId');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Compras].[ComprasCafe] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Compras].[ComprasCafe] DROP COLUMN [PrecioCompraCafeId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130171630_RetirarCatalogoPreciosCompra'
)
BEGIN
    DROP TABLE [Compras].[PreciosCompraCafe];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130171630_RetirarCatalogoPreciosCompra'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130171630_RetirarCatalogoPreciosCompra', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201032002_UnificarCatalogoProcesosYVariedades'
)
BEGIN
    ALTER TABLE [Compras].[ComprasCafe] ADD [VariedadCafeId] int NULL;
    ALTER TABLE [Compras].[ComprasCafe] ADD [VariedadCodigoAplicado] nvarchar(20) NULL;
    ALTER TABLE [Compras].[ComprasCafe] ADD [VariedadNombreAplicado] nvarchar(80) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201032002_UnificarCatalogoProcesosYVariedades'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201032002_UnificarCatalogoProcesosYVariedades'
)
BEGIN
    ALTER TABLE [Inventario].[LotesCafeTerminado] ADD [TipoCompraCafeId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201032002_UnificarCatalogoProcesosYVariedades'
)
BEGIN
    EXEC(N'UPDATE l
    SET l.[TipoCompraCafeId] = m.[TipoCompraCafeId]
    FROM [Inventario].[LotesCafeTerminado] l
    INNER JOIN #MapTipoProceso m
        ON m.[TipoProcesoCafeId] = l.[TipoProcesoCafeId];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201032002_UnificarCatalogoProcesosYVariedades'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201032002_UnificarCatalogoProcesosYVariedades'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201032002_UnificarCatalogoProcesosYVariedades'
)
BEGIN
    IF OBJECT_ID(N'[Inventario].[TiposProcesoCafe]', N'U') IS NOT NULL
    BEGIN
        ALTER SCHEMA [Compras] TRANSFER [Inventario].[TiposProcesoCafe];
        EXEC sp_rename N'[Compras].[TiposProcesoCafe]', N'TiposProcesoCafeLegacy';
    END
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201032002_UnificarCatalogoProcesosYVariedades'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201032002_UnificarCatalogoProcesosYVariedades'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201032002_UnificarCatalogoProcesosYVariedades'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201032002_UnificarCatalogoProcesosYVariedades', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas'
)
BEGIN
    DROP INDEX [UQ_Compras_SecadosCompraCafe_CompraCafeId] ON [Compras].[SecadosCompraCafe];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas'
)
BEGIN
    ALTER TABLE [Compras].[SecadosCompraCafe]
        ADD [PesoEntradaKg] decimal(18,3) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas'
)
BEGIN
    EXEC(N'UPDATE s
    SET s.[PesoEntradaKg] = c.[PesoInicialKg]
    FROM [Compras].[SecadosCompraCafe] s
    INNER JOIN [Compras].[ComprasCafe] c
        ON c.[CompraCafeId] = s.[CompraCafeId]
    WHERE s.[PesoEntradaKg] IS NULL;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas'
)
BEGIN
    EXEC(N'IF EXISTS (
        SELECT 1
        FROM [Compras].[SecadosCompraCafe]
        WHERE [PesoEntradaKg] IS NULL)
        THROW 51000, ''Hay secados sin compra o sin peso inicial; revise la integridad antes de migrar.'', 1;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas'
)
BEGIN
    EXEC(N'ALTER TABLE [Compras].[SecadosCompraCafe]
        ALTER COLUMN [PesoEntradaKg] decimal(18,3) NOT NULL;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas'
)
BEGIN
    EXEC(N'ALTER TABLE [Compras].[SecadosCompraCafe] ADD CONSTRAINT [CK_Compras_SecadosCompraCafe_PesoEntradaKg] CHECK ([PesoEntradaKg] > 0)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas'
)
BEGIN
    EXEC(N'ALTER TABLE [Compras].[SecadosCompraCafe] ADD CONSTRAINT [CK_Compras_SecadosCompraCafe_PesoFinalNoMayorEntrada] CHECK ([PesoFinalKg] <= [PesoEntradaKg])');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas'
)
BEGIN
    CREATE INDEX [IX_Compras_SecadosCompraCafe_CompraCafeId] ON [Compras].[SecadosCompraCafe] ([CompraCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas'
)
BEGIN
    CREATE TABLE [Compras].[InventarioCompraCafe] (
        [InventarioCompraCafeId] int NOT NULL IDENTITY,
        [CompraCafeId] int NOT NULL,
        [PesoDisponibleKg] decimal(18,3) NOT NULL,
        [PesoConsumidoKg] decimal(18,3) NOT NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_InventarioCompraCafe] PRIMARY KEY ([InventarioCompraCafeId]),
        CONSTRAINT [CK_Compras_InventarioCompraCafe_PesoConsumidoKg] CHECK ([PesoConsumidoKg] >= 0),
        CONSTRAINT [CK_Compras_InventarioCompraCafe_PesoDisponibleKg] CHECK ([PesoDisponibleKg] >= 0),
        CONSTRAINT [FK_InventarioCompraCafe_ComprasCafe_CompraCafeId] FOREIGN KEY ([CompraCafeId]) REFERENCES [Compras].[ComprasCafe] ([CompraCafeId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Compras_InventarioCompraCafe_CompraCafeId] ON [Compras].[InventarioCompraCafe] ([CompraCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas'
)
BEGIN
    CREATE TABLE [Compras].[MovimientosInventarioCompraCafe] (
        [MovimientoInventarioCompraCafeId] int NOT NULL IDENTITY,
        [CompraCafeId] int NOT NULL,
        [TipoMovimiento] int NOT NULL,
        [PesoKg] decimal(18,3) NOT NULL,
        [FechaMovimiento] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [SecadoCompraCafeId] int NULL,
        [LoteCafeId] int NULL,
        [Referencia] nvarchar(100) NULL,
        [Observacion] nvarchar(250) NULL,
        [UsuarioId] int NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        CONSTRAINT [PK_MovimientosInventarioCompraCafe] PRIMARY KEY ([MovimientoInventarioCompraCafeId]),
        CONSTRAINT [CK_Compras_MovimientosInventarioCompraCafe_ConsumoLote] CHECK ([TipoMovimiento] NOT IN (3, 4) OR [LoteCafeId] IS NOT NULL),
        CONSTRAINT [CK_Compras_MovimientosInventarioCompraCafe_EntradaSecado] CHECK ([TipoMovimiento] <> 2 OR [SecadoCompraCafeId] IS NOT NULL),
        CONSTRAINT [CK_Compras_MovimientosInventarioCompraCafe_PesoKg] CHECK ([PesoKg] > 0),
        CONSTRAINT [FK_MovimientosInventarioCompraCafe_ComprasCafe_CompraCafeId] FOREIGN KEY ([CompraCafeId]) REFERENCES [Compras].[ComprasCafe] ([CompraCafeId]) ON DELETE CASCADE,
        CONSTRAINT [FK_MovimientosInventarioCompraCafe_LotesCafeTerminado_LoteCafeId] FOREIGN KEY ([LoteCafeId]) REFERENCES [Inventario].[LotesCafeTerminado] ([LoteCafeId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MovimientosInventarioCompraCafe_SecadosCompraCafe_SecadoCompraCafeId] FOREIGN KEY ([SecadoCompraCafeId]) REFERENCES [Compras].[SecadosCompraCafe] ([SecadoCompraCafeId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MovimientosInventarioCompraCafe_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas'
)
BEGIN
    CREATE INDEX [IX_Compras_MovimientosInventarioCompraCafe_CompraFecha] ON [Compras].[MovimientosInventarioCompraCafe] ([CompraCafeId], [FechaMovimiento]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas'
)
BEGIN
    CREATE INDEX [IX_MovimientosInventarioCompraCafe_UsuarioId] ON [Compras].[MovimientosInventarioCompraCafe] ([UsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UQ_Compras_MovimientosInventarioCompraCafe_ConsumoLote] ON [Compras].[MovimientosInventarioCompraCafe] ([LoteCafeId], [CompraCafeId]) WHERE [TipoMovimiento] = 3');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UQ_Compras_MovimientosInventarioCompraCafe_Secado] ON [Compras].[MovimientosInventarioCompraCafe] ([SecadoCompraCafeId]) WHERE [TipoMovimiento] = 2');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201044809_AgregarTrazabilidadConsumoLote'
)
BEGIN
    ALTER TABLE [Inventario].[LotesCafeTerminado] ADD [EsMezcla] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201044809_AgregarTrazabilidadConsumoLote'
)
BEGIN
    ALTER TABLE [Inventario].[LotesCafeTerminado] ADD [PesoMateriaPrimaKg] decimal(18,3) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201044809_AgregarTrazabilidadConsumoLote'
)
BEGIN
    ALTER TABLE [Inventario].[LotesCafeTerminado] ADD [PesoProducidoKg] decimal(18,3) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201044809_AgregarTrazabilidadConsumoLote'
)
BEGIN
    EXEC(N'
    UPDATE lote
    SET lote.[PesoProducidoKg] = ingresos.[PesoProducidoKg]
    FROM [Inventario].[LotesCafeTerminado] AS lote
    INNER JOIN (
        SELECT existencia.[LoteCafeId],
               SUM(movimiento.[PesoNetoKg]) AS [PesoProducidoKg]
        FROM [Inventario].[MovimientosLoteCafe] AS movimiento
        INNER JOIN [Inventario].[LotesCafeExistencias] AS existencia
            ON existencia.[LoteCafeExistenciaId] =
               movimiento.[LoteCafeExistenciaId]
        WHERE movimiento.[TipoMovimiento] = 1
        GROUP BY existencia.[LoteCafeId]
    ) AS ingresos ON ingresos.[LoteCafeId] = lote.[LoteCafeId];
    ');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201044809_AgregarTrazabilidadConsumoLote'
)
BEGIN
    EXEC(N'ALTER TABLE [Inventario].[LotesCafeTerminado] ADD CONSTRAINT [CK_Inventario_LotesCafeTerminado_Pesos] CHECK (([PesoMateriaPrimaKg] IS NULL OR [PesoMateriaPrimaKg] >= 0) AND ([PesoProducidoKg] IS NULL OR [PesoProducidoKg] >= 0))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201044809_AgregarTrazabilidadConsumoLote'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201044809_AgregarTrazabilidadConsumoLote', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201052751_AgregarOrigenMovimientoYRegularizacion'
)
BEGIN
    ALTER TABLE [Inventario].[MovimientosLoteCafe] ADD [OrigenMovimiento] int NOT NULL DEFAULT 6;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201052751_AgregarOrigenMovimientoYRegularizacion'
)
BEGIN
    ALTER TABLE [Inventario].[LotesCafeTerminado] ADD [RegularizadoPorUsuarioId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201052751_AgregarOrigenMovimientoYRegularizacion'
)
BEGIN
    ALTER TABLE [Inventario].[LotesCafeTerminado] ADD [TrazabilidadRegularizadaEn] datetime2(7) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201052751_AgregarOrigenMovimientoYRegularizacion'
)
BEGIN
    EXEC(N'
    UPDATE movimiento
    SET movimiento.[OrigenMovimiento] = 1
    FROM [Inventario].[MovimientosLoteCafe] AS movimiento
    WHERE movimiento.[TipoMovimiento] = 1
      AND movimiento.[Referencia] IS NULL;

    UPDATE movimiento
    SET movimiento.[OrigenMovimiento] = 2
    FROM [Inventario].[MovimientosLoteCafe] AS movimiento
    WHERE movimiento.[Referencia] LIKE N''VENTA-%'';

    UPDATE movimiento
    SET movimiento.[OrigenMovimiento] = 3
    FROM [Inventario].[MovimientosLoteCafe] AS movimiento
    WHERE movimiento.[Referencia] LIKE N''CANCELACION-%'';

    UPDATE movimiento
    SET movimiento.[OrigenMovimiento] = 4
    FROM [Inventario].[MovimientosLoteCafe] AS movimiento
    WHERE movimiento.[Referencia] LIKE N''ANULACION-%'';

    UPDATE movimiento
    SET movimiento.[OrigenMovimiento] = 5
    FROM [Inventario].[MovimientosLoteCafe] AS movimiento
    WHERE movimiento.[TipoMovimiento] IN (3, 4)
      AND movimiento.[OrigenMovimiento] = 6;

    UPDATE lote
    SET lote.[PesoProducidoKg] = ingresos.[PesoProducidoKg]
    FROM [Inventario].[LotesCafeTerminado] AS lote
    INNER JOIN (
        SELECT existencia.[LoteCafeId],
               SUM(movimiento.[PesoNetoKg]) AS [PesoProducidoKg]
        FROM [Inventario].[MovimientosLoteCafe] AS movimiento
        INNER JOIN [Inventario].[LotesCafeExistencias] AS existencia
            ON existencia.[LoteCafeExistenciaId] =
               movimiento.[LoteCafeExistenciaId]
        WHERE movimiento.[TipoMovimiento] = 1
          AND movimiento.[OrigenMovimiento] = 1
        GROUP BY existencia.[LoteCafeId]
    ) AS ingresos ON ingresos.[LoteCafeId] = lote.[LoteCafeId]
    WHERE lote.[PesoProducidoKg] IS NULL;
    ');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201052751_AgregarOrigenMovimientoYRegularizacion'
)
BEGIN
    CREATE INDEX [IX_Inventario_MovimientosLoteCafe_ExistenciaOrigen] ON [Inventario].[MovimientosLoteCafe] ([LoteCafeExistenciaId], [OrigenMovimiento]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201052751_AgregarOrigenMovimientoYRegularizacion'
)
BEGIN
    CREATE INDEX [IX_LotesCafeTerminado_RegularizadoPorUsuarioId] ON [Inventario].[LotesCafeTerminado] ([RegularizadoPorUsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201052751_AgregarOrigenMovimientoYRegularizacion'
)
BEGIN
    ALTER TABLE [Inventario].[LotesCafeTerminado] ADD CONSTRAINT [FK_LotesCafeTerminado_Usuarios_RegularizadoPorUsuarioId] FOREIGN KEY ([RegularizadoPorUsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201052751_AgregarOrigenMovimientoYRegularizacion'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201052751_AgregarOrigenMovimientoYRegularizacion', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135251_EliminarTiposProcesoCafeLegacy'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201135251_EliminarTiposProcesoCafeLegacy'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201135251_EliminarTiposProcesoCafeLegacy', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201162157_RetirarValorAdicionalPorKgCompra'
)
BEGIN
    ALTER TABLE [Compras].[TiposCompraCafe] DROP CONSTRAINT [CK_Compras_TiposCompraCafe_ValorAdicionalPorKg];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201162157_RetirarValorAdicionalPorKgCompra'
)
BEGIN
    ALTER TABLE [Compras].[ComprasCafe] DROP CONSTRAINT [CK_Compras_ComprasCafe_ValorAdicionalPorKgAplicado];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201162157_RetirarValorAdicionalPorKgCompra'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Compras].[TiposCompraCafe]') AND [c].[name] = N'ValorAdicionalPorKg');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [Compras].[TiposCompraCafe] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [Compras].[TiposCompraCafe] DROP COLUMN [ValorAdicionalPorKg];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201162157_RetirarValorAdicionalPorKgCompra'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Compras].[ComprasCafe]') AND [c].[name] = N'ValorAdicionalPorKgAplicado');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [Compras].[ComprasCafe] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [Compras].[ComprasCafe] DROP COLUMN [ValorAdicionalPorKgAplicado];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201162157_RetirarValorAdicionalPorKgCompra'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201162157_RetirarValorAdicionalPorKgCompra', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201163358_IncentivoUnicoManualCompra'
)
BEGIN
    DELETE FROM [Compras].[ComprasCafeIncentivos];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201163358_IncentivoUnicoManualCompra'
)
BEGIN
    ALTER TABLE [Compras].[ComprasCafeIncentivos] DROP CONSTRAINT [FK_ComprasCafeIncentivos_IncentivosCompraCafe_IncentivoCompraCafeId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201163358_IncentivoUnicoManualCompra'
)
BEGIN
    DROP INDEX [IX_ComprasCafeIncentivos_IncentivoCompraCafeId] ON [Compras].[ComprasCafeIncentivos];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201163358_IncentivoUnicoManualCompra'
)
BEGIN
    DROP INDEX [UQ_Compras_ComprasCafeIncentivos_CompraIncentivo] ON [Compras].[ComprasCafeIncentivos];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201163358_IncentivoUnicoManualCompra'
)
BEGIN
    DECLARE @var3 nvarchar(max);
    SELECT @var3 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Compras].[ComprasCafeIncentivos]') AND [c].[name] = N'CodigoAplicado');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [Compras].[ComprasCafeIncentivos] DROP CONSTRAINT ' + @var3 + ';');
    ALTER TABLE [Compras].[ComprasCafeIncentivos] DROP COLUMN [CodigoAplicado];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201163358_IncentivoUnicoManualCompra'
)
BEGIN
    DECLARE @var4 nvarchar(max);
    SELECT @var4 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Compras].[ComprasCafeIncentivos]') AND [c].[name] = N'IncentivoCompraCafeId');
    IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [Compras].[ComprasCafeIncentivos] DROP CONSTRAINT ' + @var4 + ';');
    ALTER TABLE [Compras].[ComprasCafeIncentivos] DROP COLUMN [IncentivoCompraCafeId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201163358_IncentivoUnicoManualCompra'
)
BEGIN
    DECLARE @var5 nvarchar(max);
    SELECT @var5 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Compras].[ComprasCafeIncentivos]') AND [c].[name] = N'NombreAplicado');
    IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [Compras].[ComprasCafeIncentivos] DROP CONSTRAINT ' + @var5 + ';');
    ALTER TABLE [Compras].[ComprasCafeIncentivos] DROP COLUMN [NombreAplicado];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201163358_IncentivoUnicoManualCompra'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Compras_ComprasCafeIncentivos_CompraCafeId] ON [Compras].[ComprasCafeIncentivos] ([CompraCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201163358_IncentivoUnicoManualCompra'
)
BEGIN
    DROP TABLE [Compras].[IncentivosCompraCafe];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201163358_IncentivoUnicoManualCompra'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201163358_IncentivoUnicoManualCompra', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201195626_SecadoUnicoEditable'
)
BEGIN
    DROP INDEX [IX_Compras_SecadosCompraCafe_CompraCafeId] ON [Compras].[SecadosCompraCafe];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201195626_SecadoUnicoEditable'
)
BEGIN
    ALTER TABLE [Compras].[SecadosCompraCafe] DROP CONSTRAINT [CK_Compras_SecadosCompraCafe_PesoEntradaKg];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201195626_SecadoUnicoEditable'
)
BEGIN
    ALTER TABLE [Compras].[SecadosCompraCafe] DROP CONSTRAINT [CK_Compras_SecadosCompraCafe_PesoFinalNoMayorEntrada];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201195626_SecadoUnicoEditable'
)
BEGIN
    DECLARE @var6 nvarchar(max);
    SELECT @var6 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Compras].[SecadosCompraCafe]') AND [c].[name] = N'PesoEntradaKg');
    IF @var6 IS NOT NULL EXEC(N'ALTER TABLE [Compras].[SecadosCompraCafe] DROP CONSTRAINT ' + @var6 + ';');
    ALTER TABLE [Compras].[SecadosCompraCafe] DROP COLUMN [PesoEntradaKg];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201195626_SecadoUnicoEditable'
)
BEGIN
    ALTER TABLE [Compras].[SecadosCompraCafe] ADD [Completo] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201195626_SecadoUnicoEditable'
)
BEGIN
    CREATE TABLE #SecadoConsolidado
    (
        CompraCafeId int NOT NULL PRIMARY KEY,
        KeepId int NOT NULL,
        TotalFinal decimal(18,3) NOT NULL,
        PesoInicial decimal(18,3) NOT NULL,
        Estado int NOT NULL
    );

    -- Se ejecuta dinámicamente porque una migración posterior retira
    -- Compras.ComprasCafe.Estado; así el lote compila aunque la columna
    -- ya no exista en una base de datos actualizada.
    EXEC(N'
    INSERT INTO #SecadoConsolidado
        (CompraCafeId, KeepId, TotalFinal, PesoInicial, Estado)
    SELECT
        s.[CompraCafeId],
        MIN(s.[SecadoCompraCafeId]),
        SUM(s.[PesoFinalKg]),
        c.[PesoInicialKg],
        c.[Estado]
    FROM [Compras].[SecadosCompraCafe] s
    INNER JOIN [Compras].[ComprasCafe] c
        ON c.[CompraCafeId] = s.[CompraCafeId]
    GROUP BY s.[CompraCafeId], c.[PesoInicialKg], c.[Estado];');

    UPDATE s
    SET
        s.[PesoFinalKg] = k.[TotalFinal],
        s.[ReduccionKg] = CASE
            WHEN k.[PesoInicial] > k.[TotalFinal]
                THEN k.[PesoInicial] - k.[TotalFinal]
            ELSE CAST(0 AS decimal(18,3))
        END,
        s.[ReduccionPorcentaje] = CASE
            WHEN k.[PesoInicial] > 0
                 AND k.[PesoInicial] > k.[TotalFinal]
                THEN CAST(
                    (k.[PesoInicial] - k.[TotalFinal]) * 100.0 /
                    k.[PesoInicial] AS decimal(9,4))
            ELSE CAST(0 AS decimal(9,4))
        END,
        s.[Completo] = CASE
            WHEN k.[Estado] = 2 THEN CAST(1 AS bit)
            ELSE CAST(0 AS bit)
        END
    FROM [Compras].[SecadosCompraCafe] s
    INNER JOIN #SecadoConsolidado k
        ON k.[KeepId] = s.[SecadoCompraCafeId];

    -- Los movimientos de las filas que se eliminan también se
    -- retiran para poder borrar los secados sobrantes.
    DELETE m
    FROM [Compras].[MovimientosInventarioCompraCafe] m
    INNER JOIN [Compras].[SecadosCompraCafe] s
        ON s.[SecadoCompraCafeId] = m.[SecadoCompraCafeId]
    INNER JOIN #SecadoConsolidado k
        ON k.[CompraCafeId] = s.[CompraCafeId]
    WHERE s.[SecadoCompraCafeId] <> k.[KeepId];

    -- El movimiento que quedó vinculado a la fila conservada toma
    -- el peso total consolidado.
    UPDATE m
    SET m.[PesoKg] = k.[TotalFinal]
    FROM [Compras].[MovimientosInventarioCompraCafe] m
    INNER JOIN #SecadoConsolidado k
        ON k.[KeepId] = m.[SecadoCompraCafeId]
    WHERE m.[TipoMovimiento] = 2;

    -- Si la fila conservada no tenía movimiento, se crea uno con el
    -- total para que el ledger refleje el secado consolidado.
    INSERT INTO [Compras].[MovimientosInventarioCompraCafe]
        ([CompraCafeId], [TipoMovimiento], [PesoKg], [FechaMovimiento],
         [SecadoCompraCafeId], [LoteCafeId], [Referencia], [Observacion],
         [UsuarioId], [CreadoEn])
    SELECT
        k.[CompraCafeId],
        2,
        k.[TotalFinal],
        COALESCE(
            CAST(s.[FechaPesajeFinal] AS datetime2(7)),
            CAST(s.[FechaRecoleccion] AS datetime2(7)),
            CAST(SYSUTCDATETIME() AS datetime2(7))),
        k.[KeepId],
        NULL,
        CONCAT(N'SECADO-', c.[NumeroCompra]),
        s.[Observacion],
        s.[RegistradoPorUsuarioId],
        COALESCE(s.[CreadoEn], SYSUTCDATETIME())
    FROM #SecadoConsolidado k
    INNER JOIN [Compras].[SecadosCompraCafe] s
        ON s.[SecadoCompraCafeId] = k.[KeepId]
    INNER JOIN [Compras].[ComprasCafe] c
        ON c.[CompraCafeId] = k.[CompraCafeId]
    WHERE c.[RequiereSecadoAplicado] = 1
      AND NOT EXISTS (
          SELECT 1
          FROM [Compras].[MovimientosInventarioCompraCafe] m
          WHERE m.[SecadoCompraCafeId] = k.[KeepId]
            AND m.[TipoMovimiento] = 2);

    DELETE s
    FROM [Compras].[SecadosCompraCafe] s
    INNER JOIN #SecadoConsolidado k
        ON k.[CompraCafeId] = s.[CompraCafeId]
    WHERE s.[SecadoCompraCafeId] <> k.[KeepId];

    DROP TABLE #SecadoConsolidado;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201195626_SecadoUnicoEditable'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Compras_SecadosCompraCafe_CompraCafeId] ON [Compras].[SecadosCompraCafe] ([CompraCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201195626_SecadoUnicoEditable'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201195626_SecadoUnicoEditable', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202025624_AddCostosCatalogos'
)
BEGIN
    IF SCHEMA_ID(N'Costos') IS NULL EXEC(N'CREATE SCHEMA [Costos];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202025624_AddCostosCatalogos'
)
BEGIN
    CREATE TABLE [Costos].[ConceptosCosto] (
        [ConceptoCostoId] int NOT NULL IDENTITY,
        [Codigo] nvarchar(50) NOT NULL,
        [Nombre] nvarchar(150) NOT NULL,
        [Descripcion] nvarchar(500) NULL,
        [Etapa] int NOT NULL,
        [Categoria] int NOT NULL,
        [BaseCalculo] int NOT NULL,
        [MetodoDistribucion] int NOT NULL,
        [RequierePresentacion] bit NOT NULL DEFAULT CAST(0 AS bit),
        [GeneraEstimadoAutomatico] bit NOT NULL DEFAULT CAST(0 AS bit),
        [EsSistema] bit NOT NULL DEFAULT CAST(0 AS bit),
        [Estado] int NOT NULL DEFAULT 1,
        [Orden] int NOT NULL DEFAULT 0,
        [CreadoPorUsuarioId] int NULL,
        [ActualizadoPorUsuarioId] int NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ConceptosCosto] PRIMARY KEY ([ConceptoCostoId]),
        CONSTRAINT [CK_Costos_ConceptosCosto_BaseCalculo] CHECK ([BaseCalculo] IN (1, 2, 3, 4, 5, 6, 7)),
        CONSTRAINT [CK_Costos_ConceptosCosto_Categoria] CHECK ([Categoria] IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 99)),
        CONSTRAINT [CK_Costos_ConceptosCosto_Estado] CHECK ([Estado] IN (1, 2, 3)),
        CONSTRAINT [CK_Costos_ConceptosCosto_Etapa] CHECK ([Etapa] IN (1, 2)),
        CONSTRAINT [CK_Costos_ConceptosCosto_MetodoDistribucion] CHECK ([MetodoDistribucion] IN (1, 2, 3, 4, 5, 6)),
        CONSTRAINT [CK_Costos_ConceptosCosto_Orden] CHECK ([Orden] >= 0),
        CONSTRAINT [FK_ConceptosCosto_Usuarios_ActualizadoPorUsuarioId] FOREIGN KEY ([ActualizadoPorUsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ConceptosCosto_Usuarios_CreadoPorUsuarioId] FOREIGN KEY ([CreadoPorUsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202025624_AddCostosCatalogos'
)
BEGIN
    CREATE TABLE [Costos].[ParametrosCosteo] (
        [ParametroCosteoId] int NOT NULL,
        [MargenObjetivoPorcentaje] decimal(9,4) NOT NULL DEFAULT 30.0,
        [DiasAlertaCostoPendiente] int NOT NULL DEFAULT 7,
        [UmbralVariacionPorcentaje] decimal(9,4) NOT NULL DEFAULT 10.0,
        [FechaInicioCosteo] date NOT NULL,
        [CreadoPorUsuarioId] int NULL,
        [ActualizadoPorUsuarioId] int NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ParametrosCosteo] PRIMARY KEY ([ParametroCosteoId]),
        CONSTRAINT [CK_Costos_ParametrosCosteo_DiasAlerta] CHECK ([DiasAlertaCostoPendiente] >= 1 AND [DiasAlertaCostoPendiente] <= 365),
        CONSTRAINT [CK_Costos_ParametrosCosteo_FilaUnica] CHECK ([ParametroCosteoId] = 1),
        CONSTRAINT [CK_Costos_ParametrosCosteo_MargenObjetivo] CHECK ([MargenObjetivoPorcentaje] >= 0 AND [MargenObjetivoPorcentaje] <= 100),
        CONSTRAINT [CK_Costos_ParametrosCosteo_UmbralVariacion] CHECK ([UmbralVariacionPorcentaje] >= 0 AND [UmbralVariacionPorcentaje] <= 100),
        CONSTRAINT [FK_ParametrosCosteo_Usuarios_ActualizadoPorUsuarioId] FOREIGN KEY ([ActualizadoPorUsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ParametrosCosteo_Usuarios_CreadoPorUsuarioId] FOREIGN KEY ([CreadoPorUsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202025624_AddCostosCatalogos'
)
BEGIN
    CREATE TABLE [Costos].[TarifasConcepto] (
        [TarifaConceptoId] int NOT NULL IDENTITY,
        [ConceptoCostoId] int NOT NULL,
        [PresentacionCafeId] int NULL,
        [Valor] decimal(18,4) NOT NULL,
        [PorcentajeDesperdicio] decimal(9,4) NOT NULL DEFAULT 0.0,
        [VigenteDesde] date NOT NULL,
        [VigenteHasta] date NULL,
        [Estado] int NOT NULL DEFAULT 1,
        [Observacion] nvarchar(250) NULL,
        [CreadoPorUsuarioId] int NULL,
        [ActualizadoPorUsuarioId] int NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_TarifasConcepto] PRIMARY KEY ([TarifaConceptoId]),
        CONSTRAINT [CK_Costos_TarifasConcepto_Estado] CHECK ([Estado] IN (1, 2, 3)),
        CONSTRAINT [CK_Costos_TarifasConcepto_PorcentajeDesperdicio] CHECK ([PorcentajeDesperdicio] >= 0 AND [PorcentajeDesperdicio] <= 100),
        CONSTRAINT [CK_Costos_TarifasConcepto_Valor] CHECK ([Valor] >= 0),
        CONSTRAINT [CK_Costos_TarifasConcepto_Vigencia] CHECK ([VigenteHasta] IS NULL OR [VigenteHasta] >= [VigenteDesde]),
        CONSTRAINT [FK_TarifasConcepto_ConceptosCosto_ConceptoCostoId] FOREIGN KEY ([ConceptoCostoId]) REFERENCES [Costos].[ConceptosCosto] ([ConceptoCostoId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TarifasConcepto_PresentacionesCafe_PresentacionCafeId] FOREIGN KEY ([PresentacionCafeId]) REFERENCES [Inventario].[PresentacionesCafe] ([PresentacionCafeId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TarifasConcepto_Usuarios_ActualizadoPorUsuarioId] FOREIGN KEY ([ActualizadoPorUsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TarifasConcepto_Usuarios_CreadoPorUsuarioId] FOREIGN KEY ([CreadoPorUsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202025624_AddCostosCatalogos'
)
BEGIN
    CREATE INDEX [IX_ConceptosCosto_ActualizadoPorUsuarioId] ON [Costos].[ConceptosCosto] ([ActualizadoPorUsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202025624_AddCostosCatalogos'
)
BEGIN
    CREATE INDEX [IX_ConceptosCosto_CreadoPorUsuarioId] ON [Costos].[ConceptosCosto] ([CreadoPorUsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202025624_AddCostosCatalogos'
)
BEGIN
    CREATE INDEX [IX_Costos_ConceptosCosto_EsSistema] ON [Costos].[ConceptosCosto] ([EsSistema]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202025624_AddCostosCatalogos'
)
BEGIN
    CREATE INDEX [IX_Costos_ConceptosCosto_Estado_Orden] ON [Costos].[ConceptosCosto] ([Estado], [Orden]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202025624_AddCostosCatalogos'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Costos_ConceptosCosto_Codigo] ON [Costos].[ConceptosCosto] ([Codigo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202025624_AddCostosCatalogos'
)
BEGIN
    CREATE INDEX [IX_ParametrosCosteo_ActualizadoPorUsuarioId] ON [Costos].[ParametrosCosteo] ([ActualizadoPorUsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202025624_AddCostosCatalogos'
)
BEGIN
    CREATE INDEX [IX_ParametrosCosteo_CreadoPorUsuarioId] ON [Costos].[ParametrosCosteo] ([CreadoPorUsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202025624_AddCostosCatalogos'
)
BEGIN
    CREATE INDEX [IX_Costos_TarifasConcepto_ConceptoPresentacion] ON [Costos].[TarifasConcepto] ([ConceptoCostoId], [PresentacionCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202025624_AddCostosCatalogos'
)
BEGIN
    CREATE INDEX [IX_Costos_TarifasConcepto_PresentacionCafeId] ON [Costos].[TarifasConcepto] ([PresentacionCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202025624_AddCostosCatalogos'
)
BEGIN
    CREATE INDEX [IX_TarifasConcepto_ActualizadoPorUsuarioId] ON [Costos].[TarifasConcepto] ([ActualizadoPorUsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202025624_AddCostosCatalogos'
)
BEGIN
    CREATE INDEX [IX_TarifasConcepto_CreadoPorUsuarioId] ON [Costos].[TarifasConcepto] ([CreadoPorUsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202025624_AddCostosCatalogos'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UQ_Costos_TarifasConcepto_ConceptoPresentacionVigenteDesde] ON [Costos].[TarifasConcepto] ([ConceptoCostoId], [PresentacionCafeId], [VigenteDesde]) WHERE [Estado] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202025624_AddCostosCatalogos'
)
BEGIN
    EXEC(N'INSERT INTO [Costos].[ConceptosCosto]
        ([Codigo], [Nombre], [Descripcion], [Etapa], [Categoria],
         [BaseCalculo], [MetodoDistribucion], [RequierePresentacion],
         [GeneraEstimadoAutomatico], [EsSistema], [Estado], [Orden], [CreadoEn])
    VALUES
        (N''MATERIA_PRIMA'', N''Materia prima'',
         N''Costo real de las compras consumidas por el lote.'',
         1, 1, 7, 1, 0, 0, 1, 1, 1, SYSUTCDATETIME());');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202025624_AddCostosCatalogos'
)
BEGIN
    INSERT INTO [Costos].[ParametrosCosteo]
        ([ParametroCosteoId], [MargenObjetivoPorcentaje],
         [DiasAlertaCostoPendiente],
         [FechaInicioCosteo], [CreadoEn])
    VALUES
        (1, 30, 7, CAST(SYSUTCDATETIME() AS date), SYSUTCDATETIME());
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202025624_AddCostosCatalogos'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202025624_AddCostosCatalogos', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202031812_AddCostosLote'
)
BEGIN
    CREATE TABLE [Costos].[CostosLote] (
        [CostoLoteId] int NOT NULL IDENTITY,
        [LoteCafeId] int NOT NULL,
        [ConceptoCostoId] int NOT NULL,
        [PresentacionCafeId] int NULL,
        [TipoCafeId] int NULL,
        [EtapaAplicada] int NOT NULL,
        [CategoriaAplicada] int NOT NULL,
        [ConceptoCodigoAplicado] nvarchar(50) NOT NULL,
        [ConceptoNombreAplicado] nvarchar(150) NOT NULL,
        [TipoCosteo] int NOT NULL,
        [OrigenCosto] int NOT NULL,
        [MovimientoInventarioCompraCafeId] int NULL,
        [CostoRelacionadoId] int NULL,
        [BaseCantidad] decimal(18,3) NULL,
        [TarifaAplicada] decimal(18,4) NULL,
        [PorcentajeDesperdicioAplicado] decimal(9,4) NOT NULL DEFAULT 0.0,
        [Monto] decimal(18,2) NOT NULL,
        [FechaCosto] date NOT NULL,
        [EstadoCosto] int NOT NULL DEFAULT 1,
        [ProveedorNombre] nvarchar(150) NULL,
        [ReferenciaDocumento] nvarchar(100) NULL,
        [Observacion] nvarchar(250) NULL,
        [UsuarioId] int NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_CostosLote] PRIMARY KEY ([CostoLoteId]),
        CONSTRAINT [CK_Costos_CostosLote_BaseCantidad] CHECK ([BaseCantidad] IS NULL OR [BaseCantidad] >= 0),
        CONSTRAINT [CK_Costos_CostosLote_Categoria] CHECK ([CategoriaAplicada] IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 99)),
        CONSTRAINT [CK_Costos_CostosLote_EstadoCosto] CHECK ([EstadoCosto] IN (1, 2)),
        CONSTRAINT [CK_Costos_CostosLote_Etapa] CHECK ([EtapaAplicada] IN (1, 2)),
        CONSTRAINT [CK_Costos_CostosLote_Monto] CHECK (([TipoCosteo] = 3 AND [Monto] <> 0) OR ([TipoCosteo] IN (1, 2) AND [Monto] >= 0)),
        CONSTRAINT [CK_Costos_CostosLote_OrigenCosto] CHECK ([OrigenCosto] IN (1, 2, 3, 4)),
        CONSTRAINT [CK_Costos_CostosLote_PorcentajeDesperdicio] CHECK ([PorcentajeDesperdicioAplicado] >= 0 AND [PorcentajeDesperdicioAplicado] <= 100),
        CONSTRAINT [CK_Costos_CostosLote_TarifaAplicada] CHECK ([TarifaAplicada] IS NULL OR [TarifaAplicada] >= 0),
        CONSTRAINT [CK_Costos_CostosLote_TipoCosteo] CHECK ([TipoCosteo] IN (1, 2, 3)),
        CONSTRAINT [FK_CostosLote_ConceptosCosto_ConceptoCostoId] FOREIGN KEY ([ConceptoCostoId]) REFERENCES [Costos].[ConceptosCosto] ([ConceptoCostoId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CostosLote_CostosLote_CostoRelacionadoId] FOREIGN KEY ([CostoRelacionadoId]) REFERENCES [Costos].[CostosLote] ([CostoLoteId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CostosLote_LotesCafeTerminado_LoteCafeId] FOREIGN KEY ([LoteCafeId]) REFERENCES [Inventario].[LotesCafeTerminado] ([LoteCafeId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CostosLote_MovimientosInventarioCompraCafe_MovimientoInventarioCompraCafeId] FOREIGN KEY ([MovimientoInventarioCompraCafeId]) REFERENCES [Compras].[MovimientosInventarioCompraCafe] ([MovimientoInventarioCompraCafeId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CostosLote_PresentacionesCafe_PresentacionCafeId] FOREIGN KEY ([PresentacionCafeId]) REFERENCES [Inventario].[PresentacionesCafe] ([PresentacionCafeId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CostosLote_TiposCafe_TipoCafeId] FOREIGN KEY ([TipoCafeId]) REFERENCES [Inventario].[TiposCafe] ([TipoCafeId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CostosLote_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202031812_AddCostosLote'
)
BEGIN
    CREATE INDEX [IX_Costos_CostosLote_ConceptoCostoId] ON [Costos].[CostosLote] ([ConceptoCostoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202031812_AddCostosLote'
)
BEGIN
    CREATE INDEX [IX_Costos_CostosLote_CostoRelacionadoId] ON [Costos].[CostosLote] ([CostoRelacionadoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202031812_AddCostosLote'
)
BEGIN
    CREATE INDEX [IX_Costos_CostosLote_LoteCafeId] ON [Costos].[CostosLote] ([LoteCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202031812_AddCostosLote'
)
BEGIN
    CREATE INDEX [IX_Costos_CostosLote_PresentacionTipo] ON [Costos].[CostosLote] ([PresentacionCafeId], [TipoCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202031812_AddCostosLote'
)
BEGIN
    CREATE INDEX [IX_CostosLote_TipoCafeId] ON [Costos].[CostosLote] ([TipoCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202031812_AddCostosLote'
)
BEGIN
    CREATE INDEX [IX_CostosLote_UsuarioId] ON [Costos].[CostosLote] ([UsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202031812_AddCostosLote'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UQ_Costos_CostosLote_Estimado] ON [Costos].[CostosLote] ([LoteCafeId], [ConceptoCostoId], [PresentacionCafeId], [TipoCafeId]) WHERE [TipoCosteo] = 1 AND [EstadoCosto] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202031812_AddCostosLote'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UQ_Costos_CostosLote_MovimientoMateriaPrima] ON [Costos].[CostosLote] ([MovimientoInventarioCompraCafeId]) WHERE [MovimientoInventarioCompraCafeId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202031812_AddCostosLote'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202031812_AddCostosLote', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    ALTER TABLE [Ventas].[Ventas] ADD [VendedorId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    ALTER TABLE [Ventas].[VentaDetalles] ADD [CostoMateriaPrimaTotalAplicado] decimal(18,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    ALTER TABLE [Ventas].[VentaDetalles] ADD [CostoProduccionTotalAplicado] decimal(18,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    ALTER TABLE [Ventas].[VentaDetalles] ADD [CostoUnitarioMateriaPrimaAplicado] decimal(18,6) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    ALTER TABLE [Ventas].[VentaDetalles] ADD [CostoUnitarioProduccionAplicado] decimal(18,6) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    ALTER TABLE [Ventas].[VentaDetalles] ADD [LoteCafeId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    ALTER TABLE [Ventas].[VentaDetalles] ADD [TipoCosteoAplicado] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    CREATE TABLE [Ventas].[ReglasComision] (
        [ReglaComisionId] int NOT NULL IDENTITY,
        [Nombre] nvarchar(150) NOT NULL,
        [Modalidad] int NOT NULL,
        [Valor] decimal(18,4) NOT NULL,
        [VigenteDesde] date NOT NULL,
        [VigenteHasta] date NULL,
        [Estado] int NOT NULL DEFAULT 1,
        [Observacion] nvarchar(250) NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ReglasComision] PRIMARY KEY ([ReglaComisionId]),
        CONSTRAINT [CK_Ventas_ReglasComision_Estado] CHECK ([Estado] IN (1, 2, 3)),
        CONSTRAINT [CK_Ventas_ReglasComision_Modalidad] CHECK ([Modalidad] IN (1, 2, 3, 4)),
        CONSTRAINT [CK_Ventas_ReglasComision_Valor] CHECK ([Valor] >= 0 AND ([Modalidad] NOT IN (1, 4) OR [Valor] <= 100)),
        CONSTRAINT [CK_Ventas_ReglasComision_Vigencia] CHECK ([VigenteHasta] IS NULL OR [VigenteHasta] >= [VigenteDesde])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    CREATE TABLE [Ventas].[Vendedores] (
        [VendedorId] int NOT NULL IDENTITY,
        [Nombre] nvarchar(150) NOT NULL,
        [Documento] nvarchar(30) NULL,
        [UsuarioId] int NULL,
        [ReglaComisionId] int NULL,
        [Estado] int NOT NULL DEFAULT 1,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Vendedores] PRIMARY KEY ([VendedorId]),
        CONSTRAINT [CK_Ventas_Vendedores_Estado] CHECK ([Estado] IN (1, 2, 3)),
        CONSTRAINT [FK_Vendedores_ReglasComision_ReglaComisionId] FOREIGN KEY ([ReglaComisionId]) REFERENCES [Ventas].[ReglasComision] ([ReglaComisionId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Vendedores_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    CREATE TABLE [Ventas].[ComisionesVenta] (
        [ComisionVentaId] int NOT NULL IDENTITY,
        [VentaId] int NOT NULL,
        [VendedorId] int NOT NULL,
        [ReglaComisionId] int NULL,
        [VendedorNombreAplicado] nvarchar(150) NOT NULL,
        [ModalidadAplicada] int NOT NULL,
        [ValorAplicado] decimal(18,4) NOT NULL,
        [BaseCalculo] decimal(18,2) NOT NULL,
        [Monto] decimal(18,2) NOT NULL,
        [EstadoComision] int NOT NULL DEFAULT 1,
        [FechaCalculo] datetime2(7) NOT NULL,
        [FechaPago] date NULL,
        [ReferenciaPago] nvarchar(100) NULL,
        [AnuladaEn] datetime2(7) NULL,
        [MotivoAnulacion] nvarchar(250) NULL,
        [UsuarioId] int NULL,
        [Observacion] nvarchar(250) NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ComisionesVenta] PRIMARY KEY ([ComisionVentaId]),
        CONSTRAINT [CK_Ventas_ComisionesVenta_Estado] CHECK ([EstadoComision] IN (1, 2, 3)),
        CONSTRAINT [CK_Ventas_ComisionesVenta_Modalidad] CHECK ([ModalidadAplicada] IN (1, 2, 3, 4)),
        CONSTRAINT [CK_Ventas_ComisionesVenta_Monto] CHECK ([Monto] >= 0),
        CONSTRAINT [CK_Ventas_ComisionesVenta_ValorAplicado] CHECK ([ValorAplicado] >= 0),
        CONSTRAINT [FK_ComisionesVenta_ReglasComision_ReglaComisionId] FOREIGN KEY ([ReglaComisionId]) REFERENCES [Ventas].[ReglasComision] ([ReglaComisionId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ComisionesVenta_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ComisionesVenta_Vendedores_VendedorId] FOREIGN KEY ([VendedorId]) REFERENCES [Ventas].[Vendedores] ([VendedorId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ComisionesVenta_Ventas_VentaId] FOREIGN KEY ([VentaId]) REFERENCES [Ventas].[Ventas] ([VentaId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    CREATE INDEX [IX_Ventas_Ventas_VendedorId] ON [Ventas].[Ventas] ([VendedorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    CREATE INDEX [IX_Ventas_VentaDetalles_LoteCafeId] ON [Ventas].[VentaDetalles] ([LoteCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    EXEC(N'ALTER TABLE [Ventas].[VentaDetalles] ADD CONSTRAINT [CK_Ventas_VentaDetalles_Costos] CHECK (([CostoUnitarioMateriaPrimaAplicado] IS NULL OR [CostoUnitarioMateriaPrimaAplicado] >= 0) AND ([CostoUnitarioProduccionAplicado] IS NULL OR [CostoUnitarioProduccionAplicado] >= 0) AND ([CostoMateriaPrimaTotalAplicado] IS NULL OR [CostoMateriaPrimaTotalAplicado] >= 0) AND ([CostoProduccionTotalAplicado] IS NULL OR [CostoProduccionTotalAplicado] >= 0))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    EXEC(N'ALTER TABLE [Ventas].[VentaDetalles] ADD CONSTRAINT [CK_Ventas_VentaDetalles_TipoCosteoAplicado] CHECK ([TipoCosteoAplicado] IS NULL OR [TipoCosteoAplicado] IN (1, 2, 3, 4))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    CREATE INDEX [IX_ComisionesVenta_ReglaComisionId] ON [Ventas].[ComisionesVenta] ([ReglaComisionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    CREATE INDEX [IX_ComisionesVenta_UsuarioId] ON [Ventas].[ComisionesVenta] ([UsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    CREATE INDEX [IX_Ventas_ComisionesVenta_EstadoComision] ON [Ventas].[ComisionesVenta] ([EstadoComision]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    CREATE INDEX [IX_Ventas_ComisionesVenta_FechaCalculo] ON [Ventas].[ComisionesVenta] ([FechaCalculo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    CREATE INDEX [IX_Ventas_ComisionesVenta_VendedorId] ON [Ventas].[ComisionesVenta] ([VendedorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Ventas_ComisionesVenta_VentaId] ON [Ventas].[ComisionesVenta] ([VentaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    CREATE INDEX [IX_Ventas_ReglasComision_NombreVigenteDesde] ON [Ventas].[ReglasComision] ([Nombre], [VigenteDesde]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    CREATE INDEX [IX_Vendedores_UsuarioId] ON [Ventas].[Vendedores] ([UsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    CREATE INDEX [IX_Ventas_Vendedores_Estado] ON [Ventas].[Vendedores] ([Estado]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    CREATE INDEX [IX_Ventas_Vendedores_Nombre] ON [Ventas].[Vendedores] ([Nombre]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    CREATE INDEX [IX_Ventas_Vendedores_ReglaComisionId] ON [Ventas].[Vendedores] ([ReglaComisionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    ALTER TABLE [Ventas].[VentaDetalles] ADD CONSTRAINT [FK_VentaDetalles_LotesCafeTerminado_LoteCafeId] FOREIGN KEY ([LoteCafeId]) REFERENCES [Inventario].[LotesCafeTerminado] ([LoteCafeId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    ALTER TABLE [Ventas].[Ventas] ADD CONSTRAINT [FK_Ventas_Vendedores_VendedorId] FOREIGN KEY ([VendedorId]) REFERENCES [Ventas].[Vendedores] ([VendedorId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202041126_AddVentasVendedoresComisionesYSnapshotCosto', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219050740_RetirarEstadoEntregaEnPreparacion'
)
BEGIN
    UPDATE [Ventas].[Ventas]
    SET [EstadoEntrega] = 1
    WHERE [EstadoEntrega] = 2;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219050740_RetirarEstadoEntregaEnPreparacion'
)
BEGIN
    EXEC(N'ALTER TABLE [Ventas].[Ventas] ADD CONSTRAINT [CK_Ventas_Ventas_EstadoEntrega] CHECK ([EstadoEntrega] IN (1, 3, 4))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219050740_RetirarEstadoEntregaEnPreparacion'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219050740_RetirarEstadoEntregaEnPreparacion', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220175600_EvolucionarCostosLoteClaseConceptoDetalleMateriaPrima'
)
BEGIN
    ALTER TABLE [Costos].[CostosLote] DROP CONSTRAINT [CK_Costos_CostosLote_Categoria];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220175600_EvolucionarCostosLoteClaseConceptoDetalleMateriaPrima'
)
BEGIN
    ALTER TABLE [Costos].[CostosLote] DROP CONSTRAINT [CK_Costos_CostosLote_Etapa];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220175600_EvolucionarCostosLoteClaseConceptoDetalleMateriaPrima'
)
BEGIN
    DECLARE @var7 nvarchar(max);
    SELECT @var7 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Costos].[CostosLote]') AND [c].[name] = N'EtapaAplicada');
    IF @var7 IS NOT NULL EXEC(N'ALTER TABLE [Costos].[CostosLote] DROP CONSTRAINT ' + @var7 + ';');
    ALTER TABLE [Costos].[CostosLote] ALTER COLUMN [EtapaAplicada] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220175600_EvolucionarCostosLoteClaseConceptoDetalleMateriaPrima'
)
BEGIN
    DECLARE @var8 nvarchar(max);
    SELECT @var8 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Costos].[CostosLote]') AND [c].[name] = N'ConceptoNombreAplicado');
    IF @var8 IS NOT NULL EXEC(N'ALTER TABLE [Costos].[CostosLote] DROP CONSTRAINT ' + @var8 + ';');
    ALTER TABLE [Costos].[CostosLote] ALTER COLUMN [ConceptoNombreAplicado] nvarchar(150) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220175600_EvolucionarCostosLoteClaseConceptoDetalleMateriaPrima'
)
BEGIN
    DECLARE @var9 nvarchar(max);
    SELECT @var9 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Costos].[CostosLote]') AND [c].[name] = N'ConceptoCostoId');
    IF @var9 IS NOT NULL EXEC(N'ALTER TABLE [Costos].[CostosLote] DROP CONSTRAINT ' + @var9 + ';');
    ALTER TABLE [Costos].[CostosLote] ALTER COLUMN [ConceptoCostoId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220175600_EvolucionarCostosLoteClaseConceptoDetalleMateriaPrima'
)
BEGIN
    DECLARE @var10 nvarchar(max);
    SELECT @var10 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Costos].[CostosLote]') AND [c].[name] = N'ConceptoCodigoAplicado');
    IF @var10 IS NOT NULL EXEC(N'ALTER TABLE [Costos].[CostosLote] DROP CONSTRAINT ' + @var10 + ';');
    ALTER TABLE [Costos].[CostosLote] ALTER COLUMN [ConceptoCodigoAplicado] nvarchar(50) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220175600_EvolucionarCostosLoteClaseConceptoDetalleMateriaPrima'
)
BEGIN
    DECLARE @var11 nvarchar(max);
    SELECT @var11 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Costos].[CostosLote]') AND [c].[name] = N'CategoriaAplicada');
    IF @var11 IS NOT NULL EXEC(N'ALTER TABLE [Costos].[CostosLote] DROP CONSTRAINT ' + @var11 + ';');
    ALTER TABLE [Costos].[CostosLote] ALTER COLUMN [CategoriaAplicada] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220175600_EvolucionarCostosLoteClaseConceptoDetalleMateriaPrima'
)
BEGIN
    ALTER TABLE [Costos].[CostosLote] ADD [ClaseCostoLote] int NOT NULL DEFAULT 2;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220175600_EvolucionarCostosLoteClaseConceptoDetalleMateriaPrima'
)
BEGIN
    ALTER TABLE [Costos].[CostosLote] ADD [Concepto] nvarchar(250) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220175600_EvolucionarCostosLoteClaseConceptoDetalleMateriaPrima'
)
BEGIN
    EXEC(N'UPDATE [Costos].[CostosLote]
    SET [ClaseCostoLote] = CASE
        WHEN [OrigenCosto] = 1 THEN 1
        WHEN [OrigenCosto] = 4 THEN 3
        ELSE 2
    END;');

    EXEC(N'UPDATE [Costos].[CostosLote]
    SET [Concepto] = COALESCE([ConceptoNombreAplicado], [ConceptoCodigoAplicado])
    WHERE [Concepto] IS NULL;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220175600_EvolucionarCostosLoteClaseConceptoDetalleMateriaPrima'
)
BEGIN
    CREATE TABLE [Costos].[CostosLoteMateriaPrimaDetalle] (
        [CostoLoteMateriaPrimaDetalleId] int NOT NULL IDENTITY,
        [CostoLoteId] int NOT NULL,
        [MovimientoInventarioCompraCafeId] int NOT NULL,
        [CompraCafeId] int NOT NULL,
        [PesoConsumidoKg] decimal(18,3) NOT NULL,
        [CostoKg] decimal(18,4) NOT NULL,
        [Monto] decimal(18,2) NOT NULL,
        [NumeroCompra] int NOT NULL,
        [FechaCompra] date NOT NULL,
        [PesoInicialKg] decimal(18,3) NOT NULL,
        [PesoFinalKg] decimal(18,3) NOT NULL,
        [TotalPagar] decimal(18,2) NOT NULL,
        [SecadoCompleto] bit NOT NULL,
        CONSTRAINT [PK_CostosLoteMateriaPrimaDetalle] PRIMARY KEY ([CostoLoteMateriaPrimaDetalleId]),
        CONSTRAINT [CK_Costos_CostosLoteMateriaPrimaDetalle_CostoKg] CHECK ([CostoKg] >= 0),
        CONSTRAINT [CK_Costos_CostosLoteMateriaPrimaDetalle_Monto] CHECK ([Monto] >= 0),
        CONSTRAINT [CK_Costos_CostosLoteMateriaPrimaDetalle_PesoConsumidoKg] CHECK ([PesoConsumidoKg] > 0),
        CONSTRAINT [FK_CostosLoteMateriaPrimaDetalle_ComprasCafe_CompraCafeId] FOREIGN KEY ([CompraCafeId]) REFERENCES [Compras].[ComprasCafe] ([CompraCafeId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CostosLoteMateriaPrimaDetalle_CostosLote_CostoLoteId] FOREIGN KEY ([CostoLoteId]) REFERENCES [Costos].[CostosLote] ([CostoLoteId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CostosLoteMateriaPrimaDetalle_MovimientosInventarioCompraCafe_MovimientoInventarioCompraCafeId] FOREIGN KEY ([MovimientoInventarioCompraCafeId]) REFERENCES [Compras].[MovimientosInventarioCompraCafe] ([MovimientoInventarioCompraCafeId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220175600_EvolucionarCostosLoteClaseConceptoDetalleMateriaPrima'
)
BEGIN
    EXEC(N'ALTER TABLE [Costos].[CostosLote] ADD CONSTRAINT [CK_Costos_CostosLote_Categoria] CHECK ([CategoriaAplicada] IS NULL OR [CategoriaAplicada] IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 99))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220175600_EvolucionarCostosLoteClaseConceptoDetalleMateriaPrima'
)
BEGIN
    EXEC(N'ALTER TABLE [Costos].[CostosLote] ADD CONSTRAINT [CK_Costos_CostosLote_ClaseCostoLote] CHECK ([ClaseCostoLote] IN (1, 2, 3))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220175600_EvolucionarCostosLoteClaseConceptoDetalleMateriaPrima'
)
BEGIN
    EXEC(N'ALTER TABLE [Costos].[CostosLote] ADD CONSTRAINT [CK_Costos_CostosLote_Etapa] CHECK ([EtapaAplicada] IS NULL OR [EtapaAplicada] IN (1, 2))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220175600_EvolucionarCostosLoteClaseConceptoDetalleMateriaPrima'
)
BEGIN
    CREATE INDEX [IX_Costos_CostosLoteMateriaPrimaDetalle_CompraCafeId] ON [Costos].[CostosLoteMateriaPrimaDetalle] ([CompraCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220175600_EvolucionarCostosLoteClaseConceptoDetalleMateriaPrima'
)
BEGIN
    CREATE INDEX [IX_Costos_CostosLoteMateriaPrimaDetalle_CostoLoteId] ON [Costos].[CostosLoteMateriaPrimaDetalle] ([CostoLoteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220175600_EvolucionarCostosLoteClaseConceptoDetalleMateriaPrima'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Costos_CostosLoteMateriaPrimaDetalle_Movimiento] ON [Costos].[CostosLoteMateriaPrimaDetalle] ([MovimientoInventarioCompraCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220175600_EvolucionarCostosLoteClaseConceptoDetalleMateriaPrima'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261220175600_EvolucionarCostosLoteClaseConceptoDetalleMateriaPrima', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220181220_ConsolidarCostoMateriaPrimaPorLote'
)
BEGIN
    DROP INDEX [IX_Costos_CostosLote_LoteCafeId] ON [Costos].[CostosLote];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220181220_ConsolidarCostoMateriaPrimaPorLote'
)
BEGIN
    UPDATE [Costos].[CostosLote]
    SET [ClaseCostoLote] = CASE
        WHEN [OrigenCosto] = 1 THEN 1
        WHEN [OrigenCosto] = 4 THEN 3
        ELSE 2
    END
    WHERE [ClaseCostoLote] <> CASE
        WHEN [OrigenCosto] = 1 THEN 1
        WHEN [OrigenCosto] = 4 THEN 3
        ELSE 2
    END;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220181220_ConsolidarCostoMateriaPrimaPorLote'
)
BEGIN
    IF OBJECT_ID(N'tempdb..#ConsolidacionMateriaPrima', N'U') IS NOT NULL
        DROP TABLE #ConsolidacionMateriaPrima;

    CREATE TABLE #ConsolidacionMateriaPrima
    (
        CostoLoteId int NOT NULL PRIMARY KEY,
        LoteCafeId int NOT NULL,
        CabeceraId int NOT NULL
    );

    ;WITH MateriaPrimaActiva AS
    (
        SELECT
            [CostoLoteId],
            [LoteCafeId],
            MIN([CostoLoteId]) OVER (PARTITION BY [LoteCafeId]) AS [CabeceraId]
        FROM [Costos].[CostosLote]
        WHERE [ClaseCostoLote] = 1
          AND [EstadoCosto] = 1
    )
    INSERT INTO #ConsolidacionMateriaPrima ([CostoLoteId], [LoteCafeId], [CabeceraId])
    SELECT [CostoLoteId], [LoteCafeId], [CabeceraId]
    FROM MateriaPrimaActiva;

    -- Detalle por cada movimiento original, usando los datos de la
    -- fila de CostoLote y de la compra/secado asociados al movimiento.
    INSERT INTO [Costos].[CostosLoteMateriaPrimaDetalle]
    (
        [CostoLoteId],
        [MovimientoInventarioCompraCafeId],
        [CompraCafeId],
        [PesoConsumidoKg],
        [CostoKg],
        [Monto],
        [NumeroCompra],
        [FechaCompra],
        [PesoInicialKg],
        [PesoFinalKg],
        [TotalPagar],
        [SecadoCompleto]
    )
    SELECT
        m.[CabeceraId],
        mov.[MovimientoInventarioCompraCafeId],
        mov.[CompraCafeId],
        CAST(COALESCE(c.[BaseCantidad], mov.[PesoKg], 0) AS decimal(18,3)),
        CAST(
            COALESCE(
                c.[TarifaAplicada],
                CASE
                    WHEN COALESCE(c.[BaseCantidad], mov.[PesoKg], 0) > 0
                    THEN c.[Monto] / COALESCE(c.[BaseCantidad], mov.[PesoKg], 0)
                    ELSE 0
                END) AS decimal(18,4)),
        CAST(c.[Monto] AS decimal(18,2)),
        comp.[NumeroCompra],
        CAST(comp.[FechaCompra] AS date),
        CAST(comp.[PesoInicialKg] AS decimal(18,3)),
        CAST(ISNULL(sec.[PesoFinalKg], 0) AS decimal(18,3)),
        CAST(comp.[TotalPagar] AS decimal(18,2)),
        CAST(
            CASE
                WHEN sec.[Completo] = 1 AND ISNULL(sec.[PesoFinalKg], 0) > 0
                THEN 1
                ELSE 0
            END AS bit)
    FROM #ConsolidacionMateriaPrima AS m
    INNER JOIN [Costos].[CostosLote] AS c
        ON c.[CostoLoteId] = m.[CostoLoteId]
    INNER JOIN [Compras].[MovimientosInventarioCompraCafe] AS mov
        ON mov.[MovimientoInventarioCompraCafeId] = c.[MovimientoInventarioCompraCafeId]
    INNER JOIN [Compras].[ComprasCafe] AS comp
        ON comp.[CompraCafeId] = mov.[CompraCafeId]
    OUTER APPLY
    (
        SELECT TOP (1)
            s.[PesoFinalKg],
            s.[Completo]
        FROM [Compras].[SecadosCompraCafe] AS s
        WHERE s.[CompraCafeId] = comp.[CompraCafeId]
        ORDER BY s.[SecadoCompraCafeId]
    ) AS sec
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM [Costos].[CostosLoteMateriaPrimaDetalle] AS d
        WHERE d.[MovimientoInventarioCompraCafeId] =
            mov.[MovimientoInventarioCompraCafeId]
    );

    -- Cabecera: suma de montos y bases de todas las filas activas.
    ;WITH Totales AS
    (
        SELECT
            m.[CabeceraId],
            SUM(c.[Monto]) AS [MontoTotal],
            SUM(COALESCE(c.[BaseCantidad], mov.[PesoKg], 0)) AS [BaseTotal]
        FROM #ConsolidacionMateriaPrima AS m
        INNER JOIN [Costos].[CostosLote] AS c
            ON c.[CostoLoteId] = m.[CostoLoteId]
        LEFT JOIN [Compras].[MovimientosInventarioCompraCafe] AS mov
            ON mov.[MovimientoInventarioCompraCafeId] = c.[MovimientoInventarioCompraCafeId]
        GROUP BY m.[CabeceraId]
        HAVING COUNT(*) > 1
    )
    UPDATE h
    SET h.[Monto] = t.[MontoTotal],
        h.[BaseCantidad] = CAST(t.[BaseTotal] AS decimal(18,3)),
        h.[TarifaAplicada] = CASE
            WHEN t.[BaseTotal] > 0
            THEN CAST(ROUND(t.[MontoTotal] / t.[BaseTotal], 4) AS decimal(18,4))
            ELSE h.[TarifaAplicada]
        END,
        h.[ActualizadoEn] = SYSUTCDATETIME()
    FROM [Costos].[CostosLote] AS h
    INNER JOIN Totales AS t
        ON t.[CabeceraId] = h.[CostoLoteId];

    -- Las filas de movimientos adicionales quedan anuladas y
    -- conservan su monto/base originales para auditoría.
    UPDATE c
    SET c.[EstadoCosto] = 2,
        c.[Observacion] =
            N'Consolidado en CostoLoteId ' + CONVERT(nvarchar(20), m.[CabeceraId]),
        c.[ActualizadoEn] = SYSUTCDATETIME()
    FROM [Costos].[CostosLote] AS c
    INNER JOIN #ConsolidacionMateriaPrima AS m
        ON m.[CostoLoteId] = c.[CostoLoteId]
    WHERE m.[CostoLoteId] <> m.[CabeceraId];

    -- Los ajustes que apuntaban a filas consolidadas se remapean a
    -- la cabecera para que no queden referencias a filas anuladas.
    UPDATE c
    SET c.[CostoRelacionadoId] = m.[CabeceraId],
        c.[ActualizadoEn] = SYSUTCDATETIME()
    FROM [Costos].[CostosLote] AS c
    INNER JOIN #ConsolidacionMateriaPrima AS m
        ON m.[CostoLoteId] = c.[CostoRelacionadoId]
    WHERE m.[CostoLoteId] <> m.[CabeceraId];

    DROP TABLE #ConsolidacionMateriaPrima;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220181220_ConsolidarCostoMateriaPrimaPorLote'
)
BEGIN
    UPDATE c
    SET c.[EstadoCosto] = 2,
        c.[Observacion] = LEFT(
            CASE
                WHEN c.[Observacion] IS NULL OR LTRIM(RTRIM(c.[Observacion])) = N''
                THEN N''
                ELSE c.[Observacion] + N' | '
            END + N'Anulado por migración: estimado automático sin ventas',
            250),
        c.[ActualizadoEn] = SYSUTCDATETIME()
    FROM [Costos].[CostosLote] AS c
    WHERE c.[EstadoCosto] = 1
      AND (c.[TipoCosteo] = 1 OR c.[OrigenCosto] = 2)
      AND NOT EXISTS
      (
          SELECT 1
          FROM [Ventas].[VentaDetalles] AS vd
          WHERE vd.[LoteCafeId] = c.[LoteCafeId]
      );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220181220_ConsolidarCostoMateriaPrimaPorLote'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UQ_Costos_CostosLote_MateriaPrimaActiva] ON [Costos].[CostosLote] ([LoteCafeId]) WHERE [ClaseCostoLote] = 1 AND [EstadoCosto] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220181220_ConsolidarCostoMateriaPrimaPorLote'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261220181220_ConsolidarCostoMateriaPrimaPorLote', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220203111_RetirarUmbralVariacionCosteo'
)
BEGIN
    ALTER TABLE [Costos].[ParametrosCosteo] DROP CONSTRAINT [CK_Costos_ParametrosCosteo_UmbralVariacion];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220203111_RetirarUmbralVariacionCosteo'
)
BEGIN
    DECLARE @var12 nvarchar(max);
    SELECT @var12 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Costos].[ParametrosCosteo]') AND [c].[name] = N'UmbralVariacionPorcentaje');
    IF @var12 IS NOT NULL EXEC(N'ALTER TABLE [Costos].[ParametrosCosteo] DROP CONSTRAINT ' + @var12 + ';');
    ALTER TABLE [Costos].[ParametrosCosteo] DROP COLUMN [UmbralVariacionPorcentaje];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220203111_RetirarUmbralVariacionCosteo'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261220203111_RetirarUmbralVariacionCosteo', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220212814_RetirarCatalogoCostoLegacy'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220212814_RetirarCatalogoCostoLegacy'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261220212814_RetirarCatalogoCostoLegacy', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221012521_AgregarAjustesCostoVenta'
)
BEGIN
    CREATE TABLE [Costos].[AjustesCostoVenta] (
        [AjusteCostoVentaId] int NOT NULL IDENTITY,
        [CostoLoteId] int NOT NULL,
        [VentaId] int NOT NULL,
        [VentaDetalleId] int NOT NULL,
        [CantidadPaquetes] int NOT NULL,
        [CostoUnitarioAnterior] decimal(18,6) NOT NULL,
        [CostoUnitarioNuevo] decimal(18,6) NOT NULL,
        [Monto] decimal(18,2) NOT NULL,
        [FechaAjuste] datetime2(7) NOT NULL,
        [UsuarioId] int NULL,
        [Observacion] nvarchar(250) NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_AjustesCostoVenta] PRIMARY KEY ([AjusteCostoVentaId]),
        CONSTRAINT [CK_Costos_AjustesCostoVenta_CantidadPaquetes] CHECK ([CantidadPaquetes] > 0),
        CONSTRAINT [CK_Costos_AjustesCostoVenta_CostosUnitarios] CHECK ([CostoUnitarioAnterior] >= 0 AND [CostoUnitarioNuevo] >= 0),
        CONSTRAINT [CK_Costos_AjustesCostoVenta_Monto] CHECK ([Monto] <> 0),
        CONSTRAINT [FK_AjustesCostoVenta_CostosLote_CostoLoteId] FOREIGN KEY ([CostoLoteId]) REFERENCES [Costos].[CostosLote] ([CostoLoteId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AjustesCostoVenta_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AjustesCostoVenta_VentaDetalles_VentaDetalleId] FOREIGN KEY ([VentaDetalleId]) REFERENCES [Ventas].[VentaDetalles] ([VentaDetalleId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AjustesCostoVenta_Ventas_VentaId] FOREIGN KEY ([VentaId]) REFERENCES [Ventas].[Ventas] ([VentaId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221012521_AgregarAjustesCostoVenta'
)
BEGIN
    CREATE INDEX [IX_AjustesCostoVenta_UsuarioId] ON [Costos].[AjustesCostoVenta] ([UsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221012521_AgregarAjustesCostoVenta'
)
BEGIN
    CREATE INDEX [IX_Costos_AjustesCostoVenta_VentaDetalleId] ON [Costos].[AjustesCostoVenta] ([VentaDetalleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221012521_AgregarAjustesCostoVenta'
)
BEGIN
    CREATE INDEX [IX_Costos_AjustesCostoVenta_VentaId] ON [Costos].[AjustesCostoVenta] ([VentaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221012521_AgregarAjustesCostoVenta'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Costos_AjustesCostoVenta_CostoLoteDetalle] ON [Costos].[AjustesCostoVenta] ([CostoLoteId], [VentaDetalleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221012521_AgregarAjustesCostoVenta'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261221012521_AgregarAjustesCostoVenta', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221020000_AjustesCostoVentaHistorialEdicionCostos'
)
BEGIN
    DROP INDEX [UQ_Costos_AjustesCostoVenta_CostoLoteDetalle] ON [Costos].[AjustesCostoVenta];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221020000_AjustesCostoVentaHistorialEdicionCostos'
)
BEGIN
    CREATE INDEX [IX_Costos_AjustesCostoVenta_CostoLoteDetalle] ON [Costos].[AjustesCostoVenta] ([CostoLoteId], [VentaDetalleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221020000_AjustesCostoVentaHistorialEdicionCostos'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261221020000_AjustesCostoVentaHistorialEdicionCostos', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221033948_AgregarEsPredefinidoRol'
)
BEGIN
    ALTER TABLE [Seguridad].[Roles] ADD [EsPredefinido] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221033948_AgregarEsPredefinidoRol'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261221033948_AgregarEsPredefinidoRol', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221035755_AgregarExcepcionesPermisosUsuario'
)
BEGIN
    CREATE TABLE [Seguridad].[ExcepcionesPermisosUsuario] (
        [UsuarioId] int NOT NULL,
        [Modulo] nvarchar(120) NOT NULL,
        [Accion] nvarchar(12) NOT NULL,
        [Permitido] bit NOT NULL,
        CONSTRAINT [PK_ExcepcionesPermisosUsuario] PRIMARY KEY ([UsuarioId], [Modulo], [Accion]),
        CONSTRAINT [FK_ExcepcionesPermisosUsuario_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221035755_AgregarExcepcionesPermisosUsuario'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261221035755_AgregarExcepcionesPermisosUsuario', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221041357_AgregarInvitacionesUsuario'
)
BEGIN
    CREATE TABLE [Seguridad].[InvitacionesUsuarios] (
        [InvitacionUsuarioId] int NOT NULL IDENTITY,
        [Email] nvarchar(100) NOT NULL,
        [EmailNormalizado] nvarchar(100) NOT NULL,
        [Nombre] nvarchar(150) NOT NULL,
        [TokenHash] nvarchar(64) NOT NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ExpiraEn] datetime2(7) NOT NULL,
        [UsadoEn] datetime2(7) NULL,
        [CanceladaEn] datetime2(7) NULL,
        [UsuarioId] int NULL,
        CONSTRAINT [PK_InvitacionesUsuarios] PRIMARY KEY ([InvitacionUsuarioId]),
        CONSTRAINT [FK_InvitacionesUsuarios_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221041357_AgregarInvitacionesUsuario'
)
BEGIN
    CREATE TABLE [Seguridad].[InvitacionesUsuariosPermisos] (
        [InvitacionUsuarioId] int NOT NULL,
        [Modulo] nvarchar(120) NOT NULL,
        [Accion] nvarchar(12) NOT NULL,
        [Permitido] bit NOT NULL,
        CONSTRAINT [PK_InvitacionesUsuariosPermisos] PRIMARY KEY ([InvitacionUsuarioId], [Modulo], [Accion]),
        CONSTRAINT [FK_InvitacionesUsuariosPermisos_InvitacionesUsuarios_InvitacionUsuarioId] FOREIGN KEY ([InvitacionUsuarioId]) REFERENCES [Seguridad].[InvitacionesUsuarios] ([InvitacionUsuarioId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221041357_AgregarInvitacionesUsuario'
)
BEGIN
    CREATE TABLE [Seguridad].[InvitacionesUsuariosRoles] (
        [InvitacionUsuarioId] int NOT NULL,
        [RolId] int NOT NULL,
        CONSTRAINT [PK_InvitacionesUsuariosRoles] PRIMARY KEY ([InvitacionUsuarioId], [RolId]),
        CONSTRAINT [FK_InvitacionesUsuariosRoles_InvitacionesUsuarios_InvitacionUsuarioId] FOREIGN KEY ([InvitacionUsuarioId]) REFERENCES [Seguridad].[InvitacionesUsuarios] ([InvitacionUsuarioId]) ON DELETE CASCADE,
        CONSTRAINT [FK_InvitacionesUsuariosRoles_Roles_RolId] FOREIGN KEY ([RolId]) REFERENCES [Seguridad].[Roles] ([RolId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221041357_AgregarInvitacionesUsuario'
)
BEGIN
    CREATE INDEX [IX_InvitacionesUsuarios_UsuarioId] ON [Seguridad].[InvitacionesUsuarios] ([UsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221041357_AgregarInvitacionesUsuario'
)
BEGIN
    CREATE INDEX [IX_Seguridad_InvitacionesUsuarios_EmailNormalizado] ON [Seguridad].[InvitacionesUsuarios] ([EmailNormalizado]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221041357_AgregarInvitacionesUsuario'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Seguridad_InvitacionesUsuarios_TokenHash] ON [Seguridad].[InvitacionesUsuarios] ([TokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221041357_AgregarInvitacionesUsuario'
)
BEGIN
    CREATE INDEX [IX_InvitacionesUsuariosRoles_RolId] ON [Seguridad].[InvitacionesUsuariosRoles] ([RolId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221041357_AgregarInvitacionesUsuario'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261221041357_AgregarInvitacionesUsuario', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221052758_AgregarAuditoriaYCatalogoPermisos'
)
BEGIN
    CREATE TABLE [Seguridad].[AuditoriaAccesos] (
        [AuditoriaAccesoId] bigint NOT NULL IDENTITY,
        [ActorUsuarioId] int NULL,
        [Accion] nvarchar(60) NOT NULL,
        [Entidad] nvarchar(40) NOT NULL,
        [EntidadId] nvarchar(80) NULL,
        [Resumen] nvarchar(500) NOT NULL,
        [DatosAntes] nvarchar(max) NULL,
        [DatosDespues] nvarchar(max) NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        CONSTRAINT [PK_AuditoriaAccesos] PRIMARY KEY ([AuditoriaAccesoId]),
        CONSTRAINT [FK_AuditoriaAccesos_Usuarios_ActorUsuarioId] FOREIGN KEY ([ActorUsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221052758_AgregarAuditoriaYCatalogoPermisos'
)
BEGIN
    CREATE TABLE [Seguridad].[PermisosCatalogo] (
        [Modulo] nvarchar(120) NOT NULL,
        [Accion] nvarchar(12) NOT NULL,
        [DetectadoEn] datetime2(7) NOT NULL,
        [RevisadoEn] datetime2(7) NULL,
        CONSTRAINT [PK_PermisosCatalogo] PRIMARY KEY ([Modulo], [Accion])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221052758_AgregarAuditoriaYCatalogoPermisos'
)
BEGIN
    CREATE INDEX [IX_AuditoriaAccesos_ActorUsuarioId] ON [Seguridad].[AuditoriaAccesos] ([ActorUsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221052758_AgregarAuditoriaYCatalogoPermisos'
)
BEGIN
    CREATE INDEX [IX_Seguridad_AuditoriaAccesos_CreadoEn] ON [Seguridad].[AuditoriaAccesos] ([CreadoEn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221052758_AgregarAuditoriaYCatalogoPermisos'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261221052758_AgregarAuditoriaYCatalogoPermisos', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    IF SCHEMA_ID(N'Web') IS NULL EXEC(N'CREATE SCHEMA [Web];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE TABLE [Web].[AjustesSitio] (
        [AjusteSitioId] int NOT NULL,
        [TarifaEnvio] decimal(18,2) NOT NULL,
        [UmbralEnvioGratis] decimal(18,2) NOT NULL,
        [HabilitarRecogida] bit NOT NULL DEFAULT CAST(1 AS bit),
        [ContactoEmail] nvarchar(150) NULL,
        [WhatsApp] nvarchar(30) NULL,
        [Telefono] nvarchar(30) NULL,
        [InstagramUrl] nvarchar(300) NULL,
        [FacebookUrl] nvarchar(300) NULL,
        [TikTokUrl] nvarchar(300) NULL,
        [TextoLegalPrivacidad] nvarchar(max) NULL,
        [TextoLegalTerminos] nvarchar(max) NULL,
        [TextoLegalEnvios] nvarchar(max) NULL,
        [SeoTituloGlobal] nvarchar(200) NULL,
        [SeoDescripcionGlobal] nvarchar(400) NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_AjustesSitio] PRIMARY KEY ([AjusteSitioId]),
        CONSTRAINT [CK_Web_AjustesSitio_FilaUnica] CHECK ([AjusteSitioId] = 1),
        CONSTRAINT [CK_Web_AjustesSitio_Valores] CHECK ([TarifaEnvio] >= 0 AND [UmbralEnvioGratis] >= 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE TABLE [Web].[PedidosPublicos] (
        [PedidoPublicoId] int NOT NULL IDENTITY,
        [CodigoPublico] nvarchar(32) NOT NULL,
        [TokenConsultaHash] nvarchar(64) NOT NULL,
        [TokenConsultaExpiraEn] datetime2(7) NOT NULL,
        [Estado] int NOT NULL DEFAULT 1,
        [EstadoPago] int NOT NULL DEFAULT 1,
        [ClienteNombre] nvarchar(150) NOT NULL,
        [ClienteEmail] nvarchar(150) NOT NULL,
        [ClienteTelefono] nvarchar(30) NOT NULL,
        [ClienteDocumento] nvarchar(30) NULL,
        [MetodoEntrega] int NOT NULL,
        [DireccionEntrega] nvarchar(250) NULL,
        [Ciudad] nvarchar(100) NULL,
        [Departamento] nvarchar(100) NULL,
        [CodigoPostal] nvarchar(20) NULL,
        [MetodoPago] int NOT NULL,
        [Moneda] nvarchar(3) NOT NULL DEFAULT N'COP',
        [Subtotal] decimal(18,2) NOT NULL,
        [Envio] decimal(18,2) NOT NULL,
        [Total] decimal(18,2) NOT NULL,
        [IdempotencyKey] nvarchar(128) NULL,
        [Notas] nvarchar(500) NULL,
        [AceptaHabeasData] bit NOT NULL,
        [UtmSource] nvarchar(100) NULL,
        [UtmMedium] nvarchar(100) NULL,
        [UtmCampaign] nvarchar(100) NULL,
        [VentaId] int NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_PedidosPublicos] PRIMARY KEY ([PedidoPublicoId]),
        CONSTRAINT [CK_Web_PedidosPublicos_Estado] CHECK ([Estado] IN (1, 2, 3, 4, 5, 6)),
        CONSTRAINT [CK_Web_PedidosPublicos_EstadoPago] CHECK ([EstadoPago] IN (1, 2, 3, 4)),
        CONSTRAINT [CK_Web_PedidosPublicos_MetodoEntrega] CHECK ([MetodoEntrega] IN (1, 2)),
        CONSTRAINT [CK_Web_PedidosPublicos_MetodoPago] CHECK ([MetodoPago] IN (1, 2, 3)),
        CONSTRAINT [CK_Web_PedidosPublicos_Totales] CHECK ([Subtotal] >= 0 AND [Envio] >= 0 AND [Total] >= 0 AND [Total] = [Subtotal] + [Envio]),
        CONSTRAINT [FK_PedidosPublicos_Ventas_VentaId] FOREIGN KEY ([VentaId]) REFERENCES [Ventas].[Ventas] ([VentaId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE TABLE [Web].[ProductosPublicos] (
        [ProductoPublicoId] int NOT NULL IDENTITY,
        [Slug] nvarchar(120) NOT NULL,
        [Nombre] nvarchar(150) NOT NULL,
        [TituloEditorial] nvarchar(200) NULL,
        [Resumen] nvarchar(1000) NULL,
        [Historia] nvarchar(max) NULL,
        [NotasCata] nvarchar(1000) NULL,
        [AlturaMsnm] int NULL,
        [VariedadTexto] nvarchar(200) NULL,
        [Proceso] int NOT NULL,
        [Cosecha] nvarchar(100) NULL,
        [Tueste] nvarchar(100) NULL,
        [Finca] nvarchar(200) NULL,
        [Region] nvarchar(200) NULL,
        [ProductorPublico] nvarchar(200) NULL,
        [LoteCafeId] int NULL,
        [Estado] int NOT NULL DEFAULT 1,
        [Destacado] bit NOT NULL DEFAULT CAST(0 AS bit),
        [Orden] int NOT NULL DEFAULT 0,
        [SeoTitle] nvarchar(200) NULL,
        [SeoDescription] nvarchar(400) NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ProductosPublicos] PRIMARY KEY ([ProductoPublicoId]),
        CONSTRAINT [CK_Web_ProductosPublicos_Altura] CHECK ([AlturaMsnm] IS NULL OR ([AlturaMsnm] >= 0 AND [AlturaMsnm] <= 9000)),
        CONSTRAINT [CK_Web_ProductosPublicos_Estado] CHECK ([Estado] IN (1, 2, 3)),
        CONSTRAINT [CK_Web_ProductosPublicos_Proceso] CHECK ([Proceso] IN (1, 2, 3)),
        CONSTRAINT [FK_ProductosPublicos_LotesCafeTerminado_LoteCafeId] FOREIGN KEY ([LoteCafeId]) REFERENCES [Inventario].[LotesCafeTerminado] ([LoteCafeId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE TABLE [Web].[RecursosMultimedia] (
        [RecursoMultimediaId] int NOT NULL IDENTITY,
        [BlobName] nvarchar(400) NOT NULL,
        [Url] nvarchar(600) NOT NULL,
        [Ancho] int NULL,
        [Alto] int NULL,
        [Mime] nvarchar(100) NOT NULL,
        [Alt] nvarchar(300) NULL,
        [Credito] nvarchar(200) NULL,
        [BlurHash] nvarchar(100) NULL,
        [PuntoFocal] nvarchar(40) NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        CONSTRAINT [PK_RecursosMultimedia] PRIMARY KEY ([RecursoMultimediaId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE TABLE [Web].[PedidosPublicosEventos] (
        [PedidoPublicoEventoId] int NOT NULL IDENTITY,
        [PedidoPublicoId] int NOT NULL,
        [TipoEvento] int NOT NULL,
        [EstadoAnterior] int NULL,
        [EstadoNuevo] int NULL,
        [EstadoPagoAnterior] int NULL,
        [EstadoPagoNuevo] int NULL,
        [UsuarioId] int NULL,
        [VentaId] int NULL,
        [FechaEvento] datetime2(7) NOT NULL,
        [Nota] nvarchar(1000) NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        CONSTRAINT [PK_PedidosPublicosEventos] PRIMARY KEY ([PedidoPublicoEventoId]),
        CONSTRAINT [FK_PedidosPublicosEventos_PedidosPublicos_PedidoPublicoId] FOREIGN KEY ([PedidoPublicoId]) REFERENCES [Web].[PedidosPublicos] ([PedidoPublicoId]) ON DELETE CASCADE,
        CONSTRAINT [FK_PedidosPublicosEventos_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PedidosPublicosEventos_Ventas_VentaId] FOREIGN KEY ([VentaId]) REFERENCES [Ventas].[Ventas] ([VentaId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE TABLE [Web].[ProductosPublicoVariantes] (
        [ProductoPublicoVarianteId] int NOT NULL IDENTITY,
        [ProductoPublicoId] int NOT NULL,
        [PresentacionGramos] int NOT NULL,
        [Molienda] int NOT NULL,
        [Precio] decimal(18,2) NOT NULL,
        [SKU] nvarchar(60) NOT NULL,
        [Activo] bit NOT NULL DEFAULT CAST(1 AS bit),
        [StockPublico] int NOT NULL DEFAULT 0,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ProductosPublicoVariantes] PRIMARY KEY ([ProductoPublicoVarianteId]),
        CONSTRAINT [CK_Web_ProductosPublicoVariantes_Molienda] CHECK ([Molienda] IN (1, 2, 3, 4, 5, 6, 7)),
        CONSTRAINT [CK_Web_ProductosPublicoVariantes_Precio] CHECK ([Precio] > 0),
        CONSTRAINT [CK_Web_ProductosPublicoVariantes_Presentacion] CHECK ([PresentacionGramos] IN (250, 340, 500, 1000)),
        CONSTRAINT [CK_Web_ProductosPublicoVariantes_Stock] CHECK ([StockPublico] >= 0),
        CONSTRAINT [FK_ProductosPublicoVariantes_ProductosPublicos_ProductoPublicoId] FOREIGN KEY ([ProductoPublicoId]) REFERENCES [Web].[ProductosPublicos] ([ProductoPublicoId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE TABLE [Web].[ArticulosHistoria] (
        [ArticuloHistoriaId] int NOT NULL IDENTITY,
        [Slug] nvarchar(120) NOT NULL,
        [Titulo] nvarchar(200) NOT NULL,
        [Extracto] nvarchar(1000) NULL,
        [Contenido] nvarchar(max) NOT NULL,
        [ImagenPortadaId] int NULL,
        [Categoria] nvarchar(80) NULL,
        [Tags] nvarchar(2000) NOT NULL,
        [Autor] nvarchar(120) NULL,
        [Estado] int NOT NULL DEFAULT 1,
        [Destacado] bit NOT NULL DEFAULT CAST(0 AS bit),
        [PublicadoEn] datetime2(7) NULL,
        [SeoTitle] nvarchar(200) NULL,
        [SeoDescription] nvarchar(400) NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        [ActualizadoEn] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ArticulosHistoria] PRIMARY KEY ([ArticuloHistoriaId]),
        CONSTRAINT [CK_Web_ArticulosHistoria_Estado] CHECK ([Estado] IN (1, 2, 3)),
        CONSTRAINT [FK_ArticulosHistoria_RecursosMultimedia_ImagenPortadaId] FOREIGN KEY ([ImagenPortadaId]) REFERENCES [Web].[RecursosMultimedia] ([RecursoMultimediaId]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE TABLE [Web].[PedidosPublicosItems] (
        [PedidoPublicoItemId] int NOT NULL IDENTITY,
        [PedidoPublicoId] int NOT NULL,
        [ProductoPublicoVarianteId] int NULL,
        [NombreProducto] nvarchar(150) NOT NULL,
        [SlugProducto] nvarchar(120) NOT NULL,
        [PresentacionGramos] int NOT NULL,
        [Molienda] int NOT NULL,
        [PrecioUnitario] decimal(18,2) NOT NULL,
        [Cantidad] int NOT NULL,
        [Subtotal] decimal(18,2) NOT NULL,
        [LoteCafeId] int NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        CONSTRAINT [PK_PedidosPublicosItems] PRIMARY KEY ([PedidoPublicoItemId]),
        CONSTRAINT [CK_Web_PedidosPublicosItems_Cantidad] CHECK ([Cantidad] > 0),
        CONSTRAINT [CK_Web_PedidosPublicosItems_Montos] CHECK ([PrecioUnitario] >= 0 AND [Subtotal] >= 0),
        CONSTRAINT [FK_PedidosPublicosItems_PedidosPublicos_PedidoPublicoId] FOREIGN KEY ([PedidoPublicoId]) REFERENCES [Web].[PedidosPublicos] ([PedidoPublicoId]) ON DELETE CASCADE,
        CONSTRAINT [FK_PedidosPublicosItems_ProductosPublicoVariantes_ProductoPublicoVarianteId] FOREIGN KEY ([ProductoPublicoVarianteId]) REFERENCES [Web].[ProductosPublicoVariantes] ([ProductoPublicoVarianteId]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE INDEX [IX_Web_ArticulosHistoria_EstadoPublicadoEn] ON [Web].[ArticulosHistoria] ([Estado], [PublicadoEn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE INDEX [IX_Web_ArticulosHistoria_ImagenPortadaId] ON [Web].[ArticulosHistoria] ([ImagenPortadaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Web_ArticulosHistoria_Slug] ON [Web].[ArticulosHistoria] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE INDEX [IX_Web_PedidosPublicos_CreadoEn] ON [Web].[PedidosPublicos] ([CreadoEn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE INDEX [IX_Web_PedidosPublicos_Estado] ON [Web].[PedidosPublicos] ([Estado]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE INDEX [IX_Web_PedidosPublicos_TokenConsultaHash] ON [Web].[PedidosPublicos] ([TokenConsultaHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE INDEX [IX_Web_PedidosPublicos_VentaId] ON [Web].[PedidosPublicos] ([VentaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Web_PedidosPublicos_CodigoPublico] ON [Web].[PedidosPublicos] ([CodigoPublico]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UQ_Web_PedidosPublicos_IdempotencyKey] ON [Web].[PedidosPublicos] ([IdempotencyKey]) WHERE [IdempotencyKey] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE INDEX [IX_PedidosPublicosEventos_UsuarioId] ON [Web].[PedidosPublicosEventos] ([UsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE INDEX [IX_PedidosPublicosEventos_VentaId] ON [Web].[PedidosPublicosEventos] ([VentaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE INDEX [IX_Web_PedidosPublicosEventos_PedidoFecha] ON [Web].[PedidosPublicosEventos] ([PedidoPublicoId], [FechaEvento]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE INDEX [IX_Web_PedidosPublicosItems_LoteCafeId] ON [Web].[PedidosPublicosItems] ([LoteCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE INDEX [IX_Web_PedidosPublicosItems_PedidoPublicoId] ON [Web].[PedidosPublicosItems] ([PedidoPublicoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE INDEX [IX_Web_PedidosPublicosItems_ProductoPublicoVarianteId] ON [Web].[PedidosPublicosItems] ([ProductoPublicoVarianteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE INDEX [IX_Web_ProductosPublicos_EstadoOrden] ON [Web].[ProductosPublicos] ([Estado], [Orden]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE INDEX [IX_Web_ProductosPublicos_LoteCafeId] ON [Web].[ProductosPublicos] ([LoteCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Web_ProductosPublicos_Slug] ON [Web].[ProductosPublicos] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Web_ProductosPublicoVariantes_ProductoGramajeMolienda] ON [Web].[ProductosPublicoVariantes] ([ProductoPublicoId], [PresentacionGramos], [Molienda]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Web_RecursosMultimedia_BlobName] ON [Web].[RecursosMultimedia] ([BlobName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222202607_AddWebSchema'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261222202607_AddWebSchema', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225163021_UnificarPermisoConsultaCompras'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225163021_UnificarPermisoConsultaCompras'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225163021_UnificarPermisoConsultaCompras'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225163021_UnificarPermisoConsultaCompras'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225163021_UnificarPermisoConsultaCompras'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261225163021_UnificarPermisoConsultaCompras', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225183509_EliminarEstadoCompraCafe'
)
BEGIN
    -- Ejecución dinámica para que el lote compile también cuando la
    -- columna Estado ya fue retirada en una ejecución anterior.
    EXEC(N'
    IF EXISTS
    (
        SELECT 1
        FROM [Compras].[ComprasCafe] AS c
        LEFT JOIN [Compras].[SecadosCompraCafe] AS s
            ON s.[CompraCafeId] = c.[CompraCafeId]
        WHERE c.[Estado] NOT IN (1, 2)
           OR (c.[Estado] = 2
               AND NOT (c.[RequiereSecadoAplicado] = 1
                        AND ISNULL(s.[Completo], 0) = 1))
           OR (c.[Estado] = 1
               AND c.[RequiereSecadoAplicado] = 1
               AND ISNULL(s.[Completo], 0) = 1)
    )
    BEGIN
        THROW 51200, N''No se puede retirar Compras.ComprasCafe.Estado: existen filas cuyo estado almacenado no coincide con el estado derivado de RequiereSecadoAplicado y del secado completo. Regularice los datos antes de migrar.'', 1;
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225183509_EliminarEstadoCompraCafe'
)
BEGIN
    DROP INDEX [IX_Compras_ComprasCafe_Estado] ON [Compras].[ComprasCafe];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225183509_EliminarEstadoCompraCafe'
)
BEGIN
    DECLARE @var13 nvarchar(max);
    SELECT @var13 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Compras].[ComprasCafe]') AND [c].[name] = N'Estado');
    IF @var13 IS NOT NULL EXEC(N'ALTER TABLE [Compras].[ComprasCafe] DROP CONSTRAINT ' + @var13 + ';');
    ALTER TABLE [Compras].[ComprasCafe] DROP COLUMN [Estado];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225183509_EliminarEstadoCompraCafe'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261225183509_EliminarEstadoCompraCafe', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225235450_AgregarEdicionConsumoLote'
)
BEGIN
    DROP INDEX [UQ_Compras_MovimientosInventarioCompraCafe_ConsumoLote] ON [Compras].[MovimientosInventarioCompraCafe];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225235450_AgregarEdicionConsumoLote'
)
BEGIN
    ALTER TABLE [Compras].[MovimientosInventarioCompraCafe] ADD [ConsumoVigente] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225235450_AgregarEdicionConsumoLote'
)
BEGIN
    ALTER TABLE [Compras].[MovimientosInventarioCompraCafe] ADD [EdicionConsumoLoteId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225235450_AgregarEdicionConsumoLote'
)
BEGIN
    CREATE TABLE [Compras].[EdicionesConsumoLote] (
        [EdicionConsumoLoteId] int NOT NULL IDENTITY,
        [LoteCafeId] int NOT NULL,
        [UsuarioId] int NOT NULL,
        [FechaEdicion] datetime2(7) NOT NULL,
        [Observacion] nvarchar(250) NULL,
        [CreadoEn] datetime2(7) NOT NULL DEFAULT (sysutcdatetime()),
        CONSTRAINT [PK_EdicionesConsumoLote] PRIMARY KEY ([EdicionConsumoLoteId]),
        CONSTRAINT [FK_EdicionesConsumoLote_LotesCafeTerminado_LoteCafeId] FOREIGN KEY ([LoteCafeId]) REFERENCES [Inventario].[LotesCafeTerminado] ([LoteCafeId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_EdicionesConsumoLote_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225235450_AgregarEdicionConsumoLote'
)
BEGIN
    CREATE TABLE [Compras].[EdicionesConsumoLoteDetalle] (
        [EdicionConsumoLoteDetalleId] int NOT NULL IDENTITY,
        [EdicionConsumoLoteId] int NOT NULL,
        [CompraCafeId] int NOT NULL,
        [PesoAnteriorKg] decimal(18,3) NOT NULL,
        [PesoNuevoKg] decimal(18,3) NOT NULL,
        CONSTRAINT [PK_EdicionesConsumoLoteDetalle] PRIMARY KEY ([EdicionConsumoLoteDetalleId]),
        CONSTRAINT [CK_Compras_EdicionesConsumoLoteDetalle_PesoAnteriorKg] CHECK ([PesoAnteriorKg] >= 0),
        CONSTRAINT [CK_Compras_EdicionesConsumoLoteDetalle_PesoNuevoKg] CHECK ([PesoNuevoKg] >= 0),
        CONSTRAINT [FK_EdicionesConsumoLoteDetalle_ComprasCafe_CompraCafeId] FOREIGN KEY ([CompraCafeId]) REFERENCES [Compras].[ComprasCafe] ([CompraCafeId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_EdicionesConsumoLoteDetalle_EdicionesConsumoLote_EdicionConsumoLoteId] FOREIGN KEY ([EdicionConsumoLoteId]) REFERENCES [Compras].[EdicionesConsumoLote] ([EdicionConsumoLoteId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225235450_AgregarEdicionConsumoLote'
)
BEGIN
    CREATE INDEX [IX_Compras_MovimientosInventarioCompraCafe_EdicionConsumoLoteId] ON [Compras].[MovimientosInventarioCompraCafe] ([EdicionConsumoLoteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225235450_AgregarEdicionConsumoLote'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UQ_Compras_MovimientosInventarioCompraCafe_ConsumoLote] ON [Compras].[MovimientosInventarioCompraCafe] ([LoteCafeId], [CompraCafeId]) WHERE [TipoMovimiento] = 3 AND [ConsumoVigente] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225235450_AgregarEdicionConsumoLote'
)
BEGIN
    CREATE INDEX [IX_Compras_EdicionesConsumoLote_LoteFecha] ON [Compras].[EdicionesConsumoLote] ([LoteCafeId], [FechaEdicion]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225235450_AgregarEdicionConsumoLote'
)
BEGIN
    CREATE INDEX [IX_Compras_EdicionesConsumoLote_UsuarioId] ON [Compras].[EdicionesConsumoLote] ([UsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225235450_AgregarEdicionConsumoLote'
)
BEGIN
    CREATE INDEX [IX_Compras_EdicionesConsumoLoteDetalle_CompraCafeId] ON [Compras].[EdicionesConsumoLoteDetalle] ([CompraCafeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225235450_AgregarEdicionConsumoLote'
)
BEGIN
    CREATE INDEX [IX_Compras_EdicionesConsumoLoteDetalle_EdicionConsumoLoteId] ON [Compras].[EdicionesConsumoLoteDetalle] ([EdicionConsumoLoteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225235450_AgregarEdicionConsumoLote'
)
BEGIN
    ALTER TABLE [Compras].[MovimientosInventarioCompraCafe] ADD CONSTRAINT [FK_MovimientosInventarioCompraCafe_EdicionesConsumoLote_EdicionConsumoLoteId] FOREIGN KEY ([EdicionConsumoLoteId]) REFERENCES [Compras].[EdicionesConsumoLote] ([EdicionConsumoLoteId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225235450_AgregarEdicionConsumoLote'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261225235450_AgregarEdicionConsumoLote', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226013634_AgregarObsequioVentaDetalle'
)
BEGIN
    ALTER TABLE [Ventas].[VentaDetalles] ADD [EsObsequio] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226013634_AgregarObsequioVentaDetalle'
)
BEGIN
    ALTER TABLE [Ventas].[VentaDetalles] ADD [MotivoObsequio] nvarchar(250) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226013634_AgregarObsequioVentaDetalle'
)
BEGIN
    ALTER TABLE [Ventas].[VentaDetalles] ADD [PrecioReferenciaUnitario] decimal(18,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226013634_AgregarObsequioVentaDetalle'
)
BEGIN
    EXEC(N'ALTER TABLE [Ventas].[VentaDetalles] ADD CONSTRAINT [CK_Ventas_VentaDetalles_Obsequio] CHECK ([EsObsequio] = 0 OR ([PrecioUnitario] = 0 AND [Subtotal] = 0 AND [MotivoObsequio] IS NOT NULL))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226013634_AgregarObsequioVentaDetalle'
)
BEGIN
    EXEC(N'ALTER TABLE [Ventas].[PreciosVenta] ADD CONSTRAINT [CK_Ventas_PreciosVenta_Precio] CHECK ([Precio] > 0)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226013634_AgregarObsequioVentaDetalle'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261226013634_AgregarObsequioVentaDetalle', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226120000_CorregirLotesCafeAgotados'
)
BEGIN
    UPDATE lote
    SET [Estado] = 2
    FROM [Inventario].[LotesCafeTerminado] AS lote
    WHERE lote.[Estado] = 1
      AND ISNULL(
          (
              SELECT SUM(existencia.[CantidadPaquetes])
              FROM [Inventario].[LotesCafeExistencias] AS existencia
              WHERE existencia.[LoteCafeId] = lote.[LoteCafeId]
          ),
          0) = 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261226120000_CorregirLotesCafeAgotados'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261226120000_CorregirLotesCafeAgotados', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    UPDATE [Ventas].[PagosVenta]
    SET [FechaPago] = CAST([FechaPago] AS date);

    UPDATE [Inventario].[LotesCafeTerminado]
    SET [FechaProduccion] = CAST([FechaProduccion] AS date),
        [FechaEnvasado] = CAST([FechaEnvasado] AS date),
        [FechaVencimiento] = CAST([FechaVencimiento] AS date);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    ALTER TABLE [Inventario].[LotesCafeTerminado] DROP CONSTRAINT [CK_Inventario_LotesCafeTerminado_Fechas];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    UPDATE [Compras].[MovimientosInventarioCompraCafe]
    SET [FechaMovimiento] = DATEADD(hour, 5, [FechaMovimiento])
    WHERE [FechaMovimiento] = CAST(CAST([FechaMovimiento] AS date) AS datetime2(7));

    UPDATE [Inventario].[MovimientosLoteCafe]
    SET [FechaMovimiento] = DATEADD(hour, 5, [FechaMovimiento])
    WHERE [FechaMovimiento] = CAST(CAST([FechaMovimiento] AS date) AS datetime2(7));
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var14 nvarchar(max);
    SELECT @var14 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Ventas].[Ventas]') AND [c].[name] = N'CreadoEn');
    IF @var14 IS NOT NULL EXEC(N'ALTER TABLE [Ventas].[Ventas] DROP CONSTRAINT ' + @var14 + ';');
    ALTER TABLE [Ventas].[Ventas] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var15 nvarchar(max);
    SELECT @var15 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Ventas].[VentaDetalles]') AND [c].[name] = N'CreadoEn');
    IF @var15 IS NOT NULL EXEC(N'ALTER TABLE [Ventas].[VentaDetalles] DROP CONSTRAINT ' + @var15 + ';');
    ALTER TABLE [Ventas].[VentaDetalles] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var16 nvarchar(max);
    SELECT @var16 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Ventas].[Vendedores]') AND [c].[name] = N'CreadoEn');
    IF @var16 IS NOT NULL EXEC(N'ALTER TABLE [Ventas].[Vendedores] DROP CONSTRAINT ' + @var16 + ';');
    ALTER TABLE [Ventas].[Vendedores] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var17 nvarchar(max);
    SELECT @var17 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Compras].[VariedadesCafe]') AND [c].[name] = N'CreadoEn');
    IF @var17 IS NOT NULL EXEC(N'ALTER TABLE [Compras].[VariedadesCafe] DROP CONSTRAINT ' + @var17 + ';');
    ALTER TABLE [Compras].[VariedadesCafe] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var18 nvarchar(max);
    SELECT @var18 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Seguridad].[Usuarios]') AND [c].[name] = N'CreadoEn');
    IF @var18 IS NOT NULL EXEC(N'ALTER TABLE [Seguridad].[Usuarios] DROP CONSTRAINT ' + @var18 + ';');
    ALTER TABLE [Seguridad].[Usuarios] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var19 nvarchar(max);
    SELECT @var19 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inventario].[TiposTuesteCafe]') AND [c].[name] = N'CreadoEn');
    IF @var19 IS NOT NULL EXEC(N'ALTER TABLE [Inventario].[TiposTuesteCafe] DROP CONSTRAINT ' + @var19 + ';');
    ALTER TABLE [Inventario].[TiposTuesteCafe] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var20 nvarchar(max);
    SELECT @var20 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Compras].[TiposCompraCafe]') AND [c].[name] = N'CreadoEn');
    IF @var20 IS NOT NULL EXEC(N'ALTER TABLE [Compras].[TiposCompraCafe] DROP CONSTRAINT ' + @var20 + ';');
    ALTER TABLE [Compras].[TiposCompraCafe] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var21 nvarchar(max);
    SELECT @var21 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inventario].[TiposCafe]') AND [c].[name] = N'CreadoEn');
    IF @var21 IS NOT NULL EXEC(N'ALTER TABLE [Inventario].[TiposCafe] DROP CONSTRAINT ' + @var21 + ';');
    ALTER TABLE [Inventario].[TiposCafe] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var22 nvarchar(max);
    SELECT @var22 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Compras].[SecadosCompraCafe]') AND [c].[name] = N'CreadoEn');
    IF @var22 IS NOT NULL EXEC(N'ALTER TABLE [Compras].[SecadosCompraCafe] DROP CONSTRAINT ' + @var22 + ';');
    ALTER TABLE [Compras].[SecadosCompraCafe] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var23 nvarchar(max);
    SELECT @var23 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Ventas].[ReglasComision]') AND [c].[name] = N'CreadoEn');
    IF @var23 IS NOT NULL EXEC(N'ALTER TABLE [Ventas].[ReglasComision] DROP CONSTRAINT ' + @var23 + ';');
    ALTER TABLE [Ventas].[ReglasComision] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var24 nvarchar(max);
    SELECT @var24 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Web].[RecursosMultimedia]') AND [c].[name] = N'CreadoEn');
    IF @var24 IS NOT NULL EXEC(N'ALTER TABLE [Web].[RecursosMultimedia] DROP CONSTRAINT ' + @var24 + ';');
    ALTER TABLE [Web].[RecursosMultimedia] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var25 nvarchar(max);
    SELECT @var25 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Web].[ProductosPublicoVariantes]') AND [c].[name] = N'CreadoEn');
    IF @var25 IS NOT NULL EXEC(N'ALTER TABLE [Web].[ProductosPublicoVariantes] DROP CONSTRAINT ' + @var25 + ';');
    ALTER TABLE [Web].[ProductosPublicoVariantes] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var26 nvarchar(max);
    SELECT @var26 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Web].[ProductosPublicos]') AND [c].[name] = N'CreadoEn');
    IF @var26 IS NOT NULL EXEC(N'ALTER TABLE [Web].[ProductosPublicos] DROP CONSTRAINT ' + @var26 + ';');
    ALTER TABLE [Web].[ProductosPublicos] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var27 nvarchar(max);
    SELECT @var27 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inventario].[PresentacionesCafe]') AND [c].[name] = N'CreadoEn');
    IF @var27 IS NOT NULL EXEC(N'ALTER TABLE [Inventario].[PresentacionesCafe] DROP CONSTRAINT ' + @var27 + ';');
    ALTER TABLE [Inventario].[PresentacionesCafe] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var28 nvarchar(max);
    SELECT @var28 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Ventas].[PreciosVenta]') AND [c].[name] = N'CreadoEn');
    IF @var28 IS NOT NULL EXEC(N'ALTER TABLE [Ventas].[PreciosVenta] DROP CONSTRAINT ' + @var28 + ';');
    ALTER TABLE [Ventas].[PreciosVenta] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var29 nvarchar(max);
    SELECT @var29 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Web].[PedidosPublicosItems]') AND [c].[name] = N'CreadoEn');
    IF @var29 IS NOT NULL EXEC(N'ALTER TABLE [Web].[PedidosPublicosItems] DROP CONSTRAINT ' + @var29 + ';');
    ALTER TABLE [Web].[PedidosPublicosItems] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var30 nvarchar(max);
    SELECT @var30 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Web].[PedidosPublicosEventos]') AND [c].[name] = N'CreadoEn');
    IF @var30 IS NOT NULL EXEC(N'ALTER TABLE [Web].[PedidosPublicosEventos] DROP CONSTRAINT ' + @var30 + ';');
    ALTER TABLE [Web].[PedidosPublicosEventos] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var31 nvarchar(max);
    SELECT @var31 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Web].[PedidosPublicos]') AND [c].[name] = N'CreadoEn');
    IF @var31 IS NOT NULL EXEC(N'ALTER TABLE [Web].[PedidosPublicos] DROP CONSTRAINT ' + @var31 + ';');
    ALTER TABLE [Web].[PedidosPublicos] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var32 nvarchar(max);
    SELECT @var32 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Costos].[ParametrosCosteo]') AND [c].[name] = N'CreadoEn');
    IF @var32 IS NOT NULL EXEC(N'ALTER TABLE [Costos].[ParametrosCosteo] DROP CONSTRAINT ' + @var32 + ';');
    ALTER TABLE [Costos].[ParametrosCosteo] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var33 nvarchar(max);
    SELECT @var33 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Ventas].[PagosVenta]') AND [c].[name] = N'FechaPago');
    IF @var33 IS NOT NULL EXEC(N'ALTER TABLE [Ventas].[PagosVenta] DROP CONSTRAINT ' + @var33 + ';');
    ALTER TABLE [Ventas].[PagosVenta] ALTER COLUMN [FechaPago] date NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var34 nvarchar(max);
    SELECT @var34 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Ventas].[PagosVenta]') AND [c].[name] = N'CreadoEn');
    IF @var34 IS NOT NULL EXEC(N'ALTER TABLE [Ventas].[PagosVenta] DROP CONSTRAINT ' + @var34 + ';');
    ALTER TABLE [Ventas].[PagosVenta] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var35 nvarchar(max);
    SELECT @var35 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inventario].[MovimientosLoteCafe]') AND [c].[name] = N'FechaMovimiento');
    IF @var35 IS NOT NULL EXEC(N'ALTER TABLE [Inventario].[MovimientosLoteCafe] DROP CONSTRAINT ' + @var35 + ';');
    ALTER TABLE [Inventario].[MovimientosLoteCafe] ADD DEFAULT (sysutcdatetime()) FOR [FechaMovimiento];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var36 nvarchar(max);
    SELECT @var36 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inventario].[MovimientosLoteCafe]') AND [c].[name] = N'CreadoEn');
    IF @var36 IS NOT NULL EXEC(N'ALTER TABLE [Inventario].[MovimientosLoteCafe] DROP CONSTRAINT ' + @var36 + ';');
    ALTER TABLE [Inventario].[MovimientosLoteCafe] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var37 nvarchar(max);
    SELECT @var37 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Compras].[MovimientosInventarioCompraCafe]') AND [c].[name] = N'FechaMovimiento');
    IF @var37 IS NOT NULL EXEC(N'ALTER TABLE [Compras].[MovimientosInventarioCompraCafe] DROP CONSTRAINT ' + @var37 + ';');
    ALTER TABLE [Compras].[MovimientosInventarioCompraCafe] ADD DEFAULT (sysutcdatetime()) FOR [FechaMovimiento];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var38 nvarchar(max);
    SELECT @var38 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Compras].[MovimientosInventarioCompraCafe]') AND [c].[name] = N'CreadoEn');
    IF @var38 IS NOT NULL EXEC(N'ALTER TABLE [Compras].[MovimientosInventarioCompraCafe] DROP CONSTRAINT ' + @var38 + ';');
    ALTER TABLE [Compras].[MovimientosInventarioCompraCafe] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var39 nvarchar(max);
    SELECT @var39 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inventario].[LotesCafeTerminado]') AND [c].[name] = N'FechaVencimiento');
    IF @var39 IS NOT NULL EXEC(N'ALTER TABLE [Inventario].[LotesCafeTerminado] DROP CONSTRAINT ' + @var39 + ';');
    ALTER TABLE [Inventario].[LotesCafeTerminado] ALTER COLUMN [FechaVencimiento] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DROP INDEX [IX_Inventario_LotesCafeTerminado_Estado_FechaProduccion] ON [Inventario].[LotesCafeTerminado];
    DECLARE @var40 nvarchar(max);
    SELECT @var40 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inventario].[LotesCafeTerminado]') AND [c].[name] = N'FechaProduccion');
    IF @var40 IS NOT NULL EXEC(N'ALTER TABLE [Inventario].[LotesCafeTerminado] DROP CONSTRAINT ' + @var40 + ';');
    ALTER TABLE [Inventario].[LotesCafeTerminado] ALTER COLUMN [FechaProduccion] date NOT NULL;
    CREATE INDEX [IX_Inventario_LotesCafeTerminado_Estado_FechaProduccion] ON [Inventario].[LotesCafeTerminado] ([Estado], [FechaProduccion]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var41 nvarchar(max);
    SELECT @var41 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inventario].[LotesCafeTerminado]') AND [c].[name] = N'FechaEnvasado');
    IF @var41 IS NOT NULL EXEC(N'ALTER TABLE [Inventario].[LotesCafeTerminado] DROP CONSTRAINT ' + @var41 + ';');
    ALTER TABLE [Inventario].[LotesCafeTerminado] ALTER COLUMN [FechaEnvasado] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var42 nvarchar(max);
    SELECT @var42 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inventario].[LotesCafeTerminado]') AND [c].[name] = N'CreadoEn');
    IF @var42 IS NOT NULL EXEC(N'ALTER TABLE [Inventario].[LotesCafeTerminado] DROP CONSTRAINT ' + @var42 + ';');
    ALTER TABLE [Inventario].[LotesCafeTerminado] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var43 nvarchar(max);
    SELECT @var43 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Inventario].[LotesCafeExistencias]') AND [c].[name] = N'CreadoEn');
    IF @var43 IS NOT NULL EXEC(N'ALTER TABLE [Inventario].[LotesCafeExistencias] DROP CONSTRAINT ' + @var43 + ';');
    ALTER TABLE [Inventario].[LotesCafeExistencias] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var44 nvarchar(max);
    SELECT @var44 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Seguridad].[InvitacionesUsuarios]') AND [c].[name] = N'CreadoEn');
    IF @var44 IS NOT NULL EXEC(N'ALTER TABLE [Seguridad].[InvitacionesUsuarios] DROP CONSTRAINT ' + @var44 + ';');
    ALTER TABLE [Seguridad].[InvitacionesUsuarios] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var45 nvarchar(max);
    SELECT @var45 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Compras].[InventarioCompraCafe]') AND [c].[name] = N'CreadoEn');
    IF @var45 IS NOT NULL EXEC(N'ALTER TABLE [Compras].[InventarioCompraCafe] DROP CONSTRAINT ' + @var45 + ';');
    ALTER TABLE [Compras].[InventarioCompraCafe] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var46 nvarchar(max);
    SELECT @var46 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Compras].[EventosCompraCafe]') AND [c].[name] = N'CreadoEn');
    IF @var46 IS NOT NULL EXEC(N'ALTER TABLE [Compras].[EventosCompraCafe] DROP CONSTRAINT ' + @var46 + ';');
    ALTER TABLE [Compras].[EventosCompraCafe] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var47 nvarchar(max);
    SELECT @var47 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Compras].[EdicionesConsumoLote]') AND [c].[name] = N'CreadoEn');
    IF @var47 IS NOT NULL EXEC(N'ALTER TABLE [Compras].[EdicionesConsumoLote] DROP CONSTRAINT ' + @var47 + ';');
    ALTER TABLE [Compras].[EdicionesConsumoLote] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var48 nvarchar(max);
    SELECT @var48 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Costos].[CostosLote]') AND [c].[name] = N'CreadoEn');
    IF @var48 IS NOT NULL EXEC(N'ALTER TABLE [Costos].[CostosLote] DROP CONSTRAINT ' + @var48 + ';');
    ALTER TABLE [Costos].[CostosLote] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var49 nvarchar(max);
    SELECT @var49 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Compras].[ComprasCafe]') AND [c].[name] = N'CreadoEn');
    IF @var49 IS NOT NULL EXEC(N'ALTER TABLE [Compras].[ComprasCafe] DROP CONSTRAINT ' + @var49 + ';');
    ALTER TABLE [Compras].[ComprasCafe] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var50 nvarchar(max);
    SELECT @var50 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Ventas].[ComisionesVenta]') AND [c].[name] = N'CreadoEn');
    IF @var50 IS NOT NULL EXEC(N'ALTER TABLE [Ventas].[ComisionesVenta] DROP CONSTRAINT ' + @var50 + ';');
    ALTER TABLE [Ventas].[ComisionesVenta] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var51 nvarchar(max);
    SELECT @var51 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Ventas].[Clientes]') AND [c].[name] = N'CreadoEn');
    IF @var51 IS NOT NULL EXEC(N'ALTER TABLE [Ventas].[Clientes] DROP CONSTRAINT ' + @var51 + ';');
    ALTER TABLE [Ventas].[Clientes] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var52 nvarchar(max);
    SELECT @var52 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Compras].[Caficultores]') AND [c].[name] = N'CreadoEn');
    IF @var52 IS NOT NULL EXEC(N'ALTER TABLE [Compras].[Caficultores] DROP CONSTRAINT ' + @var52 + ';');
    ALTER TABLE [Compras].[Caficultores] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var53 nvarchar(max);
    SELECT @var53 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Web].[ArticulosHistoria]') AND [c].[name] = N'CreadoEn');
    IF @var53 IS NOT NULL EXEC(N'ALTER TABLE [Web].[ArticulosHistoria] DROP CONSTRAINT ' + @var53 + ';');
    ALTER TABLE [Web].[ArticulosHistoria] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var54 nvarchar(max);
    SELECT @var54 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Web].[AjustesSitio]') AND [c].[name] = N'CreadoEn');
    IF @var54 IS NOT NULL EXEC(N'ALTER TABLE [Web].[AjustesSitio] DROP CONSTRAINT ' + @var54 + ';');
    ALTER TABLE [Web].[AjustesSitio] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    DECLARE @var55 nvarchar(max);
    SELECT @var55 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Costos].[AjustesCostoVenta]') AND [c].[name] = N'CreadoEn');
    IF @var55 IS NOT NULL EXEC(N'ALTER TABLE [Costos].[AjustesCostoVenta] DROP CONSTRAINT ' + @var55 + ';');
    ALTER TABLE [Costos].[AjustesCostoVenta] ADD DEFAULT (sysutcdatetime()) FOR [CreadoEn];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    ALTER TABLE [Inventario].[LotesCafeTerminado] ADD CONSTRAINT [CK_Inventario_LotesCafeTerminado_Fechas] CHECK ([FechaVencimiento] IS NULL OR [FechaVencimiento] >= [FechaProduccion]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228004635_SepararInstantesUtcYFechasNegocio'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261228004635_SepararInstantesUtcYFechasNegocio', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229171637_AgregarAnulacionPagosVenta'
)
BEGIN
    ALTER TABLE [Ventas].[PagosVenta] ADD [AnuladoEn] datetime2(7) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229171637_AgregarAnulacionPagosVenta'
)
BEGIN
    ALTER TABLE [Ventas].[PagosVenta] ADD [AnuladoPorUsuarioId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229171637_AgregarAnulacionPagosVenta'
)
BEGIN
    ALTER TABLE [Ventas].[PagosVenta] ADD [MotivoAnulacion] nvarchar(250) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229171637_AgregarAnulacionPagosVenta'
)
BEGIN
    CREATE INDEX [IX_PagosVenta_AnuladoPorUsuarioId] ON [Ventas].[PagosVenta] ([AnuladoPorUsuarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229171637_AgregarAnulacionPagosVenta'
)
BEGIN
    ALTER TABLE [Ventas].[PagosVenta] ADD CONSTRAINT [FK_PagosVenta_Usuarios_AnuladoPorUsuarioId] FOREIGN KEY ([AnuladoPorUsuarioId]) REFERENCES [Seguridad].[Usuarios] ([UsuarioId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229171637_AgregarAnulacionPagosVenta'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261229171637_AgregarAnulacionPagosVenta', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229180313_AgregarDescuentoVentaDetalle'
)
BEGIN
    ALTER TABLE [Ventas].[VentaDetalles] ADD [DescuentoMonto] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229180313_AgregarDescuentoVentaDetalle'
)
BEGIN
    ALTER TABLE [Ventas].[VentaDetalles] ADD [DescuentoPorcentaje] decimal(9,4) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229180313_AgregarDescuentoVentaDetalle'
)
BEGIN
    EXEC(N'ALTER TABLE [Ventas].[VentaDetalles] ADD CONSTRAINT [CK_Ventas_VentaDetalles_DescuentoMontoNoNegativo] CHECK ([DescuentoMonto] >= 0);');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229180313_AgregarDescuentoVentaDetalle'
)
BEGIN
    EXEC(N'ALTER TABLE [Ventas].[VentaDetalles] ADD CONSTRAINT [CK_Ventas_VentaDetalles_DescuentoMontoMenorSubtotal] CHECK ([DescuentoMonto] = 0 OR [DescuentoMonto] < [Subtotal]);');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229180313_AgregarDescuentoVentaDetalle'
)
BEGIN
    EXEC(N'ALTER TABLE [Ventas].[VentaDetalles] ADD CONSTRAINT [CK_Ventas_VentaDetalles_DescuentoPorcentaje] CHECK ([DescuentoPorcentaje] IS NULL OR ([DescuentoPorcentaje] > 0 AND [DescuentoPorcentaje] < 100));');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229180313_AgregarDescuentoVentaDetalle'
)
BEGIN
    EXEC(N'ALTER TABLE [Ventas].[VentaDetalles] ADD CONSTRAINT [CK_Ventas_VentaDetalles_DescuentoObsequio] CHECK ([EsObsequio] = 0 OR [DescuentoMonto] = 0);');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229180313_AgregarDescuentoVentaDetalle'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261229180313_AgregarDescuentoVentaDetalle', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229200000_CorregirFechasVentaDiciembre2026'
)
BEGIN
    SET NOCOUNT ON;

    DECLARE @StartedTran bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
    IF @StartedTran = 1
        BEGIN TRANSACTION;
    ELSE
        SAVE TRANSACTION CorreccionFechasVenta20261229;

    BEGIN TRY
        DECLARE @Migracion nvarchar(150) = N'20261229200000_CorregirFechasVentaDiciembre2026';
        DECLARE @VentasEsperadas int = 237;
        DECLARE @Ahora datetime2(7) = SYSUTCDATETIME();
        DECLARE @VentasSeleccionadas int;
        DECLARE @VentasSinLote int;
        DECLARE @VentasConMultiplesLotes int;
        DECLARE @VentasConDetalleSinLote int;
        DECLARE @PagosEsperados int;
        DECLARE @MovimientosEsperados int;
        DECLARE @LoteCorreccion uniqueidentifier = NEWID();
        DECLARE @CorreccionId int;

        IF OBJECT_ID(N'tempdb..#VentasCorreccion', N'U') IS NOT NULL
            DROP TABLE #VentasCorreccion;

        CREATE TABLE #VentasCorreccion
        (
            VentaId int NOT NULL PRIMARY KEY,
            NumeroVenta int NOT NULL,
            FechaVentaAnterior datetime2(7) NOT NULL,
            ActualizadoEnAnterior datetime2(7) NULL,
            FechaProduccion date NULL,
            FechaMinima datetime2(7) NULL,
            FechaMaxima datetime2(7) NULL,
            TotalMicros bigint NULL,
            OffsetMicros bigint NULL,
            FechaVentaNueva datetime2(7) NULL,
            FechaPagoNueva date NULL
        );

        INSERT INTO #VentasCorreccion
            (VentaId, NumeroVenta, FechaVentaAnterior, ActualizadoEnAnterior)
        SELECT
            v.[VentaId],
            v.[NumeroVenta],
            v.[FechaVenta],
            v.[ActualizadoEn]
        FROM [Ventas].[Ventas] AS v WITH (UPDLOCK, HOLDLOCK)
        WHERE v.[Estado] = 1
          AND v.[FechaVenta] >= CONVERT(datetime2(7), '2026-12-27T05:00:00', 126)
          AND v.[FechaVenta] < CONVERT(datetime2(7), '2026-12-29T05:00:00', 126)
          AND v.[CreadoEn] < CONVERT(datetime2(7), '2026-12-29T05:00:00', 126);

        SET @VentasSeleccionadas = @@ROWCOUNT;

        IF @VentasSeleccionadas <> 0 AND @VentasSeleccionadas <> @VentasEsperadas
            BEGIN
                THROW 52001, N'La corrección de fechas de venta esperaba exactamente 237 ventas activas de negocio 27/28-dic-2026 registradas antes del 29-dic-2026 00:00 Bogotá.', 1;
            END;

        SELECT @VentasSinLote = COUNT(*)
        FROM #VentasCorreccion AS s
        WHERE NOT EXISTS
        (
            SELECT 1
            FROM [Ventas].[VentaDetalles] AS d
            WHERE d.[VentaId] = s.[VentaId]
              AND d.[LoteCafeId] IS NOT NULL
        );

        SELECT @VentasConMultiplesLotes = COUNT(*)
        FROM #VentasCorreccion AS s
        WHERE
        (
            SELECT COUNT(DISTINCT d.[LoteCafeId])
            FROM [Ventas].[VentaDetalles] AS d
            WHERE d.[VentaId] = s.[VentaId]
              AND d.[LoteCafeId] IS NOT NULL
        ) > 1;

        SELECT @VentasConDetalleSinLote = COUNT(*)
        FROM #VentasCorreccion AS s
        WHERE EXISTS
        (
            SELECT 1
            FROM [Ventas].[VentaDetalles] AS d
            WHERE d.[VentaId] = s.[VentaId]
              AND d.[LoteCafeId] IS NULL
        );

        IF @VentasSinLote > 0
           OR @VentasConMultiplesLotes > 0
           OR @VentasConDetalleSinLote > 0
            BEGIN
                THROW 52002, N'Cada venta seleccionada debe tener exactamente un lote asociado en sus detalles; hay ventas sin lote o con más de un lote.', 1;
            END;

        UPDATE s
        SET
            s.[FechaProduccion] = l.[FechaProduccion]
        FROM #VentasCorreccion AS s
        INNER JOIN
        (
            SELECT
                d.[VentaId],
                MIN(d.[LoteCafeId]) AS [LoteCafeId]
            FROM [Ventas].[VentaDetalles] AS d
            WHERE d.[LoteCafeId] IS NOT NULL
            GROUP BY d.[VentaId]
        ) AS loteVenta
            ON loteVenta.[VentaId] = s.[VentaId]
        INNER JOIN [Inventario].[LotesCafeTerminado] AS l
            ON l.[LoteCafeId] = loteVenta.[LoteCafeId];

        IF @@ROWCOUNT <> @VentasSeleccionadas
            BEGIN
                THROW 52003, N'No se pudo resolver el lote y la fecha de producción de todas las ventas seleccionadas.', 1;
            END;

        UPDATE #VentasCorreccion
        SET [FechaMinima] = DATEADD(hour, 5, CAST([FechaProduccion] AS datetime2(7)));

        UPDATE #VentasCorreccion
        SET
            [FechaMaxima] =
                CASE
                    WHEN DATEADD(month, 1, [FechaMinima]) < @Ahora
                        THEN DATEADD(month, 1, [FechaMinima])
                    ELSE @Ahora
                END;

        UPDATE #VentasCorreccion
        SET [TotalMicros] = DATEDIFF_BIG(microsecond, [FechaMinima], [FechaMaxima]);

        IF EXISTS
        (
            SELECT 1
            FROM #VentasCorreccion
            WHERE [TotalMicros] IS NULL OR [TotalMicros] < 0
        )
            BEGIN
                THROW 52004, N'El rango de fechas aleatorias de al menos una venta es inválido: la fecha mínima supera el instante actual.', 1;
            END;

        UPDATE #VentasCorreccion
        SET [OffsetMicros] = CAST(
            FLOOR(
                RAND(CHECKSUM(NEWID())) *
                (CAST([TotalMicros] AS float) + 1.0)) AS bigint);

        UPDATE #VentasCorreccion
        SET [FechaVentaNueva] = DATEADD(
            microsecond,
            CAST([OffsetMicros] % 1000000 AS int),
            DATEADD(
                second,
                CAST([OffsetMicros] / 1000000 AS int),
                [FechaMinima]));

        UPDATE #VentasCorreccion
        SET [FechaPagoNueva] = CAST(
            DATEADD(hour, -5, [FechaVentaNueva]) AS date);

        IF EXISTS
        (
            SELECT 1
            FROM #VentasCorreccion
            WHERE [FechaVentaNueva] IS NULL
               OR [FechaVentaNueva] < [FechaMinima]
               OR [FechaVentaNueva] > [FechaMaxima]
               OR [FechaVentaNueva] > @Ahora
        )
            BEGIN
                THROW 52005, N'La fecha aleatoria asignada quedó fuera del rango permitido o superó el instante actual.', 1;
            END;

        SELECT @PagosEsperados = COUNT(*)
        FROM [Ventas].[PagosVenta] AS p
        INNER JOIN #VentasCorreccion AS s
            ON s.[VentaId] = p.[VentaId];

        SELECT @MovimientosEsperados = COUNT(*)
        FROM [Inventario].[MovimientosLoteCafe] AS m
        INNER JOIN #VentasCorreccion AS s
            ON m.[Referencia] = N'VENTA-' + CAST(s.[NumeroVenta] AS nvarchar(20))
        WHERE m.[OrigenMovimiento] = 2
          AND m.[TipoMovimiento] = 2;

        IF OBJECT_ID(N'[Ventas].[CorreccionesFechaVenta]', N'U') IS NULL
        BEGIN
            CREATE TABLE [Ventas].[CorreccionesFechaVenta]
            (
                [CorreccionFechaVentaId] int IDENTITY(1, 1) NOT NULL,
                [LoteCorreccion] uniqueidentifier NOT NULL,
                [Migracion] nvarchar(150) NOT NULL,
                [EjecutadoEnUtc] datetime2(7) NOT NULL,
                [RevertidoEnUtc] datetime2(7) NULL,
                [VentasActualizadas] int NOT NULL,
                [PagosActualizados] int NOT NULL,
                [MovimientosActualizados] int NOT NULL,
                CONSTRAINT [PK_Ventas_CorreccionesFechaVenta]
                    PRIMARY KEY ([CorreccionFechaVentaId]),
                CONSTRAINT [UQ_Ventas_CorreccionesFechaVenta_Lote]
                    UNIQUE ([LoteCorreccion])
            );
        END;

        IF OBJECT_ID(N'[Ventas].[CorreccionesFechaVentaVentas]', N'U') IS NULL
        BEGIN
            CREATE TABLE [Ventas].[CorreccionesFechaVentaVentas]
            (
                [CorreccionFechaVentaVentaId] bigint IDENTITY(1, 1) NOT NULL,
                [CorreccionFechaVentaId] int NOT NULL,
                [LoteCorreccion] uniqueidentifier NOT NULL,
                [VentaId] int NOT NULL,
                [FechaVentaAnterior] datetime2(7) NOT NULL,
                [FechaVentaNueva] datetime2(7) NOT NULL,
                [ActualizadoEnAnterior] datetime2(7) NULL,
                [ActualizadoEnNuevo] datetime2(7) NOT NULL,
                CONSTRAINT [PK_Ventas_CorreccionesFechaVentaVentas]
                    PRIMARY KEY ([CorreccionFechaVentaVentaId]),
                CONSTRAINT [FK_Ventas_CorreccionesFechaVentaVentas_Correccion]
                    FOREIGN KEY ([CorreccionFechaVentaId])
                    REFERENCES [Ventas].[CorreccionesFechaVenta] ([CorreccionFechaVentaId])
            );

            CREATE INDEX [IX_Ventas_CorreccionesFechaVentaVentas_Correccion]
                ON [Ventas].[CorreccionesFechaVentaVentas] ([CorreccionFechaVentaId]);
        END;

        IF OBJECT_ID(N'[Ventas].[CorreccionesFechaVentaPagos]', N'U') IS NULL
        BEGIN
            CREATE TABLE [Ventas].[CorreccionesFechaVentaPagos]
            (
                [CorreccionFechaVentaPagoId] bigint IDENTITY(1, 1) NOT NULL,
                [CorreccionFechaVentaId] int NOT NULL,
                [LoteCorreccion] uniqueidentifier NOT NULL,
                [PagoVentaId] int NOT NULL,
                [VentaId] int NOT NULL,
                [FechaPagoAnterior] date NOT NULL,
                [FechaPagoNueva] date NOT NULL,
                CONSTRAINT [PK_Ventas_CorreccionesFechaVentaPagos]
                    PRIMARY KEY ([CorreccionFechaVentaPagoId]),
                CONSTRAINT [FK_Ventas_CorreccionesFechaVentaPagos_Correccion]
                    FOREIGN KEY ([CorreccionFechaVentaId])
                    REFERENCES [Ventas].[CorreccionesFechaVenta] ([CorreccionFechaVentaId])
            );

            CREATE INDEX [IX_Ventas_CorreccionesFechaVentaPagos_Correccion]
                ON [Ventas].[CorreccionesFechaVentaPagos] ([CorreccionFechaVentaId]);
        END;

        IF OBJECT_ID(N'[Ventas].[CorreccionesFechaVentaMovimientos]', N'U') IS NULL
        BEGIN
            CREATE TABLE [Ventas].[CorreccionesFechaVentaMovimientos]
            (
                [CorreccionFechaVentaMovimientoId] bigint IDENTITY(1, 1) NOT NULL,
                [CorreccionFechaVentaId] int NOT NULL,
                [LoteCorreccion] uniqueidentifier NOT NULL,
                [MovimientoLoteCafeId] int NOT NULL,
                [VentaId] int NOT NULL,
                [Referencia] nvarchar(100) NULL,
                [FechaMovimientoAnterior] datetime2(7) NOT NULL,
                [FechaMovimientoNueva] datetime2(7) NOT NULL,
                CONSTRAINT [PK_Ventas_CorreccionesFechaVentaMovimientos]
                    PRIMARY KEY ([CorreccionFechaVentaMovimientoId]),
                CONSTRAINT [FK_Ventas_CorreccionesFechaVentaMovimientos_Correccion]
                    FOREIGN KEY ([CorreccionFechaVentaId])
                    REFERENCES [Ventas].[CorreccionesFechaVenta] ([CorreccionFechaVentaId])
            );

            CREATE INDEX [IX_Ventas_CorreccionesFechaVentaMovimientos_Correccion]
                ON [Ventas].[CorreccionesFechaVentaMovimientos] ([CorreccionFechaVentaId]);
        END;

        INSERT INTO [Ventas].[CorreccionesFechaVenta]
            (
                [LoteCorreccion],
                [Migracion],
                [EjecutadoEnUtc],
                [VentasActualizadas],
                [PagosActualizados],
                [MovimientosActualizados]
            )
        VALUES
            (
                @LoteCorreccion,
                @Migracion,
                @Ahora,
                @VentasSeleccionadas,
                @PagosEsperados,
                @MovimientosEsperados
            );

        SET @CorreccionId = CONVERT(int, SCOPE_IDENTITY());

        INSERT INTO [Ventas].[CorreccionesFechaVentaVentas]
            (
                [CorreccionFechaVentaId],
                [LoteCorreccion],
                [VentaId],
                [FechaVentaAnterior],
                [FechaVentaNueva],
                [ActualizadoEnAnterior],
                [ActualizadoEnNuevo]
            )
        SELECT
            @CorreccionId,
            @LoteCorreccion,
            s.[VentaId],
            s.[FechaVentaAnterior],
            s.[FechaVentaNueva],
            s.[ActualizadoEnAnterior],
            @Ahora
        FROM #VentasCorreccion AS s;

        IF @@ROWCOUNT <> @VentasSeleccionadas
            BEGIN
                THROW 52010, N'La auditoría de ventas no registró todas las filas esperadas.', 1;
            END;

        INSERT INTO [Ventas].[CorreccionesFechaVentaPagos]
            (
                [CorreccionFechaVentaId],
                [LoteCorreccion],
                [PagoVentaId],
                [VentaId],
                [FechaPagoAnterior],
                [FechaPagoNueva]
            )
        SELECT
            @CorreccionId,
            @LoteCorreccion,
            p.[PagoVentaId],
            p.[VentaId],
            p.[FechaPago],
            s.[FechaPagoNueva]
        FROM [Ventas].[PagosVenta] AS p WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN #VentasCorreccion AS s
            ON s.[VentaId] = p.[VentaId];

        IF @@ROWCOUNT <> @PagosEsperados
            BEGIN
                THROW 52011, N'La auditoría de pagos no registró todas las filas esperadas.', 1;
            END;

        INSERT INTO [Ventas].[CorreccionesFechaVentaMovimientos]
            (
                [CorreccionFechaVentaId],
                [LoteCorreccion],
                [MovimientoLoteCafeId],
                [VentaId],
                [Referencia],
                [FechaMovimientoAnterior],
                [FechaMovimientoNueva]
            )
        SELECT
            @CorreccionId,
            @LoteCorreccion,
            m.[MovimientoLoteCafeId],
            s.[VentaId],
            m.[Referencia],
            m.[FechaMovimiento],
            s.[FechaVentaNueva]
        FROM [Inventario].[MovimientosLoteCafe] AS m WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN #VentasCorreccion AS s
            ON m.[Referencia] = N'VENTA-' + CAST(s.[NumeroVenta] AS nvarchar(20))
        WHERE m.[OrigenMovimiento] = 2
          AND m.[TipoMovimiento] = 2;

        IF @@ROWCOUNT <> @MovimientosEsperados
            BEGIN
                THROW 52012, N'La auditoría de movimientos no registró todas las filas esperadas.', 1;
            END;

        UPDATE v
        SET
            v.[FechaVenta] = a.[FechaVentaNueva],
            v.[ActualizadoEn] = a.[ActualizadoEnNuevo]
        FROM [Ventas].[Ventas] AS v
        INNER JOIN [Ventas].[CorreccionesFechaVentaVentas] AS a
            ON a.[VentaId] = v.[VentaId]
           AND a.[CorreccionFechaVentaId] = @CorreccionId
        WHERE v.[FechaVenta] = a.[FechaVentaAnterior];

        IF @@ROWCOUNT <> @VentasSeleccionadas
            BEGIN
                THROW 52013, N'La actualización de fechas de ventas no afectó todas las filas esperadas.', 1;
            END;

        UPDATE p
        SET p.[FechaPago] = a.[FechaPagoNueva]
        FROM [Ventas].[PagosVenta] AS p
        INNER JOIN [Ventas].[CorreccionesFechaVentaPagos] AS a
            ON a.[PagoVentaId] = p.[PagoVentaId]
           AND a.[CorreccionFechaVentaId] = @CorreccionId
        WHERE p.[FechaPago] = a.[FechaPagoAnterior];

        IF @@ROWCOUNT <> @PagosEsperados
            BEGIN
                THROW 52014, N'La actualización de fechas de pagos no afectó todas las filas esperadas.', 1;
            END;

        UPDATE m
        SET m.[FechaMovimiento] = a.[FechaMovimientoNueva]
        FROM [Inventario].[MovimientosLoteCafe] AS m
        INNER JOIN [Ventas].[CorreccionesFechaVentaMovimientos] AS a
            ON a.[MovimientoLoteCafeId] = m.[MovimientoLoteCafeId]
           AND a.[CorreccionFechaVentaId] = @CorreccionId
        WHERE m.[OrigenMovimiento] = 2
          AND m.[TipoMovimiento] = 2
          AND m.[FechaMovimiento] = a.[FechaMovimientoAnterior];

        IF @@ROWCOUNT <> @MovimientosEsperados
            BEGIN
                THROW 52015, N'La actualización de fechas de movimientos no afectó todas las filas esperadas.', 1;
            END;

        DROP TABLE IF EXISTS #VentasCorreccion;

        IF @StartedTran = 1
            COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF OBJECT_ID(N'tempdb..#VentasCorreccion', N'U') IS NOT NULL
            DROP TABLE #VentasCorreccion;

        IF @StartedTran = 1
        BEGIN
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
        END
        ELSE IF @@TRANCOUNT > 0
        BEGIN
            BEGIN TRY
                ROLLBACK TRANSACTION CorreccionFechasVenta20261229;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0
                    ROLLBACK TRANSACTION;
            END CATCH;
        END;

        THROW;
    END CATCH;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229200000_CorregirFechasVentaDiciembre2026'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261229200000_CorregirFechasVentaDiciembre2026', N'10.0.15');
END;

COMMIT;
GO
