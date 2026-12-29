using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Abstractions.Persistence;

public interface IVentaRepository
{
    Task<IReadOnlyList<Venta>> ListAsync(CancellationToken ct);

    Task<IReadOnlyList<Venta>> ListFilteredAsync(VentaFiltro filtro, CancellationToken ct);

    Task<VentaListadoResultado> ListarVentasAsync(
        VentaFiltro filtro,
        int pagina,
        int tamanoPagina,
        CancellationToken ct);

    Task<VentaResumenClientesResultado> ListarVentasResumenClientesAsync(
        VentaFiltro filtro,
        int pagina,
        int tamanoPagina,
        VentaResumenClientesOrden orden,
        bool descendente,
        CancellationToken ct);

    Task<Venta?> FindAsync(int ventaId, CancellationToken ct);

    Task<Venta?> FindWithPagosAsync(int ventaId, CancellationToken ct);

    Task<int> GetNextNumeroAsync(CancellationToken ct);

    Task AddAsync(Venta venta, CancellationToken ct);
}