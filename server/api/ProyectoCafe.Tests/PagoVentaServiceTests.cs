using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Tests;

public sealed class PagoVentaServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 20, 15, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = new(2026, 12, 20);

    [Fact]
    public void ValidarPago_FechaPagoNula_RechazaConErrorDeValidacion()
    {
        var result = PagoVentaService.ValidarPago(
            new CreatePagoVentaRequest
            {
                Monto = 10000m,
                FechaPago = null,
                MetodoPago = "Efectivo",
            },
            Today);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.True(result.Errors.ContainsKey(nameof(CreatePagoVentaRequest.FechaPago)));
    }

    [Fact]
    public void ValidarPago_FechaPagoPorDefecto_RechazaConErrorDeValidacion()
    {
        var result = PagoVentaService.ValidarPago(
            new CreatePagoVentaRequest
            {
                Monto = 10000m,
                FechaPago = default,
                MetodoPago = "Efectivo",
            },
            Today);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.True(result.Errors.ContainsKey(nameof(CreatePagoVentaRequest.FechaPago)));
    }

    [Fact]
    public void ValidarPago_FechaPagoPasada_EsValida()
    {
        var fechaPago = Today.AddDays(-2);
        var result = PagoVentaService.ValidarPago(
            new CreatePagoVentaRequest
            {
                Monto = 10000m,
                FechaPago = fechaPago.ToDateOnly(),
                MetodoPago = "Efectivo",
                Referencia = "  Caja 1  ",
            },
            Today);

        Assert.True(result.IsSuccess);
        Assert.Equal(fechaPago, result.Value!.FechaPago);
        Assert.Equal("Caja 1", result.Value.Referencia);
    }

    [Fact]
    public void ValidarPago_FechaPagoFutura_RechazaConErrorDeValidacion()
    {
        var result = PagoVentaService.ValidarPago(
            new CreatePagoVentaRequest
            {
                Monto = 10000m,
                FechaPago = Today.AddDays(1).ToDateOnly(),
                MetodoPago = "Efectivo",
            },
            Today);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.True(result.Errors.ContainsKey(nameof(CreatePagoVentaRequest.FechaPago)));
    }

    [Fact]
    public void Venta_TotalCero_EstadoPagoEsPagadaYSaldoCero()
    {
        var venta = new ProyectoCafe.Domain.Entities.Venta
        {
            Total = 0m,
        };

        Assert.Equal(ProyectoCafe.Domain.Entities.EstadoPagoVenta.Pagada, venta.EstadoPago);
        Assert.Equal(0m, venta.SaldoPendiente);
        Assert.Equal(0m, venta.MontoPagado);
    }

    [Fact]
    public void Venta_TotalPositivo_ConservaSemanticaDeEstadoPago()
    {
        var venta = new ProyectoCafe.Domain.Entities.Venta
        {
            Total = 10000m,
        };

        Assert.Equal(ProyectoCafe.Domain.Entities.EstadoPagoVenta.PendientePago, venta.EstadoPago);

        venta.Pagos.Add(new ProyectoCafe.Domain.Entities.PagoVenta { Monto = 4000m, MetodoPago = "Efectivo" });
        Assert.Equal(ProyectoCafe.Domain.Entities.EstadoPagoVenta.AbonoParcial, venta.EstadoPago);

        venta.Pagos.Add(new ProyectoCafe.Domain.Entities.PagoVenta { Monto = 6000m, MetodoPago = "Efectivo" });
        Assert.Equal(ProyectoCafe.Domain.Entities.EstadoPagoVenta.Pagada, venta.EstadoPago);
    }

    [Fact]
    public void Venta_MontoPagado_ExcluyePagosAnulados()
    {
        var venta = new Venta
        {
            Total = 10000m,
        };
        venta.Pagos.Add(new PagoVenta { Monto = 4000m, MetodoPago = "Efectivo" });
        venta.Pagos.Add(new PagoVenta
        {
            Monto = 6000m,
            MetodoPago = "Efectivo",
            AnuladoEn = Now,
        });

        Assert.Equal(4000m, venta.MontoPagado);
        Assert.Equal(6000m, venta.SaldoPendiente);
        Assert.Equal(EstadoPagoVenta.AbonoParcial, venta.EstadoPago);

        venta.Pagos.Add(new PagoVenta
        {
            Monto = 1000m,
            MetodoPago = "Efectivo",
            AnuladoEn = Now,
        });

        Assert.Equal(4000m, venta.MontoPagado);
        Assert.Equal(EstadoPagoVenta.AbonoParcial, venta.EstadoPago);
    }

    [Fact]
    public async Task AnularPago_Concurrencia_DevuelveConflict()
    {
        var venta = new Venta
        {
            VentaId = 1,
            Total = 10000m,
            Estado = EstadoVenta.Registrada,
            Pagos =
            [
                new PagoVenta
                {
                    PagoVentaId = 7,
                    VentaId = 1,
                    Monto = 10000m,
                    MetodoPago = "Efectivo",
                },
            ],
        };
        var service = new PagoVentaService(
            new StubVentaRepository(venta),
            new StubPagoVentaRepository(),
            new ThrowingUnitOfWork(),
            new FixedTimeProvider(new DateTimeOffset(Now)));

        var result = await service.AnularPagoAsync(
            1,
            7,
            "Motivo válido",
            usuarioId: 5,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Conflict, result.Status);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class StubPagoVentaRepository : IPagoVentaRepository
    {
        public Task AddAsync(PagoVenta pago, CancellationToken ct) => Task.CompletedTask;

        public Task<IReadOnlyList<PagoVenta>> ListByVentaAsync(int ventaId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<PagoVenta>>([]);
    }

    private sealed class StubVentaRepository(Venta venta) : IVentaRepository
    {
        public Task<IReadOnlyList<Venta>> ListAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Venta>>([venta]);

        public Task<IReadOnlyList<Venta>> ListFilteredAsync(VentaFiltro filtro, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Venta>>([venta]);

        public Task<VentaListadoResultado> ListarVentasAsync(
            VentaFiltro filtro,
            int pagina,
            int tamanoPagina,
            CancellationToken ct) =>
            Task.FromResult(new VentaListadoResultado
            {
                Items = [],
                Total = 0,
                Resumen = new VentaListadoResumenDto
                {
                    Productos = 0,
                    Total = 0m,
                    Pagado = 0m,
                    Saldo = 0m,
                },
            });

        public Task<VentaResumenClientesResultado> ListarVentasResumenClientesAsync(
            VentaFiltro filtro,
            int pagina,
            int tamanoPagina,
            VentaResumenClientesOrden orden,
            bool descendente,
            CancellationToken ct) =>
            Task.FromResult(new VentaResumenClientesResultado
            {
                Items = [],
                TotalGrupos = 0,
                TotalVentas = 0,
                TotalVentasRegistradas = 0,
                TotalVentasNoComputables = 0,
                Resumen = new VentaListadoResumenDto
                {
                    Productos = 0,
                    Total = 0m,
                    Pagado = 0m,
                    Saldo = 0m,
                },
            });

        public Task<Venta?> FindAsync(int ventaId, CancellationToken ct) =>
            Task.FromResult<Venta?>(venta);

        public Task<Venta?> FindWithPagosAsync(int ventaId, CancellationToken ct) =>
            Task.FromResult<Venta?>(venta);

        public Task<int> GetNextNumeroAsync(CancellationToken ct) => Task.FromResult(1);

        public Task AddAsync(Venta item, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class ThrowingUnitOfWork : IUnitOfWork
    {
        public Task SaveChangesAsync(CancellationToken ct) =>
            throw new ConcurrencyConflictException("Conflicto simulado.");

        public Task<TResult> ExecuteInTransactionAsync<TResult>(
            Func<CancellationToken, Task<TResult>> operation,
            CancellationToken ct) =>
            operation(ct);
    }
}
