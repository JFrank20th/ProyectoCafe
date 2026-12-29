using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Dashboard;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class PagoVentaAnulacionTests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    private const string Email = "pagos-anulacion@test.local";

    public PagoVentaAnulacionTests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task AnularPago_VentaRegistrada_DevuelveNoContentYRecalculaSaldos()
    {
        var (client, usuarioId) = await CreateClientAsync();
        var ventaId = await CreateSaleAsync(client, [new PagoSeed(15_000m), new PagoSeed(25_000m)]);

        var ventaInicial = await GetVentaAsync(client, ventaId);
        Assert.Equal(EstadoPagoVenta.Pagada, ventaInicial.EstadoPago);
        Assert.Equal(40_000m, ventaInicial.MontoPagado);
        Assert.Equal(0m, ventaInicial.SaldoPendiente);
        var pagoMayor = Assert.Single(ventaInicial.Pagos, pago => pago.Monto == 25_000m);

        var response = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos/{pagoMayor.PagoVentaId}/anular",
            new { motivo = "  Pago duplicado  " });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var venta = await GetVentaAsync(client, ventaId);
        Assert.Equal(EstadoPagoVenta.AbonoParcial, venta.EstadoPago);
        Assert.Equal(15_000m, venta.MontoPagado);
        Assert.Equal(25_000m, venta.SaldoPendiente);
        Assert.Equal(2, venta.Pagos.Count);

        var anulado = Assert.Single(venta.Pagos, pago => pago.PagoVentaId == pagoMayor.PagoVentaId);
        Assert.NotNull(anulado.AnuladoEn);
        Assert.Equal(usuarioId, anulado.AnuladoPorUsuarioId);
        Assert.Equal("Pago duplicado", anulado.MotivoAnulacion);
        var vigente = Assert.Single(venta.Pagos, pago => pago.PagoVentaId != pagoMayor.PagoVentaId);
        Assert.Null(vigente.AnuladoEn);
        Assert.Null(vigente.AnuladoPorUsuarioId);
        Assert.Null(vigente.MotivoAnulacion);

        var pagos = await client.GetFromJsonAsync<PagoVentaDto[]>(
            $"/api/v1/ventas/ventas/{ventaId}/pagos");
        Assert.NotNull(pagos);
        Assert.Equal(2, pagos!.Length);
        Assert.Contains(pagos, pago =>
            pago.PagoVentaId == pagoMayor.PagoVentaId &&
            pago.AnuladoEn.HasValue &&
            pago.AnuladoPorUsuarioId == usuarioId &&
            pago.MotivoAnulacion == "Pago duplicado");

        var segundoPago = Assert.Single(venta.Pagos, pago => pago.PagoVentaId != pagoMayor.PagoVentaId);
        var secondResponse = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos/{segundoPago.PagoVentaId}/anular",
            new { motivo = "Reverso completo" });
        Assert.Equal(HttpStatusCode.NoContent, secondResponse.StatusCode);

        var ventaFinal = await GetVentaAsync(client, ventaId);
        Assert.Equal(EstadoPagoVenta.PendientePago, ventaFinal.EstadoPago);
        Assert.Equal(0m, ventaFinal.MontoPagado);
        Assert.Equal(40_000m, ventaFinal.SaldoPendiente);
    }

    [Fact]
    public async Task PagoAnulado_SeExcluyeDeListadoFiltrosResumenYDashboard()
    {
        var (client, _) = await CreateClientAsync();
        var ventaId = await CreateSaleAsync(client, [new PagoSeed(40_000m)]);
        var ventaInicial = await GetVentaAsync(client, ventaId);
        var pago = Assert.Single(ventaInicial.Pagos);

        var response = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos/{pago.PagoVentaId}/anular",
            new { motivo = "Cobro no realizado" });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var listado = await client.GetFromJsonAsync<VentaListadoDto>("/api/v1/ventas/ventas");
        Assert.NotNull(listado);
        var item = Assert.Single(listado!.Items, venta => venta.VentaId == ventaId);
        Assert.Equal(0m, item.MontoPagado);
        Assert.Equal(40_000m, item.SaldoPendiente);
        Assert.Equal(EstadoPagoVenta.PendientePago, item.EstadoPago);
        Assert.Equal(0m, listado.Resumen.Pagado);
        Assert.Equal(40_000m, listado.Resumen.Saldo);

        var pagadas = await client.GetFromJsonAsync<VentaListadoDto>(
            "/api/v1/ventas/ventas?estadoPago=3");
        Assert.NotNull(pagadas);
        Assert.DoesNotContain(pagadas!.Items, venta => venta.VentaId == ventaId);

        var pendientes = await client.GetFromJsonAsync<VentaListadoDto>(
            "/api/v1/ventas/ventas?estadoPago=1");
        Assert.NotNull(pendientes);
        Assert.Contains(pendientes!.Items, venta => venta.VentaId == ventaId);

        var resumen = await client.GetFromJsonAsync<ResumenFinancieroVentaDto>(
            $"/api/v1/ventas/ventas/{ventaId}/resumen-financiero");
        Assert.NotNull(resumen);
        Assert.Equal(EstadoPagoVenta.PendientePago, resumen!.EstadoPago);
        Assert.Equal(0m, resumen.MontoPagado);
        Assert.Equal(40_000m, resumen.SaldoPendiente);
        var pagoResumen = Assert.Single(resumen.Pagos);
        Assert.NotNull(pagoResumen.AnuladoEn);
        Assert.Equal("Cobro no realizado", pagoResumen.MotivoAnulacion);

        var dashboard = await client.GetFromJsonAsync<VentasDashboardDto>(
            "/api/v1/dashboard/ventas");
        Assert.NotNull(dashboard);
        Assert.Equal(0m, dashboard!.CobrosPeriodo);
        Assert.Equal(0m, dashboard.CobradoAcumuladoPeriodo);
        Assert.Equal(40_000m, dashboard.Cartera.Monto);
        Assert.Equal(1, dashboard.Cartera.VentasConSaldo);
        var estadoPago = Assert.Single(dashboard.VentasPorEstadoPago);
        Assert.Equal(EstadoPagoVenta.PendientePago, estadoPago.Estado);
        Assert.Equal(1, estadoPago.Cantidad);
        Assert.Equal(40_000m, estadoPago.Monto);
        var reciente = Assert.Single(dashboard.VentasRecientes);
        Assert.Equal(EstadoPagoVenta.PendientePago, reciente.EstadoPago);
    }

    [Fact]
    public async Task AnularPago_VentaEntregada_SePermite()
    {
        var (client, _) = await CreateClientAsync();
        var ventaId = await CreateSaleAsync(client, [new PagoSeed(15_000m)]);
        var ventaInicial = await GetVentaAsync(client, ventaId);
        var pago = Assert.Single(ventaInicial.Pagos);

        var deliveryResponse = await client.PutAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/estado-entrega",
            new { estadoEntrega = EstadoEntregaVenta.Entregada });
        Assert.Equal(HttpStatusCode.NoContent, deliveryResponse.StatusCode);

        var response = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos/{pago.PagoVentaId}/anular",
            new { motivo = "Ajuste tras entrega" });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var venta = await GetVentaAsync(client, ventaId);
        Assert.Equal(EstadoEntregaVenta.Entregada, venta.EstadoEntrega);
        Assert.Equal(0m, venta.MontoPagado);
        Assert.Equal(40_000m, venta.SaldoPendiente);
    }

    [Theory]
    [InlineData(EstadoVenta.Cancelada)]
    [InlineData(EstadoVenta.Anulada)]
    public async Task AnularPago_VentaCanceladaOAnulada_DevuelveBadRequest(EstadoVenta estado)
    {
        var (client, _) = await CreateClientAsync();
        var ventaId = await CreateSaleAsync(client, [new PagoSeed(15_000m)]);
        var venta = await GetVentaAsync(client, ventaId);
        var pago = Assert.Single(venta.Pagos);

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var entidad = await db.Ventas.SingleAsync(item => item.VentaId == ventaId);
            entidad.Estado = estado;
            await db.SaveChangesAsync();
        }

        var response = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos/{pago.PagoVentaId}/anular",
            new { motivo = "Intento bloqueado" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AnularPago_VentaConTotalCero_DevuelveBadRequest()
    {
        var (client, _) = await CreateClientAsync();
        var ventaId = await CreateSaleAsync(client, [new PagoSeed(15_000m)]);
        var venta = await GetVentaAsync(client, ventaId);
        var pago = Assert.Single(venta.Pagos);

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var entidad = await db.Ventas.SingleAsync(item => item.VentaId == ventaId);
            entidad.Total = 0m;
            await db.SaveChangesAsync();
        }

        var response = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos/{pago.PagoVentaId}/anular",
            new { motivo = "Sin importe" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AnularPago_PagoYaAnulado_DevuelveBadRequest()
    {
        var (client, _) = await CreateClientAsync();
        var ventaId = await CreateSaleAsync(client, [new PagoSeed(15_000m)]);
        var venta = await GetVentaAsync(client, ventaId);
        var pago = Assert.Single(venta.Pagos);

        var first = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos/{pago.PagoVentaId}/anular",
            new { motivo = "Primera anulación" });
        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);

        var second = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos/{pago.PagoVentaId}/anular",
            new { motivo = "Segunda anulación" });
        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
    }

    [Fact]
    public async Task AnularPago_MotivoInvalido_DevuelveBadRequestConClaveMotivo()
    {
        var (client, _) = await CreateClientAsync();
        var ventaId = await CreateSaleAsync(client, [new PagoSeed(15_000m)]);
        var venta = await GetVentaAsync(client, ventaId);
        var pago = Assert.Single(venta.Pagos);

        foreach (var motivo in new[] { string.Empty, "   ", new string('a', 251) })
        {
            var response = await client.PostAsJsonAsync(
                $"/api/v1/ventas/ventas/{ventaId}/pagos/{pago.PagoVentaId}/anular",
                new { motivo });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<ValidationErrorsResponse>();
            Assert.NotNull(problem);
            Assert.True(problem!.Errors.ContainsKey("motivo"));
        }

        var ventaDespues = await GetVentaAsync(client, ventaId);
        Assert.Null(Assert.Single(ventaDespues.Pagos).AnuladoEn);
    }

    [Fact]
    public async Task AnularPago_PagoInexistenteOVentaInexistente_DevuelveNotFound()
    {
        var (client, _) = await CreateClientAsync();
        var ventaId = await CreateSaleAsync(client, [new PagoSeed(15_000m)]);
        var otraVentaId = await CreateSaleAsync(client, [new PagoSeed(15_000m)]);
        var venta = await GetVentaAsync(client, ventaId);
        var pago = Assert.Single(venta.Pagos);

        var pagoInexistente = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos/999999/anular",
            new { motivo = "No existe" });
        Assert.Equal(HttpStatusCode.NotFound, pagoInexistente.StatusCode);

        var pagoDeOtraVenta = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{otraVentaId}/pagos/{pago.PagoVentaId}/anular",
            new { motivo = "No pertenece a la venta" });
        Assert.Equal(HttpStatusCode.NotFound, pagoDeOtraVenta.StatusCode);

        var ventaInexistente = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/999999/pagos/{pago.PagoVentaId}/anular",
            new { motivo = "Venta inexistente" });
        Assert.Equal(HttpStatusCode.NotFound, ventaInexistente.StatusCode);
    }

    [Fact]
    public async Task AnularPago_SinPermisoEliminar_DevuelveForbidden()
    {
        await Factory.SeedUserWithPermissionsAsync(
            "pagos-sin-permiso@test.local",
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver));

        int ventaId;
        int pagoId;
        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var now = DateTime.UtcNow;
            var venta = new Venta
            {
                NumeroVenta = 500,
                FechaVenta = now,
                Estado = EstadoVenta.Registrada,
                EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
                Total = 100m,
                CreadoEn = now,
                Pagos =
                [
                    new PagoVenta
                    {
                        Monto = 100m,
                        FechaPago = BusinessTime.ToBusinessDate(now),
                        MetodoPago = "Efectivo",
                        CreadoEn = now,
                    },
                ],
            };
            db.Ventas.Add(venta);
            await db.SaveChangesAsync();
            ventaId = venta.VentaId;
            pagoId = venta.Pagos.Single().PagoVentaId;
        }

        using var client = await Factory.CreateAuthenticatedClientAsync(
            "pagos-sin-permiso@test.local");
        var response = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos/{pagoId}/anular",
            new { motivo = "Sin permiso" });
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task FlujoCompleto_AnularPagoRegistrarPagoCorregidoYConsultarHistorial()
    {
        var (client, usuarioId) = await CreateClientAsync();
        var ventaId = await CreateSaleAsync(
            client,
            [new PagoSeed(15_000m, Referencia: "Inicial")]);
        var fechaPago = BusinessTime.ToBusinessDate(DateTime.UtcNow)
            .AddDays(-1)
            .ToDateOnly();

        var registerResponse = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos",
            new
            {
                monto = 25_000m,
                fechaPago,
                metodoPago = "Transferencia",
                referencia = "TRF-1",
            });
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);
        var segundoPago = await registerResponse.Content.ReadFromJsonAsync<PagoVentaDto>();
        Assert.NotNull(segundoPago);

        var ventaPagada = await GetVentaAsync(client, ventaId);
        Assert.Equal(EstadoPagoVenta.Pagada, ventaPagada.EstadoPago);
        Assert.Equal(40_000m, ventaPagada.MontoPagado);
        Assert.Equal(0m, ventaPagada.SaldoPendiente);

        var annulResponse = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos/{segundoPago!.PagoVentaId}/anular",
            new { motivo = "  Transferencia duplicada  " });
        Assert.Equal(HttpStatusCode.NoContent, annulResponse.StatusCode);

        var venta = await GetVentaAsync(client, ventaId);
        Assert.Equal(EstadoVenta.Registrada, venta.Estado);
        Assert.Equal(EstadoPagoVenta.AbonoParcial, venta.EstadoPago);
        Assert.Equal(15_000m, venta.MontoPagado);
        Assert.Equal(25_000m, venta.SaldoPendiente);
        Assert.Equal(2, venta.Pagos.Count);
        var anulado = Assert.Single(
            venta.Pagos,
            pago => pago.PagoVentaId == segundoPago.PagoVentaId);
        Assert.NotNull(anulado.AnuladoEn);
        Assert.Equal(usuarioId, anulado.AnuladoPorUsuarioId);
        Assert.Equal("Transferencia duplicada", anulado.MotivoAnulacion);

        var resumen = await client.GetFromJsonAsync<ResumenFinancieroVentaDto>(
            $"/api/v1/ventas/ventas/{ventaId}/resumen-financiero");
        Assert.NotNull(resumen);
        Assert.Equal(15_000m, resumen!.MontoPagado);
        Assert.Equal(25_000m, resumen.SaldoPendiente);
        Assert.Equal(EstadoPagoVenta.AbonoParcial, resumen.EstadoPago);
        Assert.Equal(2, resumen.Pagos.Count);

        var abonoParcial = await client.GetFromJsonAsync<VentaListadoDto>(
            "/api/v1/ventas/ventas?estadoPago=2");
        Assert.NotNull(abonoParcial);
        var item = Assert.Single(abonoParcial!.Items, ventaItem => ventaItem.VentaId == ventaId);
        Assert.Equal(15_000m, item.MontoPagado);
        Assert.Equal(25_000m, item.SaldoPendiente);
        Assert.Equal(EstadoPagoVenta.AbonoParcial, item.EstadoPago);
        Assert.Equal(15_000m, abonoParcial.Resumen.Pagado);
        Assert.Equal(25_000m, abonoParcial.Resumen.Saldo);

        var pagadas = await client.GetFromJsonAsync<VentaListadoDto>(
            "/api/v1/ventas/ventas?estadoPago=3");
        Assert.NotNull(pagadas);
        Assert.DoesNotContain(pagadas!.Items, ventaItem => ventaItem.VentaId == ventaId);

        var dashboard = await client.GetFromJsonAsync<VentasDashboardDto>(
            "/api/v1/dashboard/ventas");
        Assert.NotNull(dashboard);
        Assert.Equal(15_000m, dashboard!.CobrosPeriodo);
        Assert.Equal(15_000m, dashboard.CobradoAcumuladoPeriodo);
        Assert.Equal(25_000m, dashboard.Cartera.Monto);
        Assert.Equal(1, dashboard.Cartera.VentasConSaldo);
        var estadoPago = Assert.Single(dashboard.VentasPorEstadoPago);
        Assert.Equal(EstadoPagoVenta.AbonoParcial, estadoPago.Estado);
        Assert.Equal(1, estadoPago.Cantidad);
        Assert.Equal(40_000m, estadoPago.Monto);

        var exceeds = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos",
            new
            {
                monto = 25_001m,
                fechaPago,
                metodoPago = "Efectivo",
                referencia = (string?)null,
            });
        Assert.Equal(HttpStatusCode.BadRequest, exceeds.StatusCode);

        var replacement = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos",
            new
            {
                monto = 25_000m,
                fechaPago,
                metodoPago = "Efectivo",
                referencia = "Corregido",
            });
        Assert.Equal(HttpStatusCode.Created, replacement.StatusCode);

        var ventaFinal = await GetVentaAsync(client, ventaId);
        Assert.Equal(EstadoPagoVenta.Pagada, ventaFinal.EstadoPago);
        Assert.Equal(40_000m, ventaFinal.MontoPagado);
        Assert.Equal(0m, ventaFinal.SaldoPendiente);
        Assert.Equal(3, ventaFinal.Pagos.Count);
        Assert.Contains(
            ventaFinal.Pagos,
            pago => pago.PagoVentaId == segundoPago.PagoVentaId && pago.AnuladoEn != null);

        var dashboardFinal = await client.GetFromJsonAsync<VentasDashboardDto>(
            "/api/v1/dashboard/ventas");
        Assert.NotNull(dashboardFinal);
        Assert.Equal(40_000m, dashboardFinal!.CobrosPeriodo);
        Assert.Equal(40_000m, dashboardFinal.CobradoAcumuladoPeriodo);
        Assert.Equal(0m, dashboardFinal.Cartera.Monto);
        Assert.Equal(0, dashboardFinal.Cartera.VentasConSaldo);
        var estadoPagoFinal = Assert.Single(dashboardFinal.VentasPorEstadoPago);
        Assert.Equal(EstadoPagoVenta.Pagada, estadoPagoFinal.Estado);
        Assert.Equal(1, estadoPagoFinal.Cantidad);

        var duplicateAnnul = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos/{segundoPago.PagoVentaId}/anular",
            new { motivo = "Repetida" });
        Assert.Equal(HttpStatusCode.BadRequest, duplicateAnnul.StatusCode);
    }

    [Fact]
    public async Task CancelarVenta_ConPagoAnulado_ConservaHistorialYBlinqueaOperaciones()
    {
        var (client, _) = await CreateClientAsync();
        var ventaId = await CreateSaleAsync(
            client,
            [new PagoSeed(15_000m), new PagoSeed(25_000m)]);
        var ventaInicial = await GetVentaAsync(client, ventaId);
        var pagoAnular = Assert.Single(ventaInicial.Pagos, pago => pago.Monto == 25_000m);
        var pagoVigente = Assert.Single(ventaInicial.Pagos, pago => pago.Monto == 15_000m);

        var annulResponse = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos/{pagoAnular.PagoVentaId}/anular",
            new { motivo = "Pago duplicado" });
        Assert.Equal(HttpStatusCode.NoContent, annulResponse.StatusCode);

        var cancelResponse = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/cancelar",
            new { motivo = "Venta cancelada tras corregir pago" });
        Assert.Equal(HttpStatusCode.NoContent, cancelResponse.StatusCode);

        var venta = await GetVentaAsync(client, ventaId);
        Assert.Equal(EstadoVenta.Cancelada, venta.Estado);
        Assert.Equal(2, venta.Pagos.Count);
        Assert.Equal(15_000m, venta.MontoPagado);
        var anulado = Assert.Single(
            venta.Pagos,
            pago => pago.PagoVentaId == pagoAnular.PagoVentaId);
        Assert.NotNull(anulado.AnuladoEn);
        Assert.Equal("Pago duplicado", anulado.MotivoAnulacion);
        var vigente = Assert.Single(
            venta.Pagos,
            pago => pago.PagoVentaId == pagoVigente.PagoVentaId);
        Assert.Null(vigente.AnuladoEn);

        var annulAfterCancel = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos/{pagoVigente.PagoVentaId}/anular",
            new { motivo = "Intento tras cancelar" });
        Assert.Equal(HttpStatusCode.BadRequest, annulAfterCancel.StatusCode);

        var fechaPago = BusinessTime.ToBusinessDate(DateTime.UtcNow)
            .AddDays(-1)
            .ToDateOnly();
        var registerAfterCancel = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos",
            new
            {
                monto = 1_000m,
                fechaPago,
                metodoPago = "Efectivo",
                referencia = (string?)null,
            });
        Assert.Equal(HttpStatusCode.BadRequest, registerAfterCancel.StatusCode);

        var listado = await client.GetFromJsonAsync<VentaListadoDto>("/api/v1/ventas/ventas");
        Assert.NotNull(listado);
        var item = Assert.Single(listado!.Items, ventaItem => ventaItem.VentaId == ventaId);
        Assert.Null(item.EstadoPago);
        Assert.Equal(0m, listado.Resumen.Pagado);
        Assert.Equal(0m, listado.Resumen.Saldo);

        var dashboard = await client.GetFromJsonAsync<VentasDashboardDto>(
            "/api/v1/dashboard/ventas");
        Assert.NotNull(dashboard);
        Assert.Equal(0m, dashboard!.CobrosPeriodo);
        Assert.Equal(0m, dashboard.CobradoAcumuladoPeriodo);
        Assert.Equal(0, dashboard.Cartera.VentasConSaldo);
        Assert.Empty(dashboard.VentasPorEstadoPago);
    }

    private async Task<(HttpClient Client, int UsuarioId)> CreateClientAsync()
    {
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Editar),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Eliminar),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Cancelar),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver),
        };
        var usuarioId = await Factory.SeedUserWithPermissionsAsync(Email, permissions);
        var client = await Factory.CreateAuthenticatedClientAsync(Email);
        return (client, usuarioId);
    }

    private static async Task<VentaDto> GetVentaAsync(HttpClient client, int ventaId)
    {
        var venta = await client.GetFromJsonAsync<VentaDto>(
            $"/api/v1/ventas/ventas/{ventaId}");
        Assert.NotNull(venta);
        return venta!;
    }

    private async Task<int> CreateSaleAsync(HttpClient client, PagoSeed[] pagos)
    {
        var catalogs = await Factory.SeedInventarioCafeCatalogsAsync();
        var compra = await Factory.SeedCompraCafeConSaldoAsync();
        var loteResponse = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = $"LP{Guid.NewGuid():N}"[..20],
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime
                .ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            observacion = "Lote de prueba",
            tipoTuesteCafeId = compra.TipoTuesteCafeId,
            consumos = new[] { new { compraCafeId = compra.CompraCafeId, pesoKg = 1m } },
            ingresos = new[]
            {
                new
                {
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    cantidadPaquetes = 1,
                },
            },
        });
        loteResponse.EnsureSuccessStatusCode();
        var loteId = (await loteResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["loteCafeId"];

        var movimientoResponse = await client.PostAsJsonAsync(
            $"/api/v1/inventario/lotes/{loteId}/movimientos",
            new
            {
                tipoMovimiento = TipoMovimientoLoteCafe.Ingreso,
                presentacionCafeId = catalogs.Presentacion250Id,
                tipoCafeId = catalogs.TipoGranoId,
                cantidadPaquetes = 4,
                referencia = (string?)null,
                observacion = (string?)null,
            });
        movimientoResponse.EnsureSuccessStatusCode();

        var precioResponse = await client.PostAsJsonAsync("/api/v1/ventas/precios", new
        {
            nombre = "Publico",
            presentacionCafeId = catalogs.Presentacion250Id,
            precio = 20_000m,
            estado = EstadoCatalogoCafe.Activo,
        });
        precioResponse.EnsureSuccessStatusCode();
        var precioId = (await precioResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["precioVentaId"];

        var fechaPago = ProyectoCafe.Application.Common.BusinessTime
            .ToBusinessDate(DateTime.UtcNow)
            .AddDays(-1)
            .ToDateOnly();
        var createResponse = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            clienteId = (int?)null,
            fechaVenta = (DateTime?)null,
            observacion = (string?)null,
            pagos = pagos.Select(pago => new
            {
                monto = pago.Monto,
                fechaPago,
                metodoPago = pago.MetodoPago,
                referencia = pago.Referencia,
            }).ToArray(),
            detalles = new[]
            {
                new
                {
                    loteCafeId = loteId,
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    precioVentaId = precioId,
                    cantidadPaquetes = 2,
                },
            },
        });
        createResponse.EnsureSuccessStatusCode();
        return (await createResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];
    }

    private sealed record PagoSeed(decimal Monto, string MetodoPago = "Efectivo", string? Referencia = null);

    private sealed record ValidationErrorsResponse(Dictionary<string, string[]> Errors);
}
