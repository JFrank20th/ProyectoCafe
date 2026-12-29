using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Application.DTOs.Inventario;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Infrastructure.Repositories;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Edición de materia prima de un lote ya creado desde el endpoint HTTP:
/// elegibilidad, validaciones, inventario, ledger versionado, auditoría y costos.
/// </summary>
public sealed class LoteCafeEdicionConsumoEndpointTests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    public LoteCafeEdicionConsumoEndpointTests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }
    private static readonly (string Modulo, string Accion)[] Permissions =
    [
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Crear),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Editar),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Eliminar),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioExistencias, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioMovimientos, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioMovimientos, ProyectoCafe.API.Auth.Permissions.Actions.Crear),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioPresentaciones, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioTiposCafe, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioTiposTueste, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.ComprasInventario, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.ComprasInventario, ProyectoCafe.API.Auth.Permissions.Actions.Crear),
        (ProyectoCafe.API.Auth.Permissions.Modulos.ComprasCompras, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.CostosLotes, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.VentasVentas, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.VentasVentas, ProyectoCafe.API.Auth.Permissions.Actions.Crear),
        (ProyectoCafe.API.Auth.Permissions.Modulos.VentasVentas, ProyectoCafe.API.Auth.Permissions.Actions.Cancelar),
        (ProyectoCafe.API.Auth.Permissions.Modulos.VentasVentas, ProyectoCafe.API.Auth.Permissions.Actions.Anular),
        (ProyectoCafe.API.Auth.Permissions.Modulos.VentasPrecios, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.VentasPrecios, ProyectoCafe.API.Auth.Permissions.Actions.Crear),
    ];

    [Fact]
    public async Task Actualizar_Exitoso_CambioKg_ActualizaInventarioLedgerAuditoriaYCostos()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "edicion-ok@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            client,
            "LOTE-EDICION-OK",
            compra.TipoTuesteCafeId,
            [(compra.CompraCafeId, 30m)],
            [(catalogs.Presentacion250Id, catalogs.TipoGranoId, 100)]);

        var antes = await GetLoteAsync(client, loteId);
        Assert.True(antes.PuedeEditarMateriaPrima);
        var pesoProducidoAntes = antes.PesoProducidoKg;

        var response = await PutConsumosAsync(
            client,
            loteId,
            [(compra.CompraCafeId, 25m)],
            "Ajuste de consumo de materia prima.");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var lote = await response.Content.ReadFromJsonAsync<LoteCafeDetalleDto>();
        Assert.NotNull(lote);
        Assert.Equal(25m, lote!.PesoMateriaPrimaKg);
        Assert.Equal(pesoProducidoAntes, lote.PesoProducidoKg);
        Assert.False(lote.EsMezcla);
        Assert.Equal(compra.VariedadCafeId, lote.VariedadCafeId);
        Assert.Equal(compra.TipoCompraCafeId, lote.TipoCompraCafeId);
        Assert.True(lote.TrazabilidadCompleta);
        Assert.True(lote.PuedeEditarMateriaPrima);
        var consumo = Assert.Single(lote.Consumos);
        Assert.Equal(25m, consumo.PesoKg);

        var compraDetalle = await GetCompraAsync(client, compra.CompraCafeId);
        Assert.Equal(75m, compraDetalle.Inventario!.PesoDisponibleKg);
        Assert.Equal(25m, compraDetalle.Inventario.PesoConsumidoKg);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var movimientos = await db.MovimientosInventarioCompraCafe
                .AsNoTracking()
                .Where(x => x.LoteCafeId == loteId)
                .OrderBy(x => x.MovimientoInventarioCompraCafeId)
                .ToListAsync();

            var anterior = Assert.Single(
                movimientos,
                x => x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote &&
                     !x.ConsumoVigente);
            Assert.Equal(30m, anterior.PesoKg);

            var nuevo = Assert.Single(
                movimientos,
                x => x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote &&
                     x.ConsumoVigente);
            Assert.Equal(25m, nuevo.PesoKg);
            Assert.NotNull(nuevo.UsuarioId);
            Assert.Equal("Ajuste de consumo de materia prima.", nuevo.Observacion);

            var reversa = Assert.Single(
                movimientos,
                x => x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ReversaConsumo);
            Assert.Equal(30m, reversa.PesoKg);
            Assert.Equal(nuevo.EdicionConsumoLoteId, reversa.EdicionConsumoLoteId);
            Assert.Equal(nuevo.UsuarioId, reversa.UsuarioId);
            Assert.Equal("Ajuste de consumo de materia prima.", reversa.Observacion);

            var edicion = await db.EdicionesConsumoLote
                .AsNoTracking()
                .Include(x => x.Detalles)
                .SingleAsync(x => x.LoteCafeId == loteId);
            Assert.Equal(nuevo.EdicionConsumoLoteId, edicion.EdicionConsumoLoteId);
            Assert.Equal(nuevo.UsuarioId, edicion.UsuarioId);
            Assert.Equal("Ajuste de consumo de materia prima.", edicion.Observacion);
            var detalle = Assert.Single(edicion.Detalles);
            Assert.Equal(compra.CompraCafeId, detalle.CompraCafeId);
            Assert.Equal(30m, detalle.PesoAnteriorKg);
            Assert.Equal(25m, detalle.PesoNuevoKg);
        }

        var costos = await client.GetFromJsonAsync<CostosLoteDto>(
            $"/api/v1/costos/lotes/{loteId}/costos");
        Assert.NotNull(costos);
        var materiaPrima = Assert.Single(costos!.Costos);
        Assert.Equal(ClaseCostoLote.MateriaPrima, materiaPrima.ClaseCostoLote);
        Assert.Equal(25m, materiaPrima.BaseCantidad);
    }

    [Fact]
    public async Task Actualizar_CambioDeCompra_RevierteCompraAnteriorYConsumeLaNueva()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "edicion-cambio-compra@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compraA = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var compraB = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            client,
            "LOTE-EDICION-CAMBIO-COMPRA",
            compraA.TipoTuesteCafeId,
            [(compraA.CompraCafeId, 20m)],
            [(catalogs.Presentacion250Id, catalogs.TipoGranoId, 10)]);

        var response = await PutConsumosAsync(
            client,
            loteId,
            [(compraB.CompraCafeId, 15m)],
            "Se corrige la compra consumida.");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var lote = await response.Content.ReadFromJsonAsync<LoteCafeDetalleDto>();
        Assert.NotNull(lote);
        Assert.Equal(15m, lote!.PesoMateriaPrimaKg);
        Assert.Equal(compraB.VariedadCafeId, lote.VariedadCafeId);
        Assert.Equal(compraB.TipoCompraCafeId, lote.TipoCompraCafeId);
        Assert.Equal(compraB.CompraCafeId, Assert.Single(lote.Consumos).CompraCafeId);

        var detalleA = await GetCompraAsync(client, compraA.CompraCafeId);
        Assert.Equal(100m, detalleA.Inventario!.PesoDisponibleKg);
        Assert.Equal(0m, detalleA.Inventario.PesoConsumidoKg);
        Assert.Contains(
            detalleA.MovimientosInventario,
            x => x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ReversaConsumo &&
                 x.PesoKg == 20m);

        var detalleB = await GetCompraAsync(client, compraB.CompraCafeId);
        Assert.Equal(85m, detalleB.Inventario!.PesoDisponibleKg);
        Assert.Equal(15m, detalleB.Inventario.PesoConsumidoKg);
        Assert.Contains(
            detalleB.MovimientosInventario,
            x => x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote &&
                 x.PesoKg == 15m);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        Assert.Equal(
            1,
            await db.EdicionesConsumoLote.CountAsync(x => x.LoteCafeId == loteId));
        Assert.Equal(
            1,
            await db.MovimientosInventarioCompraCafe.CountAsync(x =>
                x.LoteCafeId == loteId &&
                x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote &&
                !x.ConsumoVigente));
    }

    [Fact]
    public async Task Actualizar_MezclaYNoMezcla_RecalculaComposicionDelLote()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "edicion-mezcla@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compraA = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var compraB = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            client,
            "LOTE-EDICION-MEZCLA",
            compraA.TipoTuesteCafeId,
            [(compraA.CompraCafeId, 10m), (compraB.CompraCafeId, 10m)],
            [(catalogs.Presentacion250Id, catalogs.TipoGranoId, 10)]);

        var inicial = await GetLoteAsync(client, loteId);
        Assert.True(inicial.EsMezcla);
        Assert.Null(inicial.VariedadCafeId);
        Assert.Null(inicial.TipoCompraCafeId);

        var noMezcla = await PutConsumosAsync(
            client,
            loteId,
            [(compraA.CompraCafeId, 20m)],
            "El lote deja de ser mezcla.");
        Assert.Equal(HttpStatusCode.OK, noMezcla.StatusCode);
        var loteNoMezcla = await noMezcla.Content.ReadFromJsonAsync<LoteCafeDetalleDto>();
        Assert.NotNull(loteNoMezcla);
        Assert.False(loteNoMezcla!.EsMezcla);
        Assert.Equal(compraA.VariedadCafeId, loteNoMezcla.VariedadCafeId);
        Assert.Equal(compraA.TipoCompraCafeId, loteNoMezcla.TipoCompraCafeId);
        Assert.Equal(20m, loteNoMezcla.PesoMateriaPrimaKg);

        var mezcla = await PutConsumosAsync(
            client,
            loteId,
            [(compraA.CompraCafeId, 10m), (compraB.CompraCafeId, 15m)],
            "El lote vuelve a ser mezcla.");
        Assert.Equal(HttpStatusCode.OK, mezcla.StatusCode);
        var loteMezcla = await mezcla.Content.ReadFromJsonAsync<LoteCafeDetalleDto>();
        Assert.NotNull(loteMezcla);
        Assert.True(loteMezcla!.EsMezcla);
        Assert.Null(loteMezcla.VariedadCafeId);
        Assert.Null(loteMezcla.TipoCompraCafeId);
        Assert.Equal(25m, loteMezcla.PesoMateriaPrimaKg);
        Assert.Equal(2, loteMezcla.Consumos.Count);

        var detalleA = await GetCompraAsync(client, compraA.CompraCafeId);
        var detalleB = await GetCompraAsync(client, compraB.CompraCafeId);
        Assert.Equal(90m, detalleA.Inventario!.PesoDisponibleKg);
        Assert.Equal(10m, detalleA.Inventario.PesoConsumidoKg);
        Assert.Equal(85m, detalleB.Inventario!.PesoDisponibleKg);
        Assert.Equal(15m, detalleB.Inventario.PesoConsumidoKg);
    }

    [Fact]
    public async Task Actualizar_KgInsuficientes_Devuelve400SinModificarInventarioNiLedger()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "edicion-insuficiente@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 10m);
        var loteId = await CreateLoteAsync(
            client,
            "LOTE-EDICION-INSUFICIENTE",
            compra.TipoTuesteCafeId,
            [(compra.CompraCafeId, 5m)],
            [(catalogs.Presentacion250Id, catalogs.TipoGranoId, 1)]);

        var response = await PutConsumosAsync(
            client,
            loteId,
            [(compra.CompraCafeId, 10.002m)],
            "Intento con saldo insuficiente.");
        var problem = await AssertValidationProblemAsync(
            response,
            nameof(ActualizarConsumosLoteRequest.Consumos));
        Assert.Contains(
            problem.Errors[nameof(ActualizarConsumosLoteRequest.Consumos)],
            x => x.Contains("No hay materia prima suficiente", StringComparison.Ordinal));

        var detalleCompra = await GetCompraAsync(client, compra.CompraCafeId);
        Assert.Equal(5m, detalleCompra.Inventario!.PesoDisponibleKg);
        Assert.Equal(5m, detalleCompra.Inventario.PesoConsumidoKg);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        Assert.DoesNotContain(
            await db.MovimientosInventarioCompraCafe
                .AsNoTracking()
                .Where(x => x.LoteCafeId == loteId)
                .ToListAsync(),
            x => x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ReversaConsumo);
        Assert.Equal(
            1,
            await db.MovimientosInventarioCompraCafe.CountAsync(x =>
                x.LoteCafeId == loteId &&
                x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote &&
                x.ConsumoVigente));
    }

    [Fact]
    public async Task Actualizar_DuplicadosYObservacionInvalida_DevuelveTodosLosErroresJuntos()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "edicion-validacion@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            client,
            "LOTE-EDICION-VALIDACION",
            compra.TipoTuesteCafeId,
            [(compra.CompraCafeId, 10m)],
            [(catalogs.Presentacion250Id, catalogs.TipoGranoId, 1)]);

        var response = await client.PutAsJsonAsync(
            $"/api/v1/inventario/lotes/{loteId}/consumos",
            new
            {
                consumos = new object[]
                {
                    new { compraCafeId = compra.CompraCafeId, pesoKg = 5m },
                    new { compraCafeId = compra.CompraCafeId, pesoKg = 6m },
                    new { compraCafeId = compra.CompraCafeId, pesoKg = 0m },
                },
                observacion = new string('x', 251),
            });
        var problem = await AssertValidationProblemAsync(
            response,
            nameof(ActualizarConsumosLoteRequest.Consumos));
        Assert.Contains(
            problem.Errors,
            x => x.Key == nameof(ActualizarConsumosLoteRequest.Observacion));

        var sinObservacion = await client.PutAsJsonAsync(
            $"/api/v1/inventario/lotes/{loteId}/consumos",
            new
            {
                consumos = new[] { new { compraCafeId = compra.CompraCafeId, pesoKg = 5m } },
                observacion = "   ",
            });
        await AssertValidationProblemAsync(
            sinObservacion,
            nameof(ActualizarConsumosLoteRequest.Observacion));

        var decimales = await client.PutAsJsonAsync(
            $"/api/v1/inventario/lotes/{loteId}/consumos",
            new
            {
                consumos = new[] { new { compraCafeId = compra.CompraCafeId, pesoKg = 1.2345m } },
                observacion = "Peso con demasiados decimales.",
            });
        await AssertValidationProblemAsync(
            decimales,
            nameof(ActualizarConsumosLoteRequest.Consumos));
    }

    [Fact]
    public async Task Actualizar_LoteConVentasActivas_AgregaYQuitaMateriaSinAlterarVentaNiExistencias()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "edicion-ventas@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compraA = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var compraB = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            client,
            "LOTE-EDICION-VENTAS",
            compraA.TipoTuesteCafeId,
            [(compraA.CompraCafeId, 10m)],
            [(catalogs.Presentacion250Id, catalogs.TipoGranoId, 20)]);
        var existencia = (await GetExistenciasAsync(client, loteId)).Single();
        var precioId = await CreatePrecioAsync(client, existencia.PresentacionCafeId);
        var ventaId = await CreateVentaAsync(
            client,
            loteId,
            existencia.PresentacionCafeId,
            existencia.TipoCafeId,
            precioId);

        var lote = await GetLoteAsync(client, loteId);
        Assert.True(lote.PuedeEditarMateriaPrima);
        Assert.True(lote.PuedeEditarLote);
        Assert.False(lote.PuedeEliminarse);
        Assert.Empty(lote.MotivosNoEditarMateriaPrima);
        Assert.Empty(lote.MotivosNoEditarLote);
        Assert.Contains(
            MotivosNoElegibilidadLoteCafe.VentaActiva,
            lote.MotivosNoEliminarLote);
        var pesoProducidoAntes = lote.PesoProducidoKg;

        VentaDetalle detalleVentaAntes;
        int movimientosLoteAntes;
        int existenciaAntes;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            detalleVentaAntes = await db.VentaDetalles
                .AsNoTracking()
                .SingleAsync(x => x.VentaId == ventaId);
            Assert.NotNull(detalleVentaAntes.CostoProduccionTotalAplicado);
            movimientosLoteAntes = await db.MovimientosLoteCafe
                .AsNoTracking()
                .CountAsync(x => x.LoteCafeExistencia!.LoteCafeId == loteId);
            existenciaAntes = await db.LotesCafeExistencias
                .AsNoTracking()
                .Where(x => x.LoteCafeId == loteId)
                .SumAsync(x => x.CantidadPaquetes);
        }

        var response = await PutConsumosAsync(
            client,
            loteId,
            [(compraB.CompraCafeId, 15m)],
            "Se retira la compra A y se agrega la compra B con venta activa.");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var loteDespues = await response.Content.ReadFromJsonAsync<LoteCafeDetalleDto>();
        Assert.NotNull(loteDespues);
        Assert.Equal(15m, loteDespues!.PesoMateriaPrimaKg);
        Assert.Equal(pesoProducidoAntes, loteDespues.PesoProducidoKg);
        Assert.True(loteDespues.PuedeEditarMateriaPrima);
        Assert.True(loteDespues.PuedeEditarLote);
        Assert.False(loteDespues.PuedeEliminarse);
        Assert.Empty(loteDespues.MotivosNoEditarMateriaPrima);
        Assert.Empty(loteDespues.MotivosNoEditarLote);
        Assert.Equal(compraB.CompraCafeId, Assert.Single(loteDespues.Consumos).CompraCafeId);
        Assert.Equal(15m, Assert.Single(loteDespues.Consumos).PesoKg);

        var detalleA = await GetCompraAsync(client, compraA.CompraCafeId);
        Assert.Equal(100m, detalleA.Inventario!.PesoDisponibleKg);
        Assert.Equal(0m, detalleA.Inventario.PesoConsumidoKg);
        var detalleB = await GetCompraAsync(client, compraB.CompraCafeId);
        Assert.Equal(85m, detalleB.Inventario!.PesoDisponibleKg);
        Assert.Equal(15m, detalleB.Inventario.PesoConsumidoKg);

        var costeo = await client.GetFromJsonAsync<CosteoLoteDto>(
            $"/api/v1/costos/lotes/{loteId}/costeo");
        Assert.NotNull(costeo);
        var sku = Assert.Single(
            costeo!.Presentaciones,
            x => x.PresentacionCafeId == existencia.PresentacionCafeId &&
                 x.TipoCafeId == existencia.TipoCafeId);
        Assert.NotNull(sku.CostoUnitario);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var detalleVentaDespues = await db.VentaDetalles
                .AsNoTracking()
                .SingleAsync(x => x.VentaId == ventaId);
            Assert.Equal(detalleVentaAntes.VentaDetalleId, detalleVentaDespues.VentaDetalleId);
            Assert.Equal(detalleVentaAntes.LoteCafeId, detalleVentaDespues.LoteCafeId);
            Assert.Equal(1, detalleVentaDespues.CantidadPaquetes);
            Assert.Equal(
                detalleVentaAntes.CostoUnitarioMateriaPrimaAplicado,
                detalleVentaDespues.CostoUnitarioMateriaPrimaAplicado);
            Assert.Equal(
                detalleVentaAntes.CostoUnitarioProduccionAplicado,
                detalleVentaDespues.CostoUnitarioProduccionAplicado);
            Assert.Equal(
                detalleVentaAntes.CostoMateriaPrimaTotalAplicado,
                detalleVentaDespues.CostoMateriaPrimaTotalAplicado);
            Assert.Equal(
                detalleVentaAntes.CostoProduccionTotalAplicado,
                detalleVentaDespues.CostoProduccionTotalAplicado);
            Assert.Equal(
                detalleVentaAntes.TipoCosteoAplicado,
                detalleVentaDespues.TipoCosteoAplicado);

            var costoMateria = await db.CostosLote
                .AsNoTracking()
                .SingleAsync(x =>
                    x.LoteCafeId == loteId &&
                    x.ClaseCostoLote == ClaseCostoLote.MateriaPrima &&
                    x.EstadoCosto == EstadoCosto.Activo);
            Assert.Equal(15m, costoMateria.BaseCantidad);

            var ajuste = Assert.Single(await db.AjustesCostoVenta
                .AsNoTracking()
                .Where(x => x.VentaDetalleId == detalleVentaAntes.VentaDetalleId)
                .ToListAsync());
            Assert.Equal(detalleVentaAntes.VentaId, ajuste.VentaId);
            Assert.Equal(costoMateria.CostoLoteId, ajuste.CostoLoteId);
            Assert.Equal(1, ajuste.CantidadPaquetes);
            var montoEsperado = CosteoReglas.RedondearMoneda(
                sku.CostoUnitario!.Value * ajuste.CantidadPaquetes -
                detalleVentaAntes.CostoProduccionTotalAplicado!.Value);
            Assert.Equal(montoEsperado, ajuste.Monto);

            Assert.Equal(
                movimientosLoteAntes,
                await db.MovimientosLoteCafe
                    .AsNoTracking()
                    .CountAsync(x => x.LoteCafeExistencia!.LoteCafeId == loteId));
            Assert.Equal(
                existenciaAntes,
                await db.LotesCafeExistencias
                    .AsNoTracking()
                    .Where(x => x.LoteCafeId == loteId)
                    .SumAsync(x => x.CantidadPaquetes));
            Assert.Equal(
                1,
                await db.EdicionesConsumoLote.CountAsync(x => x.LoteCafeId == loteId));
        }
    }

    [Theory]
    [InlineData("cancelar", EstadoVenta.Cancelada)]
    [InlineData("anular", EstadoVenta.Anulada)]
    public async Task Actualizar_LoteConVentaCanceladaOAnulada_PermiteYActualizaLedgerCostos(
        string accion,
        EstadoVenta estadoEsperado)
    {
        var factory = Factory;
        using var client = await CreateClientAsync(
            factory,
            $"edicion-venta-{accion}@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            client,
            $"LOTE-EDICION-VENTA-{accion.ToUpperInvariant()}",
            compra.TipoTuesteCafeId,
            [(compra.CompraCafeId, 10m)],
            [(catalogs.Presentacion250Id, catalogs.TipoGranoId, 20)]);
        var existencia = (await GetExistenciasAsync(client, loteId)).Single();
        var precioId = await CreatePrecioAsync(client, existencia.PresentacionCafeId);
        var ventaId = await CreateVentaAsync(
            client,
            loteId,
            existencia.PresentacionCafeId,
            existencia.TipoCafeId,
            precioId);

        var cambioEstado = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/{accion}",
            new { motivo = $"Prueba de {accion} para edición de materia prima." });
        Assert.Equal(HttpStatusCode.NoContent, cambioEstado.StatusCode);

        var antes = await GetLoteAsync(client, loteId);
        Assert.True(antes.PuedeEditarMateriaPrima);
        Assert.True(antes.PuedeEditarLote);
        Assert.True(antes.PuedeEliminarse);
        Assert.Empty(antes.MotivosNoEditarMateriaPrima);
        Assert.Empty(antes.MotivosNoEditarLote);
        Assert.Empty(antes.MotivosNoEliminarLote);

        var response = await PutConsumosAsync(
            client,
            loteId,
            [(compra.CompraCafeId, 15m)],
            "Edición con venta cancelada o anulada.");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var lote = await response.Content.ReadFromJsonAsync<LoteCafeDetalleDto>();
        Assert.NotNull(lote);
        Assert.Equal(15m, lote!.PesoMateriaPrimaKg);
        Assert.True(lote.PuedeEditarMateriaPrima);
        Assert.True(lote.PuedeEditarLote);
        Assert.True(lote.PuedeEliminarse);
        Assert.Empty(lote.MotivosNoEditarMateriaPrima);
        Assert.Empty(lote.MotivosNoEditarLote);
        Assert.Empty(lote.MotivosNoEliminarLote);
        Assert.Equal(15m, Assert.Single(lote.Consumos).PesoKg);

        var detalleCompra = await GetCompraAsync(client, compra.CompraCafeId);
        Assert.Equal(85m, detalleCompra.Inventario!.PesoDisponibleKg);
        Assert.Equal(15m, detalleCompra.Inventario.PesoConsumidoKg);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var movimientos = await db.MovimientosInventarioCompraCafe
            .AsNoTracking()
            .Where(x => x.LoteCafeId == loteId)
            .ToListAsync();
        Assert.Single(
            movimientos,
            x => x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote &&
                 !x.ConsumoVigente &&
                 x.PesoKg == 10m);
        Assert.Single(
            movimientos,
            x => x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote &&
                 x.ConsumoVigente &&
                 x.PesoKg == 15m);
        Assert.Single(
            movimientos,
            x => x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ReversaConsumo &&
                 x.PesoKg == 10m);
        Assert.Equal(
            1,
            await db.EdicionesConsumoLote.CountAsync(x => x.LoteCafeId == loteId));

        var costo = await db.CostosLote
            .AsNoTracking()
            .Include(x => x.DetallesMateriaPrima)
            .SingleAsync(x =>
                x.LoteCafeId == loteId &&
                x.ClaseCostoLote == ClaseCostoLote.MateriaPrima &&
                x.EstadoCosto == EstadoCosto.Activo);
        Assert.Equal(15m, costo.BaseCantidad);
        Assert.Equal(15m, Assert.Single(costo.DetallesMateriaPrima).PesoConsumidoKg);

        var venta = await db.Ventas
            .AsNoTracking()
            .SingleAsync(x => x.VentaId == ventaId);
        Assert.Equal(estadoEsperado, venta.Estado);
        var origenes = await db.MovimientosLoteCafe
            .AsNoTracking()
            .Where(x => x.LoteCafeExistencia!.LoteCafeId == loteId)
            .Select(x => x.OrigenMovimiento)
            .ToListAsync();
        Assert.Contains(OrigenMovimientoLoteCafe.ProduccionInicial, origenes);
        Assert.Contains(OrigenMovimientoLoteCafe.Venta, origenes);
        Assert.Contains(
            accion == "cancelar"
                ? OrigenMovimientoLoteCafe.CancelacionVenta
                : OrigenMovimientoLoteCafe.AnulacionVenta,
            origenes);
    }

    [Fact]
    public async Task Actualizar_LoteConMovimientos_Rechaza()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "edicion-movimientos@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            client,
            "LOTE-EDICION-MOVIMIENTOS",
            compra.TipoTuesteCafeId,
            [(compra.CompraCafeId, 10m)],
            [(catalogs.Presentacion250Id, catalogs.TipoGranoId, 10)]);
        var existencia = (await GetExistenciasAsync(client, loteId)).Single();
        var movimiento = await client.PostAsJsonAsync(
            $"/api/v1/inventario/lotes/{loteId}/movimientos",
            new
            {
                tipoMovimiento = (int)TipoMovimientoLoteCafe.AjustePositivo,
                presentacionCafeId = existencia.PresentacionCafeId,
                tipoCafeId = existencia.TipoCafeId,
                cantidadPaquetes = 1,
                observacion = "Ajuste posterior.",
            });
        Assert.Equal(HttpStatusCode.Created, movimiento.StatusCode);

        var lote = await GetLoteAsync(client, loteId);
        Assert.False(lote.PuedeEditarMateriaPrima);
        Assert.Contains(
            MotivosNoElegibilidadLoteCafe.MovimientoBloqueante,
            lote.MotivosNoEditarMateriaPrima);
        Assert.True(lote.PuedeEditarLote);
        Assert.False(lote.PuedeEliminarse);
        Assert.Contains(
            MotivosNoElegibilidadLoteCafe.MovimientoBloqueante,
            lote.MotivosNoEliminarLote);

        var response = await PutConsumosAsync(
            client,
            loteId,
            [(compra.CompraCafeId, 15m)],
            "No debe permitirse con movimientos.");
        await AssertValidationProblemAsync(response, "Lote");
    }

    [Fact]
    public async Task Actualizar_SinTrazabilidad_IndicaUsarRegularizacion()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "edicion-sin-trazabilidad@test.local");
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var historico = await factory.SeedLoteCafeHistoricoAsync("LOTE-EDICION-SIN-TRAZABILIDAD");

        var lote = await GetLoteAsync(client, historico.LoteCafeId);
        Assert.False(lote.PuedeEditarMateriaPrima);
        Assert.Contains(
            MotivosNoElegibilidadLoteCafe.SinTrazabilidad,
            lote.MotivosNoEditarMateriaPrima);

        var response = await PutConsumosAsync(
            client,
            historico.LoteCafeId,
            [(compra.CompraCafeId, 10m)],
            "Intento sin trazabilidad.");
        var problem = await AssertValidationProblemAsync(response, "Trazabilidad");
        Assert.Contains(
            problem.Errors["Trazabilidad"],
            x => x.Contains("regularización", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Actualizar_LoteAnteriorAlInicioDeCosteo_Rechaza()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "edicion-historico-costeo@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            client,
            "LOTE-EDICION-HISTORICO",
            compra.TipoTuesteCafeId,
            [(compra.CompraCafeId, 10m)],
            [(catalogs.Presentacion250Id, catalogs.TipoGranoId, 1)]);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var parametros = await db.ParametrosCosteo.SingleAsync();
            parametros.FechaInicioCosteo = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(1);
            await db.SaveChangesAsync();
        }

        var lote = await GetLoteAsync(client, loteId);
        Assert.False(lote.PuedeEditarMateriaPrima);
        Assert.Contains(
            MotivosNoElegibilidadLoteCafe.FechaAnteriorInicioCosteo,
            lote.MotivosNoEditarMateriaPrima);

        var response = await PutConsumosAsync(
            client,
            loteId,
            [(compra.CompraCafeId, 12m)],
            "Intento en lote histórico.");
        await AssertValidationProblemAsync(response, "Costeo");
    }

    [Fact]
    public async Task Actualizar_LoteEliminado_Devuelve404()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "edicion-eliminado@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            client,
            "LOTE-EDICION-ELIMINADO",
            compra.TipoTuesteCafeId,
            [(compra.CompraCafeId, 10m)],
            [(catalogs.Presentacion250Id, catalogs.TipoGranoId, 1)]);
        await factory.SetLoteCafeEstadoAsync(loteId, EstadoLoteCafe.Eliminado);

        var response = await PutConsumosAsync(
            client,
            loteId,
            [(compra.CompraCafeId, 12m)],
            "Intento en lote eliminado.");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Actualizar_SinPermiso_Devuelve401O403YConLosTresPermisosPermite()
    {
        var factory = Factory;
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var editarLotes = (
            ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes,
            ProyectoCafe.API.Auth.Permissions.Actions.Editar);
        var verCompras = (
            ProyectoCafe.API.Auth.Permissions.Modulos.ComprasCompras,
            ProyectoCafe.API.Auth.Permissions.Actions.Ver);
        var crearInventario = (
            ProyectoCafe.API.Auth.Permissions.Modulos.ComprasInventario,
            ProyectoCafe.API.Auth.Permissions.Actions.Crear);
        var verInventarioAnterior = (
            ProyectoCafe.API.Auth.Permissions.Modulos.ComprasInventario,
            ProyectoCafe.API.Auth.Permissions.Actions.Ver);

        int loteId;
        using (var setup = await CreateClientAsync(factory, "edicion-permisos-setup@test.local"))
        {
            loteId = await CreateLoteAsync(
                setup,
                "LOTE-EDICION-PERMISOS",
                compra.TipoTuesteCafeId,
                [(compra.CompraCafeId, 10m)],
                [(catalogs.Presentacion250Id, catalogs.TipoGranoId, 1)]);
        }

        using (var anonimo = factory.CreateClient())
        {
            var response = await PutConsumosAsync(
                anonimo,
                loteId,
                [(compra.CompraCafeId, 11m)],
                "Sin autenticación.");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        var casos = new (string Email, HttpStatusCode Esperado, (string Modulo, string Accion)[] Permisos)[]
        {
            ("edicion-solo-editar@test.local", HttpStatusCode.Forbidden, [editarLotes]),
            ("edicion-solo-ver-compras@test.local", HttpStatusCode.Forbidden, [verCompras]),
            ("edicion-solo-crear-inventario@test.local", HttpStatusCode.Forbidden, [crearInventario]),
            ("edicion-editar-ver-compras@test.local", HttpStatusCode.Forbidden, [editarLotes, verCompras]),
            ("edicion-editar-crear-inventario@test.local", HttpStatusCode.Forbidden, [editarLotes, crearInventario]),
            ("edicion-ver-compras-crear@test.local", HttpStatusCode.Forbidden, [verCompras, crearInventario]),
            ("edicion-ver-inventario-anterior@test.local", HttpStatusCode.Forbidden, [editarLotes, verInventarioAnterior]),
            ("edicion-ver-inventario-anterior-crear@test.local", HttpStatusCode.Forbidden, [editarLotes, verInventarioAnterior, crearInventario]),
            ("edicion-permisos-ok@test.local", HttpStatusCode.OK, [editarLotes, verCompras, crearInventario]),
        };

        foreach (var caso in casos)
        {
            await factory.SeedUserWithPermissionsAsync(caso.Email, caso.Permisos);
            using var client = await factory.CreateAuthenticatedClientAsync(caso.Email);
            var response = await PutConsumosAsync(
                client,
                loteId,
                [(compra.CompraCafeId, 11m)],
                $"Prueba de permisos para {caso.Email}.");
            Assert.Equal(caso.Esperado, response.StatusCode);
        }
    }

    [Fact]
    public async Task Actualizar_ConflictoDeConcurrencia_Devuelve409()
    {
        var toggle = new ToggleConcurrency();
        await using var factory = new ProyectoCafeApiFactory(
            configureServices: services =>
            {
                services.AddSingleton(toggle);
                var descriptor = services.Last(x => x.ServiceType == typeof(IUnitOfWork));
                services.Remove(descriptor);
                services.AddScoped<IUnitOfWork>(sp => new ToggleUnitOfWork(
                    new UnitOfWork(sp.GetRequiredService<ProyectoCafeDbContext>()),
                    toggle));
            });
        using var client = await CreateClientAsync(factory, "edicion-conflicto@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            client,
            "LOTE-EDICION-CONFLICTO",
            compra.TipoTuesteCafeId,
            [(compra.CompraCafeId, 10m)],
            [(catalogs.Presentacion250Id, catalogs.TipoGranoId, 1)]);

        toggle.Fail = true;
        var response = await PutConsumosAsync(
            client,
            loteId,
            [(compra.CompraCafeId, 12m)],
            "Conflicto de concurrencia simulado.");
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    private static async Task<HttpClient> CreateClientAsync(
        ProyectoCafeApiFactory factory,
        string email)
    {
        await factory.SeedUserWithPermissionsAsync(email, Permissions);
        return await factory.CreateAuthenticatedClientAsync(email);
    }

    private static Task<HttpResponseMessage> PutConsumosAsync(
        HttpClient client,
        int loteCafeId,
        IReadOnlyList<(int CompraCafeId, decimal PesoKg)> consumos,
        string? observacion) =>
        client.PutAsJsonAsync(
            $"/api/v1/inventario/lotes/{loteCafeId}/consumos",
            new
            {
                consumos = consumos.Select(x => new
                {
                    compraCafeId = x.CompraCafeId,
                    pesoKg = x.PesoKg,
                }),
                observacion,
            });

    private static async Task<int> CreateLoteAsync(
        HttpClient client,
        string codigoLote,
        int tipoTuesteCafeId,
        IReadOnlyList<(int CompraCafeId, decimal PesoKg)> consumos,
        IReadOnlyList<(int PresentacionCafeId, int TipoCafeId, int CantidadPaquetes)> ingresos)
    {
        var response = await client.PostAsJsonAsync(
            "/api/v1/inventario/lotes",
            new
            {
                codigoLote,
                fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
                observacion = "Lote de prueba de edición.",
                tipoTuesteCafeId,
                consumos = consumos.Select(x => new
                {
                    compraCafeId = x.CompraCafeId,
                    pesoKg = x.PesoKg,
                }),
                ingresos = ingresos.Select(x => new
                {
                    presentacionCafeId = x.PresentacionCafeId,
                    tipoCafeId = x.TipoCafeId,
                    cantidadPaquetes = x.CantidadPaquetes,
                }),
            });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, int>>();
        Assert.NotNull(body);
        return body!["loteCafeId"];
    }

    private static async Task<LoteCafeDetalleDto> GetLoteAsync(
        HttpClient client,
        int loteCafeId)
    {
        var lote = await client.GetFromJsonAsync<LoteCafeDetalleDto>(
            $"/api/v1/inventario/lotes/{loteCafeId}");
        Assert.NotNull(lote);
        return lote!;
    }

    private static async Task<CompraCafeDetalleDto> GetCompraAsync(
        HttpClient client,
        int compraCafeId)
    {
        var compra = await client.GetFromJsonAsync<CompraCafeDetalleDto>(
            $"/api/v1/compras/compras/{compraCafeId}");
        Assert.NotNull(compra);
        return compra!;
    }

    private static async Task<ExistenciaCafeDto[]> GetExistenciasAsync(
        HttpClient client,
        int loteCafeId)
    {
        var existencias = await client.GetFromJsonAsync<ExistenciaCafeDto[]>(
            $"/api/v1/inventario/lotes/{loteCafeId}/existencias");
        Assert.NotNull(existencias);
        return existencias!;
    }

    private static async Task<int> CreatePrecioAsync(
        HttpClient client,
        int presentacionCafeId)
    {
        var response = await client.PostAsJsonAsync(
            "/api/v1/ventas/precios",
            new
            {
                nombre = $"Tarifa {presentacionCafeId}",
                presentacionCafeId,
                precio = 25_000m,
            });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, int>>();
        Assert.NotNull(body);
        return body!["precioVentaId"];
    }

    private static async Task<int> CreateVentaAsync(
        HttpClient client,
        int loteCafeId,
        int presentacionCafeId,
        int tipoCafeId,
        int precioVentaId)
    {
        var response = await client.PostAsJsonAsync(
            "/api/v1/ventas/ventas",
            new
            {
                detalles = new[]
                {
                    new
                    {
                        loteCafeId,
                        presentacionCafeId,
                        tipoCafeId,
                        precioVentaId,
                        cantidadPaquetes = 1,
                    },
                },
            });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, int>>();
        Assert.NotNull(body);
        return body!["ventaId"];
    }

    private static async Task<ValidationProblemDetails> AssertValidationProblemAsync(
        HttpResponseMessage response,
        string expectedErrorKey)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(
            problem!.Errors.ContainsKey(expectedErrorKey),
            $"Se esperaba el error '{expectedErrorKey}'. Errores: {string.Join(", ", problem.Errors.Keys)}");
        return problem;
    }

    private sealed class ToggleConcurrency
    {
        public bool Fail { get; set; }
    }

    private sealed class ToggleUnitOfWork(
        IUnitOfWork inner,
        ToggleConcurrency toggle) : IUnitOfWork
    {
        public Task SaveChangesAsync(CancellationToken ct) =>
            toggle.Fail
                ? Task.FromException(new ConcurrencyConflictException("Conflicto simulado."))
                : inner.SaveChangesAsync(ct);

        public Task<TResult> ExecuteInTransactionAsync<TResult>(
            Func<CancellationToken, Task<TResult>> operation,
            CancellationToken ct) =>
            inner.ExecuteInTransactionAsync(operation, ct);
    }
}
