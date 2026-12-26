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
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Infrastructure.Repositories;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Edición de materia prima de un lote ya creado desde el endpoint HTTP:
/// elegibilidad, validaciones, inventario, ledger versionado, auditoría y costos.
/// </summary>
public sealed class LoteCafeEdicionConsumoEndpointTests
{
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
        (ProyectoCafe.API.Auth.Permissions.Modulos.VentasPrecios, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.VentasPrecios, ProyectoCafe.API.Auth.Permissions.Actions.Crear),
    ];

    [Fact]
    public async Task Actualizar_Exitoso_CambioKg_ActualizaInventarioLedgerAuditoriaYCostos()
    {
        await using var factory = new ProyectoCafeApiFactory();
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
        await using var factory = new ProyectoCafeApiFactory();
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
        await using var factory = new ProyectoCafeApiFactory();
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
        await using var factory = new ProyectoCafeApiFactory();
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
        await using var factory = new ProyectoCafeApiFactory();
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
    public async Task Actualizar_LoteConVentas_RechazaYNoModificaConsumos()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateClientAsync(factory, "edicion-ventas@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            client,
            "LOTE-EDICION-VENTAS",
            compra.TipoTuesteCafeId,
            [(compra.CompraCafeId, 10m)],
            [(catalogs.Presentacion250Id, catalogs.TipoGranoId, 20)]);
        var existencia = (await GetExistenciasAsync(client, loteId)).Single();
        var precioId = await CreatePrecioAsync(client, existencia.PresentacionCafeId);
        var venta = await client.PostAsJsonAsync(
            "/api/v1/ventas/ventas",
            new
            {
                detalles = new[]
                {
                    new
                    {
                        loteCafeId = loteId,
                        presentacionCafeId = existencia.PresentacionCafeId,
                        tipoCafeId = existencia.TipoCafeId,
                        precioVentaId = precioId,
                        cantidadPaquetes = 1,
                    },
                },
            });
        Assert.Equal(HttpStatusCode.Created, venta.StatusCode);

        var lote = await GetLoteAsync(client, loteId);
        Assert.False(lote.PuedeEditarMateriaPrima);

        var response = await PutConsumosAsync(
            client,
            loteId,
            [(compra.CompraCafeId, 15m)],
            "No debe permitirse con ventas.");
        await AssertValidationProblemAsync(response, "Lote");

        var detalleCompra = await GetCompraAsync(client, compra.CompraCafeId);
        Assert.Equal(90m, detalleCompra.Inventario!.PesoDisponibleKg);
        Assert.Equal(10m, detalleCompra.Inventario.PesoConsumidoKg);
    }

    [Fact]
    public async Task Actualizar_LoteConMovimientos_Rechaza()
    {
        await using var factory = new ProyectoCafeApiFactory();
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
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateClientAsync(factory, "edicion-sin-trazabilidad@test.local");
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var historico = await factory.SeedLoteCafeHistoricoAsync("LOTE-EDICION-SIN-TRAZABILIDAD");

        var lote = await GetLoteAsync(client, historico.LoteCafeId);
        Assert.False(lote.PuedeEditarMateriaPrima);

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
        await using var factory = new ProyectoCafeApiFactory();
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
            parametros.FechaInicioCosteo = DateTime.UtcNow.Date.AddDays(1);
            await db.SaveChangesAsync();
        }

        var lote = await GetLoteAsync(client, loteId);
        Assert.False(lote.PuedeEditarMateriaPrima);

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
        await using var factory = new ProyectoCafeApiFactory();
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
    public async Task Actualizar_SinPermiso_Devuelve403YConVerOCrearPermite()
    {
        await using var factory = new ProyectoCafeApiFactory();
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);

        await factory.SeedUserWithPermissionsAsync(
            "edicion-solo-editar@test.local",
            (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Editar));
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

        using (var soloEditar = await factory.CreateAuthenticatedClientAsync("edicion-solo-editar@test.local"))
        {
            var response = await PutConsumosAsync(
                soloEditar,
                loteId,
                [(compra.CompraCafeId, 11m)],
                "Sin permiso de compras inventario.");
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        await factory.SeedUserWithPermissionsAsync(
            "edicion-solo-ver-inventario@test.local",
            (ProyectoCafe.API.Auth.Permissions.Modulos.ComprasInventario, ProyectoCafe.API.Auth.Permissions.Actions.Ver));
        using (var soloVer = await factory.CreateAuthenticatedClientAsync("edicion-solo-ver-inventario@test.local"))
        {
            var response = await PutConsumosAsync(
                soloVer,
                loteId,
                [(compra.CompraCafeId, 11m)],
                "Sin permiso de lotes.");
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        await factory.SeedUserWithPermissionsAsync(
            "edicion-editar-ver@test.local",
            (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Editar),
            (ProyectoCafe.API.Auth.Permissions.Modulos.ComprasInventario, ProyectoCafe.API.Auth.Permissions.Actions.Ver));
        using (var permitidoVer = await factory.CreateAuthenticatedClientAsync("edicion-editar-ver@test.local"))
        {
            var response = await PutConsumosAsync(
                permitidoVer,
                loteId,
                [(compra.CompraCafeId, 11m)],
                "Permitido con ver inventario.");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        await factory.SeedUserWithPermissionsAsync(
            "edicion-editar-crear@test.local",
            (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Editar),
            (ProyectoCafe.API.Auth.Permissions.Modulos.ComprasInventario, ProyectoCafe.API.Auth.Permissions.Actions.Crear));
        using (var permitidoCrear = await factory.CreateAuthenticatedClientAsync("edicion-editar-crear@test.local"))
        {
            var response = await PutConsumosAsync(
                permitidoCrear,
                loteId,
                [(compra.CompraCafeId, 12m)],
                "Permitido con crear inventario.");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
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
                fechaProduccion = DateTime.UtcNow.AddDays(-1),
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
