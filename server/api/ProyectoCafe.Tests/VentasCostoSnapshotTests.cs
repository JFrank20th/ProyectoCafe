using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.API.Auth;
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
public sealed class VentasCostoSnapshotTests
{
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
    ];

    [Fact]
    public async Task VentaConLoteCosteado_GuardaSnapshotYComision()
    {
        await using var factory = new ProyectoCafeApiFactory();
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
        await using var factory = new ProyectoCafeApiFactory();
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
    }

    [Fact]
    public async Task VentaVariasPresentaciones_GuardaCostoPorLineaYComisionPorUtilidad()
    {
        await using var factory = new ProyectoCafeApiFactory();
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
        await using var factory = new ProyectoCafeApiFactory();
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
        await using var factory = new ProyectoCafeApiFactory();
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
        await using var factory = new ProyectoCafeApiFactory();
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
    public async Task VentaHistorica_MantieneLoteYCostoNulos()
    {
        await using var factory = new ProyectoCafeApiFactory();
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
                VigenteDesde = new DateTime(2020, 1, 1),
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
        int? TipoCosteoAplicado,
        decimal? UtilidadLinea,
        decimal? MargenLinea);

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
