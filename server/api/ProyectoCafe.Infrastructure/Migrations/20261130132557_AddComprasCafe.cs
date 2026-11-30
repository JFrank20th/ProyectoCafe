using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoCafe.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddComprasCafe : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Compras");

            migrationBuilder.CreateTable(
                name: "Caficultores",
                schema: "Compras",
                columns: table => new
                {
                    CaficultorId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TipoIdentificacion = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    NumeroIdentificacion = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Telefono = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Vereda = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Finca = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Observacion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    Estado = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Caficultores", x => x.CaficultorId);
                });

            migrationBuilder.CreateTable(
                name: "IncentivosCompraCafe",
                schema: "Compras",
                columns: table => new
                {
                    IncentivoCompraCafeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Modalidad = table.Column<int>(type: "int", nullable: false),
                    Valor = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IncentivosCompraCafe", x => x.IncentivoCompraCafeId);
                    table.CheckConstraint("CK_Compras_IncentivosCompraCafe_Valor", "[Valor] > 0");
                });

            migrationBuilder.CreateTable(
                name: "PreciosCompraCafe",
                schema: "Compras",
                columns: table => new
                {
                    PrecioCompraCafeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FechaVigencia = table.Column<DateTime>(type: "date", nullable: false),
                    PrecioCarga = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PreciosCompraCafe", x => x.PrecioCompraCafeId);
                    table.CheckConstraint("CK_Compras_PreciosCompraCafe_PrecioCarga", "[PrecioCarga] > 0");
                });

            migrationBuilder.CreateTable(
                name: "TiposCompraCafe",
                schema: "Compras",
                columns: table => new
                {
                    TipoCompraCafeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    RequiereSecado = table.Column<bool>(type: "bit", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TiposCompraCafe", x => x.TipoCompraCafeId);
                });

            migrationBuilder.CreateTable(
                name: "ComprasCafe",
                schema: "Compras",
                columns: table => new
                {
                    CompraCafeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NumeroCompra = table.Column<int>(type: "int", nullable: false),
                    FechaCompra = table.Column<DateTime>(type: "date", nullable: false),
                    CaficultorId = table.Column<int>(type: "int", nullable: false),
                    TipoCompraCafeId = table.Column<int>(type: "int", nullable: false),
                    PesoInicialKg = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    CaficultorNombreAplicado = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    CaficultorIdentificacionAplicada = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TipoCompraCodigoAplicado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TipoCompraNombreAplicado = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    RequiereSecadoAplicado = table.Column<bool>(type: "bit", nullable: false),
                    PrecioCompraCafeId = table.Column<int>(type: "int", nullable: false),
                    PrecioCargaAplicado = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PesoCargaKgAplicado = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    ValorBase = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ValorIncentivos = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TotalPagar = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Observacion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    RegistradoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComprasCafe", x => x.CompraCafeId);
                    table.CheckConstraint("CK_Compras_ComprasCafe_PesoCargaKgAplicado", "[PesoCargaKgAplicado] > 0");
                    table.CheckConstraint("CK_Compras_ComprasCafe_PesoInicialKg", "[PesoInicialKg] > 0");
                    table.CheckConstraint("CK_Compras_ComprasCafe_PrecioCargaAplicado", "[PrecioCargaAplicado] > 0");
                    table.CheckConstraint("CK_Compras_ComprasCafe_TotalPagar", "[TotalPagar] >= 0");
                    table.CheckConstraint("CK_Compras_ComprasCafe_TotalPagarFormula", "[TotalPagar] = [ValorBase] + [ValorIncentivos]");
                    table.CheckConstraint("CK_Compras_ComprasCafe_ValorBase", "[ValorBase] >= 0");
                    table.CheckConstraint("CK_Compras_ComprasCafe_ValorIncentivos", "[ValorIncentivos] >= 0");
                    table.ForeignKey(
                        name: "FK_ComprasCafe_Caficultores_CaficultorId",
                        column: x => x.CaficultorId,
                        principalSchema: "Compras",
                        principalTable: "Caficultores",
                        principalColumn: "CaficultorId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComprasCafe_PreciosCompraCafe_PrecioCompraCafeId",
                        column: x => x.PrecioCompraCafeId,
                        principalSchema: "Compras",
                        principalTable: "PreciosCompraCafe",
                        principalColumn: "PrecioCompraCafeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComprasCafe_TiposCompraCafe_TipoCompraCafeId",
                        column: x => x.TipoCompraCafeId,
                        principalSchema: "Compras",
                        principalTable: "TiposCompraCafe",
                        principalColumn: "TipoCompraCafeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComprasCafe_Usuarios_RegistradoPorUsuarioId",
                        column: x => x.RegistradoPorUsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ComprasCafeIncentivos",
                schema: "Compras",
                columns: table => new
                {
                    CompraCafeIncentivoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompraCafeId = table.Column<int>(type: "int", nullable: false),
                    IncentivoCompraCafeId = table.Column<int>(type: "int", nullable: false),
                    CodigoAplicado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NombreAplicado = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ModalidadAplicada = table.Column<int>(type: "int", nullable: false),
                    ValorAplicado = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    MontoCalculado = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComprasCafeIncentivos", x => x.CompraCafeIncentivoId);
                    table.CheckConstraint("CK_Compras_ComprasCafeIncentivos_MontoCalculado", "[MontoCalculado] >= 0");
                    table.CheckConstraint("CK_Compras_ComprasCafeIncentivos_ValorAplicado", "[ValorAplicado] > 0");
                    table.ForeignKey(
                        name: "FK_ComprasCafeIncentivos_ComprasCafe_CompraCafeId",
                        column: x => x.CompraCafeId,
                        principalSchema: "Compras",
                        principalTable: "ComprasCafe",
                        principalColumn: "CompraCafeId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ComprasCafeIncentivos_IncentivosCompraCafe_IncentivoCompraCafeId",
                        column: x => x.IncentivoCompraCafeId,
                        principalSchema: "Compras",
                        principalTable: "IncentivosCompraCafe",
                        principalColumn: "IncentivoCompraCafeId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EventosCompraCafe",
                schema: "Compras",
                columns: table => new
                {
                    CompraCafeEventoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompraCafeId = table.Column<int>(type: "int", nullable: false),
                    TipoEvento = table.Column<int>(type: "int", nullable: false),
                    FechaEvento = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    UsuarioId = table.Column<int>(type: "int", nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventosCompraCafe", x => x.CompraCafeEventoId);
                    table.ForeignKey(
                        name: "FK_EventosCompraCafe_ComprasCafe_CompraCafeId",
                        column: x => x.CompraCafeId,
                        principalSchema: "Compras",
                        principalTable: "ComprasCafe",
                        principalColumn: "CompraCafeId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EventosCompraCafe_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SecadosCompraCafe",
                schema: "Compras",
                columns: table => new
                {
                    SecadoCompraCafeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompraCafeId = table.Column<int>(type: "int", nullable: false),
                    FechaRecoleccion = table.Column<DateTime>(type: "date", nullable: false),
                    PesoFinalKg = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    FechaPesajeFinal = table.Column<DateTime>(type: "date", nullable: true),
                    ReduccionKg = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    ReduccionPorcentaje = table.Column<decimal>(type: "decimal(9,4)", nullable: false),
                    Observacion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    RegistradoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "sysdatetime()"),
                    ActualizadoEn = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SecadosCompraCafe", x => x.SecadoCompraCafeId);
                    table.CheckConstraint("CK_Compras_SecadosCompraCafe_PesoFinalKg", "[PesoFinalKg] > 0");
                    table.CheckConstraint("CK_Compras_SecadosCompraCafe_ReduccionKg", "[ReduccionKg] >= 0");
                    table.CheckConstraint("CK_Compras_SecadosCompraCafe_ReduccionPorcentaje", "[ReduccionPorcentaje] >= 0 AND [ReduccionPorcentaje] <= 100");
                    table.ForeignKey(
                        name: "FK_SecadosCompraCafe_ComprasCafe_CompraCafeId",
                        column: x => x.CompraCafeId,
                        principalSchema: "Compras",
                        principalTable: "ComprasCafe",
                        principalColumn: "CompraCafeId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SecadosCompraCafe_Usuarios_RegistradoPorUsuarioId",
                        column: x => x.RegistradoPorUsuarioId,
                        principalSchema: "Seguridad",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Compras_Caficultores_Nombre",
                schema: "Compras",
                table: "Caficultores",
                column: "Nombre");

            migrationBuilder.CreateIndex(
                name: "UQ_Compras_Caficultores_NumeroIdentificacion",
                schema: "Compras",
                table: "Caficultores",
                column: "NumeroIdentificacion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Compras_ComprasCafe_CaficultorId",
                schema: "Compras",
                table: "ComprasCafe",
                column: "CaficultorId");

            migrationBuilder.CreateIndex(
                name: "IX_Compras_ComprasCafe_Estado",
                schema: "Compras",
                table: "ComprasCafe",
                column: "Estado");

            migrationBuilder.CreateIndex(
                name: "IX_Compras_ComprasCafe_FechaCompra",
                schema: "Compras",
                table: "ComprasCafe",
                column: "FechaCompra");

            migrationBuilder.CreateIndex(
                name: "IX_Compras_ComprasCafe_TipoCompraCafeId",
                schema: "Compras",
                table: "ComprasCafe",
                column: "TipoCompraCafeId");

            migrationBuilder.CreateIndex(
                name: "IX_ComprasCafe_PrecioCompraCafeId",
                schema: "Compras",
                table: "ComprasCafe",
                column: "PrecioCompraCafeId");

            migrationBuilder.CreateIndex(
                name: "IX_ComprasCafe_RegistradoPorUsuarioId",
                schema: "Compras",
                table: "ComprasCafe",
                column: "RegistradoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "UQ_Compras_ComprasCafe_NumeroCompra",
                schema: "Compras",
                table: "ComprasCafe",
                column: "NumeroCompra",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComprasCafeIncentivos_IncentivoCompraCafeId",
                schema: "Compras",
                table: "ComprasCafeIncentivos",
                column: "IncentivoCompraCafeId");

            migrationBuilder.CreateIndex(
                name: "UQ_Compras_ComprasCafeIncentivos_CompraIncentivo",
                schema: "Compras",
                table: "ComprasCafeIncentivos",
                columns: new[] { "CompraCafeId", "IncentivoCompraCafeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Compras_EventosCompraCafe_CompraFecha",
                schema: "Compras",
                table: "EventosCompraCafe",
                columns: new[] { "CompraCafeId", "FechaEvento" });

            migrationBuilder.CreateIndex(
                name: "IX_EventosCompraCafe_UsuarioId",
                schema: "Compras",
                table: "EventosCompraCafe",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "UQ_Compras_IncentivosCompraCafe_Codigo",
                schema: "Compras",
                table: "IncentivosCompraCafe",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Compras_IncentivosCompraCafe_Nombre",
                schema: "Compras",
                table: "IncentivosCompraCafe",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Compras_PreciosCompraCafe_FechaVigencia",
                schema: "Compras",
                table: "PreciosCompraCafe",
                column: "FechaVigencia",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SecadosCompraCafe_RegistradoPorUsuarioId",
                schema: "Compras",
                table: "SecadosCompraCafe",
                column: "RegistradoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "UQ_Compras_SecadosCompraCafe_CompraCafeId",
                schema: "Compras",
                table: "SecadosCompraCafe",
                column: "CompraCafeId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Compras_TiposCompraCafe_Codigo",
                schema: "Compras",
                table: "TiposCompraCafe",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Compras_TiposCompraCafe_Nombre",
                schema: "Compras",
                table: "TiposCompraCafe",
                column: "Nombre",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ComprasCafeIncentivos",
                schema: "Compras");

            migrationBuilder.DropTable(
                name: "EventosCompraCafe",
                schema: "Compras");

            migrationBuilder.DropTable(
                name: "SecadosCompraCafe",
                schema: "Compras");

            migrationBuilder.DropTable(
                name: "IncentivosCompraCafe",
                schema: "Compras");

            migrationBuilder.DropTable(
                name: "ComprasCafe",
                schema: "Compras");

            migrationBuilder.DropTable(
                name: "Caficultores",
                schema: "Compras");

            migrationBuilder.DropTable(
                name: "PreciosCompraCafe",
                schema: "Compras");

            migrationBuilder.DropTable(
                name: "TiposCompraCafe",
                schema: "Compras");
        }
    }
}
