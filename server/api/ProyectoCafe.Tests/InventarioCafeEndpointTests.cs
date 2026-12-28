using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Application.DTOs.Inventario;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class InventarioCafeEndpointTests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    public InventarioCafeEndpointTests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }
    private static readonly (string Modulo, string Accion)[] AllInventoryPermissions =
    [
        (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
        (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Crear),
        (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Crear),
        (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Editar),
        (Permissions.Modulos.InventarioPresentaciones, Permissions.Actions.Eliminar),
        (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Crear),
        (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Editar),
        (Permissions.Modulos.InventarioTiposCafe, Permissions.Actions.Eliminar),
        (Permissions.Modulos.InventarioTiposTueste, Permissions.Actions.Ver),
        (Permissions.Modulos.InventarioTiposTueste, Permissions.Actions.Crear),
        (Permissions.Modulos.InventarioTiposTueste, Permissions.Actions.Editar),
        (Permissions.Modulos.InventarioTiposTueste, Permissions.Actions.Eliminar),
        (Permissions.Modulos.ComprasVariedades, Permissions.Actions.Ver),
        (Permissions.Modulos.ComprasVariedades, Permissions.Actions.Crear),
        (Permissions.Modulos.ComprasVariedades, Permissions.Actions.Editar),
        (Permissions.Modulos.ComprasVariedades, Permissions.Actions.Eliminar),
        (Permissions.Modulos.ComprasTipos, Permissions.Actions.Ver),
        (Permissions.Modulos.ComprasTipos, Permissions.Actions.Crear),
        (Permissions.Modulos.ComprasTipos, Permissions.Actions.Editar),
        (Permissions.Modulos.ComprasTipos, Permissions.Actions.Eliminar),
    ];

    [Fact]
    public async Task Lotes_CreateListAndDetail_ReturnPersistedValues()
    {
        var factory = Factory;
        using var client = await CreateInventoryClientAsync(factory, "inventory-admin@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        var loteId = await CreateLoteAsync(
            client, factory, "lote-001", catalogs.Presentacion250Id, catalogs.TipoGranoId);

        var lotes = await GetLotesAsync(client);
        var lote = Assert.Single(lotes);
        Assert.Equal(loteId, lote.LoteCafeId);
        Assert.Equal("LOTE-001", lote.CodigoLote);
        Assert.Equal(EstadoLoteCafe.Activo, lote.Estado);
        Assert.Equal(1, lote.TotalPaquetes);

        var detail = await GetLoteAsync(client, loteId);
        Assert.Equal("LOTE-001", detail.CodigoLote);
        Assert.Equal(
            ProyectoCafe.Application.Common.BusinessTime
                .ToBusinessDate(DateTime.UtcNow)
                .AddDays(-1)
                .AddMonths(3),
            detail.FechaVencimiento!.Value);

        var duplicateCompra = await factory.SeedCompraCafeConSaldoAsync();
        var duplicate = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = "LOTE-001",
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            observacion = "Observación de prueba",
            tipoTuesteCafeId = duplicateCompra.TipoTuesteCafeId,
            consumos = new[]
            {
                new { compraCafeId = duplicateCompra.CompraCafeId, pesoKg = 1m },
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

        await AssertValidationProblemAsync(duplicate, nameof(CreateLoteCafeRequest.CodigoLote));
    }

    [Fact]
    public async Task Ingresos_SeAcumulanParaLaMismaCombinacion()
    {
        var factory = Factory;
        using var client = await CreateInventoryClientAsync(factory, "inventory-admin@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var loteId = await CreateLoteAsync(
            client, factory, "LOTE-ACUMULADO", catalogs.Presentacion250Id, catalogs.TipoGranoId);

        var first = await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Ingreso,
            catalogs.Presentacion250Id, catalogs.TipoGranoId, 10);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Ingreso,
            catalogs.Presentacion250Id, catalogs.TipoGranoId, 5);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);

        var existencias = await GetExistenciasAsync(client, loteId);
        var existencia = Assert.Single(existencias);
        Assert.Equal(16, existencia.CantidadPaquetes);
        Assert.Equal(250, existencia.PesoUnitarioGramos);
        Assert.Equal(4.000m, existencia.PesoNetoKg);

        var movimientos = await GetMovimientosAsync(client, loteId);
        Assert.Equal(3, movimientos.Length);
        Assert.All(movimientos, movimiento =>
            Assert.Equal(TipoMovimientoLoteCafe.Ingreso, movimiento.TipoMovimiento));

        var detail = await GetLoteAsync(client, loteId);
        Assert.Equal(16, detail.TotalPaquetes);
        Assert.Equal(4.000m, detail.TotalPesoNetoKg);
        Assert.Equal(EstadoLoteCafe.Activo, detail.Estado);
    }

    [Fact]
    public async Task MultiplesCombinaciones_SeRegistranYTotalizanIndependientemente()
    {
        var factory = Factory;
        using var client = await CreateInventoryClientAsync(factory, "inventory-admin@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var loteId = await CreateLoteAsync(
            client, factory, "LOTE-COMBINADO", catalogs.Presentacion250Id, catalogs.TipoGranoId);

        Assert.Equal(HttpStatusCode.Created, (await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Ingreso,
            catalogs.Presentacion250Id, catalogs.TipoGranoId, 10)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Ingreso,
            catalogs.Presentacion454Id, catalogs.TipoMolidoId, 4)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Ingreso,
            catalogs.Presentacion250Id, catalogs.TipoMolidoId, 2)).StatusCode);

        var existencias = await GetExistenciasAsync(client, loteId);
        Assert.Equal(3, existencias.Length);

        var grano250 = existencias.Single(x =>
            x.PresentacionCodigo == "250G" && x.TipoCafeCodigo == "GRANO");
        var molido454 = existencias.Single(x =>
            x.PresentacionCodigo == "454G" && x.TipoCafeCodigo == "MOLIDO");
        var molido250 = existencias.Single(x =>
            x.PresentacionCodigo == "250G" && x.TipoCafeCodigo == "MOLIDO");

        Assert.Equal(11, grano250.CantidadPaquetes);
        Assert.Equal(2.750m, grano250.PesoNetoKg);
        Assert.Equal(4, molido454.CantidadPaquetes);
        Assert.Equal(1.816m, molido454.PesoNetoKg);
        Assert.Equal(2, molido250.CantidadPaquetes);

        var detail = await GetLoteAsync(client, loteId);
        Assert.Equal(17, detail.TotalPaquetes);
        Assert.Equal(5.066m, detail.TotalPesoNetoKg);

        var resumen = Assert.Single(await GetLotesAsync(client));
        Assert.Equal(17, resumen.TotalPaquetes);
        Assert.Equal(5.066m, resumen.TotalPesoNetoKg);
    }

    [Fact]
    public async Task ExistenciasGlobales_y_MovimientosPorReferencia_AgrupanVariosLotes()
    {
        var factory = Factory;
        using var client = await CreateInventoryClientAsync(factory, "inventory-global@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var loteA = await CreateLoteAsync(
            client, factory, "LOTE-GLOBAL-A", catalogs.Presentacion250Id, catalogs.TipoGranoId);
        var loteB = await CreateLoteAsync(
            client, factory, "LOTE-GLOBAL-B", catalogs.Presentacion250Id, catalogs.TipoGranoId);

        const string referencia = "VENTA-999";
        Assert.Equal(
            HttpStatusCode.Created,
            (await RegisterMovementAsync(
                client,
                loteA,
                TipoMovimientoLoteCafe.Ingreso,
                catalogs.Presentacion250Id,
                catalogs.TipoGranoId,
                1,
                referencia: referencia)).StatusCode);
        Assert.Equal(
            HttpStatusCode.Created,
            (await RegisterMovementAsync(
                client,
                loteB,
                TipoMovimientoLoteCafe.Ingreso,
                catalogs.Presentacion250Id,
                catalogs.TipoGranoId,
                2,
                referencia: referencia)).StatusCode);

        var existencias = await client.GetFromJsonAsync<ExistenciaCafeDto[]>(
            "/api/v1/inventario/existencias");
        Assert.NotNull(existencias);
        Assert.Equal(2, existencias!.Length);
        Assert.Contains(existencias, x => x.LoteCafeId == loteA && x.CantidadPaquetes == 2);
        Assert.Contains(existencias, x => x.LoteCafeId == loteB && x.CantidadPaquetes == 3);

        var movimientos = await client.GetFromJsonAsync<MovimientoCafeDto[]>(
            $"/api/v1/inventario/movimientos?referencia={Uri.EscapeDataString(referencia)}");
        Assert.NotNull(movimientos);
        Assert.Equal(2, movimientos!.Length);
        Assert.All(movimientos, movimiento => Assert.Equal(referencia, movimiento.Referencia));
        Assert.Contains(movimientos, movimiento => movimiento.LoteCafeId == loteA);
        Assert.Contains(movimientos, movimiento => movimiento.LoteCafeId == loteB);

        var missingReference = await client.GetAsync("/api/v1/inventario/movimientos");
        Assert.Equal(HttpStatusCode.BadRequest, missingReference.StatusCode);
    }

    [Fact]
    public async Task Salidas_ReducenExistenciasYActualizanEstadoDelLote()
    {
        var factory = Factory;
        using var client = await CreateInventoryClientAsync(factory, "inventory-admin@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var loteId = await CreateLoteAsync(
            client, factory, "LOTE-SALIDAS", catalogs.Presentacion250Id, catalogs.TipoGranoId);

        await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Ingreso,
            catalogs.Presentacion250Id, catalogs.TipoGranoId, 9);

        var salida = await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Salida,
            catalogs.Presentacion250Id, catalogs.TipoGranoId, 4);
        Assert.Equal(HttpStatusCode.Created, salida.StatusCode);

        var existencia = Assert.Single(await GetExistenciasAsync(client, loteId));
        Assert.Equal(6, existencia.CantidadPaquetes);

        await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Salida,
            catalogs.Presentacion250Id, catalogs.TipoGranoId, 6);

        var detail = await GetLoteAsync(client, loteId);
        Assert.Equal(0, detail.TotalPaquetes);
        Assert.Equal(EstadoLoteCafe.Agotado, detail.Estado);

        await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Ingreso,
            catalogs.Presentacion250Id, catalogs.TipoGranoId, 2);

        detail = await GetLoteAsync(client, loteId);
        Assert.Equal(2, detail.TotalPaquetes);
        Assert.Equal(EstadoLoteCafe.Activo, detail.Estado);
    }

    [Fact]
    public async Task MovimientoInvalido_NoRegistraMovimientoNiModificaExistencias()
    {
        var factory = Factory;
        using var client = await CreateInventoryClientAsync(factory, "inventory-admin@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var loteId = await CreateLoteAsync(
            client, factory, "LOTE-TRANSACCION", catalogs.Presentacion250Id, catalogs.TipoGranoId);

        await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Ingreso,
            catalogs.Presentacion250Id, catalogs.TipoGranoId, 3);

        var salidaInsuficiente = await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Salida,
            catalogs.Presentacion250Id, catalogs.TipoGranoId, 5);
        await AssertValidationProblemAsync(
            salidaInsuficiente, nameof(RegistrarMovimientoRequest.CantidadPaquetes));

        var cantidadCero = await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Ingreso,
            catalogs.Presentacion250Id, catalogs.TipoGranoId, 0);
        await AssertValidationProblemAsync(
            cantidadCero, nameof(RegistrarMovimientoRequest.CantidadPaquetes));

        var presentacionInexistente = await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Ingreso,
            999999, catalogs.TipoGranoId, 1);
        await AssertValidationProblemAsync(
            presentacionInexistente, nameof(RegistrarMovimientoRequest.PresentacionCafeId));

        var tipoInexistente = await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Ingreso,
            catalogs.Presentacion250Id, 999999, 1);
        await AssertValidationProblemAsync(
            tipoInexistente, nameof(RegistrarMovimientoRequest.TipoCafeId));

        var loteInexistente = await RegisterMovementAsync(
            client, 999999, TipoMovimientoLoteCafe.Ingreso,
            catalogs.Presentacion250Id, catalogs.TipoGranoId, 1);
        Assert.Equal(HttpStatusCode.NotFound, loteInexistente.StatusCode);

        var existencia = Assert.Single(await GetExistenciasAsync(client, loteId));
        Assert.Equal(4, existencia.CantidadPaquetes);
        Assert.Equal(2, (await GetMovimientosAsync(client, loteId)).Length);

        await factory.SetLoteCafeEstadoAsync(loteId, EstadoLoteCafe.Bloqueado);
        var loteBloqueado = await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Salida,
            catalogs.Presentacion250Id, catalogs.TipoGranoId, 1);
        await AssertValidationProblemAsync(loteBloqueado, "Estado");

        existencia = Assert.Single(await GetExistenciasAsync(client, loteId));
        Assert.Equal(4, existencia.CantidadPaquetes);
        Assert.Equal(2, (await GetMovimientosAsync(client, loteId)).Length);
    }

    [Fact]
    public async Task Ajustes_RequierenJustificacionYRespetanElSaldo()
    {
        var factory = Factory;
        using var client = await CreateInventoryClientAsync(factory, "inventory-admin@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var loteId = await CreateLoteAsync(
            client, factory, "LOTE-AJUSTES", catalogs.Presentacion250Id, catalogs.TipoGranoId);

        await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Ingreso,
            catalogs.Presentacion250Id, catalogs.TipoGranoId, 9);

        var positivo = await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.AjustePositivo,
            catalogs.Presentacion250Id, catalogs.TipoGranoId, 2, "Corrección de conteo");
        Assert.Equal(HttpStatusCode.Created, positivo.StatusCode);

        var negativo = await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.AjusteNegativo,
            catalogs.Presentacion250Id, catalogs.TipoGranoId, 5, "Merma detectada");
        Assert.Equal(HttpStatusCode.Created, negativo.StatusCode);

        var sinJustificacion = await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.AjustePositivo,
            catalogs.Presentacion250Id, catalogs.TipoGranoId, 1);
        await AssertValidationProblemAsync(
            sinJustificacion, nameof(RegistrarMovimientoRequest.Observacion));

        var negativoInsuficiente = await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.AjusteNegativo,
            catalogs.Presentacion250Id, catalogs.TipoGranoId, 100, "Merma");
        await AssertValidationProblemAsync(
            negativoInsuficiente, nameof(RegistrarMovimientoRequest.CantidadPaquetes));

        var existencia = Assert.Single(await GetExistenciasAsync(client, loteId));
        Assert.Equal(7, existencia.CantidadPaquetes);

        var movimientos = await GetMovimientosAsync(client, loteId);
        Assert.Equal(4, movimientos.Length);
        Assert.Contains(movimientos, x => x.TipoMovimiento == TipoMovimientoLoteCafe.AjustePositivo);
        Assert.Contains(movimientos, x => x.TipoMovimiento == TipoMovimientoLoteCafe.AjusteNegativo);
    }

    [Fact]
    public async Task CatalogosInactivos_NoAdmitenMovimientos()
    {
        var factory = Factory;
        using var client = await CreateInventoryClientAsync(factory, "inventory-admin@test.local");
        var presentacionActiva = await factory.SeedPresentacionCafeAsync("250G", "250 g", 250);
        var presentacionInactiva = await factory.SeedPresentacionCafeAsync(
            "454G", "454 g", 454, EstadoCatalogoCafe.Inactivo);
        var tipoActivo = await factory.SeedTipoCafeAsync("GRANO", "Grano");
        var tipoInactivo = await factory.SeedTipoCafeAsync(
            "MOLIDO", "Molido", EstadoCatalogoCafe.Inactivo);
        var loteId = await CreateLoteAsync(
            client, factory, "LOTE-CATALOGOS", presentacionActiva, tipoActivo);

        var presentacionInvalida = await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Ingreso,
            presentacionInactiva, tipoActivo, 1);
        await AssertValidationProblemAsync(
            presentacionInvalida, nameof(RegistrarMovimientoRequest.PresentacionCafeId));

        var tipoInvalido = await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Ingreso,
            presentacionActiva, tipoInactivo, 1);
        await AssertValidationProblemAsync(
            tipoInvalido, nameof(RegistrarMovimientoRequest.TipoCafeId));

        var movimientos = await GetMovimientosAsync(client, loteId);
        var existencia = Assert.Single(await GetExistenciasAsync(client, loteId));
        Assert.Single(movimientos);
        Assert.Equal(1, existencia.CantidadPaquetes);
    }

    [Fact]
    public async Task FechasYReferencias_SeValidan()
    {
        var factory = Factory;
        using var client = await CreateInventoryClientAsync(factory, "inventory-admin@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        var produccionFutura = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = "LOTE-FUTURO",
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(1).ToDateOnly(),
        });
        await AssertValidationProblemAsync(
            produccionFutura, nameof(CreateLoteCafeRequest.FechaProduccion));

        var fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-10);
        var envasadoInvalido = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = "LOTE-ENVASADO",
            fechaProduccion,
            fechaEnvasado = fechaProduccion.AddDays(-1).ToDateOnly(),
        });
        await AssertValidationProblemAsync(
            envasadoInvalido, nameof(CreateLoteCafeRequest.FechaEnvasado));

        var loteId = await CreateLoteAsync(
            client, factory, "LOTE-FECHAS", catalogs.Presentacion250Id, catalogs.TipoGranoId);
        var movimientoFuturo = await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Ingreso,
            catalogs.Presentacion250Id, catalogs.TipoGranoId, 1,
            fechaMovimiento: DateTime.UtcNow.AddDays(1));
        await AssertValidationProblemAsync(
            movimientoFuturo, nameof(RegistrarMovimientoRequest.FechaMovimiento));

        var movimientoAntesDeProduccion = await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Ingreso,
            catalogs.Presentacion250Id, catalogs.TipoGranoId, 1,
            fechaMovimiento: DateTime.UtcNow.AddDays(-20));
        await AssertValidationProblemAsync(
            movimientoAntesDeProduccion, nameof(RegistrarMovimientoRequest.FechaMovimiento));
    }

    [Fact]
    public async Task Presentacion_ConservaHistorialYNoSeEliminaConStock()
    {
        var factory = Factory;
        using var client = await CreateInventoryClientAsync(factory, "inventory-admin@test.local");

        var presentacionId = await CreatePresentacionAsync(client, "250G", "250 g", 250);
        var tipoId = await CreateTipoCafeAsync(client, "GRANO", "Grano");
        var loteId = await CreateLoteAsync(
            client, factory, "LOTE-PRESENTACION", presentacionId, tipoId);

        await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Ingreso,
            presentacionId, tipoId, 9);

        var pesoConHistorial = await client.PutAsJsonAsync(
            $"/api/v1/inventario/presentaciones/{presentacionId}",
            new { codigo = "250G", nombre = "250 g", pesoUnitarioGramos = 300 });
        await AssertValidationProblemAsync(
            pesoConHistorial, nameof(UpsertPresentacionCafeRequest.PesoUnitarioGramos));

        var inactivarConStock = await client.PutAsJsonAsync(
            $"/api/v1/inventario/presentaciones/{presentacionId}",
            new
            {
                codigo = "250G",
                nombre = "250 g",
                pesoUnitarioGramos = 250,
                estado = (int)EstadoCatalogoCafe.Inactivo,
            });
        await AssertValidationProblemAsync(
            inactivarConStock, nameof(UpsertPresentacionCafeRequest.Estado));

        var eliminarConStock = await client.DeleteAsync(
            $"/api/v1/inventario/presentaciones/{presentacionId}");
        await AssertValidationProblemAsync(eliminarConStock, "Estado");

        await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Salida,
            presentacionId, tipoId, 10);

        var eliminarSinStock = await client.DeleteAsync(
            $"/api/v1/inventario/presentaciones/{presentacionId}");
        Assert.Equal(HttpStatusCode.NoContent, eliminarSinStock.StatusCode);

        var presentaciones = await client.GetFromJsonAsync<PresentacionCafeDto[]>(
            "/api/v1/inventario/presentaciones");
        Assert.NotNull(presentaciones);
        Assert.DoesNotContain(presentaciones!, x => x.PresentacionCafeId == presentacionId);

        var movimientoConEliminada = await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Ingreso,
            presentacionId, tipoId, 1);
        await AssertValidationProblemAsync(
            movimientoConEliminada, nameof(RegistrarMovimientoRequest.PresentacionCafeId));
    }

    [Fact]
    public async Task TipoCafe_NoSeEliminaConStockYSePuedeEliminarAlAgotarse()
    {
        var factory = Factory;
        using var client = await CreateInventoryClientAsync(factory, "inventory-admin@test.local");

        var presentacionId = await factory.SeedPresentacionCafeAsync("250G", "250 g", 250);
        var tipoId = await CreateTipoCafeAsync(client, "GRANO", "Grano");
        var loteId = await CreateLoteAsync(
            client, factory, "LOTE-TIPO", presentacionId, tipoId);

        await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Ingreso,
            presentacionId, tipoId, 4);

        var eliminarConStock = await client.DeleteAsync($"/api/v1/inventario/tipos-cafe/{tipoId}");
        await AssertValidationProblemAsync(eliminarConStock, "Estado");

        await RegisterMovementAsync(
            client, loteId, TipoMovimientoLoteCafe.Salida,
            presentacionId, tipoId, 5);

        var eliminarSinStock = await client.DeleteAsync($"/api/v1/inventario/tipos-cafe/{tipoId}");
        Assert.Equal(HttpStatusCode.NoContent, eliminarSinStock.StatusCode);
    }

    [Fact]
    public async Task Catalogos_ValidanCodigosDuplicados()
    {
        var factory = Factory;
        using var client = await CreateInventoryClientAsync(factory, "inventory-admin@test.local");

        await CreatePresentacionAsync(client, "250G", "250 g", 250);
        var duplicatePresentacion = await client.PostAsJsonAsync(
            "/api/v1/inventario/presentaciones",
            new { codigo = "250G", nombre = "Otro nombre", pesoUnitarioGramos = 250 });
        await AssertValidationProblemAsync(
            duplicatePresentacion, nameof(UpsertPresentacionCafeRequest.Codigo));

        await CreateTipoCafeAsync(client, "GRANO", "Grano");
        var duplicateTipo = await client.PostAsJsonAsync(
            "/api/v1/inventario/tipos-cafe",
            new { codigo = "GRANO", nombre = "Otro tipo" });
        await AssertValidationProblemAsync(
            duplicateTipo, nameof(UpsertTipoCafeRequest.Codigo));
    }

    [Fact]
    public async Task Endpoints_RequierenAutenticacionPermisosYCsfr()
    {
        var factory = Factory;
        using var anonymous = factory.CreateClient();

        var unauthorized = await anonymous.GetAsync("/api/v1/inventario/lotes");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

        await factory.SeedUserWithPermissionsAsync(
            "inventory-viewer@test.local",
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver));
        using var viewer = await factory.CreateAuthenticatedClientAsync("inventory-viewer@test.local");

        var list = await viewer.GetAsync("/api/v1/inventario/lotes");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);

        var forbiddenCreate = await viewer.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = "LOTE-SIN-PERMISO",
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
        });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenCreate.StatusCode);

        var forbiddenExistencias = await viewer.GetAsync("/api/v1/inventario/lotes/1/existencias");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenExistencias.StatusCode);

        await factory.SeedUserWithPermissionsAsync(
            "inventory-writer@test.local",
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear));
        using var writerWithoutCsrf = await factory.CreateAuthenticatedClientAsync(
            "inventory-writer@test.local",
            csrfTokenOverride: string.Empty);

        var missingCsrf = await writerWithoutCsrf.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = "LOTE-SIN-CSRF",
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
        });
        Assert.Equal(HttpStatusCode.Forbidden, missingCsrf.StatusCode);
    }

    [Fact]
    public async Task Variedades_CreateListUpdateDeleteAndDuplicates_Work()
    {
        var factory = Factory;
        using var client = await CreateInventoryClientAsync(factory, "variedades-admin@test.local");

        var create = await client.PostAsJsonAsync("/api/v1/compras/variedades", new
        {
            codigo = "VAR-1",
            nombre = "Variedad 1",
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var createdBody = await create.Content.ReadFromJsonAsync<Dictionary<string, int>>();
        var variedadId = createdBody!["variedadCafeId"];

        var duplicate = await client.PostAsJsonAsync("/api/v1/compras/variedades", new
        {
            codigo = "VAR-1",
            nombre = "Otra variedad",
        });
        await AssertValidationProblemAsync(duplicate, nameof(UpsertVariedadCafeRequest.Codigo));

        var update = await client.PutAsJsonAsync(
            $"/api/v1/compras/variedades/{variedadId}",
            new { codigo = "VAR-1", nombre = "Variedad Uno", estado = (int)EstadoCatalogoCafe.Inactivo });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var delete = await client.DeleteAsync($"/api/v1/compras/variedades/{variedadId}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var list = await client.GetFromJsonAsync<VariedadCafeDto[]>("/api/v1/compras/variedades");
        Assert.NotNull(list);
        Assert.DoesNotContain(list!, x => x.VariedadCafeId == variedadId);
    }

    [Fact]
    public async Task CatalogosRetirados_YaNoExistenEnInventario()
    {
        var factory = Factory;
        using var client = await CreateInventoryClientAsync(factory, "retirados@test.local");

        var variedades = await client.GetAsync("/api/v1/inventario/variedades");
        var tiposProceso = await client.GetAsync("/api/v1/inventario/tipos-proceso");

        Assert.Equal(HttpStatusCode.NotFound, variedades.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, tiposProceso.StatusCode);
    }

    [Fact]
    public async Task TiposTueste_CreateListUpdateDeleteAndDuplicates_Work()
    {
        var factory = Factory;
        using var client = await CreateInventoryClientAsync(factory, "tipos-tueste-admin@test.local");

        var create = await client.PostAsJsonAsync("/api/v1/inventario/tipos-tueste", new
        {
            codigo = "TUESTE-1",
            nombre = "Tueste medio",
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var createdBody = await create.Content.ReadFromJsonAsync<Dictionary<string, int>>();
        var tipoTuesteId = createdBody!["tipoTuesteCafeId"];

        var duplicate = await client.PostAsJsonAsync("/api/v1/inventario/tipos-tueste", new
        {
            codigo = "TUESTE-1",
            nombre = "Otro tueste",
        });
        await AssertValidationProblemAsync(duplicate, nameof(UpsertTipoTuesteCafeRequest.Codigo));

        var update = await client.PutAsJsonAsync(
            $"/api/v1/inventario/tipos-tueste/{tipoTuesteId}",
            new { codigo = "TUESTE-1", nombre = "Tueste medio-alto", estado = (int)EstadoCatalogoCafe.Inactivo });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var delete = await client.DeleteAsync($"/api/v1/inventario/tipos-tueste/{tipoTuesteId}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var list = await client.GetFromJsonAsync<TipoTuesteCafeDto[]>("/api/v1/inventario/tipos-tueste");
        Assert.NotNull(list);
        Assert.DoesNotContain(list!, x => x.TipoTuesteCafeId == tipoTuesteId);
    }

    [Fact]
    public async Task Lotes_CreateWithConsumos_DerivaVariedadYProceso()
    {
        var factory = Factory;
        using var client = await CreateInventoryClientAsync(factory, "lote-catalogos@test.local");
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        var loteResponse = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = "LOTE-CATALOGOS",
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            observacion = "Observación de prueba",
            tipoTuesteCafeId = compra.TipoTuesteCafeId,
            consumos = new[]
            {
                new { compraCafeId = compra.CompraCafeId, pesoKg = 30m },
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
        Assert.Equal(HttpStatusCode.Created, loteResponse.StatusCode);
        var loteId = (await loteResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["loteCafeId"];

        var detail = await GetLoteAsync(client, loteId);
        Assert.Equal(compra.VariedadCafeId, detail.VariedadCafeId);
        Assert.Equal(compra.TipoTuesteCafeId, detail.TipoTuesteCafeId);
        Assert.Equal(compra.TipoCompraCafeId, detail.TipoCompraCafeId);
        Assert.False(detail.EsMezcla);
        Assert.Equal(30m, detail.PesoMateriaPrimaKg);
        Assert.True(detail.TrazabilidadCompleta);
        Assert.Single(detail.Variedades);
        Assert.Single(detail.TiposCompra);
        Assert.Single(detail.Consumos);

        var sinConsumos = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = "LOTE-SIN-CONSUMOS",
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            observacion = "Sin materia prima",
            tipoTuesteCafeId = compra.TipoTuesteCafeId,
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
        await AssertValidationProblemAsync(
            sinConsumos,
            nameof(CreateLoteCafeRequest.Consumos));

        var sinIngresos = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = "LOTE-SIN-INGRESOS",
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            observacion = "Sin líneas de ingreso",
            tipoTuesteCafeId = compra.TipoTuesteCafeId,
            consumos = new[]
            {
                new { compraCafeId = compra.CompraCafeId, pesoKg = 1m },
            },
        });
        await AssertValidationProblemAsync(
            sinIngresos,
            nameof(CreateLoteCafeRequest.Ingresos));
    }

    [Fact]
    public async Task Lotes_MantienenProduccionInicialPorPresentacionTrasVenta_YConservanExistenciasEHistorial()
    {
        var factory = Factory;
        var permissions = AllInventoryPermissions
            .Concat(new[]
            {
                (Permissions.Modulos.VentasVentas, Permissions.Actions.Ver),
                (Permissions.Modulos.VentasVentas, Permissions.Actions.Crear),
                (Permissions.Modulos.VentasPrecios, Permissions.Actions.Ver),
                (Permissions.Modulos.VentasPrecios, Permissions.Actions.Crear),
            })
            .ToArray();
        await factory.SeedUserWithPermissionsAsync("inventory-sales@test.local", permissions);
        using var client = await factory.CreateAuthenticatedClientAsync("inventory-sales@test.local");
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        var loteResponse = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = "LOTE-PRODUCCION-INICIAL",
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            observacion = "Lote con varias presentaciones",
            tipoTuesteCafeId = compra.TipoTuesteCafeId,
            consumos = new[]
            {
                new { compraCafeId = compra.CompraCafeId, pesoKg = 10m },
            },
            ingresos = new[]
            {
                new
                {
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    cantidadPaquetes = 10,
                },
                new
                {
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoMolidoId,
                    cantidadPaquetes = 5,
                },
                new
                {
                    presentacionCafeId = catalogs.Presentacion454Id,
                    tipoCafeId = catalogs.TipoMolidoId,
                    cantidadPaquetes = 4,
                },
            },
        });
        Assert.Equal(HttpStatusCode.Created, loteResponse.StatusCode);
        var loteId = (await loteResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["loteCafeId"];

        var precio250Response = await client.PostAsJsonAsync("/api/v1/ventas/precios", new
        {
            nombre = "Precio 250",
            presentacionCafeId = catalogs.Presentacion250Id,
            precio = 20_000m,
            estado = EstadoCatalogoCafe.Activo,
        });
        Assert.Equal(HttpStatusCode.Created, precio250Response.StatusCode);
        var precio250Id = (await precio250Response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["precioVentaId"];

        var precio454Response = await client.PostAsJsonAsync("/api/v1/ventas/precios", new
        {
            nombre = "Precio 454",
            presentacionCafeId = catalogs.Presentacion454Id,
            precio = 30_000m,
            estado = EstadoCatalogoCafe.Activo,
        });
        Assert.Equal(HttpStatusCode.Created, precio454Response.StatusCode);
        var precio454Id = (await precio454Response.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["precioVentaId"];

        var ventaResponse = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            clienteId = (int?)null,
            fechaVenta = (DateTime?)null,
            observacion = "Venta que agota la presentación de 454 g",
            detalles = new[]
            {
                new
                {
                    loteCafeId = loteId,
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    precioVentaId = precio250Id,
                    cantidadPaquetes = 2,
                },
                new
                {
                    loteCafeId = loteId,
                    presentacionCafeId = catalogs.Presentacion454Id,
                    tipoCafeId = catalogs.TipoMolidoId,
                    precioVentaId = precio454Id,
                    cantidadPaquetes = 4,
                },
            },
        });
        Assert.Equal(HttpStatusCode.Created, ventaResponse.StatusCode);

        var lote = Assert.Single(await GetLotesAsync(client));
        Assert.Equal(loteId, lote.LoteCafeId);
        Assert.Equal(13, lote.TotalPaquetes);
        Assert.Equal(2, lote.PaquetesProduccionInicial.Count);
        var paquete250 = lote.PaquetesProduccionInicial.Single(
            x => x.PresentacionCafeId == catalogs.Presentacion250Id);
        Assert.Equal(250, paquete250.PesoUnitarioGramos);
        Assert.Equal(15, paquete250.CantidadPaquetes);
        var paquete454 = lote.PaquetesProduccionInicial.Single(
            x => x.PresentacionCafeId == catalogs.Presentacion454Id);
        Assert.Equal(454, paquete454.PesoUnitarioGramos);
        Assert.Equal(4, paquete454.CantidadPaquetes);

        var existencias = await GetExistenciasAsync(client, loteId);
        Assert.Equal(3, existencias.Length);
        Assert.Equal(
            8,
            existencias.Single(x =>
                x.PresentacionCafeId == catalogs.Presentacion250Id &&
                x.TipoCafeId == catalogs.TipoGranoId).CantidadPaquetes);
        Assert.Equal(
            5,
            existencias.Single(x =>
                x.PresentacionCafeId == catalogs.Presentacion250Id &&
                x.TipoCafeId == catalogs.TipoMolidoId).CantidadPaquetes);
        Assert.Equal(
            0,
            existencias.Single(x =>
                x.PresentacionCafeId == catalogs.Presentacion454Id &&
                x.TipoCafeId == catalogs.TipoMolidoId).CantidadPaquetes);

        var movimientos = await GetMovimientosAsync(client, loteId);
        Assert.Equal(5, movimientos.Length);
        Assert.Equal(
            3,
            movimientos.Count(x => x.OrigenMovimiento == OrigenMovimientoLoteCafe.ProduccionInicial));
        Assert.Equal(
            2,
            movimientos.Count(x =>
                x.OrigenMovimiento == OrigenMovimientoLoteCafe.Venta &&
                x.TipoMovimiento == TipoMovimientoLoteCafe.Salida));

        var ventaSinStock = await client.PostAsJsonAsync("/api/v1/ventas/ventas", new
        {
            clienteId = (int?)null,
            fechaVenta = (DateTime?)null,
            observacion = "Venta rechazada por falta de stock",
            detalles = new[]
            {
                new
                {
                    loteCafeId = loteId,
                    presentacionCafeId = catalogs.Presentacion454Id,
                    tipoCafeId = catalogs.TipoMolidoId,
                    precioVentaId = precio454Id,
                    cantidadPaquetes = 1,
                },
            },
        });
        Assert.Equal(HttpStatusCode.BadRequest, ventaSinStock.StatusCode);
        Assert.Equal(5, (await GetMovimientosAsync(client, loteId)).Length);
        Assert.Equal(
            0,
            (await GetExistenciasAsync(client, loteId))
                .Single(x =>
                    x.PresentacionCafeId == catalogs.Presentacion454Id &&
                    x.TipoCafeId == catalogs.TipoMolidoId)
                .CantidadPaquetes);
    }

    private static async Task<HttpClient> CreateInventoryClientAsync(
        ProyectoCafeApiFactory factory,
        string email)
    {
        await factory.SeedUserWithPermissionsAsync(email, AllInventoryPermissions);
        return await factory.CreateAuthenticatedClientAsync(email);
    }

    private static async Task<int> CreateLoteAsync(
        HttpClient client,
        ProyectoCafeApiFactory factory,
        string codigoLote,
        int presentacionCafeId,
        int tipoCafeId)
    {
        var compra = await factory.SeedCompraCafeConSaldoAsync();

        var response = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote,
            fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            observacion = "Observación de prueba",
            tipoTuesteCafeId = compra.TipoTuesteCafeId,
            consumos = new[]
            {
                new { compraCafeId = compra.CompraCafeId, pesoKg = 1m },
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
        var body = await response.Content.ReadFromJsonAsync<LoteCreadoResponse>();
        Assert.NotNull(body);
        return body!.LoteCafeId;
    }

    private static async Task<int> CreatePresentacionAsync(
        HttpClient client,
        string codigo,
        string nombre,
        int pesoUnitarioGramos)
    {
        var response = await client.PostAsJsonAsync("/api/v1/inventario/presentaciones", new
        {
            codigo,
            nombre,
            pesoUnitarioGramos,
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<PresentacionCreadaResponse>();
        Assert.NotNull(body);
        return body!.PresentacionCafeId;
    }

    private static async Task<int> CreateTipoCafeAsync(
        HttpClient client,
        string codigo,
        string nombre)
    {
        var response = await client.PostAsJsonAsync("/api/v1/inventario/tipos-cafe", new
        {
            codigo,
            nombre,
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<TipoCreadoResponse>();
        Assert.NotNull(body);
        return body!.TipoCafeId;
    }

    private static Task<HttpResponseMessage> RegisterMovementAsync(
        HttpClient client,
        int loteCafeId,
        TipoMovimientoLoteCafe tipoMovimiento,
        int presentacionCafeId,
        int tipoCafeId,
        int cantidadPaquetes,
        string? observacion = null,
        DateTime? fechaMovimiento = null,
        string? referencia = null) =>
        client.PostAsJsonAsync(
            $"/api/v1/inventario/lotes/{loteCafeId}/movimientos",
            new
            {
                tipoMovimiento = (int)tipoMovimiento,
                presentacionCafeId,
                tipoCafeId,
                cantidadPaquetes,
                referencia,
                observacion,
                fechaMovimiento,
            });

    private static async Task<LoteCafeResumenDto[]> GetLotesAsync(HttpClient client)
    {
        var lotes = await client.GetFromJsonAsync<LoteCafeResumenDto[]>("/api/v1/inventario/lotes");
        Assert.NotNull(lotes);
        return lotes!;
    }

    private static async Task<LoteCafeDetalleDto> GetLoteAsync(HttpClient client, int loteCafeId)
    {
        var lote = await client.GetFromJsonAsync<LoteCafeDetalleDto>(
            $"/api/v1/inventario/lotes/{loteCafeId}");
        Assert.NotNull(lote);
        return lote!;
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

    private static async Task<MovimientoCafeDto[]> GetMovimientosAsync(
        HttpClient client,
        int loteCafeId)
    {
        var movimientos = await client.GetFromJsonAsync<MovimientoCafeDto[]>(
            $"/api/v1/inventario/lotes/{loteCafeId}/movimientos");
        Assert.NotNull(movimientos);
        return movimientos!;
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

    private sealed class LoteCreadoResponse
    {
        public int LoteCafeId { get; set; }
    }

    private sealed class PresentacionCreadaResponse
    {
        public int PresentacionCafeId { get; set; }
    }

    private sealed class TipoCreadoResponse
    {
        public int TipoCafeId { get; set; }
    }
}
