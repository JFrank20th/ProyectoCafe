using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Application.Web.Dtos;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Entities.Web;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Infrastructure.Repositories;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Pruebas transversales de la frontera de día calendario America/Bogota
/// (UTC-5): los instantes UTC se filtran/agrupan por el día local y las fechas
/// de negocio (DateOnly) conservan el día sin desplazamiento.
/// </summary>
public sealed class BusinessDayBoundaryTests
{
    private static readonly DateTimeOffset MadrugadaUtcDelDiaSiguiente =
        new(2026, 12, 2, 1, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task VentaRepository_FiltraPorDiaCalendarioBogota_Incluye22_36ZY01_00Z()
    {
        await using var db = CreateDbContext();
        db.Ventas.AddRange(
            NuevaVenta(1, new DateTime(2026, 11, 30, 4, 59, 59, DateTimeKind.Utc), 10m),  // Nov29 23:59:59 Bogotá
            NuevaVenta(2, new DateTime(2026, 11, 30, 22, 36, 0, DateTimeKind.Utc), 20m),  // Nov30 17:36 Bogotá
            NuevaVenta(3, new DateTime(2026, 12, 1, 1, 0, 0, DateTimeKind.Utc), 30m),     // Nov30 20:00 Bogotá
            NuevaVenta(4, new DateTime(2026, 12, 1, 4, 59, 59, DateTimeKind.Utc), 40m),   // Nov30 23:59:59 Bogotá
            NuevaVenta(5, new DateTime(2026, 12, 1, 5, 0, 0, DateTimeKind.Utc), 50m),     // Dic 1 00:00 Bogotá
            NuevaVenta(6, new DateTime(2026, 12, 1, 22, 36, 0, DateTimeKind.Utc), 60m),   // Dic 1 17:36 Bogotá
            NuevaVenta(7, new DateTime(2026, 12, 2, 1, 0, 0, DateTimeKind.Utc), 70m),     // Dic 1 20:00 Bogotá
            NuevaVenta(8, new DateTime(2026, 12, 2, 5, 0, 0, DateTimeKind.Utc), 80m));    // Dic 2 00:00 Bogotá
        await db.SaveChangesAsync();

        var repository = new VentaRepository(db);

        var noviembre30 = await repository.ListFilteredAsync(
            new VentaFiltro
            {
                FechaDesde = new DateOnly(2026, 11, 30),
                FechaHasta = new DateOnly(2026, 11, 30),
            },
            default);
        Assert.Equal(new[] { 4, 3, 2 }, noviembre30.Select(v => v.NumeroVenta).ToArray());

        var diciembre1 = await repository.ListFilteredAsync(
            new VentaFiltro
            {
                FechaDesde = new DateOnly(2026, 12, 1),
                FechaHasta = new DateOnly(2026, 12, 1),
            },
            default);
        Assert.Equal(new[] { 7, 6, 5 }, diciembre1.Select(v => v.NumeroVenta).ToArray());
    }

    [Fact]
    public void Ventas_22_36Z_PerteneceAlDiaBogota17_36()
    {
        var instante = new DateTime(2026, 12, 1, 22, 36, 0, DateTimeKind.Utc);
        var local = TimeZoneInfo.ConvertTimeFromUtc(instante, BusinessTime.BusinessTimeZone);

        Assert.Equal(new DateOnly(2026, 12, 1), BusinessTime.ToBusinessDate(instante));
        Assert.Equal(17, local.Hour);
        Assert.Equal(36, local.Minute);
        Assert.Equal(new DateTime(2026, 12, 1, 5, 0, 0, DateTimeKind.Utc),
            BusinessTime.ToUtcStartOfBusinessDay(new DateOnly(2026, 12, 1)));
        Assert.Equal(new DateTime(2026, 12, 2, 5, 0, 0, DateTimeKind.Utc),
            BusinessTime.ToUtcEndOfBusinessDayExclusive(new DateOnly(2026, 12, 1)));
    }

    [Fact]
    public async Task Evento01_00ZDelDiaSiguiente_PerteneceAlDiaBogotaAnterior_EnDashboard()
    {
        await using var db = CreateDbContext();
        db.Ventas.AddRange(
            NuevaVenta(1, new DateTime(2026, 11, 30, 22, 36, 0, DateTimeKind.Utc), 100m),
            NuevaVenta(2, new DateTime(2026, 12, 1, 1, 0, 0, DateTimeKind.Utc), 200m),
            NuevaVenta(3, new DateTime(2026, 12, 1, 5, 0, 0, DateTimeKind.Utc), 400m));
        await db.SaveChangesAsync();

        var service = new DashboardService(
            new DashboardRepository(db),
            new FixedTimeProvider(new DateTimeOffset(2026, 12, 1, 1, 0, 0, TimeSpan.Zero)));

        var resultado = await service.GetVentasAsync(null, null, null, default);

        Assert.True(resultado.IsSuccess);
        var dto = resultado.Value!;
        Assert.Equal(new DateOnly(2026, 11, 30), dto.Periodo.Hasta);
        Assert.Equal(2m, dto.CantidadVentas.Actual);
        Assert.Equal(300m, dto.MontoVendido.Actual);
        Assert.Equal(new DateOnly(2026, 11, 30), dto.Serie[^1].Fecha);
        Assert.Equal(300m, dto.Serie[^1].Monto);
        Assert.Equal(2, dto.Serie[^1].Cantidad);
    }

    [Fact]
    public async Task Evento01_00ZDelDiaSiguiente_PerteneceAlDiaBogotaAnterior_EnComisionesYWeb()
    {
        await using var db = CreateDbContext();
        var vendedor = new Vendedor
        {
            Nombre = "Vendedor",
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = MadrugadaUtcDelDiaSiguiente.UtcDateTime,
        };
        db.Vendedores.Add(vendedor);
        await db.SaveChangesAsync();

        var venta = NuevaVenta(1, MadrugadaUtcDelDiaSiguiente.UtcDateTime, 100m);
        var venta2 = NuevaVenta(2, MadrugadaUtcDelDiaSiguiente.UtcDateTime, 100m);
        db.Ventas.AddRange(venta, venta2);
        await db.SaveChangesAsync();

        db.ComisionesVenta.AddRange(
            new ComisionVenta
            {
                VentaId = venta.VentaId,
                VendedorId = vendedor.VendedorId,
                VendedorNombreAplicado = vendedor.Nombre,
                ModalidadAplicada = ModalidadComision.PorcentajeVenta,
                ValorAplicado = 5m,
                BaseCalculo = 100m,
                Monto = 5m,
                EstadoComision = EstadoComision.Pendiente,
                FechaCalculo = new DateTime(2026, 12, 1, 22, 36, 0, DateTimeKind.Utc),
                CreadoEn = MadrugadaUtcDelDiaSiguiente.UtcDateTime,
            },
            new ComisionVenta
            {
                VentaId = venta2.VentaId,
                VendedorId = vendedor.VendedorId,
                VendedorNombreAplicado = vendedor.Nombre,
                ModalidadAplicada = ModalidadComision.PorcentajeVenta,
                ValorAplicado = 5m,
                BaseCalculo = 100m,
                Monto = 5m,
                EstadoComision = EstadoComision.Pendiente,
                FechaCalculo = MadrugadaUtcDelDiaSiguiente.UtcDateTime,
                CreadoEn = MadrugadaUtcDelDiaSiguiente.UtcDateTime,
            });

        db.PedidosPublicos.AddRange(
            NuevoPedido("P-22-36", new DateTime(2026, 12, 1, 22, 36, 0, DateTimeKind.Utc)),
            NuevoPedido("P-01-00", MadrugadaUtcDelDiaSiguiente.UtcDateTime),
            NuevoPedido("P-05-00", new DateTime(2026, 12, 2, 5, 0, 0, DateTimeKind.Utc)));
        await db.SaveChangesAsync();

        var comisiones = await new ComisionVentaRepository(db).ListAsync(
            new ComisionVentaFiltro
            {
                FechaDesde = new DateOnly(2026, 12, 1),
                FechaHasta = new DateOnly(2026, 12, 1),
            },
            default);
        Assert.Equal(2, comisiones.Count);

        var pedidosRepo = new WebPedidoRepository(db);
        var diaLocal = await pedidosRepo.ListAdminAsync(
            new AdminOrderFilter
            {
                FechaDesde = new DateOnly(2026, 12, 1),
                FechaHasta = new DateOnly(2026, 12, 1),
                Page = 1,
                PageSize = 20,
            },
            default);
        Assert.Equal(2, diaLocal.Total);
        Assert.Equal(
            new[] { "P-01-00", "P-22-36" },
            diaLocal.Items.Select(p => p.CodigoPublico).ToArray());

        var diaSiguiente = await pedidosRepo.ListAdminAsync(
            new AdminOrderFilter
            {
                FechaDesde = new DateOnly(2026, 12, 2),
                FechaHasta = new DateOnly(2026, 12, 2),
                Page = 1,
                PageSize = 20,
            },
            default);
        Assert.Equal("P-05-00", Assert.Single(diaSiguiente.Items).CodigoPublico);
    }

    [Fact]
    public async Task CompraCafeRepository_FiltraFechaCompraDateOnly()
    {
        await using var db = CreateDbContext();
        db.ComprasCafe.AddRange(
            NuevaCompra(1, new DateOnly(2026, 11, 30)),
            NuevaCompra(2, new DateOnly(2026, 12, 1)));
        await db.SaveChangesAsync();

        var repository = new CompraCafeRepository(db);
        var resultado = await repository.ListAsync(
            new CompraCafeFiltro
            {
                FechaDesde = new DateOnly(2026, 12, 1),
                FechaHasta = new DateOnly(2026, 12, 1),
            },
            default);

        Assert.Equal(2, Assert.Single(resultado).NumeroCompra);
    }

    [Fact]
    public async Task PagoVenta_EnMadrugadaUtc_ValidaYGuardaDiaBogota()
    {
        await using var db = CreateDbContext();
        var venta = NuevaVenta(1, MadrugadaUtcDelDiaSiguiente.UtcDateTime, 100m);
        db.Ventas.Add(venta);
        await db.SaveChangesAsync();

        var provider = new FixedTimeProvider(MadrugadaUtcDelDiaSiguiente);
        var service = new PagoVentaService(
            new VentaRepository(db),
            new PagoVentaRepository(db),
            new UnitOfWork(db),
            provider);

        var futuro = await service.RegisterPagoAsync(
            venta.VentaId,
            new CreatePagoVentaRequest
            {
                Monto = 50m,
                FechaPago = new DateOnly(2026, 12, 2),
                MetodoPago = "Efectivo",
            },
            null,
            default);
        Assert.Equal(OperationStatus.ValidationFailed, futuro.Status);

        var valido = await service.RegisterPagoAsync(
            venta.VentaId,
            new CreatePagoVentaRequest
            {
                Monto = 50m,
                FechaPago = new DateOnly(2026, 12, 1),
                MetodoPago = "Efectivo",
            },
            null,
            default);
        Assert.True(valido.IsSuccess);

        var pago = await db.PagosVenta.AsNoTracking().SingleAsync();
        Assert.Equal(new DateOnly(2026, 12, 1), pago.FechaPago);
        Assert.Equal(MadrugadaUtcDelDiaSiguiente.UtcDateTime, pago.CreadoEn);
        Assert.Equal(DateTimeKind.Utc, pago.CreadoEn.Kind);
    }

    [Fact]
    public async Task ComisionVenta_MarcarPagadaEnMadrugadaUtc_UsaDiaBogota()
    {
        await using var db = CreateDbContext();
        var vendedor = new Vendedor
        {
            Nombre = "Vendedor",
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = MadrugadaUtcDelDiaSiguiente.UtcDateTime,
        };
        db.Vendedores.Add(vendedor);
        await db.SaveChangesAsync();

        var venta = NuevaVenta(1, MadrugadaUtcDelDiaSiguiente.UtcDateTime, 100m);
        db.Ventas.Add(venta);
        await db.SaveChangesAsync();

        var comision = new ComisionVenta
        {
            VentaId = venta.VentaId,
            VendedorId = vendedor.VendedorId,
            VendedorNombreAplicado = vendedor.Nombre,
            ModalidadAplicada = ModalidadComision.PorcentajeVenta,
            ValorAplicado = 5m,
            BaseCalculo = 100m,
            Monto = 5m,
            EstadoComision = EstadoComision.Pendiente,
            FechaCalculo = MadrugadaUtcDelDiaSiguiente.UtcDateTime,
            CreadoEn = MadrugadaUtcDelDiaSiguiente.UtcDateTime,
        };
        db.ComisionesVenta.Add(comision);
        await db.SaveChangesAsync();

        var provider = new FixedTimeProvider(MadrugadaUtcDelDiaSiguiente);
        var service = new ComisionVentaService(
            new ComisionVentaRepository(db),
            new UnitOfWork(db),
            provider);

        var result = await service.MarcarPagadaAsync(
            comision.ComisionVentaId,
            new PagarComisionVentaRequest(),
            null,
            default);

        Assert.True(result.IsSuccess);
        var stored = await db.ComisionesVenta.AsNoTracking().SingleAsync();
        Assert.Equal(new DateOnly(2026, 12, 1), stored.FechaPago);
        Assert.Equal(MadrugadaUtcDelDiaSiguiente.UtcDateTime, stored.ActualizadoEn);
    }

    [Fact]
    public async Task ReglaComision_VigenciaPorDefectoEnMadrugadaUtc_UsaDiaBogota()
    {
        await using var db = CreateDbContext();
        var provider = new FixedTimeProvider(MadrugadaUtcDelDiaSiguiente);
        var service = new ReglaComisionService(
            new ReglaComisionRepository(db),
            new VendedorRepository(db),
            new UnitOfWork(db),
            provider);

        var result = await service.CreateReglaAsync(
            new UpsertReglaComisionRequest
            {
                Nombre = "Regla por defecto",
                Modalidad = ModalidadComision.PorcentajeVenta,
                Valor = 5m,
            },
            default);

        Assert.True(result.IsSuccess);
        var stored = await db.ReglasComision.AsNoTracking().SingleAsync();
        Assert.Equal(new DateOnly(2026, 12, 1), stored.VigenteDesde);
        Assert.Equal(MadrugadaUtcDelDiaSiguiente.UtcDateTime, stored.CreadoEn);
    }

    [Fact]
    public async Task Rentabilidad_AgrupaPorDiaYMesCalendarioBogota()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        await RentabilidadTestData.SeedVentasEjemploAsync(db, seed);

        // 2027-01-01 01:00 UTC = 2026-12-31 20:00 en America/Bogota.
        await RentabilidadTestData.CrearVentaAsync(
            db,
            seed.Lote.LoteCafeId,
            seed.Presentacion250.PresentacionCafeId,
            seed.TipoCafe.TipoCafeId,
            cantidadPaquetes: 10,
            precioUnitario: 9_000m,
            costoUnitarioProduccion: null,
            fechaVenta: new DateTime(2027, 1, 1, 1, 0, 0, DateTimeKind.Utc));

        var service = RentabilidadTestData.CreateService(db);

        var diciembre = (await service.GetResumenAsync("2026-12", default)).Value!;
        Assert.Equal(90_000m, diciembre.Kpis.Ingresos);
        var serie = Assert.Single(diciembre.Series);
        Assert.Equal(2026, serie.Anio);
        Assert.Equal(12, serie.Mes);
        Assert.Equal(90_000m, serie.Ingresos);
        Assert.Equal(new DateOnly(2026, 12, 31), diciembre.Periodo.Hasta);

        var dia31 = (await service.GetResumenAsync("2026-12-31", default)).Value!;
        Assert.Equal(90_000m, dia31.Kpis.Ingresos);

        var enero = (await service.GetResumenAsync("2027-01", default)).Value!;
        Assert.Equal(0m, enero.Kpis.Ingresos);
        Assert.Empty(enero.Series);

        var dia1 = (await service.GetResumenAsync("2027-01-01", default)).Value!;
        Assert.Equal(0m, dia1.Kpis.Ingresos);
    }

