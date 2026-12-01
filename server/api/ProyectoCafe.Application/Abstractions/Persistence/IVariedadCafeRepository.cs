using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Abstractions.Persistence;

/// <summary>
/// Catálogo de variedades de café. Vive en el esquema de Compras porque es un
/// atributo obligatorio de las compras nuevas y del café tostado.
/// </summary>
public interface IVariedadCafeRepository
{
    Task<IReadOnlyList<VariedadCafe>> ListAsync(CancellationToken ct);

    Task<VariedadCafe?> FindAsync(int variedadCafeId, CancellationToken ct);

    Task<bool> CodigoExistsAsync(
        string codigo,
        int? excludeVariedadCafeId,
        CancellationToken ct);

    Task<bool> NombreExistsAsync(
        string nombre,
        int? excludeVariedadCafeId,
        CancellationToken ct);

    Task AddAsync(VariedadCafe variedadCafe, CancellationToken ct);
}
