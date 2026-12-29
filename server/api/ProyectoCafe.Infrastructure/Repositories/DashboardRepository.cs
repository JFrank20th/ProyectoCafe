using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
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
        var desde = InicioDia(query.Desde);
        var hastaExclusivo = FinExclusivo(query.Hasta);
        var comparativoDesde = InicioDia(query.ComparativoDesde);
        var comparativoHastaExclusivo = FinExclusivo(query.ComparativoHasta);
        var corteMayor30 = InicioDia(query.Hoy.AddDays(-30));

        var ventasRegistradas = db.Set<Venta>()
            .AsNoTracking()
            .Where(venta => venta.Estado == EstadoVenta.Registrada);

        var ventasPeriodo = ventasRegistradas
            .Where(venta => venta.FechaVenta >= desde && venta.FechaVenta < hastaExclusivo);

        // Facturado y cantidad de ventas del período actual y del comparativo.
        var montoVendido = await ventasPeriodo
            .SumAsync(venta => (decimal?)venta.Total, ct) ?? 0m;
        var cantidadVentas = await ventasPeriodo.CountAsync(ct);
        var cantidadVentasConTotal = await ventasPeriodo
            .CountAsync(venta => venta.Total > 0m, ct);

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
        var cantidadVentasConTotalAnterior = await ventasRegistradas
            .Where(venta =>
                venta.FechaVenta >= comparativoDesde &&
                venta.FechaVenta < comparativoHastaExclusivo &&
                venta.Total > 0m)
            .CountAsync(ct);

        var obsequiosPeriodo = db.Set<VentaDetalle>()
            .AsNoTracking()
            .Where(detalle =>
                detalle.EsObsequio &&
                detalle.Venta != null &&
                detalle.Venta.Estado == EstadoVenta.Registrada &&
                detalle.Venta.FechaVenta >= desde &&
                detalle.Venta.FechaVenta < hastaExclusivo);
        var unidadesObsequiadas = await obsequiosPeriodo
            .SumAsync(detalle => (int?)detalle.CantidadPaquetes, ct) ?? 0;
        var valorListaObsequiado = await obsequiosPeriodo
            .SumAsync(
                detalle => (decimal?)(detalle.CantidadPaquetes *
                    (detalle.PrecioReferenciaUnitario ?? 0m)),
                ct) ?? 0m;

        // Cobros de caja: pagos con FechaPago dentro del período, sin importar
        // la fecha de la venta. Se excluyen pagos de ventas no registradas.
        var cobrosPeriodo = await db.Set<PagoVenta>()
            .AsNoTracking()
            .Where(pago =>
                pago.AnuladoEn == null &&
                pago.FechaPago >= query.Desde &&
                pago.FechaPago <= query.Hasta &&
                pago.Venta != null &&
                pago.Venta.Estado == EstadoVenta.Registrada)
            .SumAsync(pago => (decimal?)pago.Monto, ct) ?? 0m;

        // Avance de cobro: pagos (hasta hoy) de las ventas del período.
        var cobradoAcumuladoPeriodo = await db.Set<PagoVenta>()
            .AsNoTracking()
            .Where(pago =>
                pago.AnuladoEn == null &&
                pago.FechaPago <= query.Hoy &&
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
                Pagado = venta.Pagos.Where(pago => pago.AnuladoEn == null).Sum(pago => (decimal?)pago.Monto) ?? 0m,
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
                Pagado = venta.Pagos.Where(pago => pago.AnuladoEn == null).Sum(pago => (decimal?)pago.Monto) ?? 0m,
            })
            .Select(venta => new
            {
                Estado = venta.Total == 0m
                    ? EstadoPagoVenta.Pagada
                    : venta.Pagado <= 0m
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

        // Serie diaria agrupada por día calendario de negocio (America/Bogota);
        // el servicio rellena los días sin datos.
        var ventasSerie = await ventasPeriodo
            .Select(venta => new { venta.FechaVenta, venta.Total })
            .ToListAsync(ct);
        var serieRows = ventasSerie
            .GroupBy(venta => BusinessTime.ToBusinessDate(venta.FechaVenta))
            .Select(group => new DashboardSerieRow(
                group.Key,
                group.Sum(venta => venta.Total),
                group.Count()))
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
                Paquetes = group.Sum(detalle =>
                    detalle.EsObsequio ? 0 : detalle.CantidadPaquetes),
                Total = group.Sum(detalle => detalle.Subtotal - detalle.DescuentoMonto),
                UnidadesObsequiadas = group.Sum(detalle =>
                    detalle.EsObsequio ? detalle.CantidadPaquetes : 0),
                ValorListaObsequiado = group.Sum(detalle =>
                    detalle.EsObsequio
                        ? detalle.CantidadPaquetes * (detalle.PrecioReferenciaUnitario ?? 0m)
                        : 0m),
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
                row.Total,
                row.UnidadesObsequiadas,
                row.ValorListaObsequiado))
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
                MontoPagado = venta.Pagos.Where(pago => pago.AnuladoEn == null).Sum(pago => (decimal?)pago.Monto) ?? 0m,
                venta.EstadoEntrega,
                ContieneObsequios = venta.Detalles.Any(detalle => detalle.EsObsequio),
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
                row.EstadoEntrega,
                row.ContieneObsequios))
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
            CantidadVentasConTotal = cantidadVentasConTotal,
            MontoAnterior = montoAnterior,
            CantidadVentasAnterior = cantidadVentasAnterior,
            CantidadVentasConTotalAnterior = cantidadVentasConTotalAnterior,
            UnidadesObsequiadas = unidadesObsequiadas,
            ValorListaObsequiado = valorListaObsequiado,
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

    public async Task<DashboardComprasData> GetComprasAsync(
        DashboardComprasQuery query,
        CancellationToken ct)
    {
        var desde = InicioDia(query.Desde);
        var hastaExclusivo = FinExclusivo(query.Hasta);

        // Las compras son un hecho inmutable: ambos estados cuentan.
        var compras = db.Set<CompraCafe>().AsNoTracking();
        var comprasPeriodo = compras
            .Where(compra => compra.FechaCompra >= query.Desde && compra.FechaCompra <= query.Hasta);
        var comprasComparativo = compras
            .Where(compra =>
                compra.FechaCompra >= query.ComparativoDesde &&
                compra.FechaCompra <= query.ComparativoHasta);

        var totalComprado = await comprasPeriodo
            .SumAsync(compra => (decimal?)compra.TotalPagar, ct) ?? 0m;
        var cantidadCompras = await comprasPeriodo.CountAsync(ct);
        var kgComprados = await comprasPeriodo
            .SumAsync(compra => (decimal?)compra.PesoInicialKg, ct) ?? 0m;

        var totalCompradoAnterior = await comprasComparativo
            .SumAsync(compra => (decimal?)compra.TotalPagar, ct) ?? 0m;
        var cantidadComprasAnterior = await comprasComparativo.CountAsync(ct);
        var kgCompradosAnterior = await comprasComparativo
            .SumAsync(compra => (decimal?)compra.PesoInicialKg, ct) ?? 0m;

        var comprasPorTipo = await comprasPeriodo
            .GroupBy(compra => compra.TipoCompraNombreAplicado)
            .Select(group => new
            {
                Tipo = group.Key,
                Compras = group.Count(),
                Kg = group.Sum(compra => compra.PesoInicialKg),
                Total = group.Sum(compra => compra.TotalPagar),
            })
            .OrderByDescending(row => row.Total)
            .ThenBy(row => row.Tipo)
            .ToListAsync(ct);

        var compraTipoRows = comprasPorTipo
            .Select(row => new DashboardCompraTipoRow(
                row.Tipo,
                row.Compras,
                row.Kg,
                row.Total))
            .ToArray();

        var topCaficultores = await comprasPeriodo
            .GroupBy(compra => new
            {
                compra.CaficultorId,
                Nombre = compra.CaficultorNombreAplicado,
            })
            .Select(group => new
            {
                group.Key.CaficultorId,
                group.Key.Nombre,
                Compras = group.Count(),
                Kg = group.Sum(compra => compra.PesoInicialKg),
                Total = group.Sum(compra => compra.TotalPagar),
            })
            .OrderByDescending(row => row.Total)
            .ThenBy(row => row.Nombre)
            .ThenBy(row => row.CaficultorId)
            .Take(TopLimit)
            .ToListAsync(ct);

        var topCaficultorRows = topCaficultores
            .Select(row => new DashboardTopCaficultorRow(
                row.CaficultorId,
                row.Nombre,
                row.Compras,
                row.Kg,
                row.Total))
            .ToArray();

        // El secado pendiente se mide con la marca Completo del registro único:
        // una compra que requiere secado sigue pendiente hasta completarlo y sus
        // kg pendientes son PesoInicialKg - PesoFinalKg.
        var requierenSecado = compras.Where(compra => compra.RequiereSecadoAplicado);
        var secadoPendiente = requierenSecado.Where(compra =>
            !compra.Secados.Any(secado => secado.Completo));

        var secadoPendientes = await secadoPendiente.CountAsync(ct);
        var secadoKgPendientes = await secadoPendiente
            .SumAsync(
                compra => (decimal?)(compra.PesoInicialKg -
                    (compra.Secados.Sum(secado => (decimal?)secado.PesoFinalKg) ?? 0m)),
                ct) ?? 0m;
        var secadoCompletadas = await requierenSecado
            .CountAsync(
                compra => compra.Secados.Any(secado => secado.Completo),
                ct);

        var secadoItems = await secadoPendiente
            .OrderBy(compra => compra.FechaCompra)
            .ThenBy(compra => compra.NumeroCompra)
            .Take(TopLimit)
            .Select(compra => new
            {
                CompraId = compra.CompraCafeId,
                Numero = compra.NumeroCompra,
                Fecha = compra.FechaCompra,
                Caficultor = compra.CaficultorNombreAplicado,
                Kg = compra.PesoInicialKg -
                    (compra.Secados.Sum(secado => (decimal?)secado.PesoFinalKg) ?? 0m),
                RequiereSecado = compra.RequiereSecadoAplicado,
                TieneSecado = compra.Secados.Any(),
                SecadoCompleto = compra.Secados.Any(secado => secado.Completo),
                PesoDisponibleKg = compra.Inventario != null
                    ? compra.Inventario.PesoDisponibleKg
                    : 0m,
                PesoConsumidoKg = compra.Inventario != null
                    ? compra.Inventario.PesoConsumidoKg
                    : 0m,
            })
            .ToListAsync(ct);

        var secadoItemRows = secadoItems
            .Select(row => new DashboardSecadoItemRow(
                row.CompraId,
                row.Numero,
                row.Fecha,
                row.Caficultor,
                row.Kg,
                InventarioCompraCafeReglas.CalcularEstado(
                    row.RequiereSecado,
                    row.TieneSecado,
                    row.SecadoCompleto,
                    row.PesoDisponibleKg,
                    row.PesoConsumidoKg)))
            .ToArray();

        // Inventario de materia prima: el saldo actual vive en el registro 1:1
        // por compra; los consumos y secados del período se leen del ledger.
        var kgMateriaPrimaDisponible = await db.Set<InventarioCompraCafe>()
            .AsNoTracking()
            .SumAsync(inventario => (decimal?)inventario.PesoDisponibleKg, ct) ?? 0m;

        var movimientosMateriaPrima = db.Set<MovimientoInventarioCompraCafe>()
            .AsNoTracking()
            .Where(movimiento =>
                movimiento.FechaMovimiento >= desde &&
                movimiento.FechaMovimiento < hastaExclusivo);

        var consumoLotePeriodo = await movimientosMateriaPrima
            .Where(movimiento =>
                movimiento.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote &&
                movimiento.ConsumoVigente)
            .SumAsync(movimiento => (decimal?)movimiento.PesoKg, ct) ?? 0m;

        var reversaConsumoPeriodo = await movimientosMateriaPrima
            .Where(movimiento =>
                movimiento.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ReversaConsumo)
            .SumAsync(movimiento => (decimal?)movimiento.PesoKg, ct) ?? 0m;

        var kgMateriaPrimaConsumidaPeriodo = consumoLotePeriodo - reversaConsumoPeriodo;

        var kgSecadosPeriodo = await movimientosMateriaPrima
            .Where(movimiento =>
                movimiento.TipoMovimiento == TipoMovimientoInventarioCompraCafe.EntradaSecado)
            .SumAsync(movimiento => (decimal?)movimiento.PesoKg, ct) ?? 0m;

        // Kilogramos recibidos por tipo de proceso: se parte del catálogo vigente
        // y se completa con los nombres históricos congelados en las compras del
        // período para no perder tipos inactivos o renombrados.
        var procesosCatalogo = await db.Set<TipoCompraCafe>()
            .AsNoTracking()
            .Where(tipo => tipo.Estado != EstadoCatalogoCafe.Eliminado)
            .Select(tipo => tipo.Nombre)
            .ToListAsync(ct);

        var kgRecibidosProcesoRaw = await comprasPeriodo
            .GroupBy(compra => compra.TipoCompraNombreAplicado)
            .Select(group => new
            {
                Proceso = group.Key,
                Kg = group.Sum(compra => compra.PesoInicialKg),
            })
            .ToListAsync(ct);

        var kgPorProceso = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        var nombresProceso = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var nombre in procesosCatalogo)
        {
            var limpio = nombre.Trim();
            if (limpio.Length == 0 || nombresProceso.ContainsKey(limpio))
            {
                continue;
            }

            nombresProceso[limpio] = limpio;
            kgPorProceso[limpio] = 0m;
        }

        foreach (var row in kgRecibidosProcesoRaw)
        {
            var limpio = row.Proceso.Trim();
            if (limpio.Length == 0)
            {
                limpio = "Sin tipo";
            }

            nombresProceso.TryAdd(limpio, limpio);
            kgPorProceso[limpio] = kgPorProceso.TryGetValue(limpio, out var acumulado)
                ? acumulado + row.Kg
                : row.Kg;
        }

        var kgRecibidosPorProcesoRows = nombresProceso.Values
            .OrderBy(nombre => nombre, StringComparer.OrdinalIgnoreCase)
            .Select(nombre => new DashboardProcesoKgRow(nombre, kgPorProceso[nombre]))
            .ToArray();

        // Secos recibidos: compras del período que no requieren secado. Un
        // proceso seco nunca tiene registro de secado, así que no se solapa con
        // los secados completos.
        var kgSecosRecibidos = await comprasPeriodo
            .Where(compra => !compra.RequiereSecadoAplicado)
            .SumAsync(compra => (decimal?)compra.PesoInicialKg, ct) ?? 0m;

        // Secados completos: se suman los kg finales de la fila única de secado
        // marcada como completa, filtrada por la fecha de compra del período.
        // No se une con movimientos para evitar duplicar cantidades.
        var kgSecadosCompletos = await db.Set<SecadoCompraCafe>()
            .AsNoTracking()
            .Where(secado =>
                secado.Completo &&
                secado.CompraCafe != null &&
                secado.CompraCafe.RequiereSecadoAplicado &&
                secado.CompraCafe.FechaCompra >= query.Desde &&
                secado.CompraCafe.FechaCompra <= query.Hasta)
            .SumAsync(secado => (decimal?)secado.PesoFinalKg, ct) ?? 0m;

        var serie = await comprasPeriodo
            .GroupBy(compra => compra.FechaCompra)
            .Select(group => new
            {
                Fecha = group.Key,
                Total = group.Sum(compra => compra.TotalPagar),
                Kg = group.Sum(compra => compra.PesoInicialKg),
                Compras = group.Count(),
            })
            .ToListAsync(ct);

        var serieRows = serie
            .Select(row => new DashboardSerieComprasRow(
                row.Fecha,
                row.Total,
                row.Kg,
                row.Compras))
            .ToArray();

        var comprasRecientes = await comprasPeriodo
            .OrderByDescending(compra => compra.FechaCompra)
            .ThenByDescending(compra => compra.NumeroCompra)
            .Take(TopLimit)
            .Select(compra => new
            {
                CompraId = compra.CompraCafeId,
                Numero = compra.NumeroCompra,
                Fecha = compra.FechaCompra,
                Caficultor = compra.CaficultorNombreAplicado,
                Kg = compra.PesoInicialKg,
                Total = compra.TotalPagar,
                RequiereSecado = compra.RequiereSecadoAplicado,
                TieneSecado = compra.Secados.Any(),
                SecadoCompleto = compra.Secados.Any(secado => secado.Completo),
                PesoDisponibleKg = compra.Inventario != null
                    ? compra.Inventario.PesoDisponibleKg
                    : 0m,
                PesoConsumidoKg = compra.Inventario != null
                    ? compra.Inventario.PesoConsumidoKg
                    : 0m,
            })
            .ToListAsync(ct);

        var compraRecienteRows = comprasRecientes
            .Select(row => new DashboardCompraRecienteRow(
                row.CompraId,
                row.Numero,
                row.Fecha,
                row.Caficultor,
                row.Kg,
                row.Total,
                InventarioCompraCafeReglas.CalcularEstado(
                    row.RequiereSecado,
                    row.TieneSecado,
                    row.SecadoCompleto,
                    row.PesoDisponibleKg,
                    row.PesoConsumidoKg)))
            .ToArray();

        var caficultoresConCompras = await comprasPeriodo
            .Select(compra => compra.CaficultorId)
            .Distinct()
            .CountAsync(ct);

        return new DashboardComprasData
        {
            TotalComprado = totalComprado,
            CantidadCompras = cantidadCompras,
            KgComprados = kgComprados,
            TotalCompradoAnterior = totalCompradoAnterior,
            CantidadComprasAnterior = cantidadComprasAnterior,
            KgCompradosAnterior = kgCompradosAnterior,
            ComprasPorTipo = compraTipoRows,
            TopCaficultores = topCaficultorRows,
            SecadoPendientes = secadoPendientes,
            SecadoKgPendientes = secadoKgPendientes,
            SecadoCompletadas = secadoCompletadas,
            ComprasPendientesSecado = secadoPendientes,
            KgPendientesSecado = secadoKgPendientes,
            KgMateriaPrimaDisponible = kgMateriaPrimaDisponible,
            KgMateriaPrimaConsumidaPeriodo = kgMateriaPrimaConsumidaPeriodo,
            KgSecadosPeriodo = kgSecadosPeriodo,
            KgRecibidosPorProceso = kgRecibidosPorProcesoRows,
            KgSecosRecibidos = kgSecosRecibidos,
            KgSecadosCompletos = kgSecadosCompletos,
            SecadoItems = secadoItemRows,
            Serie = serieRows,
            ComprasRecientes = compraRecienteRows,
            CaficultoresConComprasPeriodo = caficultoresConCompras,
        };
    }

    public async Task<DashboardInventarioData> GetInventarioAsync(
        DashboardInventarioQuery query,
        CancellationToken ct)
    {
        var existencias = db.Set<LoteCafeExistencia>()
            .AsNoTracking()
            .Where(existencia =>
                existencia.LoteCafe != null &&
                existencia.LoteCafe.Estado != EstadoLoteCafe.Eliminado);

        var totalPaquetes = await existencias
            .SumAsync(existencia => (int?)existencia.CantidadPaquetes, ct) ?? 0;
        var totalPesoNetoKg = await existencias
            .SumAsync(
                existencia => (decimal?)((decimal)existencia.CantidadPaquetes *
                    existencia.PesoUnitarioGramos / 1000m),
                ct) ?? 0m;

        var porPresentacion = await existencias
            .GroupBy(existencia => existencia.PresentacionCafe!.Nombre)
            .Select(group => new
            {
                Presentacion = group.Key,
                Paquetes = group.Sum(existencia => existencia.CantidadPaquetes),
                Kg = group.Sum(existencia =>
                    (decimal)existencia.CantidadPaquetes *
                    existencia.PesoUnitarioGramos / 1000m),
            })
            .OrderByDescending(row => row.Kg)
            .ThenBy(row => row.Presentacion)
            .ToListAsync(ct);

        var porTipoCafe = await existencias
            .GroupBy(existencia => existencia.TipoCafe!.Nombre)
            .Select(group => new
            {
                TipoCafe = group.Key,
                Paquetes = group.Sum(existencia => existencia.CantidadPaquetes),
                Kg = group.Sum(existencia =>
                    (decimal)existencia.CantidadPaquetes *
                    existencia.PesoUnitarioGramos / 1000m),
            })
            .OrderByDescending(row => row.Kg)
            .ThenBy(row => row.TipoCafe)
            .ToListAsync(ct);

        var lotes = await db.Set<LoteCafeTerminado>()
            .AsNoTracking()
            .Where(lote => lote.Estado != EstadoLoteCafe.Eliminado)
            .Select(lote => new DashboardLoteStockRow
            {
                LoteId = lote.LoteCafeId,
                Codigo = lote.CodigoLote,
                FechaProduccion = lote.FechaProduccion,
                FechaVencimiento = lote.FechaVencimiento,
                Estado = lote.Estado,
                Paquetes = lote.Existencias.Sum(
                    existencia => (int?)existencia.CantidadPaquetes) ?? 0,
                Kg = lote.Existencias.Sum(
                    existencia => (decimal?)((decimal)existencia.CantidadPaquetes *
                        existencia.PesoUnitarioGramos / 1000m)) ?? 0m,
            })
            .ToListAsync(ct);

        return new DashboardInventarioData
        {
            TotalPaquetes = totalPaquetes,
            TotalPesoNetoKg = totalPesoNetoKg,
            Lotes = lotes,
            ExistenciasPorPresentacion = porPresentacion
                .Select(row => new DashboardExistenciaPresentacionRow(
                    row.Presentacion,
                    row.Paquetes,
                    row.Kg))
                .ToArray(),
            ExistenciasPorTipoCafe = porTipoCafe
                .Select(row => new DashboardExistenciaTipoCafeRow(
                    row.TipoCafe,
                    row.Paquetes,
                    row.Kg))
                .ToArray(),
        };
    }

    public async Task<DashboardMovimientosData> GetMovimientosAsync(
        DashboardMovimientosQuery query,
        CancellationToken ct)
    {
        var desde = InicioDia(query.Desde);
        var hastaExclusivo = FinExclusivo(query.Hasta);

        var movimientos = db.Set<MovimientoLoteCafe>()
            .AsNoTracking()
            .Where(movimiento =>
                movimiento.FechaMovimiento >= desde &&
                movimiento.FechaMovimiento < hastaExclusivo);

        var porTipo = await movimientos
            .GroupBy(movimiento => movimiento.TipoMovimiento)
            .Select(group => new
            {
                Tipo = group.Key,
                Cantidad = group.Count(),
                Kg = group.Sum(movimiento => movimiento.PesoNetoKg),
            })
            .OrderBy(row => row.Tipo)
            .ToListAsync(ct);

        var tipoRows = porTipo
            .Select(row => new DashboardMovimientoTipoRow(
                row.Tipo,
                row.Cantidad,
                row.Kg))
            .ToArray();

        var recientes = await movimientos
            .OrderByDescending(movimiento => movimiento.FechaMovimiento)
            .ThenByDescending(movimiento => movimiento.MovimientoLoteCafeId)
            .Take(RecentLimit)
            .Select(movimiento => new
            {
                Fecha = movimiento.FechaMovimiento,
                Lote = movimiento.LoteCafeExistencia!.LoteCafe!.CodigoLote,
                Presentacion = movimiento.LoteCafeExistencia!.PresentacionCafe!.Nombre,
                TipoCafe = movimiento.LoteCafeExistencia!.TipoCafe!.Nombre,
                movimiento.TipoMovimiento,
                Paquetes = movimiento.CantidadPaquetes,
                Kg = movimiento.PesoNetoKg,
                movimiento.Referencia,
            })
            .ToListAsync(ct);

        var recienteRows = recientes
            .Select(row => new DashboardMovimientoRecienteRow(
                row.Fecha,
                row.Lote,
                row.Presentacion,
                row.TipoCafe,
                row.TipoMovimiento,
                row.Paquetes,
                row.Kg,
                row.Referencia))
            .ToArray();

        return new DashboardMovimientosData
        {
            MovimientosPorTipo = tipoRows,
            MovimientosRecientes = recienteRows,
        };
    }

    public async Task<DashboardClientesData> GetClientesAsync(
        DashboardClientesQuery query,
        CancellationToken ct)
    {
        var desde = InicioDia(query.Desde);
        var hastaExclusivo = FinExclusivo(query.Hasta);

        var activos = await db.Set<Cliente>()
            .AsNoTracking()
            .CountAsync(cliente => cliente.Estado == EstadoCatalogoCafe.Activo, ct);

        var nuevos = await db.Set<Cliente>()
            .AsNoTracking()
            .CountAsync(
                cliente => cliente.CreadoEn >= desde && cliente.CreadoEn < hastaExclusivo,
                ct);

        return new DashboardClientesData
        {
            Activos = activos,
            NuevosPeriodo = nuevos,
        };
    }

    private static DateTime InicioDia(DateOnly fecha) =>
        BusinessTime.ToUtcStartOfBusinessDay(fecha);

    private static DateTime FinExclusivo(DateOnly fecha) =>
        BusinessTime.ToUtcEndOfBusinessDayExclusive(fecha);
}
