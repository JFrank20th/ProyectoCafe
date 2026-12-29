using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Inventario;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Infrastructure.Repositories;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Edición de código y fecha de tueste de un lote desde el endpoint HTTP.
/// </summary>
public sealed class LoteCafeEdicionLoteEndpointTests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    public LoteCafeEdicionLoteEndpointTests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }
    private static readonly (string Modulo, string Accion)[] Permissions =
    [
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Crear),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Editar),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Eliminar),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioPresentaciones, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioTiposCafe, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioTiposTueste, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.ComprasInventario, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.CostosLotes, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
    ];

    [Fact]
    public async Task Actualizar_Exitoso_Devuelve200RecalculaVencimientoEIgnoraVencimientoCliente()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "lote-editar-ok@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(client, "LOTE-API-ORIGEN", compra.TipoTuesteCafeId, compra.CompraCafeId, catalogs);
        var fechaTueste = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-2);
        var vencimientoCliente = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddYears(5);

        var response = await client.PutAsJsonAsync(
            $"/api/v1/inventario/lotes/{loteId}",
            new
            {
                codigoLote = "  lote-api-nuevo  ",
                fechaProduccion = fechaTueste.ToDateOnly(),
                fechaVencimiento = vencimientoCliente.ToDateOnly(),
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var lote = await response.Content.ReadFromJsonAsync<LoteCafeDetalleDto>();
        Assert.NotNull(lote);
        Assert.Equal(loteId, lote!.LoteCafeId);
        Assert.Equal("LOTE-API-NUEVO", lote.CodigoLote);
        Assert.Equal(fechaTueste, lote.FechaProduccion);
        Assert.Equal(fechaTueste.AddMonths(3), lote.FechaVencimiento);
        Assert.NotEqual<DateOnly?>(vencimientoCliente, lote.FechaVencimiento);
        Assert.NotNull(lote.ActualizadoEn);
        Assert.True(lote.PuedeEditarLote);

        var listado = await client.GetFromJsonAsync<LoteCafeResumenDto[]>("/api/v1/inventario/lotes");
        Assert.NotNull(listado);
        var resumen = Assert.Single(listado!, x => x.LoteCafeId == loteId);
        Assert.Equal("LOTE-API-NUEVO", resumen.CodigoLote);
        Assert.True(resumen.PuedeEditarLote);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var referencias = await db.MovimientosInventarioCompraCafe.AsNoTracking()
            .Where(x => x.LoteCafeId == loteId)
            .Select(x => x.Referencia)
            .ToListAsync();
        Assert.Contains("LOTE-LOTE-API-ORIGEN", referencias);
        Assert.DoesNotContain("LOTE-LOTE-API-NUEVO", referencias);
    }

    [Fact]
    public async Task Actualizar_Validaciones_Devuelve400()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "lote-editar-validacion@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(client, "LOTE-API-VALIDACION", compra.TipoTuesteCafeId, compra.CompraCafeId, catalogs);

        var combinada = await client.PutAsJsonAsync(
            $"/api/v1/inventario/lotes/{loteId}",
            new
            {
                codigoLote = "   ",
                fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(1).ToDateOnly(),
            });
        var problem = await AssertValidationProblemAsync(combinada, nameof(ActualizarLoteCafeRequest.CodigoLote));
        Assert.Contains(nameof(ActualizarLoteCafeRequest.FechaProduccion), problem.Errors.Keys);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var lote = await db.LotesCafeTerminado.SingleAsync(x => x.LoteCafeId == loteId);
            lote.FechaEnvasado = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-5);
            await db.SaveChangesAsync();
        }

        var historica = await client.PutAsJsonAsync(
            $"/api/v1/inventario/lotes/{loteId}",
            new
            {
                codigoLote = "LOTE-API-VALIDACION",
                fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-4).ToDateOnly(),
            });
        await AssertValidationProblemAsync(historica, nameof(ActualizarLoteCafeRequest.FechaProduccion));
    }

    [Fact]
    public async Task Actualizar_SinAutenticar_Devuelve401()
    {
        var factory = Factory;
        using var anonymous = factory.CreateClient();

        var response = await anonymous.PutAsJsonAsync(
            "/api/v1/inventario/lotes/1",
            new
            {
                codigoLote = "LOTE-ANONIMO",
                fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
            });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Actualizar_SinPermisoEditar_Devuelve403()
    {
        var factory = Factory;
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        int loteId;
        using (var setup = await CreateClientAsync(factory, "lote-editar-setup@test.local"))
        {
            loteId = await CreateLoteAsync(setup, "LOTE-API-PERMISOS", compra.TipoTuesteCafeId, compra.CompraCafeId, catalogs);
        }

        await factory.SeedUserWithPermissionsAsync(
            "lote-editar-solo-ver@test.local",
            (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Ver));
        using var soloVer = await factory.CreateAuthenticatedClientAsync("lote-editar-solo-ver@test.local");
        var response = await PutLoteAsync(soloVer, loteId, "LOTE-API-PERMISOS-2", ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-2));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Actualizar_InexistenteOEliminado_Devuelve404()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "lote-editar-404@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(client, "LOTE-API-ELIMINADO", compra.TipoTuesteCafeId, compra.CompraCafeId, catalogs);
        await factory.SetLoteCafeEstadoAsync(loteId, EstadoLoteCafe.Eliminado);

        var inexistente = await PutLoteAsync(client, 999_999, "LOTE-NO-EXISTE", ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-2));
        Assert.Equal(HttpStatusCode.NotFound, inexistente.StatusCode);

        var eliminado = await PutLoteAsync(client, loteId, "LOTE-API-ELIMINADO", ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-2));
        Assert.Equal(HttpStatusCode.NotFound, eliminado.StatusCode);
    }

    [Fact]
    public async Task Actualizar_EstadoNoEditable_Devuelve400()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "lote-editar-bloqueos@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 200m);
        var bloqueadoId = await CreateLoteAsync(client, "LOTE-API-BLOQUEADO", compra.TipoTuesteCafeId, compra.CompraCafeId, catalogs);
        await factory.SetLoteCafeEstadoAsync(bloqueadoId, EstadoLoteCafe.Bloqueado);

        var bloqueado = await PutLoteAsync(client, bloqueadoId, "LOTE-API-BLOQUEADO-2", ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-2));
        await AssertValidationProblemAsync(bloqueado, "Estado");
    }

    [Fact]
    public async Task Actualizar_LoteAgotadoConVentaActiva_PermiteSinTocarVentaNiExistencias()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "lote-editar-agotado-venta@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 200m);
        var loteId = await CreateLoteAsync(client, "LOTE-API-AGOTADO-VENTA", compra.TipoTuesteCafeId, compra.CompraCafeId, catalogs);
        await SeedVentaLoteAsync(factory, loteId, EstadoVenta.Registrada, catalogs.Presentacion250Id, catalogs.TipoGranoId);
        await factory.SetLoteCafeEstadoAsync(loteId, EstadoLoteCafe.Agotado);
        int cantidadExistenciaAntes;
        using (var beforeScope = factory.Services.CreateScope())
        {
            var beforeDb = beforeScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            cantidadExistenciaAntes = await beforeDb.LotesCafeExistencias.AsNoTracking()
                .Where(x => x.LoteCafeId == loteId)
                .SumAsync(x => x.CantidadPaquetes);
        }

        var fechaNueva = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-2);
        var response = await PutLoteAsync(client, loteId, "LOTE-API-AGOTADO-VENTA-2", fechaNueva);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var lote = await response.Content.ReadFromJsonAsync<LoteCafeDetalleDto>();
        Assert.NotNull(lote);
        Assert.Equal("LOTE-API-AGOTADO-VENTA-2", lote!.CodigoLote);
        Assert.Equal(fechaNueva, lote.FechaProduccion);
        Assert.Equal(fechaNueva.AddMonths(3), lote.FechaVencimiento);
        Assert.True(lote.PuedeEditarLote);
        Assert.True(lote.PuedeEditarMateriaPrima);
        Assert.False(lote.PuedeEliminarse);
        Assert.Empty(lote.MotivosNoEditarLote);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        Assert.Equal(
            cantidadExistenciaAntes,
            await db.LotesCafeExistencias.AsNoTracking()
                .Where(x => x.LoteCafeId == loteId)
                .SumAsync(x => x.CantidadPaquetes));
        var detalle = await db.VentaDetalles.AsNoTracking()
            .SingleAsync(x => x.LoteCafeId == loteId);
        Assert.Equal(1, detalle.CantidadPaquetes);
    }

    [Fact]
    public async Task Actualizar_LoteConVentaActiva_PermiteYNoModificaVentaSnapshotsNiInventario()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "lote-editar-venta-activa@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 200m);
        const string codigoOriginal = "LOTE-API-CON-VENTA";
        var loteId = await CreateLoteAsync(client, codigoOriginal, compra.TipoTuesteCafeId, compra.CompraCafeId, catalogs);
        await SeedVentaLoteAsync(factory, loteId, EstadoVenta.Registrada, catalogs.Presentacion250Id, catalogs.TipoGranoId);

        VentaDetalle detalleAntes;
        List<(int PresentacionCafeId, int TipoCafeId, int CantidadPaquetes, decimal PesoUnitarioGramos)> existenciasAntes;
        List<(int MovimientoLoteCafeId, decimal PesoNetoKg, string? Referencia)> movimientosAntes;
        decimal inventarioDisponibleAntes;
        decimal inventarioConsumidoAntes;
        DateTime? loteActualizadoAntes;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var detalle = await db.VentaDetalles.SingleAsync(x => x.LoteCafeId == loteId);
            detalle.CostoUnitarioMateriaPrimaAplicado = 400m;
            detalle.CostoUnitarioProduccionAplicado = 500m;
            detalle.CostoMateriaPrimaTotalAplicado = 400m;
            detalle.CostoProduccionTotalAplicado = 500m;
            detalle.TipoCosteoAplicado = TipoCosteoAplicado.Real;
            await db.SaveChangesAsync();
            detalleAntes = await db.VentaDetalles.AsNoTracking()
                .SingleAsync(x => x.VentaDetalleId == detalle.VentaDetalleId);

            existenciasAntes = await db.LotesCafeExistencias.AsNoTracking()
                .Where(x => x.LoteCafeId == loteId)
                .OrderBy(x => x.LoteCafeExistenciaId)
                .Select(x => new ValueTuple<int, int, int, decimal>(
                    x.PresentacionCafeId,
                    x.TipoCafeId,
                    x.CantidadPaquetes,
                    x.PesoUnitarioGramos))
                .ToListAsync();
            movimientosAntes = await db.MovimientosLoteCafe.AsNoTracking()
                .Where(x => x.LoteCafeExistencia!.LoteCafeId == loteId)
                .OrderBy(x => x.MovimientoLoteCafeId)
                .Select(x => new ValueTuple<int, decimal, string?>(
                    x.MovimientoLoteCafeId,
                    x.PesoNetoKg,
                    x.Referencia))
                .ToListAsync();
            var inventario = await db.InventariosCompraCafe.AsNoTracking()
                .SingleAsync(x => x.CompraCafeId == compra.CompraCafeId);
            inventarioDisponibleAntes = inventario.PesoDisponibleKg;
            inventarioConsumidoAntes = inventario.PesoConsumidoKg;
            loteActualizadoAntes = await db.LotesCafeTerminado.AsNoTracking()
                .Where(x => x.LoteCafeId == loteId)
                .Select(x => x.ActualizadoEn)
                .SingleAsync();
        }

        var fechaNueva = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-2);
        var response = await PutLoteAsync(client, loteId, "LOTE-API-CON-VENTA-NUEVO", fechaNueva);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var lote = await response.Content.ReadFromJsonAsync<LoteCafeDetalleDto>();
        Assert.NotNull(lote);
        Assert.Equal("LOTE-API-CON-VENTA-NUEVO", lote!.CodigoLote);
        Assert.Equal(fechaNueva, lote.FechaProduccion);
        Assert.Equal(fechaNueva.AddMonths(3), lote.FechaVencimiento);
        Assert.NotEqual(loteActualizadoAntes, lote.ActualizadoEn);
        Assert.True(lote.PuedeEditarLote);
        Assert.True(lote.PuedeEditarMateriaPrima);
        Assert.False(lote.PuedeEliminarse);
        Assert.Empty(lote.MotivosNoEditarLote);
        Assert.Empty(lote.MotivosNoEditarMateriaPrima);
        Assert.Contains(
            MotivosNoElegibilidadLoteCafe.VentaActiva,
            lote.MotivosNoEliminarLote);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var detalleDespues = await db.VentaDetalles.AsNoTracking()
                .SingleAsync(x => x.VentaDetalleId == detalleAntes.VentaDetalleId);
            Assert.Equal(detalleAntes.VentaId, detalleDespues.VentaId);
            Assert.Equal(detalleAntes.LoteCafeId, detalleDespues.LoteCafeId);
            Assert.Equal(detalleAntes.CantidadPaquetes, detalleDespues.CantidadPaquetes);
            Assert.Equal(
                detalleAntes.CostoUnitarioMateriaPrimaAplicado,
                detalleDespues.CostoUnitarioMateriaPrimaAplicado);
            Assert.Equal(
                detalleAntes.CostoUnitarioProduccionAplicado,
                detalleDespues.CostoUnitarioProduccionAplicado);
            Assert.Equal(
                detalleAntes.CostoMateriaPrimaTotalAplicado,
                detalleDespues.CostoMateriaPrimaTotalAplicado);
            Assert.Equal(
                detalleAntes.CostoProduccionTotalAplicado,
                detalleDespues.CostoProduccionTotalAplicado);
            Assert.Equal(detalleAntes.TipoCosteoAplicado, detalleDespues.TipoCosteoAplicado);
            Assert.Equal(
                0,
                await db.AjustesCostoVenta.CountAsync(x => x.VentaDetalleId == detalleAntes.VentaDetalleId));

            var existenciasDespues = await db.LotesCafeExistencias.AsNoTracking()
                .Where(x => x.LoteCafeId == loteId)
                .OrderBy(x => x.LoteCafeExistenciaId)
                .Select(x => new ValueTuple<int, int, int, decimal>(
                    x.PresentacionCafeId,
                    x.TipoCafeId,
                    x.CantidadPaquetes,
                    x.PesoUnitarioGramos))
                .ToListAsync();
            Assert.Equal(existenciasAntes, existenciasDespues);

            List<(int MovimientoLoteCafeId, decimal PesoNetoKg, string? Referencia)> movimientosDespues =
                await db.MovimientosLoteCafe.AsNoTracking()
                    .Where(x => x.LoteCafeExistencia!.LoteCafeId == loteId)
                    .OrderBy(x => x.MovimientoLoteCafeId)
                    .Select(x => new ValueTuple<int, decimal, string?>(
                        x.MovimientoLoteCafeId,
                        x.PesoNetoKg,
                        x.Referencia))
                    .ToListAsync();
            Assert.Equal(movimientosAntes, movimientosDespues);
            var referenciasCompra = await db.MovimientosInventarioCompraCafe.AsNoTracking()
                .Where(x => x.LoteCafeId == loteId)
                .Select(x => x.Referencia)
                .ToListAsync();
            Assert.NotEmpty(referenciasCompra);
            Assert.All(
                referenciasCompra,
                r => Assert.Contains(codigoOriginal, r));

            var inventario = await db.InventariosCompraCafe.AsNoTracking()
                .SingleAsync(x => x.CompraCafeId == compra.CompraCafeId);
            Assert.Equal(inventarioDisponibleAntes, inventario.PesoDisponibleKg);
            Assert.Equal(inventarioConsumidoAntes, inventario.PesoConsumidoKg);
        }
    }

    [Fact]
    public async Task ListaYDetalle_ExponenPuedeEditarLoteSegunEstadoSinBloquearPorVentasActivas()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "lote-editar-elegibilidad@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 400m);
        var activoLimpioId = await CreateLoteAsync(client, "LOTE-ELIG-ACTIVO", compra.TipoTuesteCafeId, compra.CompraCafeId, catalogs);
        var activoConVentaId = await CreateLoteAsync(client, "LOTE-ELIG-VENTA", compra.TipoTuesteCafeId, compra.CompraCafeId, catalogs);
        var activoVentaCanceladaId = await CreateLoteAsync(client, "LOTE-ELIG-CANCELADA", compra.TipoTuesteCafeId, compra.CompraCafeId, catalogs);
        var activoVentaAnuladaId = await CreateLoteAsync(client, "LOTE-ELIG-ANULADA", compra.TipoTuesteCafeId, compra.CompraCafeId, catalogs);
        var agotadoId = await CreateLoteAsync(client, "LOTE-ELIG-AGOTADO", compra.TipoTuesteCafeId, compra.CompraCafeId, catalogs);
        await SeedVentaLoteAsync(factory, activoConVentaId, EstadoVenta.Registrada, catalogs.Presentacion250Id, catalogs.TipoGranoId);
        await SeedVentaLoteAsync(factory, activoVentaCanceladaId, EstadoVenta.Cancelada, catalogs.Presentacion250Id, catalogs.TipoGranoId);
        await SeedVentaLoteAsync(factory, activoVentaAnuladaId, EstadoVenta.Anulada, catalogs.Presentacion250Id, catalogs.TipoGranoId);
        await factory.SetLoteCafeEstadoAsync(agotadoId, EstadoLoteCafe.Agotado);

        var listado = await client.GetFromJsonAsync<LoteCafeResumenDto[]>("/api/v1/inventario/lotes");
        Assert.NotNull(listado);
        Assert.True(listado!.Single(x => x.LoteCafeId == activoLimpioId).PuedeEditarLote);
        Assert.True(listado.Single(x => x.LoteCafeId == activoConVentaId).PuedeEditarLote);
        Assert.True(listado.Single(x => x.LoteCafeId == activoVentaCanceladaId).PuedeEditarLote);
        Assert.True(listado.Single(x => x.LoteCafeId == activoVentaAnuladaId).PuedeEditarLote);
        Assert.True(listado.Single(x => x.LoteCafeId == agotadoId).PuedeEditarLote);
        Assert.Empty(listado.Single(x => x.LoteCafeId == activoLimpioId).MotivosNoEditarLote);
        Assert.Empty(listado.Single(x => x.LoteCafeId == activoConVentaId).MotivosNoEditarLote);
        Assert.Empty(listado.Single(x => x.LoteCafeId == activoVentaCanceladaId).MotivosNoEditarLote);
        Assert.Empty(listado.Single(x => x.LoteCafeId == activoVentaAnuladaId).MotivosNoEditarLote);
        Assert.Empty(listado.Single(x => x.LoteCafeId == agotadoId).MotivosNoEditarLote);
        Assert.True(listado.Single(x => x.LoteCafeId == activoConVentaId).PuedeEditarMateriaPrima);
        Assert.Empty(listado.Single(x => x.LoteCafeId == activoConVentaId).MotivosNoEditarMateriaPrima);
        Assert.False(listado.Single(x => x.LoteCafeId == activoConVentaId).PuedeEliminarse);
        Assert.Contains(
            MotivosNoElegibilidadLoteCafe.VentaActiva,
            listado.Single(x => x.LoteCafeId == activoConVentaId).MotivosNoEliminarLote);
        Assert.True(listado.Single(x => x.LoteCafeId == agotadoId).PuedeEditarMateriaPrima);
        Assert.True(listado.Single(x => x.LoteCafeId == agotadoId).PuedeEliminarse);

        var detalleLimpio = await GetLoteAsync(client, activoLimpioId);
        var detalleConVenta = await GetLoteAsync(client, activoConVentaId);
        var detalleCancelada = await GetLoteAsync(client, activoVentaCanceladaId);
        var detalleAgotado = await GetLoteAsync(client, agotadoId);
        Assert.True(detalleLimpio.PuedeEditarLote);
        Assert.True(detalleConVenta.PuedeEditarLote);
        Assert.True(detalleConVenta.PuedeEditarMateriaPrima);
        Assert.True(detalleCancelada.PuedeEditarLote);
        Assert.True(detalleAgotado.PuedeEditarLote);
        Assert.Empty(detalleLimpio.MotivosNoEditarLote);
        Assert.Empty(detalleConVenta.MotivosNoEditarLote);
        Assert.Empty(detalleConVenta.MotivosNoEditarMateriaPrima);
        Assert.False(detalleConVenta.PuedeEliminarse);
        Assert.Contains(
            MotivosNoElegibilidadLoteCafe.VentaActiva,
            detalleConVenta.MotivosNoEliminarLote);
        Assert.Empty(detalleCancelada.MotivosNoEditarLote);
        Assert.Empty(detalleAgotado.MotivosNoEditarLote);
        Assert.True(detalleAgotado.PuedeEditarMateriaPrima);
        Assert.True(detalleAgotado.PuedeEliminarse);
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
        using var client = await CreateClientAsync(factory, "lote-editar-conflicto@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(client, "LOTE-API-CONFLICTO", compra.TipoTuesteCafeId, compra.CompraCafeId, catalogs);

        toggle.Fail = true;
        var response = await PutLoteAsync(client, loteId, "LOTE-API-CONFLICTO-2", ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-2));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    private static async Task<HttpClient> CreateClientAsync(
        ProyectoCafeApiFactory factory,
        string email)
    {
        await factory.SeedUserWithPermissionsAsync(email, Permissions);
        return await factory.CreateAuthenticatedClientAsync(email);
    }

    private static Task<HttpResponseMessage> PutLoteAsync(
        HttpClient client,
        int loteCafeId,
        string codigoLote,
        DateOnly fechaProduccion) =>
        client.PutAsJsonAsync(
            $"/api/v1/inventario/lotes/{loteCafeId}",
            new
            {
                codigoLote,
                fechaProduccion,
            });

    private static async Task<int> CreateLoteAsync(
        HttpClient client,
        string codigoLote,
        int tipoTuesteCafeId,
        int compraCafeId,
        (
            int Presentacion250Id,
            int Presentacion454Id,
            int TipoGranoId,
            int TipoMolidoId,
            int VariedadCafeId,
            int TipoTuesteCafeId,
            int TipoCompraCafeId) catalogs)
    {
        var response = await client.PostAsJsonAsync(
            "/api/v1/inventario/lotes",
            new
            {
                codigoLote,
                fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
                observacion = "Lote de prueba de edición.",
                tipoTuesteCafeId,
                consumos = new[]
                {
                    new
                    {
                        compraCafeId,
                        pesoKg = 10m,
                    },
                },
                ingresos = new[]
                {
                    new
                    {
                        presentacionCafeId = catalogs.Presentacion250Id,
                        tipoCafeId = catalogs.TipoGranoId,
                        cantidadPaquetes = 10,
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

    private static async Task SeedVentaLoteAsync(
        ProyectoCafeApiFactory factory,
        int loteId,
        EstadoVenta estado,
        int presentacionCafeId,
        int tipoCafeId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var now = DateTime.UtcNow;
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var precio = new PrecioVenta
        {
            Nombre = $"Tarifa {suffix}",
            PresentacionCafeId = presentacionCafeId,
            Precio = 25_000m,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        db.PreciosVenta.Add(precio);
        await db.SaveChangesAsync();

        var numeroVenta = (await db.Ventas.MaxAsync(x => (int?)x.NumeroVenta) ?? 0) + 1;
        db.Ventas.Add(new Venta
        {
            NumeroVenta = numeroVenta,
            FechaVenta = now,
            Estado = estado,
            EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
            Total = 25_000m,
            CreadoEn = now,
            Detalles =
            [
                new VentaDetalle
                {
                    LoteCafeId = loteId,
                    PresentacionCafeId = presentacionCafeId,
                    TipoCafeId = tipoCafeId,
                    PrecioVentaId = precio.PrecioVentaId,
                    CantidadPaquetes = 1,
                    PrecioUnitario = 25_000m,
                    Subtotal = 25_000m,
                    CreadoEn = now,
                },
            ],
        });
        await db.SaveChangesAsync();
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
