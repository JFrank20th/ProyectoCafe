using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class VentaRepository(ProyectoCafeDbContext db) : IVentaRepository
{
    public async Task<IReadOnlyList<Venta>> ListAsync(CancellationToken ct)
    {
        return await db.Set<Venta>()
            .AsNoTracking()
            .Include(x => x.Cliente)
            .Include(x => x.Vendedor)
            .Include(x => x.ComisionVenta)
            .Include(x => x.Detalles)
                .ThenInclude(x => x.PresentacionCafe)
            .Include(x => x.Detalles)
                .ThenInclude(x => x.TipoCafe)
            .Include(x => x.Detalles)
                .ThenInclude(x => x.LoteCafe)
            .Include(x => x.Detalles)
                .ThenInclude(x => x.AjustesCosto)
                    .ThenInclude(x => x.CostoLote)
            .Include(x => x.Pagos)
            .OrderByDescending(x => x.FechaVenta)
            .ToListAsync(ct);
    }

    public Task<Venta?> FindAsync(int ventaId, CancellationToken ct)
    {
        return db.Set<Venta>()
            .Include(x => x.Cliente)
            .Include(x => x.Vendedor)
            .Include(x => x.ComisionVenta)
            .Include(x => x.Detalles)
                .ThenInclude(x => x.PresentacionCafe)
            .Include(x => x.Detalles)
                .ThenInclude(x => x.TipoCafe)
            .Include(x => x.Detalles)
                .ThenInclude(x => x.PrecioVenta)
            .Include(x => x.Detalles)
                .ThenInclude(x => x.LoteCafe)
            .Include(x => x.Detalles)
                .ThenInclude(x => x.AjustesCosto)
                    .ThenInclude(x => x.CostoLote)
            .Include(x => x.Pagos)
            .FirstOrDefaultAsync(x => x.VentaId == ventaId, ct);
    }

    public Task<Venta?> FindWithPagosAsync(int ventaId, CancellationToken ct)
    {
        return db.Set<Venta>()
            .Include(x => x.Cliente)
            .Include(x => x.Vendedor)
            .Include(x => x.ComisionVenta)
            .Include(x => x.Detalles)
                .ThenInclude(x => x.PresentacionCafe)
            .Include(x => x.Detalles)
                .ThenInclude(x => x.TipoCafe)
            .Include(x => x.Detalles)
                .ThenInclude(x => x.PrecioVenta)
            .Include(x => x.Detalles)
                .ThenInclude(x => x.LoteCafe)
            .Include(x => x.Detalles)
                .ThenInclude(x => x.AjustesCosto)
                    .ThenInclude(x => x.CostoLote)
            .Include(x => x.Pagos)
            .FirstOrDefaultAsync(x => x.VentaId == ventaId, ct);
    }

    public async Task<int> GetNextNumeroAsync(CancellationToken ct)
    {
        var last = await db.Set<Venta>()
            .OrderByDescending(x => x.NumeroVenta)
            .Select(x => (int?)x.NumeroVenta)
            .FirstOrDefaultAsync(ct);

        return (last ?? 0) + 1;
    }

    public async Task<IReadOnlyList<Venta>> ListFilteredAsync(VentaFiltro filtro, CancellationToken ct)
    {
        return await BuildFilteredQuery(filtro)
            .Include(x => x.Cliente)
            .Include(x => x.Vendedor)
            .Include(x => x.ComisionVenta)
            .Include(x => x.Detalles)
                .ThenInclude(x => x.PresentacionCafe)
            .Include(x => x.Detalles)
                .ThenInclude(x => x.TipoCafe)
            .Include(x => x.Detalles)
                .ThenInclude(x => x.LoteCafe)
            .Include(x => x.Detalles)
                .ThenInclude(x => x.AjustesCosto)
                    .ThenInclude(x => x.CostoLote)
            .Include(x => x.Pagos)
            .OrderByDescending(x => x.FechaVenta)
            .ThenByDescending(x => x.NumeroVenta)
            .ToListAsync(ct);
    }

    public async Task<VentaListadoResultado> ListarVentasAsync(
        VentaFiltro filtro,
        int pagina,
        int tamanoPagina,
        CancellationToken ct)
    {
        var query = BuildFilteredQuery(filtro);
        var total = await query.CountAsync(ct);

        var skip = (long)(pagina - 1) * tamanoPagina;
        VentaListadoItemDto[] items;
        if (skip > int.MaxValue)
        {
            items = Array.Empty<VentaListadoItemDto>();
        }
        else
        {
            items = await query
                .OrderByDescending(x => x.FechaVenta)
                .ThenByDescending(x => x.NumeroVenta)
                .Skip((int)skip)
                .Take(tamanoPagina)
                .Select(x => new VentaListadoItemDto
                {
                    VentaId = x.VentaId,
                    NumeroVenta = x.NumeroVenta,
                    FechaVenta = x.FechaVenta,
                    ClienteId = x.ClienteId,
                    ClienteNombre = x.Cliente != null ? x.Cliente.Nombre : null,
                    Estado = x.Estado,
                    EstadoEntrega = x.EstadoEntrega,
                    EstadoPago = x.Estado == EstadoVenta.Registrada
                        ? x.Total == 0m
                            ? EstadoPagoVenta.Pagada
                            : (x.Pagos.Where(p => p.AnuladoEn == null).Sum(p => (decimal?)p.Monto) ?? 0m) <= 0m
                                ? EstadoPagoVenta.PendientePago
                                : (x.Pagos.Where(p => p.AnuladoEn == null).Sum(p => (decimal?)p.Monto) ?? 0m) >= x.Total
                                    ? EstadoPagoVenta.Pagada
                                    : EstadoPagoVenta.AbonoParcial
                        : null,
                    MontoPagado = x.Pagos.Where(p => p.AnuladoEn == null).Sum(p => (decimal?)p.Monto) ?? 0m,
                    SaldoPendiente = x.Total - (x.Pagos.Where(p => p.AnuladoEn == null).Sum(p => (decimal?)p.Monto) ?? 0m),
                    Total = x.Total,
                    Unidades = x.Detalles.Sum(d => (int?)d.CantidadPaquetes) ?? 0,
                    CodigosLote = x.Detalles
                        .Where(d =>
                            d.LoteCafe != null &&
                            d.LoteCafe.CodigoLote != null &&
                            d.LoteCafe.CodigoLote != "")
                        .OrderBy(d => d.VentaDetalleId)
                        .Select(d => d.LoteCafe!.CodigoLote!)
                        .ToList(),
                    Presentaciones = x.Detalles
                        .OrderBy(d => d.VentaDetalleId)
                        .Select(d => new VentaListadoPresentacionDto
                        {
                            PresentacionCafeId = d.PresentacionCafeId,
                            PresentacionCodigo = d.PresentacionCafe != null
                                ? d.PresentacionCafe.Codigo
                                : "",
                            PresentacionNombre = d.PresentacionCafe != null
                                ? d.PresentacionCafe.Nombre
                                : "",
                            PesoUnitarioGramos = d.PresentacionCafe != null
                                ? d.PresentacionCafe.PesoUnitarioGramos
                                : 0,
                            CantidadPaquetes = d.CantidadPaquetes,
                        })
                        .ToList(),
                })
                .ToArrayAsync(ct);
        }

        foreach (var item in items)
        {
            item.CodigosLote = item.CodigosLote
                .Where(codigo => !string.IsNullOrWhiteSpace(codigo))
                .Distinct(StringComparer.Ordinal)
                .ToList();
            item.Presentaciones = item.Presentaciones
                .GroupBy(p => p.PresentacionCafeId)
                .Select(grupo =>
                {
                    var primera = grupo.First();
                    return new VentaListadoPresentacionDto
                    {
                        PresentacionCafeId = grupo.Key,
                        PresentacionCodigo = primera.PresentacionCodigo,
                        PresentacionNombre = primera.PresentacionNombre,
                        PesoUnitarioGramos = primera.PesoUnitarioGramos,
                        CantidadPaquetes = grupo.Sum(p => p.CantidadPaquetes),
                    };
                })
                .OrderBy(p => p.PesoUnitarioGramos)
                .ThenBy(p => p.PresentacionNombre, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        var registradas = query.Where(x => x.Estado == EstadoVenta.Registrada);
        var productos = await registradas
            .SelectMany(x => x.Detalles)
            .SumAsync(d => (int?)d.CantidadPaquetes, ct) ?? 0;
        var totalRegistrado = await registradas
            .SumAsync(x => (decimal?)x.Total, ct) ?? 0m;
        var pagado = await registradas
            .SelectMany(x => x.Pagos)
            .Where(p => p.AnuladoEn == null)
            .SumAsync(p => (decimal?)p.Monto, ct) ?? 0m;

        return new VentaListadoResultado
        {
            Items = items,
            Total = total,
            Resumen = new VentaListadoResumenDto
            {
                Productos = productos,
                Total = totalRegistrado,
                Pagado = pagado,
                Saldo = totalRegistrado - pagado,
            },
        };
    }

    private IQueryable<Venta> BuildFilteredQuery(VentaFiltro filtro)
    {
        IQueryable<Venta> query = db.Set<Venta>().AsNoTracking();

        if (filtro.NumeroVenta.HasValue)
        {
            query = query.Where(x => x.NumeroVenta == filtro.NumeroVenta.Value);
        }

        if (filtro.ClienteId is { Count: > 0 })
        {
            var clienteIds = filtro.ClienteId;
            query = query.Where(x =>
                x.ClienteId.HasValue && clienteIds.Contains(x.ClienteId.Value));
        }

        if (filtro.Estado is { Count: > 0 })
        {
            var estados = filtro.Estado;
            query = query.Where(x => estados.Contains((int)x.Estado));
        }

        if (filtro.EstadoEntrega is { Count: > 0 })
        {
            var estadosEntrega = filtro.EstadoEntrega;
            query = query.Where(x => estadosEntrega.Contains((int)x.EstadoEntrega));
        }

        if (filtro.FechaDesde.HasValue)
        {
            var desde = BusinessTime.ToUtcStartOfBusinessDay(filtro.FechaDesde.Value);
            query = query.Where(x => x.FechaVenta >= desde);
        }

        if (filtro.FechaHasta.HasValue)
        {
            var hasta = BusinessTime.ToUtcEndOfBusinessDayExclusive(filtro.FechaHasta.Value);
            query = query.Where(x => x.FechaVenta < hasta);
        }

        if (filtro.LoteCafeId is { Count: > 0 })
        {
            var loteCafeIds = filtro.LoteCafeId;
            query = query.Where(x =>
                x.Detalles.Any(d =>
                    d.LoteCafeId.HasValue && loteCafeIds.Contains(d.LoteCafeId.Value)));
        }

        if (filtro.EstadoPago is { Count: > 0 })
        {
            const int estadoPagoSinCobro = 4;
            var estadosPago = filtro.EstadoPago;
            var pendiente = estadosPago.Contains((int)EstadoPagoVenta.PendientePago);
            var abonoParcial = estadosPago.Contains((int)EstadoPagoVenta.AbonoParcial);
            var pagada = estadosPago.Contains((int)EstadoPagoVenta.Pagada);
            var sinCobro = estadosPago.Contains(estadoPagoSinCobro);

            if (!pendiente && !abonoParcial && !pagada && !sinCobro)
            {
                query = query.Where(_ => false);
            }
            else
            {
                query = query.Where(x =>
                    x.Estado == EstadoVenta.Registrada &&
                    ((pendiente && x.Total > 0m && !x.Pagos.Any(p => p.AnuladoEn == null)) ||
                        (abonoParcial &&
                            x.Total > 0m &&
                            x.Pagos.Any(p => p.AnuladoEn == null) &&
                            x.Pagos.Where(p => p.AnuladoEn == null).Sum(p => p.Monto) < x.Total) ||
                        (pagada &&
                            x.Total > 0m &&
                            x.Pagos.Where(p => p.AnuladoEn == null).Sum(p => p.Monto) >= x.Total) ||
                        (sinCobro && x.Total <= 0m)));
            }
        }

        return query;
    }

    public Task AddAsync(Venta venta, CancellationToken ct)
    {
        db.Set<Venta>().Add(venta);
        return Task.CompletedTask;
    }
}