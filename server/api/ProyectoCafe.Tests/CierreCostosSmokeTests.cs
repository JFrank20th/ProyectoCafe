using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Application.DTOs.Inventario;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Smoke de cierre de la iniciativa de costos y rentabilidad. Recorre por HTTP el
/// flujo completo: compras y secado, lote con tres presentaciones, materia prima
/// y estimados, reales, venta con comisión, cancelación con reversa, dashboard,
/// alertas y simulador. No usa datos ficticios: todo se captura por la API.
/// </summary>
public sealed class CierreCostosSmokeTests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    public CierreCostosSmokeTests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }
    private static readonly (string Modulo, string Accion)[] SmokePermissions =
    [
        (Permissions.Modulos.ComprasCaficultores, Permissions.Actions.Ver),
        (Permissions.Modulos.ComprasCaficultores, Permissions.Actions.Crear),
        (Permissions.Modulos.ComprasCompras, Permissions.Actions.Ver),
        (Permissions.Modulos.ComprasCompras, Permissions.Actions.Crear),
        (Permissions.Modulos.ComprasSecado, Permissions.Actions.Crear),
        (Permissions.Modulos.ComprasTipos, Permissions.Actions.Ver),
        (Permissions.Modulos.ComprasTipos, Permissions.Actions.Crear),
        (Permissions.Modulos.ComprasVariedades, Permissions.Actions.Ver),
        (Permissions.Modulos.ComprasVariedades, Permissions.Actions.Crear),
        (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
        (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Crear),
        (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Crear),
        (Permissions.Modulos.InventarioTiposTueste, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioTiposTueste, Permissions.Actions.Crear),
        (Permissions.Modulos.CostosLotes, Permissions.Actions.Ver),
        (Permissions.Modulos.CostosLotes, Permissions.Actions.Crear),
        (Permissions.Modulos.CostosLotes, Permissions.Actions.Editar),
        (Permissions.Modulos.CostosRentabilidad, Permissions.Actions.Ver),
        (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
        (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
        (Permissions.Modulos.VentasVentas, Permissions.Actions.Cancelar),
        (Permissions.Modulos.VentasVentas, Permissions.Actions.Anular),
        (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
        (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
        (Permissions.Modulos.VentasVendedores, Permissions.Actions.Ver),
        (Permissions.Modulos.VentasVendedores, Permissions.Actions.Crear),
        (Permissions.Modulos.VentasComisiones, Permissions.Actions.Ver),
        (Permissions.Modulos.VentasComisiones, Permissions.Actions.Editar),
        (Permissions.Modulos.VentasComisiones, Permissions.Actions.Anular),
    ];

    [Fact]
    public async Task FlujoCompleto_CompraSecadoLoteCostosVentaCancelacionReportes()
    {
        var factory = Factory;
        const string email = "cierre-costos-smoke@test.local";
        await factory.SeedUserWithPermissionsAsync(email, SmokePermissions);
        using var client = await factory.CreateAuthenticatedClientAsync(email);

        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var hoy = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow);
        var fechaVentaHoy = ProyectoCafe.Application.Common.BusinessTime
            .ToUtcStartOfBusinessDay(hoy);

        // 1. Catálogos operativos por API.
        var caficultorId = await CreateAsync(
            client,
            "/api/v1/compras/caficultores",
            new
            {
                tipoIdentificacion = "CC",
                numeroIdentificacion = $"SMOKE-{suffix}",
                nombre = $"Caficultor smoke {suffix}",
                estado = (int)EstadoCatalogoCafe.Activo,
            },
            "caficultorId");

        var variedadId = await CreateAsync(
            client,
            "/api/v1/compras/variedades",
            new
            {
                codigo = $"VAR-{suffix}",
                nombre = $"Variedad smoke {suffix}",
                estado = (int)EstadoCatalogoCafe.Activo,
            },
            "variedadCafeId");

        var tipoCompraId = await CreateAsync(
            client,
            "/api/v1/compras/tipos-compra",
            new
            {
                codigo = $"PRO-{suffix}",
                nombre = $"Proceso smoke {suffix}",
                requiereSecado = true,
                porcentajePrecioCarga = 100m,
                estado = (int)EstadoCatalogoCafe.Activo,
            },
            "tipoCompraCafeId");

        var presentacion250Id = await CreateAsync(
            client,
            "/api/v1/inventario/presentaciones",
            new { codigo = $"250-{suffix}", nombre = $"250 g {suffix}", pesoUnitarioGramos = 250 },
            "presentacionCafeId");
        var presentacion454Id = await CreateAsync(
            client,
            "/api/v1/inventario/presentaciones",
            new { codigo = $"454-{suffix}", nombre = $"454 g {suffix}", pesoUnitarioGramos = 454 },
            "presentacionCafeId");
        var presentacion2500Id = await CreateAsync(
            client,
            "/api/v1/inventario/presentaciones",
            new { codigo = $"2500-{suffix}", nombre = $"2.500 g {suffix}", pesoUnitarioGramos = 2500 },
            "presentacionCafeId");
        var tipoCafeId = await CreateAsync(
            client,
            "/api/v1/inventario/tipos-cafe",
            new { codigo = $"GRA-{suffix}", nombre = $"Grano smoke {suffix}" },
            "tipoCafeId");
        var tipoTuesteId = await CreateAsync(
            client,
            "/api/v1/inventario/tipos-tueste",
            new { codigo = $"TUE-{suffix}", nombre = $"Tueste smoke {suffix}" },
            "tipoTuesteCafeId");

        // 2. Compra A y B con secado completo.
        var compraA = await PostJsonAsync(
            client,
            "/api/v1/compras/compras",
            new
            {
                caficultorId,
                fechaCompra = hoy.ToDateOnly(),
                tipoCompraCafeId = tipoCompraId,
                variedadCafeId = variedadId,
                pesoInicialKg = 500m,
                precioCarga = 500_000m,
                observacion = "Compra A smoke",
            },
            HttpStatusCode.Created);
        var compraAId = compraA.GetProperty("compraCafeId").GetInt32();
        Assert.Equal(2_000_000m, compraA.GetProperty("totalPagar").GetDecimal());

        await PostJsonAsync(
            client,
            $"/api/v1/compras/compras/{compraAId}/secado",
            new
            {
                fechaRecoleccion = hoy.AddDays(-5).ToDateOnly(),
                pesoFinalKg = 400m,
                completo = true,
                observacion = "Secado A smoke",
            },
            HttpStatusCode.Created);

        var compraB = await PostJsonAsync(
            client,
            "/api/v1/compras/compras",
            new
            {
                caficultorId,
                fechaCompra = hoy.ToDateOnly(),
                tipoCompraCafeId = tipoCompraId,
                variedadCafeId = variedadId,
                pesoInicialKg = 300m,
                precioCarga = 750_000m,
                observacion = "Compra B smoke",
            },
            HttpStatusCode.Created);
        var compraBId = compraB.GetProperty("compraCafeId").GetInt32();
        Assert.Equal(1_800_000m, compraB.GetProperty("totalPagar").GetDecimal());

        await PostJsonAsync(
            client,
            $"/api/v1/compras/compras/{compraBId}/secado",
            new
            {
                fechaRecoleccion = hoy.AddDays(-5).ToDateOnly(),
                pesoFinalKg = 250m,
                completo = true,
                observacion = "Secado B smoke",
            },
            HttpStatusCode.Created);

        // 3. Parámetros de costeo.
        await PutNoContentAsync(
            client,
            "/api/v1/costos/parametros",
            new
            {
                margenObjetivoPorcentaje = 30m,
                diasAlertaCostoPendiente = 7,
                fechaInicioCosteo = hoy.AddDays(-30).ToDateOnly(),
            });

        // 4. Lote de 60 kg A + 20 kg B con tres presentaciones.
        var lote = await PostJsonAsync(
            client,
            "/api/v1/inventario/lotes",
            new
            {
                codigoLote = $"SMOKE-{suffix}",
                fechaProduccion = hoy.ToDateOnly(),
                fechaEnvasado = hoy.ToDateOnly(),
                observacion = "Lote smoke de cierre",
                tipoTuesteCafeId = tipoTuesteId,
                consumos = new[]
                {
                    new { compraCafeId = compraAId, pesoKg = 60m },
                    new { compraCafeId = compraBId, pesoKg = 20m },
                },
                ingresos = new[]
                {
                    new { presentacionCafeId = presentacion250Id, tipoCafeId, cantidadPaquetes = 123 },
                    new { presentacionCafeId = presentacion454Id, tipoCafeId, cantidadPaquetes = 71 },
                    new { presentacionCafeId = presentacion2500Id, tipoCafeId, cantidadPaquetes = 2 },
                },
            },
            HttpStatusCode.Created);
        var loteCafeId = lote.GetProperty("loteCafeId").GetInt32();

        // 5. Materia prima real consolidada y gastos adicionales simplificados.
        var costosIniciales = await GetCostosLoteAsync(client, loteCafeId);
        var materia = Assert.Single(costosIniciales.Costos);
        Assert.Equal(ClaseCostoLote.MateriaPrima, materia.ClaseCostoLote);
        Assert.Equal(OrigenCosto.MateriaPrimaAutomatica, materia.OrigenCosto);
        Assert.Equal("MATERIA_PRIMA", materia.ConceptoCodigoAplicado);
        Assert.Equal(444_000m, materia.Monto);
        Assert.Equal(80m, materia.BaseCantidad);

        var sugeridos = await client.GetFromJsonAsync<string[]>(
            "/api/v1/costos/conceptos-sugeridos");
        Assert.NotNull(sugeridos);
        Assert.Contains("Maquila", sugeridos!);

        var costeoInicial = await GetCosteoAsync(client, loteCafeId);
        Assert.Equal(EstadoCosteoLote.Real, costeoInicial.EstadoCosteo);
        Assert.Equal(444_000m, costeoInicial.CostoMateriaPrima);
        Assert.Equal(0m, costeoInicial.CostoGastosAdicionales);
        Assert.Equal(444_000m, costeoInicial.CostoTotal);
        Assert.Equal(444_000m, costeoInicial.CostoTotalEstimado);
        Assert.Equal(0m, costeoInicial.DiferenciaTotal);
        Assert.Equal(196, costeoInicial.UnidadesProducidas);
        Assert.Equal(80m, costeoInicial.KgMateriaPrima);
        Assert.Equal(67.984m, costeoInicial.KgProducidos);
        Assert.Equal(84.98m, costeoInicial.RendimientoPorcentaje);

        // 6. Gastos adicionales reales: solo concepto y monto total del lote.
        await RegistrarGastoAsync(client, loteCafeId, "Trilla", 16_000m);
        await RegistrarGastoAsync(client, loteCafeId, "Tostión", 101_976m);
        await RegistrarGastoAsync(client, loteCafeId, "Transporte", 50_000m);
        await RegistrarGastoAsync(client, loteCafeId, "Selección", 40_000m);
        await RegistrarGastoAsync(client, loteCafeId, "Bolsas", 142_700m);
        await RegistrarGastoAsync(client, loteCafeId, "Etiquetas", 31_730m);

        var costosConGastos = await GetCostosLoteAsync(client, loteCafeId);
        Assert.Equal(7, costosConGastos.Costos.Count);
        var tostionGasto = Assert.Single(
            costosConGastos.Costos,
            c => c.Concepto == "Tostión");
        Assert.Equal(ClaseCostoLote.GastoAdicional, tostionGasto.ClaseCostoLote);
        Assert.Equal(OrigenCosto.Manual, tostionGasto.OrigenCosto);
        Assert.Equal(TipoCosteo.Real, tostionGasto.TipoCosteo);
        Assert.Null(tostionGasto.ConceptoCostoId);
        Assert.Null(tostionGasto.PresentacionCafeId);
        Assert.Null(tostionGasto.TipoCafeId);
        Assert.Equal(string.Empty, tostionGasto.ConceptoCodigoAplicado);
        Assert.Equal(EtapaCosto.Produccion, tostionGasto.EtapaAplicada);
        Assert.Equal(CategoriaCosto.Otro, tostionGasto.CategoriaAplicada);
        Assert.Null(tostionGasto.BaseCantidad);
        Assert.Null(tostionGasto.TarifaAplicada);
        Assert.Equal(0m, tostionGasto.PorcentajeDesperdicioAplicado);
        Assert.Equal(101_976m, tostionGasto.Monto);

        var costeo = await GetCosteoAsync(client, loteCafeId);
        Assert.Equal(EstadoCosteoLote.Real, costeo.EstadoCosteo);
        Assert.Equal(444_000m, costeo.CostoMateriaPrima);
        Assert.Equal(382_406m, costeo.CostoGastosAdicionales);
        Assert.Equal(826_406m, costeo.CostoTotal);
        Assert.Equal(826_406m, costeo.CostoTotalEstimado);
        Assert.Equal(0m, costeo.DiferenciaTotal);
        Assert.Equal(3, costeo.Presentaciones.Count);
        var p250 = costeo.Presentaciones.Single(p => p.PresentacionCafeId == presentacion250Id);
        var p454 = costeo.Presentaciones.Single(p => p.PresentacionCafeId == presentacion454Id);
        var p2500 = costeo.Presentaciones.Single(p => p.PresentacionCafeId == presentacion2500Id);
        Assert.Equal(3_038.97m, Math.Round(p250.CostoUnitario!.Value, 2));
        Assert.Equal(5_518.77m, Math.Round(p454.CostoUnitario!.Value, 2));
        Assert.Equal(30_389.72m, Math.Round(p2500.CostoUnitario!.Value, 2));
        Assert.Equal(826_406m, costeo.Presentaciones.Sum(p => p.CostoTotal));
        var tostion = Assert.Single(
            costeo.Conceptos,
            c => c.ConceptoCodigo == "Tostión" &&
                 c.Etapa == EtapaCosto.Produccion);
        Assert.Equal(101_976m, tostion.Real);
        Assert.Equal(0m, tostion.Estimado);
        Assert.Equal(101_976m, tostion.Diferencia);
        Assert.Null(tostion.VariacionPorcentaje);
        // 7. Vendedor con regla del 5 %, precios y venta de las tres presentaciones.
        var regla = await PostJsonAsync(
            client,
            "/api/v1/ventas/reglas-comision",
            new
            {
                nombre = $"Regla 5 % smoke {suffix}",
                modalidad = (int)ModalidadComision.PorcentajeVenta,
                valor = 5m,
                vigenteDesde = hoy.AddDays(-30).ToDateOnly(),
                estado = (int)EstadoCatalogoCafe.Activo,
            },
            HttpStatusCode.Created);
        var reglaComisionId = regla.GetProperty("reglaComisionId").GetInt32();

        var vendedorId = await CreateAsync(
            client,
            "/api/v1/ventas/vendedores",
            new
            {
                nombre = $"Vendedor smoke {suffix}",
                documento = $"V-{suffix}",
                reglaComisionId,
                estado = (int)EstadoCatalogoCafe.Activo,
            },
            "vendedorId");

        var precio250Id = await CreateAsync(
            client,
            "/api/v1/ventas/precios",
            new { nombre = $"Precio 250 {suffix}", presentacionCafeId = presentacion250Id, precio = 9_000m },
            "precioVentaId");
        var precio454Id = await CreateAsync(
            client,
            "/api/v1/ventas/precios",
            new { nombre = $"Precio 454 {suffix}", presentacionCafeId = presentacion454Id, precio = 16_000m },
            "precioVentaId");
        var precio2500Id = await CreateAsync(
            client,
            "/api/v1/ventas/precios",
            new { nombre = $"Precio 2500 {suffix}", presentacionCafeId = presentacion2500Id, precio = 65_000m },
            "precioVentaId");

        var venta = await PostJsonAsync(
            client,
            "/api/v1/ventas/ventas",
            new
            {
                clienteId = (int?)null,
                vendedorId,
                fechaVenta = fechaVentaHoy,
                observacion = "Venta smoke principal",
                detalles = new[]
                {
                    new
                    {
                        loteCafeId,
                        presentacionCafeId = presentacion250Id,
                        tipoCafeId,
                        precioVentaId = precio250Id,
                        cantidadPaquetes = 80,
                    },
                    new
                    {
                        loteCafeId,
                        presentacionCafeId = presentacion454Id,
                        tipoCafeId,
                        precioVentaId = precio454Id,
                        cantidadPaquetes = 40,
                    },
                    new
                    {
                        loteCafeId,
                        presentacionCafeId = presentacion2500Id,
                        tipoCafeId,
                        precioVentaId = precio2500Id,
                        cantidadPaquetes = 1,
                    },
                },
            },
            HttpStatusCode.Created);
        var ventaId = venta.GetProperty("ventaId").GetInt32();
        var ventaDetalle = await GetVentaAsync(client, ventaId);

        Assert.Equal(1_425_000m, ventaDetalle.Total);
        Assert.Equal(vendedorId, ventaDetalle.VendedorId);
        Assert.NotNull(ventaDetalle.Comision);
        Assert.Equal(71_250m, ventaDetalle.Comision!.Monto);
        Assert.Equal(1_425_000m, ventaDetalle.Comision.BaseCalculo);
        Assert.Equal(EstadoComision.Pendiente, ventaDetalle.Comision.EstadoComision);
        Assert.Equal(3, ventaDetalle.Detalles.Length);
        Assert.All(ventaDetalle.Detalles, d =>
        {
            Assert.Equal(loteCafeId, d.LoteCafeId);
            Assert.NotNull(d.CostoProduccionTotalAplicado);
        });
        Assert.Equal(494_258.48m, ventaDetalle.Detalles.Sum(d => d.CostoProduccionTotalAplicado));
        Assert.Equal(930_741.52m, ventaDetalle.UtilidadBruta);
        Assert.Equal(65.3152m, ventaDetalle.MargenBruto);

        // 8. Segunda venta y cancelación: reversa de stock y comisión anulada.
        var ventaCancelable = await PostJsonAsync(
            client,
            "/api/v1/ventas/ventas",
            new
            {
                clienteId = (int?)null,
                vendedorId,
                fechaVenta = fechaVentaHoy,
                observacion = "Venta smoke a cancelar",
                detalles = new[]
                {
                    new
                    {
                        loteCafeId,
                        presentacionCafeId = presentacion250Id,
                        tipoCafeId,
                        precioVentaId = precio250Id,
                        cantidadPaquetes = 2,
                    },
                },
            },
            HttpStatusCode.Created);
        var ventaCancelableId = ventaCancelable.GetProperty("ventaId").GetInt32();

        var stockAntesCancelar = (await GetCosteoAsync(client, loteCafeId))
            .Presentaciones.Single(p => p.PresentacionCafeId == presentacion250Id)
            .Disponibles;
        Assert.Equal(41, stockAntesCancelar);

        await PostNoContentAsync(
            client,
            $"/api/v1/ventas/ventas/{ventaCancelableId}/cancelar",
            new { motivo = "Cancelación del smoke de cierre" });

        var ventaCancelada = await GetVentaAsync(client, ventaCancelableId);
        Assert.Equal(EstadoVenta.Cancelada, ventaCancelada.Estado);
        Assert.NotNull(ventaCancelada.Comision);
        Assert.Equal(EstadoComision.Anulada, ventaCancelada.Comision!.EstadoComision);
        Assert.Equal("Cancelación del smoke de cierre", ventaCancelada.Comision.MotivoAnulacion);

        var stockDespuesCancelar = (await GetCosteoAsync(client, loteCafeId))
            .Presentaciones.Single(p => p.PresentacionCafeId == presentacion250Id)
            .Disponibles;
        Assert.Equal(43, stockDespuesCancelar);

        // 9. Rentabilidad, resumen, dashboard operativo y simulador.
        var rentabilidad = await GetFromJsonAsync<RentabilidadLoteDto>(
            client,
            $"/api/v1/costos/lotes/{loteCafeId}/rentabilidad");
        Assert.NotNull(rentabilidad);
        Assert.Equal(1_425_000m, rentabilidad!.Ingresos);
        Assert.Equal(494_258.48m, rentabilidad.CostoVendido);
        Assert.Equal(71_250m, rentabilidad.ComisionAsignada);
        Assert.Equal(930_741.52m, rentabilidad.UtilidadBruta);
        Assert.Equal(859_491.52m, rentabilidad.UtilidadNeta);
        Assert.Equal(60.3152m, rentabilidad.MargenNeto);
        Assert.Equal(826_406m, rentabilidad.CostoProduccionLote);
        Assert.Equal(100m, rentabilidad.CoberturaPorcentaje);
        Assert.Equal(3, rentabilidad.LineasVenta);
        Assert.Equal(3, rentabilidad.Ventas.Count);
        Assert.DoesNotContain(rentabilidad.Ventas, v => v.VentaId == ventaCancelableId);
        Assert.False(rentabilidad.EsLoteHistorico);

        var resumen = await GetFromJsonAsync<RentabilidadResumenDto>(
            client,
            "/api/v1/costos/rentabilidad/resumen");
        Assert.NotNull(resumen);
        Assert.Equal(100m, resumen!.CoberturaPorcentaje);
        Assert.Equal(1_425_000m, resumen.Kpis.Ingresos);
        Assert.Equal(71_250m, resumen.Kpis.Comision);
        Assert.Equal(859_491.52m, resumen.Kpis.UtilidadNeta);

        var dashboard = await client.GetAsync("/api/v1/dashboard/ventas?periodo=30d");
        Assert.Equal(HttpStatusCode.OK, dashboard.StatusCode);

        var simulacion = await PostJsonAsync(
            client,
            "/api/v1/costos/rentabilidad/simulacion",
            new
            {
                ajustePrecioPorcentaje = 10m,
                ajusteCostoPorcentaje = 5m,
                ajusteVolumenPorcentaje = 0m,
                loteCafeId,
                incluirInventarioDisponible = false,
            },
            HttpStatusCode.OK);
        var simulacionActual = simulacion.GetProperty("actual");
        var simulacionSimulada = simulacion.GetProperty("simulado");
        Assert.Equal(1_425_000m, simulacionActual.GetProperty("ingresos").GetDecimal());
        Assert.Equal(1_567_500m, simulacionSimulada.GetProperty("ingresos").GetDecimal());
        Assert.True(
            simulacionSimulada.GetProperty("utilidadNeta").GetDecimal() >
            simulacionActual.GetProperty("utilidadNeta").GetDecimal());

        // La simulación no escribe: el costo del lote sigue igual.
        var costeoFinal = await GetCosteoAsync(client, loteCafeId);
        Assert.Equal(826_406m, costeoFinal.CostoTotal);
        Assert.Equal(43, costeoFinal.Presentaciones
            .Single(p => p.PresentacionCafeId == presentacion250Id)
            .Disponibles);
    }

    private static async Task RegistrarGastoAsync(
        HttpClient client,
        int loteCafeId,
        string concepto,
        decimal monto)
    {
        await PostJsonAsync(
            client,
            $"/api/v1/costos/lotes/{loteCafeId}/costos",
            new
            {
                concepto,
                monto,
            },
            HttpStatusCode.Created);
    }
    private static async Task<CostosLoteDto> GetCostosLoteAsync(
        HttpClient client,
        int loteCafeId)
    {
        var dto = await client.GetFromJsonAsync<CostosLoteDto>(
            $"/api/v1/costos/lotes/{loteCafeId}/costos");
        Assert.NotNull(dto);
        return dto!;
    }

    private static async Task<CosteoLoteDto> GetCosteoAsync(
        HttpClient client,
        int loteCafeId)
    {
        var dto = await client.GetFromJsonAsync<CosteoLoteDto>(
            $"/api/v1/costos/lotes/{loteCafeId}/costeo");
        Assert.NotNull(dto);
        return dto!;
    }

    private static async Task<VentaSmokeDto> GetVentaAsync(HttpClient client, int ventaId)
    {
        var dto = await client.GetFromJsonAsync<VentaSmokeDto>(
            $"/api/v1/ventas/ventas/{ventaId}");
        Assert.NotNull(dto);
        return dto!;
    }

    private static async Task<T> GetFromJsonAsync<T>(HttpClient client, string path)
    {
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<T>();
        Assert.NotNull(dto);
        return dto!;
    }

    private static async Task<int> CreateAsync(
        HttpClient client,
        string path,
        object body,
        string idProperty)
    {
        var created = await PostJsonAsync(client, path, body, HttpStatusCode.Created);
        return created.GetProperty(idProperty).GetInt32();
    }

    private static async Task<JsonElement> PostJsonAsync(
        HttpClient client,
        string path,
        object body,
        HttpStatusCode expected)
    {
        var response = await client.PostAsJsonAsync(path, body);
        var payload = await response.Content.ReadAsStringAsync();
        Assert.True(
            expected == response.StatusCode,
            $"POST {path} devolvió {(int)response.StatusCode}: {payload}");
        using var document = JsonDocument.Parse(payload);
        return document.RootElement.Clone();
    }

    private static async Task PutNoContentAsync(
        HttpClient client,
        string path,
        object body)
    {
        var response = await client.PutAsJsonAsync(path, body);
        var payload = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == HttpStatusCode.NoContent,
            $"PUT {path} devolvió {(int)response.StatusCode}: {payload}");
    }

    private static async Task PostNoContentAsync(
        HttpClient client,
        string path,
        object body)
    {
        var response = await client.PostAsJsonAsync(path, body);
        var payload = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == HttpStatusCode.NoContent,
            $"POST {path} devolvió {(int)response.StatusCode}: {payload}");
    }

    private sealed record VentaSmokeDto(
        int VentaId,
        decimal Total,
        EstadoVenta Estado,
        int? VendedorId,
        decimal? CostoProduccionAplicado,
        decimal? UtilidadBruta,
        decimal? MargenBruto,
        ComisionSmokeDto? Comision,
        DetalleSmokeDto[] Detalles);

    private sealed record ComisionSmokeDto(
        decimal Monto,
        decimal BaseCalculo,
        EstadoComision EstadoComision,
        string? MotivoAnulacion);

    private sealed record DetalleSmokeDto(
        int? LoteCafeId,
        decimal? CostoProduccionTotalAplicado);
}
