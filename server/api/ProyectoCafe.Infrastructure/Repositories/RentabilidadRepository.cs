using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Domain.Entities;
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
                Costo = d.CostoProduccionTotalAplicado ?? 0m,
                d.CantidadPaquetes,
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
            var desde = filtro.Desde.Value;
            query = query.Where(x => x.FechaVenta >= desde);
        }

        if (filtro.Hasta.HasValue)
        {
            var limite = filtro.Hasta.Value.Date.AddDays(1);
            query = query.Where(x => x.FechaVenta < limite);
        }

        if (filtro.LoteCafeIds is { Count: > 0 } loteIds)
        {
            query = query.Where(x => loteIds.Contains(x.LoteCafeId));
        }

        return await query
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
                SubtotalLote = g.Sum(x => x.Subtotal),
                CostoLote = g.Sum(x => x.Costo),
                UnidadesLote = g.Sum(x => x.CantidadPaquetes),
                VentaTotal = g.Key.VentaTotal,
                CostoVentaTotal = g.Key.CostoVentaTotal,
                ComisionMonto = g.Key.ComisionMonto,
                ComisionModalidad = g.Key.ComisionModalidad,
                ComisionEstado = g.Key.ComisionEstado,
            })
            .OrderBy(x => x.FechaVenta)
            .ThenBy(x => x.VentaId)
            .ToListAsync(ct);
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
                Costo = d.CostoProduccionTotalAplicado ?? 0m,
                d.CantidadPaquetes,
                LineaConCosto = d.CostoProduccionTotalAplicado != null,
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
            var desde = filtro.Desde.Value;
            query = query.Where(x => x.FechaVenta >= desde);
        }

        if (filtro.Hasta.HasValue)
        {
            var limite = filtro.Hasta.Value.Date.AddDays(1);
            query = query.Where(x => x.FechaVenta < limite);
        }

        if (filtro.LoteCafeIds is { Count: > 0 } loteIds)
        {
            query = query.Where(x => loteIds.Contains(x.LoteCafeId));
        }

        return await query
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
                Subtotal = g.Sum(x => x.Subtotal),
                Costo = g.Sum(x => x.Costo),
                Unidades = g.Sum(x => x.CantidadPaquetes),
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
    }

    public async Task<IReadOnlyList<VentaLineaRentabilidadRow>> ListVentasLineasAsync(
        int loteCafeId,
        DateTime? desde,
        DateTime? hasta,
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
            query = query.Where(x => x.FechaVenta >= desde.Value);
        }

        if (hasta.HasValue)
        {
            var limite = hasta.Value.Date.AddDays(1);
            query = query.Where(x => x.FechaVenta < limite);
        }

        return await query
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
                Subtotal = x.Subtotal,
                CostoProduccionTotalAplicado = x.CostoProduccionTotalAplicado,
                TipoCosteoAplicado = x.TipoCosteoAplicado,
                VentaTotal = x.VentaTotal,
                CostoVentaTotal = x.CostoVentaTotal,
                ComisionMonto = x.ComisionMonto,
                ComisionModalidad = x.ComisionModalidad,
                ComisionEstado = x.ComisionEstado,
            })
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<CostoConceptoRentabilidadRow>> ListCostosConceptoAsync(
        IReadOnlyList<int>? loteCafeIds,
        DateTime fechaInicioCosteo,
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
                c.ConceptoCostoId,
                c.ConceptoCodigoAplicado,
                c.ConceptoNombreAplicado,
                c.EtapaAplicada,
                c.CategoriaAplicada,
                c.PresentacionCafeId,
                c.TipoCafeId,
                c.TipoCosteo,
            })
            .Select(g => new CostoConceptoRentabilidadRow
            {
                LoteCafeId = g.Key.LoteCafeId,
                ConceptoCostoId = g.Key.ConceptoCostoId,
                ConceptoCodigo = g.Key.ConceptoCodigoAplicado,
                ConceptoNombre = g.Key.ConceptoNombreAplicado,
                Etapa = g.Key.EtapaAplicada,
                Categoria = g.Key.CategoriaAplicada,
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

    public async Task<IReadOnlyList<ConceptoSinTarifaRow>> ListConceptosSinTarifaAsync(
        DateTime fecha,
        CancellationToken ct)
    {
        var dia = fecha.Date;

        return await _db.ConceptosCosto
            .AsNoTracking()
            .Where(c => c.Estado == EstadoCatalogoCafe.Activo &&
                        c.GeneraEstimadoAutomatico &&
                        !c.Tarifas.Any(t =>
                            t.Estado == EstadoCatalogoCafe.Activo &&
                            t.VigenteDesde.Date <= dia &&
                            (t.VigenteHasta == null || t.VigenteHasta.Value.Date >= dia)))
            .OrderBy(c => c.Orden)
            .ThenBy(c => c.Codigo)
            .Select(c => new ConceptoSinTarifaRow
            {
                ConceptoCostoId = c.ConceptoCostoId,
                Codigo = c.Codigo,
                Nombre = c.Nombre,
            })
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<LoteSinCostosRow>> ListLotesSinCostosNoMateriaPrimaAsync(
        DateTime fechaInicioCosteo,
        DateTime fechaLimite,
        DateTime hoy,
        CancellationToken ct)
    {
        var candidatos = await _db.LotesCafeTerminado
            .AsNoTracking()
            .Where(l => l.Estado != EstadoLoteCafe.Eliminado &&
                        l.FechaProduccion >= fechaInicioCosteo &&
                        l.FechaProduccion <= fechaLimite &&
                        _db.CostosLote.Any(c =>
                            c.LoteCafeId == l.LoteCafeId &&
                            c.EstadoCosto == EstadoCosto.Activo &&
                            c.CategoriaAplicada == CategoriaCosto.MateriaPrima) &&
                        !_db.CostosLote.Any(c =>
                            c.LoteCafeId == l.LoteCafeId &&
                            c.EstadoCosto == EstadoCosto.Activo &&
                            c.TipoCosteo != TipoCosteo.Ajuste &&
                            c.CategoriaAplicada != CategoriaCosto.MateriaPrima))
            .OrderBy(l => l.FechaProduccion)
            .Select(l => new
            {
                l.LoteCafeId,
                l.CodigoLote,
                l.FechaProduccion,
            })
            .ToListAsync(ct);

        return candidatos
            .Select(l => new LoteSinCostosRow
            {
                LoteCafeId = l.LoteCafeId,
                CodigoLote = l.CodigoLote,
                FechaProduccion = l.FechaProduccion,
                DiasTranscurridos = Math.Max(
                    0,
                    (hoy.Date - l.FechaProduccion.Date).Days),
            })
            .ToArray();
    }

    public async Task<IReadOnlyList<VariacionCostoRow>> ListVariacionesCostoAsync(
        DateTime fechaInicioCosteo,
        CancellationToken ct)
    {
        return await (
                from c in _db.CostosLote.AsNoTracking()
                join l in _db.LotesCafeTerminado.AsNoTracking()
                    on c.LoteCafeId equals l.LoteCafeId
                where c.EstadoCosto == EstadoCosto.Activo &&
                      c.TipoCosteo != TipoCosteo.Ajuste &&
                      l.Estado != EstadoLoteCafe.Eliminado &&
                      l.FechaProduccion >= fechaInicioCosteo
                group c by new
                {
                    c.LoteCafeId,
                    l.CodigoLote,
                    l.FechaProduccion,
                    c.ConceptoCostoId,
                    c.ConceptoCodigoAplicado,
                    c.ConceptoNombreAplicado,
                }
                into g
                select new VariacionCostoRow
                {
                    LoteCafeId = g.Key.LoteCafeId,
                    CodigoLote = g.Key.CodigoLote,
                    FechaProduccion = g.Key.FechaProduccion,
                    ConceptoCostoId = g.Key.ConceptoCostoId,
                    ConceptoCodigo = g.Key.ConceptoCodigoAplicado,
                    ConceptoNombre = g.Key.ConceptoNombreAplicado,
                    Estimado = g.Sum(x => x.TipoCosteo == TipoCosteo.Estimado
                        ? x.Monto
                        : 0m),
                    Real = g.Sum(x => x.TipoCosteo == TipoCosteo.Real
                        ? x.Monto
                        : 0m),
                })
            .Where(x => x.Estimado != 0m && x.Real != 0m)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<LoteSinCostoVentaRow>> ListLotesConLineasSinCostoAsync(
        DateTime fechaInicioCosteo,
        CancellationToken ct)
    {
        return await (
                from d in _db.VentaDetalles.AsNoTracking()
                join v in _db.Ventas.AsNoTracking() on d.VentaId equals v.VentaId
                join l in _db.LotesCafeTerminado.AsNoTracking()
                    on d.LoteCafeId equals (int?)l.LoteCafeId
                where d.LoteCafeId != null &&
                      v.Estado == EstadoVenta.Registrada &&
                      l.Estado != EstadoLoteCafe.Eliminado &&
                      l.FechaProduccion >= fechaInicioCosteo &&
                      d.CostoProduccionTotalAplicado == null
                group d by new
                {
                    l.LoteCafeId,
                    l.CodigoLote,
                    l.FechaProduccion,
                }
                into g
                select new LoteSinCostoVentaRow
                {
                    LoteCafeId = g.Key.LoteCafeId,
                    CodigoLote = g.Key.CodigoLote,
                    FechaProduccion = g.Key.FechaProduccion,
                    LineasSinCosto = g.Count(),
                })
            .OrderByDescending(x => x.LineasSinCosto)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ComisionPendienteRow>> ListComisionesPendientesAsync(
        DateTime fechaInicioCosteo,
        DateTime fechaLimite,
        DateTime hoy,
        CancellationToken ct)
    {
        var pendientes = await (
                from c in _db.ComisionesVenta.AsNoTracking()
                join v in _db.Ventas.AsNoTracking() on c.VentaId equals v.VentaId
                where c.EstadoComision == EstadoComision.Pendiente &&
                      c.FechaCalculo >= fechaInicioCosteo &&
                      c.FechaCalculo < fechaLimite &&
                      v.Estado == EstadoVenta.Registrada
                orderby c.FechaCalculo
                select new
                {
                    c.ComisionVentaId,
                    c.VentaId,
                    v.NumeroVenta,
                    c.VendedorNombreAplicado,
                    c.Monto,
                    c.FechaCalculo,
                })
            .ToListAsync(ct);

        return pendientes
            .Select(c => new ComisionPendienteRow
            {
                ComisionVentaId = c.ComisionVentaId,
                VentaId = c.VentaId,
                NumeroVenta = c.NumeroVenta,
                VendedorNombre = c.VendedorNombreAplicado,
                Monto = c.Monto,
                FechaCalculo = c.FechaCalculo,
                DiasTranscurridos = Math.Max(
                    0,
                    (hoy.Date - c.FechaCalculo.Date).Days),
            })
            .ToArray();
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
                    Ingresos = g.Sum(x => x.Subtotal),
                    Unidades = g.Sum(x => x.CantidadPaquetes),
                })
            .ToListAsync(ct);
    }

}
