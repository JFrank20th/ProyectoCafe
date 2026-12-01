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
}
