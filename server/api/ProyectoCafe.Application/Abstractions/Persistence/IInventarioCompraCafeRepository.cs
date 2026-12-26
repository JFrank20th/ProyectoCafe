using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Abstractions.Persistence;

public interface IInventarioCompraCafeRepository
{
    Task<IReadOnlyList<InventarioCompraCafe>> ListAsync(
        InventarioCompraCafeFiltro? filtro,
        CancellationToken ct);

    /// <summary>
    /// Carga el inventario de una compra con su compra, etapas de secado,
    /// movimientos y eventos. Se usa para consultas y ajustes con seguimiento
    /// de cambios.
    /// </summary>
    Task<InventarioCompraCafe?> FindByCompraIdAsync(
        int compraCafeId,
        CancellationToken ct);

    Task<IReadOnlyList<MovimientoInventarioCompraCafe>> ListMovimientosAsync(
        int compraCafeId,
        CancellationToken ct);

    /// <summary>
    /// Carga los consumos vigentes de un lote junto con la compra y su saldo,
    /// para poder revertirlos al eliminar el lote. Los consumos reemplazados por
    /// una edición se conservan en el historial y no se incluyen.
    /// </summary>
    Task<IReadOnlyList<MovimientoInventarioCompraCafe>> ListConsumosLoteAsync(
        int loteCafeId,
        CancellationToken ct);

    /// <summary>
    /// Carga con seguimiento de cambios los consumos vigentes de un lote junto
    /// con la compra y su inventario, para editarlos y ajustar sus saldos.
    /// </summary>
    Task<IReadOnlyList<MovimientoInventarioCompraCafe>> ListConsumosVigentesLoteForUpdateAsync(
        int loteCafeId,
        CancellationToken ct);

    Task AddMovimientoAsync(
        MovimientoInventarioCompraCafe movimiento,
        CancellationToken ct);

    Task AddMovimientosAsync(
        IReadOnlyCollection<MovimientoInventarioCompraCafe> movimientos,
        CancellationToken ct);

    /// <summary>
    /// Registra la cabecera de auditoría de una edición de consumos. Si la
    /// cabecera incluye detalles en su colección, EF los inserta junto con ella.
    /// </summary>
    Task AddEdicionConsumoLoteAsync(
        EdicionConsumoLote edicion,
        CancellationToken ct);

    Task AddEdicionConsumoLoteDetallesAsync(
        IReadOnlyCollection<EdicionConsumoLoteDetalle> detalles,
        CancellationToken ct);

    Task AddAsync(InventarioCompraCafe inventario, CancellationToken ct);

    /// <summary>
    /// Bloquea la fila de la compra dentro de la transacción actual para
    /// serializar el consumo de materia prima con ediciones, ajustes y
    /// eliminaciones de la compra. En proveedores sin bloqueo real es no-op.
    /// </summary>
    Task LockCompraAsync(int compraCafeId, CancellationToken ct);

    /// <summary>
    /// Devuelve los identificadores de compra consumidos por un lote, sin
    /// bloquear ni cargar el inventario, para adquirir los bloqueos en orden.
    /// </summary>
    Task<IReadOnlyList<int>> ListConsumoCompraIdsLoteAsync(
        int loteCafeId,
        CancellationToken ct);
}
