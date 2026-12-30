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
                    DescuentoTotal = x.Detalles.Sum(d => (decimal?)d.DescuentoMonto) ?? 0m,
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

    public async Task<VentaResumenClientesResultado> ListarVentasResumenClientesAsync(
        VentaFiltro filtro,
        int pagina,
        int tamanoPagina,
        VentaResumenClientesOrden orden,
        bool descendente,
        CancellationToken ct)
    {
        var query = BuildFilteredQuery(filtro);

        var grupos = await query
            .GroupBy(x => new
            {
                x.ClienteId,
                ClienteNombre = x.Cliente != null ? x.Cliente.Nombre : null,
            })
            .Select(g => new GrupoResumenClientes
            {
                ClienteId = g.Key.ClienteId,
                ClienteNombre = g.Key.ClienteNombre,
                VentasRegistradas = g.Count(x => x.Estado == EstadoVenta.Registrada),
                VentasNoComputables = g.Count(x => x.Estado != EstadoVenta.Registrada),
                Total = g.Sum(x => x.Estado == EstadoVenta.Registrada ? x.Total : 0m),
                UltimaVenta = g.Max(x => x.FechaVenta),
            })
            .ToListAsync(ct);

        var unidadesPorCliente = await query
            .Where(x => x.Estado == EstadoVenta.Registrada)
            .SelectMany(x => x.Detalles.Select(d => new
            {
                x.ClienteId,
                d.CantidadPaquetes,
            }))
            .GroupBy(x => x.ClienteId)
            .Select(g => new
            {
                ClienteId = g.Key,
                Unidades = g.Sum(x => x.CantidadPaquetes),
            })
            .ToListAsync(ct);

        var pagadoPorCliente = await query
            .Where(x => x.Estado == EstadoVenta.Registrada)
            .SelectMany(x => x.Pagos
                .Where(p => p.AnuladoEn == null)
                .Select(p => new
                {
                    x.ClienteId,
                    p.Monto,
                }))
            .GroupBy(x => x.ClienteId)
            .Select(g => new
            {
                ClienteId = g.Key,
                Pagado = g.Sum(x => x.Monto),
            })
            .ToListAsync(ct);

        var unidadesDic = unidadesPorCliente.ToDictionary(
            x => x.ClienteId ?? 0,
            x => x.Unidades);
        var pagadoDic = pagadoPorCliente.ToDictionary(
            x => x.ClienteId ?? 0,
            x => x.Pagado);

        var todos = grupos
            .Select(g =>
            {
                var claveCliente = g.ClienteId ?? 0;
                var unidades = unidadesDic.TryGetValue(claveCliente, out var value)
                    ? value
                    : 0;
                var pagado = pagadoDic.TryGetValue(claveCliente, out var pagadoValue)
                    ? pagadoValue
                    : 0m;

                return new VentaResumenClientesItemDto
                {
                    ClienteId = g.ClienteId,
                    ClienteNombre = g.ClienteNombre,
                    VentasRegistradas = g.VentasRegistradas,
                    VentasNoComputables = g.VentasNoComputables,
                    Unidades = unidades,
                    Total = g.Total,
                    Pagado = pagado,
                    Saldo = g.Total - pagado,
                    UltimaVenta = g.UltimaVenta,
                };
            })
            .ToList();

        var totalRegistrado = todos.Sum(x => x.Total);
        var totalPagado = todos.Sum(x => x.Pagado);
        var resumen = new VentaListadoResumenDto
        {
            Productos = todos.Sum(x => x.Unidades),
            Total = totalRegistrado,
            Pagado = totalPagado,
            Saldo = totalRegistrado - totalPagado,
        };
        var totalVentasRegistradas = todos.Sum(x => x.VentasRegistradas);
        var totalVentasNoComputables = todos.Sum(x => x.VentasNoComputables);
        var totalVentas = totalVentasRegistradas + totalVentasNoComputables;

        todos.Sort((a, b) => CompararGrupos(a, b, orden, descendente));

        long skip = (long)(pagina - 1) * tamanoPagina;
        IReadOnlyList<VentaResumenClientesItemDto> items;
        if (skip >= todos.Count)
        {
            items = Array.Empty<VentaResumenClientesItemDto>();
        }
        else
        {
            items = todos
                .Skip((int)skip)
                .Take(tamanoPagina)
                .ToArray();
        }

        return new VentaResumenClientesResultado
        {
            Items = items,
            TotalGrupos = todos.Count,
            TotalVentas = totalVentas,
            TotalVentasRegistradas = totalVentasRegistradas,
            TotalVentasNoComputables = totalVentasNoComputables,
            Resumen = resumen,
        };
    }

    private static int CompararGrupos(
        VentaResumenClientesItemDto a,
        VentaResumenClientesItemDto b,
        VentaResumenClientesOrden orden,
        bool descendente)
    {
        int resultado;
        if (orden == VentaResumenClientesOrden.Cliente)
        {
            resultado = CompararNombreCliente(a.ClienteNombre, b.ClienteNombre);
            if (descendente && a.ClienteNombre is not null && b.ClienteNombre is not null)
            {
                resultado = -resultado;
            }
        }
        else
        {
            resultado = orden switch
            {
                VentaResumenClientesOrden.Ventas =>
                    a.VentasRegistradas.CompareTo(b.VentasRegistradas),
                VentaResumenClientesOrden.Unidades =>
                    a.Unidades.CompareTo(b.Unidades),
                VentaResumenClientesOrden.Total =>
                    a.Total.CompareTo(b.Total),
                VentaResumenClientesOrden.Pagado =>
                    a.Pagado.CompareTo(b.Pagado),
                VentaResumenClientesOrden.Saldo =>
                    a.Saldo.CompareTo(b.Saldo),
                VentaResumenClientesOrden.UltimaVenta =>
                    a.UltimaVenta.CompareTo(b.UltimaVenta),
                _ => 0,
            };
            if (descendente)
            {
                resultado = -resultado;
            }
        }

        if (resultado != 0)
        {
            return resultado;
        }

        if (orden != VentaResumenClientesOrden.Cliente)
        {
            resultado = CompararNombreCliente(a.ClienteNombre, b.ClienteNombre);
            if (resultado != 0)
            {
                return resultado;
            }
        }

        return CompararClienteId(a.ClienteId, b.ClienteId);
    }

    private static int CompararNombreCliente(string? a, string? b)
    {
        if (a is null && b is null)
        {
            return 0;
        }

        if (a is null)
        {
            return 1;
        }

        if (b is null)
        {
            return -1;
        }

        return StringComparer.OrdinalIgnoreCase.Compare(a, b);
    }

    private static int CompararClienteId(int? a, int? b)
    {
        if (a == b)
        {
            return 0;
        }

        if (a is null)
        {
            return 1;
        }

        if (b is null)
        {
            return -1;
        }

        return a.Value.CompareTo(b.Value);
    }

    private sealed class GrupoResumenClientes
    {
        public int? ClienteId { get; set; }
        public string? ClienteNombre { get; set; }
        public int VentasRegistradas { get; set; }
        public int VentasNoComputables { get; set; }
        public decimal Total { get; set; }
        public DateTime UltimaVenta { get; set; }
    }

    private IQueryable<Venta> BuildFilteredQuery(VentaFiltro filtro)
    {
        IQueryable<Venta> query = db.Set<Venta>().AsNoTracking();

        if (filtro.NumeroVenta.HasValue)
        {
            query = query.Where(x => x.NumeroVenta == filtro.NumeroVenta.Value);
        }

        var tieneClientes = filtro.ClienteId is { Count: > 0 };
        var sinCliente = filtro.SinCliente == true;
        if (tieneClientes && sinCliente)
        {
            var clienteIds = filtro.ClienteId!;
            query = query.Where(x =>
                x.ClienteId == null ||
                (x.ClienteId.HasValue && clienteIds.Contains(x.ClienteId.Value)));
        }
        else if (tieneClientes)
        {
            var clienteIds = filtro.ClienteId!;
            query = query.Where(x =>
                x.ClienteId.HasValue && clienteIds.Contains(x.ClienteId.Value));
        }
        else if (sinCliente)
        {
            query = query.Where(x => x.ClienteId == null);
        }

        if (filtro.Estado is { Count: > 0 })
        {
            var estados = filtro.Estado;
            query = query.Where(x => estados.Contains((int)x.Estado));
        }
        else
        {
            query = query.Where(x => x.Estado != EstadoVenta.Anulada);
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