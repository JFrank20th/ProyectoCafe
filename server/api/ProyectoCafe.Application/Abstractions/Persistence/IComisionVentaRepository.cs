using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Abstractions.Persistence;

public interface IComisionVentaRepository
{
    Task<IReadOnlyList<ComisionVenta>> ListAsync(
        ComisionVentaFiltro filtro,
        CancellationToken ct);

    Task<ComisionVenta?> FindAsync(int comisionVentaId, CancellationToken ct);

    Task<ComisionVenta?> FindByVentaAsync(int ventaId, CancellationToken ct);

    Task AddAsync(ComisionVenta comision, CancellationToken ct);
}
