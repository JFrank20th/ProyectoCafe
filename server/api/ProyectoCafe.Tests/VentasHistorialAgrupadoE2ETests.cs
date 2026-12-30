using System.Net;
using System.Net.Http.Json;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Flujo E2E por HTTP del historial agrupado por cliente: crea clientes,
/// lote, tarifa y ventas reales; registra y anula pagos; cancela y anula
/// ventas; y verifica el resumen por cliente, filtros, orden y paginación.
/// </summary>
public sealed class VentasHistorialAgrupadoE2ETests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    private static readonly (string Modulo, string Accion)[] Permisos =
    [
        (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
        (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
        (Permissions.Modulos.VentasVentas, Permissions.Actions.Cancelar),
        (Permissions.Modulos.VentasVentas, Permissions.Actions.Anular),
        (Permissions.Modulos.VentasVentas, Permissions.Actions.Eliminar),
        (Permissions.Modulos.VentasClientes, Permissions.Actions.Ver),
        (Permissions.Modulos.VentasClientes, Permissions.Actions.Crear),
        (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
        (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
        (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
        (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Crear),
        (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver),
    ];

    public VentasHistorialAgrupadoE2ETests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task FlujoVentasYPagos_ActualizaResumenPorCliente_FiltrosYOrden()
    {
        const string email = "e2e-historial-agrupado@test.local";
        await Factory.SeedUserWithPermissionsAsync(email, Permisos);
        using var client = await Factory.CreateAuthenticatedClientAsync(email);
        var escenario = await CrearEscenarioAsync(client);

        // Ventas: Alfa registrada + cancelada; Beta registrada + anulada; sin cliente registrada.
        var ventaAlfa = await CrearVentaAsync(client, escenario, escenario.ClienteAlfaId, cantidad: 2);
        var ventaAlfaCancelada = await CrearVentaAsync(client, escenario, escenario.ClienteAlfaId, cantidad: 1);
        var ventaBeta = await CrearVentaAsync(client, escenario, escenario.ClienteBetaId, cantidad: 1);
        var ventaBetaAnulada = await CrearVentaAsync(client, escenario, escenario.ClienteBetaId, cantidad: 1);
        var ventaSinCliente = await CrearVentaAsync(client, escenario, null, cantidad: 1);

        await CancelarVentaAsync(client, ventaAlfaCancelada, "Cliente desistió");
        await AnularVentaAsync(client, ventaBetaAnulada, "Error administrativo");

        await RegistrarPagoAsync(client, ventaAlfa, 15_000m, escenario.Hoy);
        await RegistrarPagoAsync(client, ventaBeta, 20_000m, escenario.Hoy);

        var inicial = await GetResumenAsync(client, string.Empty);
        Assert.Equal(3, inicial.TotalGrupos);
        Assert.Equal(4, inicial.TotalVentas);
        Assert.Equal(3, inicial.TotalVentasRegistradas);
        Assert.Equal(1, inicial.TotalVentasNoComputables);
        Assert.Equal(1, inicial.Pagina);
        Assert.Equal(25, inicial.TamanoPagina);
        Assert.Equal(1, inicial.TotalPaginas);
        Assert.Equal(
            new int?[] { escenario.ClienteAlfaId, escenario.ClienteBetaId, null },
            inicial.Items.Select(x => x.ClienteId).ToArray());

        var listadoPorDefecto = await GetListadoAsync(client, "?tamanoPagina=100");
        Assert.Equal(4, listadoPorDefecto.Total);
        Assert.Contains(listadoPorDefecto.Items, venta => venta.VentaId == ventaAlfaCancelada);
        Assert.DoesNotContain(listadoPorDefecto.Items, venta => venta.VentaId == ventaBetaAnulada);

        var listadoAnuladas = await GetListadoAsync(client, "?estado=3&tamanoPagina=100");
        var ventaAnuladaListada = Assert.Single(listadoAnuladas.Items);
        Assert.Equal(ventaBetaAnulada, ventaAnuladaListada.VentaId);
        Assert.Equal(EstadoVenta.Anulada, ventaAnuladaListada.Estado);

        Assert.Equal(4, inicial.Resumen.Productos);
        Assert.Equal(80_000m, inicial.Resumen.Total);
        Assert.Equal(35_000m, inicial.Resumen.Pagado);
        Assert.Equal(45_000m, inicial.Resumen.Saldo);

        var grupoAlfa = inicial.Items[0];
        Assert.Equal("E2E Alfa", grupoAlfa.ClienteNombre);
        Assert.Equal(1, grupoAlfa.VentasRegistradas);
        Assert.Equal(1, grupoAlfa.VentasNoComputables);
        Assert.Equal(2, grupoAlfa.Unidades);
        Assert.Equal(40_000m, grupoAlfa.Total);
        Assert.Equal(15_000m, grupoAlfa.Pagado);
        Assert.Equal(25_000m, grupoAlfa.Saldo);

        var grupoBeta = inicial.Items[1];
        Assert.Equal("E2E Beta", grupoBeta.ClienteNombre);
        Assert.Equal(1, grupoBeta.VentasRegistradas);
        Assert.Equal(0, grupoBeta.VentasNoComputables);
        Assert.Equal(1, grupoBeta.Unidades);
        Assert.Equal(20_000m, grupoBeta.Total);
        Assert.Equal(20_000m, grupoBeta.Pagado);
        Assert.Equal(0m, grupoBeta.Saldo);

        var grupoSinCliente = inicial.Items[2];
        Assert.Null(grupoSinCliente.ClienteId);
        Assert.Null(grupoSinCliente.ClienteNombre);
        Assert.Equal(1, grupoSinCliente.VentasRegistradas);
        Assert.Equal(0, grupoSinCliente.VentasNoComputables);
        Assert.Equal(1, grupoSinCliente.Unidades);
        Assert.Equal(20_000m, grupoSinCliente.Total);
        Assert.Equal(0m, grupoSinCliente.Pagado);
        Assert.Equal(20_000m, grupoSinCliente.Saldo);

        // Filtro por estado de pago: solo Alfa está en abono parcial.
        var abonos = await GetResumenAsync(client, "?estadoPago=2");
        var soloAlfa = Assert.Single(abonos.Items);
        Assert.Equal(escenario.ClienteAlfaId, soloAlfa.ClienteId);
        Assert.Equal(15_000m, soloAlfa.Pagado);
        Assert.Equal(25_000m, soloAlfa.Saldo);

        // Filtros por estado de venta: los grupos con solo no computables siguen apareciendo.
        var canceladas = await GetResumenAsync(client, "?estado=2");
        var grupoCancelado = Assert.Single(canceladas.Items);
        Assert.Equal(escenario.ClienteAlfaId, grupoCancelado.ClienteId);
        Assert.Equal(0, grupoCancelado.VentasRegistradas);
        Assert.Equal(1, grupoCancelado.VentasNoComputables);
        Assert.Equal(0m, grupoCancelado.Total);
        Assert.Equal(0, canceladas.TotalVentasRegistradas);
        Assert.Equal(1, canceladas.TotalVentas);
        Assert.Equal(1, canceladas.TotalVentasNoComputables);
        Assert.Equal(0, canceladas.Resumen.Productos);

        var anuladas = await GetResumenAsync(client, "?estado=3");
        var grupoAnulado = Assert.Single(anuladas.Items);
        Assert.Equal(escenario.ClienteBetaId, grupoAnulado.ClienteId);
        Assert.Equal(0, grupoAnulado.VentasRegistradas);
        Assert.Equal(1, grupoAnulado.VentasNoComputables);

        // Grupo "Sin cliente" y consulta plana usada al expandir el grupo.
        var resumenSinCliente = await GetResumenAsync(client, "?sinCliente=true");
        var unicoSinCliente = Assert.Single(resumenSinCliente.Items);
        Assert.Null(unicoSinCliente.ClienteId);
        Assert.Equal(1, resumenSinCliente.TotalGrupos);
        Assert.Equal(1, resumenSinCliente.TotalVentas);

        var listadoSinCliente = await GetListadoAsync(client, "?sinCliente=true&tamanoPagina=100");
        var ventaSinClienteListada = Assert.Single(listadoSinCliente.Items);
        Assert.Equal(ventaSinCliente, ventaSinClienteListada.VentaId);

        // Paginación y ordenamiento por total descendente.
        var segundaPagina = await GetResumenAsync(
            client,
            "?ordenarPor=total&direccion=desc&pagina=2&tamanoPagina=1");
        Assert.Equal(3, segundaPagina.TotalGrupos);
        Assert.Equal(3, segundaPagina.TotalPaginas);
        Assert.Equal(escenario.ClienteBetaId, Assert.Single(segundaPagina.Items).ClienteId);
        Assert.Equal(80_000m, segundaPagina.Resumen.Total);

        // Un nuevo pago actualiza el resumen.
        await RegistrarPagoAsync(client, ventaAlfa, 25_000m, escenario.Hoy);
        var conPagoCompleto = await GetResumenAsync(client, string.Empty);
        var alfaActualizado = Assert.Single(
            conPagoCompleto.Items,
            grupo => grupo.ClienteId == escenario.ClienteAlfaId);
        Assert.Equal(40_000m, alfaActualizado.Pagado);
        Assert.Equal(0m, alfaActualizado.Saldo);
        Assert.Equal(60_000m, conPagoCompleto.Resumen.Pagado);
        Assert.Equal(20_000m, conPagoCompleto.Resumen.Saldo);

        // Un pago anulado no altera el pagado del grupo ni del resumen.
        var pagoSinCliente = await RegistrarPagoAsync(client, ventaSinCliente, 5_000m, escenario.Hoy);
        await AnularPagoAsync(client, ventaSinCliente, pagoSinCliente, "Pago duplicado");
        var trasAnularPago = await GetResumenAsync(client, string.Empty);
        var sinClienteActualizado = Assert.Single(
            trasAnularPago.Items,
            grupo => grupo.ClienteId == null);
        Assert.Equal(0m, sinClienteActualizado.Pagado);
        Assert.Equal(20_000m, sinClienteActualizado.Saldo);
        Assert.Equal(60_000m, trasAnularPago.Resumen.Pagado);
    }

    [Fact]
    public async Task ResumenClientes_ExigeAutenticacionYPermisoDeVentas()
    {
        using (var anonimo = Factory.CreateClient())
        {
            var response = await anonimo.GetAsync("/api/v1/ventas/ventas/resumen-clientes");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        await Factory.SeedUserAsync("e2e-historial-sin-permiso@test.local");
        using var sinPermiso = await Factory.CreateAuthenticatedClientAsync(
            "e2e-historial-sin-permiso@test.local");
        var forbidden = await sinPermiso.GetAsync("/api/v1/ventas/ventas/resumen-clientes");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }

    private async Task<Escenario> CrearEscenarioAsync(HttpClient client)
    {
        var catalogs = await Factory.SeedInventarioCafeCatalogsAsync();
        var compra = await Factory.SeedCompraCafeConSaldoAsync();
        var hoy = BusinessTime.GetToday(TimeProvider.System);
        var suffix = Guid.NewGuid().ToString("N")[..8];

        var loteResponse = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = $"E2E-HIST-{suffix}",
            fechaProduccion = hoy.AddDays(-1),
            observacion = "Lote E2E historial agrupado",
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
        Assert.Equal(HttpStatusCode.Created, loteResponse.StatusCode);
        var loteId = (await loteResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["loteCafeId"];

        var movimientoResponse = await client.PostAsJsonAsync(
            $"/api/v1/inventario/lotes/{loteId}/movimientos",
            new
            {
                tipoMovimiento = TipoMovimientoLoteCafe.Ingreso,
                presentacionCafeId = catalogs.Presentacion250Id,
                tipoCafeId = catalogs.TipoGranoId,
                cantidadPaquetes = 20,
                referencia = $"E2E-{suffix}",
                observacion = (string?)null,
            });
        Assert.Equal(HttpStatusCode.Created, movimientoResponse.StatusCode);

        var precioResponse = await client.PostAsJsonAsync("/api/v1/ventas/precios", new
        {
            nombre = $"E2E {suffix}",
            presentacionCafeId = catalogs.Presentacion250Id,
            precio = 20_000m,
            estado = EstadoCatalogoCafe.Activo,
        });
        Assert.Equal(HttpStatusCode.Created, precioResponse.StatusCode);
        var precioId = (await precioResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["precioVentaId"];

        var clienteAlfaId = await CrearClienteAsync(client, "E2E Alfa", $"EA-{suffix}");
        var clienteBetaId = await CrearClienteAsync(client, "E2E Beta", $"EB-{suffix}");

        return new Escenario(
            clienteAlfaId,
            clienteBetaId,
            loteId,
            catalogs.Presentacion250Id,
            catalogs.TipoGranoId,
            precioId,
            hoy);
    }

    private static async Task<int> CrearClienteAsync(HttpClient client, string nombre, string identificacion)
    {
        var response = await client.PostAsJsonAsync("/api/v1/ventas/clientes", new
        {
            tipoIdentificacion = "NIT",
            numeroIdentificacion = identificacion,
            nombre,
            estado = EstadoCatalogoCafe.Activo,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["clienteId"];
    }

    private static async Task<int> CrearVentaAsync(
        HttpClient client,
        Escenario escenario,
        int? clienteId,
        int cantidad)
    {
        var response = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            clienteId,
            fechaVenta = (DateTime?)null,
            observacion = "Venta E2E historial agrupado",
            detalles = new[]
            {
                new
                {
                    loteCafeId = escenario.LoteId,
                    presentacionCafeId = escenario.PresentacionId,
                    tipoCafeId = escenario.TipoCafeId,
                    precioVentaId = escenario.PrecioId,
                    cantidadPaquetes = cantidad,
                },
            },
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];
    }

    private static async Task<int> RegistrarPagoAsync(
        HttpClient client,
        int ventaId,
        decimal monto,
        DateOnly fechaPago)
    {
        var response = await client.PostAsJsonAsync($"/api/v1/ventas/ventas/{ventaId}/pagos", new
        {
            monto,
            fechaPago = fechaPago.ToString("yyyy-MM-dd"),
            metodoPago = "Efectivo",
            referencia = "E2E historial agrupado",
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var pago = await response.Content.ReadFromJsonAsync<PagoVentaDto>();
        Assert.NotNull(pago);
        return pago!.PagoVentaId;
    }

    private static async Task AnularPagoAsync(HttpClient client, int ventaId, int pagoId, string motivo)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos/{pagoId}/anular",
            new { motivo });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private static async Task CancelarVentaAsync(HttpClient client, int ventaId, string motivo)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/cancelar",
            new { motivo });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private static async Task AnularVentaAsync(HttpClient client, int ventaId, string motivo)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/anular",
            new { motivo });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private static async Task<VentaResumenClientesDto> GetResumenAsync(HttpClient client, string query)
    {
        var response = await client.GetAsync($"/api/v1/ventas/ventas/resumen-clientes{query}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var resumen = await response.Content.ReadFromJsonAsync<VentaResumenClientesDto>();
        Assert.NotNull(resumen);
        return resumen!;
    }

    private static async Task<VentaListadoDto> GetListadoAsync(HttpClient client, string query)
    {
        var response = await client.GetAsync($"/api/v1/ventas/ventas{query}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var listado = await response.Content.ReadFromJsonAsync<VentaListadoDto>();
        Assert.NotNull(listado);
        return listado!;
    }

    private sealed record Escenario(
        int ClienteAlfaId,
        int ClienteBetaId,
        int LoteId,
        int PresentacionId,
        int TipoCafeId,
        int PrecioId,
        DateOnly Hoy);
}
