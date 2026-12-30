using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Tests;

public sealed class VentasFiltrosIntegracionTests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    private const string Email = "ventas-filtros@test.local";

    public VentasFiltrosIntegracionTests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task FiltrosMultiples_UsaOrDentroDeCadaFiltroYAndEntreFiltros()
    {
        using var client = await CreateClientAsync();
        var escenario = await SeedEscenarioAsync();

        var porClientes = await GetVentasAsync(
            client,
            $"?clienteId={escenario.Cliente1Id}&clienteId={escenario.Cliente3Id}");
        Assert.Equal(
            Ordenar(escenario.Venta1Id, escenario.Venta2Id, escenario.Venta5Id),
            Ids(porClientes));

        var porClienteYEstado = await GetVentasAsync(
            client,
            $"?clienteId={escenario.Cliente1Id}&clienteId={escenario.Cliente2Id}" +
            "&estado=1&estado=2");
        Assert.Equal(
            Ordenar(escenario.Venta1Id, escenario.Venta2Id, escenario.Venta3Id),
            Ids(porClienteYEstado));

        var porEstadoEntrega = await GetVentasAsync(
            client,
            "?estadoEntrega=1&estadoEntrega=3");
        Assert.Equal(
            Ordenar(escenario.Venta1Id, escenario.Venta2Id, escenario.Venta5Id, escenario.Venta6Id),
            Ids(porEstadoEntrega));
    }

    [Fact]
    public async Task FiltrosUnicos_ConservanCompatibilidadConUrlsExistentes()
    {
        using var client = await CreateClientAsync();
        var escenario = await SeedEscenarioAsync();

        var porCliente = await GetVentasAsync(client, $"?clienteId={escenario.Cliente1Id}");
        Assert.Equal(Ordenar(escenario.Venta1Id, escenario.Venta2Id), Ids(porCliente));

        var porLote = await GetVentasAsync(client, $"?loteCafeId={escenario.Lote3Id}");
        Assert.Equal(Ordenar(escenario.Venta5Id), Ids(porLote));

        var porEstado = await GetVentasAsync(client, "?estado=3");
        Assert.Equal(Ordenar(escenario.Venta4Id), Ids(porEstado));

        var porEstadoEntrega = await GetVentasAsync(client, "?estadoEntrega=4");
        Assert.Equal(Ordenar(escenario.Venta3Id), Ids(porEstadoEntrega));

        var porEstadoPago = await GetVentasAsync(client, "?estadoPago=2");
        Assert.Equal(Ordenar(escenario.Venta3Id), Ids(porEstadoPago));
    }

    [Fact]
    public async Task SinFiltroEstado_ExcluyeAnuladasPorDefectoYConservaCanceladas()
    {
        using var client = await CreateClientAsync();
        var escenario = await SeedEscenarioAsync();

        var porDefecto = await GetVentasAsync(client, string.Empty);
        Assert.Contains(porDefecto, venta => venta.VentaId == escenario.Venta2Id);
        Assert.DoesNotContain(porDefecto, venta => venta.VentaId == escenario.Venta4Id);

        var anuladas = await GetVentasAsync(client, "?estado=3");
        var anulada = Assert.Single(anuladas);
        Assert.Equal(escenario.Venta4Id, anulada.VentaId);
        Assert.Equal(EstadoVenta.Anulada, anulada.Estado);
    }

    [Fact]
    public async Task FiltroLotesMultiples_NoDuplicaVentasConVariosLotes()
    {
        using var client = await CreateClientAsync();
        var escenario = await SeedEscenarioAsync();

        var ventas = await GetVentasAsync(
            client,
            $"?loteCafeId={escenario.Lote1Id}&loteCafeId={escenario.Lote2Id}");

        Assert.Equal(
            Ordenar(escenario.Venta1Id, escenario.Venta2Id, escenario.Venta3Id, escenario.Venta5Id),
            Ids(ventas));
        Assert.Equal(ventas.Length, ventas.Select(v => v.VentaId).Distinct().Count());
        Assert.Equal(1, ventas.Count(v => v.VentaId == escenario.Venta3Id));
    }

    [Fact]
    public async Task FiltroEstadoPago_CombinaCodigosYReservaSinCobroParaTotalCero()
    {
        using var client = await CreateClientAsync();
        var escenario = await SeedEscenarioAsync();

        var pendientes = await GetVentasAsync(client, "?estadoPago=1");
        Assert.Equal(Ordenar(escenario.Venta1Id), Ids(pendientes));

        var abonos = await GetVentasAsync(client, "?estadoPago=2");
        Assert.Equal(Ordenar(escenario.Venta3Id), Ids(abonos));
        Assert.DoesNotContain(abonos, v => v.VentaId == escenario.Venta2Id);

        var pagadas = await GetVentasAsync(client, "?estadoPago=3");
        Assert.Equal(Ordenar(escenario.Venta6Id), Ids(pagadas));
        Assert.DoesNotContain(pagadas, v => v.VentaId == escenario.Venta4Id);
        Assert.DoesNotContain(pagadas, v => v.VentaId == escenario.Venta5Id);

        var sinCobro = await GetVentasAsync(client, "?estadoPago=4");
        Assert.Equal(Ordenar(escenario.Venta5Id), Ids(sinCobro));

        var pendientesYSinCobro = await GetVentasAsync(client, "?estadoPago=1&estadoPago=4");
        Assert.Equal(
            Ordenar(escenario.Venta1Id, escenario.Venta5Id),
            Ids(pendientesYSinCobro));

        var abonosYPagadas = await GetVentasAsync(client, "?estadoPago=2&estadoPago=3");
        Assert.Equal(
            Ordenar(escenario.Venta3Id, escenario.Venta6Id),
            Ids(abonosYPagadas));

        var codigoInvalido = await GetVentasAsync(client, "?estadoPago=99");
        Assert.Empty(codigoInvalido);

        var validoYInvalido = await GetVentasAsync(client, "?estadoPago=1&estadoPago=99");
        Assert.Equal(Ordenar(escenario.Venta1Id), Ids(validoYInvalido));
    }

    [Fact]
    public async Task FiltroEstadoPago_ExcluyeNoRegistradasYElDtoNoExponeEstadoPagoEnganoso()
    {
        using var client = await CreateClientAsync();
        var escenario = await SeedEscenarioAsync();
        var noRegistradas = await SeedVentasNoRegistradasAsync();

        var todos = await GetListadoAsync(client, "?pagina=1&tamanoPagina=100");
        Assert.Equal(7, todos.Total);
        Assert.Equal(7, todos.Items.Count);

        var idsAnuladosExcluidos = new[]
        {
            escenario.Venta4Id,
            noRegistradas.AnuladaSinPagoId,
            noRegistradas.AnuladaSinCobroId,
        };
        Assert.DoesNotContain(todos.Items, venta => idsAnuladosExcluidos.Contains(venta.VentaId));

        var idsNoRegistrados = new[]
        {
            escenario.Venta2Id,
            noRegistradas.CanceladaSinPagoId,
            noRegistradas.CanceladaSinCobroId,
        };
        foreach (var ventaId in idsNoRegistrados)
        {
            var item = Assert.Single(todos.Items, venta => venta.VentaId == ventaId);
            Assert.NotEqual(EstadoVenta.Registrada, item.Estado);
            Assert.Null(item.EstadoPago);
        }
        Assert.All(
            todos.Items.Where(venta => venta.Estado == EstadoVenta.Registrada),
            venta => Assert.NotNull(venta.EstadoPago));

        var pendientes = await GetListadoAsync(client, "?estadoPago=1");
        Assert.Equal(Ordenar(escenario.Venta1Id), Ids(pendientes.Items));
        Assert.Equal(1, pendientes.Total);
        Assert.Equal(1, pendientes.TotalPaginas);
        Assert.Equal(100m, pendientes.Resumen.Total);
        Assert.Equal(0m, pendientes.Resumen.Pagado);
        Assert.Equal(100m, pendientes.Resumen.Saldo);

        var abonos = await GetListadoAsync(client, "?estadoPago=2");
        Assert.Equal(Ordenar(escenario.Venta3Id), Ids(abonos.Items));
        Assert.Equal(1, abonos.Total);
        Assert.Equal(1, abonos.TotalPaginas);
        Assert.Equal(100m, abonos.Resumen.Total);
        Assert.Equal(40m, abonos.Resumen.Pagado);
        Assert.Equal(60m, abonos.Resumen.Saldo);

        var pagadas = await GetListadoAsync(client, "?estadoPago=3");
        Assert.Equal(Ordenar(escenario.Venta6Id), Ids(pagadas.Items));
        Assert.Equal(1, pagadas.Total);
        Assert.Equal(1, pagadas.TotalPaginas);

        var sinCobro = await GetListadoAsync(client, "?estadoPago=4");
        Assert.Equal(Ordenar(escenario.Venta5Id), Ids(sinCobro.Items));
        Assert.Equal(1, sinCobro.Total);
        Assert.Equal(1, sinCobro.TotalPaginas);

        var combinado = await GetListadoAsync(
            client,
            "?estadoPago=1&estadoPago=2&estadoPago=3&estadoPago=4");
        Assert.Equal(
            Ordenar(
                escenario.Venta1Id,
                escenario.Venta3Id,
                escenario.Venta5Id,
                escenario.Venta6Id),
            Ids(combinado.Items));
        Assert.Equal(4, combinado.Total);
        Assert.Equal(1, combinado.TotalPaginas);
        Assert.Equal(5, combinado.Resumen.Productos);
        Assert.Equal(250m, combinado.Resumen.Total);
        Assert.Equal(90m, combinado.Resumen.Pagado);
        Assert.Equal(160m, combinado.Resumen.Saldo);
        Assert.All(combinado.Items, venta => Assert.NotNull(venta.EstadoPago));
        Assert.DoesNotContain(combinado.Items, venta => idsNoRegistrados.Contains(venta.VentaId));

        var anuladas = await GetListadoAsync(client, "?estado=3&pagina=1&tamanoPagina=2");
        Assert.Equal(3, anuladas.Total);
        Assert.Equal(2, anuladas.TotalPaginas);
        Assert.Equal(2, anuladas.Items.Count);
        Assert.All(anuladas.Items, venta =>
        {
            Assert.Equal(EstadoVenta.Anulada, venta.Estado);
            Assert.Null(venta.EstadoPago);
        });
        Assert.Equal(0m, anuladas.Resumen.Total);

        var anuladasPagina2 = await GetListadoAsync(client, "?estado=3&pagina=2&tamanoPagina=2");
        Assert.Single(anuladasPagina2.Items);
        Assert.All(anuladasPagina2.Items, venta =>
        {
            Assert.Equal(EstadoVenta.Anulada, venta.Estado);
            Assert.Null(venta.EstadoPago);
        });

        var canceladas = await GetListadoAsync(client, "?estado=2");
        Assert.Equal(3, canceladas.Total);
        Assert.Equal(1, canceladas.TotalPaginas);
        Assert.All(canceladas.Items, venta =>
        {
            Assert.Equal(EstadoVenta.Cancelada, venta.Estado);
            Assert.Null(venta.EstadoPago);
        });
    }

    [Fact]
    public async Task PaginacionPorDefectoYPersonalizada_DevuelveMetadatosYSkipTake()
    {
        using var client = await CreateClientAsync();
        var escenario = await SeedEscenarioAsync();

        var porDefecto = await GetListadoAsync(client, string.Empty);
        Assert.Equal(5, porDefecto.Total);
        Assert.Equal(1, porDefecto.Pagina);
        Assert.Equal(25, porDefecto.TamanoPagina);
        Assert.Equal(1, porDefecto.TotalPaginas);
        Assert.Equal(
            new[]
            {
                escenario.Venta1Id,
                escenario.Venta2Id,
                escenario.Venta3Id,
                escenario.Venta5Id,
                escenario.Venta6Id,
            },
            porDefecto.Items.Select(v => v.VentaId).ToArray());

        var personalizada = await GetListadoAsync(client, "?pagina=2&tamanoPagina=2");
        Assert.Equal(5, personalizada.Total);
        Assert.Equal(2, personalizada.Pagina);
        Assert.Equal(2, personalizada.TamanoPagina);
        Assert.Equal(3, personalizada.TotalPaginas);
        Assert.Equal(
            new[] { escenario.Venta3Id, escenario.Venta5Id },
            personalizada.Items.Select(v => v.VentaId).ToArray());

        var minimos = await GetListadoAsync(client, "?pagina=0&tamanoPagina=0");
        Assert.Equal(1, minimos.Pagina);
        Assert.Equal(1, minimos.TamanoPagina);
        Assert.Single(minimos.Items);

        var vacia = await GetListadoAsync(client, "?estadoPago=99");
        Assert.Equal(0, vacia.Total);
        Assert.Equal(1, vacia.Pagina);
        Assert.Equal(25, vacia.TamanoPagina);
        Assert.Equal(0, vacia.TotalPaginas);
        Assert.Empty(vacia.Items);
        Assert.Equal(0, vacia.Resumen.Productos);
        Assert.Equal(0m, vacia.Resumen.Total);
        Assert.Equal(0m, vacia.Resumen.Pagado);
        Assert.Equal(0m, vacia.Resumen.Saldo);
    }

    [Fact]
    public async Task Paginacion_TamanoPaginaMayorA100_SeAcotaA100()
    {
        using var client = await CreateClientAsync();
        await SeedVentasMasivasAsync(105);

        var listado = await GetListadoAsync(client, "?tamanoPagina=500");

        Assert.Equal(105, listado.Total);
        Assert.Equal(1, listado.Pagina);
        Assert.Equal(100, listado.TamanoPagina);
        Assert.Equal(2, listado.TotalPaginas);
        Assert.Equal(100, listado.Items.Count);
    }

    [Fact]
    public async Task Orden_EsFechaVentaDescendenteYNumeroVentaDescendente()
    {
        using var client = await CreateClientAsync();
        var fechaComun = new DateTime(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);
        await SeedVentasOrdenAsync(
            (101, fechaComun.AddHours(-1)),
            (202, fechaComun),
            (305, fechaComun),
            (150, fechaComun),
            (400, fechaComun.AddHours(1)));

        var primera = await GetListadoAsync(client, "?pagina=1&tamanoPagina=3");
        Assert.Equal(
            new[] { 400, 305, 202 },
            primera.Items.Select(v => v.NumeroVenta).ToArray());

        var segunda = await GetListadoAsync(client, "?pagina=2&tamanoPagina=3");
        Assert.Equal(
            new[] { 150, 101 },
            segunda.Items.Select(v => v.NumeroVenta).ToArray());
    }

    [Fact]
    public async Task Resumen_SeCalculaSobreTodoElConjuntoFiltradoYSoloRegistradas()
    {
        using var client = await CreateClientAsync();
        var escenario = await SeedEscenarioAsync();
        await SeedVentaObsequioAsync(escenario);

        var listado = await GetListadoAsync(client, "?pagina=1&tamanoPagina=2");

        Assert.Equal(2, listado.Items.Count);
        Assert.Equal(6, listado.Total);
        Assert.Equal(3, listado.TotalPaginas);
        Assert.Equal(8, listado.Resumen.Productos);
        Assert.Equal(250m, listado.Resumen.Total);
        Assert.Equal(90m, listado.Resumen.Pagado);
        Assert.Equal(160m, listado.Resumen.Saldo);

        var filtrado = await GetListadoAsync(
            client,
            $"?clienteId={escenario.Cliente1Id}");
        Assert.Equal(2, filtrado.Total);
        Assert.Equal(1, filtrado.Resumen.Productos);
        Assert.Equal(100m, filtrado.Resumen.Total);
        Assert.Equal(0m, filtrado.Resumen.Pagado);
        Assert.Equal(100m, filtrado.Resumen.Saldo);
    }

    [Fact]
    public async Task FiltroFechaDesdeMayorQueFechaHasta_DevuelveBadRequest()
    {
        using var client = await CreateClientAsync();

        var response = await client.GetAsync(
            "/api/v1/ventas/ventas?fechaDesde=2026-02-01&fechaHasta=2026-01-31");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>();
        Assert.NotNull(problem);
        Assert.True(problem!.Errors.ContainsKey("fechaHasta"));
    }

    [Theory]
    [InlineData("?numeroVenta=abc", "numeroVenta")]
    [InlineData("?numeroVenta=0", "numeroVenta")]
    [InlineData("?pagina=abc", "pagina")]
    [InlineData("?tamanoPagina=abc", "tamanoPagina")]
    public async Task ParametrosNumericosInvalidos_DevuelvenBadRequest(
        string query,
        string campo)
    {
        using var client = await CreateClientAsync();

        var response = await client.GetAsync($"/api/v1/ventas/ventas{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>();
        Assert.NotNull(problem);
        Assert.True(problem!.Errors.ContainsKey(campo));
    }

    [Fact]
    public async Task PaginaEnteraMuyAlta_DevuelveListaVaciaSinError()
    {
        using var client = await CreateClientAsync();
        await SeedEscenarioAsync();

        var listado = await GetListadoAsync(
            client,
            "?pagina=2147483647&tamanoPagina=100");

        Assert.Equal(5, listado.Total);
        Assert.Equal(2147483647, listado.Pagina);
        Assert.Equal(100, listado.TamanoPagina);
        Assert.Empty(listado.Items);
        Assert.Equal(5, listado.Resumen.Productos);
        Assert.Equal(250m, listado.Resumen.Total);
    }

    private async Task<HttpClient> CreateClientAsync()
    {
        await Factory.SeedUserWithPermissionsAsync(
            Email,
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver));
        return await Factory.CreateAuthenticatedClientAsync(Email);
    }

    private static async Task<VentaListadoDto> GetListadoAsync(HttpClient client, string query)
    {
        var response = await client.GetAsync($"/api/v1/ventas/ventas{query}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var listado = await response.Content.ReadFromJsonAsync<VentaListadoDto>();
        Assert.NotNull(listado);
        return listado!;
    }

    private static async Task<VentaListadoItemDto[]> GetVentasAsync(HttpClient client, string query)
    {
        var listado = await GetListadoAsync(client, query);
        return listado.Items.ToArray();
    }

    private static int[] Ids(IEnumerable<VentaListadoItemDto> ventas) =>
        ventas.Select(v => v.VentaId).OrderBy(id => id).ToArray();

    private static int[] Ordenar(params int[] ids) =>
        ids.OrderBy(id => id).ToArray();

    private async Task<VentasNoRegistradasEscenario> SeedVentasNoRegistradasAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var now = DateTime.UtcNow;

        var anuladaSinPago = NuevaVenta(
            8, null, EstadoVenta.Anulada, EstadoEntregaVenta.PendientePreparacion,
            100m, now, []);
        var canceladaSinPago = NuevaVenta(
            9, null, EstadoVenta.Cancelada, EstadoEntregaVenta.PendientePreparacion,
            100m, now, []);
        var anuladaSinCobro = NuevaVenta(
            10, null, EstadoVenta.Anulada, EstadoEntregaVenta.Entregada,
            0m, now, []);
        var canceladaSinCobro = NuevaVenta(
            11, null, EstadoVenta.Cancelada, EstadoEntregaVenta.Entregada,
            0m, now, []);
        db.Ventas.AddRange(
            anuladaSinPago,
            canceladaSinPago,
            anuladaSinCobro,
            canceladaSinCobro);
        await db.SaveChangesAsync();

        return new VentasNoRegistradasEscenario(
            anuladaSinPago.VentaId,
            canceladaSinPago.VentaId,
            anuladaSinCobro.VentaId,
            canceladaSinCobro.VentaId);
    }

    private async Task SeedVentasMasivasAsync(int cantidad)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        db.Ventas.AddRange(Enumerable.Range(1, cantidad).Select(index => new Venta
        {
            NumeroVenta = 20_000 + index,
            FechaVenta = now.AddSeconds(-index),
            Estado = EstadoVenta.Registrada,
            EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
            Total = 10m,
            CreadoEn = now,
        }));
        await db.SaveChangesAsync();
    }

    private async Task SeedVentasOrdenAsync(params (int NumeroVenta, DateTime FechaVenta)[] ventas)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var now = DateTime.UtcNow;
        db.Ventas.AddRange(ventas.Select(venta => new Venta
        {
            NumeroVenta = venta.NumeroVenta,
            FechaVenta = venta.FechaVenta,
            Estado = EstadoVenta.Registrada,
            EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
            Total = 10m,
            CreadoEn = now,
        }));
        await db.SaveChangesAsync();
    }

    private async Task SeedVentaObsequioAsync(Escenario escenario)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var now = DateTime.UtcNow;
        db.Ventas.Add(new Venta
        {
            NumeroVenta = 7,
            FechaVenta = now.AddMinutes(-7),
            ClienteId = escenario.Cliente3Id,
            Estado = EstadoVenta.Registrada,
            EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
            Total = 0m,
            CreadoEn = now,
            Detalles =
            [
                new VentaDetalle
                {
                    PresentacionCafeId = 1,
                    TipoCafeId = 1,
                    PrecioVentaId = 1,
                    LoteCafeId = escenario.Lote1Id,
                    CantidadPaquetes = 3,
                    PrecioUnitario = 0m,
                    Subtotal = 0m,
                    EsObsequio = true,
                    MotivoObsequio = "Degustación",
                    CreadoEn = now,
                },
            ],
        });
        await db.SaveChangesAsync();
    }

    private async Task<Escenario> SeedEscenarioAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var now = DateTime.UtcNow;

        var cliente1 = NuevoCliente("Cliente 1", "900001", now);
        var cliente2 = NuevoCliente("Cliente 2", "900002", now);
        var cliente3 = NuevoCliente("Cliente 3", "900003", now);
        db.Clientes.AddRange(cliente1, cliente2, cliente3);

        var lote1 = NuevoLote("LOTE-FILTRO-1", now);
        var lote2 = NuevoLote("LOTE-FILTRO-2", now);
        var lote3 = NuevoLote("LOTE-FILTRO-3", now);
        db.LotesCafeTerminado.AddRange(lote1, lote2, lote3);
        await db.SaveChangesAsync();

        var venta1 = NuevaVenta(
            1, cliente1.ClienteId, EstadoVenta.Registrada, EstadoEntregaVenta.PendientePreparacion,
            100m, now, [lote1.LoteCafeId]);
        var venta2 = NuevaVenta(
            2, cliente1.ClienteId, EstadoVenta.Cancelada, EstadoEntregaVenta.ListaParaEntregar,
            100m, now, [lote2.LoteCafeId], 40m);
        var venta3 = NuevaVenta(
            3, cliente2.ClienteId, EstadoVenta.Registrada, EstadoEntregaVenta.Entregada,
            100m, now, [lote1.LoteCafeId, lote2.LoteCafeId], 20m, 20m);
        var venta4 = NuevaVenta(
            4, cliente2.ClienteId, EstadoVenta.Anulada, EstadoEntregaVenta.Entregada,
            100m, now, [lote3.LoteCafeId], 100m);
        var venta5 = NuevaVenta(
            5, cliente3.ClienteId, EstadoVenta.Registrada, EstadoEntregaVenta.PendientePreparacion,
            0m, now, [lote2.LoteCafeId, lote3.LoteCafeId]);
        var venta6 = NuevaVenta(
            6, null, EstadoVenta.Registrada, EstadoEntregaVenta.ListaParaEntregar,
            50m, now, [], 50m);
        db.Ventas.AddRange(venta1, venta2, venta3, venta4, venta5, venta6);
        await db.SaveChangesAsync();

        return new Escenario(
            venta1.VentaId,
            venta2.VentaId,
            venta3.VentaId,
            venta4.VentaId,
            venta5.VentaId,
            venta6.VentaId,
            cliente1.ClienteId,
            cliente2.ClienteId,
            cliente3.ClienteId,
            lote1.LoteCafeId,
            lote2.LoteCafeId,
            lote3.LoteCafeId);
    }

    private static Cliente NuevoCliente(string nombre, string identificacion, DateTime now) =>
        new()
        {
            TipoIdentificacion = "NIT",
            NumeroIdentificacion = identificacion,
            Nombre = nombre,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };

    private static LoteCafeTerminado NuevoLote(string codigo, DateTime now) =>
        new()
        {
            CodigoLote = codigo,
            FechaProduccion = DateOnly.FromDateTime(now),
            Estado = EstadoLoteCafe.Activo,
            CreadoEn = now,
        };

    private static Venta NuevaVenta(
        int numeroVenta,
        int? clienteId,
        EstadoVenta estado,
        EstadoEntregaVenta estadoEntrega,
        decimal total,
        DateTime now,
        int[] loteIds,
        params decimal[] pagos)
    {
        return new Venta
        {
            NumeroVenta = numeroVenta,
            FechaVenta = now.AddMinutes(-numeroVenta),
            ClienteId = clienteId,
            Estado = estado,
            EstadoEntrega = estadoEntrega,
            Total = total,
            CreadoEn = now,
            Detalles = loteIds.Select(loteId => new VentaDetalle
            {
                PresentacionCafeId = 1,
                TipoCafeId = 1,
                PrecioVentaId = 1,
                LoteCafeId = loteId,
                CantidadPaquetes = 1,
                PrecioUnitario = total,
                Subtotal = total,
                CreadoEn = now,
            }).ToList(),
            Pagos = pagos.Select((monto, index) => new PagoVenta
            {
                Monto = monto,
                FechaPago = DateOnly.FromDateTime(now),
                MetodoPago = "Efectivo",
                Referencia = $"Pago {index + 1}",
                CreadoEn = now,
            }).ToList(),
        };
    }

    private sealed record Escenario(
        int Venta1Id,
        int Venta2Id,
        int Venta3Id,
        int Venta4Id,
        int Venta5Id,
        int Venta6Id,
        int Cliente1Id,
        int Cliente2Id,
        int Cliente3Id,
        int Lote1Id,
        int Lote2Id,
        int Lote3Id);

    private sealed record VentasNoRegistradasEscenario(
        int AnuladaSinPagoId,
        int CanceladaSinPagoId,
        int AnuladaSinCobroId,
        int CanceladaSinCobroId);

    private sealed class ValidationProblemResponse
    {
        public Dictionary<string, string[]> Errors { get; set; } = new();
    }
}
