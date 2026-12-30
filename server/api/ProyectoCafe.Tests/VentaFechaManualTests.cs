using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Inventario;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Validaciones y persistencia de la fecha manual de venta frente a la fecha
/// de producción de los lotes seleccionados.
/// </summary>
public sealed class VentaFechaManualTests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    public VentaFechaManualTests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task FechaVentaPasadaValida_SeGuardaEnVentaYMovimiento()
    {
        var factory = Factory;
        var today = BusinessTime.ToBusinessDate(DateTime.UtcNow);
        var escenario = await SeedEscenarioAsync(factory, today.AddDays(-5));
        var fechaSolicitada = BusinessTime
            .ToUtcStartOfBusinessDay(today.AddDays(-2))
            .AddHours(12);

        var result = await CreateVentaAsync(
            factory,
            escenario,
            fechaVenta: fechaSolicitada,
            observacion: $"Venta fecha pasada {escenario.Suffix}");

        Assert.True(result.IsSuccess, ResultMessage(result));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var venta = await db.Ventas.AsNoTracking()
            .SingleAsync(x => x.VentaId == result.Value);
        var movimiento = await db.MovimientosLoteCafe.AsNoTracking()
            .SingleAsync(x => x.Referencia == $"VENTA-{venta.NumeroVenta}");

        Assert.Equal(fechaSolicitada, venta.FechaVenta);
        Assert.Equal(fechaSolicitada, movimiento.FechaMovimiento);
    }

    [Fact]
    public async Task FechaVentaFutura_Rechaza()
    {
        var factory = Factory;
        var today = BusinessTime.ToBusinessDate(DateTime.UtcNow);
        var escenario = await SeedEscenarioAsync(factory, today.AddDays(-5));
        var fechaFutura = BusinessTime
            .ToUtcStartOfBusinessDay(today.AddDays(1))
            .AddHours(12);
        var observacion = $"Venta fecha futura {escenario.Suffix}";

        var result = await CreateVentaAsync(
            factory,
            escenario,
            fechaVenta: fechaFutura,
            observacion: observacion);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.Contains(nameof(CreateVentaRequest.FechaVenta), result.Errors.Keys);
        Assert.Contains(
            "La fecha de la venta no puede ser futura.",
            result.Errors[nameof(CreateVentaRequest.FechaVenta)]);
        await AssertVentaNoPersistidaAsync(factory, observacion);
    }

    [Fact]
    public async Task FechaVentaAnteriorAProduccionDeUnLote_Rechaza()
    {
        var factory = Factory;
        var today = BusinessTime.ToBusinessDate(DateTime.UtcNow);
        var escenario = await SeedEscenarioAsync(
            factory,
            today.AddDays(-5),
            today.AddDays(-2));
        var loteMasReciente = escenario.Lotes[1];
        // 23:00 en America/Bogota del día anterior a la producción: aunque en
        // UTC ya sea el día de producción, la fecha de negocio es anterior.
        var fechaSolicitada = BusinessTime
            .ToUtcStartOfBusinessDay(loteMasReciente.FechaProduccion.AddDays(-1))
            .AddHours(23);
        var observacion = $"Venta anterior a produccion {escenario.Suffix}";

        var result = await CreateVentaAsync(
            factory,
            escenario,
            fechaVenta: fechaSolicitada,
            observacion: observacion);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.Contains(nameof(CreateVentaRequest.FechaVenta), result.Errors.Keys);
        Assert.Contains(
            "La fecha de la venta no puede ser anterior a la fecha de producción de los lotes seleccionados.",
            result.Errors[nameof(CreateVentaRequest.FechaVenta)]);
        await AssertVentaNoPersistidaAsync(factory, observacion);
    }

    [Fact]
    public async Task FechaVentaIgualAFechaProduccion_Acepta()
    {
        var factory = Factory;
        var today = BusinessTime.ToBusinessDate(DateTime.UtcNow);
        var fechaProduccion = today.AddDays(-3);
        var escenario = await SeedEscenarioAsync(factory, fechaProduccion);
        // 20:00 en America/Bogota del mismo día de negocio, ya en el día UTC siguiente.
        var fechaSolicitada = BusinessTime
            .ToUtcStartOfBusinessDay(fechaProduccion)
            .AddHours(20);

        var result = await CreateVentaAsync(
            factory,
            escenario,
            fechaVenta: fechaSolicitada,
            observacion: $"Venta misma fecha produccion {escenario.Suffix}");

        Assert.True(result.IsSuccess, ResultMessage(result));
        Assert.Equal(fechaProduccion, BusinessTime.ToBusinessDate(fechaSolicitada));
        Assert.NotEqual(
            DateOnly.FromDateTime(fechaSolicitada),
            BusinessTime.ToBusinessDate(fechaSolicitada));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var venta = await db.Ventas.AsNoTracking()
            .SingleAsync(x => x.VentaId == result.Value);
        Assert.Equal(fechaSolicitada, venta.FechaVenta);
    }

    [Fact]
    public async Task FechaVentaNula_ConservaComportamientoActual()
    {
        var factory = Factory;
        var today = BusinessTime.ToBusinessDate(DateTime.UtcNow);
        var escenario = await SeedEscenarioAsync(factory, today);
        var antes = BusinessTime.GetUtcNow(TimeProvider.System);

        var result = await CreateVentaAsync(
            factory,
            escenario,
            fechaVenta: null,
            observacion: $"Venta sin fecha manual {escenario.Suffix}");

        Assert.True(result.IsSuccess, ResultMessage(result));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var venta = await db.Ventas.AsNoTracking()
            .SingleAsync(x => x.VentaId == result.Value);
        var movimiento = await db.MovimientosLoteCafe.AsNoTracking()
            .SingleAsync(x => x.Referencia == $"VENTA-{venta.NumeroVenta}");

        Assert.True(venta.FechaVenta >= antes);
        Assert.Equal(today, BusinessTime.ToBusinessDate(venta.FechaVenta));
        Assert.Equal(venta.FechaVenta, movimiento.FechaMovimiento);
    }

    private static async Task<Escenario> SeedEscenarioAsync(
        ProyectoCafeApiFactory factory,
        params DateOnly[] fechasProduccion)
    {
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();

        using var scope = factory.Services.CreateScope();
        var loteService = scope.ServiceProvider.GetRequiredService<LoteCafeService>();
        var lotes = new List<LoteEscenario>();

        for (var index = 0; index < fechasProduccion.Length; index++)
        {
            var fechaProduccion = fechasProduccion[index];
            var loteResult = await loteService.CreateLoteAsync(
                new CreateLoteCafeRequest
                {
                    CodigoLote = $"LOTE-FECHA-VENTA-{suffix}-{index}",
                    FechaProduccion = fechaProduccion.ToDateOnly(),
                    Observacion = "Lote de prueba de fecha manual de venta.",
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
            Assert.True(loteResult.IsSuccess, ResultMessage(loteResult));
            lotes.Add(new LoteEscenario(loteResult.Value, fechaProduccion));
        }

        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var precio = new PrecioVenta
        {
            Nombre = $"Tarifa fecha venta {suffix}",
            PresentacionCafeId = catalogs.Presentacion250Id,
            Precio = 20_000m,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = DateTime.UtcNow,
        };
        db.PreciosVenta.Add(precio);
        await db.SaveChangesAsync();

        return new Escenario(
            lotes,
            precio.PrecioVentaId,
            catalogs.Presentacion250Id,
            catalogs.TipoGranoId,
            suffix);
    }

    private static async Task<OperationResult<int>> CreateVentaAsync(
        ProyectoCafeApiFactory factory,
        Escenario escenario,
        DateTime? fechaVenta,
        string observacion)
    {
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<VentaService>();
        var request = new CreateVentaRequest
        {
            FechaVenta = fechaVenta,
            Observacion = observacion,
            Detalles = escenario.Lotes
                .Select(lote => new CreateVentaDetalleRequest
                {
                    LoteCafeId = lote.LoteCafeId,
                    PresentacionCafeId = escenario.PresentacionCafeId,
                    TipoCafeId = escenario.TipoCafeId,
                    PrecioVentaId = escenario.PrecioVentaId,
                    CantidadPaquetes = 1,
                })
                .ToList(),
        };

        return await service.CreateVentaAsync(
            request,
            usuarioId: null,
            CancellationToken.None);
    }

    private static async Task AssertVentaNoPersistidaAsync(
        ProyectoCafeApiFactory factory,
        string observacion)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        Assert.False(
            await db.Ventas.AsNoTracking().AnyAsync(x => x.Observacion == observacion));
    }

    private static string ResultMessage<T>(OperationResult<T> result) =>
        string.Join("; ", result.Errors.SelectMany(x => x.Value));

    private sealed record Escenario(
        IReadOnlyList<LoteEscenario> Lotes,
        int PrecioVentaId,
        int PresentacionCafeId,
        int TipoCafeId,
        string Suffix);

    private sealed record LoteEscenario(int LoteCafeId, DateOnly FechaProduccion);
}
