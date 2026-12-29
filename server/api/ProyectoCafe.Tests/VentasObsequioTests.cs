using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class VentasObsequioTests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    public VentasObsequioTests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }
    private static readonly (string Modulo, string Accion)[] BasePermissions =
    [
        (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
        (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
        (Permissions.Modulos.VentasVentas, Permissions.Actions.Cancelar),
        (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
        (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
        (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver),
    ];

    private static readonly (string Modulo, string Accion)[] WithObsequio =
    [
        .. BasePermissions,
        (Permissions.Modulos.VentasVentas, Permissions.Actions.Obsequio),
    ];

    [Fact]
    public async Task VentaMixta_SumaSoloPagadas_CongelaObsequioYDescuentaStockYCosto()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync("obsequio-mixta@test.local", WithObsequio);
        using var client = await factory.CreateAuthenticatedClientAsync("obsequio-mixta@test.local");
        var escenario = await SeedEscenarioAsync(
            factory,
            ModalidadComision.ValorFijoPorUnidad,
            valorComision: 1_000m);

        var response = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            clienteId = (int?)null,
            vendedorId = escenario.VendedorId,
            fechaVenta = (DateTime?)null,
            observacion = (string?)null,
            detalles = new[]
            {
                new
                {
                    loteCafeId = escenario.LoteCafeId,
                    presentacionCafeId = escenario.PresentacionId,
                    tipoCafeId = escenario.TipoCafeId,
                    precioVentaId = escenario.PrecioId,
                    cantidadPaquetes = 2,
                    esObsequio = false,
                    motivoObsequio = (string?)null,
                },
                new
                {
                    loteCafeId = escenario.LoteCafeId,
                    presentacionCafeId = escenario.PresentacionId,
                    tipoCafeId = escenario.TipoCafeId,
                    precioVentaId = escenario.PrecioId,
                    cantidadPaquetes = 1,
                    esObsequio = true,
                    motivoObsequio = (string?)"  Degustación en tienda  ",
                },
            },
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var ventaId = (await response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];
        var venta = await client.GetFromJsonAsync<VentaResponse>($"/api/v1/ventas/ventas/{ventaId}");

        Assert.NotNull(venta);
        Assert.Equal(40_000m, venta!.Total);
        Assert.Equal(1, venta.EstadoPago);
        Assert.Equal(40_000m, venta.SaldoPendiente);
        Assert.NotNull(venta.Comision);
        Assert.Equal(2m, venta.Comision!.BaseCalculo);
        Assert.Equal(2_000m, venta.Comision.Monto);

        var lineaPagada = Assert.Single(venta.Detalles, d => !d.EsObsequio);
        Assert.Equal(20_000m, lineaPagada.PrecioUnitario);
        Assert.Equal(40_000m, lineaPagada.Subtotal);
        Assert.Null(lineaPagada.PrecioReferenciaUnitario);
        Assert.NotNull(lineaPagada.CostoProduccionTotalAplicado);

        var lineaObsequio = Assert.Single(venta.Detalles, d => d.EsObsequio);
        Assert.Equal(1, lineaObsequio.CantidadPaquetes);
        Assert.Equal(0m, lineaObsequio.PrecioUnitario);
        Assert.Equal(0m, lineaObsequio.Subtotal);
        Assert.Equal(20_000m, lineaObsequio.PrecioReferenciaUnitario);
        Assert.Equal("Degustación en tienda", lineaObsequio.MotivoObsequio);
        Assert.NotNull(lineaObsequio.CostoProduccionTotalAplicado);
        Assert.NotNull(lineaObsequio.CostoUnitarioProduccionAplicado);
        Assert.Equal(
            -lineaObsequio.CostoProduccionTotalAplicado!.Value,
            lineaObsequio.UtilidadLinea);
        Assert.Null(lineaObsequio.MargenLinea);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var existencia = await db.LotesCafeExistencias
                .AsNoTracking()
                .SingleAsync(e =>
                    e.LoteCafeId == escenario.LoteCafeId &&
                    e.PresentacionCafeId == escenario.PresentacionId &&
                    e.TipoCafeId == escenario.TipoCafeId);
            Assert.Equal(7, existencia.CantidadPaquetes);
        }

        var cancel = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/cancelar",
            new { motivo = "Cancelación de venta mixta" });
        Assert.Equal(HttpStatusCode.NoContent, cancel.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var existencia = await db.LotesCafeExistencias
                .AsNoTracking()
                .SingleAsync(e =>
                    e.LoteCafeId == escenario.LoteCafeId &&
                    e.PresentacionCafeId == escenario.PresentacionId &&
                    e.TipoCafeId == escenario.TipoCafeId);
            Assert.Equal(10, existencia.CantidadPaquetes);
        }
    }

    [Fact]
    public async Task VentaTotalObsequio_TotalCeroPagadaSinComisionYRechazaPagosYFiltros()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync("obsequio-total@test.local", WithObsequio);
        using var client = await factory.CreateAuthenticatedClientAsync("obsequio-total@test.local");
        var escenario = await SeedEscenarioAsync(factory);

        var response = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            clienteId = (int?)null,
            vendedorId = escenario.VendedorId,
            fechaVenta = (DateTime?)null,
            observacion = (string?)null,
            detalles = new[]
            {
                new
                {
                    loteCafeId = escenario.LoteCafeId,
                    presentacionCafeId = escenario.PresentacionId,
                    tipoCafeId = escenario.TipoCafeId,
                    precioVentaId = escenario.PrecioId,
                    cantidadPaquetes = 1,
                    esObsequio = true,
                    motivoObsequio = "Atención a cliente",
                },
            },
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var ventaId = (await response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];
        var venta = await client.GetFromJsonAsync<VentaResponse>($"/api/v1/ventas/ventas/{ventaId}");

        Assert.NotNull(venta);
        Assert.Equal(0m, venta!.Total);
        Assert.Equal(3, venta.EstadoPago);
        Assert.Equal(0m, venta.SaldoPendiente);
        Assert.Null(venta.Comision);

        var pago = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos",
            new
            {
                monto = 1_000m,
                fechaPago = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
                metodoPago = "Efectivo",
            });
        Assert.Equal(HttpStatusCode.BadRequest, pago.StatusCode);
        var pagoProblem = await pago.Content.ReadFromJsonAsync<ValidationProblemResponse>();
        Assert.NotNull(pagoProblem);
        Assert.True(pagoProblem!.Errors.ContainsKey(nameof(CreatePagoVentaRequest.Monto)));

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            Assert.Equal(0, await db.PagosVenta.CountAsync(p => p.VentaId == ventaId));
        }

        var pendientes = await client.GetFromJsonAsync<VentaListadoDto>(
            "/api/v1/ventas/ventas?estadoPago=1");
        Assert.DoesNotContain(pendientes!.Items, v => v.VentaId == ventaId);

        var pagadas = await client.GetFromJsonAsync<VentaListadoDto>(
            "/api/v1/ventas/ventas?estadoPago=3");
        Assert.DoesNotContain(pagadas!.Items, v => v.VentaId == ventaId);

        var sinCobro = await client.GetFromJsonAsync<VentaListadoDto>(
            "/api/v1/ventas/ventas?estadoPago=4");
        Assert.Contains(sinCobro!.Items, v => v.VentaId == ventaId);
    }

    [Fact]
    public async Task VentaObsequio_SinMotivo_EsRechazadaEnServidor()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync("obsequio-sin-motivo@test.local", WithObsequio);
        using var client = await factory.CreateAuthenticatedClientAsync("obsequio-sin-motivo@test.local");
        var escenario = await SeedEscenarioAsync(factory);

        var response = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            detalles = new[]
            {
                new
                {
                    loteCafeId = escenario.LoteCafeId,
                    presentacionCafeId = escenario.PresentacionId,
                    tipoCafeId = escenario.TipoCafeId,
                    precioVentaId = escenario.PrecioId,
                    cantidadPaquetes = 1,
                    esObsequio = true,
                    motivoObsequio = "   ",
                },
            },
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>();
        Assert.NotNull(problem);
        Assert.True(problem!.Errors.ContainsKey(nameof(CreateVentaDetalleRequest.MotivoObsequio)));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        Assert.Equal(0, await db.Ventas.CountAsync());
        var existencia = await db.LotesCafeExistencias.AsNoTracking().SingleAsync(e =>
            e.LoteCafeId == escenario.LoteCafeId &&
            e.PresentacionCafeId == escenario.PresentacionId &&
            e.TipoCafeId == escenario.TipoCafeId);
        Assert.Equal(10, existencia.CantidadPaquetes);
    }

    [Fact]
    public async Task VentaObsequio_SinPermiso_EsRechazadaEnServidor()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync("obsequio-sin-permiso@test.local", BasePermissions);
        using var client = await factory.CreateAuthenticatedClientAsync("obsequio-sin-permiso@test.local");
        var escenario = await SeedEscenarioAsync(factory);

        var response = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            detalles = new[]
            {
                new
                {
                    loteCafeId = escenario.LoteCafeId,
                    presentacionCafeId = escenario.PresentacionId,
                    tipoCafeId = escenario.TipoCafeId,
                    precioVentaId = escenario.PrecioId,
                    cantidadPaquetes = 1,
                    esObsequio = true,
                    motivoObsequio = "Sin permiso",
                },
            },
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>();
        Assert.NotNull(problem);
        Assert.True(problem!.Errors.ContainsKey(nameof(CreateVentaDetalleRequest.EsObsequio)));
        Assert.Contains(
            problem.Errors[nameof(CreateVentaDetalleRequest.EsObsequio)],
            message => message.Contains("permiso", StringComparison.OrdinalIgnoreCase));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        Assert.Equal(0, await db.Ventas.CountAsync());
    }

    [Fact]
    public async Task VentaObsequio_ConPagosEnCreacion_EsRechazada()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync("obsequio-pago-creacion@test.local", WithObsequio);
        using var client = await factory.CreateAuthenticatedClientAsync("obsequio-pago-creacion@test.local");
        var escenario = await SeedEscenarioAsync(factory);

        var response = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            pagos = new[]
            {
                new
                {
                    monto = 1_000m,
                    fechaPago = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
                    metodoPago = "Efectivo",
                },
            },
            detalles = new[]
            {
                new
                {
                    loteCafeId = escenario.LoteCafeId,
                    presentacionCafeId = escenario.PresentacionId,
                    tipoCafeId = escenario.TipoCafeId,
                    precioVentaId = escenario.PrecioId,
                    cantidadPaquetes = 1,
                    esObsequio = true,
                    motivoObsequio = "Obsequio con pago inválido",
                },
            },
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>();
        Assert.NotNull(problem);
        Assert.True(problem!.Errors.ContainsKey(nameof(CreateVentaRequest.Pagos)));
    }

    [Fact]
    public async Task PrevisualizacionObsequio_DevuelveCeroUtilidadNegativaMargenNuloYAdvertencia()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync("obsequio-preview@test.local", BasePermissions);
        using var client = await factory.CreateAuthenticatedClientAsync("obsequio-preview@test.local");
        var escenario = await SeedEscenarioAsync(factory);

        var preview = await client.GetFromJsonAsync<PrevisualizacionResponse>(
            $"/api/v1/ventas/previsualizacion?loteCafeId={escenario.LoteCafeId}" +
            $"&presentacionCafeId={escenario.PresentacionId}" +
            $"&tipoCafeId={escenario.TipoCafeId}" +
            $"&cantidad=2&precioVentaId={escenario.PrecioId}&esObsequio=true");

        Assert.NotNull(preview);
        Assert.True(preview!.EsObsequio);
        Assert.Equal(0m, preview.PrecioUnitario);
        Assert.Equal(20_000m, preview.PrecioReferenciaUnitario);
        Assert.Equal(0m, preview.Subtotal);
        Assert.NotNull(preview.CostoProduccionTotal);
        Assert.Equal(-preview.CostoProduccionTotal!.Value, preview.Utilidad);
        Assert.Null(preview.MargenPorcentaje);
        Assert.Contains("obsequio", preview.Advertencia!, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<Escenario> SeedEscenarioAsync(
        ProyectoCafeApiFactory factory,
        ModalidadComision modalidad = ModalidadComision.PorcentajeVenta,
        decimal valorComision = 5m)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var now = DateTime.UtcNow;

        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2020, 1, 1));
        await CostoLoteTestData.SeedMateriaPrimaAsync(db);

        var compra = await CostoLoteTestData.SeedCompraAsync(
            db,
            totalPagar: 100_000m,
            pesoInicialKg: 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            $"LOTE-OBSEQ-{Guid.NewGuid():N}"[..30].ToUpperInvariant(),
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 10)]);

        var costos = scope.ServiceProvider.GetRequiredService<CostoLoteService>();
        await costos.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);

        var precio = new PrecioVenta
        {
            Nombre = $"Precio {Guid.NewGuid():N}"[..30],
            PresentacionCafeId = presentacion.PresentacionCafeId,
            Precio = 20_000m,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        db.PreciosVenta.Add(precio);
        await db.SaveChangesAsync();

        var regla = new ReglaComision
        {
            Nombre = $"Regla {Guid.NewGuid():N}",
            Modalidad = modalidad,
            Valor = valorComision,
            VigenteDesde = new DateOnly(2020, 1, 1),
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        db.ReglasComision.Add(regla);
        await db.SaveChangesAsync();

        var vendedor = new Vendedor
        {
            Nombre = $"Vendedor {Guid.NewGuid():N}",
            ReglaComisionId = regla.ReglaComisionId,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        db.Vendedores.Add(vendedor);
        await db.SaveChangesAsync();

        return new Escenario(
            lote.Lote.LoteCafeId,
            presentacion.PresentacionCafeId,
            tipo.TipoCafeId,
            precio.PrecioVentaId,
            vendedor.VendedorId);
    }

    private sealed record Escenario(
        int LoteCafeId,
        int PresentacionId,
        int TipoCafeId,
        int PrecioId,
        int VendedorId);

    private sealed record ValidationProblemResponse(Dictionary<string, string[]> Errors);

    private sealed class VentaResponse
    {
        public int VentaId { get; set; }
        public int EstadoPago { get; set; }
        public decimal Total { get; set; }
        public decimal SaldoPendiente { get; set; }
        public ComisionResponse? Comision { get; set; }
        public VentaDetalleResponse[] Detalles { get; set; } = [];
    }

    private sealed class ComisionResponse
    {
        public decimal BaseCalculo { get; set; }
        public decimal Monto { get; set; }
    }

    private sealed class VentaDetalleResponse
    {
        public int CantidadPaquetes { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Subtotal { get; set; }
        public bool EsObsequio { get; set; }
        public string? MotivoObsequio { get; set; }
        public decimal? PrecioReferenciaUnitario { get; set; }
        public decimal? CostoUnitarioProduccionAplicado { get; set; }
        public decimal? CostoProduccionTotalAplicado { get; set; }
        public decimal? UtilidadLinea { get; set; }
        public decimal? MargenLinea { get; set; }
    }

    private sealed class PrevisualizacionResponse
    {
        public decimal? PrecioUnitario { get; set; }
        public decimal? PrecioReferenciaUnitario { get; set; }
        public decimal? Subtotal { get; set; }
        public bool EsObsequio { get; set; }
        public decimal? CostoProduccionTotal { get; set; }
        public decimal? Utilidad { get; set; }
        public decimal? MargenPorcentaje { get; set; }
        public string? Advertencia { get; set; }
    }
}
