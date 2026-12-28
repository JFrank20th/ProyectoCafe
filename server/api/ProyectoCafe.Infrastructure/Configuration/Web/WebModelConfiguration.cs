using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Entities.Web;

namespace ProyectoCafe.Infrastructure.Configuration.Web;

public static class WebModelConfiguration
{
    public static void ConfigureWebModel(this ModelBuilder modelBuilder)
    {
        ConfigureProductoPublico(modelBuilder);
        ConfigureProductoPublicoVariante(modelBuilder);
        ConfigureArticuloHistoria(modelBuilder);
        ConfigureRecursoMultimedia(modelBuilder);
        ConfigurePedidoPublico(modelBuilder);
        ConfigurePedidoPublicoItem(modelBuilder);
        ConfigurePedidoPublicoEvento(modelBuilder);
        ConfigureAjusteSitio(modelBuilder);
    }

    private static void ConfigureProductoPublico(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProductoPublico>(entity =>
        {
            entity.ToTable("ProductosPublicos", schema: "Web", table =>
            {
                table.HasCheckConstraint(
                    "CK_Web_ProductosPublicos_Estado",
                    "[Estado] IN (1, 2, 3)");
                table.HasCheckConstraint(
                    "CK_Web_ProductosPublicos_Proceso",
                    "[Proceso] IN (1, 2, 3)");
                table.HasCheckConstraint(
                    "CK_Web_ProductosPublicos_Altura",
                    "[AlturaMsnm] IS NULL OR ([AlturaMsnm] >= 0 AND [AlturaMsnm] <= 9000)");
            });
            entity.HasKey(x => x.ProductoPublicoId);
            entity.Property(x => x.ProductoPublicoId).ValueGeneratedOnAdd();

            entity.Property(x => x.Slug).HasMaxLength(120).IsRequired();
            entity.HasIndex(x => x.Slug)
                .IsUnique()
                .HasDatabaseName("UQ_Web_ProductosPublicos_Slug");

            entity.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
            entity.Property(x => x.TituloEditorial).HasMaxLength(200);
            entity.Property(x => x.Resumen).HasMaxLength(1000);
            entity.Property(x => x.Historia).HasColumnType("nvarchar(max)");
            entity.Property(x => x.NotasCata).HasMaxLength(1000);
            entity.Property(x => x.VariedadTexto).HasMaxLength(200);
            entity.Property(x => x.Proceso).IsRequired();
            entity.Property(x => x.Cosecha).HasMaxLength(100);
            entity.Property(x => x.Tueste).HasMaxLength(100);
            entity.Property(x => x.Finca).HasMaxLength(200);
            entity.Property(x => x.Region).HasMaxLength(200);
            entity.Property(x => x.ProductorPublico).HasMaxLength(200);
            entity.Property(x => x.LoteCafeId);
            entity.HasOne<LoteCafeTerminado>()
                .WithMany()
                .HasForeignKey(x => x.LoteCafeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.Estado)
                .HasDefaultValue(EstadoContenidoPublico.Borrador)
                .IsRequired();
            entity.Property(x => x.Destacado).HasDefaultValue(false).IsRequired();
            entity.Property(x => x.Orden).HasDefaultValue(0).IsRequired();
            entity.Property(x => x.SeoTitle).HasMaxLength(200);
            entity.Property(x => x.SeoDescription).HasMaxLength(400);

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();
            entity.Property(x => x.ActualizadoEn).HasColumnType("datetime2(7)");
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(x => new { x.Estado, x.Orden })
                .HasDatabaseName("IX_Web_ProductosPublicos_EstadoOrden");
            entity.HasIndex(x => x.LoteCafeId)
                .HasDatabaseName("IX_Web_ProductosPublicos_LoteCafeId");

            entity.HasMany(x => x.Variantes)
                .WithOne(x => x.ProductoPublico)
                .HasForeignKey(x => x.ProductoPublicoId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureProductoPublicoVariante(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProductoPublicoVariante>(entity =>
        {
            entity.ToTable("ProductosPublicoVariantes", schema: "Web", table =>
            {
                table.HasCheckConstraint(
                    "CK_Web_ProductosPublicoVariantes_Presentacion",
                    "[PresentacionGramos] IN (250, 340, 500, 1000)");
                table.HasCheckConstraint(
                    "CK_Web_ProductosPublicoVariantes_Molienda",
                    "[Molienda] IN (1, 2, 3, 4, 5, 6, 7)");
                table.HasCheckConstraint(
                    "CK_Web_ProductosPublicoVariantes_Precio",
                    "[Precio] > 0");
                table.HasCheckConstraint(
                    "CK_Web_ProductosPublicoVariantes_Stock",
                    "[StockPublico] >= 0");
            });
            entity.HasKey(x => x.ProductoPublicoVarianteId);
            entity.Property(x => x.ProductoPublicoVarianteId).ValueGeneratedOnAdd();

            entity.Property(x => x.PresentacionGramos).IsRequired();
            entity.Property(x => x.Molienda).IsRequired();
            entity.Property(x => x.Precio).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(x => x.SKU).HasMaxLength(60).IsRequired();
            entity.Property(x => x.Activo).HasDefaultValue(true).IsRequired();
            entity.Property(x => x.StockPublico).HasDefaultValue(0).IsRequired();

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();
            entity.Property(x => x.ActualizadoEn).HasColumnType("datetime2(7)");
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(x => new { x.ProductoPublicoId, x.PresentacionGramos, x.Molienda })
                .IsUnique()
                .HasDatabaseName("UQ_Web_ProductosPublicoVariantes_ProductoGramajeMolienda");
        });
    }

    private static void ConfigureArticuloHistoria(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArticuloHistoria>(entity =>
        {
            entity.ToTable("ArticulosHistoria", schema: "Web", table =>
            {
                table.HasCheckConstraint(
                    "CK_Web_ArticulosHistoria_Estado",
                    "[Estado] IN (1, 2, 3)");
            });
            entity.HasKey(x => x.ArticuloHistoriaId);
            entity.Property(x => x.ArticuloHistoriaId).ValueGeneratedOnAdd();

            entity.Property(x => x.Slug).HasMaxLength(120).IsRequired();
            entity.HasIndex(x => x.Slug)
                .IsUnique()
                .HasDatabaseName("UQ_Web_ArticulosHistoria_Slug");

            entity.Property(x => x.Titulo).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Extracto).HasMaxLength(1000);
            entity.Property(x => x.Contenido).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(x => x.ImagenPortadaId);
            entity.HasOne(x => x.ImagenPortada)
                .WithMany()
                .HasForeignKey(x => x.ImagenPortadaId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.Property(x => x.Categoria).HasMaxLength(80);
            entity.Property(x => x.Tags).HasMaxLength(2000).IsRequired();
            entity.Property(x => x.Autor).HasMaxLength(120);
            entity.Property(x => x.Estado)
                .HasDefaultValue(EstadoContenidoPublico.Borrador)
                .IsRequired();
            entity.Property(x => x.Destacado).HasDefaultValue(false).IsRequired();
            entity.Property(x => x.PublicadoEn).HasColumnType("datetime2(7)");
            entity.Property(x => x.SeoTitle).HasMaxLength(200);
            entity.Property(x => x.SeoDescription).HasMaxLength(400);

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();
            entity.Property(x => x.ActualizadoEn).HasColumnType("datetime2(7)");
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(x => new { x.Estado, x.PublicadoEn })
                .HasDatabaseName("IX_Web_ArticulosHistoria_EstadoPublicadoEn");
            entity.HasIndex(x => x.ImagenPortadaId)
                .HasDatabaseName("IX_Web_ArticulosHistoria_ImagenPortadaId");
        });
    }

    private static void ConfigureRecursoMultimedia(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RecursoMultimedia>(entity =>
        {
            entity.ToTable("RecursosMultimedia", schema: "Web");
            entity.HasKey(x => x.RecursoMultimediaId);
            entity.Property(x => x.RecursoMultimediaId).ValueGeneratedOnAdd();

            entity.Property(x => x.BlobName).HasMaxLength(400).IsRequired();
            entity.HasIndex(x => x.BlobName)
                .IsUnique()
                .HasDatabaseName("UQ_Web_RecursosMultimedia_BlobName");

            entity.Property(x => x.Url).HasMaxLength(600).IsRequired();
            entity.Property(x => x.Mime).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Alt).HasMaxLength(300);
            entity.Property(x => x.Credito).HasMaxLength(200);
            entity.Property(x => x.BlurHash).HasMaxLength(100);
            entity.Property(x => x.PuntoFocal).HasMaxLength(40);
            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();
        });
    }

    private static void ConfigurePedidoPublico(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PedidoPublico>(entity =>
        {
            entity.ToTable("PedidosPublicos", schema: "Web", table =>
            {
                table.HasCheckConstraint(
                    "CK_Web_PedidosPublicos_Estado",
                    "[Estado] IN (1, 2, 3, 4, 5, 6)");
                table.HasCheckConstraint(
                    "CK_Web_PedidosPublicos_EstadoPago",
                    "[EstadoPago] IN (1, 2, 3, 4)");
                table.HasCheckConstraint(
                    "CK_Web_PedidosPublicos_MetodoEntrega",
                    "[MetodoEntrega] IN (1, 2)");
                table.HasCheckConstraint(
                    "CK_Web_PedidosPublicos_MetodoPago",
                    "[MetodoPago] IN (1, 2, 3)");
                table.HasCheckConstraint(
                    "CK_Web_PedidosPublicos_Totales",
                    "[Subtotal] >= 0 AND [Envio] >= 0 AND [Total] >= 0 AND [Total] = [Subtotal] + [Envio]");
            });
            entity.HasKey(x => x.PedidoPublicoId);
            entity.Property(x => x.PedidoPublicoId).ValueGeneratedOnAdd();

            entity.Property(x => x.CodigoPublico).HasMaxLength(32).IsRequired();
            entity.HasIndex(x => x.CodigoPublico)
                .IsUnique()
                .HasDatabaseName("UQ_Web_PedidosPublicos_CodigoPublico");

            entity.Property(x => x.TokenConsultaHash).HasMaxLength(64).IsRequired();
            entity.HasIndex(x => x.TokenConsultaHash)
                .HasDatabaseName("IX_Web_PedidosPublicos_TokenConsultaHash");

            entity.Property(x => x.TokenConsultaExpiraEn)
                .HasColumnType("datetime2(7)")
                .IsRequired();

            entity.Property(x => x.Estado)
                .HasDefaultValue(EstadoPedidoPublico.Nuevo)
                .IsRequired();
            entity.Property(x => x.EstadoPago)
                .HasDefaultValue(EstadoPagoPedidoPublico.Pendiente)
                .IsRequired();

            entity.Property(x => x.ClienteNombre).HasMaxLength(150).IsRequired();
            entity.Property(x => x.ClienteEmail).HasMaxLength(150).IsRequired();
            entity.Property(x => x.ClienteTelefono).HasMaxLength(30).IsRequired();
            entity.Property(x => x.ClienteDocumento).HasMaxLength(30);
            entity.Property(x => x.MetodoEntrega).IsRequired();
            entity.Property(x => x.DireccionEntrega).HasMaxLength(250);
            entity.Property(x => x.Ciudad).HasMaxLength(100);
            entity.Property(x => x.Departamento).HasMaxLength(100);
            entity.Property(x => x.CodigoPostal).HasMaxLength(20);
            entity.Property(x => x.MetodoPago).IsRequired();
            entity.Property(x => x.Moneda).HasMaxLength(3).HasDefaultValue("COP").IsRequired();
            entity.Property(x => x.Subtotal).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(x => x.Envio).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(x => x.Total).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(x => x.IdempotencyKey).HasMaxLength(128);
            entity.HasIndex(x => x.IdempotencyKey)
                .IsUnique()
                .HasFilter("[IdempotencyKey] IS NOT NULL")
                .HasDatabaseName("UQ_Web_PedidosPublicos_IdempotencyKey");
            entity.Property(x => x.Notas).HasMaxLength(500);
            entity.Property(x => x.AceptaHabeasData).IsRequired();
            entity.Property(x => x.UtmSource).HasMaxLength(100);
            entity.Property(x => x.UtmMedium).HasMaxLength(100);
            entity.Property(x => x.UtmCampaign).HasMaxLength(100);

            entity.Property(x => x.VentaId);
            entity.HasOne(x => x.Venta)
                .WithMany()
                .HasForeignKey(x => x.VentaId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.VentaId)
                .HasDatabaseName("IX_Web_PedidosPublicos_VentaId");

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();
            entity.Property(x => x.ActualizadoEn).HasColumnType("datetime2(7)");
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(x => x.CreadoEn)
                .HasDatabaseName("IX_Web_PedidosPublicos_CreadoEn");
            entity.HasIndex(x => x.Estado)
                .HasDatabaseName("IX_Web_PedidosPublicos_Estado");

            entity.HasMany(x => x.Items)
                .WithOne(x => x.PedidoPublico)
                .HasForeignKey(x => x.PedidoPublicoId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(x => x.Eventos)
                .WithOne(x => x.PedidoPublico)
                .HasForeignKey(x => x.PedidoPublicoId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigurePedidoPublicoItem(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PedidoPublicoItem>(entity =>
        {
            entity.ToTable("PedidosPublicosItems", schema: "Web", table =>
            {
                table.HasCheckConstraint(
                    "CK_Web_PedidosPublicosItems_Cantidad",
                    "[Cantidad] > 0");
                table.HasCheckConstraint(
                    "CK_Web_PedidosPublicosItems_Montos",
                    "[PrecioUnitario] >= 0 AND [Subtotal] >= 0");
            });
            entity.HasKey(x => x.PedidoPublicoItemId);
            entity.Property(x => x.PedidoPublicoItemId).ValueGeneratedOnAdd();

            entity.Property(x => x.ProductoPublicoVarianteId);
            entity.HasOne(x => x.ProductoPublicoVariante)
                .WithMany()
                .HasForeignKey(x => x.ProductoPublicoVarianteId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.Property(x => x.NombreProducto).HasMaxLength(150).IsRequired();
            entity.Property(x => x.SlugProducto).HasMaxLength(120).IsRequired();
            entity.Property(x => x.PresentacionGramos).IsRequired();
            entity.Property(x => x.Molienda).IsRequired();
            entity.Property(x => x.PrecioUnitario).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(x => x.Cantidad).IsRequired();
            entity.Property(x => x.Subtotal).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(x => x.LoteCafeId);
            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.HasIndex(x => x.PedidoPublicoId)
                .HasDatabaseName("IX_Web_PedidosPublicosItems_PedidoPublicoId");
            entity.HasIndex(x => x.ProductoPublicoVarianteId)
                .HasDatabaseName("IX_Web_PedidosPublicosItems_ProductoPublicoVarianteId");
            entity.HasIndex(x => x.LoteCafeId)
                .HasDatabaseName("IX_Web_PedidosPublicosItems_LoteCafeId");
        });
    }

    private static void ConfigurePedidoPublicoEvento(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PedidoPublicoEvento>(entity =>
        {
            entity.ToTable("PedidosPublicosEventos", schema: "Web");
            entity.HasKey(x => x.PedidoPublicoEventoId);
            entity.Property(x => x.PedidoPublicoEventoId).ValueGeneratedOnAdd();

            entity.Property(x => x.TipoEvento).IsRequired();
            entity.Property(x => x.UsuarioId);
            entity.HasOne<Usuario>()
                .WithMany()
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.VentaId);
            entity.HasOne(x => x.Venta)
                .WithMany()
                .HasForeignKey(x => x.VentaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.FechaEvento)
                .HasColumnType("datetime2(7)")
                .IsRequired();
            entity.Property(x => x.Nota).HasMaxLength(1000);
            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();

            entity.HasIndex(x => new { x.PedidoPublicoId, x.FechaEvento })
                .HasDatabaseName("IX_Web_PedidosPublicosEventos_PedidoFecha");
        });
    }

    private static void ConfigureAjusteSitio(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AjusteSitio>(entity =>
        {
            entity.ToTable("AjustesSitio", schema: "Web", table =>
            {
                table.HasCheckConstraint(
                    "CK_Web_AjustesSitio_FilaUnica",
                    "[AjusteSitioId] = 1");
                table.HasCheckConstraint(
                    "CK_Web_AjustesSitio_Valores",
                    "[TarifaEnvio] >= 0 AND [UmbralEnvioGratis] >= 0");
            });
            entity.HasKey(x => x.AjusteSitioId);
            entity.Property(x => x.AjusteSitioId).ValueGeneratedNever();

            entity.Property(x => x.TarifaEnvio).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(x => x.UmbralEnvioGratis).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(x => x.HabilitarRecogida).HasDefaultValue(true).IsRequired();
            entity.Property(x => x.ContactoEmail).HasMaxLength(150);
            entity.Property(x => x.WhatsApp).HasMaxLength(30);
            entity.Property(x => x.Telefono).HasMaxLength(30);
            entity.Property(x => x.InstagramUrl).HasMaxLength(300);
            entity.Property(x => x.FacebookUrl).HasMaxLength(300);
            entity.Property(x => x.TikTokUrl).HasMaxLength(300);
            entity.Property(x => x.TextoLegalPrivacidad).HasColumnType("nvarchar(max)");
            entity.Property(x => x.TextoLegalTerminos).HasColumnType("nvarchar(max)");
            entity.Property(x => x.TextoLegalEnvios).HasColumnType("nvarchar(max)");
            entity.Property(x => x.SeoTituloGlobal).HasMaxLength(200);
            entity.Property(x => x.SeoDescripcionGlobal).HasMaxLength(400);

            entity.Property(x => x.CreadoEn)
                .HasColumnType("datetime2(7)")
                .HasDefaultValueSql("sysutcdatetime()")
                .ValueGeneratedOnAdd()
                .IsRequired();
            entity.Property(x => x.ActualizadoEn).HasColumnType("datetime2(7)");
            entity.Property(x => x.RowVersion).IsRowVersion();
        });
    }
}
