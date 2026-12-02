using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Application.DTOs.Inventario;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Pruebas del consumo transaccional de materia prima al crear un lote de café
/// tostado: consumos parciales, mezcla, saldo insuficiente y rendimiento.
/// </summary>
public sealed class LoteCafeTrazabilidadEndpointTests
{
    private static readonly (string Modulo, string Accion)[] Permissions =
    [
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Crear),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioPresentaciones, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioTiposCafe, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioTiposTueste, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.ComprasCompras, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
    ];

    [Fact]
    public async Task ConsumoParcial_DescuentaSaldoYCalculaRendimiento()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateClientAsync(factory, "trazabilidad-parcial@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);

        var loteId = await CreateLoteAsync(
            client,
            "LOTE-PARCIAL",
            compra.TipoTuesteCafeId,
            [(compra.CompraCafeId, 30m)],
            [(catalogs.Presentacion250Id, catalogs.TipoGranoId, 100)]);

        var lote = await GetLoteAsync(client, loteId);
        Assert.False(lote.EsMezcla);
        Assert.Equal(compra.VariedadCafeId, lote.VariedadCafeId);
        Assert.Equal(compra.TipoCompraCafeId, lote.TipoCompraCafeId);
        Assert.Equal(30m, lote.PesoMateriaPrimaKg);
        Assert.Equal(25m, lote.PesoProducidoKg);
        Assert.Equal(83.33m, lote.RendimientoPorcentaje);
        Assert.True(lote.TrazabilidadCompleta);
        var consumo = Assert.Single(lote.Consumos);
        Assert.Equal(compra.CompraCafeId, consumo.CompraCafeId);
        Assert.Equal(30m, consumo.PesoKg);
        Assert.Single(lote.Variedades);
        Assert.Single(lote.TiposCompra);
        Assert.Equal(100, lote.TotalPaquetes);
        Assert.Equal(25m, lote.TotalPesoNetoKg);

        var detalleCompra = await GetCompraAsync(client, compra.CompraCafeId);
        Assert.Equal(70m, detalleCompra.Inventario!.PesoDisponibleKg);
        Assert.Equal(30m, detalleCompra.Inventario.PesoConsumidoKg);
        var consumoCompra = Assert.Single(detalleCompra.ConsumosLote);
        Assert.Equal(loteId, consumoCompra.LoteCafeId);
        Assert.Equal("LOTE-PARCIAL", consumoCompra.CodigoLote);
    }

    [Fact]
    public async Task VariasCompras_MarcanMezclaYConservanListas()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateClientAsync(factory, "trazabilidad-mezcla@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra1 = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var compra2 = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);

        var loteId = await CreateLoteAsync(
            client,
            "LOTE-MEZCLA",
            compra1.TipoTuesteCafeId,
            [(compra1.CompraCafeId, 10m), (compra2.CompraCafeId, 15m)],
            [(catalogs.Presentacion250Id, catalogs.TipoGranoId, 20)]);

        var lote = await GetLoteAsync(client, loteId);
        Assert.True(lote.EsMezcla);
        Assert.Null(lote.VariedadCafeId);
        Assert.Null(lote.TipoCompraCafeId);
        Assert.Equal(25m, lote.PesoMateriaPrimaKg);
        Assert.Equal(5m, lote.PesoProducidoKg);
        Assert.Equal(20m, lote.RendimientoPorcentaje);
        Assert.Equal(2, lote.Consumos.Count);
        Assert.Equal(2, lote.Variedades.Count);
        Assert.Equal(2, lote.TiposCompra.Count);

        var detalle1 = await GetCompraAsync(client, compra1.CompraCafeId);
        var detalle2 = await GetCompraAsync(client, compra2.CompraCafeId);
        Assert.Equal(90m, detalle1.Inventario!.PesoDisponibleKg);
        Assert.Equal(85m, detalle2.Inventario!.PesoDisponibleKg);
    }

    [Fact]
    public async Task SaldoInsuficiente_NoCreaLoteNiConsume()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateClientAsync(factory, "trazabilidad-saldo@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 10m);

        var response = await PostLoteAsync(
            client,
            new
            {
                codigoLote = "LOTE-SIN-SALDO",
                fechaProduccion = DateTime.UtcNow.AddDays(-1),
                observacion = "Consumo mayor al saldo",
                tipoTuesteCafeId = compra.TipoTuesteCafeId,
                consumos = new[] { new { compraCafeId = compra.CompraCafeId, pesoKg = 11m } },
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

        var problem = await AssertValidationProblemAsync(
            response,
            nameof(CreateLoteCafeRequest.Consumos));
        Assert.Contains(
            problem.Errors[nameof(CreateLoteCafeRequest.Consumos)],
            message => message.Contains(
                "No hay materia prima suficiente para realizar la producción.",
                StringComparison.Ordinal));
        var lotes = await client.GetFromJsonAsync<LoteCafeResumenDto[]>("/api/v1/inventario/lotes");
        Assert.NotNull(lotes);
        Assert.Empty(lotes!);

        var detalleCompra = await GetCompraAsync(client, compra.CompraCafeId);
        Assert.Equal(10m, detalleCompra.Inventario!.PesoDisponibleKg);
        Assert.Equal(0m, detalleCompra.Inventario.PesoConsumidoKg);
        Assert.DoesNotContain(
            detalleCompra.MovimientosInventario,
            x => x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote);
    }

    [Fact]
    public async Task SinInventarioMateriaPrima_NoCreaLoteYDevuelveMensajeClaro()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateClientAsync(factory, "trazabilidad-sin-inventario@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 10m);

        var response = await PostLoteAsync(
            client,
            new
            {
                codigoLote = "LOTE-SIN-INVENTARIO",
                fechaProduccion = DateTime.UtcNow.AddDays(-1),
                observacion = "Compra sin inventario de materia prima",
                tipoTuesteCafeId = compra.TipoTuesteCafeId,
                consumos = new[]
                {
                    new { compraCafeId = int.MaxValue, pesoKg = 1m },
                },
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

        var problem = await AssertValidationProblemAsync(
            response,
            nameof(CreateLoteCafeRequest.Consumos));
        Assert.Contains(
            problem.Errors[nameof(CreateLoteCafeRequest.Consumos)],
            message => message.Contains(
                "No hay materia prima suficiente para realizar la producción.",
                StringComparison.Ordinal));

        var lotes = await client.GetFromJsonAsync<LoteCafeResumenDto[]>("/api/v1/inventario/lotes");
        Assert.NotNull(lotes);
        Assert.Empty(lotes!);
    }

    [Fact]
    public async Task CompraRepetida_NoCreaLoteNiConsume()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateClientAsync(factory, "trazabilidad-repetida@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);

        var response = await PostLoteAsync(
            client,
            new
            {
                codigoLote = "LOTE-COMPRA-REPETIDA",
                fechaProduccion = DateTime.UtcNow.AddDays(-1),
                observacion = "Compra repetida",
                tipoTuesteCafeId = compra.TipoTuesteCafeId,
                consumos = new[]
                {
                    new { compraCafeId = compra.CompraCafeId, pesoKg = 1m },
                    new { compraCafeId = compra.CompraCafeId, pesoKg = 2m },
                },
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

        await AssertValidationProblemAsync(response, nameof(CreateLoteCafeRequest.Consumos));
        var detalleCompra = await GetCompraAsync(client, compra.CompraCafeId);
        Assert.Equal(100m, detalleCompra.Inventario!.PesoDisponibleKg);
        Assert.Equal(0m, detalleCompra.Inventario.PesoConsumidoKg);
    }

    [Fact]
    public async Task Rendimiento_RedondeaADosDecimales()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateClientAsync(factory, "trazabilidad-rendimiento@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);

        var loteId = await CreateLoteAsync(
            client,
            "LOTE-RENDIMIENTO",
            compra.TipoTuesteCafeId,
            [(compra.CompraCafeId, 3.333m)],
            [(catalogs.Presentacion250Id, catalogs.TipoGranoId, 10)]);

        var lote = await GetLoteAsync(client, loteId);
        Assert.Equal(3.333m, lote.PesoMateriaPrimaKg);
        Assert.Equal(2.5m, lote.PesoProducidoKg);
        Assert.Equal(75.01m, lote.RendimientoPorcentaje);
    }

    private static async Task<HttpClient> CreateClientAsync(
        ProyectoCafeApiFactory factory,
        string email)
    {
        await factory.SeedUserWithPermissionsAsync(email, Permissions);
        return await factory.CreateAuthenticatedClientAsync(email);
    }

    private static Task<HttpResponseMessage> PostLoteAsync(HttpClient client, object payload) =>
        client.PostAsJsonAsync("/api/v1/inventario/lotes", payload);

    private static async Task<int> CreateLoteAsync(
        HttpClient client,
        string codigoLote,
        int tipoTuesteCafeId,
        IReadOnlyList<(int CompraCafeId, decimal PesoKg)> consumos,
        IReadOnlyList<(int PresentacionCafeId, int TipoCafeId, int CantidadPaquetes)> ingresos)
    {
        var response = await PostLoteAsync(client, new
        {
            codigoLote,
            fechaProduccion = DateTime.UtcNow.AddDays(-1),
            observacion = "Lote de prueba de trazabilidad",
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
}
