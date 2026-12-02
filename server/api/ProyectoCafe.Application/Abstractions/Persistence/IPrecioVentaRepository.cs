using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Abstractions.Persistence;

public interface IPrecioVentaRepository
{
    Task<IReadOnlyList<PrecioVenta>> ListAsync(CancellationToken ct);

    Task<PrecioVenta?> FindAsync(int precioVentaId, CancellationToken ct);

    /// <summary>
    /// Primera tarifa activa de la presentación. Se usa en la previsualización
    /// cuando el formulario no selecciona una tarifa explícita.
    /// </summary>
    Task<PrecioVenta?> FindActivoByPresentacionAsync(
        int presentacionCafeId,
        CancellationToken ct);

    Task<bool> NombreExistsAsync(
        string nombre,
        int presentacionCafeId,
        int? excludePrecioVentaId,
        CancellationToken ct);

    Task AddAsync(PrecioVenta precioVenta, CancellationToken ct);
}