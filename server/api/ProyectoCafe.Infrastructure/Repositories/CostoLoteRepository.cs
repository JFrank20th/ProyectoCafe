using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Infrastructure.Repositories;

public sealed class CostoLoteRepository(ProyectoCafeDbContext db) : ICostoLoteRepository
{
    private readonly ProyectoCafeDbContext _db = db;

    public Task<LoteCafeTerminado?> FindLoteAsync(int loteCafeId, CancellationToken ct) =>
        _db.LotesCafeTerminado.FirstOrDefaultAsync(
            l => l.LoteCafeId == loteCafeId && l.Estado != EstadoLoteCafe.Eliminado,
            ct);

    public async Task LockLoteAsync(int loteCafeId, CancellationToken ct)
    {
        if (!_db.Database.IsRelational() ||
            string.Equals(
                _db.Database.ProviderName,
                "Microsoft.EntityFrameworkCore.InMemory",
                StringComparison.Ordinal))
        {
            return;
        }

        await _db.LotesCafeTerminado
            .FromSql($"""
                SELECT *
                FROM [Inventario].[LotesCafeTerminado] WITH (XLOCK, HOLDLOCK)
                WHERE [LoteCafeId] = {loteCafeId}
                """)
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<CostoLote>> ListActivosMateriaPrimaByLoteAsync(
        int loteCafeId,
        CancellationToken ct) =>
        await _db.CostosLote
            .Include(c => c.DetallesMateriaPrima)
            .Where(c => c.LoteCafeId == loteCafeId &&
                        c.EstadoCosto == EstadoCosto.Activo &&
                        (c.ClaseCostoLote == ClaseCostoLote.MateriaPrima ||
                         c.OrigenCosto == OrigenCosto.MateriaPrimaAutomatica))
            .OrderBy(c => c.CostoLoteId)
            .ToListAsync(ct);

    public Task AddDetalleMateriaPrimaAsync(
        CostoLoteMateriaPrimaDetalle detalle,
        CancellationToken ct)
    {
        _db.CostosLoteMateriaPrimaDetalle.Add(detalle);
        return Task.CompletedTask;
    }

    public Task RemoveDetallesMateriaPrimaAsync(
        IReadOnlyCollection<CostoLoteMateriaPrimaDetalle> detalles,
        CancellationToken ct)
    {
        if (detalles.Count > 0)
        {
            _db.CostosLoteMateriaPrimaDetalle.RemoveRange(detalles);
        }

        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<CostoLote>> ListByLoteAsync(
        int loteCafeId,
        CancellationToken ct) =>
        await _db.CostosLote
            .Include(c => c.PresentacionCafe)
            .Include(c => c.TipoCafe)
            .Where(c => c.LoteCafeId == loteCafeId)
            .OrderBy(c => c.FechaCosto)
            .ThenBy(c => c.CostoLoteId)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<CostoLote>> ListActivosByLoteAsync(
        int loteCafeId,
        CancellationToken ct) =>
        await _db.CostosLote
            .Include(c => c.PresentacionCafe)
            .Include(c => c.TipoCafe)
            .Where(c => c.LoteCafeId == loteCafeId &&
                        c.EstadoCosto == EstadoCosto.Activo)
            .OrderBy(c => c.FechaCosto)
            .ThenBy(c => c.CostoLoteId)
            .ToListAsync(ct);

    public Task<CostoLote?> FindAsync(
        int loteCafeId,
        int costoLoteId,
        CancellationToken ct) =>
        _db.CostosLote
            .Include(c => c.PresentacionCafe)
            .Include(c => c.TipoCafe)
            .FirstOrDefaultAsync(
                c => c.CostoLoteId == costoLoteId && c.LoteCafeId == loteCafeId,
                ct);

    public Task<CostoLote?> FindMateriaPrimaByMovimientoAsync(
        int movimientoInventarioCompraCafeId,
        CancellationToken ct) =>
        _db.CostosLote.FirstOrDefaultAsync(
            c => c.MovimientoInventarioCompraCafeId == movimientoInventarioCompraCafeId,
            ct);

    public Task AddAsync(CostoLote costo, CancellationToken ct)
    {
        _db.CostosLote.Add(costo);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(CostoLote costo, CancellationToken ct)
    {
        var entry = _db.Entry(costo);
        if (entry.State == EntityState.Detached)
        {
            entry.State = EntityState.Modified;
        }

        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<VentaLineaAjusteCostoRow>> ListLineasVentaActivasParaAjusteAsync(
        int loteCafeId,
        CancellationToken ct) =>
        await _db.VentaDetalles
            .AsNoTracking()
            .Where(d => d.LoteCafeId == loteCafeId &&
                        d.CostoProduccionTotalAplicado != null &&
                        d.Venta!.Estado == EstadoVenta.Registrada)
            .OrderBy(d => d.VentaId)
            .ThenBy(d => d.VentaDetalleId)
            .Select(d => new VentaLineaAjusteCostoRow
            {
                VentaId = d.VentaId,
                VentaDetalleId = d.VentaDetalleId,
                PresentacionCafeId = d.PresentacionCafeId,
                TipoCafeId = d.TipoCafeId,
                CantidadPaquetes = d.CantidadPaquetes,
                CostoUnitarioProduccionAplicado = d.CostoUnitarioProduccionAplicado,
                CostoProduccionTotalAplicado = d.CostoProduccionTotalAplicado!.Value,
                AjustesAcumulados = _db.AjustesCostoVenta
                    .Where(a => a.VentaDetalleId == d.VentaDetalleId)
                    .Sum(a => (decimal?)a.Monto) ?? 0m,
            })
            .ToListAsync(ct);

    public Task AddAjustesCostoVentaAsync(
        IReadOnlyCollection<AjusteCostoVenta> ajustes,
        CancellationToken ct)
    {
        if (ajustes.Count > 0)
        {
            _db.AjustesCostoVenta.AddRange(ajustes);
        }

        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<ConsumoLoteCostoRow>> ListConsumosLoteAsync(
        int loteCafeId,
        CancellationToken ct) =>
        await _db.MovimientosInventarioCompraCafe
            .AsNoTracking()
            .Where(m => m.LoteCafeId == loteCafeId &&
                        m.TipoMovimiento == TipoMovimientoInventarioCompraCafe.ConsumoLote &&
                        m.ConsumoVigente)
            .OrderBy(m => m.FechaMovimiento)
            .ThenBy(m => m.MovimientoInventarioCompraCafeId)
            .Select(m => new ConsumoLoteCostoRow
            {
                MovimientoInventarioCompraCafeId = m.MovimientoInventarioCompraCafeId,
                CompraCafeId = m.CompraCafeId,
                NumeroCompra = m.CompraCafe!.NumeroCompra,
                FechaCompra = m.CompraCafe!.FechaCompra,
                LoteCafeId = m.LoteCafeId!.Value,
                PesoConsumidoKg = m.PesoKg,
                TotalPagar = m.CompraCafe!.TotalPagar,
                PesoInicialKg = m.CompraCafe!.PesoInicialKg,
                PesoFinalKg = m.CompraCafe!.Secados
                    .Select(s => (decimal?)s.PesoFinalKg)
                    .FirstOrDefault() ?? 0m,
                SecadoCompleto = m.CompraCafe!.Secados
                    .Any(s => s.Completo && s.PesoFinalKg > 0m),
                FechaMovimiento = m.FechaMovimiento,
            })
            .ToListAsync(ct);

    public async Task<IReadOnlyList<IngresoProduccionCostoRow>> ListIngresosProduccionInicialAsync(
        int loteCafeId,
        CancellationToken ct)
    {
        var movimientos = await _db.MovimientosLoteCafe
            .AsNoTracking()
            .Where(m => m.LoteCafeExistencia!.LoteCafeId == loteCafeId &&
                        m.OrigenMovimiento == OrigenMovimientoLoteCafe.ProduccionInicial)
            .Select(m => new
            {
                m.LoteCafeExistenciaId,
                m.LoteCafeExistencia!.PresentacionCafeId,
                m.LoteCafeExistencia.PresentacionCafe!.Codigo,
                m.LoteCafeExistencia.PresentacionCafe.Nombre,
                m.LoteCafeExistencia.TipoCafeId,
                m.CantidadPaquetes,
                m.LoteCafeExistencia.PesoUnitarioGramos,
                m.PesoNetoKg,
            })
            .ToListAsync(ct);

        return movimientos
            .GroupBy(m => new
            {
                m.LoteCafeExistenciaId,
                m.PresentacionCafeId,
                m.Codigo,
                m.Nombre,
                m.TipoCafeId,
                m.PesoUnitarioGramos,
            })
            .Select(g => new IngresoProduccionCostoRow
            {
                LoteCafeExistenciaId = g.Key.LoteCafeExistenciaId,
                PresentacionCafeId = g.Key.PresentacionCafeId,
                PresentacionCodigo = g.Key.Codigo,
                PresentacionNombre = g.Key.Nombre,
                TipoCafeId = g.Key.TipoCafeId,
                CantidadPaquetes = g.Sum(x => x.CantidadPaquetes),
                PesoUnitarioGramos = g.Key.PesoUnitarioGramos,
                PesoNetoKg = g.Sum(x => x.PesoNetoKg),
            })
            .OrderBy(x => x.PresentacionCodigo)
            .ThenBy(x => x.TipoCafeId)
            .ToArray();
    }

    public async Task<IReadOnlyList<ProduccionNetaCostoRow>> ListProduccionNetaCostoAsync(
        int loteCafeId,
        CancellationToken ct)
    {
        var movimientos = await _db.MovimientosLoteCafe
            .AsNoTracking()
            .Where(m => m.LoteCafeExistencia!.LoteCafeId == loteCafeId &&
                        m.OrigenMovimiento != OrigenMovimientoLoteCafe.Venta &&
                        m.OrigenMovimiento != OrigenMovimientoLoteCafe.CancelacionVenta &&
                        m.OrigenMovimiento != OrigenMovimientoLoteCafe.AnulacionVenta &&
                        (m.TipoMovimiento == TipoMovimientoLoteCafe.Ingreso ||
                         m.TipoMovimiento == TipoMovimientoLoteCafe.AjustePositivo ||
                         m.TipoMovimiento == TipoMovimientoLoteCafe.AjusteNegativo))
            .Select(m => new
            {
                m.LoteCafeExistencia!.PresentacionCafeId,
                PresentacionCodigo = m.LoteCafeExistencia.PresentacionCafe!.Codigo,
                PresentacionNombre = m.LoteCafeExistencia.PresentacionCafe.Nombre,
                m.LoteCafeExistencia.TipoCafeId,
                TipoCafeCodigo = m.LoteCafeExistencia.TipoCafe!.Codigo,
                TipoCafeNombre = m.LoteCafeExistencia.TipoCafe.Nombre,
                m.TipoMovimiento,
                m.CantidadPaquetes,
                m.PesoNetoKg,
            })
            .ToListAsync(ct);

        return movimientos
            .GroupBy(m => new
            {
                m.PresentacionCafeId,
                m.PresentacionCodigo,
                m.PresentacionNombre,
                m.TipoCafeId,
                m.TipoCafeCodigo,
                m.TipoCafeNombre,
            })
            .Select(g => new ProduccionNetaCostoRow
            {
                PresentacionCafeId = g.Key.PresentacionCafeId,
                PresentacionCodigo = g.Key.PresentacionCodigo,
                PresentacionNombre = g.Key.PresentacionNombre,
                TipoCafeId = g.Key.TipoCafeId,
                TipoCafeCodigo = g.Key.TipoCafeCodigo,
                TipoCafeNombre = g.Key.TipoCafeNombre,
                CantidadPaquetes = g.Sum(x => EsEntrada(x.TipoMovimiento)
                    ? x.CantidadPaquetes
                    : -x.CantidadPaquetes),
                PesoNetoKg = CosteoReglas.RedondearKg(g.Sum(x =>
                    EsEntrada(x.TipoMovimiento) ? x.PesoNetoKg : -x.PesoNetoKg)),
            })
            .OrderBy(x => x.PresentacionCodigo)
            .ThenBy(x => x.TipoCafeCodigo)
            .ToArray();
    }

    public async Task<IReadOnlyList<ExistenciaCostoRow>> ListExistenciasActualesCostoAsync(
        int loteCafeId,
        CancellationToken ct)
    {
        var existencias = await _db.LotesCafeExistencias
            .AsNoTracking()
            .Where(e => e.LoteCafeId == loteCafeId)
            .Select(e => new
            {
                e.PresentacionCafeId,
                PresentacionCodigo = e.PresentacionCafe!.Codigo,
                PresentacionNombre = e.PresentacionCafe.Nombre,
                e.TipoCafeId,
                TipoCafeCodigo = e.TipoCafe!.Codigo,
                TipoCafeNombre = e.TipoCafe.Nombre,
                e.CantidadPaquetes,
                e.PesoUnitarioGramos,
            })
            .ToListAsync(ct);

        return existencias
            .GroupBy(e => new
            {
                e.PresentacionCafeId,
                e.PresentacionCodigo,
                e.PresentacionNombre,
                e.TipoCafeId,
                e.TipoCafeCodigo,
                e.TipoCafeNombre,
                e.PesoUnitarioGramos,
            })
            .Select(g => new ExistenciaCostoRow
            {
                PresentacionCafeId = g.Key.PresentacionCafeId,
                PresentacionCodigo = g.Key.PresentacionCodigo,
                PresentacionNombre = g.Key.PresentacionNombre,
                TipoCafeId = g.Key.TipoCafeId,
                TipoCafeCodigo = g.Key.TipoCafeCodigo,
                TipoCafeNombre = g.Key.TipoCafeNombre,
                CantidadPaquetes = g.Sum(x => x.CantidadPaquetes),
                PesoNetoKg = CosteoReglas.RedondearKg(g.Sum(x =>
                    (decimal)x.CantidadPaquetes * x.PesoUnitarioGramos / 1000m)),
            })
            .OrderBy(x => x.PresentacionCodigo)
            .ThenBy(x => x.TipoCafeCodigo)
            .ToArray();
    }

    public Task<bool> LoteTieneVentasAsync(int loteCafeId, CancellationToken ct) =>
        _db.MovimientosLoteCafe.AnyAsync(
            m => m.LoteCafeExistencia!.LoteCafeId == loteCafeId &&
                 m.OrigenMovimiento == OrigenMovimientoLoteCafe.Venta,
            ct);

    public Task<bool> LoteTieneVentasActivasAsync(
        int loteCafeId,
        CancellationToken ct) =>
        _db.VentaDetalles.AnyAsync(
            d => d.LoteCafeId == loteCafeId &&
                 d.Venta != null &&
                 d.Venta.Estado == EstadoVenta.Registrada,
            ct);

    public Task<bool> TieneMovimientosNoProduccionInicialAsync(
        int loteCafeId,
        CancellationToken ct) =>
        _db.MovimientosLoteCafe.AnyAsync(
            m => m.LoteCafeExistencia!.LoteCafeId == loteCafeId &&
                 m.OrigenMovimiento != OrigenMovimientoLoteCafe.ProduccionInicial,
            ct);

    public Task<bool> TieneMovimientosBloqueantesAsync(
        int loteCafeId,
        CancellationToken ct) =>
        _db.MovimientosLoteCafe.AnyAsync(
            m => m.LoteCafeExistencia!.LoteCafeId == loteCafeId &&
                 m.OrigenMovimiento != OrigenMovimientoLoteCafe.ProduccionInicial &&
                 m.OrigenMovimiento != OrigenMovimientoLoteCafe.Venta &&
                 m.OrigenMovimiento != OrigenMovimientoLoteCafe.CancelacionVenta &&
                 m.OrigenMovimiento != OrigenMovimientoLoteCafe.AnulacionVenta,
            ct);

    public async Task<decimal> ObtenerIngresosVendidosLoteAsync(
        int loteCafeId,
        CancellationToken ct)
    {
        var movimientos = await _db.MovimientosLoteCafe
            .AsNoTracking()
            .Where(m => m.LoteCafeExistencia!.LoteCafeId == loteCafeId &&
                        m.OrigenMovimiento == OrigenMovimientoLoteCafe.Venta)
            .Select(m => new
            {
                m.Referencia,
                m.CantidadPaquetes,
                m.LoteCafeExistencia!.PresentacionCafeId,
                m.LoteCafeExistencia.TipoCafeId,
            })
            .ToListAsync(ct);

        if (movimientos.Count == 0)
        {
            return 0m;
        }

        var numerosVenta = movimientos
            .Select(m => ParseNumeroVenta(m.Referencia))
            .Where(n => n.HasValue)
            .Select(n => n!.Value)
            .Distinct()
            .ToArray();

        if (numerosVenta.Length == 0)
        {
            return 0m;
        }

        var ventas = await _db.Ventas
            .AsNoTracking()
            .Include(v => v.Detalles)
            .Where(v => numerosVenta.Contains(v.NumeroVenta) &&
                        v.Estado == EstadoVenta.Registrada)
            .ToListAsync(ct);

        decimal total = 0m;
        foreach (var movimiento in movimientos)
        {
            var numeroVenta = ParseNumeroVenta(movimiento.Referencia);
            if (numeroVenta is null)
            {
                continue;
            }

            var venta = ventas.FirstOrDefault(v => v.NumeroVenta == numeroVenta.Value);
            var detalle = venta?.Detalles.FirstOrDefault(d =>
                d.PresentacionCafeId == movimiento.PresentacionCafeId &&
                d.TipoCafeId == movimiento.TipoCafeId);

            if (detalle is null || detalle.EsObsequio)
            {
                continue;
            }

            total += movimiento.CantidadPaquetes * detalle.PrecioUnitario;
        }

        return total;
    }

    private static bool EsEntrada(TipoMovimientoLoteCafe tipo) =>
        tipo is TipoMovimientoLoteCafe.Ingreso or TipoMovimientoLoteCafe.AjustePositivo;

    private static int? ParseNumeroVenta(string? referencia)
    {
        const string prefix = "VENTA-";
        if (referencia is null ||
            !referencia.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return int.TryParse(referencia[prefix.Length..], out var numero)
            ? numero
            : null;
    }
}
