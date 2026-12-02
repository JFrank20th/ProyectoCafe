using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Services;

/// <summary>
/// Catálogo de vendedores. Un vendedor con ventas no se elimina: pasa a
/// inactivo para conservar la trazabilidad de las comisiones.
/// </summary>
public sealed class VendedorService(
    IVendedorRepository vendedores,
    IReglaComisionRepository reglas,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    private readonly IVendedorRepository _vendedores = vendedores;
    private readonly IReglaComisionRepository _reglas = reglas;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<IReadOnlyList<VendedorDto>> GetVendedoresAsync(CancellationToken ct)
    {
        var list = await _vendedores.ListAsync(ct);
        return list.Select(Map).ToArray();
    }

    public async Task<OperationResult<VendedorDto>> GetVendedorAsync(
        int vendedorId,
        CancellationToken ct)
    {
        var vendedor = await _vendedores.FindAsync(vendedorId, ct);
        return vendedor is null
            ? OperationResult<VendedorDto>.NotFound()
            : OperationResult<VendedorDto>.Success(Map(vendedor));
    }

    public async Task<OperationResult<int>> CreateVendedorAsync(
        UpsertVendedorRequest request,
        CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        if (!TryNormalize(request, out var data, out var errors))
        {
            return OperationResult<int>.Validation(errors);
        }

        if (await _vendedores.NombreExistsAsync(data.Nombre, null, ct))
        {
            return OperationResult<int>.Validation(Error(
                nameof(UpsertVendedorRequest.Nombre),
                "Ya existe un vendedor con ese nombre."));
        }

        if (data.ReglaComisionId is { } reglaComisionId)
        {
            var regla = await _reglas.FindAsync(reglaComisionId, ct);
            if (regla is null || regla.Estado != EstadoCatalogoCafe.Activo)
            {
                return OperationResult<int>.Validation(Error(
                    nameof(UpsertVendedorRequest.ReglaComisionId),
                    "La regla de comisión no existe o no está activa."));
            }
        }

        var vendedor = new Vendedor
        {
            Nombre = data.Nombre,
            Documento = data.Documento,
            UsuarioId = data.UsuarioId,
            ReglaComisionId = data.ReglaComisionId,
            Estado = data.Estado ?? EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };

        try
        {
            await _vendedores.AddAsync(vendedor, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            return OperationResult<int>.Success(vendedor.VendedorId);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<int>.Conflict();
        }
    }

    public async Task<OperationResult> UpdateVendedorAsync(
        int vendedorId,
        UpsertVendedorRequest request,
        CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var vendedor = await _vendedores.FindAsync(vendedorId, ct);
        if (vendedor is null)
        {
            return OperationResult.NotFound();
        }

        if (!TryNormalize(request, out var data, out var errors))
        {
            return OperationResult.Validation(errors);
        }

        if (await _vendedores.NombreExistsAsync(data.Nombre, vendedorId, ct))
        {
            return OperationResult.Validation(Error(
                nameof(UpsertVendedorRequest.Nombre),
                "Ya existe un vendedor con ese nombre."));
        }

        if (data.ReglaComisionId is { } reglaComisionId)
        {
            var regla = await _reglas.FindAsync(reglaComisionId, ct);
            if (regla is null || regla.Estado != EstadoCatalogoCafe.Activo)
            {
                return OperationResult.Validation(Error(
                    nameof(UpsertVendedorRequest.ReglaComisionId),
                    "La regla de comisión no existe o no está activa."));
            }
        }

        vendedor.Nombre = data.Nombre;
        vendedor.Documento = data.Documento;
        vendedor.UsuarioId = data.UsuarioId;
        vendedor.ReglaComisionId = data.ReglaComisionId;
        if (data.Estado is { } estado)
        {
            vendedor.Estado = estado;
        }

        vendedor.ActualizadoEn = now;

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
            return OperationResult.Success();
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult.Conflict();
        }
    }

    public async Task<OperationResult> DeleteVendedorAsync(
        int vendedorId,
        CancellationToken ct)
    {
        var vendedor = await _vendedores.FindAsync(vendedorId, ct);
        if (vendedor is null)
        {
            return OperationResult.NotFound();
        }

        // No se elimina un vendedor con ventas: se desactiva para no romper el
        // histórico de comisiones.
        vendedor.Estado = await _vendedores.TieneVentasAsync(vendedorId, ct)
            ? EstadoCatalogoCafe.Inactivo
            : EstadoCatalogoCafe.Eliminado;
        vendedor.ActualizadoEn = _timeProvider.GetUtcNow().UtcDateTime;

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
            return OperationResult.Success();
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult.Conflict();
        }
    }

    private static bool TryNormalize(
        UpsertVendedorRequest request,
        out VendedorNormalizado data,
        out Dictionary<string, string[]> errors)
    {
        data = new VendedorNormalizado();
        errors = new Dictionary<string, string[]>();

        var nombre = (request.Nombre ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(nombre))
        {
            AddError(errors, nameof(UpsertVendedorRequest.Nombre), "El nombre es requerido.");
        }
        else if (nombre.Length > 150)
        {
            AddError(errors, nameof(UpsertVendedorRequest.Nombre), "El nombre no puede exceder 150 caracteres.");
        }
        else
        {
            data.Nombre = nombre;
        }

        var documento = NormalizeOptional(request.Documento);
        if (documento is { Length: > 30 })
        {
            AddError(errors, nameof(UpsertVendedorRequest.Documento), "El documento no puede exceder 30 caracteres.");
        }
        else
        {
            data.Documento = documento;
        }

        if (request.UsuarioId is <= 0)
        {
            AddError(errors, nameof(UpsertVendedorRequest.UsuarioId), "El usuario no es válido.");
        }
        else
        {
            data.UsuarioId = request.UsuarioId;
        }

        if (request.ReglaComisionId is <= 0)
        {
            AddError(errors, nameof(UpsertVendedorRequest.ReglaComisionId), "La regla de comisión no es válida.");
        }
        else
        {
            data.ReglaComisionId = request.ReglaComisionId;
        }

        if (request.Estado is { } estado)
        {
            if (!Enum.IsDefined(estado))
            {
                AddError(errors, nameof(UpsertVendedorRequest.Estado), "El estado no es válido.");
            }
            else if (estado == EstadoCatalogoCafe.Eliminado)
            {
                AddError(errors, nameof(UpsertVendedorRequest.Estado), "Use la operación de eliminación para retirar el vendedor.");
            }
            else
            {
                data.Estado = estado;
            }
        }

        return errors.Count == 0;
    }

    private static string? NormalizeOptional(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        return normalized.Length == 0 ? null : normalized;
    }

    private static VendedorDto Map(Vendedor vendedor) =>
        new()
        {
            VendedorId = vendedor.VendedorId,
            Nombre = vendedor.Nombre,
            Documento = vendedor.Documento,
            UsuarioId = vendedor.UsuarioId,
            ReglaComisionId = vendedor.ReglaComisionId,
            ReglaComisionNombre = vendedor.ReglaComision?.Nombre,
            Estado = vendedor.Estado,
            CreadoEn = vendedor.CreadoEn,
            ActualizadoEn = vendedor.ActualizadoEn,
        };

    private static Dictionary<string, string[]> Error(string key, string message) =>
        new() { [key] = [message] };

    private static void AddError(Dictionary<string, string[]> errors, string key, string message)
    {
        if (errors.TryGetValue(key, out var current))
        {
            errors[key] = [.. current, message];
            return;
        }

        errors[key] = [message];
    }

    private sealed class VendedorNormalizado
    {
        public string Nombre { get; set; } = string.Empty;
        public string? Documento { get; set; }
        public int? UsuarioId { get; set; }
        public int? ReglaComisionId { get; set; }
        public EstadoCatalogoCafe? Estado { get; set; }
    }
}
