using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Application.Services;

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
}
