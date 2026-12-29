using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.DTOs.Dashboard;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class DashboardVentasEndpointTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private static int _numeroVenta;

    [Fact]
    public async Task VentasDashboard_BaseVacia_DevuelveCerosYListasVacias()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-empty@test.local");

        var response = await client.GetAsync("/api/v1/dashboard/ventas");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<VentasDashboardDto>();
        Assert.NotNull(dto);
        Assert.Equal("30d", dto!.Periodo.Codigo);
        Assert.Equal(new DateOnly(2026, 11, 1), dto.Periodo.Desde);
        Assert.Equal(new DateOnly(2026, 11, 30), dto.Periodo.Hasta);
        Assert.Equal(new DateOnly(2026, 10, 2), dto.Periodo.ComparativoDesde);
        Assert.Equal(new DateOnly(2026, 10, 31), dto.Periodo.ComparativoHasta);

        Assert.Equal(0m, dto.MontoVendido.Actual);
        Assert.Equal(0m, dto.MontoVendido.Anterior);
        Assert.Null(dto.MontoVendido.VariacionPorcentaje);
        Assert.Equal(0m, dto.CantidadVentas.Actual);
        Assert.Equal(0m, dto.TicketPromedio.Actual);
        Assert.Equal(0m, dto.CobrosPeriodo);
        Assert.Equal(0m, dto.CobradoAcumuladoPeriodo);
        Assert.Equal(0m, dto.PorcentajeCobradoPeriodo);
        Assert.Equal(0m, dto.Cartera.Monto);
        Assert.Equal(0, dto.Cartera.VentasConSaldo);
        Assert.Equal(0m, dto.Cartera.MontoMayor30Dias);
        Assert.Equal(0, dto.Cartera.VentasMayor30Dias);
        Assert.Empty(dto.VentasPorEstadoPago);
        Assert.Equal(0, dto.Entregas.Abiertas);
        Assert.Empty(dto.Entregas.PorEstado);
        Assert.Empty(dto.TopClientes);
        Assert.Empty(dto.TopProductos);
        Assert.Empty(dto.VentasRecientes);
        Assert.Equal(0, dto.ClientesConVentas);

        Assert.Equal(30, dto.Serie.Count);
        Assert.All(dto.Serie, punto =>
        {
            Assert.Equal(0m, punto.Monto);
            Assert.Equal(0, punto.Cantidad);
        });
    }

    [Fact]
    public async Task VentasDashboard_ExcluyeVentasCanceladasYAnuladas()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-estados@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var clienteId = await SeedClienteAsync(factory, "Cliente registrado");

        await SeedVentaAsync(
            factory,
            clienteId,
            new DateTime(2026, 11, 10, 9, 0, 0, DateTimeKind.Utc),
            100000m,
            estado: EstadoVenta.Registrada,
            presentacionCafeId: catalogs.Presentacion250Id,
            tipoCafeId: catalogs.TipoGranoId,
            cantidadPaquetes: 1);
        await SeedVentaAsync(
            factory,
            clienteId,
            new DateTime(2026, 11, 11, 9, 0, 0, DateTimeKind.Utc),
            200000m,
            estado: EstadoVenta.Cancelada,
            presentacionCafeId: catalogs.Presentacion250Id,
            tipoCafeId: catalogs.TipoGranoId,
            cantidadPaquetes: 5);
        await SeedVentaAsync(
            factory,
            clienteId,
            new DateTime(2026, 11, 12, 9, 0, 0, DateTimeKind.Utc),
            300000m,
            estado: EstadoVenta.Anulada,
            presentacionCafeId: catalogs.Presentacion250Id,
            tipoCafeId: catalogs.TipoGranoId,
            cantidadPaquetes: 10);

        var dto = await GetVentasAsync(client);

        Assert.Equal(100000m, dto.MontoVendido.Actual);
        Assert.Equal(1m, dto.CantidadVentas.Actual);
        Assert.Equal(100000m, dto.TicketPromedio.Actual);
        Assert.Equal(0m, dto.CobrosPeriodo);
        Assert.Equal(100000m, dto.Cartera.Monto);
        Assert.Equal(1, dto.Cartera.VentasConSaldo);

        var estado = Assert.Single(dto.VentasPorEstadoPago);
        Assert.Equal(EstadoPagoVenta.PendientePago, estado.Estado);
        Assert.Equal(1, estado.Cantidad);
        Assert.Equal(100000m, estado.Monto);

        Assert.Equal(1, dto.Entregas.Abiertas);
        var entrega = Assert.Single(dto.Entregas.PorEstado);
        Assert.Equal(EstadoEntregaVenta.PendientePreparacion, entrega.Estado);
        Assert.Equal(1, entrega.Cantidad);

        var producto = Assert.Single(dto.TopProductos);
        Assert.Equal(1, producto.Paquetes);
        Assert.Equal(100000m, producto.Total);

        var reciente = Assert.Single(dto.VentasRecientes);
        Assert.Equal(100000m, reciente.Total);
        Assert.Equal(EstadoPagoVenta.PendientePago, reciente.EstadoPago);
        Assert.False(reciente.ContieneObsequios);
        Assert.Equal(0, dto.UnidadesObsequiadas);
        Assert.Equal(0m, dto.ValorListaObsequiado);
        Assert.Equal(1, dto.ClientesConVentas);
    }

    [Fact]
    public async Task VentasDashboard_VentaMixtaYVentaSoloObsequio_SeparaMetricasYNoDiluyeTicket()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-obsequios@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        await SeedVentaMixtaAsync(
            factory,
            new DateTime(2026, 11, 15, 9, 0, 0, DateTimeKind.Utc),
            catalogs.Presentacion250Id,
            catalogs.TipoGranoId,
            cantidadPagada: 2,
            precioPagado: 50_000m,
            cantidadObsequio: 3,
            precioReferenciaObsequio: 20_000m);

        await SeedVentaAsync(
            factory,
            null,
            new DateTime(2026, 11, 16, 9, 0, 0, DateTimeKind.Utc),
            0m,
            presentacionCafeId: catalogs.Presentacion454Id,
            tipoCafeId: catalogs.TipoGranoId,
            cantidadPaquetes: 4,
            esObsequio: true,
            motivoObsequio: "Cliente frecuente",
            precioReferenciaUnitario: 15_000m);

        var dto = await GetVentasAsync(client);

        Assert.Equal(100_000m, dto.MontoVendido.Actual);
        Assert.Equal(2m, dto.CantidadVentas.Actual);
        // El denominador del ticket solo incluye ventas con total > 0.
        Assert.Equal(100_000m, dto.TicketPromedio.Actual);
        Assert.Equal(7, dto.UnidadesObsequiadas);
        Assert.Equal(120_000m, dto.ValorListaObsequiado);

        var producto250 = Assert.Single(
            dto.TopProductos,
            p => p.Presentacion == "250 g");
        Assert.Equal(2, producto250.Paquetes);
        Assert.Equal(100_000m, producto250.Total);
        Assert.Equal(3, producto250.UnidadesObsequiadas);
        Assert.Equal(60_000m, producto250.ValorListaObsequiado);

        var producto454 = Assert.Single(
            dto.TopProductos,
            p => p.Presentacion == "454 g");
        Assert.Equal(0, producto454.Paquetes);
        Assert.Equal(0m, producto454.Total);
        Assert.Equal(4, producto454.UnidadesObsequiadas);
        Assert.Equal(60_000m, producto454.ValorListaObsequiado);

        var pendiente = Assert.Single(
            dto.VentasPorEstadoPago,
            e => e.Estado == EstadoPagoVenta.PendientePago);
        Assert.Equal(1, pendiente.Cantidad);
        Assert.Equal(100_000m, pendiente.Monto);

        var pagada = Assert.Single(
            dto.VentasPorEstadoPago,
            e => e.Estado == EstadoPagoVenta.Pagada);
        Assert.Equal(1, pagada.Cantidad);
        Assert.Equal(0m, pagada.Monto);

        Assert.All(dto.VentasRecientes, v => Assert.True(v.ContieneObsequios));
        var soloObsequio = Assert.Single(
            dto.VentasRecientes,
            v => v.Total == 0m);
        Assert.Equal(EstadoPagoVenta.Pagada, soloObsequio.EstadoPago);
    }

    [Fact]
    public async Task VentasDashboard_SoloObsequios_TicketCeroYEstadoPagada()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-solo-obsequios@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        await SeedVentaAsync(
            factory,
            null,
            new DateTime(2026, 11, 15, 9, 0, 0, DateTimeKind.Utc),
            0m,
            presentacionCafeId: catalogs.Presentacion250Id,
            tipoCafeId: catalogs.TipoGranoId,
            cantidadPaquetes: 6,
            esObsequio: true,
            motivoObsequio: "Degustación",
            precioReferenciaUnitario: 12_000m);

        var dto = await GetVentasAsync(client);

        Assert.Equal(0m, dto.MontoVendido.Actual);
        Assert.Equal(1m, dto.CantidadVentas.Actual);
        Assert.Equal(0m, dto.TicketPromedio.Actual);
        Assert.Equal(6, dto.UnidadesObsequiadas);
        Assert.Equal(72_000m, dto.ValorListaObsequiado);

        var producto = Assert.Single(dto.TopProductos);
        Assert.Equal(0, producto.Paquetes);
        Assert.Equal(0m, producto.Total);
        Assert.Equal(6, producto.UnidadesObsequiadas);
        Assert.Equal(72_000m, producto.ValorListaObsequiado);

        var estado = Assert.Single(dto.VentasPorEstadoPago);
        Assert.Equal(EstadoPagoVenta.Pagada, estado.Estado);
        Assert.Equal(1, estado.Cantidad);
        Assert.Equal(0m, estado.Monto);

        var reciente = Assert.Single(dto.VentasRecientes);
        Assert.Equal(EstadoPagoVenta.Pagada, reciente.EstadoPago);
        Assert.True(reciente.ContieneObsequios);
    }

    [Fact]
    public async Task VentasDashboard_TopProductosUsaSubtotalNetoConDescuentoPorLinea()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-descuento@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        await SeedVentaConDosLineasAsync(
            factory,
            new DateTime(2026, 11, 15, 9, 0, 0, DateTimeKind.Utc),
            catalogs.Presentacion250Id,
            catalogs.TipoGranoId,
            cantidad1: 2,
            precio1: 20_000m,
            descuento1: 4_000m,
            catalogs.Presentacion454Id,
            catalogs.TipoGranoId,
            cantidad2: 1,
            precio2: 30_000m,
            descuento2: 0m);

        var dto = await GetVentasAsync(client);

        Assert.Equal(66_000m, dto.MontoVendido.Actual);
        var producto250 = Assert.Single(
            dto.TopProductos,
            p => p.Presentacion == "250 g");
        Assert.Equal(2, producto250.Paquetes);
        Assert.Equal(36_000m, producto250.Total);
        var producto454 = Assert.Single(
            dto.TopProductos,
            p => p.Presentacion == "454 g");
        Assert.Equal(1, producto454.Paquetes);
        Assert.Equal(30_000m, producto454.Total);
        var reciente = Assert.Single(dto.VentasRecientes);
        Assert.Equal(66_000m, reciente.Total);
    }

    [Fact]
    public async Task VentasDashboard_DosVentasConPagos_CalculaFacturadoCobrosCarteraYEstados()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-pagos@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        await SeedVentaAsync(
            factory,
            null,
            new DateTime(2026, 11, 10, 9, 0, 0, DateTimeKind.Utc),
            100000m,
            montoPagado: 40000m,
            fechaPago: new DateTime(2026, 11, 12, 10, 0, 0, DateTimeKind.Utc),
            presentacionCafeId: catalogs.Presentacion250Id,
            tipoCafeId: catalogs.TipoGranoId,
            cantidadPaquetes: 2);
        await SeedVentaAsync(
            factory,
            null,
            new DateTime(2026, 11, 20, 9, 0, 0, DateTimeKind.Utc),
            50000m,
            montoPagado: 50000m,
            fechaPago: new DateTime(2026, 11, 21, 10, 0, 0, DateTimeKind.Utc),
            presentacionCafeId: catalogs.Presentacion454Id,
            tipoCafeId: catalogs.TipoMolidoId,
            cantidadPaquetes: 1);

        var dto = await GetVentasAsync(client);

        Assert.Equal(150000m, dto.MontoVendido.Actual);
        Assert.Equal(2m, dto.CantidadVentas.Actual);
        Assert.Equal(75000m, dto.TicketPromedio.Actual);
        Assert.Equal(90000m, dto.CobrosPeriodo);
        Assert.Equal(90000m, dto.CobradoAcumuladoPeriodo);
        Assert.Equal(60m, dto.PorcentajeCobradoPeriodo);

        Assert.Equal(60000m, dto.Cartera.Monto);
        Assert.Equal(1, dto.Cartera.VentasConSaldo);
        Assert.Equal(0m, dto.Cartera.MontoMayor30Dias);
        Assert.Equal(0, dto.Cartera.VentasMayor30Dias);

        Assert.Equal(2, dto.VentasPorEstadoPago.Count);
        var abono = Assert.Single(
            dto.VentasPorEstadoPago,
            estado => estado.Estado == EstadoPagoVenta.AbonoParcial);
        Assert.Equal(1, abono.Cantidad);
        Assert.Equal(100000m, abono.Monto);

        var pagada = Assert.Single(
            dto.VentasPorEstadoPago,
            estado => estado.Estado == EstadoPagoVenta.Pagada);
        Assert.Equal(1, pagada.Cantidad);
        Assert.Equal(50000m, pagada.Monto);

        Assert.Equal(2, dto.VentasRecientes.Count);
        Assert.Equal(50000m, dto.VentasRecientes[0].Total);
        Assert.Equal(EstadoPagoVenta.Pagada, dto.VentasRecientes[0].EstadoPago);
    }

    [Fact]
    public async Task VentasDashboard_PagoDeVentaDeOtroPeriodo_AfectaCobrosPeroNoFacturado()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-otro-periodo@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        await SeedVentaAsync(
            factory,
            null,
            new DateTime(2026, 10, 15, 9, 0, 0, DateTimeKind.Utc),
            120000m,
            montoPagado: 30000m,
            fechaPago: new DateTime(2026, 11, 10, 10, 0, 0, DateTimeKind.Utc),
            presentacionCafeId: catalogs.Presentacion250Id,
            tipoCafeId: catalogs.TipoGranoId,
            cantidadPaquetes: 1);

        var dto = await GetVentasAsync(client);

        Assert.Equal(0m, dto.MontoVendido.Actual);
        Assert.Equal(0m, dto.CantidadVentas.Actual);
        Assert.Equal(120000m, dto.MontoVendido.Anterior);
        Assert.Equal(30000m, dto.CobrosPeriodo);
        Assert.Equal(0m, dto.CobradoAcumuladoPeriodo);
        Assert.Equal(0m, dto.PorcentajeCobradoPeriodo);

        Assert.Equal(90000m, dto.Cartera.Monto);
        Assert.Equal(1, dto.Cartera.VentasConSaldo);
        Assert.Equal(90000m, dto.Cartera.MontoMayor30Dias);
        Assert.Equal(1, dto.Cartera.VentasMayor30Dias);
        Assert.Empty(dto.VentasPorEstadoPago);
    }

    [Fact]
    public async Task VentasDashboard_VentaSinCliente_ApareceComoSinCliente()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-sin-cliente@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        await SeedVentaAsync(
            factory,
            null,
            new DateTime(2026, 11, 15, 9, 0, 0, DateTimeKind.Utc),
            25000m,
            presentacionCafeId: catalogs.Presentacion250Id,
            tipoCafeId: catalogs.TipoGranoId);

        var dto = await GetVentasAsync(client);

        var top = Assert.Single(dto.TopClientes);
        Assert.Null(top.ClienteId);
        Assert.Equal("Sin cliente", top.Nombre);
        Assert.Equal(1, top.Ventas);
        Assert.Equal(25000m, top.Total);
        Assert.Equal(0, dto.ClientesConVentas);
        Assert.Equal("Sin cliente", Assert.Single(dto.VentasRecientes).Cliente);
    }

    [Fact]
    public async Task VentasDashboard_CalculaVariacionContraPeriodoAnterior()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-variacion@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        await SeedVentaAsync(
            factory,
            null,
            new DateTime(2026, 10, 15, 9, 0, 0, DateTimeKind.Utc),
            1000m,
            presentacionCafeId: catalogs.Presentacion250Id,
            tipoCafeId: catalogs.TipoGranoId);
        await SeedVentaAsync(
            factory,
            null,
            new DateTime(2026, 11, 15, 9, 0, 0, DateTimeKind.Utc),
            1500m,
            presentacionCafeId: catalogs.Presentacion250Id,
            tipoCafeId: catalogs.TipoGranoId);

        var dto = await GetVentasAsync(client);

        Assert.Equal(1500m, dto.MontoVendido.Actual);
        Assert.Equal(1000m, dto.MontoVendido.Anterior);
        Assert.Equal(50m, dto.MontoVendido.VariacionPorcentaje);
        Assert.Equal(1m, dto.CantidadVentas.Actual);
        Assert.Equal(1m, dto.CantidadVentas.Anterior);
        Assert.Equal(0m, dto.CantidadVentas.VariacionPorcentaje);
        Assert.Equal(1500m, dto.TicketPromedio.Actual);
        Assert.Equal(1000m, dto.TicketPromedio.Anterior);
        Assert.Equal(50m, dto.TicketPromedio.VariacionPorcentaje);
    }

    [Fact]
    public async Task VentasDashboard_PeriodoAnteriorEnCero_DevuelveVariacionNula()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-sin-base@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        await SeedVentaAsync(
            factory,
            null,
            new DateTime(2026, 11, 15, 9, 0, 0, DateTimeKind.Utc),
            1500m,
            presentacionCafeId: catalogs.Presentacion250Id,
            tipoCafeId: catalogs.TipoGranoId);

        var dto = await GetVentasAsync(client);

        Assert.Equal(1500m, dto.MontoVendido.Actual);
        Assert.Equal(0m, dto.MontoVendido.Anterior);
        Assert.Null(dto.MontoVendido.VariacionPorcentaje);
        Assert.Null(dto.CantidadVentas.VariacionPorcentaje);
        Assert.Null(dto.TicketPromedio.VariacionPorcentaje);
    }

    [Fact]
    public async Task VentasDashboard_LimitesDelPeriodo_SonInclusivos()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-limites@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        await SeedVentaAsync(
            factory,
            null,
            new DateTime(2026, 11, 1, 5, 0, 0, DateTimeKind.Utc),
            100m,
            presentacionCafeId: catalogs.Presentacion250Id,
            tipoCafeId: catalogs.TipoGranoId);
        await SeedVentaAsync(
            factory,
            null,
            new DateTime(2026, 12, 1, 4, 59, 59, DateTimeKind.Utc),
            200m,
            presentacionCafeId: catalogs.Presentacion250Id,
            tipoCafeId: catalogs.TipoGranoId);
        await SeedVentaAsync(
            factory,
            null,
            new DateTime(2026, 11, 1, 4, 59, 59, DateTimeKind.Utc),
            400m,
            presentacionCafeId: catalogs.Presentacion250Id,
            tipoCafeId: catalogs.TipoGranoId);
        await SeedVentaAsync(
            factory,
            null,
            new DateTime(2026, 12, 1, 5, 0, 0, DateTimeKind.Utc),
            800m,
            presentacionCafeId: catalogs.Presentacion250Id,
            tipoCafeId: catalogs.TipoGranoId);

        var dto = await GetVentasAsync(client);

        Assert.Equal(2m, dto.CantidadVentas.Actual);
        Assert.Equal(300m, dto.MontoVendido.Actual);
        Assert.Equal(100m, dto.Serie[0].Monto);
        Assert.Equal(200m, dto.Serie[^1].Monto);
    }

    [Fact]
    public async Task VentasDashboard_RangoPersonalizado_FiltraYComparaPeriodoAnterior()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-ventas-personalizado@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        await SeedVentaAsync(
            factory, null, new DateTime(2026, 10, 30, 9, 0, 0, DateTimeKind.Utc), 400m,
            presentacionCafeId: catalogs.Presentacion250Id, tipoCafeId: catalogs.TipoGranoId);
        await SeedVentaAsync(
            factory, null, new DateTime(2026, 11, 10, 9, 0, 0, DateTimeKind.Utc), 100m,
            presentacionCafeId: catalogs.Presentacion250Id, tipoCafeId: catalogs.TipoGranoId);
        await SeedVentaAsync(
            factory, null, new DateTime(2026, 11, 20, 9, 0, 0, DateTimeKind.Utc), 200m,
            presentacionCafeId: catalogs.Presentacion250Id, tipoCafeId: catalogs.TipoGranoId);
        await SeedVentaAsync(
            factory, null, new DateTime(2026, 11, 21, 9, 0, 0, DateTimeKind.Utc), 800m,
            presentacionCafeId: catalogs.Presentacion250Id, tipoCafeId: catalogs.TipoGranoId);

        var dto = await GetVentasAsync(
            client,
            "?periodo=personalizado&desde=2026-11-10&hasta=2026-11-20");

        Assert.Equal("personalizado", dto.Periodo.Codigo);
        Assert.Equal(new DateOnly(2026, 11, 10), dto.Periodo.Desde);
        Assert.Equal(new DateOnly(2026, 11, 20), dto.Periodo.Hasta);
        Assert.Equal(new DateOnly(2026, 10, 30), dto.Periodo.ComparativoDesde);
        Assert.Equal(new DateOnly(2026, 11, 9), dto.Periodo.ComparativoHasta);
        Assert.Equal(300m, dto.MontoVendido.Actual);
        Assert.Equal(2m, dto.CantidadVentas.Actual);
        Assert.Equal(400m, dto.MontoVendido.Anterior);
        Assert.Equal(11, dto.Serie.Count);
        Assert.Equal(new DateOnly(2026, 11, 10), dto.Serie[0].Fecha);
        Assert.Equal(new DateOnly(2026, 11, 20), dto.Serie[^1].Fecha);
    }

    [Fact]
    public async Task VentasDashboard_TodoElHistorial_IncluyeTodosLosRegistrosSinComparativo()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-ventas-todo@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        await SeedVentaAsync(
            factory, null, new DateTime(2024, 1, 15, 9, 0, 0, DateTimeKind.Utc), 100m,
            presentacionCafeId: catalogs.Presentacion250Id, tipoCafeId: catalogs.TipoGranoId);
        await SeedVentaAsync(
            factory, null, new DateTime(2026, 11, 20, 9, 0, 0, DateTimeKind.Utc), 200m,
            presentacionCafeId: catalogs.Presentacion250Id, tipoCafeId: catalogs.TipoGranoId);

        var dto = await GetVentasAsync(client, "?periodo=todo");

        Assert.Equal("todo", dto.Periodo.Codigo);
        Assert.Equal(300m, dto.MontoVendido.Actual);
        Assert.Equal(2m, dto.CantidadVentas.Actual);
        Assert.Equal(0m, dto.MontoVendido.Anterior);
        Assert.Null(dto.MontoVendido.VariacionPorcentaje);
        Assert.Equal(2, dto.Serie.Count);
        Assert.Equal(new DateOnly(2024, 1, 15), dto.Serie[0].Fecha);
        Assert.Equal(new DateOnly(2026, 11, 20), dto.Serie[1].Fecha);
    }

    [Fact]
    public async Task VentasDashboard_RangoPersonalizadoInvertido_DevuelveValidationProblem()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-ventas-rango@test.local");

        var response = await client.GetAsync(
            "/api/v1/dashboard/ventas?periodo=personalizado&desde=2026-11-30&hasta=2026-11-01");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(problem!.Errors.ContainsKey("desde"));
    }

    [Fact]
    public async Task VentasDashboard_SinSesion_DevuelveUnauthorized()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/dashboard/ventas");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task VentasDashboard_SinPermisoDeVentas_DevuelveForbidden()
    {
        await using var factory = CreateFactory();
        await factory.SeedUserWithPermissionsAsync(
            "dashboard-sin-permiso@test.local",
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync(
            "dashboard-sin-permiso@test.local");

        var response = await client.GetAsync("/api/v1/dashboard/ventas");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task VentasDashboard_PeriodoInvalido_DevuelveValidationProblem()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-periodo@test.local");

        var response = await client.GetAsync("/api/v1/dashboard/ventas?periodo=trimestre");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(problem!.Errors.ContainsKey("periodo"));
    }

    [Theory]
    [InlineData("7d", 7)]
    [InlineData("30d", 30)]
    [InlineData("90d", 90)]
    [InlineData("mes", 30)]
    public async Task VentasDashboard_CodigosDePeriodo_DevuelvenSerieDelTamanoEsperado(
        string codigo,
        int dias)
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, $"dashboard-{codigo}@test.local");

        var dto = await GetVentasAsync(client, $"?periodo={codigo}");

        Assert.Equal(codigo, dto.Periodo.Codigo);
        Assert.Equal(dias, dto.Serie.Count);
        Assert.Equal(Now.DateTime.Date, dto.Periodo.Hasta.ToDateTime(TimeOnly.MinValue));
    }

    private static ProyectoCafeApiFactory CreateFactory() =>
        new(configureServices: services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new FixedTimeProvider(Now));
        });

    private static async Task<HttpClient> CreateClientAsync(
        ProyectoCafeApiFactory factory,
        string email)
    {
        await factory.SeedUserWithPermissionsAsync(
            email,
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver));
        return await factory.CreateAuthenticatedClientAsync(email);
    }

    private static async Task<VentasDashboardDto> GetVentasAsync(
        HttpClient client,
        string query = "")
    {
        var dto = await client.GetFromJsonAsync<VentasDashboardDto>(
            $"/api/v1/dashboard/ventas{query}");
        Assert.NotNull(dto);
        return dto!;
    }

    private static async Task<int> SeedClienteAsync(
        ProyectoCafeApiFactory factory,
        string nombre)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var cliente = new Cliente
        {
            TipoIdentificacion = "CC",
            NumeroIdentificacion = Guid.NewGuid().ToString("N"),
            Nombre = nombre,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = Now.UtcDateTime,
        };

        db.Clientes.Add(cliente);
        await db.SaveChangesAsync();
        return cliente.ClienteId;
    }

    private static async Task<int> SeedVentaAsync(
        ProyectoCafeApiFactory factory,
        int? clienteId,
        DateTime fechaVenta,
        decimal total,
        EstadoVenta estado = EstadoVenta.Registrada,
        EstadoEntregaVenta estadoEntrega = EstadoEntregaVenta.PendientePreparacion,
        decimal montoPagado = 0m,
        DateTime? fechaPago = null,
        int presentacionCafeId = 0,
        int tipoCafeId = 0,
        int cantidadPaquetes = 1,
        bool esObsequio = false,
        string? motivoObsequio = null,
        decimal? precioReferenciaUnitario = null)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();

        var cliente = clienteId.HasValue
            ? await db.Clientes.FindAsync(clienteId.Value)
            : null;
        var presentacion = await db.PresentacionesCafe.FindAsync(presentacionCafeId)
            ?? throw new InvalidOperationException("La presentación de prueba no existe.");
        var tipoCafe = await db.TiposCafe.FindAsync(tipoCafeId)
            ?? throw new InvalidOperationException("El tipo de café de prueba no existe.");

        var precio = new PrecioVenta
        {
            Nombre = $"Prueba-{Guid.NewGuid():N}",
            PresentacionCafeId = presentacionCafeId,
            PresentacionCafe = presentacion,
            Precio = total / cantidadPaquetes,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = Now.UtcDateTime,
        };
        db.PreciosVenta.Add(precio);
        await db.SaveChangesAsync();

        var venta = new Venta
        {
            NumeroVenta = Interlocked.Increment(ref _numeroVenta),
            FechaVenta = fechaVenta,
            ClienteId = clienteId,
            Cliente = cliente,
            Estado = estado,
            EstadoEntrega = estadoEntrega,
            Total = total,
            CreadoEn = Now.UtcDateTime,
        };

        venta.Detalles.Add(new VentaDetalle
        {
            PresentacionCafeId = presentacionCafeId,
            PresentacionCafe = presentacion,
            TipoCafeId = tipoCafeId,
            TipoCafe = tipoCafe,
            PrecioVentaId = precio.PrecioVentaId,
            PrecioVenta = precio,
            CantidadPaquetes = cantidadPaquetes,
            PrecioUnitario = esObsequio ? 0m : precio.Precio,
            Subtotal = esObsequio ? 0m : total,
            EsObsequio = esObsequio,
            MotivoObsequio = esObsequio ? motivoObsequio ?? "Cortesía" : null,
            PrecioReferenciaUnitario = esObsequio ? precioReferenciaUnitario : null,
            CreadoEn = Now.UtcDateTime,
        });

        if (montoPagado > 0m)
        {
            venta.Pagos.Add(new PagoVenta
            {
                Monto = montoPagado,
                FechaPago = fechaPago is { } fpago
                    ? DateOnly.FromDateTime(fpago)
                    : fechaVenta.ToDateOnly(),
                MetodoPago = "Efectivo",
                CreadoEn = Now.UtcDateTime,
            });
        }

        db.Ventas.Add(venta);
        await db.SaveChangesAsync();
        return venta.VentaId;
    }

    private static async Task<int> SeedVentaConDosLineasAsync(
        ProyectoCafeApiFactory factory,
        DateTime fechaVenta,
        int presentacion1Id,
        int tipoCafe1Id,
        int cantidad1,
        decimal precio1,
        decimal descuento1,
        int presentacion2Id,
        int tipoCafe2Id,
        int cantidad2,
        decimal precio2,
        decimal descuento2)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();

        var presentacion1 = await db.PresentacionesCafe.FindAsync(presentacion1Id)
            ?? throw new InvalidOperationException("La presentación 1 de prueba no existe.");
        var tipo1 = await db.TiposCafe.FindAsync(tipoCafe1Id)
            ?? throw new InvalidOperationException("El tipo de café 1 de prueba no existe.");
        var presentacion2 = await db.PresentacionesCafe.FindAsync(presentacion2Id)
            ?? throw new InvalidOperationException("La presentación 2 de prueba no existe.");
        var tipo2 = await db.TiposCafe.FindAsync(tipoCafe2Id)
            ?? throw new InvalidOperationException("El tipo de café 2 de prueba no existe.");

        var tarifa1 = new PrecioVenta
        {
            Nombre = $"Prueba-descuento-1-{Guid.NewGuid():N}",
            PresentacionCafeId = presentacion1Id,
            PresentacionCafe = presentacion1,
            Precio = precio1,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = Now.UtcDateTime,
        };
        var tarifa2 = new PrecioVenta
        {
            Nombre = $"Prueba-descuento-2-{Guid.NewGuid():N}",
            PresentacionCafeId = presentacion2Id,
            PresentacionCafe = presentacion2,
            Precio = precio2,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = Now.UtcDateTime,
        };
        db.PreciosVenta.AddRange(tarifa1, tarifa2);
        await db.SaveChangesAsync();

        var subtotal1 = cantidad1 * precio1;
        var subtotal2 = cantidad2 * precio2;
        var venta = new Venta
        {
            NumeroVenta = Interlocked.Increment(ref _numeroVenta),
            FechaVenta = fechaVenta,
            Estado = EstadoVenta.Registrada,
            EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
            Total = subtotal1 - descuento1 + subtotal2 - descuento2,
            CreadoEn = Now.UtcDateTime,
        };

        venta.Detalles.Add(new VentaDetalle
        {
            PresentacionCafeId = presentacion1Id,
            PresentacionCafe = presentacion1,
            TipoCafeId = tipoCafe1Id,
            TipoCafe = tipo1,
            PrecioVentaId = tarifa1.PrecioVentaId,
            PrecioVenta = tarifa1,
            CantidadPaquetes = cantidad1,
            PrecioUnitario = precio1,
            Subtotal = subtotal1,
            DescuentoMonto = descuento1,
            CreadoEn = Now.UtcDateTime,
        });
        venta.Detalles.Add(new VentaDetalle
        {
            PresentacionCafeId = presentacion2Id,
            PresentacionCafe = presentacion2,
            TipoCafeId = tipoCafe2Id,
            TipoCafe = tipo2,
            PrecioVentaId = tarifa2.PrecioVentaId,
            PrecioVenta = tarifa2,
            CantidadPaquetes = cantidad2,
            PrecioUnitario = precio2,
            Subtotal = subtotal2,
            DescuentoMonto = descuento2,
            CreadoEn = Now.UtcDateTime,
        });

        db.Ventas.Add(venta);
        await db.SaveChangesAsync();
        return venta.VentaId;
    }

    private static async Task<int> SeedVentaMixtaAsync(
        ProyectoCafeApiFactory factory,
        DateTime fechaVenta,
        int presentacionCafeId,
        int tipoCafeId,
        int cantidadPagada,
        decimal precioPagado,
        int cantidadObsequio,
        decimal precioReferenciaObsequio)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();

        var presentacion = await db.PresentacionesCafe.FindAsync(presentacionCafeId)
            ?? throw new InvalidOperationException("La presentación de prueba no existe.");
        var tipoCafe = await db.TiposCafe.FindAsync(tipoCafeId)
            ?? throw new InvalidOperationException("El tipo de café de prueba no existe.");

        var tarifa = new PrecioVenta
        {
            Nombre = $"Prueba-mixta-{Guid.NewGuid():N}",
            PresentacionCafeId = presentacionCafeId,
            PresentacionCafe = presentacion,
            Precio = precioPagado,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = Now.UtcDateTime,
        };
        db.PreciosVenta.Add(tarifa);
        await db.SaveChangesAsync();

        var subtotalPagado = cantidadPagada * tarifa.Precio;
        var venta = new Venta
        {
            NumeroVenta = Interlocked.Increment(ref _numeroVenta),
            FechaVenta = fechaVenta,
            Estado = EstadoVenta.Registrada,
            EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
            Total = subtotalPagado,
            CreadoEn = Now.UtcDateTime,
        };

        venta.Detalles.Add(new VentaDetalle
        {
            PresentacionCafeId = presentacionCafeId,
            PresentacionCafe = presentacion,
            TipoCafeId = tipoCafeId,
            TipoCafe = tipoCafe,
            PrecioVentaId = tarifa.PrecioVentaId,
            PrecioVenta = tarifa,
            CantidadPaquetes = cantidadPagada,
            PrecioUnitario = tarifa.Precio,
            Subtotal = subtotalPagado,
            CreadoEn = Now.UtcDateTime,
        });
        venta.Detalles.Add(new VentaDetalle
        {
            PresentacionCafeId = presentacionCafeId,
            PresentacionCafe = presentacion,
            TipoCafeId = tipoCafeId,
            TipoCafe = tipoCafe,
            PrecioVentaId = tarifa.PrecioVentaId,
            PrecioVenta = tarifa,
            CantidadPaquetes = cantidadObsequio,
            PrecioUnitario = 0m,
            Subtotal = 0m,
            EsObsequio = true,
            MotivoObsequio = "Obsequio mixto",
            PrecioReferenciaUnitario = precioReferenciaObsequio,
            CreadoEn = Now.UtcDateTime,
        });

        db.Ventas.Add(venta);
        await db.SaveChangesAsync();
        return venta.VentaId;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
