using System.Diagnostics.CodeAnalysis;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Dashboard;
using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Services;

public sealed record DashboardPeriodo(
    string Codigo,
    DateOnly Desde,
    DateOnly Hasta,
    DateOnly ComparativoDesde,
    DateOnly ComparativoHasta);

/// <summary>
/// Resuelve los códigos de período del Dashboard. Las fechas se calculan siempre
/// en el servidor y con <see cref="TimeProvider"/> para que las pruebas sean
/// deterministas.
/// </summary>
public static class DashboardPeriodos
{
    public const string Predeterminado = "30d";

    public static bool TryResolver(
        string? codigo,
        DateOnly hoy,
        [NotNullWhen(true)] out DashboardPeriodo? periodo)
    {
        var normalizado = string.IsNullOrWhiteSpace(codigo)
            ? Predeterminado
            : codigo.Trim().ToLowerInvariant();

        DateOnly desde;
        switch (normalizado)
        {
            case "7d":
                desde = hoy.AddDays(-6);
                break;
            case "30d":
                desde = hoy.AddDays(-29);
                break;
            case "90d":
                desde = hoy.AddDays(-89);
                break;
            case "mes":
                desde = new DateOnly(hoy.Year, hoy.Month, 1);
                break;
            default:
                periodo = null;
                return false;
        }

        var dias = hoy.DayNumber - desde.DayNumber + 1;
        var comparativoHasta = desde.AddDays(-1);
        var comparativoDesde = comparativoHasta.AddDays(-(dias - 1));

        periodo = new DashboardPeriodo(
            normalizado,
            desde,
            hoy,
            comparativoDesde,
            comparativoHasta);

        return true;
    }
}

