using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Entities.Web;
using ProyectoCafe.Infrastructure.Configuration.Web;

namespace ProyectoCafe.Infrastructure.Data;

/// <summary>
/// Contexto de datos del sistema. Persiste la seguridad (usuarios, roles y
/// permisos) y el inventario de café terminado por lotes.
/// </summary>
public sealed class ProyectoCafeDbContext(DbContextOptions<ProyectoCafeDbContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<UsuarioRol> UsuariosRoles => Set<UsuarioRol>();
    public DbSet<RolPermiso> RolesPermisos => Set<RolPermiso>();
    public DbSet<ExcepcionPermisoUsuario> ExcepcionesPermisosUsuario => Set<ExcepcionPermisoUsuario>();
    public DbSet<InvitacionUsuario> InvitacionesUsuarios => Set<InvitacionUsuario>();
    public DbSet<InvitacionUsuarioRol> InvitacionesUsuariosRoles => Set<InvitacionUsuarioRol>();
    public DbSet<InvitacionUsuarioPermiso> InvitacionesUsuariosPermisos => Set<InvitacionUsuarioPermiso>();
    public DbSet<AuditoriaAcceso> AuditoriaAccesos => Set<AuditoriaAcceso>();
    public DbSet<PermisoCatalogo> PermisosCatalogo => Set<PermisoCatalogo>();

    public DbSet<PresentacionCafe> PresentacionesCafe => Set<PresentacionCafe>();
    public DbSet<TipoCafe> TiposCafe => Set<TipoCafe>();

    public DbSet<VariedadCafe> VariedadesCafe => Set<VariedadCafe>();

    public DbSet<TipoTuesteCafe> TiposTuesteCafe => Set<TipoTuesteCafe>();

    public DbSet<LoteCafeTerminado> LotesCafeTerminado => Set<LoteCafeTerminado>();
    public DbSet<LoteCafeExistencia> LotesCafeExistencias => Set<LoteCafeExistencia>();
    public DbSet<MovimientoLoteCafe> MovimientosLoteCafe => Set<MovimientoLoteCafe>();

    public DbSet<PrecioVenta> PreciosVenta => Set<PrecioVenta>();

    public DbSet<Cliente> Clientes => Set<Cliente>();

    public DbSet<Venta> Ventas => Set<Venta>();

    public DbSet<VentaDetalle> VentaDetalles => Set<VentaDetalle>();

    public DbSet<PagoVenta> PagosVenta => Set<PagoVenta>();

    public DbSet<Vendedor> Vendedores => Set<Vendedor>();

    public DbSet<ReglaComision> ReglasComision => Set<ReglaComision>();

    public DbSet<ComisionVenta> ComisionesVenta => Set<ComisionVenta>();

    public DbSet<Caficultor> Caficultores => Set<Caficultor>();

    public DbSet<TipoCompraCafe> TiposCompraCafe => Set<TipoCompraCafe>();

    public DbSet<CompraCafe> ComprasCafe => Set<CompraCafe>();

    public DbSet<CompraCafeIncentivo> ComprasCafeIncentivos => Set<CompraCafeIncentivo>();

    public DbSet<SecadoCompraCafe> SecadosCompraCafe => Set<SecadoCompraCafe>();

    public DbSet<InventarioCompraCafe> InventariosCompraCafe => Set<InventarioCompraCafe>();

    public DbSet<MovimientoInventarioCompraCafe> MovimientosInventarioCompraCafe =>
        Set<MovimientoInventarioCompraCafe>();

    public DbSet<EdicionConsumoLote> EdicionesConsumoLote => Set<EdicionConsumoLote>();

    public DbSet<EdicionConsumoLoteDetalle> EdicionesConsumoLoteDetalle =>
        Set<EdicionConsumoLoteDetalle>();

    public DbSet<CompraCafeEvento> EventosCompraCafe => Set<CompraCafeEvento>();

    public DbSet<ParametroCosteo> ParametrosCosteo => Set<ParametroCosteo>();

    public DbSet<CostoLote> CostosLote => Set<CostoLote>();

    public DbSet<CostoLoteMateriaPrimaDetalle> CostosLoteMateriaPrimaDetalle =>
        Set<CostoLoteMateriaPrimaDetalle>();

    public DbSet<AjusteCostoVenta> AjustesCostoVenta => Set<AjusteCostoVenta>();

    public DbSet<ProductoPublico> ProductosPublicos => Set<ProductoPublico>();
    public DbSet<ProductoPublicoVariante> ProductosPublicoVariantes => Set<ProductoPublicoVariante>();
    public DbSet<ArticuloHistoria> ArticulosHistoria => Set<ArticuloHistoria>();
    public DbSet<RecursoMultimedia> RecursosMultimedia => Set<RecursoMultimedia>();
    public DbSet<PedidoPublico> PedidosPublicos => Set<PedidoPublico>();
    public DbSet<PedidoPublicoItem> PedidosPublicosItems => Set<PedidoPublicoItem>();
    public DbSet<PedidoPublicoEvento> PedidosPublicosEventos => Set<PedidoPublicoEvento>();
    public DbSet<AjusteSitio> AjustesSitio => Set<AjusteSitio>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.ToTable("Usuarios", schema: "Seguridad");
            entity.HasKey(x => x.UsuarioId);

            entity.Property(x => x.UsuarioId)
                .ValueGeneratedOnAdd();

            entity.Property(x => x.Email)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.EmailNormalizado)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasIndex(x => x.EmailNormalizado)
                .IsUnique()
                .HasDatabaseName("UQ_Seguridad_Usuarios_EmailNormalizado");

            entity.Property(x => x.Nombre)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.PasswordHash)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(x => x.Estado)
                .HasDefaultValue(UsuarioEstado.PendienteActivacion)
                .IsRequired();

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.IntentosFallidosLogin)
                .HasDefaultValue(0)
                .IsRequired();
        });

        modelBuilder.Entity<Rol>(entity =>
        {
            entity.ToTable("Roles", schema: "Seguridad");
            entity.HasKey(x => x.RolId);

            entity.Property(x => x.RolId)
                .ValueGeneratedOnAdd();

            entity.Property(x => x.Nombre)
                .HasMaxLength(50)
                .IsRequired();

            entity.HasIndex(x => x.Nombre)
                .IsUnique()
                .HasDatabaseName("UQ_Seguridad_Roles_Nombre");

            entity.Property(x => x.Descripcion)
                .HasMaxLength(250);

            entity.Property(x => x.Estado)
                .HasDefaultValue(RolEstado.Activo)
                .IsRequired();

            entity.Property(x => x.EsPredefinido)
                .HasDefaultValue(false)
                .IsRequired();
        });

        modelBuilder.Entity<UsuarioRol>(entity =>
        {
            entity.ToTable("UsuariosRoles", schema: "Seguridad");
            entity.HasKey(x => new { x.UsuarioId, x.RolId });

            entity.HasOne(x => x.Usuario)
                .WithMany(u => u.UsuariosRoles)
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Rol)
                .WithMany(r => r.UsuariosRoles)
                .HasForeignKey(x => x.RolId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RolPermiso>(entity =>
        {
            entity.ToTable("RolesPermisos", schema: "Seguridad");
            entity.HasKey(x => new { x.RolId, x.Modulo, x.Accion });

            entity.Property(x => x.Modulo)
                .HasMaxLength(120)
                .IsRequired();

            entity.Property(x => x.Accion)
                .HasMaxLength(12)
                .IsRequired();

            entity.HasOne(x => x.Rol)
                .WithMany(r => r.Permisos)
                .HasForeignKey(x => x.RolId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ExcepcionPermisoUsuario>(entity =>
        {
            entity.ToTable("ExcepcionesPermisosUsuario", schema: "Seguridad");
            entity.HasKey(x => new { x.UsuarioId, x.Modulo, x.Accion });

            entity.Property(x => x.Modulo)
                .HasMaxLength(120)
                .IsRequired();

            entity.Property(x => x.Accion)
                .HasMaxLength(12)
                .IsRequired();

            entity.Property(x => x.Permitido)
                .IsRequired();

            entity.HasOne(x => x.Usuario)
                .WithMany(u => u.ExcepcionesPermisos)
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<InvitacionUsuario>(entity =>
        {
            entity.ToTable("InvitacionesUsuarios", schema: "Seguridad");
            entity.HasKey(x => x.InvitacionUsuarioId);

            entity.Property(x => x.InvitacionUsuarioId)
                .ValueGeneratedOnAdd();

            entity.Property(x => x.Email)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.EmailNormalizado)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasIndex(x => x.EmailNormalizado)
                .HasDatabaseName("IX_Seguridad_InvitacionesUsuarios_EmailNormalizado");

            entity.Property(x => x.Nombre)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.TokenHash)
                .HasMaxLength(64)
                .IsRequired();

            entity.HasIndex(x => x.TokenHash)
                .IsUnique()
                .HasDatabaseName("UQ_Seguridad_InvitacionesUsuarios_TokenHash");

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.ExpiraEn)
                .HasColumnType("datetime2(7)")
                .IsRequired();

            entity.Property(x => x.UsadoEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.CanceladaEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.UsuarioId);

            entity.HasOne(x => x.Usuario)
                .WithMany()
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(x => x.Roles)
                .WithOne(x => x.Invitacion)
                .HasForeignKey(x => x.InvitacionUsuarioId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(x => x.Permisos)
                .WithOne(x => x.Invitacion)
                .HasForeignKey(x => x.InvitacionUsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<InvitacionUsuarioRol>(entity =>
        {
            entity.ToTable("InvitacionesUsuariosRoles", schema: "Seguridad");
            entity.HasKey(x => new { x.InvitacionUsuarioId, x.RolId });

            entity.HasOne(x => x.Rol)
                .WithMany()
                .HasForeignKey(x => x.RolId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<InvitacionUsuarioPermiso>(entity =>
        {
            entity.ToTable("InvitacionesUsuariosPermisos", schema: "Seguridad");
            entity.HasKey(x => new { x.InvitacionUsuarioId, x.Modulo, x.Accion });

            entity.Property(x => x.Modulo)
                .HasMaxLength(120)
                .IsRequired();

            entity.Property(x => x.Accion)
                .HasMaxLength(12)
                .IsRequired();

            entity.Property(x => x.Permitido)
                .IsRequired();
        });

        modelBuilder.Entity<AuditoriaAcceso>(entity =>
        {
            entity.ToTable("AuditoriaAccesos", schema: "Seguridad");
            entity.HasKey(x => x.AuditoriaAccesoId);

            entity.Property(x => x.AuditoriaAccesoId)
                .ValueGeneratedOnAdd();

            entity.Property(x => x.Accion)
                .HasMaxLength(60)
                .IsRequired();

            entity.Property(x => x.Entidad)
                .HasMaxLength(40)
                .IsRequired();

            entity.Property(x => x.EntidadId)
                .HasMaxLength(80);

            entity.Property(x => x.Resumen)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(x => x.DatosAntes);

            entity.Property(x => x.DatosDespues);

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.HasIndex(x => x.CreadoEn)
                .HasDatabaseName("IX_Seguridad_AuditoriaAccesos_CreadoEn");

            entity.HasOne<Usuario>()
                .WithMany()
                .HasForeignKey(x => x.ActorUsuarioId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<PermisoCatalogo>(entity =>
        {
            entity.ToTable("PermisosCatalogo", schema: "Seguridad");
            entity.HasKey(x => new { x.Modulo, x.Accion });

            entity.Property(x => x.Modulo)
                .HasMaxLength(120)
                .IsRequired();

            entity.Property(x => x.Accion)
                .HasMaxLength(12)
                .IsRequired();

            entity.Property(x => x.DetectadoEn)
                .HasColumnType("datetime2(7)")
                .IsRequired();

            entity.Property(x => x.RevisadoEn)
                .HasColumnType("datetime2(7)");
        });

        modelBuilder.Entity<PresentacionCafe>(entity =>
        {
            entity.ToTable("PresentacionesCafe", schema: "Inventario", table =>
            {
                table.HasCheckConstraint(
                    "CK_Inventario_PresentacionesCafe_PesoUnitarioGramos",
                    "[PesoUnitarioGramos] > 0");
            });
            entity.HasKey(x => x.PresentacionCafeId);

            entity.Property(x => x.PresentacionCafeId)
                .ValueGeneratedOnAdd();

            entity.Property(x => x.Codigo)
                .HasMaxLength(20)
                .IsRequired();

            entity.HasIndex(x => x.Codigo)
                .IsUnique()
                .HasDatabaseName("UQ_Inventario_PresentacionesCafe_Codigo");

            entity.Property(x => x.Nombre)
                .HasMaxLength(80)
                .IsRequired();

            entity.HasIndex(x => x.Nombre)
                .IsUnique()
                .HasDatabaseName("UQ_Inventario_PresentacionesCafe_Nombre");

            entity.Property(x => x.PesoUnitarioGramos)
                .IsRequired();

            entity.Property(x => x.Estado)
                .HasDefaultValue(EstadoCatalogoCafe.Activo)
                .IsRequired();

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.ActualizadoEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.RowVersion)
                .IsRowVersion();
        });

        modelBuilder.Entity<TipoCafe>(entity =>
        {
            entity.ToTable("TiposCafe", schema: "Inventario");
            entity.HasKey(x => x.TipoCafeId);

            entity.Property(x => x.TipoCafeId)
                .ValueGeneratedOnAdd();

            entity.Property(x => x.Codigo)
                .HasMaxLength(20)
                .IsRequired();

            entity.HasIndex(x => x.Codigo)
                .IsUnique()
                .HasDatabaseName("UQ_Inventario_TiposCafe_Codigo");

            entity.Property(x => x.Nombre)
                .HasMaxLength(80)
                .IsRequired();

            entity.HasIndex(x => x.Nombre)
                .IsUnique()
                .HasDatabaseName("UQ_Inventario_TiposCafe_Nombre");

            entity.Property(x => x.Estado)
                .HasDefaultValue(EstadoCatalogoCafe.Activo)
                .IsRequired();

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.ActualizadoEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.RowVersion)
                .IsRowVersion();
        });

        modelBuilder.Entity<VariedadCafe>(entity =>
        {
            entity.ToTable("VariedadesCafe", schema: "Compras");
            entity.HasKey(x => x.VariedadCafeId);

            entity.Property(x => x.VariedadCafeId)
                .ValueGeneratedOnAdd();

            entity.Property(x => x.Codigo)
                .HasMaxLength(20)
                .IsRequired();

            entity.HasIndex(x => x.Codigo)
                .IsUnique()
                .HasDatabaseName("UQ_Compras_VariedadesCafe_Codigo");

            entity.Property(x => x.Nombre)
                .HasMaxLength(80)
                .IsRequired();

            entity.HasIndex(x => x.Nombre)
                .IsUnique()
                .HasDatabaseName("UQ_Compras_VariedadesCafe_Nombre");

            entity.Property(x => x.Estado)
                .HasDefaultValue(EstadoCatalogoCafe.Activo)
                .IsRequired();

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.ActualizadoEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.RowVersion)
                .IsRowVersion();
        });

        modelBuilder.Entity<TipoTuesteCafe>(entity =>
        {
            entity.ToTable("TiposTuesteCafe", schema: "Inventario");
            entity.HasKey(x => x.TipoTuesteCafeId);

            entity.Property(x => x.TipoTuesteCafeId)
                .ValueGeneratedOnAdd();

            entity.Property(x => x.Codigo)
                .HasMaxLength(20)
                .IsRequired();

            entity.HasIndex(x => x.Codigo)
                .IsUnique()
                .HasDatabaseName("UQ_Inventario_TiposTuesteCafe_Codigo");

            entity.Property(x => x.Nombre)
                .HasMaxLength(80)
                .IsRequired();

            entity.HasIndex(x => x.Nombre)
                .IsUnique()
                .HasDatabaseName("UQ_Inventario_TiposTuesteCafe_Nombre");

            entity.Property(x => x.Estado)
                .HasDefaultValue(EstadoCatalogoCafe.Activo)
                .IsRequired();

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.ActualizadoEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.RowVersion)
                .IsRowVersion();
        });

        modelBuilder.Entity<LoteCafeTerminado>(entity =>
        {
            entity.ToTable("LotesCafeTerminado", schema: "Inventario", table =>
            {
                table.HasCheckConstraint(
                    "CK_Inventario_LotesCafeTerminado_Fechas",
                    "[FechaVencimiento] IS NULL OR [FechaVencimiento] >= [FechaProduccion]");
                table.HasCheckConstraint(
                    "CK_Inventario_LotesCafeTerminado_Pesos",
                    "([PesoMateriaPrimaKg] IS NULL OR [PesoMateriaPrimaKg] >= 0) AND ([PesoProducidoKg] IS NULL OR [PesoProducidoKg] >= 0)");
            });
            entity.HasKey(x => x.LoteCafeId);

            entity.Property(x => x.LoteCafeId)
                .ValueGeneratedOnAdd();

            entity.Property(x => x.CodigoLote)
                .HasMaxLength(50)
                .IsRequired();

            entity.HasIndex(x => x.CodigoLote)
                .IsUnique()
                .HasDatabaseName("UQ_Inventario_LotesCafeTerminado_CodigoLote");

            entity.Property(x => x.FechaProduccion)
                .HasColumnType("date")
                .IsRequired();

            entity.Property(x => x.FechaEnvasado)
                .HasColumnType("date");

            entity.Property(x => x.FechaVencimiento)
                .HasColumnType("date");

            entity.Property(x => x.Estado)
                .HasDefaultValue(EstadoLoteCafe.Activo)
                .IsRequired();

            entity.Property(x => x.Observacion)
                .HasMaxLength(250);

            entity.Property(x => x.EsMezcla)
                .HasDefaultValue(false)
                .IsRequired();

            entity.Property(x => x.PesoMateriaPrimaKg)
                .HasColumnType("decimal(18,3)");

            entity.Property(x => x.PesoProducidoKg)
                .HasColumnType("decimal(18,3)");

            entity.Property(x => x.TrazabilidadRegularizadaEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.ActualizadoEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => new { x.Estado, x.FechaProduccion })
                .HasDatabaseName("IX_Inventario_LotesCafeTerminado_Estado_FechaProduccion");

            entity.HasIndex(x => x.VariedadCafeId)
                .HasDatabaseName("IX_Inventario_LotesCafeTerminado_VariedadCafeId");

            entity.HasIndex(x => x.TipoTuesteCafeId)
                .HasDatabaseName("IX_Inventario_LotesCafeTerminado_TipoTuesteCafeId");

            entity.HasIndex(x => x.TipoCompraCafeId)
                .HasDatabaseName("IX_Inventario_LotesCafeTerminado_TipoCompraCafeId");

            entity.HasOne<VariedadCafe>()
                .WithMany()
                .HasForeignKey(x => x.VariedadCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<TipoTuesteCafe>()
                .WithMany()
                .HasForeignKey(x => x.TipoTuesteCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<TipoCompraCafe>()
                .WithMany()
                .HasForeignKey(x => x.TipoCompraCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Usuario>()
                .WithMany()
                .HasForeignKey(x => x.RegularizadoPorUsuarioId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LoteCafeExistencia>(entity =>
        {
            entity.ToTable("LotesCafeExistencias", schema: "Inventario", table =>
            {
                table.HasCheckConstraint(
                    "CK_Inventario_LotesCafeExistencias_CantidadPaquetes",
                    "[CantidadPaquetes] >= 0");
                table.HasCheckConstraint(
                    "CK_Inventario_LotesCafeExistencias_PesoUnitarioGramos",
                    "[PesoUnitarioGramos] > 0");
            });
            entity.HasKey(x => x.LoteCafeExistenciaId);

            entity.Property(x => x.LoteCafeExistenciaId)
                .ValueGeneratedOnAdd();

            entity.HasOne(x => x.LoteCafe)
                .WithMany(x => x.Existencias)
                .HasForeignKey(x => x.LoteCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.PresentacionCafe)
                .WithMany()
                .HasForeignKey(x => x.PresentacionCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.TipoCafe)
                .WithMany()
                .HasForeignKey(x => x.TipoCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new { x.LoteCafeId, x.PresentacionCafeId, x.TipoCafeId })
                .IsUnique()
                .HasDatabaseName("UQ_Inventario_LotesCafeExistencias_LotePresentacionTipo");

            entity.HasIndex(x => new { x.PresentacionCafeId, x.TipoCafeId })
                .HasDatabaseName("IX_Inventario_LotesCafeExistencias_PresentacionTipo");

            entity.Property(x => x.CantidadPaquetes)
                .HasDefaultValue(0)
                .IsRequired();

            entity.Property(x => x.PesoUnitarioGramos)
                .IsRequired();

            entity.Property(x => x.PesoNetoKg)
                .HasColumnType("decimal(18,3)")
                .HasComputedColumnSql(
                    "CAST((CAST([CantidadPaquetes] AS decimal(18,3)) * [PesoUnitarioGramos]) / 1000.0 AS decimal(18,3))",
                    stored: true)
                .ValueGeneratedOnAddOrUpdate();

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.ActualizadoEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.RowVersion)
                .IsRowVersion();
        });

        modelBuilder.Entity<MovimientoLoteCafe>(entity =>
        {
            entity.ToTable("MovimientosLoteCafe", schema: "Inventario", table =>
            {
                table.HasCheckConstraint(
                    "CK_Inventario_MovimientosLoteCafe_CantidadPaquetes",
                    "[CantidadPaquetes] > 0");
                table.HasCheckConstraint(
                    "CK_Inventario_MovimientosLoteCafe_PesoNetoKg",
                    "[PesoNetoKg] > 0");
            });
            entity.HasKey(x => x.MovimientoLoteCafeId);

            entity.Property(x => x.MovimientoLoteCafeId)
                .ValueGeneratedOnAdd();

            entity.HasOne(x => x.LoteCafeExistencia)
                .WithMany(x => x.Movimientos)
                .HasForeignKey(x => x.LoteCafeExistenciaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.TipoMovimiento)
                .IsRequired();

            entity.Property(x => x.OrigenMovimiento)
                .HasDefaultValue(OrigenMovimientoLoteCafe.Otro)
                .IsRequired();

            entity.Property(x => x.CantidadPaquetes)
                .IsRequired();

            entity.Property(x => x.PesoNetoKg)
                .HasColumnType("decimal(18,3)")
                .IsRequired();

            entity.Property(x => x.FechaMovimiento)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.Referencia)
                .HasMaxLength(100);

            entity.Property(x => x.Observacion)
                .HasMaxLength(250);

            entity.HasOne<Usuario>()
                .WithMany()
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.HasIndex(x => new { x.LoteCafeExistenciaId, x.FechaMovimiento })
                .HasDatabaseName("IX_Inventario_MovimientosLoteCafe_ExistenciaFecha");

            entity.HasIndex(x => new { x.LoteCafeExistenciaId, x.OrigenMovimiento })
                .HasDatabaseName("IX_Inventario_MovimientosLoteCafe_ExistenciaOrigen");
        });

        modelBuilder.Entity<PrecioVenta>(entity =>
        {
            entity.ToTable("PreciosVenta", schema: "Ventas", table =>
            {
                table.HasCheckConstraint(
                    "CK_Ventas_PreciosVenta_Precio",
                    "[Precio] > 0");
            });
            entity.HasKey(x => x.PrecioVentaId);

            entity.Property(x => x.PrecioVentaId)
                .ValueGeneratedOnAdd();

            entity.Property(x => x.Nombre)
                .HasMaxLength(80)
                .IsRequired();

            entity.Property(x => x.PresentacionCafeId)
                .IsRequired();

            entity.HasOne(x => x.PresentacionCafe)
                .WithMany()
                .HasForeignKey(x => x.PresentacionCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.Precio)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            entity.Property(x => x.Estado)
                .HasDefaultValue(EstadoCatalogoCafe.Activo)
                .IsRequired();

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.ActualizadoEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => new { x.PresentacionCafeId, x.Nombre })
                .IsUnique()
                .HasDatabaseName("UQ_Ventas_PreciosVenta_PresentacionNombre");
        });

        modelBuilder.Entity<Cliente>(entity =>
        {
            entity.ToTable("Clientes", schema: "Ventas");
            entity.HasKey(x => x.ClienteId);

            entity.Property(x => x.ClienteId)
                .ValueGeneratedOnAdd();

            entity.Property(x => x.TipoIdentificacion)
                .HasMaxLength(10)
                .IsRequired();

            entity.Property(x => x.NumeroIdentificacion)
                .HasMaxLength(30)
                .IsRequired();

            entity.HasIndex(x => x.NumeroIdentificacion)
                .IsUnique()
                .HasDatabaseName("UQ_Ventas_Clientes_NumeroIdentificacion");

            entity.Property(x => x.Nombre)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.Telefono)
                .HasMaxLength(30);

            entity.Property(x => x.Email)
                .HasMaxLength(100);

            entity.Property(x => x.Direccion)
                .HasMaxLength(200);

            entity.Property(x => x.Observacion)
                .HasMaxLength(250);

            entity.Property(x => x.Estado)
                .HasDefaultValue(EstadoCatalogoCafe.Activo)
                .IsRequired();

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.ActualizadoEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => x.Nombre)
                .HasDatabaseName("IX_Ventas_Clientes_Nombre");
        });

        modelBuilder.Entity<ReglaComision>(entity =>
        {
            entity.ToTable("ReglasComision", schema: "Ventas", table =>
            {
                table.HasCheckConstraint(
                    "CK_Ventas_ReglasComision_Modalidad",
                    "[Modalidad] IN (1, 2, 3, 4)");
                table.HasCheckConstraint(
                    "CK_Ventas_ReglasComision_Valor",
                    "[Valor] >= 0 AND ([Modalidad] NOT IN (1, 4) OR [Valor] <= 100)");
                table.HasCheckConstraint(
                    "CK_Ventas_ReglasComision_Vigencia",
                    "[VigenteHasta] IS NULL OR [VigenteHasta] >= [VigenteDesde]");
                table.HasCheckConstraint(
                    "CK_Ventas_ReglasComision_Estado",
                    "[Estado] IN (1, 2, 3)");
            });
            entity.HasKey(x => x.ReglaComisionId);

            entity.Property(x => x.ReglaComisionId)
                .ValueGeneratedOnAdd();

            entity.Property(x => x.Nombre)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.Modalidad)
                .IsRequired();

            entity.Property(x => x.Valor)
                .HasColumnType("decimal(18,4)")
                .IsRequired();

            entity.Property(x => x.VigenteDesde)
                .HasColumnType("date")
                .IsRequired();

            entity.Property(x => x.VigenteHasta)
                .HasColumnType("date");

            entity.Property(x => x.Estado)
                .HasDefaultValue(EstadoCatalogoCafe.Activo)
                .IsRequired();

            entity.Property(x => x.Observacion)
                .HasMaxLength(250);

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.ActualizadoEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => new { x.Nombre, x.VigenteDesde })
                .HasDatabaseName("IX_Ventas_ReglasComision_NombreVigenteDesde");
        });

        modelBuilder.Entity<Vendedor>(entity =>
        {
            entity.ToTable("Vendedores", schema: "Ventas", table =>
            {
                table.HasCheckConstraint(
                    "CK_Ventas_Vendedores_Estado",
                    "[Estado] IN (1, 2, 3)");
            });
            entity.HasKey(x => x.VendedorId);

            entity.Property(x => x.VendedorId)
                .ValueGeneratedOnAdd();

            entity.Property(x => x.Nombre)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.Documento)
                .HasMaxLength(30);

            entity.Property(x => x.UsuarioId);

            entity.HasOne(x => x.Usuario)
                .WithMany()
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.ReglaComisionId);

            entity.HasOne(x => x.ReglaComision)
                .WithMany()
                .HasForeignKey(x => x.ReglaComisionId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.Estado)
                .HasDefaultValue(EstadoCatalogoCafe.Activo)
                .IsRequired();

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.ActualizadoEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => x.Nombre)
                .HasDatabaseName("IX_Ventas_Vendedores_Nombre");

            entity.HasIndex(x => x.Estado)
                .HasDatabaseName("IX_Ventas_Vendedores_Estado");

            entity.HasIndex(x => x.ReglaComisionId)
                .HasDatabaseName("IX_Ventas_Vendedores_ReglaComisionId");
        });

        modelBuilder.Entity<ComisionVenta>(entity =>
        {
            entity.ToTable("ComisionesVenta", schema: "Ventas", table =>
            {
                table.HasCheckConstraint(
                    "CK_Ventas_ComisionesVenta_Modalidad",
                    "[ModalidadAplicada] IN (1, 2, 3, 4)");
                table.HasCheckConstraint(
                    "CK_Ventas_ComisionesVenta_Estado",
                    "[EstadoComision] IN (1, 2, 3)");
                table.HasCheckConstraint(
                    "CK_Ventas_ComisionesVenta_ValorAplicado",
                    "[ValorAplicado] >= 0");
                table.HasCheckConstraint(
                    "CK_Ventas_ComisionesVenta_Monto",
                    "[Monto] >= 0");
            });
            entity.HasKey(x => x.ComisionVentaId);

            entity.Property(x => x.ComisionVentaId)
                .ValueGeneratedOnAdd();

            entity.Property(x => x.VentaId)
                .IsRequired();

            entity.HasOne(x => x.Venta)
                .WithOne(x => x.ComisionVenta)
                .HasForeignKey<ComisionVenta>(x => x.VentaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.VentaId)
                .IsUnique()
                .HasDatabaseName("UQ_Ventas_ComisionesVenta_VentaId");

            entity.Property(x => x.VendedorId)
                .IsRequired();

            entity.HasOne(x => x.Vendedor)
                .WithMany()
                .HasForeignKey(x => x.VendedorId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.ReglaComisionId);

            entity.HasOne(x => x.ReglaComision)
                .WithMany()
                .HasForeignKey(x => x.ReglaComisionId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.VendedorNombreAplicado)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.ModalidadAplicada)
                .IsRequired();

            entity.Property(x => x.ValorAplicado)
                .HasColumnType("decimal(18,4)")
                .IsRequired();

            entity.Property(x => x.BaseCalculo)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            entity.Property(x => x.Monto)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            entity.Property(x => x.EstadoComision)
                .HasDefaultValue(EstadoComision.Pendiente)
                .IsRequired();

            entity.Property(x => x.FechaCalculo)
                .HasColumnType("datetime2(7)")
                .IsRequired();

            entity.Property(x => x.FechaPago)
                .HasColumnType("date");

            entity.Property(x => x.ReferenciaPago)
                .HasMaxLength(100);

            entity.Property(x => x.AnuladaEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.MotivoAnulacion)
                .HasMaxLength(250);

            entity.Property(x => x.UsuarioId);

            entity.HasOne(x => x.Usuario)
                .WithMany()
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.Observacion)
                .HasMaxLength(250);

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.ActualizadoEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => x.VendedorId)
                .HasDatabaseName("IX_Ventas_ComisionesVenta_VendedorId");

            entity.HasIndex(x => x.EstadoComision)
                .HasDatabaseName("IX_Ventas_ComisionesVenta_EstadoComision");

            entity.HasIndex(x => x.FechaCalculo)
                .HasDatabaseName("IX_Ventas_ComisionesVenta_FechaCalculo");
        });

        modelBuilder.Entity<Venta>(entity =>
        {
            entity.ToTable("Ventas", schema: "Ventas", table =>
            {
                table.HasCheckConstraint(
                    "CK_Ventas_Ventas_EstadoEntrega",
                    "[EstadoEntrega] IN (1, 3, 4)");
            });
            entity.HasKey(x => x.VentaId);

            entity.Property(x => x.VentaId)
                .ValueGeneratedOnAdd();

            entity.Property(x => x.NumeroVenta)
                .IsRequired();

            entity.HasIndex(x => x.NumeroVenta)
                .IsUnique()
                .HasDatabaseName("UQ_Ventas_Ventas_NumeroVenta");

            entity.Property(x => x.FechaVenta)
                .HasColumnType("datetime2(7)")
                .IsRequired();

            entity.Property(x => x.Estado)
                .HasDefaultValue(EstadoVenta.Registrada)
                .IsRequired();

            entity.Property(x => x.EstadoEntrega)
                .HasDefaultValue(EstadoEntregaVenta.PendientePreparacion)
                .IsRequired();

            entity.Property(x => x.MotivoCancelacion)
                .HasMaxLength(250);

            entity.Property(x => x.MotivoAnulacion)
                .HasMaxLength(250);

            entity.HasOne<Usuario>()
                .WithMany()
                .HasForeignKey(x => x.CanceladoPorUsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Usuario>()
                .WithMany()
                .HasForeignKey(x => x.AnuladoPorUsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(x => x.Pagos)
                .WithOne(x => x.Venta)
                .HasForeignKey(x => x.VentaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.Observacion)
                .HasMaxLength(250);

            entity.Property(x => x.Total)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.ActualizadoEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasOne(x => x.Cliente)
                .WithMany()
                .HasForeignKey(x => x.ClienteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.VendedorId);

            entity.HasOne(x => x.Vendedor)
                .WithMany()
                .HasForeignKey(x => x.VendedorId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.VendedorId)
                .HasDatabaseName("IX_Ventas_Ventas_VendedorId");

            entity.HasIndex(x => x.FechaVenta)
                .HasDatabaseName("IX_Ventas_Ventas_FechaVenta");
        });

        modelBuilder.Entity<VentaDetalle>(entity =>
        {
            entity.ToTable("VentaDetalles", schema: "Ventas", table =>
            {
                table.HasCheckConstraint(
                    "CK_Ventas_VentaDetalles_TipoCosteoAplicado",
                    "[TipoCosteoAplicado] IS NULL OR [TipoCosteoAplicado] IN (1, 2, 3, 4)");
                table.HasCheckConstraint(
                    "CK_Ventas_VentaDetalles_Costos",
                    "([CostoUnitarioMateriaPrimaAplicado] IS NULL OR [CostoUnitarioMateriaPrimaAplicado] >= 0) AND " +
                    "([CostoUnitarioProduccionAplicado] IS NULL OR [CostoUnitarioProduccionAplicado] >= 0) AND " +
                    "([CostoMateriaPrimaTotalAplicado] IS NULL OR [CostoMateriaPrimaTotalAplicado] >= 0) AND " +
                    "([CostoProduccionTotalAplicado] IS NULL OR [CostoProduccionTotalAplicado] >= 0)");
                table.HasCheckConstraint(
                    "CK_Ventas_VentaDetalles_Obsequio",
                    "[EsObsequio] = 0 OR ([PrecioUnitario] = 0 AND [Subtotal] = 0 AND [MotivoObsequio] IS NOT NULL)");
                table.HasCheckConstraint(
                    "CK_Ventas_VentaDetalles_DescuentoMontoNoNegativo",
                    "[DescuentoMonto] >= 0");
                table.HasCheckConstraint(
                    "CK_Ventas_VentaDetalles_DescuentoMontoMenorSubtotal",
                    "[DescuentoMonto] = 0 OR [DescuentoMonto] < [Subtotal]");
                table.HasCheckConstraint(
                    "CK_Ventas_VentaDetalles_DescuentoPorcentaje",
                    "[DescuentoPorcentaje] IS NULL OR ([DescuentoPorcentaje] > 0 AND [DescuentoPorcentaje] < 100)");
                table.HasCheckConstraint(
                    "CK_Ventas_VentaDetalles_DescuentoObsequio",
                    "[EsObsequio] = 0 OR [DescuentoMonto] = 0");
            });
            entity.HasKey(x => x.VentaDetalleId);

            entity.Property(x => x.VentaDetalleId)
                .ValueGeneratedOnAdd();

            entity.HasOne(x => x.Venta)
                .WithMany(x => x.Detalles)
                .HasForeignKey(x => x.VentaId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.PresentacionCafe)
                .WithMany()
                .HasForeignKey(x => x.PresentacionCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.TipoCafe)
                .WithMany()
                .HasForeignKey(x => x.TipoCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.PrecioVenta)
                .WithMany()
                .HasForeignKey(x => x.PrecioVentaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.LoteCafeId);

            entity.HasOne(x => x.LoteCafe)
                .WithMany()
                .HasForeignKey(x => x.LoteCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.CantidadPaquetes)
                .IsRequired();

            entity.Property(x => x.PrecioUnitario)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            entity.Property(x => x.Subtotal)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            entity.Property(x => x.DescuentoMonto)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0m)
                .IsRequired();

            entity.Property(x => x.DescuentoPorcentaje)
                .HasColumnType("decimal(9,4)");

            entity.Property(x => x.EsObsequio)
                .HasDefaultValue(false)
                .IsRequired();

            entity.Property(x => x.MotivoObsequio)
                .HasMaxLength(250);

            entity.Property(x => x.PrecioReferenciaUnitario)
                .HasColumnType("decimal(18,2)");

            entity.Property(x => x.CostoUnitarioMateriaPrimaAplicado)
                .HasColumnType("decimal(18,6)");

            entity.Property(x => x.CostoUnitarioProduccionAplicado)
                .HasColumnType("decimal(18,6)");

            entity.Property(x => x.CostoMateriaPrimaTotalAplicado)
                .HasColumnType("decimal(18,2)");

            entity.Property(x => x.CostoProduccionTotalAplicado)
                .HasColumnType("decimal(18,2)");

            entity.Property(x => x.TipoCosteoAplicado);

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.HasIndex(x => x.LoteCafeId)
                .HasDatabaseName("IX_Ventas_VentaDetalles_LoteCafeId");
        });

        modelBuilder.Entity<PagoVenta>(entity =>
        {
            entity.ToTable("PagosVenta", schema: "Ventas", table =>
            {
                table.HasCheckConstraint(
                    "CK_Ventas_PagosVenta_Monto",
                    "[Monto] > 0");
            });
            entity.HasKey(x => x.PagoVentaId);

            entity.Property(x => x.PagoVentaId)
                .ValueGeneratedOnAdd();

            entity.Property(x => x.VentaId)
                .IsRequired();

            entity.HasOne(x => x.Venta)
                .WithMany(x => x.Pagos)
                .HasForeignKey(x => x.VentaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.Monto)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            entity.Property(x => x.FechaPago)
                .HasColumnType("date")
                .IsRequired();

            entity.Property(x => x.MetodoPago)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.Referencia)
                .HasMaxLength(100);

            entity.Property(x => x.UsuarioId);

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.AnuladoEn)
                .HasColumnType("datetime2(7)");

            entity.HasOne<Usuario>()
                .WithMany()
                .HasForeignKey(x => x.AnuladoPorUsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.MotivoAnulacion)
                .HasMaxLength(250);

            entity.HasIndex(x => x.VentaId)
                .HasDatabaseName("IX_Ventas_PagosVenta_VentaId");
        });

        modelBuilder.Entity<Caficultor>(entity =>
        {
            entity.ToTable("Caficultores", schema: "Compras");
            entity.HasKey(x => x.CaficultorId);

            entity.Property(x => x.CaficultorId)
                .ValueGeneratedOnAdd();

            entity.Property(x => x.TipoIdentificacion)
                .HasMaxLength(10)
                .IsRequired();

            entity.Property(x => x.NumeroIdentificacion)
                .HasMaxLength(30)
                .IsRequired();

            entity.HasIndex(x => x.NumeroIdentificacion)
                .IsUnique()
                .HasDatabaseName("UQ_Compras_Caficultores_NumeroIdentificacion");

            entity.Property(x => x.Nombre)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.Telefono)
                .HasMaxLength(30);

            entity.Property(x => x.Vereda)
                .HasMaxLength(120);

            entity.Property(x => x.Finca)
                .HasMaxLength(120);

            entity.Property(x => x.Observacion)
                .HasMaxLength(250);

            entity.Property(x => x.Estado)
                .HasDefaultValue(EstadoCatalogoCafe.Activo)
                .IsRequired();

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.ActualizadoEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => x.Nombre)
                .HasDatabaseName("IX_Compras_Caficultores_Nombre");
        });

        modelBuilder.Entity<TipoCompraCafe>(entity =>
        {
            entity.ToTable("TiposCompraCafe", schema: "Compras", table =>
            {
                table.HasCheckConstraint(
                    "CK_Compras_TiposCompraCafe_PorcentajePrecioCarga",
                    "[PorcentajePrecioCarga] > 0 AND [PorcentajePrecioCarga] <= 100");
            });
            entity.HasKey(x => x.TipoCompraCafeId);

            entity.Property(x => x.TipoCompraCafeId)
                .ValueGeneratedOnAdd();

            entity.Property(x => x.Codigo)
                .HasMaxLength(20)
                .IsRequired();

            entity.HasIndex(x => x.Codigo)
                .IsUnique()
                .HasDatabaseName("UQ_Compras_TiposCompraCafe_Codigo");

            entity.Property(x => x.Nombre)
                .HasMaxLength(80)
                .IsRequired();

            entity.HasIndex(x => x.Nombre)
                .IsUnique()
                .HasDatabaseName("UQ_Compras_TiposCompraCafe_Nombre");

            entity.Property(x => x.RequiereSecado)
                .IsRequired();

            entity.Property(x => x.PorcentajePrecioCarga)
                .HasColumnType("decimal(9,4)")
                .IsRequired();

            entity.Property(x => x.Estado)
                .HasDefaultValue(EstadoCatalogoCafe.Activo)
                .IsRequired();

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.ActualizadoEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.RowVersion)
                .IsRowVersion();
        });

        modelBuilder.Entity<CompraCafe>(entity =>
        {
            entity.ToTable("ComprasCafe", schema: "Compras", table =>
            {
                table.HasCheckConstraint(
                    "CK_Compras_ComprasCafe_PesoInicialKg",
                    "[PesoInicialKg] > 0");
                table.HasCheckConstraint(
                    "CK_Compras_ComprasCafe_PrecioCargaAplicado",
                    "[PrecioCargaAplicado] > 0");
                table.HasCheckConstraint(
                    "CK_Compras_ComprasCafe_PesoCargaKgAplicado",
                    "[PesoCargaKgAplicado] > 0");
                table.HasCheckConstraint(
                    "CK_Compras_ComprasCafe_PorcentajePrecioCargaAplicado",
                    "[PorcentajePrecioCargaAplicado] > 0 AND [PorcentajePrecioCargaAplicado] <= 100");
                table.HasCheckConstraint(
                    "CK_Compras_ComprasCafe_ValorBase",
                    "[ValorBase] >= 0");
                table.HasCheckConstraint(
                    "CK_Compras_ComprasCafe_ValorIncentivos",
                    "[ValorIncentivos] >= 0");
                table.HasCheckConstraint(
                    "CK_Compras_ComprasCafe_TotalPagar",
                    "[TotalPagar] >= 0");
                table.HasCheckConstraint(
                    "CK_Compras_ComprasCafe_TotalPagarFormula",
                    "[TotalPagar] = [ValorBase] + [ValorIncentivos]");
            });
            entity.HasKey(x => x.CompraCafeId);

            entity.Property(x => x.CompraCafeId)
                .ValueGeneratedOnAdd();

            entity.Property(x => x.NumeroCompra)
                .IsRequired();

            entity.HasIndex(x => x.NumeroCompra)
                .IsUnique()
                .HasDatabaseName("UQ_Compras_ComprasCafe_NumeroCompra");

            entity.Property(x => x.FechaCompra)
                .HasColumnType("date")
                .IsRequired();

            entity.Property(x => x.CaficultorId)
                .IsRequired();

            entity.HasOne(x => x.Caficultor)
                .WithMany()
                .HasForeignKey(x => x.CaficultorId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.TipoCompraCafeId)
                .IsRequired();

            entity.HasOne(x => x.TipoCompraCafe)
                .WithMany()
                .HasForeignKey(x => x.TipoCompraCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.VariedadCafeId);

            entity.HasOne(x => x.VariedadCafe)
                .WithMany()
                .HasForeignKey(x => x.VariedadCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.PesoInicialKg)
                .HasColumnType("decimal(18,3)")
                .IsRequired();

            entity.Property(x => x.CaficultorNombreAplicado)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.CaficultorIdentificacionAplicada)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(x => x.TipoCompraCodigoAplicado)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(x => x.TipoCompraNombreAplicado)
                .HasMaxLength(80)
                .IsRequired();

            entity.Property(x => x.VariedadCodigoAplicado)
                .HasMaxLength(20);

            entity.Property(x => x.VariedadNombreAplicado)
                .HasMaxLength(80);

            entity.Property(x => x.RequiereSecadoAplicado)
                .IsRequired();

            entity.Property(x => x.PrecioCargaAplicado)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            entity.Property(x => x.PesoCargaKgAplicado)
                .HasColumnType("decimal(18,3)")
                .IsRequired();

            entity.Property(x => x.PorcentajePrecioCargaAplicado)
                .HasColumnType("decimal(9,4)")
                .IsRequired();

            entity.Property(x => x.ValorBase)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            entity.Property(x => x.ValorIncentivos)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            entity.Property(x => x.TotalPagar)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            entity.Property(x => x.Observacion)
                .HasMaxLength(250);

            entity.HasOne<Usuario>()
                .WithMany()
                .HasForeignKey(x => x.RegistradoPorUsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.ActualizadoEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasMany(x => x.Incentivos)
                .WithOne(x => x.CompraCafe)
                .HasForeignKey(x => x.CompraCafeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(x => x.Secados)
                .WithOne(x => x.CompraCafe)
                .HasForeignKey(x => x.CompraCafeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Inventario)
                .WithOne(x => x.CompraCafe)
                .HasForeignKey<InventarioCompraCafe>(x => x.CompraCafeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(x => x.MovimientosInventario)
                .WithOne(x => x.CompraCafe)
                .HasForeignKey(x => x.CompraCafeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(x => x.Eventos)
                .WithOne(x => x.CompraCafe)
                .HasForeignKey(x => x.CompraCafeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => x.FechaCompra)
                .HasDatabaseName("IX_Compras_ComprasCafe_FechaCompra");

            entity.HasIndex(x => x.CaficultorId)
                .HasDatabaseName("IX_Compras_ComprasCafe_CaficultorId");

            entity.HasIndex(x => x.TipoCompraCafeId)
                .HasDatabaseName("IX_Compras_ComprasCafe_TipoCompraCafeId");

            entity.HasIndex(x => x.VariedadCafeId)
                .HasDatabaseName("IX_Compras_ComprasCafe_VariedadCafeId");
        });

        modelBuilder.Entity<CompraCafeIncentivo>(entity =>
        {
            entity.ToTable("ComprasCafeIncentivos", schema: "Compras", table =>
            {
                table.HasCheckConstraint(
                    "CK_Compras_ComprasCafeIncentivos_ValorAplicado",
                    "[ValorAplicado] > 0");
                table.HasCheckConstraint(
                    "CK_Compras_ComprasCafeIncentivos_MontoCalculado",
                    "[MontoCalculado] >= 0");
            });
            entity.HasKey(x => x.CompraCafeIncentivoId);

            entity.Property(x => x.CompraCafeIncentivoId)
                .ValueGeneratedOnAdd();

            entity.HasOne(x => x.CompraCafe)
                .WithMany(x => x.Incentivos)
                .HasForeignKey(x => x.CompraCafeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.Property(x => x.ModalidadAplicada)
                .IsRequired();

            entity.Property(x => x.ValorAplicado)
                .HasColumnType("decimal(18,4)")
                .IsRequired();

            entity.Property(x => x.MontoCalculado)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            entity.HasIndex(x => x.CompraCafeId)
                .IsUnique()
                .HasDatabaseName("UQ_Compras_ComprasCafeIncentivos_CompraCafeId");
        });

        modelBuilder.Entity<SecadoCompraCafe>(entity =>
        {
            entity.ToTable("SecadosCompraCafe", schema: "Compras", table =>
            {
                table.HasCheckConstraint(
                    "CK_Compras_SecadosCompraCafe_PesoFinalKg",
                    "[PesoFinalKg] > 0");
                table.HasCheckConstraint(
                    "CK_Compras_SecadosCompraCafe_ReduccionKg",
                    "[ReduccionKg] >= 0");
                table.HasCheckConstraint(
                    "CK_Compras_SecadosCompraCafe_ReduccionPorcentaje",
                    "[ReduccionPorcentaje] >= 0 AND [ReduccionPorcentaje] <= 100");
            });
            entity.HasKey(x => x.SecadoCompraCafeId);

            entity.Property(x => x.SecadoCompraCafeId)
                .ValueGeneratedOnAdd();

            entity.HasOne(x => x.CompraCafe)
                .WithMany(x => x.Secados)
                .HasForeignKey(x => x.CompraCafeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => x.CompraCafeId)
                .IsUnique()
                .HasDatabaseName("UQ_Compras_SecadosCompraCafe_CompraCafeId");

            entity.Property(x => x.FechaRecoleccion)
                .HasColumnType("date")
                .IsRequired();

            entity.Property(x => x.PesoFinalKg)
                .HasColumnType("decimal(18,3)")
                .IsRequired();

            entity.Property(x => x.FechaPesajeFinal)
                .HasColumnType("date");

            entity.Property(x => x.ReduccionKg)
                .HasColumnType("decimal(18,3)")
                .IsRequired();

            entity.Property(x => x.ReduccionPorcentaje)
                .HasColumnType("decimal(9,4)")
                .IsRequired();

            entity.Property(x => x.Completo)
                .IsRequired();

            entity.Property(x => x.Observacion)
                .HasMaxLength(250);

            entity.HasOne<Usuario>()
                .WithMany()
                .HasForeignKey(x => x.RegistradoPorUsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.ActualizadoEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.RowVersion)
                .IsRowVersion();
        });

        modelBuilder.Entity<InventarioCompraCafe>(entity =>
        {
            entity.ToTable("InventarioCompraCafe", schema: "Compras", table =>
            {
                table.HasCheckConstraint(
                    "CK_Compras_InventarioCompraCafe_PesoDisponibleKg",
                    "[PesoDisponibleKg] >= 0");
                table.HasCheckConstraint(
                    "CK_Compras_InventarioCompraCafe_PesoConsumidoKg",
                    "[PesoConsumidoKg] >= 0");
            });
            entity.HasKey(x => x.InventarioCompraCafeId);

            entity.Property(x => x.InventarioCompraCafeId)
                .ValueGeneratedOnAdd();

            entity.HasOne(x => x.CompraCafe)
                .WithOne(x => x.Inventario)
                .HasForeignKey<InventarioCompraCafe>(x => x.CompraCafeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => x.CompraCafeId)
                .IsUnique()
                .HasDatabaseName("UQ_Compras_InventarioCompraCafe_CompraCafeId");

            entity.Property(x => x.PesoDisponibleKg)
                .HasColumnType("decimal(18,3)")
                .IsRequired();

            entity.Property(x => x.PesoConsumidoKg)
                .HasColumnType("decimal(18,3)")
                .IsRequired();

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.ActualizadoEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.RowVersion)
                .IsRowVersion();
        });

        modelBuilder.Entity<MovimientoInventarioCompraCafe>(entity =>
        {
            entity.ToTable("MovimientosInventarioCompraCafe", schema: "Compras", table =>
            {
                table.HasCheckConstraint(
                    "CK_Compras_MovimientosInventarioCompraCafe_PesoKg",
                    "[PesoKg] > 0");
                table.HasCheckConstraint(
                    "CK_Compras_MovimientosInventarioCompraCafe_EntradaSecado",
                    "[TipoMovimiento] <> 2 OR [SecadoCompraCafeId] IS NOT NULL");
                table.HasCheckConstraint(
                    "CK_Compras_MovimientosInventarioCompraCafe_ConsumoLote",
                    "[TipoMovimiento] NOT IN (3, 4) OR [LoteCafeId] IS NOT NULL");
            });
            entity.HasKey(x => x.MovimientoInventarioCompraCafeId);

            entity.Property(x => x.MovimientoInventarioCompraCafeId)
                .ValueGeneratedOnAdd();

            entity.HasOne(x => x.CompraCafe)
                .WithMany(x => x.MovimientosInventario)
                .HasForeignKey(x => x.CompraCafeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.SecadoCompraCafe)
                .WithMany()
                .HasForeignKey(x => x.SecadoCompraCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.LoteCafe)
                .WithMany()
                .HasForeignKey(x => x.LoteCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Usuario)
                .WithMany()
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.EdicionConsumoLote)
                .WithMany(x => x.Movimientos)
                .HasForeignKey(x => x.EdicionConsumoLoteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.TipoMovimiento)
                .IsRequired();

            entity.Property(x => x.PesoKg)
                .HasColumnType("decimal(18,3)")
                .IsRequired();

            entity.Property(x => x.ConsumoVigente)
                .HasDefaultValue(true)
                .IsRequired();

            entity.Property(x => x.FechaMovimiento)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.Referencia)
                .HasMaxLength(100);

            entity.Property(x => x.Observacion)
                .HasMaxLength(250);

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.HasIndex(x => new { x.CompraCafeId, x.FechaMovimiento })
                .HasDatabaseName("IX_Compras_MovimientosInventarioCompraCafe_CompraFecha");

            entity.HasIndex(x => x.SecadoCompraCafeId)
                .IsUnique()
                .HasFilter("[TipoMovimiento] = 2")
                .HasDatabaseName("UQ_Compras_MovimientosInventarioCompraCafe_Secado");

            entity.HasIndex(x => x.EdicionConsumoLoteId)
                .HasDatabaseName("IX_Compras_MovimientosInventarioCompraCafe_EdicionConsumoLoteId");

            entity.HasIndex(x => new { x.LoteCafeId, x.CompraCafeId })
                .IsUnique()
                .HasFilter("[TipoMovimiento] = 3 AND [ConsumoVigente] = 1")
                .HasDatabaseName("UQ_Compras_MovimientosInventarioCompraCafe_ConsumoLote");
        });

        modelBuilder.Entity<EdicionConsumoLote>(entity =>
        {
            entity.ToTable("EdicionesConsumoLote", schema: "Compras");
            entity.HasKey(x => x.EdicionConsumoLoteId);

            entity.Property(x => x.EdicionConsumoLoteId)
                .ValueGeneratedOnAdd();

            entity.HasOne(x => x.LoteCafe)
                .WithMany()
                .HasForeignKey(x => x.LoteCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Usuario)
                .WithMany()
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.FechaEdicion)
                .HasColumnType("datetime2(7)")
                .IsRequired();

            entity.Property(x => x.Observacion)
                .HasMaxLength(250);

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.HasIndex(x => new { x.LoteCafeId, x.FechaEdicion })
                .HasDatabaseName("IX_Compras_EdicionesConsumoLote_LoteFecha");

            entity.HasIndex(x => x.UsuarioId)
                .HasDatabaseName("IX_Compras_EdicionesConsumoLote_UsuarioId");
        });

        modelBuilder.Entity<EdicionConsumoLoteDetalle>(entity =>
        {
            entity.ToTable("EdicionesConsumoLoteDetalle", schema: "Compras", table =>
            {
                table.HasCheckConstraint(
                    "CK_Compras_EdicionesConsumoLoteDetalle_PesoAnteriorKg",
                    "[PesoAnteriorKg] >= 0");
                table.HasCheckConstraint(
                    "CK_Compras_EdicionesConsumoLoteDetalle_PesoNuevoKg",
                    "[PesoNuevoKg] >= 0");
            });
            entity.HasKey(x => x.EdicionConsumoLoteDetalleId);

            entity.Property(x => x.EdicionConsumoLoteDetalleId)
                .ValueGeneratedOnAdd();

            entity.HasOne(x => x.EdicionConsumoLote)
                .WithMany(x => x.Detalles)
                .HasForeignKey(x => x.EdicionConsumoLoteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.CompraCafe)
                .WithMany()
                .HasForeignKey(x => x.CompraCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.PesoAnteriorKg)
                .HasColumnType("decimal(18,3)")
                .IsRequired();

            entity.Property(x => x.PesoNuevoKg)
                .HasColumnType("decimal(18,3)")
                .IsRequired();

            entity.HasIndex(x => x.EdicionConsumoLoteId)
                .HasDatabaseName("IX_Compras_EdicionesConsumoLoteDetalle_EdicionConsumoLoteId");

            entity.HasIndex(x => x.CompraCafeId)
                .HasDatabaseName("IX_Compras_EdicionesConsumoLoteDetalle_CompraCafeId");
        });

        modelBuilder.Entity<CompraCafeEvento>(entity =>
        {
            entity.ToTable("EventosCompraCafe", schema: "Compras");
            entity.HasKey(x => x.CompraCafeEventoId);

            entity.Property(x => x.CompraCafeEventoId)
                .ValueGeneratedOnAdd();

            entity.HasOne(x => x.CompraCafe)
                .WithMany(x => x.Eventos)
                .HasForeignKey(x => x.CompraCafeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.Property(x => x.TipoEvento)
                .IsRequired();

            entity.Property(x => x.FechaEvento)
                .HasColumnType("datetime2(7)")
                .IsRequired();

            entity.Property(x => x.Descripcion)
                .HasMaxLength(250);

            entity.HasOne<Usuario>()
                .WithMany()
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.HasIndex(x => new { x.CompraCafeId, x.FechaEvento })
                .HasDatabaseName("IX_Compras_EventosCompraCafe_CompraFecha");
        });

        modelBuilder.Entity<ParametroCosteo>(entity =>
        {
            entity.ToTable("ParametrosCosteo", schema: "Costos", table =>
            {
                table.HasCheckConstraint(
                    "CK_Costos_ParametrosCosteo_FilaUnica",
                    "[ParametroCosteoId] = 1");
                table.HasCheckConstraint(
                    "CK_Costos_ParametrosCosteo_MargenObjetivo",
                    "[MargenObjetivoPorcentaje] >= 0 AND [MargenObjetivoPorcentaje] <= 100");
                table.HasCheckConstraint(
                    "CK_Costos_ParametrosCosteo_DiasAlerta",
                    "[DiasAlertaCostoPendiente] >= 1 AND [DiasAlertaCostoPendiente] <= 365");
            });
            entity.HasKey(x => x.ParametroCosteoId);

            entity.Property(x => x.ParametroCosteoId)
                .ValueGeneratedNever();

            entity.Property(x => x.MargenObjetivoPorcentaje)
                .HasColumnType("decimal(9,4)")
                .HasDefaultValue(30m)
                .IsRequired();

            entity.Property(x => x.DiasAlertaCostoPendiente)
                .HasDefaultValue(7)
                .IsRequired();

            entity.Property(x => x.FechaInicioCosteo)
                .HasColumnType("date")
                .IsRequired();

            entity.HasOne<Usuario>()
                .WithMany()
                .HasForeignKey(x => x.CreadoPorUsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Usuario>()
                .WithMany()
                .HasForeignKey(x => x.ActualizadoPorUsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.ActualizadoEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.RowVersion)
                .IsRowVersion();
        });

        modelBuilder.Entity<CostoLote>(entity =>
        {
            entity.ToTable("CostosLote", schema: "Costos", table =>
            {
                table.HasCheckConstraint(
                    "CK_Costos_CostosLote_ClaseCostoLote",
                    "[ClaseCostoLote] IN (1, 2, 3)");
                table.HasCheckConstraint(
                    "CK_Costos_CostosLote_Etapa",
                    "[EtapaAplicada] IS NULL OR [EtapaAplicada] IN (1, 2)");
                table.HasCheckConstraint(
                    "CK_Costos_CostosLote_Categoria",
                    "[CategoriaAplicada] IS NULL OR [CategoriaAplicada] IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 99)");
                table.HasCheckConstraint(
                    "CK_Costos_CostosLote_TipoCosteo",
                    "[TipoCosteo] IN (1, 2, 3)");
                table.HasCheckConstraint(
                    "CK_Costos_CostosLote_OrigenCosto",
                    "[OrigenCosto] IN (1, 2, 3, 4)");
                table.HasCheckConstraint(
                    "CK_Costos_CostosLote_EstadoCosto",
                    "[EstadoCosto] IN (1, 2)");
                table.HasCheckConstraint(
                    "CK_Costos_CostosLote_BaseCantidad",
                    "[BaseCantidad] IS NULL OR [BaseCantidad] >= 0");
                table.HasCheckConstraint(
                    "CK_Costos_CostosLote_TarifaAplicada",
                    "[TarifaAplicada] IS NULL OR [TarifaAplicada] >= 0");
                table.HasCheckConstraint(
                    "CK_Costos_CostosLote_PorcentajeDesperdicio",
                    "[PorcentajeDesperdicioAplicado] >= 0 AND [PorcentajeDesperdicioAplicado] <= 100");
                table.HasCheckConstraint(
                    "CK_Costos_CostosLote_Monto",
                    "([TipoCosteo] = 3 AND [Monto] <> 0) OR ([TipoCosteo] IN (1, 2) AND [Monto] >= 0)");
            });
            entity.HasKey(x => x.CostoLoteId);

            entity.Property(x => x.CostoLoteId)
                .ValueGeneratedOnAdd();

            entity.Property(x => x.LoteCafeId)
                .IsRequired();

            entity.HasOne(x => x.LoteCafe)
                .WithMany()
                .HasForeignKey(x => x.LoteCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.ClaseCostoLote)
                .HasDefaultValue(ClaseCostoLote.GastoAdicional)
                .IsRequired();

            // Columna legada nullable: el catálogo de conceptos fue retirado y
            // no se mantiene navegación ni clave foránea.
            entity.Property(x => x.ConceptoCostoId);

            entity.Property(x => x.Concepto)
                .HasMaxLength(250);

            entity.Property(x => x.PresentacionCafeId);

            entity.HasOne(x => x.PresentacionCafe)
                .WithMany()
                .HasForeignKey(x => x.PresentacionCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.TipoCafeId);

            entity.HasOne(x => x.TipoCafe)
                .WithMany()
                .HasForeignKey(x => x.TipoCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.EtapaAplicada);

            entity.Property(x => x.CategoriaAplicada);

            entity.Property(x => x.ConceptoCodigoAplicado)
                .HasMaxLength(50);

            entity.Property(x => x.ConceptoNombreAplicado)
                .HasMaxLength(150);

            entity.Property(x => x.TipoCosteo)
                .IsRequired();

            entity.Property(x => x.OrigenCosto)
                .IsRequired();

            entity.Property(x => x.MovimientoInventarioCompraCafeId);

            entity.HasOne(x => x.MovimientoInventarioCompraCafe)
                .WithMany()
                .HasForeignKey(x => x.MovimientoInventarioCompraCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.CostoRelacionadoId);

            entity.HasOne(x => x.CostoRelacionado)
                .WithMany()
                .HasForeignKey(x => x.CostoRelacionadoId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.BaseCantidad)
                .HasColumnType("decimal(18,3)");

            entity.Property(x => x.TarifaAplicada)
                .HasColumnType("decimal(18,4)");

            entity.Property(x => x.PorcentajeDesperdicioAplicado)
                .HasColumnType("decimal(9,4)")
                .HasDefaultValue(0m)
                .IsRequired();

            entity.Property(x => x.Monto)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            entity.Property(x => x.FechaCosto)
                .HasColumnType("date")
                .IsRequired();

            entity.Property(x => x.EstadoCosto)
                .HasDefaultValue(EstadoCosto.Activo)
                .IsRequired();

            entity.Property(x => x.ProveedorNombre)
                .HasMaxLength(150);

            entity.Property(x => x.ReferenciaDocumento)
                .HasMaxLength(100);

            entity.Property(x => x.Observacion)
                .HasMaxLength(250);

            entity.HasOne(x => x.Usuario)
                .WithMany()
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.ActualizadoEn)
                .HasColumnType("datetime2(7)");

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => x.LoteCafeId)
                .HasDatabaseName("IX_Costos_CostosLote_LoteCafeId");

            entity.HasIndex(x => new { x.PresentacionCafeId, x.TipoCafeId })
                .HasDatabaseName("IX_Costos_CostosLote_PresentacionTipo");

            entity.HasIndex(x => x.CostoRelacionadoId)
                .HasDatabaseName("IX_Costos_CostosLote_CostoRelacionadoId");

            entity.HasIndex(x => x.MovimientoInventarioCompraCafeId)
                .IsUnique()
                .HasFilter("[MovimientoInventarioCompraCafeId] IS NOT NULL")
                .HasDatabaseName("UQ_Costos_CostosLote_MovimientoMateriaPrima");

            entity.HasIndex(x => x.LoteCafeId)
                .IsUnique()
                .HasFilter("[ClaseCostoLote] = 1 AND [EstadoCosto] = 1")
                .HasDatabaseName("UQ_Costos_CostosLote_MateriaPrimaActiva");

            entity.HasIndex(x => new
                {
                    x.LoteCafeId,
                    x.ConceptoCostoId,
                    x.PresentacionCafeId,
                    x.TipoCafeId,
                })
                .IsUnique()
                .HasFilter("[TipoCosteo] = 1 AND [EstadoCosto] = 1")
                .HasDatabaseName("UQ_Costos_CostosLote_Estimado");

            entity.HasMany(x => x.DetallesMateriaPrima)
                .WithOne(x => x.CostoLote)
                .HasForeignKey(x => x.CostoLoteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CostoLoteMateriaPrimaDetalle>(entity =>
        {
            entity.ToTable("CostosLoteMateriaPrimaDetalle", schema: "Costos", table =>
            {
                table.HasCheckConstraint(
                    "CK_Costos_CostosLoteMateriaPrimaDetalle_PesoConsumidoKg",
                    "[PesoConsumidoKg] > 0");
                table.HasCheckConstraint(
                    "CK_Costos_CostosLoteMateriaPrimaDetalle_CostoKg",
                    "[CostoKg] >= 0");
                table.HasCheckConstraint(
                    "CK_Costos_CostosLoteMateriaPrimaDetalle_Monto",
                    "[Monto] >= 0");
            });
            entity.HasKey(x => x.CostoLoteMateriaPrimaDetalleId);

            entity.Property(x => x.CostoLoteMateriaPrimaDetalleId)
                .ValueGeneratedOnAdd();

            entity.Property(x => x.CostoLoteId)
                .IsRequired();

            entity.HasOne(x => x.CostoLote)
                .WithMany(x => x.DetallesMateriaPrima)
                .HasForeignKey(x => x.CostoLoteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.MovimientoInventarioCompraCafeId)
                .IsRequired();

            entity.HasOne(x => x.MovimientoInventarioCompraCafe)
                .WithMany()
                .HasForeignKey(x => x.MovimientoInventarioCompraCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.CompraCafeId)
                .IsRequired();

            entity.HasOne(x => x.CompraCafe)
                .WithMany()
                .HasForeignKey(x => x.CompraCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.PesoConsumidoKg)
                .HasColumnType("decimal(18,3)")
                .IsRequired();

            entity.Property(x => x.CostoKg)
                .HasColumnType("decimal(18,4)")
                .IsRequired();

            entity.Property(x => x.Monto)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            entity.Property(x => x.NumeroCompra)
                .IsRequired();

            entity.Property(x => x.FechaCompra)
                .HasColumnType("date")
                .IsRequired();

            entity.Property(x => x.PesoInicialKg)
                .HasColumnType("decimal(18,3)")
                .IsRequired();

            entity.Property(x => x.PesoFinalKg)
                .HasColumnType("decimal(18,3)")
                .IsRequired();

            entity.Property(x => x.TotalPagar)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            entity.Property(x => x.SecadoCompleto)
                .IsRequired();

            entity.HasIndex(x => x.CostoLoteId)
                .HasDatabaseName("IX_Costos_CostosLoteMateriaPrimaDetalle_CostoLoteId");

            entity.HasIndex(x => x.CompraCafeId)
                .HasDatabaseName("IX_Costos_CostosLoteMateriaPrimaDetalle_CompraCafeId");

            entity.HasIndex(x => x.MovimientoInventarioCompraCafeId)
                .IsUnique()
                .HasDatabaseName("UQ_Costos_CostosLoteMateriaPrimaDetalle_Movimiento");
        });

        modelBuilder.Entity<AjusteCostoVenta>(entity =>
        {
            entity.ToTable("AjustesCostoVenta", schema: "Costos", table =>
            {
                table.HasCheckConstraint(
                    "CK_Costos_AjustesCostoVenta_CantidadPaquetes",
                    "[CantidadPaquetes] > 0");
                table.HasCheckConstraint(
                    "CK_Costos_AjustesCostoVenta_CostosUnitarios",
                    "[CostoUnitarioAnterior] >= 0 AND [CostoUnitarioNuevo] >= 0");
                table.HasCheckConstraint(
                    "CK_Costos_AjustesCostoVenta_Monto",
                    "[Monto] <> 0");
            });
            entity.HasKey(x => x.AjusteCostoVentaId);

            entity.Property(x => x.AjusteCostoVentaId)
                .ValueGeneratedOnAdd();

            entity.Property(x => x.CostoLoteId)
                .IsRequired();

            entity.HasOne(x => x.CostoLote)
                .WithMany(c => c.AjustesCostoVenta)
                .HasForeignKey(x => x.CostoLoteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.VentaId)
                .IsRequired();

            entity.HasOne(x => x.Venta)
                .WithMany()
                .HasForeignKey(x => x.VentaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.VentaDetalleId)
                .IsRequired();

            entity.HasOne(x => x.VentaDetalle)
                .WithMany(d => d.AjustesCosto)
                .HasForeignKey(x => x.VentaDetalleId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.CantidadPaquetes)
                .IsRequired();

            entity.Property(x => x.CostoUnitarioAnterior)
                .HasColumnType("decimal(18,6)")
                .IsRequired();

            entity.Property(x => x.CostoUnitarioNuevo)
                .HasColumnType("decimal(18,6)")
                .IsRequired();

            entity.Property(x => x.Monto)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            entity.Property(x => x.FechaAjuste)
                .HasColumnType("datetime2(7)")
                .IsRequired();

            entity.Property(x => x.UsuarioId);

            entity.HasOne(x => x.Usuario)
                .WithMany()
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.Observacion)
                .HasMaxLength(250);

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => new { x.CostoLoteId, x.VentaDetalleId })
                .HasDatabaseName("IX_Costos_AjustesCostoVenta_CostoLoteDetalle");

            entity.HasIndex(x => x.VentaId)
                .HasDatabaseName("IX_Costos_AjustesCostoVenta_VentaId");

            entity.HasIndex(x => x.VentaDetalleId)
                .HasDatabaseName("IX_Costos_AjustesCostoVenta_VentaDetalleId");
        });

        modelBuilder.ConfigureWebModel();
    }
}
