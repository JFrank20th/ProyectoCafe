using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Infrastructure.Repositories;

namespace ProyectoCafe.Tests;

public sealed class ComisionVentaServiceTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task RegistrarComision_PorcentajeVenta_RedondeaAwayFromZero()
    {
        await using var db = CreateDbContext();
        var (venta, vendedor, regla) = await SeedBaseAsync(
            db,
            ModalidadComision.PorcentajeVenta,
            5m,
            totalVenta: 10_000.10m);
        var service = CreateService(db);

        var result = await service.RegistrarComisionAsync(
            venta,
            vendedor,
            regla,
            totalVenta: 10_000.10m,
            unidadesVendidas: 4,
            costoProduccionAplicado: 6_000m,
            fechaCalculo: Now.UtcDateTime,
            usuarioId: 7,
            default);

        Assert.True(result.IsSuccess);
        await db.SaveChangesAsync();

        var comision = await db.ComisionesVenta.AsNoTracking().SingleAsync();
        Assert.Equal(ModalidadComision.PorcentajeVenta, comision.ModalidadAplicada);
        Assert.Equal(10_000.10m, comision.BaseCalculo);
        Assert.Equal(500.01m, comision.Monto);
        Assert.Equal(5m, comision.ValorAplicado);
        Assert.Equal(EstadoComision.Pendiente, comision.EstadoComision);
        Assert.Equal(7, comision.UsuarioId);
    }

    [Fact]
    public async Task RegistrarComision_ValorFijoPorVenta_UsaTotalYRedondea()
    {
        await using var db = CreateDbContext();
        var (venta, vendedor, regla) = await SeedBaseAsync(
            db,
            ModalidadComision.ValorFijoPorVenta,
            750.5555m,
            totalVenta: 8_000m);
        var service = CreateService(db);

        var result = await service.RegistrarComisionAsync(
            venta,
            vendedor,
            regla,
            totalVenta: 8_000m,
            unidadesVendidas: 3,
            costoProduccionAplicado: null,
            fechaCalculo: Now.UtcDateTime,
            usuarioId: null,
            default);

        Assert.True(result.IsSuccess);
        await db.SaveChangesAsync();

        var comision = await db.ComisionesVenta.AsNoTracking().SingleAsync();
        Assert.Equal(8_000m, comision.BaseCalculo);
        Assert.Equal(750.56m, comision.Monto);
    }

    [Fact]
    public async Task RegistrarComision_ValorFijoPorUnidad_UsaUnidadesVendidas()
    {
        await using var db = CreateDbContext();
        var (venta, vendedor, regla) = await SeedBaseAsync(
            db,
            ModalidadComision.ValorFijoPorUnidad,
            1_250.5555m,
            totalVenta: 12_000m);
        var service = CreateService(db);

        var result = await service.RegistrarComisionAsync(
            venta,
            vendedor,
            regla,
            totalVenta: 12_000m,
            unidadesVendidas: 3,
            costoProduccionAplicado: null,
            fechaCalculo: Now.UtcDateTime,
            usuarioId: null,
            default);

        Assert.True(result.IsSuccess);
        await db.SaveChangesAsync();

        var comision = await db.ComisionesVenta.AsNoTracking().SingleAsync();
        Assert.Equal(3m, comision.BaseCalculo);
        Assert.Equal(3_751.67m, comision.Monto);
    }

    [Fact]
    public async Task RegistrarComision_PorcentajeUtilidad_UsaVentaMenosCosto()
    {
        await using var db = CreateDbContext();
        var (venta, vendedor, regla) = await SeedBaseAsync(
            db,
            ModalidadComision.PorcentajeUtilidad,
            12.5m,
            totalVenta: 10_000m);
        var service = CreateService(db);

        var result = await service.RegistrarComisionAsync(
            venta,
            vendedor,
            regla,
            totalVenta: 10_000m,
            unidadesVendidas: 5,
            costoProduccionAplicado: 6_000.10m,
            fechaCalculo: Now.UtcDateTime,
            usuarioId: null,
            default);

        Assert.True(result.IsSuccess);
        await db.SaveChangesAsync();

        var comision = await db.ComisionesVenta.AsNoTracking().SingleAsync();
        Assert.Equal(3_999.90m, comision.BaseCalculo);
        Assert.Equal(499.99m, comision.Monto);
    }

    [Fact]
    public async Task RegistrarComision_SinUnidadesComputables_NoRegistraComision()
    {
        await using var db = CreateDbContext();
        var (venta, vendedor, regla) = await SeedBaseAsync(
            db,
            ModalidadComision.PorcentajeVenta,
            5m,
            totalVenta: 0m);
        var service = CreateService(db);

        var result = await service.RegistrarComisionAsync(
            venta,
            vendedor,
            regla,
            totalVenta: 0m,
            unidadesVendidas: 0,
            costoProduccionAplicado: null,
            fechaCalculo: Now.UtcDateTime,
            usuarioId: null,
            default);

        Assert.True(result.IsSuccess);
        await db.SaveChangesAsync();
        Assert.Equal(0, await db.ComisionesVenta.CountAsync());
    }

    [Fact]
    public async Task RegistrarComision_BaseCero_NoRegistraComision()
    {
        await using var db = CreateDbContext();
        var (venta, vendedor, regla) = await SeedBaseAsync(
            db,
            ModalidadComision.PorcentajeUtilidad,
            10m,
            totalVenta: 6_000m);
        var service = CreateService(db);

        var result = await service.RegistrarComisionAsync(
            venta,
            vendedor,
            regla,
            totalVenta: 6_000m,
            unidadesVendidas: 1,
            costoProduccionAplicado: 6_000m,
            fechaCalculo: Now.UtcDateTime,
            usuarioId: null,
            default);

        Assert.True(result.IsSuccess);
        await db.SaveChangesAsync();
        Assert.Equal(0, await db.ComisionesVenta.CountAsync());
    }

    [Fact]
    public async Task RegistrarComision_PorcentajeUtilidadSinCosto_Rechaza()
    {
        await using var db = CreateDbContext();
        var (venta, vendedor, regla) = await SeedBaseAsync(
            db,
            ModalidadComision.PorcentajeUtilidad,
            5m,
            totalVenta: 10_000m);
        var service = CreateService(db);

        var result = await service.RegistrarComisionAsync(
            venta,
            vendedor,
            regla,
            totalVenta: 10_000m,
            unidadesVendidas: 5,
            costoProduccionAplicado: null,
            fechaCalculo: Now.UtcDateTime,
            usuarioId: null,
            default);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.Equal(0, await db.ComisionesVenta.CountAsync());
    }

    [Fact]
    public async Task RegistrarComision_VendedorSinReglaAsignada_Rechaza()
    {
        await using var db = CreateDbContext();
        var (venta, vendedor, regla) = await SeedBaseAsync(
            db,
            ModalidadComision.PorcentajeVenta,
            5m,
            totalVenta: 10_000m,
            asignarReglaAlVendedor: false);
        var service = CreateService(db);

        var result = await service.RegistrarComisionAsync(
            venta,
            vendedor,
            regla,
            totalVenta: 10_000m,
            unidadesVendidas: 5,
            costoProduccionAplicado: 6_000m,
            fechaCalculo: Now.UtcDateTime,
            usuarioId: null,
            default);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.Contains(nameof(Vendedor.ReglaComisionId), result.Errors.Keys);
    }

    [Fact]
    public async Task RegistrarComision_Duplicada_RechazaLaSegunda()
    {
        await using var db = CreateDbContext();
        var (venta, vendedor, regla) = await SeedBaseAsync(
            db,
            ModalidadComision.PorcentajeVenta,
            5m,
            totalVenta: 10_000m);
        var service = CreateService(db);

        var primera = await service.RegistrarComisionAsync(
            venta,
            vendedor,
            regla,
            totalVenta: 10_000m,
            unidadesVendidas: 5,
            costoProduccionAplicado: 6_000m,
            fechaCalculo: Now.UtcDateTime,
            usuarioId: null,
            default);
        Assert.True(primera.IsSuccess);
        await db.SaveChangesAsync();

        var segunda = await service.RegistrarComisionAsync(
            venta,
            vendedor,
            regla,
            totalVenta: 10_000m,
            unidadesVendidas: 5,
            costoProduccionAplicado: 6_000m,
            fechaCalculo: Now.UtcDateTime,
            usuarioId: null,
            default);

        Assert.Equal(OperationStatus.ValidationFailed, segunda.Status);
        Assert.Equal(1, await db.ComisionesVenta.CountAsync());
    }

    [Fact]
    public async Task MarcarPagada_RegistraFechaReferenciaYEstado()
    {
        await using var db = CreateDbContext();
        var comision = await SeedComisionAsync(db);
        var service = CreateService(db);

        var result = await service.MarcarPagadaAsync(
            comision.ComisionVentaId,
            new PagarComisionVentaRequest
            {
                FechaPago = Now.UtcDateTime.AddDays(-1).ToDateOnly(),
                ReferenciaPago = "TRF-001",
                Observacion = "Pago quincenal",
            },
            usuarioId: 9,
            default);

        Assert.True(result.IsSuccess);

        var stored = await db.ComisionesVenta.AsNoTracking().SingleAsync();
        Assert.Equal(EstadoComision.Pagada, stored.EstadoComision);
        Assert.Equal(DateOnly.FromDateTime(Now.UtcDateTime.AddDays(-1)), stored.FechaPago);
        Assert.Equal("TRF-001", stored.ReferenciaPago);
        Assert.Equal(9, stored.UsuarioId);
        Assert.Equal(comision.Monto, stored.Monto);
    }

    [Fact]
    public async Task Anular_ConservaMontoYRegistraMotivo()
    {
        await using var db = CreateDbContext();
        var comision = await SeedComisionAsync(db);
        var service = CreateService(db);

        var result = await service.AnularAsync(
            comision.ComisionVentaId,
            "Venta anulada por devolución",
            usuarioId: 11,
            default);

        Assert.True(result.IsSuccess);

        var stored = await db.ComisionesVenta.AsNoTracking().SingleAsync();
        Assert.Equal(EstadoComision.Anulada, stored.EstadoComision);
        Assert.Equal(comision.Monto, stored.Monto);
        Assert.Equal(comision.BaseCalculo, stored.BaseCalculo);
        Assert.Equal("Venta anulada por devolución", stored.MotivoAnulacion);
        Assert.NotNull(stored.AnuladaEn);
        Assert.Equal(11, stored.UsuarioId);
    }

    [Fact]
    public async Task Anular_ComisionPagada_ConservaPagoYAnula()
    {
        await using var db = CreateDbContext();
        var comision = await SeedComisionAsync(db);
        var service = CreateService(db);

        var pago = await service.MarcarPagadaAsync(
            comision.ComisionVentaId,
            new PagarComisionVentaRequest
            {
                FechaPago = Now.UtcDateTime.AddDays(-1).ToDateOnly(),
                ReferenciaPago = "TRF-002",
            },
            usuarioId: 9,
            default);
        Assert.True(pago.IsSuccess);

        var anulacion = await service.AnularAsync(
            comision.ComisionVentaId,
            "Pago reversado",
            usuarioId: 10,
            default);
        Assert.True(anulacion.IsSuccess);

        var stored = await db.ComisionesVenta.AsNoTracking().SingleAsync();
        Assert.Equal(EstadoComision.Anulada, stored.EstadoComision);
        Assert.Equal("TRF-002", stored.ReferenciaPago);
        Assert.Equal(comision.Monto, stored.Monto);
    }

    [Fact]
    public async Task ReglaComision_PorcentajeMayorA100_Rechaza()
    {
        await using var db = CreateDbContext();
        var service = CreateReglaService(db);

        var result = await service.CreateReglaAsync(
            new UpsertReglaComisionRequest
            {
                Nombre = "Comisión inválida",
                Modalidad = ModalidadComision.PorcentajeVenta,
                Valor = 101m,
                VigenteDesde = Now.UtcDateTime.Date.ToDateOnly(),
            },
            default);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.Contains(nameof(UpsertReglaComisionRequest.Valor), result.Errors.Keys);
    }

    [Fact]
    public async Task ReglaComision_VigenciaSolapada_Rechaza()
    {
        await using var db = CreateDbContext();
        var service = CreateReglaService(db);

        var primera = await service.CreateReglaAsync(
            new UpsertReglaComisionRequest
            {
                Nombre = "Comisión estándar",
                Modalidad = ModalidadComision.PorcentajeVenta,
                Valor = 5m,
                VigenteDesde = new DateOnly(2026, 1, 1),
                VigenteHasta = new DateOnly(2026, 6, 30),
            },
            default);
        Assert.True(primera.IsSuccess);

        var solapada = await service.CreateReglaAsync(
            new UpsertReglaComisionRequest
            {
                Nombre = "Comisión estándar",
                Modalidad = ModalidadComision.PorcentajeVenta,
                Valor = 7m,
                VigenteDesde = new DateOnly(2026, 6, 1),
                VigenteHasta = new DateOnly(2026, 12, 31),
            },
            default);

        Assert.Equal(OperationStatus.ValidationFailed, solapada.Status);
        Assert.Contains(
            nameof(UpsertReglaComisionRequest.VigenteDesde),
            solapada.Errors.Keys);
    }

    private static ProyectoCafeDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseInMemoryDatabase($"comision-venta-{Guid.NewGuid():N}")
            .Options;

        return new ProyectoCafeDbContext(options);
    }

    private static ComisionVentaService CreateService(ProyectoCafeDbContext db) =>
        new(
            new ComisionVentaRepository(db),
            new UnitOfWork(db),
            new FixedTimeProvider(Now));

    private static ReglaComisionService CreateReglaService(ProyectoCafeDbContext db) =>
        new(
            new ReglaComisionRepository(db),
            new VendedorRepository(db),
            new UnitOfWork(db),
            new FixedTimeProvider(Now));

    private static async Task<(Venta Venta, Vendedor Vendedor, ReglaComision Regla)>
        SeedBaseAsync(
            ProyectoCafeDbContext db,
            ModalidadComision modalidad,
            decimal valor,
            decimal totalVenta,
            bool asignarReglaAlVendedor = true)
    {
        var now = Now.UtcDateTime;
        var regla = new ReglaComision
        {
            Nombre = $"Regla {Guid.NewGuid():N}",
            Modalidad = modalidad,
            Valor = valor,
            VigenteDesde = new DateOnly(2026, 1, 1),
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        var vendedor = new Vendedor
        {
            Nombre = $"Vendedor {Guid.NewGuid():N}",
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };

        db.ReglasComision.Add(regla);
        db.Vendedores.Add(vendedor);
        await db.SaveChangesAsync();

        if (asignarReglaAlVendedor)
        {
            vendedor.ReglaComisionId = regla.ReglaComisionId;
        }

        var venta = new Venta
        {
            NumeroVenta = Random.Shared.Next(1, int.MaxValue),
            FechaVenta = now,
            Total = totalVenta,
            Estado = EstadoVenta.Registrada,
            EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
            CreadoEn = now,
        };

        db.Ventas.Add(venta);
        await db.SaveChangesAsync();

        return (venta, vendedor, regla);
    }

    private static async Task<ComisionVenta> SeedComisionAsync(ProyectoCafeDbContext db)
    {
        var (venta, vendedor, regla) = await SeedBaseAsync(
            db,
            ModalidadComision.PorcentajeVenta,
            5m,
            totalVenta: 10_000m);
        var service = CreateService(db);

        var result = await service.RegistrarComisionAsync(
            venta,
            vendedor,
            regla,
            totalVenta: 10_000m,
            unidadesVendidas: 3,
            costoProduccionAplicado: 6_000m,
            fechaCalculo: Now.UtcDateTime,
            usuarioId: null,
            default);
        Assert.True(result.IsSuccess);
        await db.SaveChangesAsync();

        return await db.ComisionesVenta.AsNoTracking().SingleAsync();
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
