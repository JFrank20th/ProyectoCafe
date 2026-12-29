using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class VentasEndpointTests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    public VentasEndpointTests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }
    [Fact]
    public async Task Venta_CreateAndList_ReturnsPersistedValues()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver),
        };
        await factory.SeedUserWithPermissionsAsync("ventas-admin@test.local", permissions);
        using var client = await factory.CreateAuthenticatedClientAsync("ventas-admin@test.local");

        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        var compra = await factory.SeedCompraCafeConSaldoAsync();
        var loteResponse = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = "LOTE-VENTA",
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            observacion = "Lote de prueba",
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
        loteResponse.EnsureSuccessStatusCode();
        var loteBody = await loteResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>();
        var loteId = loteBody!["loteCafeId"];

        var movimientoResponse = await client.PostAsJsonAsync(
            $"/api/v1/inventario/lotes/{loteId}/movimientos",
            new
            {
                tipoMovimiento = TipoMovimientoLoteCafe.Ingreso,
                presentacionCafeId = catalogs.Presentacion250Id,
                tipoCafeId = catalogs.TipoGranoId,
                cantidadPaquetes = 4,
                referencia = (string?)null,
                observacion = (string?)null,
            });
        Assert.Equal(HttpStatusCode.Created, movimientoResponse.StatusCode);

        var precioResponse = await client.PostAsJsonAsync("/api/v1/ventas/precios", new
        {
            nombre = "Publico",
            presentacionCafeId = catalogs.Presentacion250Id,
            precio = 20000m,
            estado = EstadoCatalogoCafe.Activo,
        });
        Assert.Equal(HttpStatusCode.Created, precioResponse.StatusCode);
        var precioBody = await precioResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>();
        var precioId = precioBody!["precioVentaId"];

        var createResponse = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            clienteId = (int?)null,
            fechaVenta = (DateTime?)null,
            observacion = "Venta de prueba",
            detalles = new[]
            {
                new
                {
                    loteCafeId = loteId,
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    precioVentaId = precioId,
                    cantidadPaquetes = 2,
                },
            },
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var listado = await client.GetFromJsonAsync<VentaListadoDto>("/api/v1/ventas/ventas");
        Assert.NotNull(listado);
        var ventaItem = Assert.Single(listado!.Items);
        Assert.Equal(2, ventaItem.Unidades);
        Assert.Equal(40000m, ventaItem.Total);
        Assert.Equal(new[] { "LOTE-VENTA" }, ventaItem.CodigosLote);
        var presentacionListado = Assert.Single(ventaItem.Presentaciones);
        Assert.Equal(catalogs.Presentacion250Id, presentacionListado.PresentacionCafeId);
        Assert.Equal("250 g", presentacionListado.PresentacionNombre);
        Assert.Equal(250, presentacionListado.PesoUnitarioGramos);
        Assert.Equal(2, presentacionListado.CantidadPaquetes);
        var venta = await client.GetFromJsonAsync<VentaResponse>(
            $"/api/v1/ventas/ventas/{ventaItem.VentaId}");
        Assert.NotNull(venta);
        Assert.Equal(2, venta!.Detalles[0].CantidadPaquetes);
        Assert.Equal(20000m, venta.Detalles[0].PrecioUnitario);
        Assert.Equal(40000m, venta.Total);
        Assert.Equal(loteId, venta.Detalles[0].LoteCafeId);
        Assert.Equal("LOTE-VENTA", venta.Detalles[0].CodigoLote);
        Assert.NotNull(venta.Detalles[0].TipoCosteoAplicado);
        Assert.NotNull(venta.Detalles[0].CostoUnitarioProduccionAplicado);
        Assert.NotNull(venta.Detalles[0].CostoProduccionTotalAplicado);
        Assert.NotNull(venta.Detalles[0].UtilidadLinea);
        Assert.NotNull(venta.Detalles[0].MargenLinea);

        var existencias = await client.GetFromJsonAsync<ExistenciaResponse[]>(
            $"/api/v1/inventario/lotes/{loteId}/existencias");
        Assert.NotNull(existencias);
        Assert.Equal(3, existencias![0].CantidadPaquetes);

        var movimientos = await client.GetFromJsonAsync<MovimientoResponse[]>(
            $"/api/v1/inventario/lotes/{loteId}/movimientos");
        Assert.NotNull(movimientos);
        Assert.Contains(movimientos!, movimiento =>
            movimiento.TipoMovimiento == 2 &&
            movimiento.CantidadPaquetes == 2 &&
            movimiento.Referencia == $"VENTA-{venta.NumeroVenta}" &&
            movimiento.UsuarioId.HasValue);
    }

    [Fact]
    public async Task Venta_CreateWithDeliveryAndPayments_PersistsSharedRules()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver),
        };
        await factory.SeedUserWithPermissionsAsync("ventas-create-payment@test.local", permissions);
        using var client = await factory.CreateAuthenticatedClientAsync("ventas-create-payment@test.local");

        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync();
        var loteResponse = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = "LOTE-VENTA-PAGO",
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            observacion = "Lote de prueba",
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
        loteResponse.EnsureSuccessStatusCode();
        var loteId = (await loteResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["loteCafeId"];

        await client.PostAsJsonAsync($"/api/v1/inventario/lotes/{loteId}/movimientos", new
        {
            tipoMovimiento = TipoMovimientoLoteCafe.Ingreso,
            presentacionCafeId = catalogs.Presentacion250Id,
            tipoCafeId = catalogs.TipoGranoId,
            cantidadPaquetes = 3,
            referencia = (string?)null,
            observacion = (string?)null,
        });

        var precioResponse = await client.PostAsJsonAsync("/api/v1/ventas/precios", new
        {
            nombre = "Publico",
            presentacionCafeId = catalogs.Presentacion250Id,
            precio = 20000m,
            estado = EstadoCatalogoCafe.Activo,
        });
        var precioId = (await precioResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["precioVentaId"];

        var createResponse = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            clienteId = (int?)null,
            fechaVenta = (DateTime?)null,
            observacion = (string?)null,
            estadoEntrega = 3,
            pagos = new[]
            {
                new
                {
                    monto = 15000m,
                    fechaPago = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
                    metodoPago = "Efectivo",
                    referencia = (string?)"Caja 1",
                },
                new
                {
                    monto = 25000m,
                    fechaPago = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
                    metodoPago = "Transferencia",
                    referencia = (string?)null,
                },
            },
            detalles = new[]
            {
                new
                {
                    loteCafeId = loteId,
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    precioVentaId = precioId,
                    cantidadPaquetes = 2,
                },
            },
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var ventaId = (await createResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];

        var venta = await client.GetFromJsonAsync<VentaResponse>($"/api/v1/ventas/ventas/{ventaId}");
        Assert.NotNull(venta);
        Assert.Equal(3, venta!.EstadoEntrega);
        Assert.Equal(3, venta.EstadoPago);
        Assert.Equal(40000m, venta.MontoPagado);
        Assert.Equal(0m, venta.SaldoPendiente);
        Assert.Equal(2, venta.Pagos!.Length);
        Assert.Contains(venta.Pagos, pago => pago.Referencia == "Caja 1");
        Assert.Contains(venta.Pagos, pago => pago.MetodoPago == "Transferencia");

        var invalidDelivery = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            estadoEntrega = 2,
            detalles = new[]
            {
                new
                {
                    loteCafeId = loteId,
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    precioVentaId = precioId,
                    cantidadPaquetes = 1,
                },
            },
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidDelivery.StatusCode);

        var excessivePayment = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            estadoEntrega = 1,
            pagos = new[]
            {
                new
                {
                    monto = 25000m,
                    fechaPago = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
                    metodoPago = "Efectivo",
                },
            },
            detalles = new[]
            {
                new
                {
                    loteCafeId = loteId,
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    precioVentaId = precioId,
                    cantidadPaquetes = 1,
                },
            },
        });
        Assert.Equal(HttpStatusCode.BadRequest, excessivePayment.StatusCode);

        var missingPaymentDate = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            estadoEntrega = 1,
            pagos = new[]
            {
                new
                {
                    monto = 10000m,
                    metodoPago = "Efectivo",
                },
            },
            detalles = new[]
            {
                new
                {
                    loteCafeId = loteId,
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    precioVentaId = precioId,
                    cantidadPaquetes = 1,
                },
            },
        });
        Assert.Equal(HttpStatusCode.BadRequest, missingPaymentDate.StatusCode);
        var missingDateErrors = await missingPaymentDate.Content.ReadFromJsonAsync<ValidationErrorsResponse>();
        Assert.NotNull(missingDateErrors);
        Assert.True(missingDateErrors!.Errors.ContainsKey("FechaPago"));

        var registerMissingPaymentDate = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos",
            new
            {
                monto = 1000m,
                metodoPago = "Efectivo",
            });
        Assert.Equal(HttpStatusCode.BadRequest, registerMissingPaymentDate.StatusCode);
        var registerMissingDateErrors =
            await registerMissingPaymentDate.Content.ReadFromJsonAsync<ValidationErrorsResponse>();
        Assert.NotNull(registerMissingDateErrors);
        Assert.True(registerMissingDateErrors!.Errors.ContainsKey("FechaPago"));

        var listado = await client.GetFromJsonAsync<VentaListadoDto>("/api/v1/ventas/ventas");
        Assert.NotNull(listado);
        var ventaItem = Assert.Single(listado!.Items);
        Assert.Equal(EstadoPagoVenta.Pagada, ventaItem.EstadoPago);
        Assert.Equal(40000m, ventaItem.MontoPagado);
    }

    [Fact]
    public async Task Ventas_Listado_DevuelveUnidadesDesglosadasPorPresentacion()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync(
            "ventas-desglose@test.local",
            new[]
            {
                (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            });
        using var client = await factory.CreateAuthenticatedClientAsync("ventas-desglose@test.local");

        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var presentacion2500 = await factory.SeedPresentacionCafeAsync("2500G", "2.500 g", 2500);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var now = DateTime.UtcNow;
            var precio = new PrecioVenta
            {
                Nombre = "Precio desglose",
                PresentacionCafeId = catalogs.Presentacion250Id,
                Precio = 100m,
                Estado = EstadoCatalogoCafe.Activo,
                CreadoEn = now,
            };
            db.PreciosVenta.Add(precio);
            await db.SaveChangesAsync();

            db.Ventas.Add(new Venta
            {
                NumeroVenta = 20_001,
                FechaVenta = now,
                Total = 1000m,
                Estado = EstadoVenta.Registrada,
                EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
                CreadoEn = now,
                Detalles = new List<VentaDetalle>
                {
                    new()
                    {
                        PresentacionCafeId = catalogs.Presentacion250Id,
                        TipoCafeId = catalogs.TipoGranoId,
                        PrecioVentaId = precio.PrecioVentaId,
                        CantidadPaquetes = 2,
                        PrecioUnitario = 100m,
                        Subtotal = 200m,
                        CreadoEn = now,
                    },
                    new()
                    {
                        PresentacionCafeId = catalogs.Presentacion454Id,
                        TipoCafeId = catalogs.TipoGranoId,
                        PrecioVentaId = precio.PrecioVentaId,
                        CantidadPaquetes = 3,
                        PrecioUnitario = 100m,
                        Subtotal = 300m,
                        CreadoEn = now,
                    },
                    new()
                    {
                        PresentacionCafeId = catalogs.Presentacion250Id,
                        TipoCafeId = catalogs.TipoGranoId,
                        PrecioVentaId = precio.PrecioVentaId,
                        CantidadPaquetes = 1,
                        PrecioUnitario = 100m,
                        Subtotal = 100m,
                        CreadoEn = now,
                    },
                    new()
                    {
                        PresentacionCafeId = presentacion2500,
                        TipoCafeId = catalogs.TipoGranoId,
                        PrecioVentaId = precio.PrecioVentaId,
                        CantidadPaquetes = 4,
                        PrecioUnitario = 100m,
                        Subtotal = 400m,
                        CreadoEn = now,
                    },
                },
            });
            await db.SaveChangesAsync();
        }

        var listado = await client.GetFromJsonAsync<VentaListadoDto>("/api/v1/ventas/ventas");
        Assert.NotNull(listado);
        var ventaItem = Assert.Single(listado!.Items);
        Assert.Equal(10, ventaItem.Unidades);
        Assert.Equal(3, ventaItem.Presentaciones.Count);

        Assert.Collection(
            ventaItem.Presentaciones,
            item =>
            {
                Assert.Equal(catalogs.Presentacion250Id, item.PresentacionCafeId);
                Assert.Equal("250 g", item.PresentacionNombre);
                Assert.Equal(250, item.PesoUnitarioGramos);
                Assert.Equal(3, item.CantidadPaquetes);
            },
            item =>
            {
                Assert.Equal(catalogs.Presentacion454Id, item.PresentacionCafeId);
                Assert.Equal("454 g", item.PresentacionNombre);
                Assert.Equal(454, item.PesoUnitarioGramos);
                Assert.Equal(3, item.CantidadPaquetes);
            },
            item =>
            {
                Assert.Equal(presentacion2500, item.PresentacionCafeId);
                Assert.Equal("2.500 g", item.PresentacionNombre);
                Assert.Equal(2500, item.PesoUnitarioGramos);
                Assert.Equal(4, item.CantidadPaquetes);
            });
    }

    [Fact]
    public async Task Venta_InsufficientStock_ReturnsBadRequest()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Crear),
        };
        await factory.SeedUserWithPermissionsAsync("ventas-insufficient@test.local", permissions);
        using var client = await factory.CreateAuthenticatedClientAsync("ventas-insufficient@test.local");

        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        var compra = await factory.SeedCompraCafeConSaldoAsync();
        var loteResponse = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = "LOTE-INSUF",
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            observacion = "Lote de prueba",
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
        loteResponse.EnsureSuccessStatusCode();
        var loteBody = await loteResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>();
        var loteId = loteBody!["loteCafeId"];

        await client.PostAsJsonAsync($"/api/v1/inventario/lotes/{loteId}/movimientos", new
        {
            tipoMovimiento = TipoMovimientoLoteCafe.Ingreso,
            presentacionCafeId = catalogs.Presentacion250Id,
            tipoCafeId = catalogs.TipoGranoId,
            cantidadPaquetes = 1,
            referencia = (string?)null,
            observacion = (string?)null,
        });

        var precioResponse = await client.PostAsJsonAsync("/api/v1/ventas/precios", new
        {
            nombre = "Publico",
            presentacionCafeId = catalogs.Presentacion250Id,
            precio = 20000m,
            estado = EstadoCatalogoCafe.Activo,
        });
        var precioId = (await precioResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["precioVentaId"];

        var createResponse = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            clienteId = (int?)null,
            fechaVenta = (DateTime?)null,
            observacion = (string?)null,
            detalles = new[]
            {
                new
                {
                    loteCafeId = loteId,
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    precioVentaId = precioId,
                    cantidadPaquetes = 3,
                },
            },
        });

        Assert.Equal(HttpStatusCode.BadRequest, createResponse.StatusCode);
    }

    [Fact]
    public async Task Venta_FifoDistribution_AcrossLots()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver),
        };
        await factory.SeedUserWithPermissionsAsync("ventas-fifo@test.local", permissions);
        using var client = await factory.CreateAuthenticatedClientAsync("ventas-fifo@test.local");

        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        var compra = await factory.SeedCompraCafeConSaldoAsync();
        var lote1Response = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = "LOTE-FIFO-1",
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-2).ToDateOnly(),
            observacion = "Lote de prueba",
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
        var lote1Id = (await lote1Response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["loteCafeId"];

        var lote2Response = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = "LOTE-FIFO-2",
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            observacion = "Lote de prueba",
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
        var lote2Id = (await lote2Response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["loteCafeId"];

        foreach (var loteId in new[] { lote1Id, lote2Id })
        {
            await client.PostAsJsonAsync($"/api/v1/inventario/lotes/{loteId}/movimientos", new
            {
                tipoMovimiento = TipoMovimientoLoteCafe.Ingreso,
                presentacionCafeId = catalogs.Presentacion250Id,
                tipoCafeId = catalogs.TipoGranoId,
                cantidadPaquetes = 1,
                referencia = (string?)null,
                observacion = (string?)null,
            });
        }

        var precioResponse = await client.PostAsJsonAsync("/api/v1/ventas/precios", new
        {
            nombre = "Publico",
            presentacionCafeId = catalogs.Presentacion250Id,
            precio = 20000m,
            estado = EstadoCatalogoCafe.Activo,
        });
        var precioId = (await precioResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["precioVentaId"];

        var createResponse = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            clienteId = (int?)null,
            fechaVenta = (DateTime?)null,
            observacion = (string?)null,
            detalles = new[]
            {
                new
                {
                    loteCafeId = lote1Id,
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    precioVentaId = precioId,
                    cantidadPaquetes = 2,
                },
                new
                {
                    loteCafeId = lote2Id,
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    precioVentaId = precioId,
                    cantidadPaquetes = 1,
                },
            },
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var existencias1 = await client.GetFromJsonAsync<ExistenciaResponse[]>(
            $"/api/v1/inventario/lotes/{lote1Id}/existencias");
        var existencias2 = await client.GetFromJsonAsync<ExistenciaResponse[]>(
            $"/api/v1/inventario/lotes/{lote2Id}/existencias");

        Assert.Equal(0, existencias1![0].CantidadPaquetes);
        Assert.Equal(1, existencias2![0].CantidadPaquetes);

        var movimientos1 = await client.GetFromJsonAsync<MovimientoResponse[]>(
            $"/api/v1/inventario/lotes/{lote1Id}/movimientos");
        var movimientos2 = await client.GetFromJsonAsync<MovimientoResponse[]>(
            $"/api/v1/inventario/lotes/{lote2Id}/movimientos");

        var salidas = movimientos1!.Concat(movimientos2!)
            .Where(movimiento => movimiento.TipoMovimiento == 2)
            .ToArray();
        Assert.Equal(2, salidas.Length);
        Assert.All(salidas, movimiento => Assert.True(movimiento.UsuarioId.HasValue));
        Assert.Single(salidas.Select(movimiento => movimiento.UsuarioId).Distinct());
    }

    [Fact]
    public async Task Venta_SecondSaleAfterStockDepleted_ReturnsBadRequest()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver),
        };
        await factory.SeedUserWithPermissionsAsync("ventas-second@test.local", permissions);
        using var client = await factory.CreateAuthenticatedClientAsync("ventas-second@test.local");

        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        var compra = await factory.SeedCompraCafeConSaldoAsync();
        var loteResponse = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = "LOTE-SECOND",
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            observacion = "Lote de prueba",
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
        var loteId = (await loteResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["loteCafeId"];

        await client.PostAsJsonAsync($"/api/v1/inventario/lotes/{loteId}/movimientos", new
        {
            tipoMovimiento = TipoMovimientoLoteCafe.Ingreso,
            presentacionCafeId = catalogs.Presentacion250Id,
            tipoCafeId = catalogs.TipoGranoId,
            cantidadPaquetes = 1,
            referencia = (string?)null,
            observacion = (string?)null,
        });

        var precioResponse = await client.PostAsJsonAsync("/api/v1/ventas/precios", new
        {
            nombre = "Publico",
            presentacionCafeId = catalogs.Presentacion250Id,
            precio = 20000m,
            estado = EstadoCatalogoCafe.Activo,
        });
        var precioId = (await precioResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["precioVentaId"];

        var firstSale = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            clienteId = (int?)null,
            fechaVenta = (DateTime?)null,
            observacion = (string?)null,
            detalles = new[]
            {
                new
                {
                    loteCafeId = loteId,
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    precioVentaId = precioId,
                    cantidadPaquetes = 2,
                },
            },
        });
        Assert.Equal(HttpStatusCode.Created, firstSale.StatusCode);

        var secondSale = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            clienteId = (int?)null,
            fechaVenta = (DateTime?)null,
            observacion = (string?)null,
            detalles = new[]
            {
                new
                {
                    loteCafeId = loteId,
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    precioVentaId = precioId,
                    cantidadPaquetes = 1,
                },
            },
        });

        Assert.Equal(HttpStatusCode.BadRequest, secondSale.StatusCode);
    }

    [Fact]
    public async Task Venta_MissingLote_ReturnsBadRequest()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Crear),
        };
        await factory.SeedUserWithPermissionsAsync("ventas-missing-lote@test.local", permissions);
        using var client = await factory.CreateAuthenticatedClientAsync("ventas-missing-lote@test.local");

        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        var compra = await factory.SeedCompraCafeConSaldoAsync();
        var loteResponse = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = "LOTE-MISSING",
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            observacion = "Lote de prueba",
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
        var loteId = (await loteResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["loteCafeId"];

        await client.PostAsJsonAsync($"/api/v1/inventario/lotes/{loteId}/movimientos", new
        {
            tipoMovimiento = TipoMovimientoLoteCafe.Ingreso,
            presentacionCafeId = catalogs.Presentacion250Id,
            tipoCafeId = catalogs.TipoGranoId,
            cantidadPaquetes = 2,
            referencia = (string?)null,
            observacion = (string?)null,
        });

        var precioResponse = await client.PostAsJsonAsync("/api/v1/ventas/precios", new
        {
            nombre = "Publico",
            presentacionCafeId = catalogs.Presentacion250Id,
            precio = 20000m,
            estado = EstadoCatalogoCafe.Activo,
        });
        var precioId = (await precioResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["precioVentaId"];

        var createResponse = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            clienteId = (int?)null,
            fechaVenta = (DateTime?)null,
            observacion = (string?)null,
            detalles = new[]
            {
                new
                {
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    precioVentaId = precioId,
                    cantidadPaquetes = 1,
                },
            },
        });

        Assert.Equal(HttpStatusCode.BadRequest, createResponse.StatusCode);
    }

    [Fact]
    public async Task Venta_PartialFailure_DoesNotDiscount()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver),
        };
        await factory.SeedUserWithPermissionsAsync("ventas-partial@test.local", permissions);
        using var client = await factory.CreateAuthenticatedClientAsync("ventas-partial@test.local");

        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        var compra = await factory.SeedCompraCafeConSaldoAsync();
        var lote1Response = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = "LOTE-PARTIAL-1",
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-2).ToDateOnly(),
            observacion = "Lote de prueba",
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
        var lote1Id = (await lote1Response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["loteCafeId"];

        var lote2Response = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = "LOTE-PARTIAL-2",
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            observacion = "Lote de prueba",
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
        var lote2Id = (await lote2Response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["loteCafeId"];

        foreach (var loteId in new[] { lote1Id, lote2Id })
        {
            await client.PostAsJsonAsync($"/api/v1/inventario/lotes/{loteId}/movimientos", new
            {
                tipoMovimiento = TipoMovimientoLoteCafe.Ingreso,
                presentacionCafeId = catalogs.Presentacion250Id,
                tipoCafeId = catalogs.TipoGranoId,
                cantidadPaquetes = 1,
                referencia = (string?)null,
                observacion = (string?)null,
            });
        }

        var precioResponse = await client.PostAsJsonAsync("/api/v1/ventas/precios", new
        {
            nombre = "Publico",
            presentacionCafeId = catalogs.Presentacion250Id,
            precio = 20000m,
            estado = EstadoCatalogoCafe.Activo,
        });
        var precioId = (await precioResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["precioVentaId"];

        var createResponse = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            clienteId = (int?)null,
            fechaVenta = (DateTime?)null,
            observacion = (string?)null,
            detalles = new[]
            {
                new
                {
                    loteCafeId = lote1Id,
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    precioVentaId = precioId,
                    cantidadPaquetes = 1,
                },
                new
                {
                    loteCafeId = lote2Id,
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    precioVentaId = precioId,
                    cantidadPaquetes = 5,
                },
            },
        });

        Assert.Equal(HttpStatusCode.BadRequest, createResponse.StatusCode);

        var existencias1 = await client.GetFromJsonAsync<ExistenciaResponse[]>(
            $"/api/v1/inventario/lotes/{lote1Id}/existencias");
        Assert.Equal(2, existencias1![0].CantidadPaquetes);
    }

    [Fact]
    public async Task Venta_CancelEndpoint_Authorized_CancelsSale()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Cancelar),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Crear),
        };
        await factory.SeedUserWithPermissionsAsync("ventas-cancel-endpoint@test.local", permissions);
        using var client = await factory.CreateAuthenticatedClientAsync("ventas-cancel-endpoint@test.local");

        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        var compra = await factory.SeedCompraCafeConSaldoAsync();
        var loteResponse = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = "LOTE-CANCEL-ENDPOINT",
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            observacion = "Lote de prueba",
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
        var loteId = (await loteResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["loteCafeId"];

        await client.PostAsJsonAsync($"/api/v1/inventario/lotes/{loteId}/movimientos", new
        {
            tipoMovimiento = TipoMovimientoLoteCafe.Ingreso,
            presentacionCafeId = catalogs.Presentacion250Id,
            tipoCafeId = catalogs.TipoGranoId,
            cantidadPaquetes = 2,
            referencia = (string?)null,
            observacion = (string?)null,
        });

        var precioResponse = await client.PostAsJsonAsync("/api/v1/ventas/precios", new
        {
            nombre = "Publico",
            presentacionCafeId = catalogs.Presentacion250Id,
            precio = 20000m,
            estado = EstadoCatalogoCafe.Activo,
        });
        var precioId = (await precioResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["precioVentaId"];

        var createResponse = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            clienteId = (int?)null,
            fechaVenta = (DateTime?)null,
            observacion = (string?)null,
            detalles = new[]
            {
                new
                {
                    loteCafeId = loteId,
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    precioVentaId = precioId,
                    cantidadPaquetes = 1,
                },
            },
        });
        var ventaId = (await createResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];

        var cancelResponse = await client.PostAsJsonAsync($"/api/v1/ventas/ventas/{ventaId}/cancelar", new
        {
            motivo = "Cancelación de prueba",
        });
        Assert.Equal(HttpStatusCode.NoContent, cancelResponse.StatusCode);

        var venta = await client.GetFromJsonAsync<VentaResponse>($"/api/v1/ventas/ventas/{ventaId}");
        Assert.Equal(2, venta!.Estado);
    }

    [Fact]
    public async Task Venta_AnulateEndpoint_Authorized_AnulatesSale()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Anular),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Crear),
        };
        await factory.SeedUserWithPermissionsAsync("ventas-anulate-endpoint@test.local", permissions);
        using var client = await factory.CreateAuthenticatedClientAsync("ventas-anulate-endpoint@test.local");

        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        var compra = await factory.SeedCompraCafeConSaldoAsync();
        var loteResponse = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = "LOTE-ANULATE-ENDPOINT",
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            observacion = "Lote de prueba",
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
        var loteId = (await loteResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["loteCafeId"];

        await client.PostAsJsonAsync($"/api/v1/inventario/lotes/{loteId}/movimientos", new
        {
            tipoMovimiento = TipoMovimientoLoteCafe.Ingreso,
            presentacionCafeId = catalogs.Presentacion250Id,
            tipoCafeId = catalogs.TipoGranoId,
            cantidadPaquetes = 2,
            referencia = (string?)null,
            observacion = (string?)null,
        });

        var precioResponse = await client.PostAsJsonAsync("/api/v1/ventas/precios", new
        {
            nombre = "Publico",
            presentacionCafeId = catalogs.Presentacion250Id,
            precio = 20000m,
            estado = EstadoCatalogoCafe.Activo,
        });
        var precioId = (await precioResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["precioVentaId"];

        var createResponse = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            clienteId = (int?)null,
            fechaVenta = (DateTime?)null,
            observacion = (string?)null,
            detalles = new[]
            {
                new
                {
                    loteCafeId = loteId,
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    precioVentaId = precioId,
                    cantidadPaquetes = 1,
                },
            },
        });
        var ventaId = (await createResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];

        var anulateResponse = await client.PostAsJsonAsync($"/api/v1/ventas/ventas/{ventaId}/anular", new
        {
            motivo = "Anulación de prueba",
        });
        Assert.Equal(HttpStatusCode.NoContent, anulateResponse.StatusCode);

        var venta = await client.GetFromJsonAsync<VentaResponse>($"/api/v1/ventas/ventas/{ventaId}");
        Assert.Equal(3, venta!.Estado);
    }

    [Fact]
    public async Task Venta_CancelEndpoint_WithoutPermission_ReturnsForbidden()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
        };
        await factory.SeedUserWithPermissionsAsync("ventas-cancel-forbidden@test.local", permissions);
        using var client = await factory.CreateAuthenticatedClientAsync("ventas-cancel-forbidden@test.local");

        var response = await client.PostAsJsonAsync("/api/v1/ventas/ventas/1/cancelar", new
        {
            motivo = "Motivo",
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Venta_CancelEndpoint_EmptyMotivo_ReturnsBadRequest()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Cancelar),
        };
        await factory.SeedUserWithPermissionsAsync("ventas-cancel-empty@test.local", permissions);
        using var client = await factory.CreateAuthenticatedClientAsync("ventas-cancel-empty@test.local");

        var response = await client.PostAsJsonAsync("/api/v1/ventas/ventas/1/cancelar", new
        {
            motivo = "",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Venta_CancelEndpoint_NonExistent_ReturnsNotFound()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Cancelar),
        };
        await factory.SeedUserWithPermissionsAsync("ventas-cancel-nonexistent@test.local", permissions);
        using var client = await factory.CreateAuthenticatedClientAsync("ventas-cancel-nonexistent@test.local");

        var response = await client.PostAsJsonAsync("/api/v1/ventas/ventas/999999/cancelar", new
        {
            motivo = "Motivo de prueba",
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Venta_AnulateEndpoint_NonExistent_ReturnsNotFound()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Anular),
        };
        await factory.SeedUserWithPermissionsAsync("ventas-anulate-nonexistent@test.local", permissions);
        using var client = await factory.CreateAuthenticatedClientAsync("ventas-anulate-nonexistent@test.local");

        var response = await client.PostAsJsonAsync("/api/v1/ventas/ventas/999999/anular", new
        {
            motivo = "Motivo de prueba",
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Venta_CancelEndpoint_MotivoLongerThan250_ReturnsBadRequest()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Cancelar),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver),
        };
        await factory.SeedUserWithPermissionsAsync("ventas-cancel-long@test.local", permissions);
        using var client = await factory.CreateAuthenticatedClientAsync("ventas-cancel-long@test.local");

        var (ventaId, loteId) = await CreateSaleForCancelAnulateAsync(factory, client);

        var response = await client.PostAsJsonAsync($"/api/v1/ventas/ventas/{ventaId}/cancelar", new
        {
            motivo = new string('A', 251),
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var venta = await client.GetFromJsonAsync<VentaResponse>($"/api/v1/ventas/ventas/{ventaId}");
        Assert.Equal(1, venta!.Estado);

        var existencias = await client.GetFromJsonAsync<ExistenciaResponse[]>(
            $"/api/v1/inventario/lotes/{loteId}/existencias");
        Assert.Equal(3, existencias![0].CantidadPaquetes);
    }

    [Fact]
    public async Task Venta_AnulateEndpoint_MotivoLongerThan250_ReturnsBadRequest()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Anular),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver),
        };
        await factory.SeedUserWithPermissionsAsync("ventas-anulate-long@test.local", permissions);
        using var client = await factory.CreateAuthenticatedClientAsync("ventas-anulate-long@test.local");

        var (ventaId, loteId) = await CreateSaleForCancelAnulateAsync(factory, client);

        var response = await client.PostAsJsonAsync($"/api/v1/ventas/ventas/{ventaId}/anular", new
        {
            motivo = new string('B', 251),
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var venta = await client.GetFromJsonAsync<VentaResponse>($"/api/v1/ventas/ventas/{ventaId}");
        Assert.Equal(1, venta!.Estado);

        var existencias = await client.GetFromJsonAsync<ExistenciaResponse[]>(
            $"/api/v1/inventario/lotes/{loteId}/existencias");
        Assert.Equal(3, existencias![0].CantidadPaquetes);
    }

    [Fact]
    public async Task Venta_CancelEndpoint_DeliveredSale_CancelsAndRestoresStock()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Editar),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Cancelar),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver),
        };
        await factory.SeedUserWithPermissionsAsync("ventas-cancel-delivered@test.local", permissions);
        using var client = await factory.CreateAuthenticatedClientAsync("ventas-cancel-delivered@test.local");

        var (ventaId, loteId) = await CreateSaleForCancelAnulateAsync(factory, client);

        var deliveryResponse = await client.PutAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/estado-entrega",
            new { estadoEntrega = 4 });
        Assert.Equal(HttpStatusCode.NoContent, deliveryResponse.StatusCode);

        var response = await client.PostAsJsonAsync($"/api/v1/ventas/ventas/{ventaId}/cancelar", new
        {
            motivo = "Cancelación de venta entregada",
        });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var venta = await client.GetFromJsonAsync<VentaResponse>($"/api/v1/ventas/ventas/{ventaId}");
        Assert.Equal(2, venta!.Estado);
        Assert.Equal(4, venta.EstadoEntrega);

        var existencias = await client.GetFromJsonAsync<ExistenciaResponse[]>(
            $"/api/v1/inventario/lotes/{loteId}/existencias");
        Assert.Equal(4, existencias![0].CantidadPaquetes);
    }

    [Fact]
    public async Task Venta_AnulateEndpoint_DeliveredSale_AnulatesAndRestoresStock()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Editar),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Anular),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver),
        };
        await factory.SeedUserWithPermissionsAsync("ventas-anulate-delivered@test.local", permissions);
        using var client = await factory.CreateAuthenticatedClientAsync("ventas-anulate-delivered@test.local");

        var (ventaId, loteId) = await CreateSaleForCancelAnulateAsync(factory, client);

        var deliveryResponse = await client.PutAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/estado-entrega",
            new { estadoEntrega = 4 });
        Assert.Equal(HttpStatusCode.NoContent, deliveryResponse.StatusCode);

        var response = await client.PostAsJsonAsync($"/api/v1/ventas/ventas/{ventaId}/anular", new
        {
            motivo = "Anulación de venta entregada",
        });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var venta = await client.GetFromJsonAsync<VentaResponse>($"/api/v1/ventas/ventas/{ventaId}");
        Assert.Equal(3, venta!.Estado);
        Assert.Equal(4, venta.EstadoEntrega);

        var existencias = await client.GetFromJsonAsync<ExistenciaResponse[]>(
            $"/api/v1/inventario/lotes/{loteId}/existencias");
        Assert.Equal(4, existencias![0].CantidadPaquetes);
    }

    [Fact]
    public async Task Venta_CancelEndpoint_DeliveredSaleWithPayments_PreservesPayments()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Editar),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Cancelar),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver),
        };
        await factory.SeedUserWithPermissionsAsync(
            "ventas-cancel-delivered-payments@test.local",
            permissions);
        using var client = await factory.CreateAuthenticatedClientAsync(
            "ventas-cancel-delivered-payments@test.local");

        var fechaPago = ProyectoCafe.Application.Common.BusinessTime
            .ToBusinessDate(DateTime.UtcNow)
            .AddDays(-1)
            .ToDateOnly();
        var (ventaId, loteId) = await CreateSaleForCancelAnulateAsync(
            factory,
            client,
            pagos:
            [
                new
                {
                    monto = 15000m,
                    fechaPago,
                    metodoPago = "Efectivo",
                    referencia = (string?)"Caja 1",
                },
                new
                {
                    monto = 5000m,
                    fechaPago,
                    metodoPago = "Transferencia",
                    referencia = (string?)"TRF-ENTREGADA",
                },
            ]);

        var deliveryResponse = await client.PutAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/estado-entrega",
            new { estadoEntrega = 4 });
        Assert.Equal(HttpStatusCode.NoContent, deliveryResponse.StatusCode);

        var ventaAntes = await client.GetFromJsonAsync<VentaResponse>(
            $"/api/v1/ventas/ventas/{ventaId}");
        Assert.NotNull(ventaAntes);
        Assert.Equal(2, ventaAntes!.Pagos!.Length);
        Assert.Equal(20000m, ventaAntes.MontoPagado);

        var response = await client.PostAsJsonAsync($"/api/v1/ventas/ventas/{ventaId}/cancelar", new
        {
            motivo = "Cancelación conserva pagos",
        });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var ventaDespues = await client.GetFromJsonAsync<VentaResponse>(
            $"/api/v1/ventas/ventas/{ventaId}");
        Assert.Equal(2, ventaDespues!.Estado);
        Assert.Equal(4, ventaDespues.EstadoEntrega);
        Assert.Equal(3, ventaDespues.EstadoPago);
        Assert.Equal(20000m, ventaDespues.MontoPagado);
        Assert.Equal(0m, ventaDespues.SaldoPendiente);
        Assert.Equal(2, ventaDespues.Pagos!.Length);
        Assert.Equal(
            ventaAntes.Pagos.OrderBy(pago => pago.PagoVentaId),
            ventaDespues.Pagos.OrderBy(pago => pago.PagoVentaId));
        Assert.Contains(
            ventaDespues.Pagos,
            pago => pago.MetodoPago == "Efectivo" &&
                pago.Monto == 15000m &&
                pago.Referencia == "Caja 1");
        Assert.Contains(
            ventaDespues.Pagos,
            pago => pago.MetodoPago == "Transferencia" &&
                pago.Monto == 5000m &&
                pago.Referencia == "TRF-ENTREGADA");

        var existencias = await client.GetFromJsonAsync<ExistenciaResponse[]>(
            $"/api/v1/inventario/lotes/{loteId}/existencias");
        Assert.Equal(4, existencias![0].CantidadPaquetes);

        var nuevoPagoResponse = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/pagos",
            new
            {
                monto = 1000m,
                fechaPago,
                metodoPago = "Efectivo",
                referencia = (string?)null,
            });
        Assert.Equal(HttpStatusCode.BadRequest, nuevoPagoResponse.StatusCode);
    }

    [Fact]
    public async Task Venta_AnulateEndpoint_DeliveredSaleWithPaidCommission_AnulatesCommission()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Editar),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Anular),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver),
        };
        await factory.SeedUserWithPermissionsAsync(
            "ventas-anulate-delivered-commission@test.local",
            permissions);
        using var client = await factory.CreateAuthenticatedClientAsync(
            "ventas-anulate-delivered-commission@test.local");

        var vendedorId = await SeedVendedorConComisionAsync(factory);
        var (ventaId, loteId) = await CreateSaleForCancelAnulateAsync(
            factory,
            client,
            vendedorId);

        var deliveryResponse = await client.PutAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/estado-entrega",
            new { estadoEntrega = 4 });
        Assert.Equal(HttpStatusCode.NoContent, deliveryResponse.StatusCode);

        var fechaPagoComision = new DateOnly(2026, 11, 20);
        ComisionVenta comisionAntes;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var comision = await db.ComisionesVenta.SingleAsync(c => c.VentaId == ventaId);
            comision.EstadoComision = EstadoComision.Pagada;
            comision.FechaPago = fechaPagoComision;
            comision.ReferenciaPago = "PAGO-COMISION-ENTREGADA";
            await db.SaveChangesAsync();
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            comisionAntes = await db.ComisionesVenta.AsNoTracking()
                .SingleAsync(c => c.VentaId == ventaId);
        }

        var response = await client.PostAsJsonAsync($"/api/v1/ventas/ventas/{ventaId}/anular", new
        {
            motivo = "Anulación de venta entregada con comisión pagada",
        });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var venta = await client.GetFromJsonAsync<VentaResponse>(
            $"/api/v1/ventas/ventas/{ventaId}");
        Assert.Equal(3, venta!.Estado);
        Assert.Equal(4, venta.EstadoEntrega);
        Assert.NotNull(venta.Comision);
        Assert.Equal((int)EstadoComision.Anulada, venta.Comision!.EstadoComision);
        Assert.Equal(comisionAntes.Monto, venta.Comision.Monto);
        Assert.Equal(
            "Anulación de venta entregada con comisión pagada",
            venta.Comision.MotivoAnulacion);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var comisionDespues = await db.ComisionesVenta.AsNoTracking()
                .SingleAsync(c => c.VentaId == ventaId);
            Assert.Equal(EstadoComision.Anulada, comisionDespues.EstadoComision);
            Assert.Equal(comisionAntes.Monto, comisionDespues.Monto);
            Assert.Equal(comisionAntes.FechaPago, comisionDespues.FechaPago);
            Assert.Equal(comisionAntes.ReferenciaPago, comisionDespues.ReferenciaPago);
            Assert.Equal(fechaPagoComision, comisionDespues.FechaPago);
            Assert.Equal("PAGO-COMISION-ENTREGADA", comisionDespues.ReferenciaPago);
        }

        var existencias = await client.GetFromJsonAsync<ExistenciaResponse[]>(
            $"/api/v1/inventario/lotes/{loteId}/existencias");
        Assert.Equal(4, existencias![0].CantidadPaquetes);
    }

    [Theory]
    [InlineData("cancelar", 2, "CANCELACION-VENTA-", OrigenMovimientoLoteCafe.CancelacionVenta)]
    [InlineData("anular", 3, "ANULACION-VENTA-", OrigenMovimientoLoteCafe.AnulacionVenta)]
    public async Task Venta_CancelOrAnulate_ReadyToDeliverSale_RestoresStockAndKeepsDeliveryState(
        string accion,
        int estadoEsperado,
        string prefijoReferencia,
        OrigenMovimientoLoteCafe origenEsperado)
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Editar),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Cancelar),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Anular),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver),
        };
        await factory.SeedUserWithPermissionsAsync(
            $"ventas-{accion}-ready@test.local",
            permissions);
        using var client = await factory.CreateAuthenticatedClientAsync(
            $"ventas-{accion}-ready@test.local");

        var (ventaId, loteId) = await CreateSaleForCancelAnulateAsync(factory, client);

        var deliveryResponse = await client.PutAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/estado-entrega",
            new { estadoEntrega = 3 });
        Assert.Equal(HttpStatusCode.NoContent, deliveryResponse.StatusCode);

        var response = await client.PostAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/{accion}",
            new { motivo = $"Prueba de {accion} en lista para entregar" });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var venta = await client.GetFromJsonAsync<VentaResponse>(
            $"/api/v1/ventas/ventas/{ventaId}");
        Assert.Equal(estadoEsperado, venta!.Estado);
        Assert.Equal(3, venta.EstadoEntrega);

        var existencias = await client.GetFromJsonAsync<ExistenciaResponse[]>(
            $"/api/v1/inventario/lotes/{loteId}/existencias");
        Assert.Equal(4, existencias![0].CantidadPaquetes);

        var referencia = $"{prefijoReferencia}{venta.NumeroVenta}";
        var movimientos = await client.GetFromJsonAsync<MovimientoResponse[]>(
            $"/api/v1/inventario/movimientos?referencia={Uri.EscapeDataString(referencia)}");
        Assert.Single(movimientos!);
        Assert.Equal((int)TipoMovimientoLoteCafe.AjustePositivo, movimientos![0].TipoMovimiento);
        Assert.Equal((int)origenEsperado, movimientos[0].OrigenMovimiento);
        Assert.Equal(1, movimientos[0].CantidadPaquetes);
        Assert.Equal(referencia, movimientos[0].Referencia);
        Assert.True(movimientos[0].UsuarioId.HasValue);
    }

    [Fact]
    public async Task Venta_DeliveryEndpoint_RemovedInPreparationStatus_ReturnsBadRequest()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Editar),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver),
        };
        await factory.SeedUserWithPermissionsAsync("ventas-delivery-removed@test.local", permissions);
        using var client = await factory.CreateAuthenticatedClientAsync("ventas-delivery-removed@test.local");

        var (ventaId, _) = await CreateSaleForCancelAnulateAsync(factory, client);

        var response = await client.PutAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/estado-entrega",
            new { estadoEntrega = 2 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var venta = await client.GetFromJsonAsync<VentaResponse>($"/api/v1/ventas/ventas/{ventaId}");
        Assert.Equal(1, venta!.EstadoEntrega);

        var readyResponse = await client.PutAsJsonAsync(
            $"/api/v1/ventas/ventas/{ventaId}/estado-entrega",
            new { estadoEntrega = 3 });
        Assert.Equal(HttpStatusCode.NoContent, readyResponse.StatusCode);
    }

    [Fact]
    public async Task Venta_AnulateEndpoint_WithoutPermission_ReturnsForbidden()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver),
        };
        await factory.SeedUserWithPermissionsAsync("ventas-anulate-forbidden@test.local", permissions);
        using var client = await factory.CreateAuthenticatedClientAsync("ventas-anulate-forbidden@test.local");

        var (ventaId, _) = await CreateSaleForCancelAnulateAsync(factory, client);

        var response = await client.PostAsJsonAsync($"/api/v1/ventas/ventas/{ventaId}/anular", new
        {
            motivo = "Motivo de prueba",
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Venta_Previsualizacion_DevuelveCostoPrecioUtilidadYMargen()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Crear),
        };
        await factory.SeedUserWithPermissionsAsync("ventas-previsualizacion@test.local", permissions);
        using var client = await factory.CreateAuthenticatedClientAsync("ventas-previsualizacion@test.local");

        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync();
        var loteResponse = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = $"LOTE-PREV-{Guid.NewGuid():N}"[..20],
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            observacion = "Lote de previsualización",
            tipoTuesteCafeId = compra.TipoTuesteCafeId,
            consumos = new[] { new { compraCafeId = compra.CompraCafeId, pesoKg = 1m } },
            ingresos = new[]
            {
                new
                {
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    cantidadPaquetes = 5,
                },
            },
        });
        loteResponse.EnsureSuccessStatusCode();
        var loteId = (await loteResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["loteCafeId"];

        var precioResponse = await client.PostAsJsonAsync("/api/v1/ventas/precios", new
        {
            nombre = "Publico",
            presentacionCafeId = catalogs.Presentacion250Id,
            precio = 20_000m,
            estado = EstadoCatalogoCafe.Activo,
        });
        var precioId = (await precioResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["precioVentaId"];

        var response = await client.GetFromJsonAsync<PrevisualizacionResponse>(
            $"/api/v1/ventas/previsualizacion?loteCafeId={loteId}" +
            $"&presentacionCafeId={catalogs.Presentacion250Id}" +
            $"&tipoCafeId={catalogs.TipoGranoId}" +
            "&cantidad=2" +
            $"&precioVentaId={precioId}");

        Assert.NotNull(response);
        Assert.Equal(loteId, response!.LoteCafeId);
        Assert.Equal(2, response.CantidadPaquetes);
        Assert.Equal(20_000m, response.PrecioUnitario);
        Assert.Equal(40_000m, response.Subtotal);
        Assert.NotNull(response.CostoUnitarioProduccion);
        Assert.NotNull(response.CostoProduccionTotal);
        Assert.NotNull(response.CostoUnitarioMateriaPrima);
        Assert.NotNull(response.Utilidad);
        Assert.Equal(
            response.Subtotal - response.CostoProduccionTotal,
            response.Utilidad);
        Assert.NotNull(response.MargenPorcentaje);
        Assert.NotEqual((int)TipoCosteoAplicado.SinCosto, response.TipoCosteoAplicado);
        Assert.Null(response.Advertencia);
    }

    [Fact]
    public async Task Venta_Previsualizacion_LoteSinCosteo_DevuelveAdvertencia()
    {
        var factory = Factory;
        var permissions = new (string Modulo, string Accion)[]
        {
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
        };
        await factory.SeedUserWithPermissionsAsync("ventas-prev-sin-costo@test.local", permissions);
        using var client = await factory.CreateAuthenticatedClientAsync("ventas-prev-sin-costo@test.local");

        var historico = await factory.SeedLoteCafeHistoricoAsync(
            $"LOTE-PREV-SIN-{Guid.NewGuid():N}"[..20],
            cantidadPaquetes: 5,
            pesoUnitarioGramos: 250);
        var precioResponse = await client.PostAsJsonAsync("/api/v1/ventas/precios", new
        {
            nombre = "Publico",
            presentacionCafeId = historico.PresentacionCafeId,
            precio = 20_000m,
            estado = EstadoCatalogoCafe.Activo,
        });
        var precioId = (await precioResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["precioVentaId"];

        var response = await client.GetFromJsonAsync<PrevisualizacionResponse>(
            $"/api/v1/ventas/previsualizacion?loteCafeId={historico.LoteCafeId}" +
            $"&presentacionCafeId={historico.PresentacionCafeId}" +
            $"&tipoCafeId={historico.TipoCafeId}" +
            "&cantidad=1" +
            $"&precioVentaId={precioId}");

        Assert.NotNull(response);
        Assert.Equal((int)TipoCosteoAplicado.SinCosto, response!.TipoCosteoAplicado);
        Assert.Null(response.CostoUnitarioProduccion);
        Assert.Null(response.CostoProduccionTotal);
        Assert.Null(response.Utilidad);
        Assert.Null(response.MargenPorcentaje);
        Assert.Contains("no tiene costeo", response.Advertencia, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task VentasVendedores_WithoutViewPermission_ReturnsForbidden()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync(
            "ventas-vendedores-forbidden@test.local",
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync(
            "ventas-vendedores-forbidden@test.local");

        var response = await client.GetAsync("/api/v1/ventas/vendedores");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task VentasComisiones_WithoutViewPermission_ReturnsForbidden()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync(
            "ventas-comisiones-forbidden@test.local",
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync(
            "ventas-comisiones-forbidden@test.local");

        var response = await client.GetAsync("/api/v1/ventas/comisiones");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ReglasComision_CreateWithoutEditPermission_ReturnsForbidden()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync(
            "ventas-reglas-view@test.local",
            (Permissions.Modulos.VentasComisiones, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync(
            "ventas-reglas-view@test.local");

        var response = await client.PostAsJsonAsync("/api/v1/ventas/reglas-comision", new
        {
            nombre = "Regla sin permiso",
            modalidad = (int)ModalidadComision.PorcentajeVenta,
            valor = 5m,
            vigenteDesde = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).ToDateOnly(),
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Comisiones_PagarYAnular_ActualizaEstadoYConservaMonto()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync(
            "ventas-comisiones-admin@test.local",
            (Permissions.Modulos.VentasComisiones, Permissions.Actions.Ver),
            (Permissions.Modulos.VentasComisiones, Permissions.Actions.Editar),
            (Permissions.Modulos.VentasComisiones, Permissions.Actions.Anular));
        using var client = await factory.CreateAuthenticatedClientAsync(
            "ventas-comisiones-admin@test.local");

        var comisionId = await SeedComisionAsync(factory);

        var listado = await client.GetFromJsonAsync<ComisionResponse[]>(
            "/api/v1/ventas/comisiones");
        Assert.NotNull(listado);
        Assert.Single(listado!);
        Assert.Equal(100m, listado![0].Monto);

        var pagar = await client.PostAsJsonAsync(
            $"/api/v1/ventas/comisiones/{comisionId}/pagar",
            new
            {
                fechaPago = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
                referenciaPago = "TRF-ENDPOINT",
            });
        Assert.Equal(HttpStatusCode.NoContent, pagar.StatusCode);

        var pagada = await client.GetFromJsonAsync<ComisionResponse>(
            $"/api/v1/ventas/comisiones/{comisionId}");
        Assert.Equal((int)EstadoComision.Pagada, pagada!.EstadoComision);

        var anular = await client.PostAsJsonAsync(
            $"/api/v1/ventas/comisiones/{comisionId}/anular",
            new { motivo = "Reverso desde endpoint" });
        Assert.Equal(HttpStatusCode.NoContent, anular.StatusCode);

        var anulada = await client.GetFromJsonAsync<ComisionResponse>(
            $"/api/v1/ventas/comisiones/{comisionId}");
        Assert.Equal((int)EstadoComision.Anulada, anulada!.EstadoComision);
        Assert.Equal(100m, anulada.Monto);
        Assert.Equal("Reverso desde endpoint", anulada.MotivoAnulacion);
    }

    [Fact]
    public async Task Ventas_LotesEndpoint_DevuelveCodigoYFechaOrdenadosPorFechaDescendente()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync(
            "ventas-lotes-opciones@test.local",
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync(
            "ventas-lotes-opciones@test.local");

        var fechaAntigua = new DateTime(2024, 1, 10);
        var fechaMedia = new DateTime(2024, 2, 15);
        var fechaReciente = new DateTime(2024, 3, 20);
        var loteAntiguo = await SeedLoteParaVentaAsync(factory, "LOTE-OPC-ANTIGUO", fechaAntigua);
        var loteMedio = await SeedLoteParaVentaAsync(factory, "LOTE-OPC-MEDIO", fechaMedia);
        var loteReciente = await SeedLoteParaVentaAsync(factory, "LOTE-OPC-RECIENTE", fechaReciente);

        var response = await client.GetAsync("/api/v1/ventas/ventas/lotes");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var lotes = await response.Content.ReadFromJsonAsync<LoteOpcionResponse[]>();

        Assert.NotNull(lotes);
        Assert.Equal(
            new[] { loteReciente, loteMedio, loteAntiguo },
            lotes!.Select(lote => lote.LoteCafeId).ToArray());
        Assert.Equal("LOTE-OPC-RECIENTE", lotes[0].CodigoLote);
        Assert.Equal(fechaReciente, lotes[0].FechaProduccion);
        Assert.Equal("LOTE-OPC-ANTIGUO", lotes[2].CodigoLote);
        Assert.Equal(fechaAntigua, lotes[2].FechaProduccion);
    }

    [Fact]
    public async Task Ventas_FiltroLoteCafeId_DevuelveSoloVentasConDetalleDeEseLote()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync(
            "ventas-filtro-lote@test.local",
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync(
            "ventas-filtro-lote@test.local");

        var lote1 = await SeedLoteParaVentaAsync(factory, "LOTE-FILTRO-1", new DateTime(2024, 1, 1));
        var lote2 = await SeedLoteParaVentaAsync(factory, "LOTE-FILTRO-2", new DateTime(2024, 2, 1));
        var ventaLote1 = await SeedVentaParaFiltroAsync(factory, 10_001, lote1);
        await SeedVentaParaFiltroAsync(factory, 10_002, lote2);
        var ventaMixta = await SeedVentaParaFiltroAsync(factory, 10_003, lote1, lote2);

        var listado = await client.GetFromJsonAsync<VentaListadoDto>(
            $"/api/v1/ventas/ventas?loteCafeId={lote1}");

        Assert.NotNull(listado);
        Assert.Equal(2, listado!.Items.Count);
        Assert.Contains(listado.Items, venta => venta.VentaId == ventaLote1);
        Assert.Contains(listado.Items, venta => venta.VentaId == ventaMixta);
        Assert.All(
            listado.Items,
            venta => Assert.Contains("LOTE-FILTRO-1", venta.CodigosLote));
    }

    [Fact]
    public async Task Ventas_FiltroLoteCafeId_SinVentas_DevuelveListaVacia()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync(
            "ventas-filtro-lote-vacio@test.local",
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync(
            "ventas-filtro-lote-vacio@test.local");

        var loteConVenta = await SeedLoteParaVentaAsync(factory, "LOTE-FILTRO-CON", new DateTime(2024, 1, 1));
        var loteSinVentas = await SeedLoteParaVentaAsync(factory, "LOTE-FILTRO-SIN", new DateTime(2024, 2, 1));
        await SeedVentaParaFiltroAsync(factory, 10_101, loteConVenta);

        var listado = await client.GetFromJsonAsync<VentaListadoDto>(
            $"/api/v1/ventas/ventas?loteCafeId={loteSinVentas}");

        Assert.NotNull(listado);
        Assert.Empty(listado!.Items);
        Assert.Equal(0, listado.Total);
    }

    [Fact]
    public async Task Ventas_FiltroLoteCafeId_ExcluyeVentasConDetallesDeLoteNulo()
    {
        var factory = Factory;
        await factory.SeedUserWithPermissionsAsync(
            "ventas-filtro-lote-nulo@test.local",
            (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync(
            "ventas-filtro-lote-nulo@test.local");

        var lote = await SeedLoteParaVentaAsync(factory, "LOTE-FILTRO-NULO", new DateTime(2024, 1, 1));
        var ventaConLote = await SeedVentaParaFiltroAsync(factory, 10_201, lote);
        await SeedVentaParaFiltroAsync(factory, 10_202, (int?)null);

        var listado = await client.GetFromJsonAsync<VentaListadoDto>(
            $"/api/v1/ventas/ventas?loteCafeId={lote}");

        Assert.NotNull(listado);
        var venta = Assert.Single(listado!.Items);
        Assert.Equal(ventaConLote, venta.VentaId);
        Assert.Equal(new[] { "LOTE-FILTRO-NULO" }, venta.CodigosLote);
    }

    private static async Task<int> SeedLoteParaVentaAsync(
        ProyectoCafeApiFactory factory,
        string codigoLote,
        DateTime fechaProduccion)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var lote = new LoteCafeTerminado
        {
            CodigoLote = codigoLote,
            FechaProduccion = fechaProduccion.ToDateOnly(),
            Estado = EstadoLoteCafe.Activo,
            CreadoEn = DateTime.UtcNow,
        };
        db.LotesCafeTerminado.Add(lote);
        await db.SaveChangesAsync();
        return lote.LoteCafeId;
    }

    private static async Task<int> SeedVentaParaFiltroAsync(
        ProyectoCafeApiFactory factory,
        int numeroVenta,
        params int?[] loteCafeIds)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var now = DateTime.UtcNow;

        var presentacion = await db.PresentacionesCafe.FirstOrDefaultAsync();
        if (presentacion is null)
        {
            presentacion = new PresentacionCafe
            {
                Codigo = "FILTRO-250",
                Nombre = "Presentación filtro",
                PesoUnitarioGramos = 250,
                Estado = EstadoCatalogoCafe.Activo,
                CreadoEn = now,
            };
            db.PresentacionesCafe.Add(presentacion);
        }

        var tipoCafe = await db.TiposCafe.FirstOrDefaultAsync();
        if (tipoCafe is null)
        {
            tipoCafe = new TipoCafe
            {
                Codigo = "FILTRO-GRANO",
                Nombre = "Café filtro",
                Estado = EstadoCatalogoCafe.Activo,
                CreadoEn = now,
            };
            db.TiposCafe.Add(tipoCafe);
        }

        await db.SaveChangesAsync();

        var precio = await db.PreciosVenta
            .FirstOrDefaultAsync(p => p.PresentacionCafeId == presentacion.PresentacionCafeId);
        if (precio is null)
        {
            precio = new PrecioVenta
            {
                Nombre = "Precio filtro",
                PresentacionCafeId = presentacion.PresentacionCafeId,
                Precio = 100m,
                Estado = EstadoCatalogoCafe.Activo,
                CreadoEn = now,
            };
            db.PreciosVenta.Add(precio);
            await db.SaveChangesAsync();
        }

        var venta = new Venta
        {
            NumeroVenta = numeroVenta,
            FechaVenta = now,
            Total = loteCafeIds.Length * 100m,
            Estado = EstadoVenta.Registrada,
            EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
            CreadoEn = now,
            Detalles = loteCafeIds
                .Select(loteCafeId => new VentaDetalle
                {
                    PresentacionCafeId = presentacion.PresentacionCafeId,
                    TipoCafeId = tipoCafe.TipoCafeId,
                    PrecioVentaId = precio.PrecioVentaId,
                    LoteCafeId = loteCafeId,
                    CantidadPaquetes = 1,
                    PrecioUnitario = 100m,
                    Subtotal = 100m,
                    CreadoEn = now,
                })
                .ToList(),
        };
        db.Ventas.Add(venta);
        await db.SaveChangesAsync();
        return venta.VentaId;
    }

    private static async Task<int> SeedComisionAsync(ProyectoCafeApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var now = DateTime.UtcNow;

        var regla = new ReglaComision
        {
            Nombre = "Regla endpoint",
            Modalidad = ModalidadComision.PorcentajeVenta,
            Valor = 5m,
            VigenteDesde = new DateOnly(2020, 1, 1),
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        var vendedor = new Vendedor
        {
            Nombre = "Vendedor endpoint",
            ReglaComision = regla,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        db.ReglasComision.Add(regla);
        db.Vendedores.Add(vendedor);
        await db.SaveChangesAsync();

        var venta = new Venta
        {
            NumeroVenta = 90_001,
            FechaVenta = now,
            Total = 2_000m,
            Estado = EstadoVenta.Registrada,
            EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
            VendedorId = vendedor.VendedorId,
            CreadoEn = now,
        };
        db.Ventas.Add(venta);
        await db.SaveChangesAsync();

        var comision = new ComisionVenta
        {
            VentaId = venta.VentaId,
            VendedorId = vendedor.VendedorId,
            ReglaComisionId = regla.ReglaComisionId,
            VendedorNombreAplicado = vendedor.Nombre,
            ModalidadAplicada = ModalidadComision.PorcentajeVenta,
            ValorAplicado = 5m,
            BaseCalculo = 2_000m,
            Monto = 100m,
            EstadoComision = EstadoComision.Pendiente,
            FechaCalculo = now,
            CreadoEn = now,
        };
        db.ComisionesVenta.Add(comision);
        await db.SaveChangesAsync();

        return comision.ComisionVentaId;
    }

    private static async Task<int> SeedVendedorConComisionAsync(ProyectoCafeApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var now = DateTime.UtcNow;

        var regla = new ReglaComision
        {
            Nombre = $"Regla vendedor {Guid.NewGuid():N}"[..40],
            Modalidad = ModalidadComision.PorcentajeVenta,
            Valor = 5m,
            VigenteDesde = new DateOnly(2020, 1, 1),
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        db.ReglasComision.Add(regla);
        await db.SaveChangesAsync();

        var vendedor = new Vendedor
        {
            Nombre = $"Vendedor {Guid.NewGuid():N}"[..40],
            ReglaComisionId = regla.ReglaComisionId,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        db.Vendedores.Add(vendedor);
        await db.SaveChangesAsync();

        return vendedor.VendedorId;
    }

    private static async Task<(int VentaId, int LoteId)> CreateSaleForCancelAnulateAsync(
        ProyectoCafeApiFactory factory,
        HttpClient client,
        int? vendedorId = null,
        object[]? pagos = null)
    {
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        var compra = await factory.SeedCompraCafeConSaldoAsync();
        var loteResponse = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = $"LC{Guid.NewGuid():N}",
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            observacion = "Lote de prueba",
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
        loteResponse.EnsureSuccessStatusCode();
        var loteId = (await loteResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["loteCafeId"];

        await client.PostAsJsonAsync($"/api/v1/inventario/lotes/{loteId}/movimientos", new
        {
            tipoMovimiento = TipoMovimientoLoteCafe.Ingreso,
            presentacionCafeId = catalogs.Presentacion250Id,
            tipoCafeId = catalogs.TipoGranoId,
            cantidadPaquetes = 3,
            referencia = (string?)null,
            observacion = (string?)null,
        });

        var precioResponse = await client.PostAsJsonAsync("/api/v1/ventas/precios", new
        {
            nombre = "Publico",
            presentacionCafeId = catalogs.Presentacion250Id,
            precio = 20000m,
            estado = EstadoCatalogoCafe.Activo,
        });
        var precioId = (await precioResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["precioVentaId"];

        var createResponse = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            clienteId = (int?)null,
            vendedorId,
            fechaVenta = (DateTime?)null,
            observacion = (string?)null,
            pagos = pagos ?? Array.Empty<object>(),
            detalles = new[]
            {
                new
                {
                    loteCafeId = loteId,
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    precioVentaId = precioId,
                    cantidadPaquetes = 1,
                },
            },
        });
        createResponse.EnsureSuccessStatusCode();
        var ventaId = (await createResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["ventaId"];

        return (ventaId, loteId);
    }

    private sealed record VentaResponse(
        int VentaId,
        int NumeroVenta,
        decimal Total,
        int Estado,
        int EstadoEntrega,
        VentaDetalleResponse[] Detalles,
        int? VendedorId = null,
        string? VendedorNombre = null,
        ComisionResponse? Comision = null,
        decimal? CostoProduccionAplicado = null,
        decimal? UtilidadBruta = null,
        decimal? MargenBruto = null,
        int EstadoPago = 0,
        decimal MontoPagado = 0,
        decimal SaldoPendiente = 0,
        PagoResponse[]? Pagos = null);

    private sealed record PagoResponse(
        int PagoVentaId,
        decimal Monto,
        string MetodoPago,
        string? Referencia);

    private sealed record ValidationErrorsResponse(
        Dictionary<string, string[]> Errors);

    private sealed record VentaDetalleResponse(
        int CantidadPaquetes,
        decimal PrecioUnitario,
        decimal Subtotal,
        int? LoteCafeId = null,
        string? CodigoLote = null,
        decimal? CostoUnitarioMateriaPrimaAplicado = null,
        decimal? CostoUnitarioProduccionAplicado = null,
        decimal? CostoMateriaPrimaTotalAplicado = null,
        decimal? CostoProduccionTotalAplicado = null,
        int? TipoCosteoAplicado = null,
        decimal? UtilidadLinea = null,
        decimal? MargenLinea = null);

    private sealed record ComisionResponse(
        int ComisionVentaId,
        int VentaId,
        int VendedorId,
        int ModalidadAplicada,
        decimal ValorAplicado,
        decimal BaseCalculo,
        decimal Monto,
        int EstadoComision,
        string? MotivoAnulacion);

    private sealed record PrevisualizacionResponse(
        int LoteCafeId,
        int PresentacionCafeId,
        int TipoCafeId,
        int CantidadPaquetes,
        int? PrecioVentaId,
        decimal? PrecioUnitario,
        decimal? Subtotal,
        decimal? CostoUnitarioMateriaPrima,
        decimal? CostoMateriaPrimaTotal,
        decimal? CostoUnitarioProduccion,
        decimal? CostoProduccionTotal,
        decimal? Utilidad,
        decimal? MargenPorcentaje,
        int TipoCosteoAplicado,
        string? Advertencia);

    private sealed record LoteOpcionResponse(
        int LoteCafeId,
        string CodigoLote,
        DateTime FechaProduccion);

    private sealed record ExistenciaResponse(int CantidadPaquetes);
    private sealed record MovimientoResponse(
        int TipoMovimiento,
        int CantidadPaquetes,
        string? Referencia,
        int? UsuarioId,
        int? OrigenMovimiento = null);
}
