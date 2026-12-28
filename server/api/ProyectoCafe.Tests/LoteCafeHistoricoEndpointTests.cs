using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Application.DTOs.Inventario;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Bloqueo, regularización y eliminación con reversa de lotes históricos de
/// café terminado.
/// </summary>
public sealed class LoteCafeHistoricoEndpointTests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    public LoteCafeHistoricoEndpointTests(ProyectoCafeApiFactory factory) : base(factory)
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
        (ProyectoCafe.API.Auth.Permissions.Modulos.ComprasInventario, ProyectoCafe.API.Auth.Permissions.Actions.Crear),
        (ProyectoCafe.API.Auth.Permissions.Modulos.ComprasCompras, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.VentasVentas, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.VentasVentas, ProyectoCafe.API.Auth.Permissions.Actions.Crear),
        (ProyectoCafe.API.Auth.Permissions.Modulos.VentasPrecios, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.VentasPrecios, ProyectoCafe.API.Auth.Permissions.Actions.Crear),
    ];

    [Fact]
    public async Task Historico_BloqueaMovimientoYVenta()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "historico-bloqueo@test.local");
        var historico = await factory.SeedLoteCafeHistoricoAsync("LOTE-HIST-BLOQUEO");

        var movimiento = await RegisterMovementAsync(
            client,
            historico.LoteCafeId,
            TipoMovimientoLoteCafe.Ingreso,
            historico.PresentacionCafeId,
            historico.TipoCafeId,
            1);
        await AssertValidationProblemAsync(movimiento, "Trazabilidad");

        var precioId = await CreatePrecioAsync(client, historico.PresentacionCafeId);
        var venta = await PostVentaAsync(
            client,
            historico.LoteCafeId,
            historico.PresentacionCafeId,
            historico.TipoCafeId,
            precioId,
            1);
        await AssertValidationProblemAsync(venta, nameof(CreateVentaDetalleRequest.LoteCafeId));

        var lote = await GetLoteAsync(client, historico.LoteCafeId);
        Assert.False(lote.TrazabilidadCompleta);
        Assert.Null(lote.PesoMateriaPrimaKg);
        Assert.True(lote.PuedeEliminarse);

        var movimientos = await GetMovimientosAsync(client, historico.LoteCafeId);
        Assert.Single(movimientos);
        Assert.Equal(TipoMovimientoLoteCafe.Ingreso, movimientos[0].TipoMovimiento);

        var ventas = await client.GetFromJsonAsync<VentaDto[]>("/api/v1/ventas/ventas");
        Assert.NotNull(ventas);
        Assert.Empty(ventas!);
    }

    [Fact]
    public async Task Regularizar_Exitoso_DescuentaSaldoYDesbloquea()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "historico-regulariza@test.local");
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var historico = await factory.SeedLoteCafeHistoricoAsync("LOTE-HIST-REGULARIZA");

        var response = await PostRegularizarAsync(
            client,
            historico.LoteCafeId,
            [(compra.CompraCafeId, 30m)]);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var lote = await response.Content.ReadFromJsonAsync<LoteCafeDetalleDto>();
        Assert.NotNull(lote);
        Assert.True(lote!.TrazabilidadCompleta);
        Assert.Equal(30m, lote.PesoMateriaPrimaKg);
        Assert.NotNull(lote.PesoProducidoKg);
        Assert.NotNull(lote.TrazabilidadRegularizadaEn);
        Assert.NotNull(lote.RegularizadoPorUsuarioId);
        Assert.True(lote.PuedeEliminarse);
        var consumo = Assert.Single(lote.Consumos);
        Assert.Equal(compra.CompraCafeId, consumo.CompraCafeId);
        Assert.Equal(30m, consumo.PesoKg);

        var compraDetalle = await GetCompraAsync(client, compra.CompraCafeId);
        Assert.Equal(70m, compraDetalle.Inventario!.PesoDisponibleKg);
        Assert.Equal(30m, compraDetalle.Inventario.PesoConsumidoKg);

        var precioId = await CreatePrecioAsync(client, historico.PresentacionCafeId);
        var venta = await PostVentaAsync(
            client,
            historico.LoteCafeId,
            historico.PresentacionCafeId,
            historico.TipoCafeId,
            precioId,
            1);
        Assert.Equal(HttpStatusCode.Created, venta.StatusCode);
    }

    [Fact]
    public async Task Regularizar_IgnoraConsumoNoVigenteExistente()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "historico-regulariza-no-vigente@test.local");
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var historico = await factory.SeedLoteCafeHistoricoAsync("LOTE-HIST-NO-VIGENTE");

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var now = DateTime.UtcNow;
            db.MovimientosInventarioCompraCafe.Add(new MovimientoInventarioCompraCafe
            {
                CompraCafeId = compra.CompraCafeId,
                LoteCafeId = historico.LoteCafeId,
                TipoMovimiento = TipoMovimientoInventarioCompraCafe.ConsumoLote,
                PesoKg = 10m,
                FechaMovimiento = now,
                Referencia = "CONSUMO-REEMPLAZADO",
                ConsumoVigente = false,
                CreadoEn = now,
            });
            await db.SaveChangesAsync();
        }

        var response = await PostRegularizarAsync(
            client,
            historico.LoteCafeId,
            [(compra.CompraCafeId, 25m)]);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var lote = await response.Content.ReadFromJsonAsync<LoteCafeDetalleDto>();
        Assert.NotNull(lote);
        Assert.True(lote!.TrazabilidadCompleta);
        Assert.Equal(25m, lote.PesoMateriaPrimaKg);
        var consumo = Assert.Single(lote.Consumos);
        Assert.Equal(25m, consumo.PesoKg);

        var compraDetalle = await GetCompraAsync(client, compra.CompraCafeId);
        Assert.Equal(75m, compraDetalle.Inventario!.PesoDisponibleKg);
        Assert.Equal(25m, compraDetalle.Inventario.PesoConsumidoKg);
    }

    [Fact]
    public async Task Regularizar_FallaPorSaldo_MantieneBloqueado()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "historico-saldo@test.local");
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 10m);
        var historico = await factory.SeedLoteCafeHistoricoAsync("LOTE-HIST-SIN-SALDO");

        var response = await PostRegularizarAsync(
            client,
            historico.LoteCafeId,
            [(compra.CompraCafeId, 11m)]);
        await AssertValidationProblemAsync(
            response,
            nameof(RegularizarTrazabilidadLoteCafeRequest.Consumos));

        var lote = await GetLoteAsync(client, historico.LoteCafeId);
        Assert.False(lote.TrazabilidadCompleta);
        Assert.Null(lote.PesoMateriaPrimaKg);

        var compraDetalle = await GetCompraAsync(client, compra.CompraCafeId);
        Assert.Equal(10m, compraDetalle.Inventario!.PesoDisponibleKg);
        Assert.Equal(0m, compraDetalle.Inventario.PesoConsumidoKg);
        Assert.DoesNotContain(
            compraDetalle.MovimientosInventario,
            x => x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote);
    }

    [Fact]
    public async Task Eliminar_Elegible_RevierteSaldoYConservaHistorial()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "historico-elimina@test.local");
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var loteId = await CreateLoteAsync(
            client,
            "LOTE-HIST-ELIMINA",
            compra,
            30m,
            catalogs.Presentacion250Id,
            catalogs.TipoGranoId);

        var lote = await GetLoteAsync(client, loteId);
        Assert.True(lote.PuedeEliminarse);

        var delete = await client.DeleteAsync($"/api/v1/inventario/lotes/{loteId}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var get = await client.GetAsync($"/api/v1/inventario/lotes/{loteId}");
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var persistido = await db.LotesCafeTerminado
                .AsNoTracking()
                .SingleAsync(x => x.LoteCafeId == loteId);
            Assert.Equal(EstadoLoteCafe.Eliminado, persistido.Estado);
            Assert.NotNull(persistido.PesoMateriaPrimaKg);
        }

        var compraDetalle = await GetCompraAsync(client, compra.CompraCafeId);
        Assert.Equal(100m, compraDetalle.Inventario!.PesoDisponibleKg);
        Assert.Equal(0m, compraDetalle.Inventario.PesoConsumidoKg);
        Assert.Contains(
            compraDetalle.MovimientosInventario,
            x => x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote);
        Assert.Contains(
            compraDetalle.MovimientosInventario,
            x => x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ReversaConsumo &&
                 x.PesoKg == 30m);
    }

    [Fact]
    public async Task Eliminar_RechazaConVenta()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "historico-venta@test.local");
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var loteId = await CreateLoteAsync(
            client,
            "LOTE-HIST-VENTA",
            compra,
            10m,
            catalogs.Presentacion250Id,
            catalogs.TipoGranoId);
        var lote = await GetLoteAsync(client, loteId);
        var existencia = (await GetExistenciasAsync(client, loteId)).Single();

        var precioId = await CreatePrecioAsync(client, existencia.PresentacionCafeId);
        var venta = await PostVentaAsync(
            client,
            loteId,
            existencia.PresentacionCafeId,
            existencia.TipoCafeId,
            precioId,
            1);
        Assert.Equal(HttpStatusCode.Created, venta.StatusCode);

        var delete = await client.DeleteAsync($"/api/v1/inventario/lotes/{loteId}");
        await AssertValidationProblemAsync(delete, "Lote");

        var despues = await GetLoteAsync(client, loteId);
        Assert.False(despues.PuedeEliminarse);

        var compraDetalle = await GetCompraAsync(client, compra.CompraCafeId);
        Assert.Equal(90m, compraDetalle.Inventario!.PesoDisponibleKg);
        Assert.Equal(10m, compraDetalle.Inventario.PesoConsumidoKg);
    }

    [Fact]
    public async Task Eliminar_RechazaConAjuste()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "historico-ajuste@test.local");
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var loteId = await CreateLoteAsync(
            client,
            "LOTE-HIST-AJUSTE",
            compra,
            10m,
            catalogs.Presentacion250Id,
            catalogs.TipoGranoId);
        var existencia = (await GetExistenciasAsync(client, loteId)).Single();

        var ajuste = await RegisterMovementAsync(
            client,
            loteId,
            TipoMovimientoLoteCafe.AjustePositivo,
            existencia.PresentacionCafeId,
            existencia.TipoCafeId,
            1,
            observacion: "Ajuste posterior a la producción.");
        Assert.Equal(HttpStatusCode.Created, ajuste.StatusCode);

        var delete = await client.DeleteAsync($"/api/v1/inventario/lotes/{loteId}");
        await AssertValidationProblemAsync(delete, "Lote");

        var despues = await GetLoteAsync(client, loteId);
        Assert.False(despues.PuedeEliminarse);
    }

    [Fact]
    public async Task Regularizar_ExigeEditarLotesYCrearInventarioSinPermisoVerAnterior()
    {
        var factory = Factory;
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var historico = await factory.SeedLoteCafeHistoricoAsync("LOTE-HIST-PERMISOS");

        await factory.SeedUserWithPermissionsAsync(
            "historico-solo-editar@test.local",
            (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes,
                ProyectoCafe.API.Auth.Permissions.Actions.Editar));
        using (var soloEditar = await factory.CreateAuthenticatedClientAsync("historico-solo-editar@test.local"))
        {
            var response = await PostRegularizarAsync(
                soloEditar,
                historico.LoteCafeId,
                [(compra.CompraCafeId, 10m)]);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        await factory.SeedUserWithPermissionsAsync(
            "historico-solo-crear@test.local",
            (ProyectoCafe.API.Auth.Permissions.Modulos.ComprasInventario,
                ProyectoCafe.API.Auth.Permissions.Actions.Crear));
        using (var soloCrear = await factory.CreateAuthenticatedClientAsync("historico-solo-crear@test.local"))
        {
            var response = await PostRegularizarAsync(
                soloCrear,
                historico.LoteCafeId,
                [(compra.CompraCafeId, 10m)]);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        await factory.SeedUserWithPermissionsAsync(
            "historico-permisos-ok@test.local",
            (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes,
                ProyectoCafe.API.Auth.Permissions.Actions.Editar),
            (ProyectoCafe.API.Auth.Permissions.Modulos.ComprasInventario,
                ProyectoCafe.API.Auth.Permissions.Actions.Crear));
        using var permitido = await factory.CreateAuthenticatedClientAsync("historico-permisos-ok@test.local");
        var allowed = await PostRegularizarAsync(
            permitido,
            historico.LoteCafeId,
            [(compra.CompraCafeId, 10m)]);
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
    }

    [Fact]
    public async Task Regularizar_NoAlteraVentasHistoricas()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "historico-ventas@test.local");
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var historico = await factory.SeedLoteCafeHistoricoAsync("LOTE-HIST-VENTA-PREVIA");
        var fechaVenta = ProyectoCafe.Application.Common.BusinessTime
            .ToBusinessDate(DateTime.UtcNow)
            .AddDays(-5)
            .ToUtcStartOfBusinessDay();

        int movimientoVentaId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var existencia = await db.LotesCafeExistencias
                .SingleAsync(x => x.LoteCafeId == historico.LoteCafeId);

            var movimientoVenta = new MovimientoLoteCafe
            {
                LoteCafeExistenciaId = existencia.LoteCafeExistenciaId,
                TipoMovimiento = TipoMovimientoLoteCafe.Salida,
                OrigenMovimiento = OrigenMovimientoLoteCafe.Venta,
                CantidadPaquetes = 2,
                PesoNetoKg = 0.5m,
                FechaMovimiento = fechaVenta,
                Referencia = "VENTA-99",
                Observacion = "Venta histórica previa al bloqueo.",
                CreadoEn = fechaVenta,
            };
            db.MovimientosLoteCafe.Add(movimientoVenta);
            await db.SaveChangesAsync();
            movimientoVentaId = movimientoVenta.MovimientoLoteCafeId;
        }

        var response = await PostRegularizarAsync(
            client,
            historico.LoteCafeId,
            [(compra.CompraCafeId, 30m)]);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var movimiento = await db.MovimientosLoteCafe
                .AsNoTracking()
                .SingleAsync(x => x.MovimientoLoteCafeId == movimientoVentaId);
            Assert.Equal(OrigenMovimientoLoteCafe.Venta, movimiento.OrigenMovimiento);
            Assert.Equal("VENTA-99", movimiento.Referencia);
            Assert.Equal(2, movimiento.CantidadPaquetes);
            Assert.Equal(0.5m, movimiento.PesoNetoKg);
            Assert.Equal(fechaVenta, movimiento.FechaMovimiento);
            Assert.Equal(
                2,
                await db.MovimientosLoteCafe
                    .AsNoTracking()
                    .CountAsync(x => x.LoteCafeExistencia!.LoteCafeId == historico.LoteCafeId));
        }

        var delete = await client.DeleteAsync(
            $"/api/v1/inventario/lotes/{historico.LoteCafeId}");
        await AssertValidationProblemAsync(delete, "Lote");
    }

    private static async Task<HttpClient> CreateClientAsync(
        ProyectoCafeApiFactory factory,
        string email)
    {
        await factory.SeedUserWithPermissionsAsync(email, Permissions);
        return await factory.CreateAuthenticatedClientAsync(email);
    }

    private static Task<HttpResponseMessage> PostRegularizarAsync(
        HttpClient client,
        int loteCafeId,
        IReadOnlyList<(int CompraCafeId, decimal PesoKg)> consumos) =>
        client.PostAsJsonAsync(
            $"/api/v1/inventario/lotes/{loteCafeId}/regularizar-trazabilidad",
            new
            {
                consumos = consumos.Select(x => new
                {
                    compraCafeId = x.CompraCafeId,
                    pesoKg = x.PesoKg,
                }),
            });

    private static Task<HttpResponseMessage> RegisterMovementAsync(
        HttpClient client,
        int loteCafeId,
        TipoMovimientoLoteCafe tipoMovimiento,
        int presentacionCafeId,
        int tipoCafeId,
        int cantidadPaquetes,
        string? observacion = null) =>
        client.PostAsJsonAsync(
            $"/api/v1/inventario/lotes/{loteCafeId}/movimientos",
            new
            {
                tipoMovimiento = (int)tipoMovimiento,
                presentacionCafeId,
                tipoCafeId,
                cantidadPaquetes,
                observacion,
            });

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

    private static Task<HttpResponseMessage> PostVentaAsync(
        HttpClient client,
        int loteCafeId,
        int presentacionCafeId,
        int tipoCafeId,
        int precioVentaId,
        int cantidadPaquetes) =>
        client.PostAsJsonAsync(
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
                        cantidadPaquetes,
                    },
                },
            });

    private static async Task<int> CreateLoteAsync(
        HttpClient client,
        string codigoLote,
        (int CompraCafeId, int VariedadCafeId, int TipoTuesteCafeId, int TipoCompraCafeId) compra,
        decimal pesoKg,
        int presentacionCafeId,
        int tipoCafeId)
    {
        var response = await client.PostAsJsonAsync(
            "/api/v1/inventario/lotes",
            new
            {
                codigoLote,
                fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
                observacion = "Lote de prueba de eliminación.",
                tipoTuesteCafeId = compra.TipoTuesteCafeId,
                consumos = new[]
                {
                    new { compraCafeId = compra.CompraCafeId, pesoKg },
                },
                ingresos = new[]
                {
                    new
                    {
                        presentacionCafeId,
                        tipoCafeId,
                        cantidadPaquetes = 1,
                    },
                },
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

    private static async Task<MovimientoCafeDto[]> GetMovimientosAsync(
        HttpClient client,
        int loteCafeId)
    {
        var movimientos = await client.GetFromJsonAsync<MovimientoCafeDto[]>(
            $"/api/v1/inventario/lotes/{loteCafeId}/movimientos");
        Assert.NotNull(movimientos);
        return movimientos!;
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

    private static async Task<CompraCafeDetalleDto> GetCompraAsync(
        HttpClient client,
        int compraCafeId)
    {
        var compra = await client.GetFromJsonAsync<CompraCafeDetalleDto>(
            $"/api/v1/compras/compras/{compraCafeId}");
        Assert.NotNull(compra);
        return compra!;
    }

    private static async Task AssertValidationProblemAsync(
        HttpResponseMessage response,
        string expectedErrorKey)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(
            problem!.Errors.ContainsKey(expectedErrorKey),
            $"Se esperaba el error '{expectedErrorKey}'. Errores: {string.Join(", ", problem.Errors.Keys)}");
    }
}
