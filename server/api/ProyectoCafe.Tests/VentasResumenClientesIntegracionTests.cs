using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Tests;

public sealed class VentasResumenClientesIntegracionTests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    private const string Email = "ventas-resumen-clientes@test.local";

    public VentasResumenClientesIntegracionTests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task AgrupaPorCliente_IncluyeInactivosYSinCliente_YCalculaSoloRegistradas()
    {
        using var client = await CreateClientAsync();
        var escenario = await SeedEscenarioAsync();

        var response = await client.GetAsync("/api/v1/ventas/ventas/resumen-clientes");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using (var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()))
        {
            var root = json.RootElement;
            Assert.True(root.TryGetProperty("items", out _));
            Assert.True(root.TryGetProperty("totalGrupos", out _));
            Assert.True(root.TryGetProperty("totalVentas", out _));
            Assert.True(root.TryGetProperty("pagina", out _));
            Assert.True(root.TryGetProperty("tamanoPagina", out _));
            Assert.True(root.TryGetProperty("totalPaginas", out _));
            Assert.True(root.TryGetProperty("resumen", out _));
        }

        var resultado = await response.Content.ReadFromJsonAsync<VentaResumenClientesDto>();
        Assert.NotNull(resultado);

        Assert.Equal(3, resultado!.TotalGrupos);
        Assert.Equal(5, resultado.TotalVentas);
        Assert.Equal(4, resultado.TotalVentasRegistradas);
        Assert.Equal(1, resultado.TotalVentasNoComputables);
        Assert.Equal(1, resultado.Pagina);
        Assert.Equal(25, resultado.TamanoPagina);
        Assert.Equal(1, resultado.TotalPaginas);

        Assert.Equal(
            new int?[] { escenario.Cliente3Id, escenario.Cliente1Id, null },
            resultado.Items.Select(x => x.ClienteId).ToArray());

        var grupoCarla = resultado.Items[0];
        Assert.Equal("Carla", grupoCarla.ClienteNombre);
        Assert.Equal(1, grupoCarla.VentasRegistradas);
        Assert.Equal(0, grupoCarla.VentasNoComputables);
        Assert.Equal(2, grupoCarla.Unidades);
        Assert.Equal(300m, grupoCarla.Total);
        Assert.Equal(100m, grupoCarla.Pagado);
        Assert.Equal(200m, grupoCarla.Saldo);
        Assert.Equal(escenario.Fechas[5], grupoCarla.UltimaVenta);

        var grupoAna = resultado.Items[1];
        Assert.Equal("Ana", grupoAna.ClienteNombre);
        Assert.Equal(2, grupoAna.VentasRegistradas);
        Assert.Equal(1, grupoAna.VentasNoComputables);
        Assert.Equal(6, grupoAna.Unidades);
        Assert.Equal(150m, grupoAna.Total);
        Assert.Equal(80m, grupoAna.Pagado);
        Assert.Equal(70m, grupoAna.Saldo);
        Assert.Equal(escenario.Fechas[3], grupoAna.UltimaVenta);

        var grupoSinCliente = resultado.Items[2];
        Assert.Null(grupoSinCliente.ClienteId);
        Assert.Null(grupoSinCliente.ClienteNombre);
        Assert.Equal(1, grupoSinCliente.VentasRegistradas);
        Assert.Equal(0, grupoSinCliente.VentasNoComputables);
        Assert.Equal(1, grupoSinCliente.Unidades);
        Assert.Equal(40m, grupoSinCliente.Total);
        Assert.Equal(0m, grupoSinCliente.Pagado);
        Assert.Equal(40m, grupoSinCliente.Saldo);
        Assert.Equal(escenario.Fechas[6], grupoSinCliente.UltimaVenta);

        Assert.Equal(9, resultado.Resumen.Productos);
        Assert.Equal(490m, resultado.Resumen.Total);
        Assert.Equal(180m, resultado.Resumen.Pagado);
        Assert.Equal(310m, resultado.Resumen.Saldo);

        var anuladas = await GetResumenAsync(client, "?estado=3");
        Assert.Equal(2, anuladas.TotalGrupos);
        Assert.Equal(2, anuladas.TotalVentas);
        Assert.Equal(0, anuladas.TotalVentasRegistradas);
        Assert.Equal(2, anuladas.TotalVentasNoComputables);
        Assert.Equal(
            new int?[] { escenario.Cliente2Id, null },
            anuladas.Items.Select(x => x.ClienteId).ToArray());
        var grupoBeto = anuladas.Items[0];
        Assert.Equal("Beto", grupoBeto.ClienteNombre);
        Assert.Equal(0, grupoBeto.VentasRegistradas);
        Assert.Equal(1, grupoBeto.VentasNoComputables);
        Assert.Equal(0, grupoBeto.Unidades);
        Assert.Equal(0m, grupoBeto.Total);
        Assert.Equal(0m, grupoBeto.Pagado);
        Assert.Equal(0m, grupoBeto.Saldo);
        Assert.Equal(escenario.Fechas[4], grupoBeto.UltimaVenta);
        var grupoSinClienteAnulada = anuladas.Items[1];
        Assert.Null(grupoSinClienteAnulada.ClienteId);
        Assert.Equal(0, grupoSinClienteAnulada.VentasRegistradas);
        Assert.Equal(1, grupoSinClienteAnulada.VentasNoComputables);
        Assert.Equal(0m, grupoSinClienteAnulada.Total);
        Assert.Equal(escenario.Fechas[7], grupoSinClienteAnulada.UltimaVenta);
    }

    [Fact]
    public async Task FiltrosSeAplicanAntesDeAgrupar()
    {
        using var client = await CreateClientAsync();
        var escenario = await SeedEscenarioAsync();

        var soloCanceladas = await GetResumenAsync(client, "?estado=2");
        Assert.Equal(1, soloCanceladas.TotalGrupos);
        Assert.Equal(1, soloCanceladas.TotalVentas);
        var grupoAna = Assert.Single(soloCanceladas.Items);
        Assert.Equal(escenario.Cliente1Id, grupoAna.ClienteId);
        Assert.Equal(0, grupoAna.VentasRegistradas);
        Assert.Equal(1, grupoAna.VentasNoComputables);
        Assert.Equal(0, grupoAna.Unidades);
        Assert.Equal(0m, grupoAna.Total);
        Assert.Equal(0m, grupoAna.Pagado);
        Assert.Equal(0m, grupoAna.Saldo);
        Assert.Equal(escenario.Fechas[3], grupoAna.UltimaVenta);
        Assert.Equal(0, soloCanceladas.Resumen.Productos);
        Assert.Equal(0m, soloCanceladas.Resumen.Total);

        var porLote = await GetResumenAsync(client, $"?loteCafeId={escenario.Lote1Id}");
        Assert.Equal(2, porLote.TotalGrupos);
        Assert.Equal(3, porLote.TotalVentas);
        Assert.Equal(
            new int?[] { escenario.Cliente1Id, null },
            porLote.Items.Select(x => x.ClienteId).ToArray());
        Assert.Equal(1, porLote.Items[0].VentasRegistradas);
        Assert.Equal(1, porLote.Items[0].VentasNoComputables);
        Assert.Equal(2, porLote.Items[0].Unidades);
        Assert.Equal(100m, porLote.Items[0].Total);
        Assert.Equal(30m, porLote.Items[0].Pagado);
        Assert.Equal(70m, porLote.Items[0].Saldo);
        Assert.Equal(1, porLote.Items[1].VentasRegistradas);
        Assert.Equal(0, porLote.Items[1].VentasNoComputables);
        Assert.Equal(40m, porLote.Items[1].Total);
        Assert.Equal(3, porLote.Resumen.Productos);
        Assert.Equal(140m, porLote.Resumen.Total);
        Assert.Equal(30m, porLote.Resumen.Pagado);
        Assert.Equal(110m, porLote.Resumen.Saldo);

        var ventaNumero = await GetResumenAsync(client, "?numeroVenta=6");
        var grupoVenta6 = Assert.Single(ventaNumero.Items);
        Assert.Null(grupoVenta6.ClienteId);
        Assert.Equal(1, grupoVenta6.VentasRegistradas);
        Assert.Equal(0, grupoVenta6.VentasNoComputables);
        Assert.Equal(40m, grupoVenta6.Total);

        var clienteYEstadoSinCoincidencias = await GetResumenAsync(
            client,
            $"?clienteId={escenario.Cliente2Id}&estado=2");
        Assert.Equal(0, clienteYEstadoSinCoincidencias.TotalGrupos);
        Assert.Equal(0, clienteYEstadoSinCoincidencias.TotalVentas);
        Assert.Empty(clienteYEstadoSinCoincidencias.Items);
        Assert.Equal(0, clienteYEstadoSinCoincidencias.TotalPaginas);

        var loteYSinCliente = await GetResumenAsync(
            client,
            $"?loteCafeId={escenario.Lote2Id}&sinCliente=true");
        Assert.Equal(0, loteYSinCliente.TotalGrupos);
        Assert.Equal(0, loteYSinCliente.TotalVentas);
        Assert.Empty(loteYSinCliente.Items);

        var loteYSinClienteAnulada = await GetResumenAsync(
            client,
            $"?loteCafeId={escenario.Lote2Id}&sinCliente=true&estado=3");
        var grupoSinCliente = Assert.Single(loteYSinClienteAnulada.Items);
        Assert.Null(grupoSinCliente.ClienteId);
        Assert.Equal(0, grupoSinCliente.VentasRegistradas);
        Assert.Equal(1, grupoSinCliente.VentasNoComputables);
        Assert.Equal(0m, grupoSinCliente.Total);
        Assert.Equal(escenario.Fechas[7], grupoSinCliente.UltimaVenta);
    }

    [Fact]
    public async Task SinCliente_FiltraEnListadoPlanoYResumen_YSoportaOrConClienteId()
    {
        using var client = await CreateClientAsync();
        var escenario = await SeedEscenarioAsync();

        var soloSinClientePlano = await GetListadoPlanoAsync(client, "?sinCliente=true");
        Assert.Equal(
            Ordenar(escenario.Venta6Id),
            Ids(soloSinClientePlano.Items));

        var clienteMasSinClientePlano = await GetListadoPlanoAsync(
            client,
            $"?clienteId={escenario.Cliente3Id}&sinCliente=true");
        Assert.Equal(
            Ordenar(escenario.Venta5Id, escenario.Venta6Id),
            Ids(clienteMasSinClientePlano.Items));

        var sinClienteFalsoPlano = await GetListadoPlanoAsync(client, "?sinCliente=false");
        Assert.Equal(5, sinClienteFalsoPlano.Total);

        var clienteConSinClienteFalsoPlano = await GetListadoPlanoAsync(
            client,
            $"?clienteId={escenario.Cliente3Id}&sinCliente=false");
        Assert.Equal(Ordenar(escenario.Venta5Id), Ids(clienteConSinClienteFalsoPlano.Items));

        var soloSinCliente = await GetResumenAsync(client, "?sinCliente=true");
        Assert.Equal(1, soloSinCliente.TotalGrupos);
        Assert.Equal(1, soloSinCliente.TotalVentas);
        var grupoSinCliente = Assert.Single(soloSinCliente.Items);
        Assert.Null(grupoSinCliente.ClienteId);
        Assert.Null(grupoSinCliente.ClienteNombre);
        Assert.Equal(1, grupoSinCliente.VentasRegistradas);
        Assert.Equal(0, grupoSinCliente.VentasNoComputables);
        Assert.Equal(1, grupoSinCliente.Unidades);
        Assert.Equal(40m, grupoSinCliente.Total);
        Assert.Equal(0m, grupoSinCliente.Pagado);
        Assert.Equal(40m, grupoSinCliente.Saldo);
        Assert.Equal(escenario.Fechas[6], grupoSinCliente.UltimaVenta);
        Assert.Equal(1, soloSinCliente.Resumen.Productos);
        Assert.Equal(40m, soloSinCliente.Resumen.Total);
        Assert.Equal(0m, soloSinCliente.Resumen.Pagado);
        Assert.Equal(40m, soloSinCliente.Resumen.Saldo);

        var clienteMasSinCliente = await GetResumenAsync(
            client,
            $"?clienteId={escenario.Cliente3Id}&sinCliente=true");
        Assert.Equal(2, clienteMasSinCliente.TotalGrupos);
        Assert.Equal(2, clienteMasSinCliente.TotalVentas);
        Assert.Equal(
            new int?[] { escenario.Cliente3Id, null },
            clienteMasSinCliente.Items.Select(x => x.ClienteId).ToArray());
        Assert.Equal(3, clienteMasSinCliente.Resumen.Productos);
        Assert.Equal(340m, clienteMasSinCliente.Resumen.Total);
        Assert.Equal(100m, clienteMasSinCliente.Resumen.Pagado);
        Assert.Equal(240m, clienteMasSinCliente.Resumen.Saldo);
    }

    [Fact]
    public async Task PaginacionPorGrupos_YResumenGeneralNoDependeDeLaPagina()
    {
        using var client = await CreateClientAsync();
        var escenario = await SeedEscenarioAsync();

        var segundaPagina = await GetResumenAsync(client, "?pagina=2&tamanoPagina=2");
        Assert.Equal(3, segundaPagina.TotalGrupos);
        Assert.Equal(5, segundaPagina.TotalVentas);
        Assert.Equal(2, segundaPagina.Pagina);
        Assert.Equal(2, segundaPagina.TamanoPagina);
        Assert.Equal(2, segundaPagina.TotalPaginas);
        Assert.Equal(
            new int?[] { null },
            segundaPagina.Items.Select(x => x.ClienteId).ToArray());
        Assert.Equal(9, segundaPagina.Resumen.Productos);
        Assert.Equal(490m, segundaPagina.Resumen.Total);
        Assert.Equal(180m, segundaPagina.Resumen.Pagado);
        Assert.Equal(310m, segundaPagina.Resumen.Saldo);

        var minimos = await GetResumenAsync(client, "?pagina=0&tamanoPagina=0");
        Assert.Equal(1, minimos.Pagina);
        Assert.Equal(1, minimos.TamanoPagina);
        Assert.Equal(3, minimos.TotalPaginas);
        Assert.Equal(escenario.Cliente3Id, Assert.Single(minimos.Items).ClienteId);

        var tamanoAcotado = await GetResumenAsync(client, "?tamanoPagina=500");
        Assert.Equal(100, tamanoAcotado.TamanoPagina);
        Assert.Equal(1, tamanoAcotado.TotalPaginas);
        Assert.Equal(3, tamanoAcotado.Items.Count);

        var paginaAlta = await GetResumenAsync(client, "?pagina=2147483647&tamanoPagina=100");
        Assert.Equal(2147483647, paginaAlta.Pagina);
        Assert.Empty(paginaAlta.Items);
        Assert.Equal(3, paginaAlta.TotalGrupos);
        Assert.Equal(490m, paginaAlta.Resumen.Total);
    }

    [Fact]
    public async Task OrdenamientoPorCampos_YDesempates()
    {
        using var client = await CreateClientAsync();
        var escenario = await SeedEscenarioAsync();
        var a = escenario.Cliente1Id;
        var c = escenario.Cliente3Id;

        var casos = new (string Query, int?[] Esperado)[]
        {
            ("?ordenarPor=cliente&direccion=asc", [a, c, null]),
            ("?ordenarPor=cliente&direccion=desc", [c, a, null]),
            ("?ordenarPor=ventas&direccion=asc", [c, null, a]),
            ("?ordenarPor=ventas&direccion=desc", [a, c, null]),
            ("?ordenarPor=unidades&direccion=asc", [null, c, a]),
            ("?ordenarPor=unidades&direccion=desc", [a, c, null]),
            ("?ordenarPor=total&direccion=asc", [null, a, c]),
            ("?ordenarPor=total&direccion=desc", [c, a, null]),
            ("?ordenarPor=pagado&direccion=asc", [null, a, c]),
            ("?ordenarPor=pagado&direccion=desc", [c, a, null]),
            ("?ordenarPor=saldo&direccion=asc", [null, a, c]),
            ("?ordenarPor=saldo&direccion=desc", [c, a, null]),
            ("?ordenarPor=ultimaVenta&direccion=asc", [a, c, null]),
            ("?ordenarPor=ultimaVenta&direccion=desc", [null, c, a]),
            ("?ordenarPor=CLIENTE&direccion=ASC", [a, c, null]),
        };

        foreach (var (query, esperado) in casos)
        {
            var resultado = await GetResumenAsync(client, query);
            Assert.Equal(
                esperado,
                resultado.Items.Select(x => x.ClienteId).ToArray());
        }

        var porDefecto = await GetResumenAsync(client, string.Empty);
        Assert.Equal(new int?[] { c, a, null }, porDefecto.Items.Select(x => x.ClienteId).ToArray());
        Assert.Equal(escenario.Cliente1Id, a);
    }

    [Theory]
    [InlineData("?ordenarPor=desconocido", "ordenarPor")]
    [InlineData("?direccion=arriba", "direccion")]
    [InlineData("?numeroVenta=abc", "numeroVenta")]
    [InlineData("?numeroVenta=0", "numeroVenta")]
    [InlineData("?pagina=abc", "pagina")]
    [InlineData("?tamanoPagina=abc", "tamanoPagina")]
    [InlineData("?fechaDesde=2026-02-01&fechaHasta=2026-01-31", "fechaHasta")]
    public async Task ValidacionesParametrosInvalidos_DevuelvenBadRequest(
        string query,
        string campo)
    {
        using var client = await CreateClientAsync();

        var response = await client.GetAsync($"/api/v1/ventas/ventas/resumen-clientes{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>();
        Assert.NotNull(problem);
        Assert.True(problem!.Errors.ContainsKey(campo));
    }

    private async Task<HttpClient> CreateClientAsync()
    {
        await Factory.SeedUserWithPermissionsAsync(
            Email,
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver));
        return await Factory.CreateAuthenticatedClientAsync(Email);
    }

    private static async Task<VentaResumenClientesDto> GetResumenAsync(HttpClient client, string query)
    {
        var response = await client.GetAsync($"/api/v1/ventas/ventas/resumen-clientes{query}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var resultado = await response.Content.ReadFromJsonAsync<VentaResumenClientesDto>();
        Assert.NotNull(resultado);
        return resultado!;
    }

    private static async Task<VentaListadoDto> GetListadoPlanoAsync(HttpClient client, string query)
    {
        var response = await client.GetAsync($"/api/v1/ventas/ventas{query}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var resultado = await response.Content.ReadFromJsonAsync<VentaListadoDto>();
        Assert.NotNull(resultado);
        return resultado!;
    }

    private static int[] Ids(IEnumerable<VentaListadoItemDto> ventas) =>
        ventas.Select(v => v.VentaId).OrderBy(id => id).ToArray();

    private static int[] Ordenar(params int[] ids) =>
        ids.OrderBy(id => id).ToArray();

    private async Task<Escenario> SeedEscenarioAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        var clienteAna = NuevoCliente("Ana", "900101", EstadoCatalogoCafe.Activo, now);
        var clienteBeto = NuevoCliente("Beto", "900102", EstadoCatalogoCafe.Activo, now);
        var clienteCarla = NuevoCliente("Carla", "900103", EstadoCatalogoCafe.Inactivo, now);
        db.Clientes.AddRange(clienteAna, clienteBeto, clienteCarla);

        var lote1 = NuevoLote("LOTE-RES-1", now);
        var lote2 = NuevoLote("LOTE-RES-2", now);
        var lote3 = NuevoLote("LOTE-RES-3", now);
        db.LotesCafeTerminado.AddRange(lote1, lote2, lote3);
        await db.SaveChangesAsync();

        var fechas = new DateTime[8];
        for (var i = 1; i <= 7; i++)
        {
            fechas[i] = now.AddHours(i);
        }

        var venta1 = NuevaVenta(
            1,
            clienteAna.ClienteId,
            EstadoVenta.Registrada,
            EstadoEntregaVenta.PendientePreparacion,
            100m,
            fechas[1],
            now,
            [(lote1.LoteCafeId, 2, false, 50m)],
            [(30m, false), (20m, true)]);
        var venta2 = NuevaVenta(
            2,
            clienteAna.ClienteId,
            EstadoVenta.Registrada,
            EstadoEntregaVenta.Entregada,
            50m,
            fechas[2],
            now,
            [(lote2.LoteCafeId, 1, false, 50m), (lote2.LoteCafeId, 3, true, 0m)],
            [(50m, false)]);
        var venta3 = NuevaVenta(
            3,
            clienteAna.ClienteId,
            EstadoVenta.Cancelada,
            EstadoEntregaVenta.PendientePreparacion,
            999m,
            fechas[3],
            now,
            [(lote1.LoteCafeId, 2, false, 500m)],
            [(100m, false)]);
        var venta4 = NuevaVenta(
            4,
            clienteBeto.ClienteId,
            EstadoVenta.Anulada,
            EstadoEntregaVenta.Entregada,
            200m,
            fechas[4],
            now,
            [(lote2.LoteCafeId, 1, false, 200m)],
            [(50m, false)]);
        var venta5 = NuevaVenta(
            5,
            clienteCarla.ClienteId,
            EstadoVenta.Registrada,
            EstadoEntregaVenta.ListaParaEntregar,
            300m,
            fechas[5],
            now,
            [(lote3.LoteCafeId, 2, false, 150m)],
            [(100m, false), (50m, true)]);
        var venta6 = NuevaVenta(
            6,
            null,
            EstadoVenta.Registrada,
            EstadoEntregaVenta.PendientePreparacion,
            40m,
            fechas[6],
            now,
            [(lote1.LoteCafeId, 1, false, 40m)],
            []);
        var venta7 = NuevaVenta(
            7,
            null,
            EstadoVenta.Anulada,
            EstadoEntregaVenta.Entregada,
            500m,
            fechas[7],
            now,
            [(lote2.LoteCafeId, 1, false, 500m)],
            [(10m, false)]);

        db.Ventas.AddRange(venta1, venta2, venta3, venta4, venta5, venta6, venta7);
        await db.SaveChangesAsync();

        return new Escenario(
            venta1.VentaId,
            venta2.VentaId,
            venta3.VentaId,
            venta4.VentaId,
            venta5.VentaId,
            venta6.VentaId,
            venta7.VentaId,
            clienteAna.ClienteId,
            clienteBeto.ClienteId,
            clienteCarla.ClienteId,
            lote1.LoteCafeId,
            lote2.LoteCafeId,
            lote3.LoteCafeId,
            fechas);
    }

    private static Cliente NuevoCliente(
        string nombre,
        string identificacion,
        EstadoCatalogoCafe estado,
        DateTime now) =>
        new()
        {
            TipoIdentificacion = "NIT",
            NumeroIdentificacion = identificacion,
            Nombre = nombre,
            Estado = estado,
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
        DateTime fechaVenta,
        DateTime now,
        (int LoteCafeId, int CantidadPaquetes, bool EsObsequio, decimal PrecioUnitario)[] detalles,
        (decimal Monto, bool Anulado)[] pagos)
    {
        return new Venta
        {
            NumeroVenta = numeroVenta,
            FechaVenta = fechaVenta,
            ClienteId = clienteId,
            Estado = estado,
            EstadoEntrega = estadoEntrega,
            Total = total,
            CreadoEn = now,
            Detalles = detalles.Select(detalle => new VentaDetalle
            {
                PresentacionCafeId = 1,
                TipoCafeId = 1,
                PrecioVentaId = 1,
                LoteCafeId = detalle.LoteCafeId,
                CantidadPaquetes = detalle.CantidadPaquetes,
                PrecioUnitario = detalle.PrecioUnitario,
                Subtotal = detalle.PrecioUnitario * detalle.CantidadPaquetes,
                EsObsequio = detalle.EsObsequio,
                MotivoObsequio = detalle.EsObsequio ? "Degustación" : null,
                CreadoEn = now,
            }).ToList(),
            Pagos = pagos.Select((pago, index) => new PagoVenta
            {
                Monto = pago.Monto,
                FechaPago = DateOnly.FromDateTime(fechaVenta),
                MetodoPago = "Efectivo",
                Referencia = $"Pago {index + 1}",
                CreadoEn = now,
                AnuladoEn = pago.Anulado ? now : null,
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
        int Venta7Id,
        int Cliente1Id,
        int Cliente2Id,
        int Cliente3Id,
        int Lote1Id,
        int Lote2Id,
        int Lote3Id,
        DateTime[] Fechas);

    private sealed class ValidationProblemResponse
    {
        public Dictionary<string, string[]> Errors { get; set; } = new();
    }
}
