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
        if (!TryResolverPeriodo(periodo, out var hoy, out var rango))
        {
            return OperationResult<VentasDashboardDto>.Validation(PeriodoInvalido());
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

    public async Task<OperationResult<ComprasDashboardDto>> GetComprasAsync(
        string? periodo,
        CancellationToken ct)
    {
        if (!TryResolverPeriodo(periodo, out _, out var rango))
        {
            return OperationResult<ComprasDashboardDto>.Validation(PeriodoInvalido());
        }

        var data = await _repository.GetComprasAsync(
            new DashboardComprasQuery(
                rango.Desde,
                rango.Hasta,
                rango.ComparativoDesde,
                rango.ComparativoHasta),
            ct);

        var dto = new ComprasDashboardDto
        {
            Periodo = MapPeriodo(rango),
            TotalComprado = new MetricaComparadaDto
            {
                Actual = Round2(data.TotalComprado),
                Anterior = Round2(data.TotalCompradoAnterior),
                VariacionPorcentaje = CalcularVariacion(
                    data.TotalComprado,
                    data.TotalCompradoAnterior),
            },
            CantidadCompras = new MetricaComparadaDto
            {
                Actual = data.CantidadCompras,
                Anterior = data.CantidadComprasAnterior,
                VariacionPorcentaje = CalcularVariacion(
                    data.CantidadCompras,
                    data.CantidadComprasAnterior),
            },
            KgComprados = new MetricaComparadaDto
            {
                Actual = Round3(data.KgComprados),
                Anterior = Round3(data.KgCompradosAnterior),
                VariacionPorcentaje = CalcularVariacion(
                    data.KgComprados,
                    data.KgCompradosAnterior),
            },
            PrecioPromedioKg = data.KgComprados > 0m
                ? Round2(data.TotalComprado / data.KgComprados)
                : 0m,
            KgMateriaPrimaDisponible = Round3(data.KgMateriaPrimaDisponible),
            KgMateriaPrimaConsumidaPeriodo = Round3(data.KgMateriaPrimaConsumidaPeriodo),
            ComprasPendientesSecado = data.ComprasPendientesSecado,
            KgPendientesSecado = Round3(data.KgPendientesSecado),
            KgSecadosPeriodo = Round3(data.KgSecadosPeriodo),
            ComprasPorTipo = data.ComprasPorTipo
                .Select(row => new CompraTipoDashboardDto
                {
                    Tipo = row.Tipo,
                    Compras = row.Compras,
                    Kg = Round3(row.Kg),
                    Total = Round2(row.Total),
                })
                .ToList(),
            TopCaficultores = data.TopCaficultores
                .Take(TopLimit)
                .Select(row => new TopCaficultorDashboardDto
                {
                    CaficultorId = row.CaficultorId,
                    Nombre = row.Nombre,
                    Compras = row.Compras,
                    Kg = Round3(row.Kg),
                    Total = Round2(row.Total),
                })
                .ToList(),
            CaficultoresConComprasPeriodo = data.CaficultoresConComprasPeriodo,
        };

        var secadoTotal = data.SecadoCompletadas + data.SecadoPendientes;
        dto.Secado = new SecadoDashboardDto
        {
            Pendientes = data.SecadoPendientes,
            KgPendientes = Round3(data.SecadoKgPendientes),
            Completadas = data.SecadoCompletadas,
            PorcentajeCompletado = secadoTotal > 0
                ? Round2((decimal)data.SecadoCompletadas / secadoTotal * 100m)
                : 0m,
            Items = data.SecadoItems
                .Take(TopLimit)
                .Select(row => new SecadoCompraDashboardDto
                {
                    CompraId = row.CompraId,
                    Numero = row.Numero,
                    Fecha = row.Fecha,
                    Caficultor = row.Caficultor,
                    Kg = Round3(row.Kg),
                    Estado = row.Estado,
                })
                .ToList(),
        };

        dto.ComprasRecientes = data.ComprasRecientes
            .Take(TopLimit)
            .Select(row => new CompraRecienteDashboardDto
            {
                CompraId = row.CompraId,
                Numero = row.Numero,
                Fecha = row.Fecha,
                Caficultor = row.Caficultor,
                Kg = Round3(row.Kg),
                Total = Round2(row.Total),
                Estado = row.Estado,
            })
            .ToList();

        var seriePorFecha = data.Serie
            .GroupBy(row => DateOnly.FromDateTime(row.Fecha))
            .ToDictionary(
                group => group.Key,
                group => new
                {
                    Total = group.Sum(row => row.Total),
                    Kg = group.Sum(row => row.Kg),
                    Compras = group.Sum(row => row.Compras),
                });

        for (var fecha = rango.Desde; fecha <= rango.Hasta; fecha = fecha.AddDays(1))
        {
            seriePorFecha.TryGetValue(fecha, out var fila);
            dto.Serie.Add(new SerieComprasDashboardDto
            {
                Fecha = fecha,
                Total = Round2(fila?.Total ?? 0m),
                Kg = Round3(fila?.Kg ?? 0m),
                Compras = fila?.Compras ?? 0,
            });
        }

        return OperationResult<ComprasDashboardDto>.Success(dto);
    }

    public async Task<OperationResult<InventarioDashboardDto>> GetInventarioAsync(
        string? periodo,
        CancellationToken ct)
    {
        if (!TryResolverPeriodo(periodo, out var hoy, out var rango))
        {
            return OperationResult<InventarioDashboardDto>.Validation(PeriodoInvalido());
        }

        var data = await _repository.GetInventarioAsync(
            new DashboardInventarioQuery(rango.Desde, rango.Hasta, hoy),
            ct);

        var limitePorVencer = hoy.AddDays(30);
        var lotes = data.Lotes;

        var dto = new InventarioDashboardDto
        {
            Periodo = MapPeriodo(rango),
            TotalPaquetes = data.TotalPaquetes,
            TotalPesoNetoKg = Round3(data.TotalPesoNetoKg),
            LotesActivos = lotes.Count(lote => lote.Estado == EstadoLoteCafe.Activo),
            LotesAgotados = lotes.Count(lote => lote.Estado == EstadoLoteCafe.Agotado),
            LotesBloqueados = lotes.Count(lote => lote.Estado == EstadoLoteCafe.Bloqueado),
            LotesBloqueadosConStock = lotes.Count(
                lote => lote.Estado == EstadoLoteCafe.Bloqueado && lote.Paquetes > 0),
            ExistenciasPorPresentacion = data.ExistenciasPorPresentacion
                .Select(row => new ExistenciaPresentacionDashboardDto
                {
                    Presentacion = row.Presentacion,
                    Paquetes = row.Paquetes,
                    Kg = Round3(row.Kg),
                })
                .ToList(),
            ExistenciasPorTipoCafe = data.ExistenciasPorTipoCafe
                .Select(row => new ExistenciaTipoCafeDashboardDto
                {
                    TipoCafe = row.TipoCafe,
                    Paquetes = row.Paquetes,
                    Kg = Round3(row.Kg),
                })
                .ToList(),
        };

        dto.LotesVencidos = lotes
            .Where(lote =>
                lote.FechaVencimiento.HasValue &&
                DateOnly.FromDateTime(lote.FechaVencimiento.Value) < hoy &&
                lote.Paquetes > 0)
            .OrderBy(lote => lote.FechaVencimiento)
            .ThenBy(lote => lote.Codigo)
            .Select(lote => MapLoteVencimiento(lote, hoy))
            .ToList();

        dto.LotesPorVencer = lotes
            .Where(lote =>
                lote.FechaVencimiento.HasValue &&
                DateOnly.FromDateTime(lote.FechaVencimiento.Value) >= hoy &&
                DateOnly.FromDateTime(lote.FechaVencimiento.Value) <= limitePorVencer &&
                lote.Paquetes > 0)
            .OrderBy(lote => lote.FechaVencimiento)
            .ThenBy(lote => lote.Codigo)
            .Select(lote => MapLoteVencimiento(lote, hoy))
            .ToList();

        dto.LotesProducidosPeriodo = lotes.Count(lote =>
        {
            var fechaProduccion = DateOnly.FromDateTime(lote.FechaProduccion);
            return fechaProduccion >= rango.Desde && fechaProduccion <= rango.Hasta;
        });

        var producidosPorFecha = lotes
            .Select(lote => DateOnly.FromDateTime(lote.FechaProduccion))
            .Where(fecha => fecha >= rango.Desde && fecha <= rango.Hasta)
            .GroupBy(fecha => fecha)
            .ToDictionary(group => group.Key, group => group.Count());

        for (var fecha = rango.Desde; fecha <= rango.Hasta; fecha = fecha.AddDays(1))
        {
            producidosPorFecha.TryGetValue(fecha, out var cantidad);
            dto.SerieLotesProducidos.Add(new SerieLotesProducidosDashboardDto
            {
                Fecha = fecha,
                Lotes = cantidad,
            });
        }

        dto.LotesRecientes = lotes
            .OrderByDescending(lote => lote.FechaProduccion)
            .ThenByDescending(lote => lote.LoteId)
            .Take(TopLimit)
            .Select(lote => new LoteRecienteDashboardDto
            {
                LoteId = lote.LoteId,
                Codigo = lote.Codigo,
                FechaProduccion = lote.FechaProduccion,
                FechaVencimiento = lote.FechaVencimiento,
                Estado = lote.Estado,
                Paquetes = lote.Paquetes,
                Kg = Round3(lote.Kg),
            })
            .ToList();

        return OperationResult<InventarioDashboardDto>.Success(dto);
    }

    public async Task<OperationResult<MovimientosDashboardDto>> GetMovimientosAsync(
        string? periodo,
        CancellationToken ct)
    {
        if (!TryResolverPeriodo(periodo, out _, out var rango))
        {
            return OperationResult<MovimientosDashboardDto>.Validation(PeriodoInvalido());
        }

        var data = await _repository.GetMovimientosAsync(
            new DashboardMovimientosQuery(rango.Desde, rango.Hasta),
            ct);

        var dto = new MovimientosDashboardDto
        {
            Periodo = MapPeriodo(rango),
            IngresosKg = KgPorTipo(data.MovimientosPorTipo, TipoMovimientoLoteCafe.Ingreso),
            SalidasKg = KgPorTipo(data.MovimientosPorTipo, TipoMovimientoLoteCafe.Salida),
            AjustesPositivosKg = KgPorTipo(
                data.MovimientosPorTipo,
                TipoMovimientoLoteCafe.AjustePositivo),
            AjustesNegativosKg = KgPorTipo(
                data.MovimientosPorTipo,
                TipoMovimientoLoteCafe.AjusteNegativo),
            MovimientosPorTipo = data.MovimientosPorTipo
                .OrderBy(row => row.Tipo)
                .Select(row => new MovimientoTipoDashboardDto
                {
                    Tipo = row.Tipo,
                    Cantidad = row.Cantidad,
                    Kg = Round3(Math.Abs(row.Kg)),
                })
                .ToList(),
            MovimientosRecientes = data.MovimientosRecientes
                .Take(RecentLimit)
                .Select(row => new MovimientoRecienteDashboardDto
                {
                    Fecha = row.Fecha,
                    Lote = row.Lote,
                    Presentacion = row.Presentacion,
                    TipoCafe = row.TipoCafe,
                    TipoMovimiento = row.TipoMovimiento,
                    Paquetes = row.Paquetes,
                    Kg = Round3(Math.Abs(row.Kg)),
                    Referencia = row.Referencia,
                })
                .ToList(),
        };

        return OperationResult<MovimientosDashboardDto>.Success(dto);
    }

    public async Task<OperationResult<ClientesDashboardDto>> GetClientesAsync(
        string? periodo,
        CancellationToken ct)
    {
        if (!TryResolverPeriodo(periodo, out _, out var rango))
        {
            return OperationResult<ClientesDashboardDto>.Validation(PeriodoInvalido());
        }

        var data = await _repository.GetClientesAsync(
            new DashboardClientesQuery(rango.Desde, rango.Hasta),
            ct);

        return OperationResult<ClientesDashboardDto>.Success(new ClientesDashboardDto
        {
            Periodo = MapPeriodo(rango),
            Activos = data.Activos,
            NuevosPeriodo = data.NuevosPeriodo,
        });
    }

    private static decimal KgPorTipo(
        IReadOnlyList<DashboardMovimientoTipoRow> rows,
        TipoMovimientoLoteCafe tipo) =>
        Round3(Math.Abs(rows.Where(row => row.Tipo == tipo).Sum(row => row.Kg)));

    private static LoteVencimientoDashboardDto MapLoteVencimiento(
        DashboardLoteStockRow row,
        DateOnly hoy) =>
        new()
        {
            LoteId = row.LoteId,
            Codigo = row.Codigo,
            FechaProduccion = row.FechaProduccion,
            FechaVencimiento = row.FechaVencimiento!.Value,
            Dias = DateOnly.FromDateTime(row.FechaVencimiento.Value).DayNumber - hoy.DayNumber,
            Paquetes = row.Paquetes,
            Kg = Round3(row.Kg),
            Estado = row.Estado,
        };

    private bool TryResolverPeriodo(
        string? periodo,
        out DateOnly hoy,
        [NotNullWhen(true)] out DashboardPeriodo? rango)
    {
        hoy = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        return DashboardPeriodos.TryResolver(periodo, hoy, out rango);
    }

    private static Dictionary<string, string[]> PeriodoInvalido() => new()
    {
        ["periodo"] = ["El período debe ser uno de: 7d, 30d, 90d o mes."],
    };

    private static DashboardPeriodoDto MapPeriodo(DashboardPeriodo rango) => new()
    {
        Codigo = rango.Codigo,
        Desde = rango.Desde,
        Hasta = rango.Hasta,
        ComparativoDesde = rango.ComparativoDesde,
        ComparativoHasta = rango.ComparativoHasta,
    };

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

    private static decimal Round3(decimal value) =>
        Math.Round(value, 3, MidpointRounding.AwayFromZero);
}
