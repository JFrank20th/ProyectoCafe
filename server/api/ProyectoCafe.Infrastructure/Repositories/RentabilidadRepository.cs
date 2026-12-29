using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

/// <summary>
/// Consultas de rentabilidad. Todas las sumas y agrupaciones se proyectan en
/// SQL; la capa de aplicación solo recibe filas agregadas y nunca carga el
/// ledger completo para sumarlo en memoria.
/// </summary>
public sealed class RentabilidadRepository(ProyectoCafeDbContext db) : IRentabilidadRepository
{
    private readonly ProyectoCafeDbContext _db = db;

    public async Task<IReadOnlyList<ParticipacionVentaRentabilidadRow>>
        ListParticipacionesVentaAsync(
            RentabilidadFiltro filtro,
            CancellationToken ct)
    {
        var totalesVenta = _db.VentaDetalles
            .AsNoTracking()
            .GroupBy(d => d.VentaId)
            .Select(g => new
            {
                VentaId = g.Key,
                Costo = g.Sum(d => d.CostoProduccionTotalAplicado ?? 0m),
            });

        var query =
            from d in _db.VentaDetalles.AsNoTracking()
            join v in _db.Ventas.AsNoTracking() on d.VentaId equals v.VentaId
            join l in _db.LotesCafeTerminado.AsNoTracking()
                on d.LoteCafeId equals (int?)l.LoteCafeId
            join t in totalesVenta on v.VentaId equals t.VentaId
            where d.LoteCafeId != null &&
                  v.Estado == EstadoVenta.Registrada &&
                  l.Estado != EstadoLoteCafe.Eliminado &&
                  l.FechaProduccion >= filtro.FechaInicioCosteo
            select new
            {
                d.VentaId,
                v.NumeroVenta,
                v.FechaVenta,
                LoteCafeId = d.LoteCafeId!.Value,
                l.CodigoLote,
                l.FechaProduccion,
                d.Subtotal,
                d.DescuentoMonto,
                Costo = d.CostoProduccionTotalAplicado ?? 0m,
                d.CantidadPaquetes,
                d.EsObsequio,
                d.PrecioReferenciaUnitario,
                VentaTotal = v.Total,
                CostoVentaTotal = t.Costo,
                ComisionMonto = v.ComisionVenta == null ||
                                v.ComisionVenta!.EstadoComision == EstadoComision.Anulada
                    ? (decimal?)null
                    : v.ComisionVenta!.Monto,
                ComisionModalidad = v.ComisionVenta == null
                    ? (ModalidadComision?)null
                    : v.ComisionVenta!.ModalidadAplicada,
                ComisionEstado = v.ComisionVenta == null
                    ? (EstadoComision?)null
                    : v.ComisionVenta!.EstadoComision,
            };

        if (filtro.Desde.HasValue)
        {
            var desde = BusinessTime.ToUtcStartOfBusinessDay(filtro.Desde.Value);
            query = query.Where(x => x.FechaVenta >= desde);
        }

        if (filtro.Hasta.HasValue)
        {
            var limite = BusinessTime.ToUtcEndOfBusinessDayExclusive(filtro.Hasta.Value);
            query = query.Where(x => x.FechaVenta < limite);
        }

        if (filtro.LoteCafeIds is { Count: > 0 } loteIds)
        {
            query = query.Where(x => loteIds.Contains(x.LoteCafeId));
        }

        var rows = await query
            .GroupBy(x => new
            {
                x.VentaId,
                x.NumeroVenta,
                x.FechaVenta,
                x.LoteCafeId,
                x.CodigoLote,
                x.FechaProduccion,
                x.VentaTotal,
                x.CostoVentaTotal,
                x.ComisionMonto,
                x.ComisionModalidad,
                x.ComisionEstado,
            })
            .Select(g => new ParticipacionVentaRentabilidadRow
            {
                VentaId = g.Key.VentaId,
                NumeroVenta = g.Key.NumeroVenta,
                FechaVenta = g.Key.FechaVenta,
                LoteCafeId = g.Key.LoteCafeId,
                CodigoLote = g.Key.CodigoLote,
                FechaProduccion = g.Key.FechaProduccion,
                SubtotalLote = g.Sum(x => x.Subtotal - x.DescuentoMonto),
                CostoLote = g.Sum(x => x.Costo),
                UnidadesLote = g.Sum(x =>
                    x.EsObsequio ? 0 : x.CantidadPaquetes),
                UnidadesObsequiadas = g.Sum(x =>
                    x.EsObsequio ? x.CantidadPaquetes : 0),
                ValorListaObsequiado = g.Sum(x =>
                    x.EsObsequio
                        ? x.CantidadPaquetes * (x.PrecioReferenciaUnitario ?? 0m)
                        : 0m),
                VentaTotal = g.Key.VentaTotal,
                CostoVentaTotal = g.Key.CostoVentaTotal,
                ComisionMonto = g.Key.ComisionMonto,
                ComisionModalidad = g.Key.ComisionModalidad,
                ComisionEstado = g.Key.ComisionEstado,
            })
            .OrderBy(x => x.FechaVenta)
            .ThenBy(x => x.VentaId)
            .ToListAsync(ct);

        var ajustes = await ListAjustesRentabilidadAsync(
            loteCafeId: null,
            filtro.LoteCafeIds,
            filtro.Desde,
            filtro.Hasta,
            filtro.FechaInicioCosteo,
            ct);
        var ajustesPorVentaLote = ajustes
            .GroupBy(a => (a.VentaId, a.LoteCafeId))
            .ToDictionary(g => g.Key, g => g.Sum(a => a.Monto));
        var ajustesPorVenta = ajustes
            .GroupBy(a => a.VentaId)
            .ToDictionary(g => g.Key, g => g.Sum(a => a.Monto));

        foreach (var row in rows)
        {
            row.CostoLote = CosteoReglas.RedondearMoneda(
                row.CostoLote +
                ajustesPorVentaLote.GetValueOrDefault((row.VentaId, row.LoteCafeId)));
            row.CostoVentaTotal = CosteoReglas.RedondearMoneda(
                row.CostoVentaTotal + ajustesPorVenta.GetValueOrDefault(row.VentaId));
        }

        return rows;
    }

