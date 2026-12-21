using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Abstractions.Persistence;

public interface ICompraCafeRepository
{
    Task<IReadOnlyList<CompraCafe>> ListAsync(
        CompraCafeFiltro? filtro,
        CancellationToken ct);

    /// <summary>
    /// Carga la compra con caficultor, tipo, variedad, incentivos, etapas de
    /// secado, inventario de materia prima, movimientos y eventos.
    /// </summary>
    Task<CompraCafe?> FindAsync(int compraCafeId, CancellationToken ct);

    Task<int> GetNextNumeroAsync(CancellationToken ct);

    Task AddAsync(CompraCafe compraCafe, CancellationToken ct);

    /// <summary>
    /// Bloquea la fila de la compra dentro de la transacción actual para
    /// serializar la validación y eliminación frente a secados o consumos
    /// concurrentes. En proveedores sin bloqueo real es una operación no-op.
    /// </summary>
    Task LockCompraAsync(int compraCafeId, CancellationToken ct);

    /// <summary>
    /// Indica si algún costo de lote referencia un movimiento de inventario de
    /// esta compra.
    /// </summary>
    Task<bool> TieneCostosLoteAsync(int compraCafeId, CancellationToken ct);

    void Remove(CompraCafe compraCafe);
}
