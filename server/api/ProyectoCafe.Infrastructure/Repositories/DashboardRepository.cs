using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class DashboardRepository(ProyectoCafeDbContext db) : IDashboardRepository
{
    private const int TopLimit = 5;
    private const int RecentLimit = 8;

    public async Task<DashboardVentasData> GetVentasAsync(
        DashboardVentasQuery query,
        CancellationToken ct)
    {
        var desde = query.Desde.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var hastaExclusivo = query.Hasta.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var comparativoDesde = query.ComparativoDesde.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var comparativoHastaExclusivo = query.ComparativoHasta
            .AddDays(1)
            .ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var hoyExclusivo = query.Hoy.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var corteMayor30 = query.Hoy.AddDays(-30).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var ventasRegistradas = db.Set<Venta>()
            .AsNoTracking()
            .Where(venta => venta.Estado == EstadoVenta.Registrada);

        var ventasPeriodo = ventasRegistradas
            .Where(venta => venta.FechaVenta >= desde && venta.FechaVenta < hastaExclusivo);

        // Facturado y cantidad de ventas del período actual y del comparativo.
        var montoVendido = await ventasPeriodo
            .SumAsync(venta => (decimal?)venta.Total, ct) ?? 0m;
        var cantidadVentas = await ventasPeriodo.CountAsync(ct);

        var montoAnterior = await ventasRegistradas
            .Where(venta =>
                venta.FechaVenta >= comparativoDesde &&
                venta.FechaVenta < comparativoHastaExclusivo)
            .SumAsync(venta => (decimal?)venta.Total, ct) ?? 0m;
        var cantidadVentasAnterior = await ventasRegistradas
            .Where(venta =>
                venta.FechaVenta >= comparativoDesde &&
                venta.FechaVenta < comparativoHastaExclusivo)
            .CountAsync(ct);

        // Cobros de caja: pagos con FechaPago dentro del período, sin importar
        // la fecha de la venta. Se excluyen pagos de ventas no registradas.
        var cobrosPeriodo = await db.Set<PagoVenta>()
            .AsNoTracking()
            .Where(pago =>
                pago.FechaPago >= desde &&
                pago.FechaPago < hastaExclusivo &&
                pago.Venta != null &&
                pago.Venta.Estado == EstadoVenta.Registrada)
            .SumAsync(pago => (decimal?)pago.Monto, ct) ?? 0m;

        // Avance de cobro: pagos (hasta hoy) de las ventas del período.
        var cobradoAcumuladoPeriodo = await db.Set<PagoVenta>()
            .AsNoTracking()
            .Where(pago =>
                pago.FechaPago < hoyExclusivo &&
                pago.Venta != null &&
                pago.Venta.Estado == EstadoVenta.Registrada &&
                pago.Venta.FechaVenta >= desde &&
                pago.Venta.FechaVenta < hastaExclusivo)
            .SumAsync(pago => (decimal?)pago.Monto, ct) ?? 0m;

        // Cartera: foto actual del saldo de ventas registradas con saldo > 0.
        var cartera = ventasRegistradas
            .Select(venta => new
            {
                venta.Total,
                venta.FechaVenta,
                Pagado = venta.Pagos.Sum(pago => (decimal?)pago.Monto) ?? 0m,
            })
            .Where(venta => venta.Total > venta.Pagado);

        var carteraMonto = await cartera
            .SumAsync(venta => (decimal?)(venta.Total - venta.Pagado), ct) ?? 0m;
        var carteraVentasConSaldo = await cartera.CountAsync(ct);

        var carteraMayor30 = cartera.Where(venta => venta.FechaVenta < corteMayor30);
        var carteraMayor30Monto = await carteraMayor30
            .SumAsync(venta => (decimal?)(venta.Total - venta.Pagado), ct) ?? 0m;
        var carteraMayor30Ventas = await carteraMayor30.CountAsync(ct);

        // Estado de pago calculado con la suma de pagos por venta.
        var estadosPago = await ventasPeriodo
            .Select(venta => new
            {
                venta.Total,
                Pagado = venta.Pagos.Sum(pago => (decimal?)pago.Monto) ?? 0m,
            })
            .Select(venta => new
            {
                Estado = venta.Pagado <= 0m
                    ? EstadoPagoVenta.PendientePago
                    : venta.Pagado >= venta.Total
                        ? EstadoPagoVenta.Pagada
                        : EstadoPagoVenta.AbonoParcial,
                venta.Total,
            })
            .GroupBy(venta => venta.Estado)
            .Select(group => new
            {
                Estado = group.Key,
                Cantidad = group.Count(),
                Monto = group.Sum(venta => venta.Total),
            })
            .ToListAsync(ct);

        var ventasPorEstadoPago = estadosPago
            .Select(row => new DashboardEstadoPagoRow(row.Estado, row.Cantidad, row.Monto))
            .ToArray();

        var entregasPorEstado = await ventasPeriodo
            .GroupBy(venta => venta.EstadoEntrega)
            .Select(group => new
            {
                Estado = group.Key,
                Cantidad = group.Count(),
            })
            .ToListAsync(ct);

        var entregas = entregasPorEstado
            .Select(row => new DashboardEstadoEntregaRow(row.Estado, row.Cantidad))
            .ToArray();

        var entregasAbiertas = await ventasPeriodo
            .CountAsync(venta => venta.EstadoEntrega != EstadoEntregaVenta.Entregada, ct);

        // Serie diaria agregada en SQL; el servicio rellena los días sin datos.
        var serie = await ventasPeriodo
            .GroupBy(venta => venta.FechaVenta.Date)
            .Select(group => new
            {
                Fecha = group.Key,
                Monto = group.Sum(venta => venta.Total),
                Cantidad = group.Count(),
            })
            .ToListAsync(ct);

        var serieRows = serie
            .Select(row => new DashboardSerieRow(row.Fecha, row.Monto, row.Cantidad))
            .ToArray();

        var topClientes = await ventasPeriodo
            .GroupBy(venta => new
            {
                venta.ClienteId,
                Nombre = venta.Cliente != null ? venta.Cliente.Nombre : "Sin cliente",
            })
            .Select(group => new
            {
                group.Key.ClienteId,
                group.Key.Nombre,
                Ventas = group.Count(),
                Total = group.Sum(venta => venta.Total),
            })
            .OrderByDescending(row => row.Total)
            .ThenBy(row => row.Nombre)
            .ThenBy(row => row.ClienteId)
            .Take(TopLimit)
            .ToListAsync(ct);

        var topClienteRows = topClientes
            .Select(row => new DashboardTopClienteRow(
                row.ClienteId,
                row.Nombre,
                row.Ventas,
                row.Total))
            .ToArray();

        var topProductos = await db.Set<VentaDetalle>()
            .AsNoTracking()
            .Where(detalle =>
                detalle.Venta != null &&
                detalle.Venta.Estado == EstadoVenta.Registrada &&
                detalle.Venta.FechaVenta >= desde &&
                detalle.Venta.FechaVenta < hastaExclusivo &&
                detalle.PresentacionCafe != null &&
                detalle.TipoCafe != null)
            .GroupBy(detalle => new
            {
                Presentacion = detalle.PresentacionCafe!.Nombre,
                TipoCafe = detalle.TipoCafe!.Nombre,
            })
            .Select(group => new
            {
                group.Key.Presentacion,
                group.Key.TipoCafe,
                Paquetes = group.Sum(detalle => detalle.CantidadPaquetes),
                Total = group.Sum(detalle => detalle.Subtotal),
            })
            .OrderByDescending(row => row.Total)
            .ThenBy(row => row.Presentacion)
            .ThenBy(row => row.TipoCafe)
            .Take(TopLimit)
            .ToListAsync(ct);

        var topProductoRows = topProductos
            .Select(row => new DashboardTopProductoRow(
                row.Presentacion,
                row.TipoCafe,
                row.Paquetes,
                row.Total))
            .ToArray();

        var ventasRecientes = await ventasPeriodo
            .OrderByDescending(venta => venta.FechaVenta)
            .ThenByDescending(venta => venta.VentaId)
            .Take(RecentLimit)
            .Select(venta => new
            {
                venta.VentaId,
                venta.NumeroVenta,
                venta.FechaVenta,
                Cliente = venta.Cliente != null ? venta.Cliente.Nombre : "Sin cliente",
                venta.Total,
                MontoPagado = venta.Pagos.Sum(pago => (decimal?)pago.Monto) ?? 0m,
                venta.EstadoEntrega,
            })
            .ToListAsync(ct);

        var ventaRecienteRows = ventasRecientes
            .Select(row => new DashboardVentaRecienteRow(
                row.VentaId,
                row.NumeroVenta,
                row.FechaVenta,
                row.Cliente,
                row.Total,
                row.MontoPagado,
                row.EstadoEntrega))
            .ToArray();

        var clientesConVentas = await ventasPeriodo
            .Where(venta => venta.ClienteId != null)
            .Select(venta => venta.ClienteId)
            .Distinct()
            .CountAsync(ct);

        return new DashboardVentasData
        {
            MontoVendido = montoVendido,
            CantidadVentas = cantidadVentas,
            MontoAnterior = montoAnterior,
            CantidadVentasAnterior = cantidadVentasAnterior,
            CobrosPeriodo = cobrosPeriodo,
            CobradoAcumuladoPeriodo = cobradoAcumuladoPeriodo,
            CarteraMonto = carteraMonto,
            CarteraVentasConSaldo = carteraVentasConSaldo,
            CarteraMayor30Monto = carteraMayor30Monto,
            CarteraMayor30Ventas = carteraMayor30Ventas,
            VentasPorEstadoPago = ventasPorEstadoPago,
            EntregasAbiertas = entregasAbiertas,
            EntregasPorEstado = entregas,
            Serie = serieRows,
            TopClientes = topClienteRows,
            TopProductos = topProductoRows,
            VentasRecientes = ventaRecienteRows,
            ClientesConVentas = clientesConVentas,
        };
    }
}
