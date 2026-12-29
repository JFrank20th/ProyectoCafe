using System.Net;
using System.Net.Http.Json;
using ApiPermissions = ProyectoCafe.API.Auth.Permissions;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Application.DTOs.Inventario;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Flujos E2E por HTTP para la gestión de costos de un lote con ventas activas:
/// venta sin hoja de costos completa, alta/edición/anulación de gastos, edición
/// de materia prima y edición de datos del lote, verificando que se recalculen
/// los costos vendidos y disponibles sin alterar snapshots ni existencias.
/// </summary>
public sealed class CostosLoteVentaE2ETests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    public CostosLoteVentaE2ETests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }

    private static readonly (string Modulo, string Accion)[] Permissions =
    [
        (ApiPermissions.Modulos.ComprasCaficultores, ApiPermissions.Actions.Ver),
        (ApiPermissions.Modulos.ComprasCaficultores, ApiPermissions.Actions.Crear),
        (ApiPermissions.Modulos.ComprasCompras, ApiPermissions.Actions.Ver),
        (ApiPermissions.Modulos.ComprasCompras, ApiPermissions.Actions.Crear),
        (ApiPermissions.Modulos.ComprasSecado, ApiPermissions.Actions.Crear),
        (ApiPermissions.Modulos.ComprasInventario, ApiPermissions.Actions.Ver),
        (ApiPermissions.Modulos.ComprasInventario, ApiPermissions.Actions.Crear),
        (ApiPermissions.Modulos.ComprasTipos, ApiPermissions.Actions.Ver),
        (ApiPermissions.Modulos.ComprasTipos, ApiPermissions.Actions.Crear),
        (ApiPermissions.Modulos.ComprasVariedades, ApiPermissions.Actions.Ver),
        (ApiPermissions.Modulos.ComprasVariedades, ApiPermissions.Actions.Crear),
        (ApiPermissions.Modulos.InventarioLotes, ApiPermissions.Actions.Ver),
        (ApiPermissions.Modulos.InventarioLotes, ApiPermissions.Actions.Crear),
        (ApiPermissions.Modulos.InventarioLotes, ApiPermissions.Actions.Editar),
        (ApiPermissions.Modulos.InventarioExistencias, ApiPermissions.Actions.Ver),
        (ApiPermissions.Modulos.InventarioMovimientos, ApiPermissions.Actions.Ver),
        (ApiPermissions.Modulos.InventarioPresentaciones, ApiPermissions.Actions.Ver),
        (ApiPermissions.Modulos.InventarioPresentaciones, ApiPermissions.Actions.Crear),
        (ApiPermissions.Modulos.InventarioTiposCafe, ApiPermissions.Actions.Ver),
        (ApiPermissions.Modulos.InventarioTiposCafe, ApiPermissions.Actions.Crear),
        (ApiPermissions.Modulos.InventarioTiposTueste, ApiPermissions.Actions.Ver),
        (ApiPermissions.Modulos.InventarioTiposTueste, ApiPermissions.Actions.Crear),
        (ApiPermissions.Modulos.CostosLotes, ApiPermissions.Actions.Ver),
        (ApiPermissions.Modulos.CostosLotes, ApiPermissions.Actions.Crear),
        (ApiPermissions.Modulos.CostosLotes, ApiPermissions.Actions.Editar),
        (ApiPermissions.Modulos.CostosLotes, ApiPermissions.Actions.Eliminar),
        (ApiPermissions.Modulos.CostosRentabilidad, ApiPermissions.Actions.Ver),
        (ApiPermissions.Modulos.VentasVentas, ApiPermissions.Actions.Ver),
        (ApiPermissions.Modulos.VentasVentas, ApiPermissions.Actions.Crear),
        (ApiPermissions.Modulos.VentasVentas, ApiPermissions.Actions.Cancelar),
        (ApiPermissions.Modulos.VentasVentas, ApiPermissions.Actions.Anular),
        (ApiPermissions.Modulos.VentasPrecios, ApiPermissions.Actions.Ver),
        (ApiPermissions.Modulos.VentasPrecios, ApiPermissions.Actions.Crear),
    ];

    [Fact]
    public async Task FlujoEditarCostosYMateriaPrimaConVentaActiva_RecalculaVendidoYDisponibleYPreservaIntegridad()
    {
        var factory = Factory;
        using var client = await CrearClienteAsync(factory, "e2e-costos-venta-activa@test.local");
        var hoy = BusinessTime.GetToday(TimeProvider.System);
        var escenario = await CrearEscenarioAsync(
            client,
            fechaInicioCosteo: hoy.AddDays(-30),
            cantidad250: 123,
            cantidad454: 71,
            cantidad2500: 2);

        // Costo inicial: solo materia prima real (60 kg A * 5.000 + 20 kg B * 7.200).
        var costeoInicial = await GetJsonAsync<CosteoLoteDto>(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costeo");
        Assert.Equal(444_000m, costeoInicial.CostoTotal);
        Assert.Equal(444_000m, costeoInicial.CostoMateriaPrima);

        // Venta con las tres presentaciones.
        var ventaId = await CrearVentaAsync(
            client,
            escenario.LoteCafeId,
            [
                new { loteCafeId = escenario.LoteCafeId, presentacionCafeId = escenario.Presentacion250Id, tipoCafeId = escenario.TipoCafeId, precioVentaId = escenario.Precio250Id, cantidadPaquetes = 10 },
                new { loteCafeId = escenario.LoteCafeId, presentacionCafeId = escenario.Presentacion454Id, tipoCafeId = escenario.TipoCafeId, precioVentaId = escenario.Precio454Id, cantidadPaquetes = 5 },
                new { loteCafeId = escenario.LoteCafeId, presentacionCafeId = escenario.Presentacion2500Id, tipoCafeId = escenario.TipoCafeId, precioVentaId = escenario.Precio2500Id, cantidadPaquetes = 1 },
            ]);
        var ventaOriginal = await GetJsonAsync<VentaDto>(client, $"/api/v1/ventas/ventas/{ventaId}");
        Assert.Equal(3, ventaOriginal.Detalles.Count);
        Assert.All(ventaOriginal.Detalles, d => Assert.NotNull(d.CostoProduccionTotalAplicado));
        var snapshotsOriginales = ventaOriginal.Detalles
            .OrderBy(d => d.VentaDetalleId)
            .Select(d => (d.VentaDetalleId, d.PresentacionCafeId, d.TipoCafeId, d.CantidadPaquetes, d.CostoProduccionTotalAplicado, d.CostoUnitarioProduccionAplicado))
            .ToArray();
        var stockVendido = new Dictionary<int, int>
        {
            [escenario.Presentacion250Id] = 113,
            [escenario.Presentacion454Id] = 66,
            [escenario.Presentacion2500Id] = 1,
        };

        // 1) Alta de gasto adicional después de la venta.
        var gastoTrilla = await PostJsonAsync<CostoLoteDto>(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costos",
            new { concepto = "Trilla", monto = 100_000m },
            HttpStatusCode.Created);

        var costeoTrilla = await GetJsonAsync<CosteoLoteDto>(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costeo");
        Assert.Equal(544_000m, costeoTrilla.CostoTotal);

        var ventaTrilla = await GetJsonAsync<VentaDto>(client, $"/api/v1/ventas/ventas/{ventaId}");
        AssertSnapshotsSinCambios(ventaTrilla, snapshotsOriginales);
        AssertVentaReflejaCostoVigente(ventaTrilla, costeoTrilla, escenario.LoteCafeId);
        Assert.All(ventaTrilla.Detalles, d => Assert.NotEmpty(d.AjustesCosto));
        Assert.True(ventaTrilla.CostoProduccionAjustes > 0m);

        // 2) Edición del gasto: segundo ajuste acumulativo.
        await PutJsonNoContentAsync(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costos/{gastoTrilla.CostoLoteId}",
            new { concepto = "Trilla corregida", monto = 120_000m });
        var costeoEditado = await GetJsonAsync<CosteoLoteDto>(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costeo");
        Assert.Equal(564_000m, costeoEditado.CostoTotal);
        var ventaEditada = await GetJsonAsync<VentaDto>(client, $"/api/v1/ventas/ventas/{ventaId}");
        AssertSnapshotsSinCambios(ventaEditada, snapshotsOriginales);
        AssertVentaReflejaCostoVigente(ventaEditada, costeoEditado, escenario.LoteCafeId);
        Assert.All(ventaEditada.Detalles, d => Assert.True(d.AjustesCosto.Count >= 2));

        // 3) Anulación lógica del gasto: el costo vuelve al valor inicial.
        await DeleteNoContentAsync(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costos/{gastoTrilla.CostoLoteId}");
        var costeoAnulado = await GetJsonAsync<CosteoLoteDto>(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costeo");
        Assert.Equal(444_000m, costeoAnulado.CostoTotal);
        var ventaAnulada = await GetJsonAsync<VentaDto>(client, $"/api/v1/ventas/ventas/{ventaId}");
        AssertSnapshotsSinCambios(ventaAnulada, snapshotsOriginales);
        AssertVentaReflejaCostoVigente(ventaAnulada, costeoAnulado, escenario.LoteCafeId);
        Assert.Equal(0m, ventaAnulada.CostoProduccionAjustes);

        // Dejar un gasto activo para el siguiente recálculo.
        await PostJsonAsync<CostoLoteDto>(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costos",
            new { concepto = "Tostión", monto = 200_000m },
            HttpStatusCode.Created);

        // 4) Editar materia prima con venta activa: cambiar compras/kilogramos.
        var consumoEditado = await PutJsonAsync<LoteCafeDetalleDto>(
            client,
            $"/api/v1/inventario/lotes/{escenario.LoteCafeId}/consumos",
            new
            {
                consumos = new[]
                {
                    new { compraCafeId = escenario.CompraAId, pesoKg = 30m },
                    new { compraCafeId = escenario.CompraBId, pesoKg = 10m },
                },
                observacion = "E2E: edición de materia prima con venta activa.",
            });
        Assert.Equal(40m, consumoEditado.PesoMateriaPrimaKg);
        Assert.Equal(escenario.PesoProducidoKg, consumoEditado.PesoProducidoKg);
        Assert.True(consumoEditado.PuedeEditarMateriaPrima);
        Assert.True(consumoEditado.PuedeEditarLote);
        Assert.False(consumoEditado.PuedeEliminarse);
        Assert.Empty(consumoEditado.MotivosNoEditarMateriaPrima);
        Assert.Empty(consumoEditado.MotivosNoEditarLote);
        Assert.Contains(
            MotivosNoElegibilidadLoteCafe.VentaActiva,
            consumoEditado.MotivosNoEliminarLote);

        var compraADespues = await GetJsonAsync<CompraCafeDetalleDto>(
            client,
            $"/api/v1/compras/compras/{escenario.CompraAId}");
        Assert.Equal(370m, compraADespues.Inventario!.PesoDisponibleKg);
        Assert.Equal(30m, compraADespues.Inventario.PesoConsumidoKg);
        var compraBDespues = await GetJsonAsync<CompraCafeDetalleDto>(
            client,
            $"/api/v1/compras/compras/{escenario.CompraBId}");
        Assert.Equal(240m, compraBDespues.Inventario!.PesoDisponibleKg);
        Assert.Equal(10m, compraBDespues.Inventario.PesoConsumidoKg);

        var costeoMateriaEditada = await GetJsonAsync<CosteoLoteDto>(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costeo");
        Assert.Equal(222_000m, costeoMateriaEditada.CostoMateriaPrima);
        Assert.Equal(200_000m, costeoMateriaEditada.CostoGastosAdicionales);
        Assert.Equal(422_000m, costeoMateriaEditada.CostoTotal);
        Assert.True(costeoMateriaEditada.Presentaciones.Count == 3);
        Assert.All(
            costeoMateriaEditada.Presentaciones,
            p =>
            {
                Assert.NotNull(p.CostoUnitario);
                Assert.NotNull(p.CostoUnitarioMateriaPrima);
                Assert.True(p.CostoUnitario > 0m);
            });

        var ventaMateria = await GetJsonAsync<VentaDto>(client, $"/api/v1/ventas/ventas/{ventaId}");
        AssertSnapshotsSinCambios(ventaMateria, snapshotsOriginales);
        AssertVentaReflejaCostoVigente(ventaMateria, costeoMateriaEditada, escenario.LoteCafeId);
        var costosLote = await GetJsonAsync<CostosLoteDto>(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costos");
        var materiaActiva = Assert.Single(
            costosLote.Costos,
            c => c.ClaseCostoLote == ClaseCostoLote.MateriaPrima &&
                 c.EstadoCosto == EstadoCosto.Activo);
        var ajustesMateria = ventaMateria.Detalles
            .SelectMany(d => d.AjustesCosto)
            .Where(a => a.CostoLoteId == materiaActiva.CostoLoteId)
            .ToArray();
        Assert.NotEmpty(ajustesMateria);
        Assert.All(ajustesMateria, a => Assert.NotNull(a.UsuarioId));

        var stockDespuesMateria = await GetJsonAsync<CosteoLoteDto>(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costeo");
        foreach (var presentacion in stockDespuesMateria.Presentaciones)
        {
            Assert.Equal(stockVendido[presentacion.PresentacionCafeId], presentacion.Disponibles);
        }

        // 5) Editar código y fecha del lote con venta activa: sin cambios en venta ni inventario.
        var nuevoCodigo = $"E2E-EDIT-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        var nuevaFecha = hoy.AddDays(-1);
        var loteEditado = await PutJsonAsync<LoteCafeDetalleDto>(
            client,
            $"/api/v1/inventario/lotes/{escenario.LoteCafeId}",
            new { codigoLote = nuevoCodigo, fechaProduccion = nuevaFecha });
        Assert.Equal(nuevoCodigo, loteEditado.CodigoLote);
        Assert.Equal(nuevaFecha, loteEditado.FechaProduccion);
        Assert.Equal(nuevaFecha.AddMonths(3), loteEditado.FechaVencimiento);
        Assert.True(loteEditado.PuedeEditarLote);
        Assert.True(loteEditado.PuedeEditarMateriaPrima);

        var ventaDespuesLote = await GetJsonAsync<VentaDto>(client, $"/api/v1/ventas/ventas/{ventaId}");
        AssertSnapshotsSinCambios(ventaDespuesLote, snapshotsOriginales);
        Assert.Equal(costeoMateriaEditada.CostoTotal, (await GetJsonAsync<CosteoLoteDto>(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costeo")).CostoTotal);
        foreach (var presentacion in (await GetJsonAsync<CosteoLoteDto>(
                     client,
                     $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costeo")).Presentaciones)
        {
            Assert.Equal(stockVendido[presentacion.PresentacionCafeId], presentacion.Disponibles);
        }

        var listado = await GetJsonAsync<LoteCafeResumenDto[]>(client, "/api/v1/inventario/lotes");
        var loteListado = Assert.Single(listado, l => l.LoteCafeId == escenario.LoteCafeId);
        Assert.Equal(nuevoCodigo, loteListado.CodigoLote);
        Assert.True(loteListado.PuedeEditarLote);
        Assert.True(loteListado.PuedeEditarMateriaPrima);
        Assert.False(loteListado.PuedeEliminarse);
        Assert.Empty(loteListado.MotivosNoEditarLote);
        Assert.Empty(loteListado.MotivosNoEditarMateriaPrima);
        Assert.Contains(
            MotivosNoElegibilidadLoteCafe.VentaActiva,
            loteListado.MotivosNoEliminarLote);

        // 6) Rentabilidad y resumen coherentes con el costo efectivo y el inventario vigente.
        var rentabilidad = await GetJsonAsync<RentabilidadLoteDto>(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/rentabilidad");
        var linea = Assert.Single(
            rentabilidad.Ventas,
            v => v.PresentacionCafeId == escenario.Presentacion250Id &&
                 v.TipoCafeId == escenario.TipoCafeId);
        Assert.Equal(
            snapshotsOriginales.Single(s => s.PresentacionCafeId == escenario.Presentacion250Id)
                .CostoProduccionTotalAplicado,
            linea.CostoAplicado);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(
                costeoMateriaEditada.Presentaciones
                    .Single(p => p.PresentacionCafeId == escenario.Presentacion250Id)
                    .CostoUnitario!.Value * 10m),
            ventaMateria.Detalles
                .Single(d => d.PresentacionCafeId == escenario.Presentacion250Id)
                .CostoProduccionTotalActualizado);
        Assert.Equal(3, rentabilidad.LineasVenta);
        Assert.Equal(3, rentabilidad.LineasConCosto);
        Assert.Equal(100m, rentabilidad.CoberturaPorcentaje);
        Assert.Equal(ventaMateria.Detalles.Sum(d => d.CostoProduccionTotalActualizado!.Value), rentabilidad.CostoVendido);
        Assert.Equal(235_000m, rentabilidad.Ingresos);
        Assert.Equal(422_000m, rentabilidad.CostoProduccionLote);
        Assert.True(rentabilidad.CostoInventarioDisponible > 0m);
        Assert.NotNull(rentabilidad.MargenBruto);
        Assert.NotNull(rentabilidad.MargenNeto);
        Assert.DoesNotContain(rentabilidad.Advertencias, a => a.Contains("costo trazable"));

        var resumen = await GetJsonAsync<RentabilidadResumenDto>(
            client,
            "/api/v1/costos/rentabilidad/resumen");
        Assert.Equal(235_000m, resumen.Kpis.Ingresos);
        Assert.Equal(rentabilidad.CostoVendido, resumen.Kpis.CostoVendido);
        Assert.Equal(100m, resumen.CoberturaPorcentaje);
    }

    [Fact]
    public async Task FlujoVentaSinHojaDeCostosCompleta_SePermiteYSeAjustaAlCompletarCostos()
    {
        var factory = Factory;
        using var client = await CrearClienteAsync(factory, "e2e-costos-sin-hoja@test.local");
        var hoy = BusinessTime.GetToday(TimeProvider.System);

        // Fecha de inicio futura: el lote se crea sin costos automáticos.
        var escenario = await CrearEscenarioAsync(
            client,
            fechaInicioCosteo: hoy.AddDays(1),
            cantidad250: 20,
            cantidad454: 10,
            cantidad2500: 1);

        var costosIniciales = await GetJsonAsync<CostosLoteDto>(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costos");
        Assert.Empty(costosIniciales.Costos);
        var costeoInicial = await GetJsonAsync<CosteoLoteDto>(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costeo");
        Assert.Equal(EstadoCosteoLote.SinCosteo, costeoInicial.EstadoCosteo);
        Assert.Equal(0m, costeoInicial.CostoTotal);

        // Se permite vender sin hoja de costos completa.
        var ventaId = await CrearVentaAsync(
            client,
            escenario.LoteCafeId,
            [
                new { loteCafeId = escenario.LoteCafeId, presentacionCafeId = escenario.Presentacion250Id, tipoCafeId = escenario.TipoCafeId, precioVentaId = escenario.Precio250Id, cantidadPaquetes = 2 },
            ]);
        var ventaSinCosto = await GetJsonAsync<VentaDto>(client, $"/api/v1/ventas/ventas/{ventaId}");
        var detalleSinCosto = Assert.Single(ventaSinCosto.Detalles);
        Assert.Null(detalleSinCosto.CostoProduccionTotalAplicado);
        Assert.Null(detalleSinCosto.CostoUnitarioProduccionAplicado);
        Assert.Equal(TipoCosteoAplicado.SinCosto, detalleSinCosto.TipoCosteoAplicado);
        Assert.Null(ventaSinCosto.CostoProduccionAplicado);
        Assert.Empty(detalleSinCosto.AjustesCosto);

        // Se habilita el costeo y se registra un gasto: la venta SinCosto recibe su primer ajuste.
        await PutJsonNoContentAsync(
            client,
            "/api/v1/costos/parametros",
            new
            {
                margenObjetivoPorcentaje = 30m,
                diasAlertaCostoPendiente = 7,
                fechaInicioCosteo = hoy.AddDays(-1),
            });
        await PostJsonAsync<CostoLoteDto>(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costos",
            new { concepto = "Gasto previo a materia prima", monto = 50_000m },
            HttpStatusCode.Created);

        var costeoConGasto = await GetJsonAsync<CosteoLoteDto>(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costeo");
        Assert.Equal(50_000m, costeoConGasto.CostoTotal);
        var ventaConGasto = await GetJsonAsync<VentaDto>(client, $"/api/v1/ventas/ventas/{ventaId}");
        var detalleConGasto = Assert.Single(ventaConGasto.Detalles);
        Assert.Null(detalleConGasto.CostoProduccionTotalAplicado);
        Assert.NotNull(detalleConGasto.CostoProduccionTotalActualizado);
        Assert.Single(detalleConGasto.AjustesCosto);
        Assert.Equal(TipoCosteoAplicado.SinCosto, detalleConGasto.TipoCosteoAplicado);
        AssertVentaReflejaCostoVigente(ventaConGasto, costeoConGasto, escenario.LoteCafeId);

        // Editar materia prima completa el costo de materia prima y agrega el segundo ajuste.
        var consumoEditado = await PutJsonAsync<LoteCafeDetalleDto>(
            client,
            $"/api/v1/inventario/lotes/{escenario.LoteCafeId}/consumos",
            new
            {
                consumos = new[]
                {
                    new { compraCafeId = escenario.CompraAId, pesoKg = 60m },
                    new { compraCafeId = escenario.CompraBId, pesoKg = 20m },
                },
                observacion = "E2E: completar materia prima después de vender sin costos.",
            });
        Assert.Equal(80m, consumoEditado.PesoMateriaPrimaKg);

        var costeoFinal = await GetJsonAsync<CosteoLoteDto>(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costeo");
        Assert.Equal(494_000m, costeoFinal.CostoTotal);
        var ventaFinal = await GetJsonAsync<VentaDto>(client, $"/api/v1/ventas/ventas/{ventaId}");
        var detalleFinal = Assert.Single(ventaFinal.Detalles);
        Assert.Null(detalleFinal.CostoProduccionTotalAplicado);
        Assert.Null(detalleFinal.CostoUnitarioProduccionAplicado);
        Assert.Equal(TipoCosteoAplicado.SinCosto, detalleFinal.TipoCosteoAplicado);
        Assert.True(detalleFinal.AjustesCosto.Count >= 2);
        AssertVentaReflejaCostoVigente(ventaFinal, costeoFinal, escenario.LoteCafeId);

        var rentabilidad = await GetJsonAsync<RentabilidadLoteDto>(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/rentabilidad");
        var linea = Assert.Single(rentabilidad.Ventas);
        Assert.Null(linea.CostoAplicado);
        Assert.Equal(detalleFinal.CostoProduccionTotalActualizado, linea.CostoAplicadoActualizado);
        Assert.True(linea.TieneCosto);
        Assert.Equal(1, rentabilidad.LineasVenta);
        Assert.Equal(1, rentabilidad.LineasConCosto);
        Assert.Equal(100m, rentabilidad.CoberturaPorcentaje);
        Assert.Equal(detalleFinal.CostoProduccionTotalActualizado, rentabilidad.CostoVendido);
        Assert.NotNull(rentabilidad.MargenBruto);
        Assert.NotNull(rentabilidad.MargenNeto);

        var resumen = await GetJsonAsync<RentabilidadResumenDto>(
            client,
            "/api/v1/costos/rentabilidad/resumen");
        Assert.Equal(1, resumen.LineasVenta);
        Assert.Equal(1, resumen.LineasConCosto);
        Assert.Equal(100m, resumen.CoberturaPorcentaje);
        Assert.Equal(detalleFinal.CostoProduccionTotalActualizado, resumen.Kpis.CostoVendido);
    }

    [Fact]
    public async Task FlujoEditarLoteAgotadoConVentaActiva_PermiteYPreservaVentaInventarioYCostos()
    {
        var factory = Factory;
        using var client = await CrearClienteAsync(factory, "e2e-lote-agotado@test.local");
        var hoy = BusinessTime.GetToday(TimeProvider.System);
        var escenario = await CrearEscenarioAsync(
            client,
            fechaInicioCosteo: hoy.AddDays(-30),
            cantidad250: 1,
            cantidad454: 1,
            cantidad2500: 1);

        var ventaId = await CrearVentaAsync(
            client,
            escenario.LoteCafeId,
            [
                new { loteCafeId = escenario.LoteCafeId, presentacionCafeId = escenario.Presentacion250Id, tipoCafeId = escenario.TipoCafeId, precioVentaId = escenario.Precio250Id, cantidadPaquetes = 1 },
                new { loteCafeId = escenario.LoteCafeId, presentacionCafeId = escenario.Presentacion454Id, tipoCafeId = escenario.TipoCafeId, precioVentaId = escenario.Precio454Id, cantidadPaquetes = 1 },
                new { loteCafeId = escenario.LoteCafeId, presentacionCafeId = escenario.Presentacion2500Id, tipoCafeId = escenario.TipoCafeId, precioVentaId = escenario.Precio2500Id, cantidadPaquetes = 1 },
            ]);

        var ventaAntes = await GetJsonAsync<VentaDto>(client, $"/api/v1/ventas/ventas/{ventaId}");
        var snapshotsAntes = ventaAntes.Detalles
            .OrderBy(d => d.VentaDetalleId)
            .Select(d => (d.VentaDetalleId, d.PresentacionCafeId, d.TipoCafeId, d.CantidadPaquetes, d.CostoProduccionTotalAplicado, d.CostoUnitarioProduccionAplicado))
            .ToArray();
        var costeoAntes = await GetJsonAsync<CosteoLoteDto>(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costeo");
        Assert.All(costeoAntes.Presentaciones, p => Assert.Equal(0, p.Disponibles));

        var loteAntes = await GetJsonAsync<LoteCafeDetalleDto>(
            client,
            $"/api/v1/inventario/lotes/{escenario.LoteCafeId}");
        Assert.Equal(EstadoLoteCafe.Agotado, loteAntes.Estado);
        Assert.True(loteAntes.PuedeEditarLote);
        Assert.False(loteAntes.PuedeEliminarse);
        Assert.Contains(
            MotivosNoElegibilidadLoteCafe.VentaActiva,
            loteAntes.MotivosNoEliminarLote);

        var nuevoCodigo = $"E2E-AGOTADO-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        var nuevaFecha = hoy.AddDays(-1);
        var loteEditado = await PutJsonAsync<LoteCafeDetalleDto>(
            client,
            $"/api/v1/inventario/lotes/{escenario.LoteCafeId}",
            new { codigoLote = nuevoCodigo, fechaProduccion = nuevaFecha });
        Assert.Equal(nuevoCodigo, loteEditado.CodigoLote);
        Assert.Equal(nuevaFecha, loteEditado.FechaProduccion);
        Assert.Equal(nuevaFecha.AddMonths(3), loteEditado.FechaVencimiento);
        Assert.Equal(EstadoLoteCafe.Agotado, loteEditado.Estado);
        Assert.True(loteEditado.PuedeEditarLote);
        Assert.True(loteEditado.PuedeEditarMateriaPrima);
        Assert.False(loteEditado.PuedeEliminarse);
        Assert.Empty(loteEditado.MotivosNoEditarLote);
        Assert.Empty(loteEditado.MotivosNoEditarMateriaPrima);

        var ventaDespues = await GetJsonAsync<VentaDto>(client, $"/api/v1/ventas/ventas/{ventaId}");
        AssertSnapshotsSinCambios(ventaDespues, snapshotsAntes);

        var costeoDespues = await GetJsonAsync<CosteoLoteDto>(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costeo");
        Assert.Equal(costeoAntes.CostoTotal, costeoDespues.CostoTotal);
        Assert.All(costeoDespues.Presentaciones, p => Assert.Equal(0, p.Disponibles));

        var listado = await GetJsonAsync<LoteCafeResumenDto[]>(client, "/api/v1/inventario/lotes");
        var loteListado = Assert.Single(listado, l => l.LoteCafeId == escenario.LoteCafeId);
        Assert.Equal(nuevoCodigo, loteListado.CodigoLote);
        Assert.Equal(EstadoLoteCafe.Agotado, loteListado.Estado);
        Assert.True(loteListado.PuedeEditarLote);
        Assert.Empty(loteListado.MotivosNoEditarLote);

        var rentabilidad = await GetJsonAsync<RentabilidadLoteDto>(
            client,
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/rentabilidad");
        Assert.Equal(3, rentabilidad.LineasVenta);
        Assert.Equal(3, rentabilidad.LineasConCosto);
        Assert.Equal(costeoAntes.CostoTotal, rentabilidad.CostoProduccionLote);
    }

    private static void AssertSnapshotsSinCambios(
        VentaDto venta,
        (int VentaDetalleId, int PresentacionCafeId, int TipoCafeId, int CantidadPaquetes, decimal? CostoProduccionTotalAplicado, decimal? CostoUnitarioProduccionAplicado)[] snapshots)
    {
        var actuales = venta.Detalles.OrderBy(d => d.VentaDetalleId).ToArray();
        Assert.Equal(snapshots.Length, actuales.Length);
        for (var i = 0; i < snapshots.Length; i++)
        {
            Assert.Equal(snapshots[i].VentaDetalleId, actuales[i].VentaDetalleId);
            Assert.Equal(snapshots[i].PresentacionCafeId, actuales[i].PresentacionCafeId);
            Assert.Equal(snapshots[i].TipoCafeId, actuales[i].TipoCafeId);
            Assert.Equal(snapshots[i].CantidadPaquetes, actuales[i].CantidadPaquetes);
            Assert.Equal(snapshots[i].CostoProduccionTotalAplicado, actuales[i].CostoProduccionTotalAplicado);
            Assert.Equal(snapshots[i].CostoUnitarioProduccionAplicado, actuales[i].CostoUnitarioProduccionAplicado);
        }
    }

    private static void AssertVentaReflejaCostoVigente(
        VentaDto venta,
        CosteoLoteDto costeo,
        int loteCafeId)
    {
        foreach (var detalle in venta.Detalles)
        {
            Assert.Equal(loteCafeId, detalle.LoteCafeId);
            var presentacion = Assert.Single(
                costeo.Presentaciones,
                p => p.PresentacionCafeId == detalle.PresentacionCafeId &&
                     p.TipoCafeId == detalle.TipoCafeId);
            var costoEsperado = CosteoReglas.RedondearMoneda(
                presentacion.CostoUnitario!.Value * detalle.CantidadPaquetes);
            Assert.Equal(costoEsperado, detalle.CostoProduccionTotalActualizado);
            Assert.Equal(
                CosteoReglas.RedondearMoneda(detalle.Subtotal - costoEsperado),
                detalle.UtilidadLinea);
        }

        Assert.Equal(
            venta.Detalles.Sum(d => d.CostoProduccionTotalActualizado!.Value),
            venta.CostoProduccionAplicado);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(venta.Total - venta.CostoProduccionAplicado!.Value),
            venta.UtilidadBruta);
    }

    private async Task<HttpClient> CrearClienteAsync(ProyectoCafeApiFactory factory, string email)
    {
        await factory.SeedUserWithPermissionsAsync(email, Permissions);
        return await factory.CreateAuthenticatedClientAsync(email);
    }

    private static async Task<Escenario> CrearEscenarioAsync(
        HttpClient client,
        DateOnly fechaInicioCosteo,
        int cantidad250,
        int cantidad454,
        int cantidad2500)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var hoy = BusinessTime.GetToday(TimeProvider.System);

        var caficultorId = await CreateAsync(
            client,
            "/api/v1/compras/caficultores",
            new
            {
                tipoIdentificacion = "CC",
                numeroIdentificacion = $"E2E-{suffix}",
                nombre = $"Caficultor E2E {suffix}",
                estado = (int)EstadoCatalogoCafe.Activo,
            },
            "caficultorId");
        var variedadId = await CreateAsync(
            client,
            "/api/v1/compras/variedades",
            new
            {
                codigo = $"VAR-{suffix}",
                nombre = $"Variedad E2E {suffix}",
                estado = (int)EstadoCatalogoCafe.Activo,
            },
            "variedadCafeId");
        var tipoCompraId = await CreateAsync(
            client,
            "/api/v1/compras/tipos-compra",
            new
            {
                codigo = $"PRO-{suffix}",
                nombre = $"Proceso E2E {suffix}",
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
            new { codigo = $"GRA-{suffix}", nombre = $"Grano E2E {suffix}" },
            "tipoCafeId");
        var tipoTuesteId = await CreateAsync(
            client,
            "/api/v1/inventario/tipos-tueste",
            new { codigo = $"TUE-{suffix}", nombre = $"Tueste E2E {suffix}" },
            "tipoTuesteCafeId");

        var compraAId = await CrearCompraConSecadoAsync(
            client,
            caficultorId,
            tipoCompraId,
            variedadId,
            hoy,
            500m,
            500_000m,
            400m);
        var compraBId = await CrearCompraConSecadoAsync(
            client,
            caficultorId,
            tipoCompraId,
            variedadId,
            hoy,
            300m,
            750_000m,
            250m);

        await PutJsonNoContentAsync(
            client,
            "/api/v1/costos/parametros",
            new
            {
                margenObjetivoPorcentaje = 30m,
                diasAlertaCostoPendiente = 7,
                fechaInicioCosteo,
            });

        var lote = await PostJsonAsync(
            client,
            "/api/v1/inventario/lotes",
            new
            {
                codigoLote = $"E2E-{suffix}",
                fechaProduccion = hoy,
                fechaEnvasado = hoy,
                observacion = "Lote E2E de costos con venta activa",
                tipoTuesteCafeId = tipoTuesteId,
                consumos = new[]
                {
                    new { compraCafeId = compraAId, pesoKg = 60m },
                    new { compraCafeId = compraBId, pesoKg = 20m },
                },
                ingresos = new[]
                {
                    new { presentacionCafeId = presentacion250Id, tipoCafeId, cantidadPaquetes = cantidad250 },
                    new { presentacionCafeId = presentacion454Id, tipoCafeId, cantidadPaquetes = cantidad454 },
                    new { presentacionCafeId = presentacion2500Id, tipoCafeId, cantidadPaquetes = cantidad2500 },
                },
            },
            HttpStatusCode.Created);
        var loteCafeId = lote.GetProperty("loteCafeId").GetInt32();
        var loteDetalle = await GetJsonAsync<LoteCafeDetalleDto>(
            client,
            $"/api/v1/inventario/lotes/{loteCafeId}");

        var precio250Id = await CreateAsync(
            client,
            "/api/v1/ventas/precios",
            new { nombre = $"Precio 250 E2E {suffix}", presentacionCafeId = presentacion250Id, precio = 9_000m },
            "precioVentaId");
        var precio454Id = await CreateAsync(
            client,
            "/api/v1/ventas/precios",
            new { nombre = $"Precio 454 E2E {suffix}", presentacionCafeId = presentacion454Id, precio = 16_000m },
            "precioVentaId");
        var precio2500Id = await CreateAsync(
            client,
            "/api/v1/ventas/precios",
            new { nombre = $"Precio 2500 E2E {suffix}", presentacionCafeId = presentacion2500Id, precio = 65_000m },
            "precioVentaId");

        return new Escenario(
            loteCafeId,
            loteDetalle.PesoProducidoKg ?? 0m,
            compraAId,
            compraBId,
            presentacion250Id,
            presentacion454Id,
            presentacion2500Id,
            tipoCafeId,
            precio250Id,
            precio454Id,
            precio2500Id);
    }

    private static async Task<int> CrearCompraConSecadoAsync(
        HttpClient client,
        int caficultorId,
        int tipoCompraId,
        int variedadId,
        DateOnly fecha,
        decimal pesoInicialKg,
        decimal precioCarga,
        decimal pesoFinalKg)
    {
        var compra = await PostJsonAsync(
            client,
            "/api/v1/compras/compras",
            new
            {
                caficultorId,
                fechaCompra = fecha,
                tipoCompraCafeId = tipoCompraId,
                variedadCafeId = variedadId,
                pesoInicialKg,
                precioCarga,
                observacion = "Compra E2E",
            },
            HttpStatusCode.Created);
        var compraId = compra.GetProperty("compraCafeId").GetInt32();
        await PostJsonAsync(
            client,
            $"/api/v1/compras/compras/{compraId}/secado",
            new
            {
                fechaRecoleccion = fecha.AddDays(-5),
                pesoFinalKg,
                completo = true,
                observacion = "Secado E2E",
            },
            HttpStatusCode.Created);
        return compraId;
    }

    private static async Task<int> CrearVentaAsync(
        HttpClient client,
        int loteCafeId,
        object[] detalles)
    {
        var venta = await PostJsonAsync(
            client,
            "/api/v1/ventas/ventas",
            new
            {
                clienteId = (int?)null,
                vendedorId = (int?)null,
                fechaVenta = BusinessTime.GetToday(TimeProvider.System),
                estadoEntrega = 1,
                observacion = "Venta E2E",
                detalles,
            },
            HttpStatusCode.Created);
        return venta.GetProperty("ventaId").GetInt32();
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

    private static async Task<int> CreateAsync(
        HttpClient client,
        string path,
        object body,
        string idProperty)
    {
        var created = await PostJsonAsync(client, path, body, HttpStatusCode.Created);
        return created.GetProperty(idProperty).GetInt32();
    }

    private static async Task<T> PostJsonAsync<T>(
        HttpClient client,
        string path,
        object body,
        HttpStatusCode expected)
    {
        var response = await client.PostAsJsonAsync(path, body);
        var payload = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == expected,
            $"POST {path} devolvió {(int)response.StatusCode}: {payload}");
        var dto = await response.Content.ReadFromJsonAsync<T>();
        Assert.NotNull(dto);
        return dto!;
    }

    private static async Task<System.Text.Json.JsonElement> PostJsonAsync(
        HttpClient client,
        string path,
        object body,
        HttpStatusCode expected)
    {
        var response = await client.PostAsJsonAsync(path, body);
        var payload = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == expected,
            $"POST {path} devolvió {(int)response.StatusCode}: {payload}");
        using var document = System.Text.Json.JsonDocument.Parse(payload);
        return document.RootElement.Clone();
    }

    private static async Task<T> PutJsonAsync<T>(HttpClient client, string path, object body)
    {
        var response = await client.PutAsJsonAsync(path, body);
        var payload = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == HttpStatusCode.OK,
            $"PUT {path} devolvió {(int)response.StatusCode}: {payload}");
        var dto = await response.Content.ReadFromJsonAsync<T>();
        Assert.NotNull(dto);
        return dto!;
    }

    private static async Task PutJsonNoContentAsync(HttpClient client, string path, object body)
    {
        var response = await client.PutAsJsonAsync(path, body);
        var payload = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == HttpStatusCode.NoContent,
            $"PUT {path} devolvió {(int)response.StatusCode}: {payload}");
    }

    private static async Task DeleteNoContentAsync(HttpClient client, string path)
    {
        var response = await client.DeleteAsync(path);
        var payload = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == HttpStatusCode.NoContent,
            $"DELETE {path} devolvió {(int)response.StatusCode}: {payload}");
    }

    private sealed record Escenario(
        int LoteCafeId,
        decimal PesoProducidoKg,
        int CompraAId,
        int CompraBId,
        int Presentacion250Id,
        int Presentacion454Id,
        int Presentacion2500Id,
        int TipoCafeId,
        int Precio250Id,
        int Precio454Id,
        int Precio2500Id);
}
