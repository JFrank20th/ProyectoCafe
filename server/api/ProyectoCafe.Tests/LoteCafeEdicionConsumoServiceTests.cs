using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Inventario;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Infrastructure.Repositories;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Casos de uso directos de edición de consumos de materia prima de un lote.
/// </summary>
public sealed class LoteCafeEdicionConsumoServiceTests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    public LoteCafeEdicionConsumoServiceTests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }
    [Fact]
    public async Task ActualizarConsumos_Exitoso_CambiaPesoYResincronizaCosto()
    {
        var factory = Factory;
        var usuarioId = await factory.SeedUserWithPermissionsAsync("servicio-edicion-ok@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            factory,
            "LOTE-SERVICIO-EDICION",
            compra,
            catalogs,
            [(compra.CompraCafeId, 30m)]);

        OperationResult<LoteCafeDetalleDto> result;
        using (var scope = factory.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<LoteCafeService>();
            result = await service.ActualizarConsumosAsync(
                loteId,
                new ActualizarConsumosLoteRequest
                {
                    Consumos = [new ConsumoLoteCafeRequest { CompraCafeId = compra.CompraCafeId, PesoKg = 22.5m }],
                    Observacion = "Edición desde el servicio.",
                },
                usuarioId,
                CancellationToken.None);
        }

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(22.5m, result.Value!.PesoMateriaPrimaKg);
        Assert.True(result.Value.PuedeEditarMateriaPrima);
        Assert.Equal(22.5m, Assert.Single(result.Value.Consumos).PesoKg);

        using var verify = factory.Services.CreateScope();
        var db = verify.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var inventario = await db.InventariosCompraCafe
            .AsNoTracking()
            .SingleAsync(x => x.CompraCafeId == compra.CompraCafeId);
        Assert.Equal(77.5m, inventario.PesoDisponibleKg);
        Assert.Equal(22.5m, inventario.PesoConsumidoKg);

        var edicion = await db.EdicionesConsumoLote
            .AsNoTracking()
            .Include(x => x.Detalles)
            .SingleAsync(x => x.LoteCafeId == loteId);
        Assert.Equal(usuarioId, edicion.UsuarioId);
        Assert.Equal("Edición desde el servicio.", edicion.Observacion);
        var detalle = Assert.Single(edicion.Detalles);
        Assert.Equal(30m, detalle.PesoAnteriorKg);
        Assert.Equal(22.5m, detalle.PesoNuevoKg);

        var costos = await db.CostosLote
            .AsNoTracking()
            .Include(x => x.DetallesMateriaPrima)
            .Where(x => x.LoteCafeId == loteId && x.EstadoCosto == EstadoCosto.Activo)
            .ToListAsync();
        var materiaPrima = Assert.Single(costos);
        Assert.Equal(ClaseCostoLote.MateriaPrima, materiaPrima.ClaseCostoLote);
        Assert.Equal(22.5m, materiaPrima.BaseCantidad);
        Assert.Equal(22.5m, Assert.Single(materiaPrima.DetallesMateriaPrima).PesoConsumidoKg);
    }

    [Fact]
    public async Task ActualizarConsumos_RegistraAuditoriaDeComprasAgregadasYRetiradas()
    {
        var factory = Factory;
        var usuarioId = await factory.SeedUserWithPermissionsAsync("servicio-edicion-auditoria@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra1 = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var compra2 = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var compra3 = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            factory,
            "LOTE-SERVICIO-AUDITORIA",
            compra1,
            catalogs,
            [(compra1.CompraCafeId, 20m), (compra2.CompraCafeId, 10m)]);

        using (var scope = factory.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<LoteCafeService>();
            var result = await service.ActualizarConsumosAsync(
                loteId,
                new ActualizarConsumosLoteRequest
                {
                    Consumos =
                    [
                        new ConsumoLoteCafeRequest { CompraCafeId = compra2.CompraCafeId, PesoKg = 15m },
                        new ConsumoLoteCafeRequest { CompraCafeId = compra3.CompraCafeId, PesoKg = 5m },
                    ],
                    Observacion = "Retira una compra y agrega otra.",
                },
                usuarioId,
                CancellationToken.None);

            Assert.True(result.IsSuccess, string.Join("; ", result.Errors.SelectMany(x => x.Value)));
        }

        using var verify = factory.Services.CreateScope();
        var db = verify.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var detalles = await db.EdicionesConsumoLote
            .AsNoTracking()
            .Where(x => x.LoteCafeId == loteId)
            .SelectMany(x => x.Detalles)
            .OrderBy(x => x.CompraCafeId)
            .ToListAsync();

        Assert.Equal(3, detalles.Count);
        Assert.Equal((20m, 0m), (detalles[0].PesoAnteriorKg, detalles[0].PesoNuevoKg));
        Assert.Equal((10m, 15m), (detalles[1].PesoAnteriorKg, detalles[1].PesoNuevoKg));
        Assert.Equal((0m, 5m), (detalles[2].PesoAnteriorKg, detalles[2].PesoNuevoKg));
    }

    [Fact]
    public async Task ActualizarConsumos_ValidaTodosLosErroresJuntosSinPersistir()
    {
        var factory = Factory;
        var usuarioId = await factory.SeedUserWithPermissionsAsync("servicio-edicion-validacion@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            factory,
            "LOTE-SERVICIO-VALIDACION",
            compra,
            catalogs,
            [(compra.CompraCafeId, 10m)]);

        using (var scope = factory.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<LoteCafeService>();
            var result = await service.ActualizarConsumosAsync(
                loteId,
                new ActualizarConsumosLoteRequest
                {
                    Consumos =
                    [
                        new ConsumoLoteCafeRequest { CompraCafeId = compra.CompraCafeId, PesoKg = 1.2345m },
                        new ConsumoLoteCafeRequest { CompraCafeId = compra.CompraCafeId, PesoKg = 2m },
                        new ConsumoLoteCafeRequest { CompraCafeId = compra.CompraCafeId, PesoKg = 0m },
                    ],
                    Observacion = "",
                },
                usuarioId,
                CancellationToken.None);

            Assert.Equal(OperationStatus.ValidationFailed, result.Status);
            Assert.Contains(nameof(ActualizarConsumosLoteRequest.Consumos), result.Errors.Keys);
            Assert.Contains(nameof(ActualizarConsumosLoteRequest.Observacion), result.Errors.Keys);
            Assert.True(result.Errors[nameof(ActualizarConsumosLoteRequest.Consumos)].Length >= 3);
        }

        using var verify = factory.Services.CreateScope();
        var db = verify.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        Assert.Equal(0, await db.EdicionesConsumoLote.CountAsync(x => x.LoteCafeId == loteId));
        Assert.Equal(
            1,
            await db.MovimientosInventarioCompraCafe.CountAsync(x =>
                x.LoteCafeId == loteId &&
                x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote));
    }

    [Fact]
    public async Task ActualizarConsumos_KgInsuficientes_RetornaValidationSinModificar()
    {
        var factory = Factory;
        var usuarioId = await factory.SeedUserWithPermissionsAsync("servicio-edicion-insuficiente@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 10m);
        var loteId = await CreateLoteAsync(
            factory,
            "LOTE-SERVICIO-INSUFICIENTE",
            compra,
            catalogs,
            [(compra.CompraCafeId, 6m)]);

        using (var scope = factory.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<LoteCafeService>();
            var result = await service.ActualizarConsumosAsync(
                loteId,
                new ActualizarConsumosLoteRequest
                {
                    Consumos = [new ConsumoLoteCafeRequest { CompraCafeId = compra.CompraCafeId, PesoKg = 10.002m }],
                    Observacion = "Supera el saldo.",
                },
                usuarioId,
                CancellationToken.None);

            Assert.Equal(OperationStatus.ValidationFailed, result.Status);
            Assert.Contains(nameof(ActualizarConsumosLoteRequest.Consumos), result.Errors.Keys);
        }

        using var verify = factory.Services.CreateScope();
        var db = verify.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var inventario = await db.InventariosCompraCafe
            .AsNoTracking()
            .SingleAsync(x => x.CompraCafeId == compra.CompraCafeId);
        Assert.Equal(4m, inventario.PesoDisponibleKg);
        Assert.Equal(6m, inventario.PesoConsumidoKg);
        Assert.Equal(0, await db.EdicionesConsumoLote.CountAsync(x => x.LoteCafeId == loteId));
    }

    [Fact]
    public async Task ActualizarConsumos_ConVentaActiva_AgregaYQuitaMateriaYGeneraAjusteSinAlterarVentaNiExistencias()
    {
        var factory = Factory;
        var usuarioId = await factory.SeedUserWithPermissionsAsync("servicio-edicion-venta-activa@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compraA = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var compraB = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            factory,
            "LOTE-SERVICIO-VENTA-ACTIVA",
            compraA,
            catalogs,
            [(compraA.CompraCafeId, 10m)]);

        VentaDetalle detalleVentaAntes;
        int movimientosLoteAntes;
        int existenciaAntes;
        decimal pesoProducidoAntes;
        using (var setup = factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var now = DateTime.UtcNow;
            var precio = new PrecioVenta
            {
                Nombre = $"Tarifa {Guid.NewGuid():N}",
                PresentacionCafeId = catalogs.Presentacion250Id,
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
                Estado = EstadoVenta.Registrada,
                EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
                Total = 50_000m,
                CreadoEn = now,
                Detalles =
                [
                    new VentaDetalle
                    {
                        LoteCafeId = loteId,
                        PresentacionCafeId = catalogs.Presentacion250Id,
                        TipoCafeId = catalogs.TipoGranoId,
                        PrecioVentaId = precio.PrecioVentaId,
                        CantidadPaquetes = 2,
                        PrecioUnitario = 25_000m,
                        Subtotal = 50_000m,
                        CostoUnitarioMateriaPrimaAplicado = 900m,
                        CostoUnitarioProduccionAplicado = 1_000m,
                        CostoMateriaPrimaTotalAplicado = 1_800m,
                        CostoProduccionTotalAplicado = 2_000m,
                        TipoCosteoAplicado = TipoCosteoAplicado.Real,
                        CreadoEn = now,
                    },
                ],
            };
            db.Ventas.Add(venta);
            await db.SaveChangesAsync();
            detalleVentaAntes = await db.VentaDetalles.AsNoTracking()
                .SingleAsync(x => x.VentaId == venta.VentaId);

            var lote = await db.LotesCafeTerminado.AsNoTracking()
                .SingleAsync(x => x.LoteCafeId == loteId);
            pesoProducidoAntes = lote.PesoProducidoKg!.Value;
            movimientosLoteAntes = await db.MovimientosLoteCafe.AsNoTracking()
                .CountAsync(x => x.LoteCafeExistencia!.LoteCafeId == loteId);
            existenciaAntes = await db.LotesCafeExistencias.AsNoTracking()
                .Where(x => x.LoteCafeId == loteId)
                .SumAsync(x => x.CantidadPaquetes);
        }

        OperationResult<LoteCafeDetalleDto> result;
        using (var scope = factory.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<LoteCafeService>();
            result = await service.ActualizarConsumosAsync(
                loteId,
                new ActualizarConsumosLoteRequest
                {
                    Consumos =
                    [
                        new ConsumoLoteCafeRequest
                        {
                            CompraCafeId = compraB.CompraCafeId,
                            PesoKg = 15m,
                        },
                    ],
                    Observacion = "Edición con venta activa: retira A y agrega B.",
                },
                usuarioId,
                CancellationToken.None);
        }

        Assert.True(result.IsSuccess, string.Join("; ", result.Errors.SelectMany(x => x.Value)));
        Assert.Equal(15m, result.Value!.PesoMateriaPrimaKg);
        Assert.Equal(pesoProducidoAntes, result.Value.PesoProducidoKg);
        Assert.True(result.Value.PuedeEditarMateriaPrima);
        Assert.True(result.Value.PuedeEditarLote);
        Assert.False(result.Value.PuedeEliminarse);
        Assert.Empty(result.Value.MotivosNoEditarMateriaPrima);
        Assert.Empty(result.Value.MotivosNoEditarLote);
        Assert.Contains(
            MotivosNoElegibilidadLoteCafe.VentaActiva,
            result.Value.MotivosNoEliminarLote);
        var consumo = Assert.Single(result.Value.Consumos);
        Assert.Equal(compraB.CompraCafeId, consumo.CompraCafeId);
        Assert.Equal(15m, consumo.PesoKg);

        using var verify = factory.Services.CreateScope();
        var verifyDb = verify.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var inventarioA = await verifyDb.InventariosCompraCafe.AsNoTracking()
            .SingleAsync(x => x.CompraCafeId == compraA.CompraCafeId);
        Assert.Equal(100m, inventarioA.PesoDisponibleKg);
        Assert.Equal(0m, inventarioA.PesoConsumidoKg);
        var inventarioB = await verifyDb.InventariosCompraCafe.AsNoTracking()
            .SingleAsync(x => x.CompraCafeId == compraB.CompraCafeId);
        Assert.Equal(85m, inventarioB.PesoDisponibleKg);
        Assert.Equal(15m, inventarioB.PesoConsumidoKg);

        var edicion = await verifyDb.EdicionesConsumoLote
            .AsNoTracking()
            .Include(x => x.Detalles)
            .SingleAsync(x => x.LoteCafeId == loteId);
        Assert.Equal(2, edicion.Detalles.Count);
        Assert.Contains(
            edicion.Detalles,
            x => x.CompraCafeId == compraA.CompraCafeId &&
                 x.PesoAnteriorKg == 10m &&
                 x.PesoNuevoKg == 0m);
        Assert.Contains(
            edicion.Detalles,
            x => x.CompraCafeId == compraB.CompraCafeId &&
                 x.PesoAnteriorKg == 0m &&
                 x.PesoNuevoKg == 15m);

        var costoMateria = await verifyDb.CostosLote
            .AsNoTracking()
            .Include(x => x.DetallesMateriaPrima)
            .SingleAsync(x =>
                x.LoteCafeId == loteId &&
                x.ClaseCostoLote == ClaseCostoLote.MateriaPrima &&
                x.EstadoCosto == EstadoCosto.Activo);
        Assert.Equal(15m, costoMateria.BaseCantidad);
        Assert.Equal(
            compraB.CompraCafeId,
            Assert.Single(costoMateria.DetallesMateriaPrima).CompraCafeId);

        var calculadora = new CostoLoteCalculadora(
            new CostoLoteRepository(verifyDb),
            new CatalogoCostoRepository(verifyDb));
        var costeo = await calculadora.CalcularCosteoAsync(loteId, CancellationToken.None);
        Assert.True(costeo.IsSuccess);
        var sku = Assert.Single(
            costeo.Value!.Presentaciones,
            x => x.PresentacionCafeId == catalogs.Presentacion250Id &&
                 x.TipoCafeId == catalogs.TipoGranoId);
        Assert.NotNull(sku.CostoUnitario);

        var detalleVentaDespues = await verifyDb.VentaDetalles.AsNoTracking()
            .SingleAsync(x => x.VentaDetalleId == detalleVentaAntes.VentaDetalleId);
        Assert.Equal(detalleVentaAntes.VentaId, detalleVentaDespues.VentaId);
        Assert.Equal(detalleVentaAntes.LoteCafeId, detalleVentaDespues.LoteCafeId);
        Assert.Equal(2, detalleVentaDespues.CantidadPaquetes);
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

        var ajuste = Assert.Single(await verifyDb.AjustesCostoVenta
            .AsNoTracking()
            .Where(x => x.VentaDetalleId == detalleVentaAntes.VentaDetalleId)
            .ToListAsync());
        Assert.Equal(detalleVentaAntes.VentaId, ajuste.VentaId);
        Assert.Equal(costoMateria.CostoLoteId, ajuste.CostoLoteId);
        Assert.Equal(2, ajuste.CantidadPaquetes);
        Assert.Equal(
            CosteoReglas.RedondearMoneda(
                sku.CostoUnitario!.Value * ajuste.CantidadPaquetes -
                detalleVentaAntes.CostoProduccionTotalAplicado!.Value),
            ajuste.Monto);

        var loteDespues = await verifyDb.LotesCafeTerminado.AsNoTracking()
            .SingleAsync(x => x.LoteCafeId == loteId);
        Assert.Equal(pesoProducidoAntes, loteDespues.PesoProducidoKg);
        Assert.Equal(
            existenciaAntes,
            await verifyDb.LotesCafeExistencias.AsNoTracking()
                .Where(x => x.LoteCafeId == loteId)
                .SumAsync(x => x.CantidadPaquetes));
        Assert.Equal(
            movimientosLoteAntes,
            await verifyDb.MovimientosLoteCafe.AsNoTracking()
                .CountAsync(x => x.LoteCafeExistencia!.LoteCafeId == loteId));
        Assert.Equal(
            1,
            await verifyDb.EdicionesConsumoLote.CountAsync(x => x.LoteCafeId == loteId));
    }

    [Fact]
    public async Task ActualizarConsumos_LoteEliminado_RetornaNotFound()
    {
        var factory = Factory;
        var usuarioId = await factory.SeedUserWithPermissionsAsync("servicio-edicion-eliminado@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            factory,
            "LOTE-SERVICIO-ELIMINADO",
            compra,
            catalogs,
            [(compra.CompraCafeId, 10m)]);
        await factory.SetLoteCafeEstadoAsync(loteId, EstadoLoteCafe.Eliminado);

        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<LoteCafeService>();
        var result = await service.ActualizarConsumosAsync(
            loteId,
            new ActualizarConsumosLoteRequest
            {
                Consumos = [new ConsumoLoteCafeRequest { CompraCafeId = compra.CompraCafeId, PesoKg = 5m }],
                Observacion = "Lote eliminado.",
            },
            usuarioId,
            CancellationToken.None);

        Assert.Equal(OperationStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task ActualizarConsumos_ConflictoDeConcurrencia_RetornaConflict()
    {
        var factory = Factory;
        var usuarioId = await factory.SeedUserWithPermissionsAsync("servicio-edicion-conflicto@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            factory,
            "LOTE-SERVICIO-CONFLICTO",
            compra,
            catalogs,
            [(compra.CompraCafeId, 10m)]);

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

        var result = await servicioConConflicto.ActualizarConsumosAsync(
            loteId,
            new ActualizarConsumosLoteRequest
            {
                Consumos = [new ConsumoLoteCafeRequest { CompraCafeId = compra.CompraCafeId, PesoKg = 12m }],
                Observacion = "Conflicto simulado.",
            },
            usuarioId,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Conflict, result.Status);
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
            int TipoCompraCafeId) catalogs,
        IReadOnlyList<(int CompraCafeId, decimal PesoKg)> consumos)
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
                Consumos = consumos.Select(x => new ConsumoLoteCafeRequest
                {
                    CompraCafeId = x.CompraCafeId,
                    PesoKg = x.PesoKg,
                }).ToList(),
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