    public async Task<IReadOnlyList<ParticipacionPresentacionRentabilidadRow>>
        ListParticipacionesPresentacionAsync(
            RentabilidadFiltro filtro,
            CancellationToken ct)
    {
        var totalesVenta = _db.VentaDetalles
            .AsNoTracking()
            .GroupBy(d => d.VentaId)
            .Select(g => new
            {
                VentaId = g.Key,
                Costo = g.Sum(d => d.CostoProduccionTotalAplicado ?? 0m),
            });

        var query =
            from d in _db.VentaDetalles.AsNoTracking()
            join v in _db.Ventas.AsNoTracking() on d.VentaId equals v.VentaId
            join l in _db.LotesCafeTerminado.AsNoTracking()
                on d.LoteCafeId equals (int?)l.LoteCafeId
            join p in _db.PresentacionesCafe.AsNoTracking()
                on d.PresentacionCafeId equals p.PresentacionCafeId
            join tc in _db.TiposCafe.AsNoTracking() on d.TipoCafeId equals tc.TipoCafeId
            join t in totalesVenta on v.VentaId equals t.VentaId
            where d.LoteCafeId != null &&
                  v.Estado == EstadoVenta.Registrada &&
                  l.Estado != EstadoLoteCafe.Eliminado &&
                  l.FechaProduccion >= filtro.FechaInicioCosteo
            select new
            {
                d.VentaId,
                v.FechaVenta,
                LoteCafeId = d.LoteCafeId!.Value,
                d.PresentacionCafeId,
                p.Codigo,
                p.Nombre,
                d.TipoCafeId,
                TipoCafeCodigo = tc.Codigo,
                TipoCafeNombre = tc.Nombre,
                d.Subtotal,
                d.DescuentoMonto,
                Costo = d.CostoProduccionTotalAplicado ?? 0m,
                d.CantidadPaquetes,
                d.EsObsequio,
                d.PrecioReferenciaUnitario,
                LineaConCosto = d.CostoProduccionTotalAplicado != null ||
                    d.AjustesCosto.Any(),
                VentaTotal = v.Total,
                CostoVentaTotal = t.Costo,
                ComisionMonto = v.ComisionVenta == null ||
                                v.ComisionVenta!.EstadoComision == EstadoComision.Anulada
                    ? (decimal?)null
                    : v.ComisionVenta!.Monto,
                ComisionModalidad = v.ComisionVenta == null
                    ? (ModalidadComision?)null
                    : v.ComisionVenta!.ModalidadAplicada,
                ComisionEstado = v.ComisionVenta == null
                    ? (EstadoComision?)null
                    : v.ComisionVenta!.EstadoComision,
            };

        if (filtro.Desde.HasValue)
        {
            var desde = BusinessTime.ToUtcStartOfBusinessDay(filtro.Desde.Value);
            query = query.Where(x => x.FechaVenta >= desde);
        }

        if (filtro.Hasta.HasValue)
        {
            var limite = BusinessTime.ToUtcEndOfBusinessDayExclusive(filtro.Hasta.Value);
            query = query.Where(x => x.FechaVenta < limite);
        }

        if (filtro.LoteCafeIds is { Count: > 0 } loteIds)
        {
            query = query.Where(x => loteIds.Contains(x.LoteCafeId));
        }

        var rows = await query
            .GroupBy(x => new
            {
                x.VentaId,
                x.FechaVenta,
                x.LoteCafeId,
                x.PresentacionCafeId,
                x.Codigo,
                x.Nombre,
                x.TipoCafeId,
                x.TipoCafeCodigo,
                x.TipoCafeNombre,
                x.VentaTotal,
                x.CostoVentaTotal,
                x.ComisionMonto,
                x.ComisionModalidad,
                x.ComisionEstado,
            })
            .Select(g => new ParticipacionPresentacionRentabilidadRow
            {
                VentaId = g.Key.VentaId,
                FechaVenta = g.Key.FechaVenta,
                LoteCafeId = g.Key.LoteCafeId,
                PresentacionCafeId = g.Key.PresentacionCafeId,
                PresentacionCodigo = g.Key.Codigo,
                PresentacionNombre = g.Key.Nombre,
                TipoCafeId = g.Key.TipoCafeId,
                TipoCafeCodigo = g.Key.TipoCafeCodigo,
                TipoCafeNombre = g.Key.TipoCafeNombre,
                Subtotal = g.Sum(x => x.Subtotal - x.DescuentoMonto),
                Costo = g.Sum(x => x.Costo),
                Unidades = g.Sum(x =>
                    x.EsObsequio ? 0 : x.CantidadPaquetes),
                UnidadesObsequiadas = g.Sum(x =>
                    x.EsObsequio ? x.CantidadPaquetes : 0),
                ValorListaObsequiado = g.Sum(x =>
                    x.EsObsequio
                        ? x.CantidadPaquetes * (x.PrecioReferenciaUnitario ?? 0m)
                        : 0m),
                Lineas = g.Count(),
                LineasConCosto = g.Count(x => x.LineaConCosto),
                VentaTotal = g.Key.VentaTotal,
                CostoVentaTotal = g.Key.CostoVentaTotal,
                ComisionMonto = g.Key.ComisionMonto,
                ComisionModalidad = g.Key.ComisionModalidad,
                ComisionEstado = g.Key.ComisionEstado,
            })
            .OrderBy(x => x.FechaVenta)
            .ThenBy(x => x.VentaId)
            .ToListAsync(ct);

        var ajustes = await ListAjustesRentabilidadAsync(
            loteCafeId: null,
            filtro.LoteCafeIds,
            filtro.Desde,
            filtro.Hasta,
            filtro.FechaInicioCosteo,
            ct);
        var ajustesPorSku = ajustes
            .GroupBy(a => (a.VentaId, a.LoteCafeId, a.PresentacionCafeId, a.TipoCafeId))
            .ToDictionary(g => g.Key, g => g.Sum(a => a.Monto));
        var ajustesPorVenta = ajustes
            .GroupBy(a => a.VentaId)
            .ToDictionary(g => g.Key, g => g.Sum(a => a.Monto));

        foreach (var row in rows)
        {
            row.Costo = CosteoReglas.RedondearMoneda(
                row.Costo +
                ajustesPorSku.GetValueOrDefault((
                    row.VentaId,
                    row.LoteCafeId,
                    row.PresentacionCafeId,
                    row.TipoCafeId)));
            row.CostoVentaTotal = CosteoReglas.RedondearMoneda(
                row.CostoVentaTotal + ajustesPorVenta.GetValueOrDefault(row.VentaId));
        }

        return rows;
    }