    [Fact]
    public async Task CostoLote_FechaCostoDerivadaDeConsumo_UsaFechaNegocioLocal()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateOnly(2026, 1, 1));
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-COSTO-FECHA-LOCAL",
            new DateOnly(2026, 12, 1),
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 20)]);

        var movimiento = await db.MovimientosInventarioCompraCafe.SingleAsync(
            m => m.LoteCafeId == lote.Lote.LoteCafeId &&
                 m.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote);
        movimiento.FechaMovimiento = new DateTime(2026, 12, 2, 1, 0, 0, DateTimeKind.Utc);
        await db.SaveChangesAsync();

        var provider = new FixedTimeProvider(MadrugadaUtcDelDiaSiguiente);
        var service = new CostoLoteService(
            new CostoLoteRepository(db),
            new CatalogoCostoRepository(db),
            new CostoLoteCalculadora(
                new CostoLoteRepository(db),
                new CatalogoCostoRepository(db)),
            new UnitOfWork(db),
            provider);

        await service.SincronizarMateriaPrimaAsync(lote.Lote.LoteCafeId, default);

        var costo = await db.CostosLote
            .AsNoTracking()
            .SingleAsync(c => c.LoteCafeId == lote.Lote.LoteCafeId &&
                              c.ClaseCostoLote == ClaseCostoLote.MateriaPrima);
        Assert.Equal(new DateOnly(2026, 12, 1), costo.FechaCosto);
    }

    private static ProyectoCafeDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseInMemoryDatabase($"business-day-boundary-{Guid.NewGuid():N}")
            .Options;
        return new ProyectoCafeDbContext(options);
    }

    private static Venta NuevaVenta(int numeroVenta, DateTime fechaVenta, decimal total) =>
        new()
        {
            NumeroVenta = numeroVenta,
            FechaVenta = fechaVenta,
            Estado = EstadoVenta.Registrada,
            EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
            Total = total,
            CreadoEn = fechaVenta,
        };

    private static CompraCafe NuevaCompra(int numeroCompra, DateOnly fechaCompra) =>
        new()
        {
            NumeroCompra = numeroCompra,
            FechaCompra = fechaCompra,
            CaficultorId = 1,
            TipoCompraCafeId = 1,
            PesoInicialKg = 10m,
            CaficultorNombreAplicado = "Caficultor",
            CaficultorIdentificacionAplicada = "123",
            TipoCompraCodigoAplicado = "LAVADO",
            TipoCompraNombreAplicado = "Lavado",
            CreadoEn = BusinessTime.ToUtcStartOfBusinessDay(fechaCompra),
        };

    private static PedidoPublico NuevoPedido(string codigo, DateTime creadoEn) =>
        new()
        {
            CodigoPublico = codigo,
            TokenConsultaHash = "hash",
            TokenConsultaExpiraEn = creadoEn.AddDays(1),
            CreadoEn = creadoEn,
        };

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
