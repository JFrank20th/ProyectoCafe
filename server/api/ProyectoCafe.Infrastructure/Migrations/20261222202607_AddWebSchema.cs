using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddWebSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Web");

            migrationBuilder.CreateTable(
                name: "AjustesSitio",
                schema: "Web",
                columns: table => new
                {
                    AjusteSitioId = table.Column<int>(type: "int", nullable: false),
                    TarifaEnvio = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    UmbralEnvioGratis = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    HabilitarRecogida = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    ContactoEmail = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    WhatsApp = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Telefono = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    InstagramUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    FacebookUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    TikTokUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    TextoLegalPrivacidad = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TextoLegalTerminos = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TextoLegalEnvios = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SeoTituloGlobal = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SeoDescripcionGlobal = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AjustesSitio", x => x.AjusteSitioId);
                    table.CheckConstraint("CK_Web_AjustesSitio_FilaUnica", "[AjusteSitioId] = 1");
                    table.CheckConstraint("CK_Web_AjustesSitio_Valores", "[TarifaEnvio] >= 0 AND [UmbralEnvioGratis] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "PedidosPublicos",
                schema: "Web",
                columns: table => new
                {
                    PedidoPublicoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CodigoPublico = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    TokenConsultaHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    TokenConsultaExpiraEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    EstadoPago = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    ClienteNombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ClienteEmail = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ClienteTelefono = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ClienteDocumento = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    MetodoEntrega = table.Column<int>(type: "int", nullable: false),
                    DireccionEntrega = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    Ciudad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Departamento = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CodigoPostal = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    MetodoPago = table.Column<int>(type: "int", nullable: false),
                    Moneda = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false, defaultValue: "COP"),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Envio = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    Notas = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AceptaHabeasData = table.Column<bool>(type: "bit", nullable: false),
                    UtmSource = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UtmMedium = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UtmCampaign = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    VentaId = table.Column<int>(type: "int", nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PedidosPublicos", x => x.PedidoPublicoId);
                    table.CheckConstraint("CK_Web_PedidosPublicos_Estado", "[Estado] IN (1, 2, 3, 4, 5, 6)");
                    table.CheckConstraint("CK_Web_PedidosPublicos_EstadoPago", "[EstadoPago] IN (1, 2, 3, 4)");
                    table.CheckConstraint("CK_Web_PedidosPublicos_MetodoEntrega", "[MetodoEntrega] IN (1, 2)");
                    table.CheckConstraint("CK_Web_PedidosPublicos_MetodoPago", "[MetodoPago] IN (1, 2, 3)");
                    table.CheckConstraint("CK_Web_PedidosPublicos_Totales", "[Subtotal] >= 0 AND [Envio] >= 0 AND [Total] >= 0 AND [Total] = [Subtotal] + [Envio]");
                    table.ForeignKey(
                        name: "FK_PedidosPublicos_Ventas_VentaId",
                        column: x => x.VentaId,
                        principalSchema: "Ventas",
                        principalTable: "Ventas",
                        principalColumn: "VentaId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductosPublicos",
                schema: "Web",
                columns: table => new
                {
                    ProductoPublicoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Slug = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    TituloEditorial = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Resumen = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Historia = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NotasCata = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AlturaMsnm = table.Column<int>(type: "int", nullable: true),
                    VariedadTexto = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Proceso = table.Column<int>(type: "int", nullable: false),
                    Cosecha = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Tueste = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Finca = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Region = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ProductorPublico = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    LoteCafeId = table.Column<int>(type: "int", nullable: true),
                    Estado = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Destacado = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    Orden = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    SeoTitle = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SeoDescription = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductosPublicos", x => x.ProductoPublicoId);
                    table.CheckConstraint("CK_Web_ProductosPublicos_Altura", "[AlturaMsnm] IS NULL OR ([AlturaMsnm] >= 0 AND [AlturaMsnm] <= 9000)");
                    table.CheckConstraint("CK_Web_ProductosPublicos_Estado", "[Estado] IN (1, 2, 3)");
                    table.CheckConstraint("CK_Web_ProductosPublicos_Proceso", "[Proceso] IN (1, 2, 3)");
                    table.ForeignKey(
                        name: "FK_ProductosPublicos_LotesCafeTerminado_LoteCafeId",
                        column: x => x.LoteCafeId,
                        principalSchema: "Inventario",
                        principalTable: "LotesCafeTerminado",
                        principalColumn: "LoteCafeId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RecursosMultimedia",
                schema: "Web",
                columns: table => new
                {
                    RecursoMultimediaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BlobName = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    Url = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: false),
                    Ancho = table.Column<int>(type: "int", nullable: true),
                    Alto = table.Column<int>(type: "int", nullable: true),
                    Mime = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Alt = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Credito = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    BlurHash = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PuntoFocal = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecursosMultimedia", x => x.RecursoMultimediaId);
                });

            migrationBuilder.CreateTable(
                name: "PedidosPublicosEventos",
                schema: "Web",
                columns: table => new
                {
                    PedidoPublicoEventoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PedidoPublicoId = table.Column<int>(type: "int", nullable: false),
                    TipoEvento = table.Column<int>(type: "int", nullable: false),
                    EstadoAnterior = table.Column<int>(type: "int", nullable: true),
                    EstadoNuevo = table.Column<int>(type: "int", nullable: true),
                    EstadoPagoAnterior = table.Column<int>(type: "int", nullable: true),
                    EstadoPagoNuevo = table.Column<int>(type: "int", nullable: true),
                    UsuarioId = table.Column<int>(type: "int", nullable: true),
                    VentaId = table.Column<int>(type: "int", nullable: true),
                    FechaEvento = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                    Nota = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PedidosPublicosEventos", x => x.PedidoPublicoEventoId);
                    table.ForeignKey(
                        name: "FK_PedidosPublicosEventos_PedidosPublicos_PedidoPublicoId",
                        column: x => x.PedidoPublicoId,
                        principalSchema: "Web",
                        principalTable: "PedidosPublicos",
                        principalColumn: "PedidoPublicoId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PedidosPublicosEventos_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PedidosPublicosEventos_Ventas_VentaId",
                        column: x => x.VentaId,
                        principalSchema: "Ventas",
                        principalTable: "Ventas",
                        principalColumn: "VentaId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductosPublicoVariantes",
                schema: "Web",
                columns: table => new
                {
                    ProductoPublicoVarianteId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductoPublicoId = table.Column<int>(type: "int", nullable: false),
                    PresentacionGramos = table.Column<int>(type: "int", nullable: false),
                    Molienda = table.Column<int>(type: "int", nullable: false),
                    Precio = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    SKU = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    StockPublico = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductosPublicoVariantes", x => x.ProductoPublicoVarianteId);
                    table.CheckConstraint("CK_Web_ProductosPublicoVariantes_Molienda", "[Molienda] IN (1, 2, 3, 4, 5, 6, 7)");
                    table.CheckConstraint("CK_Web_ProductosPublicoVariantes_Precio", "[Precio] > 0");
                    table.CheckConstraint("CK_Web_ProductosPublicoVariantes_Presentacion", "[PresentacionGramos] IN (250, 340, 500, 1000)");
                    table.CheckConstraint("CK_Web_ProductosPublicoVariantes_Stock", "[StockPublico] >= 0");
                    table.ForeignKey(
                        name: "FK_ProductosPublicoVariantes_ProductosPublicos_ProductoPublicoId",
                        column: x => x.ProductoPublicoId,
                        principalSchema: "Web",
                        principalTable: "ProductosPublicos",
                        principalColumn: "ProductoPublicoId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ArticulosHistoria",
                schema: "Web",
                columns: table => new
                {
                    ArticuloHistoriaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Slug = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Titulo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Extracto = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Contenido = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ImagenPortadaId = table.Column<int>(type: "int", nullable: true),
                    Categoria = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    Tags = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Autor = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Estado = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Destacado = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    PublicadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    SeoTitle = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SeoDescription = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ArticulosHistoria", x => x.ArticuloHistoriaId);
                    table.CheckConstraint("CK_Web_ArticulosHistoria_Estado", "[Estado] IN (1, 2, 3)");
                    table.ForeignKey(
                        name: "FK_ArticulosHistoria_RecursosMultimedia_ImagenPortadaId",
                        column: x => x.ImagenPortadaId,
                        principalSchema: "Web",
                        principalTable: "RecursosMultimedia",
                        principalColumn: "RecursoMultimediaId",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "PedidosPublicosItems",
                schema: "Web",
                columns: table => new
                {
                    PedidoPublicoItemId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PedidoPublicoId = table.Column<int>(type: "int", nullable: false),
                    ProductoPublicoVarianteId = table.Column<int>(type: "int", nullable: true),
                    NombreProducto = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    SlugProducto = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    PresentacionGramos = table.Column<int>(type: "int", nullable: false),
                    Molienda = table.Column<int>(type: "int", nullable: false),
                    PrecioUnitario = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Cantidad = table.Column<int>(type: "int", nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    LoteCafeId = table.Column<int>(type: "int", nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PedidosPublicosItems", x => x.PedidoPublicoItemId);
                    table.CheckConstraint("CK_Web_PedidosPublicosItems_Cantidad", "[Cantidad] > 0");
                    table.CheckConstraint("CK_Web_PedidosPublicosItems_Montos", "[PrecioUnitario] >= 0 AND [Subtotal] >= 0");
                    table.ForeignKey(
                        name: "FK_PedidosPublicosItems_PedidosPublicos_PedidoPublicoId",
                        column: x => x.PedidoPublicoId,
                        principalSchema: "Web",
                        principalTable: "PedidosPublicos",
                        principalColumn: "PedidoPublicoId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PedidosPublicosItems_ProductosPublicoVariantes_ProductoPublicoVarianteId",
                        column: x => x.ProductoPublicoVarianteId,
                        principalSchema: "Web",
                        principalTable: "ProductosPublicoVariantes",
                        principalColumn: "ProductoPublicoVarianteId",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Web_ArticulosHistoria_EstadoPublicadoEn",
                schema: "Web",
                table: "ArticulosHistoria",
                columns: new[] { "Estado", "PublicadoEn" });

            migrationBuilder.CreateIndex(
                name: "IX_Web_ArticulosHistoria_ImagenPortadaId",
                schema: "Web",
                table: "ArticulosHistoria",
                column: "ImagenPortadaId");

            migrationBuilder.CreateIndex(
                name: "UQ_Web_ArticulosHistoria_Slug",
                schema: "Web",
                table: "ArticulosHistoria",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Web_PedidosPublicos_CreadoEn",
                schema: "Web",
                table: "PedidosPublicos",
                column: "CreadoEn");

            migrationBuilder.CreateIndex(
                name: "IX_Web_PedidosPublicos_Estado",
                schema: "Web",
                table: "PedidosPublicos",
                column: "Estado");

            migrationBuilder.CreateIndex(
                name: "IX_Web_PedidosPublicos_TokenConsultaHash",
                schema: "Web",
                table: "PedidosPublicos",
                column: "TokenConsultaHash");

            migrationBuilder.CreateIndex(
                name: "IX_Web_PedidosPublicos_VentaId",
                schema: "Web",
                table: "PedidosPublicos",
                column: "VentaId");

            migrationBuilder.CreateIndex(
                name: "UQ_Web_PedidosPublicos_CodigoPublico",
                schema: "Web",
                table: "PedidosPublicos",
                column: "CodigoPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Web_PedidosPublicos_IdempotencyKey",
                schema: "Web",
                table: "PedidosPublicos",
                column: "IdempotencyKey",
                unique: true,
                filter: "[IdempotencyKey] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PedidosPublicosEventos_UsuarioId",
                schema: "Web",
                table: "PedidosPublicosEventos",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_PedidosPublicosEventos_VentaId",
                schema: "Web",
                table: "PedidosPublicosEventos",
                column: "VentaId");

            migrationBuilder.CreateIndex(
                name: "IX_Web_PedidosPublicosEventos_PedidoFecha",
                schema: "Web",
                table: "PedidosPublicosEventos",
                columns: new[] { "PedidoPublicoId", "FechaEvento" });

            migrationBuilder.CreateIndex(
                name: "IX_Web_PedidosPublicosItems_LoteCafeId",
                schema: "Web",
                table: "PedidosPublicosItems",
                column: "LoteCafeId");

            migrationBuilder.CreateIndex(
                name: "IX_Web_PedidosPublicosItems_PedidoPublicoId",
                schema: "Web",
                table: "PedidosPublicosItems",
                column: "PedidoPublicoId");

            migrationBuilder.CreateIndex(
                name: "IX_Web_PedidosPublicosItems_ProductoPublicoVarianteId",
                schema: "Web",
                table: "PedidosPublicosItems",
                column: "ProductoPublicoVarianteId");

            migrationBuilder.CreateIndex(
                name: "IX_Web_ProductosPublicos_EstadoOrden",
                schema: "Web",
                table: "ProductosPublicos",
                columns: new[] { "Estado", "Orden" });

            migrationBuilder.CreateIndex(
                name: "IX_Web_ProductosPublicos_LoteCafeId",
                schema: "Web",
                table: "ProductosPublicos",
                column: "LoteCafeId");

            migrationBuilder.CreateIndex(
                name: "UQ_Web_ProductosPublicos_Slug",
                schema: "Web",
                table: "ProductosPublicos",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Web_ProductosPublicoVariantes_ProductoGramajeMolienda",
                schema: "Web",
                table: "ProductosPublicoVariantes",
                columns: new[] { "ProductoPublicoId", "PresentacionGramos", "Molienda" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Web_RecursosMultimedia_BlobName",
                schema: "Web",
                table: "RecursosMultimedia",
                column: "BlobName",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AjustesSitio",
                schema: "Web");

            migrationBuilder.DropTable(
                name: "ArticulosHistoria",
                schema: "Web");

            migrationBuilder.DropTable(
                name: "PedidosPublicosEventos",
                schema: "Web");

            migrationBuilder.DropTable(
                name: "PedidosPublicosItems",
                schema: "Web");

            migrationBuilder.DropTable(
                name: "RecursosMultimedia",
                schema: "Web");

            migrationBuilder.DropTable(
                name: "PedidosPublicos",
                schema: "Web");

            migrationBuilder.DropTable(
                name: "ProductosPublicoVariantes",
                schema: "Web");

            migrationBuilder.DropTable(
                name: "ProductosPublicos",
                schema: "Web");
        }
    }
}