    public async Task<IReadOnlyList<VentaLineaRentabilidadRow>> ListVentasLineasAsync(
        int loteCafeId,
        DateOnly? desde,
        DateOnly? hasta,
        CancellationToken ct)
    {
        var totalesVenta = _db.VentaDetalles
            .AsNoTracking()
            .GroupBy(d => d.VentaId)
            .Select(g => new
            {
                VentaId = g.Key,
                Costo = g.Sum(d => d.CostoProduccionTotalAplicado ?? 0m),
            });

        var query =
            from d in _db.VentaDetalles.AsNoTracking()
            join v in _db.Ventas.AsNoTracking() on d.VentaId equals v.VentaId
            join p in _db.PresentacionesCafe.AsNoTracking()
                on d.PresentacionCafeId equals p.PresentacionCafeId
            join tc in _db.TiposCafe.AsNoTracking() on d.TipoCafeId equals tc.TipoCafeId
            join t in totalesVenta on v.VentaId equals t.VentaId
            join cl in _db.Clientes.AsNoTracking() on v.ClienteId equals (int?)cl.ClienteId
                into clientes
            from cl in clientes.DefaultIfEmpty()
            where d.LoteCafeId == loteCafeId &&
                  v.Estado == EstadoVenta.Registrada
            select new
            {
                d.VentaId,
                v.NumeroVenta,
                v.FechaVenta,
                ClienteNombre = cl == null ? null : cl.Nombre,
                d.VentaDetalleId,
                d.PresentacionCafeId,
                p.Codigo,
                p.Nombre,
                d.TipoCafeId,
                TipoCafeCodigo = tc.Codigo,
                TipoCafeNombre = tc.Nombre,
                d.CantidadPaquetes,
                d.PrecioUnitario,
                d.Subtotal,
                d.DescuentoMonto,
                d.EsObsequio,
                d.MotivoObsequio,
                d.PrecioReferenciaUnitario,
                d.CostoProduccionTotalAplicado,
                d.TipoCosteoAplicado,
                VentaTotal = v.Total,
                CostoVentaTotal = t.Costo,
                ComisionMonto = v.ComisionVenta == null ||
                                v.ComisionVenta!.EstadoComision == EstadoComision.Anulada
                    ? (decimal?)null
                    : v.ComisionVenta!.Monto,
                ComisionModalidad = v.ComisionVenta == null
                    ? (ModalidadComision?)null
                    : v.ComisionVenta!.ModalidadAplicada,
                ComisionEstado = v.ComisionVenta == null
                    ? (EstadoComision?)null
                    : v.ComisionVenta!.EstadoComision,
            };

        if (desde.HasValue)
        {
            var inicio = BusinessTime.ToUtcStartOfBusinessDay(desde.Value);
            query = query.Where(x => x.FechaVenta >= inicio);
        }

        if (hasta.HasValue)
        {
            var limite = BusinessTime.ToUtcEndOfBusinessDayExclusive(hasta.Value);
            query = query.Where(x => x.FechaVenta < limite);
        }

        var rows = await query
            .OrderBy(x => x.FechaVenta)
            .ThenBy(x => x.VentaId)
            .ThenBy(x => x.VentaDetalleId)
            .Select(x => new VentaLineaRentabilidadRow
            {
                VentaId = x.VentaId,
                NumeroVenta = x.NumeroVenta,
                FechaVenta = x.FechaVenta,
                ClienteNombre = x.ClienteNombre,
                VentaDetalleId = x.VentaDetalleId,
                PresentacionCafeId = x.PresentacionCafeId,
                PresentacionCodigo = x.Codigo,
                PresentacionNombre = x.Nombre,
                TipoCafeId = x.TipoCafeId,
                TipoCafeCodigo = x.TipoCafeCodigo,
                TipoCafeNombre = x.TipoCafeNombre,
                CantidadPaquetes = x.CantidadPaquetes,
                PrecioUnitario = x.PrecioUnitario,
                Subtotal = x.Subtotal - x.DescuentoMonto,
                EsObsequio = x.EsObsequio,
                MotivoObsequio = x.MotivoObsequio,
                PrecioReferenciaUnitario = x.PrecioReferenciaUnitario,
                CostoProduccionTotalAplicado = x.CostoProduccionTotalAplicado,
                TipoCosteoAplicado = x.TipoCosteoAplicado,
                VentaTotal = x.VentaTotal,
                CostoVentaTotal = x.CostoVentaTotal,
                ComisionMonto = x.ComisionMonto,
                ComisionModalidad = x.ComisionModalidad,
                ComisionEstado = x.ComisionEstado,
            })
            .ToListAsync(ct);

        var ajustes = await ListAjustesRentabilidadAsync(
            loteCafeId,
            null,
            desde,
            hasta,
            fechaInicioCosteo: null,
            ct);
        var ajustesPorDetalle = ajustes
            .GroupBy(a => a.VentaDetalleId)
            .ToDictionary(g => g.Key, g => g.Sum(a => a.Monto));
        var detallesConAjustes = ajustes
            .Select(a => a.VentaDetalleId)
            .ToHashSet();
        var ajustesPorVenta = ajustes
            .GroupBy(a => a.VentaId)
            .ToDictionary(g => g.Key, g => g.Sum(a => a.Monto));

        foreach (var row in rows)
        {
            row.CostoAjustes = CosteoReglas.RedondearMoneda(
                ajustesPorDetalle.GetValueOrDefault(row.VentaDetalleId));
            row.CostoProduccionTotalActualizado =
                row.CostoProduccionTotalAplicado.HasValue ||
                detallesConAjustes.Contains(row.VentaDetalleId)
                    ? CosteoReglas.RedondearMoneda(
                        (row.CostoProduccionTotalAplicado ?? 0m) +
                        row.CostoAjustes)
                    : null;
            row.CostoVentaTotal = CosteoReglas.RedondearMoneda(
                row.CostoVentaTotal + ajustesPorVenta.GetValueOrDefault(row.VentaId));
        }

        return rows;
    }