public sealed class DashboardService(
    IDashboardRepository repository,
    TimeProvider timeProvider)
{
    private const int TopLimit = 5;
    private const int RecentLimit = 8;

    private readonly IDashboardRepository _repository = repository;
    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<OperationResult<VentasDashboardDto>> GetVentasAsync(
        string? periodo,
        CancellationToken ct)
    {
        var hoy = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);

        if (!DashboardPeriodos.TryResolver(periodo, hoy, out var rango))
        {
            return OperationResult<VentasDashboardDto>.Validation(new Dictionary<string, string[]>
            {
                ["periodo"] = ["El período debe ser uno de: 7d, 30d, 90d o mes."],
            });
        }

        var data = await _repository.GetVentasAsync(
            new DashboardVentasQuery(
                rango.Desde,
                rango.Hasta,
                rango.ComparativoDesde,
                rango.ComparativoHasta,
                hoy),
            ct);

        var montoVendido = Round2(data.MontoVendido);
        var montoAnterior = Round2(data.MontoAnterior);
        var cantidadVentas = data.CantidadVentas;
        var cantidadAnterior = data.CantidadVentasAnterior;
        var ticketActual = cantidadVentas > 0
            ? data.MontoVendido / cantidadVentas
            : 0m;
        var ticketAnterior = cantidadAnterior > 0
            ? data.MontoAnterior / cantidadAnterior
            : 0m;

        var cobradoAcumulado = Round2(data.CobradoAcumuladoPeriodo);

        var dto = new VentasDashboardDto
        {
            Periodo = new DashboardPeriodoDto
            {
                Codigo = rango.Codigo,
                Desde = rango.Desde,
                Hasta = rango.Hasta,
                ComparativoDesde = rango.ComparativoDesde,
                ComparativoHasta = rango.ComparativoHasta,
            },
            MontoVendido = new MetricaComparadaDto
            {
                Actual = montoVendido,
                Anterior = montoAnterior,
                VariacionPorcentaje = CalcularVariacion(data.MontoVendido, data.MontoAnterior),
            },
            CantidadVentas = new MetricaComparadaDto
            {
                Actual = cantidadVentas,
                Anterior = cantidadAnterior,
                VariacionPorcentaje = CalcularVariacion(cantidadVentas, cantidadAnterior),
            },
            TicketPromedio = new MetricaComparadaDto
            {
                Actual = Round2(ticketActual),
                Anterior = Round2(ticketAnterior),
                VariacionPorcentaje = CalcularVariacion(ticketActual, ticketAnterior),
            },
            CobrosPeriodo = Round2(data.CobrosPeriodo),
            CobradoAcumuladoPeriodo = cobradoAcumulado,
            PorcentajeCobradoPeriodo = data.MontoVendido > 0m
                ? Round2(cobradoAcumulado / data.MontoVendido * 100m)
                : 0m,
            Cartera = new CarteraDashboardDto
            {
                Monto = Round2(data.CarteraMonto),
                VentasConSaldo = data.CarteraVentasConSaldo,
                MontoMayor30Dias = Round2(data.CarteraMayor30Monto),
                VentasMayor30Dias = data.CarteraMayor30Ventas,
            },
            VentasPorEstadoPago = data.VentasPorEstadoPago
                .OrderBy(row => row.Estado)
                .Select(row => new VentaEstadoPagoDashboardDto
                {
                    Estado = row.Estado,
                    Cantidad = row.Cantidad,
                    Monto = Round2(row.Monto),
                })
                .ToList(),
            Entregas = new EntregasDashboardDto
            {
                Abiertas = data.EntregasAbiertas,
                PorEstado = data.EntregasPorEstado
                    .OrderBy(row => row.Estado)
                    .Select(row => new EntregaEstadoDashboardDto
                    {
                        Estado = row.Estado,
                        Cantidad = row.Cantidad,
                    })
                    .ToList(),
            },
            TopClientes = data.TopClientes
                .Take(TopLimit)
                .Select(row => new TopClienteDashboardDto
                {
                    ClienteId = row.ClienteId,
                    Nombre = row.Nombre,
                    Ventas = row.Ventas,
                    Total = Round2(row.Total),
                })
                .ToList(),
            TopProductos = data.TopProductos
                .Take(TopLimit)
                .Select(row => new TopProductoDashboardDto
                {
                    Presentacion = row.Presentacion,
                    TipoCafe = row.TipoCafe,
                    Paquetes = row.Paquetes,
                    Total = Round2(row.Total),
                })
                .ToList(),
            VentasRecientes = data.VentasRecientes
                .Take(RecentLimit)
                .Select(row => new VentaRecienteDashboardDto
                {
                    VentaId = row.VentaId,
                    Numero = row.NumeroVenta,
                    Fecha = row.FechaVenta,
                    Cliente = row.Cliente,
                    Total = Round2(row.Total),
                    EstadoPago = ResolverEstadoPago(row.MontoPagado, row.Total),
                    EstadoEntrega = row.EstadoEntrega,
                })
                .ToList(),
            ClientesConVentas = data.ClientesConVentas,
        };

        var seriePorFecha = data.Serie
            .GroupBy(row => DateOnly.FromDateTime(row.Fecha))
            .ToDictionary(
                group => group.Key,
                group => new
                {
                    Monto = group.Sum(row => row.Monto),
                    Cantidad = group.Sum(row => row.Cantidad),
                });

        for (var fecha = rango.Desde; fecha <= rango.Hasta; fecha = fecha.AddDays(1))
        {
            seriePorFecha.TryGetValue(fecha, out var fila);
            dto.Serie.Add(new SerieVentasDashboardDto
            {
                Fecha = fecha,
                Monto = Round2(fila?.Monto ?? 0m),
                Cantidad = fila?.Cantidad ?? 0,
            });
        }

        return OperationResult<VentasDashboardDto>.Success(dto);
    }

    private static decimal? CalcularVariacion(decimal actual, decimal anterior)
    {
        if (anterior <= 0m)
        {
            return null;
        }

        return Round2((actual - anterior) / anterior * 100m);
    }

    private static EstadoPagoVenta ResolverEstadoPago(decimal montoPagado, decimal total) =>
        montoPagado <= 0m
            ? EstadoPagoVenta.PendientePago
            : montoPagado >= total
                ? EstadoPagoVenta.Pagada
                : EstadoPagoVenta.AbonoParcial;

    private static decimal Round2(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
