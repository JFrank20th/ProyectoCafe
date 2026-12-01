using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Domain.Rules;

namespace ProyectoCafe.Application.Services;

public sealed class InventarioCompraCafeService(
    IInventarioCompraCafeRepository inventarios)
{
    private readonly IInventarioCompraCafeRepository _inventarios = inventarios;

    public async Task<IReadOnlyList<InventarioCompraCafeResumenDto>> GetInventarioAsync(
        InventarioCompraCafeFiltro? filtro,
        CancellationToken ct)
    {
        var list = await _inventarios.ListAsync(filtro, ct);
        var mapped = list
            .Select(x => ComprasCafeMapping.MapInventario(
                x.CompraCafe ?? throw new InvalidOperationException(
                    "El inventario de la compra no tiene la compra cargada.")))
            .AsEnumerable();

        if (filtro?.Estado is int estado)
        {
            mapped = mapped.Where(x => (int)x.Estado == estado);
        }

        if (filtro?.SoloDisponibles == true)
        {
            mapped = mapped.Where(x =>
                x.PesoDisponibleKg > InventarioCompraCafeReglas.ToleranciaKg);
        }

        return mapped.ToArray();
    }

    public async Task<OperationResult<InventarioCompraCafeDetalleDto>> GetDetalleAsync(
        int compraCafeId,
        CancellationToken ct)
    {
        var inventario = await _inventarios.FindByCompraIdAsync(compraCafeId, ct);
        return inventario is null
            ? OperationResult<InventarioCompraCafeDetalleDto>.NotFound()
            : OperationResult<InventarioCompraCafeDetalleDto>.Success(
                ComprasCafeMapping.MapInventarioDetalle(inventario));
    }

    public async Task<OperationResult<IReadOnlyList<MovimientoInventarioCompraCafeDto>>>
        GetMovimientosAsync(int compraCafeId, CancellationToken ct)
    {
        var inventario = await _inventarios.FindByCompraIdAsync(compraCafeId, ct);
        if (inventario is null || inventario.CompraCafe is null)
        {
            return OperationResult<IReadOnlyList<MovimientoInventarioCompraCafeDto>>
                .NotFound();
        }

        var movimientos = await _inventarios.ListMovimientosAsync(compraCafeId, ct);
        var mapped = movimientos
            .Select(ComprasCafeMapping.MapMovimiento)
            .ToArray();

        return OperationResult<IReadOnlyList<MovimientoInventarioCompraCafeDto>>
            .Success(mapped);
    }
}