    public async Task<IReadOnlyList<CostoConceptoRentabilidadRow>> ListCostosConceptoAsync(
        IReadOnlyList<int>? loteCafeIds,
        DateOnly fechaInicioCosteo,
        CancellationToken ct)
    {
        if (loteCafeIds is { Count: 0 })
        {
            return Array.Empty<CostoConceptoRentabilidadRow>();
        }

        var query =
            from c in _db.CostosLote.AsNoTracking()
            join l in _db.LotesCafeTerminado.AsNoTracking()
                on c.LoteCafeId equals l.LoteCafeId
            where c.EstadoCosto == EstadoCosto.Activo &&
                  l.Estado != EstadoLoteCafe.Eliminado &&
                  l.FechaProduccion >= fechaInicioCosteo
            select c;

        if (loteCafeIds is not null)
        {
            query = query.Where(c => loteCafeIds.Contains(c.LoteCafeId));
        }

        return await query
            .GroupBy(c => new
            {
                c.LoteCafeId,
                c.ClaseCostoLote,
                ConceptoNombre = c.ConceptoNombreAplicado ??
                    c.Concepto ??
                    string.Empty,
                Etapa = c.EtapaAplicada ?? EtapaCosto.Produccion,
                c.PresentacionCafeId,
                c.TipoCafeId,
                c.TipoCosteo,
            })
            .Select(g => new CostoConceptoRentabilidadRow
            {
                LoteCafeId = g.Key.LoteCafeId,
                ClaseCostoLote = g.Key.ClaseCostoLote,
                ConceptoNombre = g.Key.ConceptoNombre,
                Etapa = g.Key.Etapa,
                PresentacionCafeId = g.Key.PresentacionCafeId,
                TipoCafeId = g.Key.TipoCafeId,
                TipoCosteo = g.Key.TipoCosteo,
                Monto = g.Sum(x => x.Monto),
            })
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ProduccionExistenciaLoteRow>> ListProduccionExistenciaAsync(
        IReadOnlyList<int> loteCafeIds,
        CancellationToken ct)
    {
        if (loteCafeIds.Count == 0)
        {
            return Array.Empty<ProduccionExistenciaLoteRow>();
        }

        var produccion = await _db.MovimientosLoteCafe
            .AsNoTracking()
            .Where(m => loteCafeIds.Contains(m.LoteCafeExistencia!.LoteCafeId) &&
                        m.OrigenMovimiento != OrigenMovimientoLoteCafe.Venta &&
                        m.OrigenMovimiento != OrigenMovimientoLoteCafe.CancelacionVenta &&
                        m.OrigenMovimiento != OrigenMovimientoLoteCafe.AnulacionVenta &&
                        (m.TipoMovimiento == TipoMovimientoLoteCafe.Ingreso ||
                         m.TipoMovimiento == TipoMovimientoLoteCafe.AjustePositivo ||
                         m.TipoMovimiento == TipoMovimientoLoteCafe.AjusteNegativo))
            .GroupBy(m => m.LoteCafeExistencia!.LoteCafeId)
            .Select(g => new
            {
                LoteCafeId = g.Key,
                Unidades = g.Sum(m =>
                    m.TipoMovimiento == TipoMovimientoLoteCafe.Ingreso ||
                    m.TipoMovimiento == TipoMovimientoLoteCafe.AjustePositivo
                        ? m.CantidadPaquetes
                        : -m.CantidadPaquetes),
                Kg = g.Sum(m =>
                    m.TipoMovimiento == TipoMovimientoLoteCafe.Ingreso ||
                    m.TipoMovimiento == TipoMovimientoLoteCafe.AjustePositivo
                        ? m.PesoNetoKg
                        : -m.PesoNetoKg),
            })
            .ToListAsync(ct);

        var existencias = await _db.LotesCafeExistencias
            .AsNoTracking()
            .Where(e => loteCafeIds.Contains(e.LoteCafeId))
            .GroupBy(e => e.LoteCafeId)
            .Select(g => new
            {
                LoteCafeId = g.Key,
                Unidades = g.Sum(e => e.CantidadPaquetes),
            })
            .ToListAsync(ct);

        var stock = existencias.ToDictionary(x => x.LoteCafeId, x => x.Unidades);

        return produccion
            .Select(p => new ProduccionExistenciaLoteRow
            {
                LoteCafeId = p.LoteCafeId,
                UnidadesProducidas = p.Unidades,
                KgProducidos = p.Kg,
                UnidadesDisponibles = stock.GetValueOrDefault(p.LoteCafeId),
            })
            .ToArray();
    }

    public async Task<IReadOnlyList<LoteCosteableRow>> ListLotesCosteablesAsync(
        DateOnly fechaInicioCosteo,
        DateOnly? desde,
        DateOnly? hasta,
        CancellationToken ct)
    {
        var query = _db.LotesCafeTerminado
            .AsNoTracking()
            .Where(l => l.Estado != EstadoLoteCafe.Eliminado &&
                        l.FechaProduccion >= fechaInicioCosteo);

        if (desde.HasValue)
        {
            var inicio = desde.Value;
            query = query.Where(l => l.FechaProduccion >= inicio);
        }

        if (hasta.HasValue)
        {
            var limite = hasta.Value;
            query = query.Where(l => l.FechaProduccion <= limite);
        }

        return await query
            .OrderBy(l => l.FechaProduccion)
            .ThenBy(l => l.CodigoLote)
            .Select(l => new LoteCosteableRow
            {
                LoteCafeId = l.LoteCafeId,
                CodigoLote = l.CodigoLote,
                FechaProduccion = l.FechaProduccion,
            })
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<PrecioPromedioSkuRow>> ListPreciosPromedioSkuAsync(
        IReadOnlyList<int> loteCafeIds,
        CancellationToken ct)
    {
        if (loteCafeIds.Count == 0)
        {
            return Array.Empty<PrecioPromedioSkuRow>();
        }

        return await (
                from d in _db.VentaDetalles.AsNoTracking()
                join v in _db.Ventas.AsNoTracking() on d.VentaId equals v.VentaId
                where d.LoteCafeId != null &&
                      loteCafeIds.Contains(d.LoteCafeId.Value) &&
                      !d.EsObsequio &&
                      v.Estado == EstadoVenta.Registrada
                group d by new
                {
                    LoteCafeId = d.LoteCafeId!.Value,
                    d.PresentacionCafeId,
                    d.TipoCafeId,
                }
                into g
                select new PrecioPromedioSkuRow
                {
                    LoteCafeId = g.Key.LoteCafeId,
                    PresentacionCafeId = g.Key.PresentacionCafeId,
                    TipoCafeId = g.Key.TipoCafeId,
                    Ingresos = g.Sum(x => x.Subtotal - x.DescuentoMonto),
                    Unidades = g.Sum(x => x.CantidadPaquetes),
                })
            .ToListAsync(ct);
    }

    private async Task<IReadOnlyList<AjusteRentabilidadRow>> ListAjustesRentabilidadAsync(
        int? loteCafeId,
        IReadOnlyList<int>? loteCafeIds,
        DateOnly? desde,
        DateOnly? hasta,
        DateOnly? fechaInicioCosteo,
        CancellationToken ct)
    {
        var query =
            from a in _db.AjustesCostoVenta.AsNoTracking()
            join d in _db.VentaDetalles.AsNoTracking()
                on a.VentaDetalleId equals d.VentaDetalleId
            join v in _db.Ventas.AsNoTracking() on d.VentaId equals v.VentaId
            join l in _db.LotesCafeTerminado.AsNoTracking()
                on d.LoteCafeId equals (int?)l.LoteCafeId
            where d.LoteCafeId != null &&
                  v.Estado == EstadoVenta.Registrada &&
                  l.Estado != EstadoLoteCafe.Eliminado
            select new AjusteRentabilidadRow
            {
                VentaId = a.VentaId,
                VentaDetalleId = a.VentaDetalleId,
                LoteCafeId = d.LoteCafeId!.Value,
                PresentacionCafeId = d.PresentacionCafeId,
                TipoCafeId = d.TipoCafeId,
                Monto = a.Monto,
                FechaVenta = v.FechaVenta,
                FechaProduccion = l.FechaProduccion,
            };

        if (loteCafeId.HasValue)
        {
            query = query.Where(x => x.LoteCafeId == loteCafeId.Value);
        }

        if (loteCafeIds is { Count: > 0 })
        {
            query = query.Where(x => loteCafeIds.Contains(x.LoteCafeId));
        }

        if (desde.HasValue)
        {
            var inicio = BusinessTime.ToUtcStartOfBusinessDay(desde.Value);
            query = query.Where(x => x.FechaVenta >= inicio);
        }

        if (hasta.HasValue)
        {
            var limite = BusinessTime.ToUtcEndOfBusinessDayExclusive(hasta.Value);
            query = query.Where(x => x.FechaVenta < limite);
        }

        if (fechaInicioCosteo.HasValue)
        {
            query = query.Where(x => x.FechaProduccion >= fechaInicioCosteo.Value);
        }

        return await query.ToListAsync(ct);
    }

    private sealed class AjusteRentabilidadRow
    {
        public required int VentaId { get; init; }
        public required int VentaDetalleId { get; init; }
        public required int LoteCafeId { get; init; }
        public required int PresentacionCafeId { get; init; }
        public required int TipoCafeId { get; init; }
        public required decimal Monto { get; init; }
        public required DateTime FechaVenta { get; init; }
        public required DateOnly FechaProduccion { get; init; }
    }

}
