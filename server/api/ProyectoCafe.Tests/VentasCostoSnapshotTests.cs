using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Infrastructure.Repositories;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Verifica que la venta congele el lote y el costo aplicado en cada línea, cree
/// una comisión única y la anule al cancelar o anular la venta.
/// </summary>
public sealed class VentasCostoSnapshotTests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    public VentasCostoSnapshotTests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }
    private static readonly (string Modulo, string Accion)[] RequiredPermissions =
    [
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
        (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver),
        (Permissions.Modulos.CostosLotes, Permissions.Actions.Ver),
        (Permissions.Modulos.CostosLotes, Permissions.Actions.Crear),
        (Permissions.Modulos.CostosLotes, Permissions.Actions.Editar),
        (Permissions.Modulos.CostosLotes, Permissions.Actions.Eliminar),
    ];

    [Fact]
    public async Task VentaConLoteCosteado_GuardaSnapshotYComision()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "venta-snapshot-costeado@test.local");
        var escenario = await SeedEscenarioAsync(factory, costear: true, conVendedor: true);
        var precioId = await SeedPrecioAsync(
            factory,
            escenario.Presentacion250Id,
            precioUnitario: 20_000m);

        var costoEsperado = await ObtenerCostoAsync(
            factory,
            escenario.LoteCafeId,
            escenario.Presentacion250Id,
            escenario.TipoCafeId);

        var response = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            clienteId = (int?)null,
            vendedorId = escenario.VendedorId,
            fechaVenta = (DateTime?)null,
            observacion = "Venta con costo congelado",
            detalles = new[]
            {
                new
                {
                    loteCafeId = escenario.LoteCafeId,
                    presentacionCafeId = escenario.Presentacion250Id,
                    tipoCafeId = escenario.TipoCafeId,
                    precioVentaId = precioId,
                    cantidadPaquetes = 2,
                },
            },
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var ventaId = (await response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];
        var venta = await GetVentaAsync(client, ventaId);

        Assert.Equal(escenario.VendedorId, venta.VendedorId);
        Assert.NotNull(venta.VendedorNombre);
        Assert.NotNull(venta.Comision);
        Assert.Equal(ModalidadComision.PorcentajeVenta, (ModalidadComision)venta.Comision!.ModalidadAplicada);
        Assert.Equal(40_000m, venta.Total);
        Assert.Equal(2_000m, venta.Comision.Monto);
        Assert.Equal(40_000m, venta.Comision.BaseCalculo);
        Assert.Equal(EstadoComision.Pendiente, (EstadoComision)venta.Comision.EstadoComision);

        var detalle = Assert.Single(venta.Detalles);
        Assert.Equal(escenario.LoteCafeId, detalle.LoteCafeId);
        Assert.Equal(escenario.CodigoLote, detalle.CodigoLote);
        Assert.NotNull(costoEsperado);
        Assert.Equal(
            costoEsperado!.CostoUnitarioProduccion,
            detalle.CostoUnitarioProduccionAplicado);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(
                costoEsperado.CostoUnitarioProduccion!.Value * 2),
            detalle.CostoProduccionTotalAplicado);
        Assert.Equal(
            costoEsperado.CostoUnitarioMateriaPrima,
            detalle.CostoUnitarioMateriaPrimaAplicado);
        Assert.Equal(
            TipoCosteoAplicado.Real,
            (TipoCosteoAplicado)detalle.TipoCosteoAplicado!.Value);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(
                detalle.Subtotal - detalle.CostoProduccionTotalAplicado!.Value),
            detalle.UtilidadLinea);
        Assert.NotNull(detalle.MargenLinea);

        Assert.Equal(venta.Total - detalle.CostoProduccionTotalAplicado, venta.UtilidadBruta);
        Assert.NotNull(venta.MargenBruto);
    }

    [Fact]
    public async Task VentaLoteSinCosteo_MarcaSinCostoYDejaSnapshotsNulos()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "venta-snapshot-sin-costo@test.local");
        var escenario = await SeedEscenarioAsync(factory, costear: false, conVendedor: true);
        var precioId = await SeedPrecioAsync(
            factory,
            escenario.Presentacion250Id,
            precioUnitario: 20_000m);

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
                    presentacionCafeId = escenario.Presentacion250Id,
                    tipoCafeId = escenario.TipoCafeId,
                    precioVentaId = precioId,
                    cantidadPaquetes = 1,
                },
            },
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var ventaId = (await response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];
        var venta = await GetVentaAsync(client, ventaId);

        var detalle = Assert.Single(venta.Detalles);
        Assert.Equal(escenario.LoteCafeId, detalle.LoteCafeId);
        Assert.Null(detalle.CostoUnitarioMateriaPrimaAplicado);
        Assert.Null(detalle.CostoUnitarioProduccionAplicado);
        Assert.Null(detalle.CostoMateriaPrimaTotalAplicado);
        Assert.Null(detalle.CostoProduccionTotalAplicado);
        Assert.Equal(
            TipoCosteoAplicado.SinCosto,
            (TipoCosteoAplicado)detalle.TipoCosteoAplicado!.Value);
        Assert.Null(detalle.UtilidadLinea);
        Assert.Null(detalle.MargenLinea);
        Assert.Null(venta.CostoProduccionAplicado);
        Assert.Null(venta.UtilidadBruta);
        Assert.Null(venta.MargenBruto);

        var rentabilidad = await ObtenerRentabilidadAsync(factory, escenario.LoteCafeId);
        var lineaRentabilidad = Assert.Single(rentabilidad.Ventas);
        Assert.Null(lineaRentabilidad.CostoAplicado);
        Assert.Equal(0m, lineaRentabilidad.CostoAjustes);
        Assert.Null(lineaRentabilidad.CostoAplicadoActualizado);
        Assert.False(lineaRentabilidad.TieneCosto);
        Assert.Null(lineaRentabilidad.Utilidad);
        Assert.Null(lineaRentabilidad.Margen);
        Assert.Equal(0m, rentabilidad.CostoVendido);
        Assert.Equal(1, rentabilidad.LineasVenta);
        Assert.Equal(0, rentabilidad.LineasConCosto);
        Assert.Equal(0m, rentabilidad.CoberturaPorcentaje);
        Assert.Null(rentabilidad.MargenBruto);
        Assert.Null(rentabilidad.MargenNeto);
        Assert.Contains(rentabilidad.Advertencias, a => a.Contains("costo trazable"));

        var resumen = await ObtenerResumenRentabilidadAsync(factory);
        Assert.Equal(0m, resumen.Kpis.CostoVendido);
        Assert.Equal(1, resumen.LineasVenta);
        Assert.Equal(0, resumen.LineasConCosto);
        Assert.Equal(0m, resumen.CoberturaPorcentaje);
        Assert.Contains(resumen.Advertencias, a => a.Contains("costo trazable"));
    }

    [Fact]
    public async Task VentaVariasPresentaciones_GuardaCostoPorLineaYComisionPorUtilidad()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "venta-snapshot-varias@test.local");
        var escenario = await SeedEscenarioAsync(
            factory,
            costear: true,
            conVendedor: true,
            modalidad: ModalidadComision.PorcentajeUtilidad,
            valorComision: 10m);
        var precio250Id = await SeedPrecioAsync(
            factory,
            escenario.Presentacion250Id,
            precioUnitario: 20_000m);
        var precio454Id = await SeedPrecioAsync(
            factory,
            escenario.Presentacion454Id,
            precioUnitario: 30_000m);

        var costo250 = await ObtenerCostoAsync(
            factory,
            escenario.LoteCafeId,
            escenario.Presentacion250Id,
            escenario.TipoCafeId);
        var costo454 = await ObtenerCostoAsync(
            factory,
            escenario.LoteCafeId,
            escenario.Presentacion454Id,
            escenario.TipoCafeId);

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
                    presentacionCafeId = escenario.Presentacion250Id,
                    tipoCafeId = escenario.TipoCafeId,
                    precioVentaId = precio250Id,
                    cantidadPaquetes = 2,
                },
                new
                {
                    loteCafeId = escenario.LoteCafeId,
                    presentacionCafeId = escenario.Presentacion454Id,
                    tipoCafeId = escenario.TipoCafeId,
                    precioVentaId = precio454Id,
                    cantidadPaquetes = 1,
                },
            },
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var ventaId = (await response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];
        var venta = await GetVentaAsync(client, ventaId);

        Assert.Equal(2, venta.Detalles.Length);
        Assert.All(venta.Detalles, d =>
        {
            Assert.Equal(escenario.LoteCafeId, d.LoteCafeId);
            Assert.NotNull(d.CostoUnitarioProduccionAplicado);
            Assert.NotNull(d.CostoProduccionTotalAplicado);
            Assert.Equal(TipoCosteoAplicado.Real, (TipoCosteoAplicado)d.TipoCosteoAplicado!.Value);
        });

        var linea250 = Assert.Single(
            venta.Detalles,
            d => d.PresentacionCafeId == escenario.Presentacion250Id);
        var linea454 = Assert.Single(
            venta.Detalles,
            d => d.PresentacionCafeId == escenario.Presentacion454Id);
        Assert.Equal(
            costo250!.CostoUnitarioProduccion,
            linea250.CostoUnitarioProduccionAplicado);
        Assert.Equal(
            costo454!.CostoUnitarioProduccion,
            linea454.CostoUnitarioProduccionAplicado);
        Assert.NotEqual(
            linea250.CostoUnitarioProduccionAplicado,
            linea454.CostoUnitarioProduccionAplicado);

        var costoTotal = CosteoReglas.RedondearMoneda(
            linea250.CostoProduccionTotalAplicado!.Value +
            linea454.CostoProduccionTotalAplicado!.Value);
        Assert.NotNull(venta.Comision);
        Assert.Equal(
            ModalidadComision.PorcentajeUtilidad,
            (ModalidadComision)venta.Comision!.ModalidadAplicada);
        Assert.Equal(venta.Total - costoTotal, venta.Comision.BaseCalculo);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(
                (venta.Total - costoTotal) * 10m / 100m),
            venta.Comision.Monto);
    }

    [Fact]
    public async Task PorcentajeUtilidadSinCosto_RechazaLaVenta()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "venta-snapshot-utilidad-sin-costo@test.local");
        var escenario = await SeedEscenarioAsync(
            factory,
            costear: false,
            conVendedor: true,
            modalidad: ModalidadComision.PorcentajeUtilidad,
            valorComision: 10m);
        var precioId = await SeedPrecioAsync(
            factory,
            escenario.Presentacion250Id,
            precioUnitario: 20_000m);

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
                    presentacionCafeId = escenario.Presentacion250Id,
                    tipoCafeId = escenario.TipoCafeId,
                    precioVentaId = precioId,
                    cantidadPaquetes = 1,
                },
            },
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        Assert.Equal(0, await db.Ventas.CountAsync());
        Assert.Equal(0, await db.ComisionesVenta.CountAsync());
    }

    [Fact]
    public async Task CancelarVenta_AnulaComisionYConservaMonto()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "venta-snapshot-cancelar@test.local");
        var escenario = await SeedEscenarioAsync(factory, costear: true, conVendedor: true);
        var ventaId = await CrearVentaAsync(factory, client, escenario, cantidad: 1);

        var antes = await GetVentaAsync(client, ventaId);
        Assert.NotNull(antes.Comision);
        var monto = antes.Comision!.Monto;

        var cancel = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/cancelar",
            new { motivo = "Cancelación con comisión" });
        Assert.Equal(HttpStatusCode.NoContent, cancel.StatusCode);

        var despues = await GetVentaAsync(client, ventaId);
        Assert.Equal(2, despues.Estado);
        Assert.NotNull(despues.Comision);
        Assert.Equal(EstadoComision.Anulada, (EstadoComision)despues.Comision!.EstadoComision);
        Assert.Equal(monto, despues.Comision.Monto);
        Assert.Equal("Cancelación con comisión", despues.Comision.MotivoAnulacion);
    }

    [Fact]
    public async Task AnularVenta_AnulaComisionYConservaMonto()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "venta-snapshot-anular@test.local");
        var escenario = await SeedEscenarioAsync(factory, costear: true, conVendedor: true);
        var ventaId = await CrearVentaAsync(factory, client, escenario, cantidad: 1);

        var antes = await GetVentaAsync(client, ventaId);
        Assert.NotNull(antes.Comision);
        var monto = antes.Comision!.Monto;

        var anular = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/anular",
            new { motivo = "Anulación con comisión" });
        Assert.Equal(HttpStatusCode.NoContent, anular.StatusCode);

        var despues = await GetVentaAsync(client, ventaId);
        Assert.Equal(3, despues.Estado);
        Assert.NotNull(despues.Comision);
        Assert.Equal(EstadoComision.Anulada, (EstadoComision)despues.Comision!.EstadoComision);
        Assert.Equal(monto, despues.Comision.Monto);
        Assert.Equal("Anulación con comisión", despues.Comision.MotivoAnulacion);
    }

    [Fact]
    public async Task VentaConGastosYAdjustes_CongelaCostoTotalY_MateriaPrimaConsolidada()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "venta-snapshot-gastos-ajustes@test.local");
        var escenario = await SeedEscenarioAsync(factory, costear: true, conVendedor: false);

        var costoBase = await ObtenerCostoAsync(
            factory,
            escenario.LoteCafeId,
            escenario.Presentacion250Id,
            escenario.TipoCafeId);
        Assert.NotNull(costoBase);
        Assert.NotNull(costoBase!.CostoUnitarioMateriaPrima);
        Assert.NotNull(costoBase.CostoUnitarioProduccion);

        var gastoId = await RegistrarGastoAsync(
            factory,
            escenario.LoteCafeId,
            "Gastos adicionales",
            25_000m);
        await SeedAjusteHistoricoAsync(
            factory,
            escenario.LoteCafeId,
            gastoId,
            -5_000m,
            "Corrección del gasto adicional");

        var costeo = await ObtenerCosteoAsync(factory, escenario.LoteCafeId);
        Assert.Equal(10_000m, costeo.CostoMateriaPrima);
        Assert.Equal(25_000m, costeo.CostoGastosAdicionales);
        Assert.Equal(30_000m, costeo.CostoTotal);
        Assert.Equal(
            -5_000m,
            costeo.CostoTotal - costeo.CostoMateriaPrima - costeo.CostoGastosAdicionales);

        var costoConExtras = await ObtenerCostoAsync(
            factory,
            escenario.LoteCafeId,
            escenario.Presentacion250Id,
            escenario.TipoCafeId);
        Assert.NotNull(costoConExtras);
        Assert.Equal(
            costoBase.CostoUnitarioMateriaPrima,
            costoConExtras!.CostoUnitarioMateriaPrima);
        Assert.True(
            costoConExtras.CostoUnitarioProduccion >
            costoConExtras.CostoUnitarioMateriaPrima);

        var precioId = await SeedPrecioAsync(
            factory,
            escenario.Presentacion250Id,
            precioUnitario: 20_000m);

        var response = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            clienteId = (int?)null,
            vendedorId = (int?)null,
            fechaVenta = (DateTime?)null,
            observacion = "Venta con gastos y ajustes",
            detalles = new[]
            {
                new
                {
                    loteCafeId = escenario.LoteCafeId,
                    presentacionCafeId = escenario.Presentacion250Id,
                    tipoCafeId = escenario.TipoCafeId,
                    precioVentaId = precioId,
                    cantidadPaquetes = 2,
                },
            },
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var ventaId = (await response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];
        var venta = await GetVentaAsync(client, ventaId);
        var detalle = Assert.Single(venta.Detalles);

        Assert.Equal(TipoCosteoAplicado.Real, (TipoCosteoAplicado)detalle.TipoCosteoAplicado!.Value);
        Assert.Equal(
            costoConExtras.CostoUnitarioProduccion,
            detalle.CostoUnitarioProduccionAplicado);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(
                costoConExtras.CostoUnitarioProduccion!.Value * 2),
            detalle.CostoProduccionTotalAplicado);
        Assert.Equal(
            costoBase.CostoUnitarioMateriaPrima,
            detalle.CostoUnitarioMateriaPrimaAplicado);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(
                costoBase.CostoUnitarioMateriaPrima!.Value * 2),
            detalle.CostoMateriaPrimaTotalAplicado);
        Assert.True(
            detalle.CostoProduccionTotalAplicado >
            detalle.CostoMateriaPrimaTotalAplicado);
    }

    [Fact]
    public async Task CambioPosteriorDeCosto_RedistribuyeCostoVigente_NoAlteraSnapshotDeVenta()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "venta-snapshot-cambio-posterior@test.local");
        var escenario = await SeedEscenarioAsync(factory, costear: true, conVendedor: false);
        var ventaId = await CrearVentaAsync(factory, client, escenario, cantidad: 1);

        var ventaAntes = await GetVentaAsync(client, ventaId);
        var detalleAntes = Assert.Single(ventaAntes.Detalles);
        var costo250Antes = await ObtenerCostoAsync(
            factory,
            escenario.LoteCafeId,
            escenario.Presentacion250Id,
            escenario.TipoCafeId);
        var costo454Antes = await ObtenerCostoAsync(
            factory,
            escenario.LoteCafeId,
            escenario.Presentacion454Id,
            escenario.TipoCafeId);
        Assert.NotNull(costo250Antes);
        Assert.NotNull(costo454Antes);
        Assert.NotNull(costo250Antes!.CostoUnitarioProduccion);

        var costeoAntes = await ObtenerCosteoAsync(factory, escenario.LoteCafeId);
        var rentabilidadAntes = await ObtenerRentabilidadAsync(factory, escenario.LoteCafeId);
        var lineaRentabilidadAntes = Assert.Single(rentabilidadAntes.Ventas);

        var gastoId = await RegistrarGastoAsync(
            factory,
            escenario.LoteCafeId,
            "Gasto posterior a la venta",
            40_000m);

        var ledger = await client.GetFromJsonAsync<CostosLoteDto>(
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costos");
        Assert.NotNull(ledger);
        Assert.True(ledger!.LoteTieneVentas);
        var gasto = Assert.Single(ledger.Costos, x => x.CostoLoteId == gastoId);
        Assert.Equal("Gasto posterior a la venta", gasto.Concepto);
        Assert.Null(gasto.CostoRelacionadoId);
        Assert.Equal(ClaseCostoLote.GastoAdicional, gasto.ClaseCostoLote);
        Assert.Equal(TipoCosteo.Real, gasto.TipoCosteo);

        var costo250Despues = await ObtenerCostoAsync(
            factory,
            escenario.LoteCafeId,
            escenario.Presentacion250Id,
            escenario.TipoCafeId);
        var costo454Despues = await ObtenerCostoAsync(
            factory,
            escenario.LoteCafeId,
            escenario.Presentacion454Id,
            escenario.TipoCafeId);
        Assert.NotNull(costo250Despues);
        Assert.NotNull(costo454Despues);
        Assert.True(
            costo250Despues!.CostoUnitarioProduccion >
            costo250Antes.CostoUnitarioProduccion);
        Assert.True(
            costo454Despues!.CostoUnitarioProduccion >
            costo454Antes!.CostoUnitarioProduccion);

        var costeoDespues = await ObtenerCosteoAsync(factory, escenario.LoteCafeId);
        Assert.Equal(costeoAntes.UnidadesProducidas, costeoDespues.UnidadesProducidas);
        Assert.Equal(costeoAntes.CostoTotal + 40_000m, costeoDespues.CostoTotal);
        Assert.Equal(costeoAntes.CostoTotalReal + 40_000m, costeoDespues.CostoTotalReal);
        Assert.Equal(40_000m, costeoDespues.CostoGastosAdicionales);
        Assert.True(costeoDespues.CostoUnitarioPromedio > costeoAntes.CostoUnitarioPromedio);

        var ventaDespues = await GetVentaAsync(client, ventaId);
        var detalleDespues = Assert.Single(ventaDespues.Detalles);
        var costoActualizadoEsperado = CosteoReglas.RedondearMoneda(
            costo250Despues.CostoUnitarioProduccion!.Value);
        var ajusteTotalEsperado = CosteoReglas.RedondearMoneda(
            costoActualizadoEsperado -
            detalleAntes.CostoProduccionTotalAplicado!.Value);

        Assert.Equal(ventaAntes.Total, ventaDespues.Total);
        Assert.Equal(ventaAntes.CostoProduccionAplicado, ventaDespues.CostoProduccionOriginal);
        Assert.Equal(ajusteTotalEsperado, ventaDespues.CostoProduccionAjustes);
        Assert.Equal(costoActualizadoEsperado, ventaDespues.CostoProduccionAplicado);
        Assert.True(ventaDespues.UtilidadBruta < ventaAntes.UtilidadBruta);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(
                ventaDespues.Total - costoActualizadoEsperado),
            ventaDespues.UtilidadBruta);
        Assert.True(ventaDespues.MargenBruto < ventaAntes.MargenBruto);
        Assert.Equal(
            detalleAntes.CostoUnitarioProduccionAplicado,
            detalleDespues.CostoUnitarioProduccionAplicado);
        Assert.Equal(
            detalleAntes.CostoUnitarioMateriaPrimaAplicado,
            detalleDespues.CostoUnitarioMateriaPrimaAplicado);
        Assert.Equal(
            detalleAntes.CostoProduccionTotalAplicado,
            detalleDespues.CostoProduccionTotalAplicado);
        Assert.Equal(
            detalleAntes.CostoMateriaPrimaTotalAplicado,
            detalleDespues.CostoMateriaPrimaTotalAplicado);
        Assert.Equal(detalleAntes.TipoCosteoAplicado, detalleDespues.TipoCosteoAplicado);
        Assert.Equal(ajusteTotalEsperado, detalleDespues.CostoProduccionTotalAjustes);
        Assert.Equal(costoActualizadoEsperado, detalleDespues.CostoProduccionTotalActualizado);
        Assert.Equal(
            costo250Despues.CostoUnitarioProduccion,
            detalleDespues.CostoUnitarioProduccionActualizado);
        var ajusteDespues = Assert.Single(detalleDespues.AjustesCosto);
        Assert.Equal(
            ajusteTotalEsperado,
            ajusteDespues.Monto);
        Assert.All(
            detalleDespues.AjustesCosto,
            a =>
            {
                Assert.NotNull(a.Concepto);
                Assert.NotEqual(0m, a.Monto);
                Assert.True(a.FechaAjuste > DateTime.MinValue);
            });
        Assert.Equal(
            CosteoReglas.RedondearMoneda(
                detalleDespues.Subtotal - costoActualizadoEsperado),
            detalleDespues.UtilidadLinea);
        Assert.True(detalleDespues.MargenLinea < detalleAntes.MargenLinea);

        var rentabilidadDespues = await ObtenerRentabilidadAsync(factory, escenario.LoteCafeId);
        var lineaRentabilidadDespues = Assert.Single(rentabilidadDespues.Ventas);
        Assert.Equal(lineaRentabilidadAntes.CostoAplicado, lineaRentabilidadDespues.CostoAplicado);
        Assert.Equal(ajusteTotalEsperado, lineaRentabilidadDespues.CostoAjustes);
        Assert.Equal(
            costoActualizadoEsperado,
            lineaRentabilidadDespues.CostoAplicadoActualizado);
        Assert.Equal(costoActualizadoEsperado, lineaRentabilidadDespues.CostoActual);
        Assert.True(lineaRentabilidadDespues.Utilidad < lineaRentabilidadAntes.Utilidad);
        Assert.True(lineaRentabilidadDespues.Margen < lineaRentabilidadAntes.Margen);
        Assert.Equal(
            costoActualizadoEsperado,
            rentabilidadDespues.CostoVendido);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(
                rentabilidadDespues.Ingresos - rentabilidadDespues.CostoVendido),
            rentabilidadDespues.UtilidadBruta);
        Assert.True(rentabilidadDespues.UtilidadBruta < rentabilidadAntes.UtilidadBruta);
        Assert.True(rentabilidadDespues.UtilidadNeta < rentabilidadAntes.UtilidadNeta);
        Assert.True(rentabilidadDespues.MargenNeto < rentabilidadAntes.MargenNeto);
        Assert.Equal(
            rentabilidadAntes.CostoProduccionLote + 40_000m,
            rentabilidadDespues.CostoProduccionLote);
        Assert.True(
            rentabilidadDespues.CostoInventarioDisponible >
            rentabilidadAntes.CostoInventarioDisponible);
        Assert.Equal(
            rentabilidadDespues.CostoProduccionLote,
            rentabilidadDespues.CostoVendido +
            rentabilidadDespues.CostoInventarioDisponible);

        var resumenDespues = await ObtenerResumenRentabilidadAsync(factory);
        Assert.Equal(rentabilidadDespues.CostoVendido, resumenDespues.Kpis.CostoVendido);
        Assert.Equal(rentabilidadDespues.UtilidadBruta, resumenDespues.Kpis.UtilidadBruta);
        Assert.Equal(rentabilidadDespues.UtilidadNeta, resumenDespues.Kpis.UtilidadNeta);
        Assert.Contains(
            resumenDespues.TopPresentaciones,
            p => p.PresentacionCafeId == escenario.Presentacion250Id &&
                 p.CostoVendido == costoActualizadoEsperado);
    }

    [Fact]
    public async Task EditarYEliminarCostoTrasVenta_ActualizaCostoVigenteConAjustesTrazables()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "venta-snapshot-bloqueo-costos@test.local");
        var escenario = await SeedEscenarioAsync(factory, costear: true, conVendedor: false);
        var costoManualId = await RegistrarGastoAsync(
            factory,
            escenario.LoteCafeId,
            "Maquila",
            1_000m);
        var ventaId = await CrearVentaAsync(factory, client, escenario, cantidad: 1);
        var ventaAntes = await GetVentaAsync(client, ventaId);
        var detalleAntes = Assert.Single(ventaAntes.Detalles);
        Assert.NotNull(detalleAntes.CostoProduccionTotalAplicado);
        Assert.Equal(0m, ventaAntes.CostoProduccionAjustes);

        var update = await client.PutAsJsonAsync(
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costos/{costoManualId}",
            new { concepto = "Maquila editada", monto = 500m });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var costoTrasEdicion = await ObtenerCostoAsync(
            factory,
            escenario.LoteCafeId,
            escenario.Presentacion250Id,
            escenario.TipoCafeId);
        Assert.NotNull(costoTrasEdicion);
        Assert.NotNull(costoTrasEdicion!.CostoUnitarioProduccion);
        var costoEsperadoTrasEdicion = CosteoReglas.RedondearMoneda(
            costoTrasEdicion.CostoUnitarioProduccion!.Value);
        var ventaTrasEdicion = await GetVentaAsync(client, ventaId);
        var detalleTrasEdicion = Assert.Single(ventaTrasEdicion.Detalles);

        Assert.Equal(
            detalleAntes.CostoUnitarioProduccionAplicado,
            detalleTrasEdicion.CostoUnitarioProduccionAplicado);
        Assert.Equal(
            detalleAntes.CostoUnitarioMateriaPrimaAplicado,
            detalleTrasEdicion.CostoUnitarioMateriaPrimaAplicado);
        Assert.Equal(
            detalleAntes.CostoProduccionTotalAplicado,
            detalleTrasEdicion.CostoProduccionTotalAplicado);
        Assert.Equal(
            detalleAntes.TipoCosteoAplicado,
            detalleTrasEdicion.TipoCosteoAplicado);
        Assert.Equal(
            ventaAntes.CostoProduccionOriginal,
            ventaTrasEdicion.CostoProduccionOriginal);
        Assert.Equal(costoEsperadoTrasEdicion, ventaTrasEdicion.CostoProduccionAplicado);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(
                costoEsperadoTrasEdicion -
                detalleAntes.CostoProduccionTotalAplicado!.Value),
            ventaTrasEdicion.CostoProduccionAjustes);
        var ajusteEdicion = Assert.Single(detalleTrasEdicion.AjustesCosto);
        Assert.Equal(costoManualId, ajusteEdicion.CostoLoteId);
        Assert.Equal("Maquila editada", ajusteEdicion.Concepto);
        Assert.Equal(
            ventaTrasEdicion.CostoProduccionAjustes,
            detalleTrasEdicion.CostoProduccionTotalAjustes);
        Assert.Equal(
            costoEsperadoTrasEdicion,
            detalleTrasEdicion.CostoProduccionTotalActualizado);

        var delete = await client.DeleteAsync(
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costos/{costoManualId}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var costoTrasEliminar = await ObtenerCostoAsync(
            factory,
            escenario.LoteCafeId,
            escenario.Presentacion250Id,
            escenario.TipoCafeId);
        Assert.NotNull(costoTrasEliminar);
        Assert.NotNull(costoTrasEliminar!.CostoUnitarioProduccion);
        var costoEsperadoSinGasto = CosteoReglas.RedondearMoneda(
            costoTrasEliminar.CostoUnitarioProduccion!.Value);
        var ventaTrasEliminar = await GetVentaAsync(client, ventaId);
        var detalleTrasEliminar = Assert.Single(ventaTrasEliminar.Detalles);
        Assert.Equal(costoEsperadoSinGasto, ventaTrasEliminar.CostoProduccionAplicado);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(
                costoEsperadoSinGasto -
                detalleAntes.CostoProduccionTotalAplicado.Value),
            ventaTrasEliminar.CostoProduccionAjustes);
        Assert.Equal(
            detalleAntes.CostoProduccionTotalAplicado,
            detalleTrasEliminar.CostoProduccionTotalAplicado);
        Assert.Equal(2, detalleTrasEliminar.AjustesCosto.Length);
        Assert.All(
            detalleTrasEliminar.AjustesCosto,
            a => Assert.Equal(costoManualId, a.CostoLoteId));
        Assert.Equal(
            ventaTrasEliminar.CostoProduccionAjustes,
            detalleTrasEliminar.AjustesCosto.Sum(a => a.Monto));

        var costos = await client.GetFromJsonAsync<CostosLoteDto>(
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costos");
        Assert.NotNull(costos);
        Assert.True(costos!.LoteTieneVentas);
        var costoManual = Assert.Single(
            costos.Costos,
            c => c.CostoLoteId == costoManualId);
        Assert.Equal("Maquila editada", costoManual.Concepto);
        Assert.Equal(500m, costoManual.Monto);
        Assert.Equal(EstadoCosto.Anulado, costoManual.EstadoCosto);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var ajustesPersistidos = await db.AjustesCostoVenta
            .AsNoTracking()
            .Where(a => a.CostoLoteId == costoManualId &&
                        a.VentaDetalleId == detalleAntes.VentaDetalleId)
            .ToListAsync();
        Assert.Equal(2, ajustesPersistidos.Count);
    }

    [Fact]
    public async Task EditarYEliminarAjusteTrasVenta_ConservaHistorialYActualizaCostoDeVenta()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "venta-snapshot-ajuste-editable@test.local");
        var escenario = await SeedEscenarioAsync(factory, costear: true, conVendedor: false);

        var gastoId = await RegistrarGastoAsync(
            factory,
            escenario.LoteCafeId,
            "Maquila",
            1_000m);
        var ajusteId = await SeedAjusteHistoricoAsync(
            factory,
            escenario.LoteCafeId,
            gastoId,
            -200m,
            "Corrección del gasto");
        var ventaId = await CrearVentaAsync(factory, client, escenario, cantidad: 1);
        var ventaAntes = await GetVentaAsync(client, ventaId);
        var detalleAntes = Assert.Single(ventaAntes.Detalles);

        var costoConAjuste = await ObtenerCostoAsync(
            factory,
            escenario.LoteCafeId,
            escenario.Presentacion250Id,
            escenario.TipoCafeId);
        Assert.NotNull(costoConAjuste);
        Assert.NotNull(costoConAjuste!.CostoUnitarioProduccion);
        var costoEsperadoConAjuste = CosteoReglas.RedondearMoneda(
            costoConAjuste.CostoUnitarioProduccion!.Value);
        var ventaConAjuste = await GetVentaAsync(client, ventaId);
        Assert.Equal(costoEsperadoConAjuste, ventaConAjuste.CostoProduccionAplicado);

        var update = await client.PutAsJsonAsync(
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costos/{ajusteId}",
            new { concepto = "Maquila", monto = -100m });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var costoConAjusteEditado = await ObtenerCostoAsync(
            factory,
            escenario.LoteCafeId,
            escenario.Presentacion250Id,
            escenario.TipoCafeId);
        Assert.NotNull(costoConAjusteEditado);
        Assert.NotNull(costoConAjusteEditado!.CostoUnitarioProduccion);
        var costoEsperadoEditado = CosteoReglas.RedondearMoneda(
            costoConAjusteEditado.CostoUnitarioProduccion!.Value);
        var ventaConAjusteEditado = await GetVentaAsync(client, ventaId);
        var detalleConAjusteEditado = Assert.Single(ventaConAjusteEditado.Detalles);
        Assert.Equal(costoEsperadoEditado, ventaConAjusteEditado.CostoProduccionAplicado);
        Assert.Equal(
            detalleAntes.CostoProduccionTotalAplicado,
            detalleConAjusteEditado.CostoProduccionTotalAplicado);
        Assert.Equal(
            ventaAntes.CostoProduccionOriginal,
            ventaConAjusteEditado.CostoProduccionOriginal);
        var ajustesTrasEdicion = detalleConAjusteEditado.AjustesCosto
            .Where(a => a.CostoLoteId == ajusteId)
            .ToArray();
        Assert.Single(ajustesTrasEdicion);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(
                costoEsperadoEditado -
                detalleAntes.CostoProduccionTotalAplicado!.Value),
            ajustesTrasEdicion.Sum(a => a.Monto));

        var delete = await client.DeleteAsync(
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costos/{ajusteId}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var costoTrasEliminarAjuste = await ObtenerCostoAsync(
            factory,
            escenario.LoteCafeId,
            escenario.Presentacion250Id,
            escenario.TipoCafeId);
        Assert.NotNull(costoTrasEliminarAjuste);
        Assert.NotNull(costoTrasEliminarAjuste!.CostoUnitarioProduccion);
        var costoEsperadoSinAjuste = CosteoReglas.RedondearMoneda(
            costoTrasEliminarAjuste.CostoUnitarioProduccion!.Value);
        var ventaTrasEliminarAjuste = await GetVentaAsync(client, ventaId);
        var detalleTrasEliminarAjuste = Assert.Single(ventaTrasEliminarAjuste.Detalles);
        Assert.Equal(
            costoEsperadoSinAjuste,
            ventaTrasEliminarAjuste.CostoProduccionAplicado);
        Assert.Equal(
            detalleAntes.CostoProduccionTotalAplicado,
            detalleTrasEliminarAjuste.CostoProduccionTotalAplicado);
        var ajustesDelAjuste = detalleTrasEliminarAjuste.AjustesCosto
            .Where(a => a.CostoLoteId == ajusteId)
            .ToArray();
        Assert.Equal(2, ajustesDelAjuste.Length);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(
                costoEsperadoSinAjuste -
                detalleAntes.CostoProduccionTotalAplicado!.Value),
            ajustesDelAjuste.Sum(a => a.Monto));
        Assert.Equal(
            ventaTrasEliminarAjuste.CostoProduccionAjustes,
            detalleTrasEliminarAjuste.AjustesCosto.Sum(a => a.Monto));

        var costos = await client.GetFromJsonAsync<CostosLoteDto>(
            $"/api/v1/costos/lotes/{escenario.LoteCafeId}/costos");
        Assert.NotNull(costos);
        var ajuste = Assert.Single(costos!.Costos, c => c.CostoLoteId == ajusteId);
        Assert.Equal(EstadoCosto.Anulado, ajuste.EstadoCosto);
        Assert.Equal(-100m, ajuste.Monto);
    }

    [Fact]
    public async Task GastoPosterior_SoloAjustaVentasActivasYNoTocaCanceladasNiAnuladas()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(
            factory,
            "venta-snapshot-postventa-estados@test.local");
        var escenario = await SeedEscenarioAsync(factory, costear: true, conVendedor: false);
        var ventaActivaId = await CrearVentaAsync(factory, client, escenario, cantidad: 1);
        var ventaCanceladaId = await CrearVentaAsync(factory, client, escenario, cantidad: 1);
        var ventaAnuladaId = await CrearVentaAsync(factory, client, escenario, cantidad: 1);

        var cancelar = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaCanceladaId}/cancelar",
            new { motivo = "Cancelada antes del gasto posterior" });
        Assert.Equal(HttpStatusCode.NoContent, cancelar.StatusCode);
        var anular = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaAnuladaId}/anular",
            new { motivo = "Anulada antes del gasto posterior" });
        Assert.Equal(HttpStatusCode.NoContent, anular.StatusCode);

        var canceladaAntes = await GetVentaAsync(client, ventaCanceladaId);
        var anuladaAntes = await GetVentaAsync(client, ventaAnuladaId);

        await RegistrarGastoAsync(
            factory,
            escenario.LoteCafeId,
            "Flete posterior no debe tocar ventas cerradas",
            40_000m);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var activaDetalle = await db.VentaDetalles.AsNoTracking()
            .SingleAsync(d => d.VentaId == ventaActivaId);
        var canceladaDetalle = await db.VentaDetalles.AsNoTracking()
            .SingleAsync(d => d.VentaId == ventaCanceladaId);
        var anuladaDetalle = await db.VentaDetalles.AsNoTracking()
            .SingleAsync(d => d.VentaId == ventaAnuladaId);
        var ajustes = await db.AjustesCostoVenta.AsNoTracking().ToListAsync();

        var ajusteActivo = Assert.Single(ajustes);
        Assert.Equal(activaDetalle.VentaDetalleId, ajusteActivo.VentaDetalleId);
        Assert.Equal(ventaActivaId, ajusteActivo.VentaId);
        Assert.DoesNotContain(ajustes, a => a.VentaId == ventaCanceladaId);
        Assert.DoesNotContain(ajustes, a => a.VentaId == ventaAnuladaId);
        Assert.Equal(
            canceladaAntes.Detalles[0].CostoProduccionTotalAplicado,
            canceladaDetalle.CostoProduccionTotalAplicado);
        Assert.Equal(
            anuladaAntes.Detalles[0].CostoProduccionTotalAplicado,
            anuladaDetalle.CostoProduccionTotalAplicado);

        var canceladaDespues = await GetVentaAsync(client, ventaCanceladaId);
        var anuladaDespues = await GetVentaAsync(client, ventaAnuladaId);
        Assert.Equal(0m, canceladaDespues.CostoProduccionAjustes);
        Assert.Equal(0m, anuladaDespues.CostoProduccionAjustes);
        Assert.Equal(
            canceladaAntes.Detalles[0].CostoProduccionTotalAplicado,
            canceladaDespues.Detalles[0].CostoProduccionTotalAplicado);
        Assert.Equal(
            anuladaAntes.Detalles[0].CostoProduccionTotalAplicado,
            anuladaDespues.Detalles[0].CostoProduccionTotalAplicado);

        var rentabilidad = await ObtenerRentabilidadAsync(factory, escenario.LoteCafeId);
        var ventaRentabilidad = Assert.Single(rentabilidad.Ventas);
        Assert.Equal(ventaActivaId, ventaRentabilidad.VentaId);
        Assert.Equal(ajusteActivo.Monto, ventaRentabilidad.CostoAjustes);
    }

    [Fact]
    public async Task GastoPosterior_NoModificaComisionPagada()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(
            factory,
            "venta-snapshot-postventa-comision@test.local");
        var escenario = await SeedEscenarioAsync(
            factory,
            costear: true,
            conVendedor: true,
            modalidad: ModalidadComision.PorcentajeUtilidad,
            valorComision: 10m);
        var ventaId = await CrearVentaAsync(factory, client, escenario, cantidad: 1);
        var ventaAntes = await GetVentaAsync(client, ventaId);
        Assert.NotNull(ventaAntes.Comision);
        var comisionId = ventaAntes.Comision!.ComisionVentaId;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var comision = await db.ComisionesVenta.SingleAsync(c =>
                c.ComisionVentaId == comisionId);
            comision.EstadoComision = EstadoComision.Pagada;
            comision.FechaPago = new DateOnly(2026, 11, 20);
            comision.ReferenciaPago = "PAGO-COMISION-001";
            await db.SaveChangesAsync();
        }

        ComisionVenta comisionAntes;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            comisionAntes = await db.ComisionesVenta.AsNoTracking()
                .SingleAsync(c => c.ComisionVentaId == comisionId);
        }

        await RegistrarGastoAsync(
            factory,
            escenario.LoteCafeId,
            "Gasto posterior con comision pagada",
            50_000m);

        ComisionVenta comisionDespues;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            comisionDespues = await db.ComisionesVenta.AsNoTracking()
                .SingleAsync(c => c.ComisionVentaId == comisionId);
        }

        Assert.Equal(comisionAntes.Monto, comisionDespues.Monto);
        Assert.Equal(comisionAntes.BaseCalculo, comisionDespues.BaseCalculo);
        Assert.Equal(comisionAntes.ModalidadAplicada, comisionDespues.ModalidadAplicada);
        Assert.Equal(comisionAntes.ValorAplicado, comisionDespues.ValorAplicado);
        Assert.Equal(EstadoComision.Pagada, comisionDespues.EstadoComision);
        Assert.Equal(comisionAntes.FechaPago, comisionDespues.FechaPago);
        Assert.Equal(comisionAntes.ReferenciaPago, comisionDespues.ReferenciaPago);
        Assert.Equal(comisionAntes.ActualizadoEn, comisionDespues.ActualizadoEn);

        var ventaDespues = await GetVentaAsync(client, ventaId);
        Assert.Equal(ventaAntes.Comision!.Monto, ventaDespues.Comision!.Monto);
        Assert.True(ventaDespues.CostoProduccionAplicado > ventaAntes.CostoProduccionAplicado);
        Assert.Equal(
            ventaAntes.CostoProduccionAplicado,
            ventaDespues.CostoProduccionOriginal);
    }

    [Fact]
    public async Task GastosPosterioresSucesivos_AcumulanAjustesSinDobleConteo()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(
            factory,
            "venta-snapshot-postventa-sucesivos@test.local");
        var escenario = await SeedEscenarioAsync(factory, costear: true, conVendedor: false);
        var venta1Id = await CrearVentaAsync(factory, client, escenario, cantidad: 1);
        await RegistrarGastoAsync(
            factory,
            escenario.LoteCafeId,
            "Primer gasto posterior",
            50_000m);
        var venta2Id = await CrearVentaAsync(factory, client, escenario, cantidad: 1);
        await RegistrarGastoAsync(
            factory,
            escenario.LoteCafeId,
            "Segundo gasto posterior",
            20_000m);

        var costeoFinal = await ObtenerCosteoAsync(factory, escenario.LoteCafeId);
        var sku250 = costeoFinal.Presentaciones.Single(p =>
            p.PresentacionCafeId == escenario.Presentacion250Id &&
            p.TipoCafeId == escenario.TipoCafeId);
        Assert.NotNull(sku250.CostoUnitario);
        var costoEsperadoLinea = CosteoReglas.RedondearMoneda(
            sku250.CostoUnitario!.Value);

        var venta1 = await GetVentaAsync(client, venta1Id);
        var venta2 = await GetVentaAsync(client, venta2Id);
        var detalle1 = Assert.Single(venta1.Detalles);
        var detalle2 = Assert.Single(venta2.Detalles);
        Assert.Equal(2, detalle1.AjustesCosto.Length);
        Assert.Single(detalle2.AjustesCosto);
        Assert.Equal(costoEsperadoLinea, detalle1.CostoProduccionTotalActualizado);
        Assert.Equal(costoEsperadoLinea, detalle2.CostoProduccionTotalActualizado);
        Assert.Equal(sku250.CostoUnitario.Value, detalle1.CostoUnitarioProduccionActualizado);
        Assert.Equal(sku250.CostoUnitario.Value, detalle2.CostoUnitarioProduccionActualizado);
        Assert.NotEqual(
            detalle1.CostoProduccionTotalAplicado,
            detalle2.CostoProduccionTotalAplicado);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var ajustes = await db.AjustesCostoVenta.AsNoTracking().ToListAsync();
        Assert.Equal(3, ajustes.Count);
        Assert.Equal(2, ajustes.Count(a => a.VentaId == venta1Id));
        Assert.Equal(1, ajustes.Count(a => a.VentaId == venta2Id));
        foreach (var venta in new[] { venta1, venta2 })
        {
            var detalle = Assert.Single(venta.Detalles);
            Assert.Equal(
                detalle.CostoProduccionTotalActualizado,
                CosteoReglas.RedondearMoneda(
                    detalle.CostoProduccionTotalAplicado!.Value +
                    detalle.AjustesCosto.Sum(a => a.Monto)));
        }

        var rentabilidad = await ObtenerRentabilidadAsync(factory, escenario.LoteCafeId);
        Assert.Equal(2, rentabilidad.Ventas.Count);
        Assert.Equal(
            costoEsperadoLinea * 2,
            rentabilidad.CostoVendido);
        Assert.Equal(
            costeoFinal.CostoTotal,
            rentabilidad.CostoVendido + rentabilidad.CostoInventarioDisponible);
    }

    [Fact]
    public async Task VentaSinCosto_RecibePrimerAjusteYActualizaCostoEfectivo()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(
            factory,
            "venta-snapshot-sincosto-primer-ajuste@test.local");
        var escenario = await SeedEscenarioAsync(factory, costear: false, conVendedor: false);
        var ventaId = await CrearVentaAsync(factory, client, escenario, cantidad: 1);

        var ventaAntes = await GetVentaAsync(client, ventaId);
        var detalleAntes = Assert.Single(ventaAntes.Detalles);
        Assert.Null(detalleAntes.CostoUnitarioProduccionAplicado);
        Assert.Null(detalleAntes.CostoProduccionTotalAplicado);
        Assert.Equal(TipoCosteoAplicado.SinCosto, (TipoCosteoAplicado)detalleAntes.TipoCosteoAplicado!.Value);
        Assert.Empty(detalleAntes.AjustesCosto);
        Assert.Null(ventaAntes.CostoProduccionAplicado);

        var gastoId = await RegistrarGastoAsync(
            factory,
            escenario.LoteCafeId,
            "Gasto que activa el costo de una venta sin costo",
            50_000m);

        var costoDespues = await ObtenerCostoAsync(
            factory,
            escenario.LoteCafeId,
            escenario.Presentacion250Id,
            escenario.TipoCafeId);
        Assert.NotNull(costoDespues);
        Assert.NotNull(costoDespues!.CostoUnitarioProduccion);
        var costoUnitarioEsperado = costoDespues.CostoUnitarioProduccion!.Value;
        var costoTotalEsperado = CosteoReglas.RedondearMoneda(costoUnitarioEsperado);

        var ventaDespues = await GetVentaAsync(client, ventaId);
        var detalleDespues = Assert.Single(ventaDespues.Detalles);
        Assert.Null(detalleDespues.CostoUnitarioProduccionAplicado);
        Assert.Null(detalleDespues.CostoProduccionTotalAplicado);
        Assert.Null(detalleDespues.CostoUnitarioMateriaPrimaAplicado);
        Assert.Null(detalleDespues.CostoMateriaPrimaTotalAplicado);
        Assert.Equal(TipoCosteoAplicado.SinCosto, (TipoCosteoAplicado)detalleDespues.TipoCosteoAplicado!.Value);
        Assert.Equal(costoTotalEsperado, detalleDespues.CostoProduccionTotalAjustes);
        Assert.Equal(costoTotalEsperado, detalleDespues.CostoProduccionTotalActualizado);
        Assert.Equal(costoUnitarioEsperado, detalleDespues.CostoUnitarioProduccionActualizado);
        var utilidadLineaEsperada = CosteoReglas.RedondearMoneda(
            detalleDespues.Subtotal - costoTotalEsperado);
        Assert.Equal(utilidadLineaEsperada, detalleDespues.UtilidadLinea);
        Assert.Equal(
            CosteoReglas.RedondearPorcentaje(
                utilidadLineaEsperada / detalleDespues.Subtotal * 100m),
            detalleDespues.MargenLinea);
        Assert.Equal(costoTotalEsperado, ventaDespues.CostoProduccionAplicado);
        Assert.Null(ventaDespues.CostoProduccionOriginal);
        Assert.Equal(costoTotalEsperado, ventaDespues.CostoProduccionAjustes);
        var utilidadVentaEsperada = CosteoReglas.RedondearMoneda(
            ventaDespues.Total - costoTotalEsperado);
        Assert.Equal(utilidadVentaEsperada, ventaDespues.UtilidadBruta);
        Assert.Equal(
            CosteoReglas.RedondearPorcentaje(
                utilidadVentaEsperada / ventaDespues.Total * 100m),
            ventaDespues.MargenBruto);

        var ajuste = Assert.Single(detalleDespues.AjustesCosto);
        Assert.Equal(gastoId, ajuste.CostoLoteId);
        Assert.Equal(costoUnitarioEsperado, ajuste.CostoUnitarioNuevo);
        Assert.Equal(0m, ajuste.CostoUnitarioAnterior);
        Assert.Equal(costoTotalEsperado, ajuste.Monto);

        var rentabilidad = await ObtenerRentabilidadAsync(factory, escenario.LoteCafeId);
        var lineaRentabilidad = Assert.Single(rentabilidad.Ventas);
        Assert.Null(lineaRentabilidad.CostoAplicado);
        Assert.Equal(costoTotalEsperado, lineaRentabilidad.CostoAjustes);
        Assert.Equal(costoTotalEsperado, lineaRentabilidad.CostoAplicadoActualizado);
        Assert.Equal(costoTotalEsperado, lineaRentabilidad.CostoActual);
        Assert.True(lineaRentabilidad.TieneCosto);
        Assert.Equal(utilidadLineaEsperada, lineaRentabilidad.Utilidad);
        Assert.Equal(
            CosteoReglas.RedondearPorcentaje(
                utilidadLineaEsperada / lineaRentabilidad.Subtotal * 100m),
            lineaRentabilidad.Margen);
        Assert.Equal(1, rentabilidad.LineasVenta);
        Assert.Equal(1, rentabilidad.LineasConCosto);
        Assert.Equal(100m, rentabilidad.CoberturaPorcentaje);
        Assert.Equal(costoTotalEsperado, rentabilidad.CostoVendido);
        Assert.Equal(utilidadVentaEsperada, rentabilidad.UtilidadBruta);
        Assert.NotNull(rentabilidad.MargenBruto);
        Assert.NotNull(rentabilidad.MargenNeto);
        Assert.DoesNotContain(
            rentabilidad.Advertencias,
            a => a.Contains("costo trazable"));
        var presentacionRentabilidad = Assert.Single(
            rentabilidad.Presentaciones,
            p => p.PresentacionCafeId == escenario.Presentacion250Id &&
                 p.TipoCafeId == escenario.TipoCafeId);
        Assert.Equal(costoTotalEsperado, presentacionRentabilidad.CostoVendido);
        Assert.NotNull(presentacionRentabilidad.MargenBruto);
        Assert.NotNull(presentacionRentabilidad.MargenNeto);

        var resumen = await ObtenerResumenRentabilidadAsync(factory);
        Assert.Equal(1, resumen.LineasVenta);
        Assert.Equal(1, resumen.LineasConCosto);
        Assert.Equal(100m, resumen.CoberturaPorcentaje);
        Assert.Equal(costoTotalEsperado, resumen.Kpis.CostoVendido);
        Assert.Equal(utilidadVentaEsperada, resumen.Kpis.UtilidadBruta);
        Assert.DoesNotContain(
            resumen.Advertencias,
            a => a.Contains("costo trazable"));
        var presentacionResumen = Assert.Single(
            resumen.TopPresentaciones,
            p => p.PresentacionCafeId == escenario.Presentacion250Id &&
                 p.TipoCafeId == escenario.TipoCafeId);
        Assert.Equal(costoTotalEsperado, presentacionResumen.CostoVendido);
    }

    [Fact]
    public async Task VentaCanceladaSinCostoConAjuste_SeExcluyeDeRentabilidadYCobertura()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(
            factory,
            "venta-snapshot-sincosto-cancelada@test.local");
        var escenario = await SeedEscenarioAsync(factory, costear: false, conVendedor: false);
        var ventaActivaId = await CrearVentaAsync(factory, client, escenario, cantidad: 1);
        var ventaCanceladaId = await CrearVentaAsync(factory, client, escenario, cantidad: 1);

        await RegistrarGastoAsync(
            factory,
            escenario.LoteCafeId,
            "Gasto posterior a venta sin costo con cancelacion",
            50_000m);

        var cancelar = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaCanceladaId}/cancelar",
            new { motivo = "Cancelada tras recibir ajuste de costo" });
        Assert.Equal(HttpStatusCode.NoContent, cancelar.StatusCode);

        var rentabilidad = await ObtenerRentabilidadAsync(factory, escenario.LoteCafeId);
        var lineaRentabilidad = Assert.Single(rentabilidad.Ventas);
        Assert.Equal(ventaActivaId, lineaRentabilidad.VentaId);
        Assert.Null(lineaRentabilidad.CostoAplicado);
        Assert.NotNull(lineaRentabilidad.CostoAplicadoActualizado);
        Assert.True(lineaRentabilidad.TieneCosto);
        Assert.Equal(lineaRentabilidad.CostoAplicadoActualizado, rentabilidad.CostoVendido);
        Assert.Equal(1, rentabilidad.LineasVenta);
        Assert.Equal(1, rentabilidad.LineasConCosto);
        Assert.Equal(100m, rentabilidad.CoberturaPorcentaje);

        var resumen = await ObtenerResumenRentabilidadAsync(factory);
        Assert.Equal(20_000m, resumen.Kpis.Ingresos);
        Assert.Equal(lineaRentabilidad.CostoAplicadoActualizado, resumen.Kpis.CostoVendido);
        Assert.Equal(1, resumen.LineasVenta);
        Assert.Equal(1, resumen.LineasConCosto);
        Assert.Equal(100m, resumen.CoberturaPorcentaje);
    }

    [Fact]
    public async Task SincronizarMateriaPrimaConVentaActiva_GeneraAjusteSinAlterarSnapshot()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(
            factory,
            "venta-snapshot-materia-prima-activa@test.local");
        var escenario = await SeedEscenarioAsync(factory, costear: true, conVendedor: false);
        var ventaId = await CrearVentaAsync(factory, client, escenario, cantidad: 1);
        var ventaAntes = await GetVentaAsync(client, ventaId);
        var detalleAntes = Assert.Single(ventaAntes.Detalles);
        Assert.NotNull(detalleAntes.CostoProduccionTotalAplicado);
        Assert.NotNull(detalleAntes.CostoUnitarioProduccionAplicado);
        Assert.Empty(detalleAntes.AjustesCosto);

        int materiaId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var movimiento = await db.MovimientosInventarioCompraCafe.SingleAsync(x =>
                x.LoteCafeId == escenario.LoteCafeId &&
                x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote);
            movimiento.PesoKg = 20m;
            await db.SaveChangesAsync();
            materiaId = await db.CostosLote.AsNoTracking()
                .Where(c => c.LoteCafeId == escenario.LoteCafeId &&
                            c.ClaseCostoLote == ClaseCostoLote.MateriaPrima &&
                            c.EstadoCosto == EstadoCosto.Activo)
                .Select(c => c.CostoLoteId)
                .SingleAsync();

            var service = scope.ServiceProvider.GetRequiredService<CostoLoteService>();
            Assert.Equal(
                1,
                await service.SincronizarMateriaPrimaAsync(escenario.LoteCafeId, default));
            Assert.Equal(
                0,
                await service.SincronizarMateriaPrimaAsync(escenario.LoteCafeId, default));
        }

        var costoDespues = await ObtenerCostoAsync(
            factory,
            escenario.LoteCafeId,
            escenario.Presentacion250Id,
            escenario.TipoCafeId);
        Assert.NotNull(costoDespues);
        Assert.NotNull(costoDespues!.CostoUnitarioProduccion);
        Assert.True(
            costoDespues.CostoUnitarioProduccion >
            detalleAntes.CostoUnitarioProduccionAplicado);
        var costoLineaEsperado = CosteoReglas.RedondearMoneda(
            costoDespues.CostoUnitarioProduccion!.Value);
        var ajusteEsperado = CosteoReglas.RedondearMoneda(
            costoLineaEsperado -
            detalleAntes.CostoProduccionTotalAplicado!.Value);

        var ventaDespues = await GetVentaAsync(client, ventaId);
        var detalleDespues = Assert.Single(ventaDespues.Detalles);
        Assert.Equal(
            detalleAntes.CostoUnitarioProduccionAplicado,
            detalleDespues.CostoUnitarioProduccionAplicado);
        Assert.Equal(
            detalleAntes.CostoUnitarioMateriaPrimaAplicado,
            detalleDespues.CostoUnitarioMateriaPrimaAplicado);
        Assert.Equal(
            detalleAntes.CostoProduccionTotalAplicado,
            detalleDespues.CostoProduccionTotalAplicado);
        Assert.Equal(
            detalleAntes.TipoCosteoAplicado,
            detalleDespues.TipoCosteoAplicado);
        Assert.Equal(ajusteEsperado, detalleDespues.CostoProduccionTotalAjustes);
        Assert.Equal(costoLineaEsperado, detalleDespues.CostoProduccionTotalActualizado);
        Assert.Equal(costoLineaEsperado, ventaDespues.CostoProduccionAplicado);
        Assert.Equal(ventaAntes.CostoProduccionOriginal, ventaDespues.CostoProduccionOriginal);

        var ajuste = Assert.Single(detalleDespues.AjustesCosto);
        Assert.Equal(materiaId, ajuste.CostoLoteId);
        Assert.Equal("Materia prima", ajuste.Concepto);
        Assert.Equal("Costo posterior: Materia prima", ajuste.Observacion);
        Assert.Equal(ajusteEsperado, ajuste.Monto);
        Assert.Equal(
            detalleAntes.CostoProduccionTotalAplicado.Value,
            ajuste.CostoUnitarioAnterior);
        Assert.Equal(costoDespues.CostoUnitarioProduccion, ajuste.CostoUnitarioNuevo);
    }

    [Fact]
    public async Task VentaHistorica_MantieneLoteYCostoNulos()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "venta-snapshot-historica@test.local");
        var escenario = await SeedEscenarioAsync(factory, costear: false, conVendedor: false);
        var ventaId = await SeedVentaHistoricaAsync(factory, escenario);

        var venta = await GetVentaAsync(client, ventaId);
        var detalle = Assert.Single(venta.Detalles);

        Assert.Null(venta.VendedorId);
        Assert.Null(venta.Comision);
        Assert.Null(detalle.LoteCafeId);
        Assert.Null(detalle.CodigoLote);
        Assert.Null(detalle.CostoUnitarioMateriaPrimaAplicado);
        Assert.Null(detalle.CostoUnitarioProduccionAplicado);
        Assert.Null(detalle.CostoMateriaPrimaTotalAplicado);
        Assert.Null(detalle.CostoProduccionTotalAplicado);
        Assert.Null(detalle.TipoCosteoAplicado);
        Assert.Null(detalle.UtilidadLinea);
        Assert.Null(detalle.MargenLinea);
    }

    private static async Task<HttpClient> CreateClientAsync(
        ProyectoCafeApiFactory factory,
        string email)
    {
        await factory.SeedUserWithPermissionsAsync(email, RequiredPermissions);
        return await factory.CreateAuthenticatedClientAsync(email);
    }

    private static async Task<Escenario> SeedEscenarioAsync(
        ProyectoCafeApiFactory factory,
        bool costear,
        bool conVendedor,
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
        var presentacion250 = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var presentacion454 = await CostoLoteTestData.SeedPresentacionAsync(db, "454G", 454);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var codigoLote = $"LOTE-SNAPSHOT-{Guid.NewGuid():N}"[..30].ToUpperInvariant();
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            codigoLote,
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [
                new IngresoLoteSeed(presentacion250, tipo, 10),
                new IngresoLoteSeed(presentacion454, tipo, 10),
            ]);

        if (costear)
        {
            var costos = scope.ServiceProvider.GetRequiredService<CostoLoteService>();
            await costos.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);
        }

        int? vendedorId = null;
        if (conVendedor)
        {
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
            vendedorId = vendedor.VendedorId;
        }

        return new Escenario(
            lote.Lote.LoteCafeId,
            lote.Lote.CodigoLote,
            presentacion250.PresentacionCafeId,
            presentacion454.PresentacionCafeId,
            tipo.TipoCafeId,
            vendedorId);
    }

    private static async Task<int> SeedPrecioAsync(
        ProyectoCafeApiFactory factory,
        int presentacionCafeId,
        decimal precioUnitario)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var precio = new PrecioVenta
        {
            Nombre = $"Precio {Guid.NewGuid():N}"[..30],
            PresentacionCafeId = presentacionCafeId,
            Precio = precioUnitario,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = DateTime.UtcNow,
        };
        db.PreciosVenta.Add(precio);
        await db.SaveChangesAsync();
        return precio.PrecioVentaId;
    }

    private static async Task<CostoAplicadoEsperado?> ObtenerCostoAsync(
        ProyectoCafeApiFactory factory,
        int loteCafeId,
        int presentacionCafeId,
        int tipoCafeId)
    {
        using var scope = factory.Services.CreateScope();
        var calculadora = scope.ServiceProvider.GetRequiredService<CostoLoteCalculadora>();
        var costo = await calculadora.ObtenerCostoAplicadoAsync(
            loteCafeId,
            presentacionCafeId,
            tipoCafeId,
            default);

        return costo is null
            ? null
            : new CostoAplicadoEsperado(
                costo.CostoUnitarioProduccion,
                costo.CostoUnitarioMateriaPrima);
    }

    private static async Task<CosteoLoteDto> ObtenerCosteoAsync(
        ProyectoCafeApiFactory factory,
        int loteCafeId)
    {
        using var scope = factory.Services.CreateScope();
        var calculadora = scope.ServiceProvider.GetRequiredService<CostoLoteCalculadora>();
        var resultado = await calculadora.CalcularCosteoAsync(loteCafeId, default);
        Assert.True(resultado.IsSuccess);
        Assert.NotNull(resultado.Value);
        return resultado.Value!;
    }

    private static async Task<RentabilidadLoteDto> ObtenerRentabilidadAsync(
        ProyectoCafeApiFactory factory,
        int loteCafeId)
    {
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<RentabilidadService>();
        var resultado = await service.GetLoteAsync(loteCafeId, null, default);
        Assert.True(resultado.IsSuccess);
        Assert.NotNull(resultado.Value);
        return resultado.Value!;
    }

    private static async Task<RentabilidadResumenDto> ObtenerResumenRentabilidadAsync(
        ProyectoCafeApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<RentabilidadService>();
        var resultado = await service.GetResumenAsync(null, default);
        Assert.True(resultado.IsSuccess);
        Assert.NotNull(resultado.Value);
        return resultado.Value!;
    }

    private static async Task<int> RegistrarGastoAsync(
        ProyectoCafeApiFactory factory,
        int loteCafeId,
        string concepto,
        decimal monto)
    {
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<CostoLoteService>();
        var resultado = await service.RegistrarCostoAsync(
            loteCafeId,
            new RegistrarCostoLoteRequest
            {
                Concepto = concepto,
                Monto = monto,
            },
            usuarioId: null,
            default);
        Assert.True(
            resultado.IsSuccess,
            string.Join("; ", resultado.Errors.SelectMany(e => e.Value)));
        return resultado.Value!.CostoLoteId;
    }

    private static async Task<int> SeedAjusteHistoricoAsync(
        ProyectoCafeApiFactory factory,
        int loteCafeId,
        int costoRelacionadoId,
        decimal monto,
        string motivo)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var ajuste = await CostoLoteTestData.SeedAjusteHistoricoAsync(
            db,
            loteCafeId,
            costoRelacionadoId,
            monto,
            motivo,
            CostoLoteTestData.FechaProduccion);
        return ajuste.CostoLoteId;
    }

    private static async Task AssertValidationProblemAsync(
        HttpResponseMessage response,
        string expectedKey)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(
            problem!.Errors.ContainsKey(expectedKey),
            $"Se esperaba el error '{expectedKey}'. Errores: {string.Join(", ", problem.Errors.Keys)}");
    }

    private static async Task<int> CrearVentaAsync(
        ProyectoCafeApiFactory factory,
        HttpClient client,
        Escenario escenario,
        int cantidad)
    {
        var precioId = await SeedPrecioAsync(
            factory,
            escenario.Presentacion250Id,
            precioUnitario: 20_000m);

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
                    presentacionCafeId = escenario.Presentacion250Id,
                    tipoCafeId = escenario.TipoCafeId,
                    precioVentaId = precioId,
                    cantidadPaquetes = cantidad,
                },
            },
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];
    }

    private static async Task<int> SeedVentaHistoricaAsync(
        ProyectoCafeApiFactory factory,
        Escenario escenario)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var presentacion = await db.PresentacionesCafe.SingleAsync(
            p => p.PresentacionCafeId == escenario.Presentacion250Id);
        var tipo = await db.TiposCafe.SingleAsync(
            t => t.TipoCafeId == escenario.TipoCafeId);
        var lote = await db.LotesCafeTerminado
            .Include(l => l.Existencias)
            .SingleAsync(l => l.LoteCafeId == escenario.LoteCafeId);
        var existencia = lote.Existencias.Single(e =>
            e.PresentacionCafeId == escenario.Presentacion250Id);

        var venta = await CostoLoteTestData.SeedVentaAsync(
            db,
            new LoteSeedResult
            {
                Lote = lote,
                Existencias =
                [
                    new LoteExistenciaSeed(
                        existencia.LoteCafeExistenciaId,
                        existencia.PresentacionCafeId,
                        existencia.TipoCafeId,
                        existencia.CantidadPaquetes,
                        existencia.PesoUnitarioGramos),
                ],
                Consumos = Array.Empty<ConsumoCompraSeed>(),
            },
            new LoteExistenciaSeed(
                existencia.LoteCafeExistenciaId,
                existencia.PresentacionCafeId,
                existencia.TipoCafeId,
                existencia.CantidadPaquetes,
                existencia.PesoUnitarioGramos),
            cantidadPaquetes: 1,
            precioUnitario: 15_000m);

        _ = presentacion;
        _ = tipo;
        return venta.VentaId;
    }

    private static async Task<VentaContrato> GetVentaAsync(
        HttpClient client,
        int ventaId)
    {
        var venta = await client.GetFromJsonAsync<VentaContrato>(
            $"/api/v1/ventas/ventas/{ventaId}");
        Assert.NotNull(venta);
        return venta!;
    }

    private sealed record Escenario(
        int LoteCafeId,
        string CodigoLote,
        int Presentacion250Id,
        int Presentacion454Id,
        int TipoCafeId,
        int? VendedorId);

    private sealed record CostoAplicadoEsperado(
        decimal? CostoUnitarioProduccion,
        decimal? CostoUnitarioMateriaPrima);

    private sealed record VentaContrato(
        int VentaId,
        int NumeroVenta,
        decimal Total,
        int Estado,
        int? VendedorId,
        string? VendedorNombre,
        decimal? CostoProduccionAplicado,
        decimal? CostoProduccionOriginal,
        decimal CostoProduccionAjustes,
        decimal? UtilidadBruta,
        decimal? MargenBruto,
        ComisionContrato? Comision,
        DetalleContrato[] Detalles);

    private sealed record DetalleContrato(
        int VentaDetalleId,
        int PresentacionCafeId,
        int? LoteCafeId,
        string? CodigoLote,
        decimal PrecioUnitario,
        decimal Subtotal,
        decimal? CostoUnitarioMateriaPrimaAplicado,
        decimal? CostoUnitarioProduccionAplicado,
        decimal? CostoMateriaPrimaTotalAplicado,
        decimal? CostoProduccionTotalAplicado,
        decimal? CostoUnitarioProduccionActualizado,
        decimal CostoProduccionTotalAjustes,
        decimal? CostoProduccionTotalActualizado,
        int? TipoCosteoAplicado,
        decimal? UtilidadLinea,
        decimal? MargenLinea,
        AjusteCostoContrato[] AjustesCosto);

    private sealed record AjusteCostoContrato(
        int AjusteCostoVentaId,
        int CostoLoteId,
        string? Concepto,
        int CantidadPaquetes,
        decimal CostoUnitarioAnterior,
        decimal CostoUnitarioNuevo,
        decimal Monto,
        DateTime FechaAjuste,
        int? UsuarioId,
        string? Observacion);

    private sealed record ComisionContrato(
        int ComisionVentaId,
        int VentaId,
        int VendedorId,
        int ModalidadAplicada,
        decimal ValorAplicado,
        decimal BaseCalculo,
        decimal Monto,
        int EstadoComision,
        string? MotivoAnulacion);
}
