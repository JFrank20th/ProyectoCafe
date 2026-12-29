using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Application.DTOs.Dashboard;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Flujo E2E por HTTP del descuento independiente por línea: creación de la
/// venta con presentaciones distintas, pagos y anulación de pago, listado,
/// dashboard y reportes de rentabilidad.
/// </summary>
public sealed class VentasDescuentoPorLineaE2ETests
    : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    private static readonly (string Modulo, string Accion)[] Permisos =
    [
        (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
        (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
        (Permissions.Modulos.VentasVentas, Permissions.Actions.Eliminar),
        (Permissions.Modulos.VentasVentas, Permissions.Actions.Obsequio),
        (Permissions.Modulos.CostosRentabilidad, Permissions.Actions.Ver),
    ];

    public VentasDescuentoPorLineaE2ETests(ProyectoCafeApiFactory factory)
        : base(factory)
    {
    }

    private static DateOnly Hoy => BusinessTime.GetToday(TimeProvider.System);

    [Fact]
    public async Task FlujoCompletoDescuentosPorLinea_ActualizaPagoSaldoListadoDashboardYRentabilidad()
    {
        const string email = "e2e-descuento-flujo@test.local";
        await Factory.SeedUserWithPermissionsAsync(email, Permisos);
        using var client = await Factory.CreateAuthenticatedClientAsync(email);
        var escenario = await SeedEscenarioAsync(Factory);

        var request = new CreateVentaRequest
        {
            VendedorId = escenario.VendedorId,
            EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
            Pagos =
            [
                new CreatePagoVentaRequest
                {
                    Monto = 10_000m,
                    FechaPago = Hoy,
                    MetodoPago = "Efectivo",
                    Referencia = "CAJA-E2E-1",
                },
            ],
            Detalles =
            [
                new CreateVentaDetalleRequest
                {
                    LoteCafeId = escenario.LoteCafeId,
                    PresentacionCafeId = escenario.Presentacion250Id,
                    TipoCafeId = escenario.TipoCafeId,
                    PrecioVentaId = escenario.Precio250Id,
                    CantidadPaquetes = 2,
                    Descuento = new CreateDescuentoVentaDetalleRequest
                    {
                        Modalidad = ModalidadDescuento.Porcentaje,
                        Valor = 10m,
                    },
                },
                new CreateVentaDetalleRequest
                {
                    LoteCafeId = escenario.LoteCafeId,
                    PresentacionCafeId = escenario.Presentacion454Id,
                    TipoCafeId = escenario.TipoCafeId,
                    PrecioVentaId = escenario.Precio454Id,
                    CantidadPaquetes = 1,
                },
                new CreateVentaDetalleRequest
                {
                    LoteCafeId = escenario.LoteCafeId,
                    PresentacionCafeId = escenario.Presentacion250Id,
                    TipoCafeId = escenario.TipoCafeId,
                    PrecioVentaId = escenario.Precio250Id,
                    CantidadPaquetes = 1,
                    Descuento = new CreateDescuentoVentaDetalleRequest
                    {
                        Modalidad = ModalidadDescuento.ValorFijo,
                        Valor = 1_000m,
                    },
                },
            ],
        };

        var createResponse = await client.PostAsJsonAsync("/api/v1/ventas/ventas", request);
        var createPayload = await createResponse.Content.ReadAsStringAsync();
        Assert.True(
            createResponse.StatusCode == HttpStatusCode.Created,
            $"POST /api/v1/ventas/ventas devolvió {createResponse.StatusCode}: {createPayload}");
        var ventaId = (await createResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];

        var venta = await GetJsonAsync<VentaDto>(client, $"/api/v1/ventas/ventas/{ventaId}");
        Assert.Equal(40_200m, venta.Total);
        Assert.Equal(2_800m, venta.DescuentoTotal);
        Assert.Equal(3, venta.Detalles.Count);

        var lineaPorcentaje = Assert.Single(
            venta.Detalles,
            d => d.PresentacionCafeId == escenario.Presentacion250Id &&
                 d.CantidadPaquetes == 2);
        Assert.Equal(18_000m, lineaPorcentaje.Subtotal);
        Assert.Equal(1_800m, lineaPorcentaje.DescuentoMonto);
        Assert.Equal(10m, lineaPorcentaje.DescuentoPorcentaje);
        Assert.Equal(16_200m, lineaPorcentaje.SubtotalNeto);
        Assert.Equal(9_000m, lineaPorcentaje.PrecioUnitario);

        var lineaSinDescuento = Assert.Single(
            venta.Detalles,
            d => d.PresentacionCafeId == escenario.Presentacion454Id);
        Assert.Equal(16_000m, lineaSinDescuento.Subtotal);
        Assert.Equal(0m, lineaSinDescuento.DescuentoMonto);
        Assert.Null(lineaSinDescuento.DescuentoPorcentaje);
        Assert.Equal(16_000m, lineaSinDescuento.SubtotalNeto);
        Assert.Equal(16_000m, lineaSinDescuento.PrecioUnitario);

        var lineaValorFijo = Assert.Single(
            venta.Detalles,
            d => d.PresentacionCafeId == escenario.Presentacion250Id &&
                 d.CantidadPaquetes == 1);
        Assert.Equal(9_000m, lineaValorFijo.Subtotal);
        Assert.Equal(1_000m, lineaValorFijo.DescuentoMonto);
        Assert.Null(lineaValorFijo.DescuentoPorcentaje);
        Assert.Equal(8_000m, lineaValorFijo.SubtotalNeto);

        Assert.NotNull(venta.Comision);
        Assert.Equal(40_200m, venta.Comision!.BaseCalculo);
        Assert.Equal(2_010m, venta.Comision.Monto);
        Assert.Equal(10_000m, venta.MontoPagado);
        Assert.Equal(30_200m, venta.SaldoPendiente);

        var pagoInicial = Assert.Single(venta.Pagos);
        Assert.Equal(10_000m, pagoInicial.Monto);

        // Pago parcial posterior contra el total neto.
        var segundoPagoResponse = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos",
            new
            {
                monto = 15_000m,
                fechaPago = Hoy,
                metodoPago = "Transferencia",
                referencia = "TRF-E2E-2",
            });
        Assert.Equal(HttpStatusCode.Created, segundoPagoResponse.StatusCode);

        var resumenConDosPagos = await GetJsonAsync<ResumenFinancieroVentaDto>(
            client,
            $"/api/v1/ventas/ventas/{ventaId}/resumen-financiero");
        Assert.Equal(40_200m, resumenConDosPagos.Total);
        Assert.Equal(25_000m, resumenConDosPagos.MontoPagado);
        Assert.Equal(15_200m, resumenConDosPagos.SaldoPendiente);
        Assert.Equal(EstadoPagoVenta.AbonoParcial, resumenConDosPagos.EstadoPago);

        // Anular el pago inicial: el saldo vuelve a calcularse sobre el total neto.
        var anularPagoResponse = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos/{pagoInicial.PagoVentaId}/anular",
            new { motivo = "Ajuste de caja E2E" });
        Assert.Equal(HttpStatusCode.NoContent, anularPagoResponse.StatusCode);

        var resumenConPagoAnulado = await GetJsonAsync<ResumenFinancieroVentaDto>(
            client,
            $"/api/v1/ventas/ventas/{ventaId}/resumen-financiero");
        Assert.Equal(15_000m, resumenConPagoAnulado.MontoPagado);
        Assert.Equal(25_200m, resumenConPagoAnulado.SaldoPendiente);
        Assert.Equal(EstadoPagoVenta.AbonoParcial, resumenConPagoAnulado.EstadoPago);

        // Completar el saldo restante.
        var pagoFinalResponse = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos",
            new
            {
                monto = 25_200m,
                fechaPago = Hoy,
                metodoPago = "Efectivo",
                referencia = "CAJA-E2E-3",
            });
        Assert.Equal(HttpStatusCode.Created, pagoFinalResponse.StatusCode);

        var resumenPagado = await GetJsonAsync<ResumenFinancieroVentaDto>(
            client,
            $"/api/v1/ventas/ventas/{ventaId}/resumen-financiero");
        Assert.Equal(40_200m, resumenPagado.MontoPagado);
        Assert.Equal(0m, resumenPagado.SaldoPendiente);
        Assert.Equal(EstadoPagoVenta.Pagada, resumenPagado.EstadoPago);

        // Listado: total neto y descuento total expuesto.
        var listado = await GetJsonAsync<VentaListadoDto>(client, "/api/v1/ventas/ventas");
        var item = Assert.Single(listado.Items);
        Assert.Equal(40_200m, item.Total);
        Assert.Equal(2_800m, item.DescuentoTotal);
        Assert.Equal(40_200m, item.MontoPagado);
        Assert.Equal(0m, item.SaldoPendiente);
        Assert.Equal(40_200m, listado.Resumen.Total);
        Assert.Equal(40_200m, listado.Resumen.Pagado);
        Assert.Equal(0m, listado.Resumen.Saldo);

        // Dashboard: monto vendido y productos top con ingreso neto.
        var dashboard = await GetJsonAsync<VentasDashboardDto>(
            client,
            "/api/v1/dashboard/ventas?periodo=todo");
        Assert.Equal(40_200m, dashboard.MontoVendido.Actual);
        Assert.Equal(1m, dashboard.CantidadVentas.Actual);
        Assert.Equal(40_200m, dashboard.TicketPromedio.Actual);
        Assert.Equal(0m, dashboard.Cartera.Monto);
        Assert.Equal(0, dashboard.Cartera.VentasConSaldo);

        var top250 = Assert.Single(
            dashboard.TopProductos,
            p => p.Presentacion == escenario.NombrePresentacion250 &&
                 p.TipoCafe == escenario.NombreTipoCafe);
        Assert.Equal(3, top250.Paquetes);
        Assert.Equal(24_200m, top250.Total);

        var top454 = Assert.Single(
            dashboard.TopProductos,
            p => p.Presentacion == escenario.NombrePresentacion454 &&
                 p.TipoCafe == escenario.NombreTipoCafe);
        Assert.Equal(1, top454.Paquetes);
        Assert.Equal(16_000m, top454.Total);

        var reciente = Assert.Single(dashboard.VentasRecientes);
        Assert.Equal(ventaId, reciente.VentaId);
        Assert.Equal(40_200m, reciente.Total);

        // Rentabilidad del lote: ingresos, comisión y utilidad sobre valores netos.
        var rentabilidad = await GetJsonAsync<RentabilidadLoteDto>(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/rentabilidad");
        Assert.Equal(40_200m, rentabilidad.Ingresos);
        Assert.Equal(2_010m, rentabilidad.ComisionAsignada);
        Assert.Equal(3, rentabilidad.LineasVenta);
        Assert.Equal(3, rentabilidad.LineasConCosto);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(rentabilidad.Ingresos - rentabilidad.CostoVendido),
            rentabilidad.UtilidadBruta);
        Assert.Equal(3, rentabilidad.Ventas.Count);
        Assert.Equal(40_200m, rentabilidad.Ventas.Sum(v => v.Subtotal));
        Assert.Equal(2_010m, rentabilidad.Ventas.Sum(v => v.ComisionAsignada));

        var presentacion250 = Assert.Single(
            rentabilidad.Presentaciones,
            p => p.PresentacionCafeId == escenario.Presentacion250Id &&
                 p.TipoCafeId == escenario.TipoCafeId);
        Assert.Equal(24_200m, presentacion250.Ingresos);
        Assert.Equal(3, presentacion250.Vendidas);
        Assert.Equal(1_210m, presentacion250.ComisionAsignada);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(
                presentacion250.Ingresos - presentacion250.CostoVendido),
            presentacion250.UtilidadBruta);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(
                presentacion250.UtilidadBruta - presentacion250.ComisionAsignada),
            presentacion250.UtilidadNeta);

        var presentacion454 = Assert.Single(
            rentabilidad.Presentaciones,
            p => p.PresentacionCafeId == escenario.Presentacion454Id &&
                 p.TipoCafeId == escenario.TipoCafeId);
        Assert.Equal(16_000m, presentacion454.Ingresos);
        Assert.Equal(1, presentacion454.Vendidas);
        Assert.Equal(800m, presentacion454.ComisionAsignada);

        var resumenRentabilidad = await GetJsonAsync<RentabilidadResumenDto>(
            client,
            "/api/v1/costos/rentabilidad/resumen");
        Assert.Equal(40_200m, resumenRentabilidad.Kpis.Ingresos);
        Assert.Equal(2_010m, resumenRentabilidad.Kpis.Comision);
        Assert.Equal(40_200m, Assert.Single(resumenRentabilidad.TopLotes).Ingresos);
        Assert.Equal(
            24_200m,
            resumenRentabilidad.TopPresentaciones.Single(
                p => p.PresentacionCafeId == escenario.Presentacion250Id).Ingresos);
        Assert.Equal(
            16_000m,
            resumenRentabilidad.TopPresentaciones.Single(
                p => p.PresentacionCafeId == escenario.Presentacion454Id).Ingresos);
    }

    [Fact]
    public async Task VentaMixta_ObsequioYLineaConDescuento_TotalSoloSumaLaLineaNeta()
    {
        const string email = "e2e-descuento-obsequio@test.local";
        await Factory.SeedUserWithPermissionsAsync(email, Permisos);
        using var client = await Factory.CreateAuthenticatedClientAsync(email);
        var escenario = await SeedEscenarioAsync(Factory);

        var request = new CreateVentaRequest
        {
            EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
            Detalles =
            [
                new CreateVentaDetalleRequest
                {
                    LoteCafeId = escenario.LoteCafeId,
                    PresentacionCafeId = escenario.Presentacion250Id,
                    TipoCafeId = escenario.TipoCafeId,
                    PrecioVentaId = escenario.Precio250Id,
                    CantidadPaquetes = 1,
                    Descuento = new CreateDescuentoVentaDetalleRequest
                    {
                        Modalidad = ModalidadDescuento.Porcentaje,
                        Valor = 10m,
                    },
                },
                new CreateVentaDetalleRequest
                {
                    LoteCafeId = escenario.LoteCafeId,
                    PresentacionCafeId = escenario.Presentacion454Id,
                    TipoCafeId = escenario.TipoCafeId,
                    PrecioVentaId = escenario.Precio454Id,
                    CantidadPaquetes = 1,
                    EsObsequio = true,
                    MotivoObsequio = "Degustación E2E",
                },
            ],
        };

        var createResponse = await client.PostAsJsonAsync("/api/v1/ventas/ventas", request);
        var createPayload = await createResponse.Content.ReadAsStringAsync();
        Assert.True(
            createResponse.StatusCode == HttpStatusCode.Created,
            $"POST /api/v1/ventas/ventas devolvió {createResponse.StatusCode}: {createPayload}");
        var ventaId = (await createResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];

        var venta = await GetJsonAsync<VentaDto>(client, $"/api/v1/ventas/ventas/{ventaId}");
        Assert.Equal(8_100m, venta.Total);
        Assert.Equal(900m, venta.DescuentoTotal);
        Assert.Equal(2, venta.Detalles.Count);

        var lineaDescontada = Assert.Single(
            venta.Detalles,
            d => d.PresentacionCafeId == escenario.Presentacion250Id);
        Assert.Equal(9_000m, lineaDescontada.Subtotal);
        Assert.Equal(900m, lineaDescontada.DescuentoMonto);
        Assert.Equal(8_100m, lineaDescontada.SubtotalNeto);

        var lineaObsequio = Assert.Single(
            venta.Detalles,
            d => d.PresentacionCafeId == escenario.Presentacion454Id);
        Assert.True(lineaObsequio.EsObsequio);
        Assert.Equal(0m, lineaObsequio.Subtotal);
        Assert.Equal(0m, lineaObsequio.DescuentoMonto);
        Assert.Null(lineaObsequio.DescuentoPorcentaje);
        Assert.Equal(0m, lineaObsequio.SubtotalNeto);
        Assert.Equal(16_000m, lineaObsequio.PrecioReferenciaUnitario);
    }

    private static async Task<T> GetJsonAsync<T>(HttpClient client, string path)
    {
        var response = await client.GetAsync(path);
        var payload = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == HttpStatusCode.OK,
            $"GET {path} devolvió {(int)response.StatusCode}: {payload}");
        var dto = await response.Content.ReadFromJsonAsync<T>();
        Assert.NotNull(dto);
        return dto!;
    }

    private static async Task<Escenario> SeedEscenarioAsync(ProyectoCafeApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var now = DateTime.UtcNow;
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();

        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2020, 1, 1));
        await CostoLoteTestData.SeedMateriaPrimaAsync(db);

        var compra = await CostoLoteTestData.SeedCompraAsync(
            db,
            totalPagar: 100_000m,
            pesoInicialKg: 100m);
        var presentacion250 = await CostoLoteTestData.SeedPresentacionAsync(
            db,
            $"250-{suffix}",
            250);
        var presentacion454 = await CostoLoteTestData.SeedPresentacionAsync(
            db,
            $"454-{suffix}",
            454);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, $"TIPO-{suffix}");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            $"LOTE-E2E-{suffix}",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [
                new IngresoLoteSeed(presentacion250, tipo, 10),
                new IngresoLoteSeed(presentacion454, tipo, 5),
            ]);

        var costos = scope.ServiceProvider.GetRequiredService<CostoLoteService>();
        await costos.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);

        var precio250 = new PrecioVenta
        {
            Nombre = $"P250-{suffix}",
            PresentacionCafeId = presentacion250.PresentacionCafeId,
            Precio = 9_000m,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        var precio454 = new PrecioVenta
        {
            Nombre = $"P454-{suffix}",
            PresentacionCafeId = presentacion454.PresentacionCafeId,
            Precio = 16_000m,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        db.PreciosVenta.AddRange(precio250, precio454);
        await db.SaveChangesAsync();

        var regla = new ReglaComision
        {
            Nombre = $"Regla E2E {suffix}",
            Modalidad = ModalidadComision.PorcentajeVenta,
            Valor = 5m,
            VigenteDesde = new DateOnly(2020, 1, 1),
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        db.ReglasComision.Add(regla);
        await db.SaveChangesAsync();

        var vendedor = new Vendedor
        {
            Nombre = $"Vendedor E2E {suffix}",
            ReglaComisionId = regla.ReglaComisionId,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        db.Vendedores.Add(vendedor);
        await db.SaveChangesAsync();

        return new Escenario(
            lote.Lote.LoteCafeId,
            presentacion250.PresentacionCafeId,
            presentacion250.Nombre,
            presentacion454.PresentacionCafeId,
            presentacion454.Nombre,
            tipo.TipoCafeId,
            tipo.Nombre,
            precio250.PrecioVentaId,
            precio454.PrecioVentaId,
            vendedor.VendedorId);
    }

    private sealed record Escenario(
        int LoteCafeId,
        int Presentacion250Id,
        string NombrePresentacion250,
        int Presentacion454Id,
        string NombrePresentacion454,
        int TipoCafeId,
        string NombreTipoCafe,
        int Precio250Id,
        int Precio454Id,
        int VendedorId);
}
