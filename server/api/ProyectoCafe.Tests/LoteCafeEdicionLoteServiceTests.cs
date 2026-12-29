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
/// Casos de uso directos de edición de código y fecha de tueste de un lote.
/// </summary>
public sealed class LoteCafeEdicionLoteServiceTests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    public LoteCafeEdicionLoteServiceTests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }
    [Fact]
    public async Task ActualizarLote_Exitoso_NormalizaCodigoYRecalculaVencimiento()
    {
        var factory = Factory;
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(factory, "LOTE-EDITAR-ORIGEN", compra, catalogs);
        var fechaTueste = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-2);

        var result = await ActualizarLoteAsync(
            factory,
            loteId,
            new ActualizarLoteCafeRequest
            {
                CodigoLote = "  lote-editado-01  ",
                FechaProduccion = fechaTueste.ToDateOnly(),
            });

        Assert.True(result.IsSuccess, ResultMessage(result));
        Assert.Equal("LOTE-EDITADO-01", result.Value!.CodigoLote);
        Assert.Equal(fechaTueste, result.Value.FechaProduccion);
        Assert.Equal(fechaTueste.AddMonths(3), result.Value.FechaVencimiento);
        Assert.NotNull(result.Value.ActualizadoEn);
        Assert.True(result.Value.PuedeEditarLote);

        using var verify = factory.Services.CreateScope();
        var db = verify.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var lote = await db.LotesCafeTerminado.AsNoTracking().SingleAsync(x => x.LoteCafeId == loteId);
        Assert.Equal("LOTE-EDITADO-01", lote.CodigoLote);
        Assert.Equal(fechaTueste.AddMonths(3), lote.FechaVencimiento);

        // Las referencias históricas del ledger no se reescriben con el nuevo código.
        var referencias = await db.MovimientosInventarioCompraCafe.AsNoTracking()
            .Where(x => x.LoteCafeId == loteId)
            .Select(x => x.Referencia)
            .ToListAsync();
        Assert.NotEmpty(referencias);
        Assert.All(referencias, r => Assert.Equal("LOTE-LOTE-EDITAR-ORIGEN", r));
    }

    [Fact]
    public async Task ActualizarLote_MismoCodigoPropio_Permitido()
    {
        var factory = Factory;
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(factory, "LOTE-PROPIO", compra, catalogs);

        var result = await ActualizarLoteAsync(
            factory,
            loteId,
            new ActualizarLoteCafeRequest
            {
                CodigoLote = "lote-propio",
                FechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-3).ToDateOnly(),
            });

        Assert.True(result.IsSuccess, ResultMessage(result));
        Assert.Equal("LOTE-PROPIO", result.Value!.CodigoLote);
    }

    [Fact]
    public async Task ActualizarLote_CodigoDuplicadoDeLoteEliminado_Rechaza()
    {
        var factory = Factory;
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 200m);
        var loteId = await CreateLoteAsync(factory, "LOTE-ACTIVO", compra, catalogs);
        var otroLoteId = await CreateLoteAsync(factory, "LOTE-ELIMINADO", compra, catalogs);
        await factory.SetLoteCafeEstadoAsync(otroLoteId, EstadoLoteCafe.Eliminado);

        var result = await ActualizarLoteAsync(
            factory,
            loteId,
            new ActualizarLoteCafeRequest
            {
                CodigoLote = " lote-eliminado ",
                FechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-2).ToDateOnly(),
            });

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.Contains(nameof(ActualizarLoteCafeRequest.CodigoLote), result.Errors.Keys);
    }

    [Fact]
    public async Task ActualizarLote_CodigoRequeridoYLongitudMaxima_Rechaza()
    {
        var factory = Factory;
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(factory, "LOTE-VALIDACION", compra, catalogs);

        var vacio = await ActualizarLoteAsync(
            factory,
            loteId,
            new ActualizarLoteCafeRequest
            {
                CodigoLote = "   ",
                FechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-2).ToDateOnly(),
            });
        Assert.Equal(OperationStatus.ValidationFailed, vacio.Status);
        Assert.Contains(nameof(ActualizarLoteCafeRequest.CodigoLote), vacio.Errors.Keys);

        var largo = await ActualizarLoteAsync(
            factory,
            loteId,
            new ActualizarLoteCafeRequest
            {
                CodigoLote = new string('A', 51),
                FechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-2).ToDateOnly(),
            });
        Assert.Equal(OperationStatus.ValidationFailed, largo.Status);
        Assert.Contains(nameof(ActualizarLoteCafeRequest.CodigoLote), largo.Errors.Keys);
    }

    [Fact]
    public async Task ActualizarLote_FechaRequeridaOFutura_Rechaza()
    {
        var factory = Factory;
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(factory, "LOTE-FECHA", compra, catalogs);

        var requerida = await ActualizarLoteAsync(
            factory,
            loteId,
            new ActualizarLoteCafeRequest
            {
                CodigoLote = "LOTE-FECHA",
                FechaProduccion = default,
            });
        Assert.Equal(OperationStatus.ValidationFailed, requerida.Status);
        Assert.Contains(nameof(ActualizarLoteCafeRequest.FechaProduccion), requerida.Errors.Keys);

        var futura = await ActualizarLoteAsync(
            factory,
            loteId,
            new ActualizarLoteCafeRequest
            {
                CodigoLote = "LOTE-FECHA",
                FechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(1).ToDateOnly(),
            });
        Assert.Equal(OperationStatus.ValidationFailed, futura.Status);
        Assert.Contains(nameof(ActualizarLoteCafeRequest.FechaProduccion), futura.Errors.Keys);
    }

    [Theory]
    [InlineData(EstadoLoteCafe.Bloqueado)]
    public async Task ActualizarLote_EstadoNoEditable_Rechaza(EstadoLoteCafe estado)
    {
        var factory = Factory;
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(factory, "LOTE-ESTADO", compra, catalogs);
        await factory.SetLoteCafeEstadoAsync(loteId, estado);

        var result = await ActualizarLoteAsync(
            factory,
            loteId,
            new ActualizarLoteCafeRequest
            {
                CodigoLote = "LOTE-ESTADO-NUEVO",
                FechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-2).ToDateOnly(),
            });

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.Contains("Estado", result.Errors.Keys);

        var detalle = await GetLoteAsync(factory, loteId);
        Assert.False(detalle.PuedeEditarLote);
    }

    [Fact]
    public async Task ActualizarLote_AgotadoConVentaActiva_PermiteYNoModificaVentaNiExistencias()
    {
        var factory = Factory;
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(factory, "LOTE-AGOTADO-VENTA", compra, catalogs);
        await SeedVentaLoteAsync(factory, loteId, EstadoVenta.Registrada, catalogs.Presentacion250Id, catalogs.TipoGranoId);
        await factory.SetLoteCafeEstadoAsync(loteId, EstadoLoteCafe.Agotado);

        VentaDetalle detalleVentaAntes;
        List<(int PresentacionCafeId, int TipoCafeId, int CantidadPaquetes)> existenciasAntes;
        int movimientosAntes;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            detalleVentaAntes = await db.VentaDetalles.AsNoTracking()
                .SingleAsync(x => x.LoteCafeId == loteId);
            existenciasAntes = await db.LotesCafeExistencias.AsNoTracking()
                .Where(x => x.LoteCafeId == loteId)
                .OrderBy(x => x.LoteCafeExistenciaId)
                .Select(x => new ValueTuple<int, int, int>(
                    x.PresentacionCafeId,
                    x.TipoCafeId,
                    x.CantidadPaquetes))
                .ToListAsync();
            movimientosAntes = await db.MovimientosLoteCafe.AsNoTracking()
                .CountAsync(x => x.LoteCafeExistencia!.LoteCafeId == loteId);
        }

        var fechaNueva = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-2);
        var result = await ActualizarLoteAsync(
            factory,
            loteId,
            new ActualizarLoteCafeRequest
            {
                CodigoLote = "LOTE-AGOTADO-VENTA-2",
                FechaProduccion = fechaNueva.ToDateOnly(),
            });

        Assert.True(result.IsSuccess, ResultMessage(result));
        Assert.Equal("LOTE-AGOTADO-VENTA-2", result.Value!.CodigoLote);
        Assert.Equal(fechaNueva, result.Value.FechaProduccion);
        Assert.Equal(fechaNueva.AddMonths(3), result.Value.FechaVencimiento);
        Assert.True(result.Value.PuedeEditarLote);
        Assert.Empty(result.Value.MotivosNoEditarLote);

        using var verify = factory.Services.CreateScope();
        var verifyDb = verify.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var lote = await verifyDb.LotesCafeTerminado.AsNoTracking()
            .SingleAsync(x => x.LoteCafeId == loteId);
        Assert.Equal(EstadoLoteCafe.Agotado, lote.Estado);
        var detalleVentaDespues = await verifyDb.VentaDetalles.AsNoTracking()
            .SingleAsync(x => x.VentaDetalleId == detalleVentaAntes.VentaDetalleId);
        Assert.Equal(detalleVentaAntes.VentaId, detalleVentaDespues.VentaId);
        Assert.Equal(detalleVentaAntes.LoteCafeId, detalleVentaDespues.LoteCafeId);
        Assert.Equal(detalleVentaAntes.CantidadPaquetes, detalleVentaDespues.CantidadPaquetes);
        Assert.Equal(existenciasAntes, await verifyDb.LotesCafeExistencias.AsNoTracking()
            .Where(x => x.LoteCafeId == loteId)
            .OrderBy(x => x.LoteCafeExistenciaId)
            .Select(x => new ValueTuple<int, int, int>(
                x.PresentacionCafeId,
                x.TipoCafeId,
                x.CantidadPaquetes))
            .ToListAsync());
        Assert.Equal(
            movimientosAntes,
            await verifyDb.MovimientosLoteCafe.AsNoTracking()
                .CountAsync(x => x.LoteCafeExistencia!.LoteCafeId == loteId));
    }

    [Fact]
    public async Task ActualizarLote_ConVentaRegistrada_PermiteYNoModificaVentaSnapshotsNiInventario()
    {
        var factory = Factory;
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        const string codigoOriginal = "LOTE-VENTA-ACTIVA";
        var loteId = await CreateLoteAsync(factory, codigoOriginal, compra, catalogs);
        await SeedVentaLoteAsync(factory, loteId, EstadoVenta.Registrada, catalogs.Presentacion250Id, catalogs.TipoGranoId);

        VentaDetalle detalleVentaAntes;
        List<(int PresentacionCafeId, int TipoCafeId, int CantidadPaquetes)> existenciasAntes;
        int movimientosAntes;
        decimal inventarioDisponibleAntes;
        decimal inventarioConsumidoAntes;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var detalleVenta = await db.VentaDetalles.SingleAsync(x => x.LoteCafeId == loteId);
            detalleVenta.CostoUnitarioMateriaPrimaAplicado = 400m;
            detalleVenta.CostoUnitarioProduccionAplicado = 500m;
            detalleVenta.CostoMateriaPrimaTotalAplicado = 400m;
            detalleVenta.CostoProduccionTotalAplicado = 500m;
            detalleVenta.TipoCosteoAplicado = TipoCosteoAplicado.Real;
            await db.SaveChangesAsync();
            detalleVentaAntes = await db.VentaDetalles.AsNoTracking()
                .SingleAsync(x => x.VentaDetalleId == detalleVenta.VentaDetalleId);

            existenciasAntes = await db.LotesCafeExistencias.AsNoTracking()
                .Where(x => x.LoteCafeId == loteId)
                .OrderBy(x => x.LoteCafeExistenciaId)
                .Select(x => new ValueTuple<int, int, int>(
                    x.PresentacionCafeId,
                    x.TipoCafeId,
                    x.CantidadPaquetes))
                .ToListAsync();
            movimientosAntes = await db.MovimientosLoteCafe.AsNoTracking()
                .CountAsync(x => x.LoteCafeExistencia!.LoteCafeId == loteId);
            var inventario = await db.InventariosCompraCafe.AsNoTracking()
                .SingleAsync(x => x.CompraCafeId == compra.CompraCafeId);
            inventarioDisponibleAntes = inventario.PesoDisponibleKg;
            inventarioConsumidoAntes = inventario.PesoConsumidoKg;
        }

        var fechaNueva = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-2);
        var result = await ActualizarLoteAsync(
            factory,
            loteId,
            new ActualizarLoteCafeRequest
            {
                CodigoLote = "LOTE-VENTA-PERMITIDA",
                FechaProduccion = fechaNueva.ToDateOnly(),
            });

        Assert.True(result.IsSuccess, ResultMessage(result));
        Assert.Equal("LOTE-VENTA-PERMITIDA", result.Value!.CodigoLote);
        Assert.Equal(fechaNueva, result.Value.FechaProduccion);
        Assert.Equal(fechaNueva.AddMonths(3), result.Value.FechaVencimiento);
        Assert.True(result.Value.PuedeEditarLote);
        Assert.True(result.Value.PuedeEditarMateriaPrima);
        Assert.False(result.Value.PuedeEliminarse);
        Assert.Empty(result.Value.MotivosNoEditarLote);
        Assert.Empty(result.Value.MotivosNoEditarMateriaPrima);
        Assert.Contains(
            MotivosNoElegibilidadLoteCafe.VentaActiva,
            result.Value.MotivosNoEliminarLote);

        using (var verify = factory.Services.CreateScope())
        {
            var db = verify.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var detalleVentaDespues = await db.VentaDetalles.AsNoTracking()
                .SingleAsync(x => x.VentaDetalleId == detalleVentaAntes.VentaDetalleId);
            Assert.Equal(detalleVentaAntes.VentaId, detalleVentaDespues.VentaId);
            Assert.Equal(detalleVentaAntes.LoteCafeId, detalleVentaDespues.LoteCafeId);
            Assert.Equal(detalleVentaAntes.CantidadPaquetes, detalleVentaDespues.CantidadPaquetes);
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
            Assert.Equal(
                0,
                await db.AjustesCostoVenta.CountAsync(x =>
                    x.VentaDetalleId == detalleVentaAntes.VentaDetalleId));

            var existenciasDespues = await db.LotesCafeExistencias.AsNoTracking()
                .Where(x => x.LoteCafeId == loteId)
                .OrderBy(x => x.LoteCafeExistenciaId)
                .Select(x => new ValueTuple<int, int, int>(
                    x.PresentacionCafeId,
                    x.TipoCafeId,
                    x.CantidadPaquetes))
                .ToListAsync();
            Assert.Equal(existenciasAntes, existenciasDespues);
            Assert.Equal(
                movimientosAntes,
                await db.MovimientosLoteCafe.AsNoTracking()
                    .CountAsync(x => x.LoteCafeExistencia!.LoteCafeId == loteId));
            var referencias = await db.MovimientosInventarioCompraCafe.AsNoTracking()
                .Where(x => x.LoteCafeId == loteId)
                .Select(x => x.Referencia)
                .ToListAsync();
            Assert.All(referencias, r => Assert.Contains(codigoOriginal, r));

            var inventario = await db.InventariosCompraCafe.AsNoTracking()
                .SingleAsync(x => x.CompraCafeId == compra.CompraCafeId);
            Assert.Equal(inventarioDisponibleAntes, inventario.PesoDisponibleKg);
            Assert.Equal(inventarioConsumidoAntes, inventario.PesoConsumidoKg);
        }
    }

    [Theory]
    [InlineData(EstadoVenta.Cancelada)]
    [InlineData(EstadoVenta.Anulada)]
    public async Task ActualizarLote_ConVentaCanceladaOAnulada_Permite(EstadoVenta estadoVenta)
    {
        var factory = Factory;
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(factory, "LOTE-VENTA-INACTIVA", compra, catalogs);
        await SeedVentaLoteAsync(factory, loteId, estadoVenta, catalogs.Presentacion250Id, catalogs.TipoGranoId);

        var result = await ActualizarLoteAsync(
            factory,
            loteId,
            new ActualizarLoteCafeRequest
            {
                CodigoLote = "LOTE-VENTA-PERMITIDA",
                FechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-2).ToDateOnly(),
            });

        Assert.True(result.IsSuccess, ResultMessage(result));
        Assert.Equal("LOTE-VENTA-PERMITIDA", result.Value!.CodigoLote);
        Assert.True(result.Value.PuedeEditarLote);
    }

    [Fact]
    public async Task ActualizarLote_FechaPosteriorAFechaEnvasado_Rechaza()
    {
        var factory = Factory;
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(factory, "LOTE-ENVASADO", compra, catalogs);
        var fechaEnvasado = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-4);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var lote = await db.LotesCafeTerminado.SingleAsync(x => x.LoteCafeId == loteId);
            lote.FechaEnvasado = fechaEnvasado;
            await db.SaveChangesAsync();
        }

        var result = await ActualizarLoteAsync(
            factory,
            loteId,
            new ActualizarLoteCafeRequest
            {
                CodigoLote = "LOTE-ENVASADO",
                FechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-3).ToDateOnly(),
            });

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.Contains(nameof(ActualizarLoteCafeRequest.FechaProduccion), result.Errors.Keys);
    }

    [Fact]
    public async Task ActualizarLote_FechaPosteriorAMovimientoExistente_Rechaza()
    {
        var factory = Factory;
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(factory, "LOTE-MOVIMIENTO", compra, catalogs);
        var fechaMovimiento = ProyectoCafe.Application.Common.BusinessTime
            .ToBusinessDate(DateTime.UtcNow)
            .AddDays(-4)
            .ToUtcStartOfBusinessDay();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var movimiento = await db.MovimientosLoteCafe
                .Where(x => x.LoteCafeExistencia!.LoteCafeId == loteId)
                .OrderBy(x => x.MovimientoLoteCafeId)
                .FirstAsync();
            movimiento.FechaMovimiento = fechaMovimiento.AddHours(10);
            await db.SaveChangesAsync();
        }

        var result = await ActualizarLoteAsync(
            factory,
            loteId,
            new ActualizarLoteCafeRequest
            {
                CodigoLote = "LOTE-MOVIMIENTO",
                FechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-3).ToDateOnly(),
            });

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.Contains(nameof(ActualizarLoteCafeRequest.FechaProduccion), result.Errors.Keys);
    }

    [Fact]
    public async Task ActualizarLote_FechaPosteriorACostoExistente_Rechaza()
    {
        var factory = Factory;
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(factory, "LOTE-COSTO", compra, catalogs);
        var fechaCosto = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-4);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var costo = await db.CostosLote
                .Where(x => x.LoteCafeId == loteId)
                .OrderBy(x => x.CostoLoteId)
                .FirstAsync();
            costo.FechaCosto = fechaCosto;
            await db.SaveChangesAsync();
        }

        var result = await ActualizarLoteAsync(
            factory,
            loteId,
            new ActualizarLoteCafeRequest
            {
                CodigoLote = "LOTE-COSTO",
                FechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-3).ToDateOnly(),
            });

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.Contains(nameof(ActualizarLoteCafeRequest.FechaProduccion), result.Errors.Keys);
    }

    [Fact]
    public async Task ActualizarLote_ConflictoDeConcurrencia_RetornaConflict()
    {
        var factory = Factory;
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(factory, "LOTE-CONFLICTO", compra, catalogs);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var costos = scope.ServiceProvider.GetRequiredService<CostoLoteService>();
        var servicioConConflicto = new LoteCafeService(
            new LoteCafeRepository(db),
            new CatalogoCafeRepository(db),
            new VariedadCafeRepository(db),
            new TipoCompraCafeRepository(db),
            new InventarioCompraCafeRepository(db),
            new ConflictUnitOfWork(),
            TimeProvider.System,
            costos);

        var result = await servicioConConflicto.ActualizarLoteAsync(
            loteId,
            new ActualizarLoteCafeRequest
            {
                CodigoLote = "LOTE-CONFLICTO-NUEVO",
                FechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-2).ToDateOnly(),
            },
            CancellationToken.None);

        Assert.Equal(OperationStatus.Conflict, result.Status);
    }

    private static async Task<OperationResult<LoteCafeDetalleDto>> ActualizarLoteAsync(
        ProyectoCafeApiFactory factory,
        int loteId,
        ActualizarLoteCafeRequest request)
    {
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<LoteCafeService>();
        return await service.ActualizarLoteAsync(loteId, request, CancellationToken.None);
    }

    private static async Task<LoteCafeDetalleDto> GetLoteAsync(
        ProyectoCafeApiFactory factory,
        int loteId)
    {
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<LoteCafeService>();
        var result = await service.GetLoteAsync(loteId, CancellationToken.None);
        Assert.True(result.IsSuccess);
        return result.Value!;
    }

    private static async Task<int> CreateLoteAsync(
        ProyectoCafeApiFactory factory,
        string codigoLote,
        (
            int CompraCafeId,
            int VariedadCafeId,
            int TipoTuesteCafeId,
            int TipoCompraCafeId) compra,
        (
            int Presentacion250Id,
            int Presentacion454Id,
            int TipoGranoId,
            int TipoMolidoId,
            int VariedadCafeId,
            int TipoTuesteCafeId,
            int TipoCompraCafeId) catalogs)
    {
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<LoteCafeService>();
        var result = await service.CreateLoteAsync(
            new CreateLoteCafeRequest
            {
                CodigoLote = codigoLote,
                FechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
                Observacion = "Lote de prueba de edición.",
                TipoTuesteCafeId = compra.TipoTuesteCafeId,
                Consumos =
                [
                    new ConsumoLoteCafeRequest
                    {
                        CompraCafeId = compra.CompraCafeId,
                        PesoKg = 10m,
                    },
                ],
                Ingresos =
                [
                    new IngresoLoteCafeRequest
                    {
                        PresentacionCafeId = catalogs.Presentacion250Id,
                        TipoCafeId = catalogs.TipoGranoId,
                        CantidadPaquetes = 10,
                    },
                ],
            },
            CancellationToken.None);
        Assert.True(result.IsSuccess, string.Join("; ", result.Errors.SelectMany(x => x.Value)));
        return result.Value;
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
        var venta = new Venta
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
        };
        db.Ventas.Add(venta);
        await db.SaveChangesAsync();
    }

    private static string ResultMessage<T>(OperationResult<T> result) =>
        string.Join("; ", result.Errors.SelectMany(x => x.Value));

    private sealed class ConflictUnitOfWork : IUnitOfWork
    {
        public Task SaveChangesAsync(CancellationToken ct) =>
            Task.FromException(new ConcurrencyConflictException("Conflicto simulado."));

        public Task<TResult> ExecuteInTransactionAsync<TResult>(
            Func<CancellationToken, Task<TResult>> operation,
            CancellationToken ct) =>
            operation(ct);
    }
}
