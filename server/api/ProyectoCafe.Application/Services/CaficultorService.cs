using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Services;

public sealed class CaficultorService(
    ICaficultorRepository caficultores,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    private readonly ICaficultorRepository _caficultores = caficultores;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<IReadOnlyList<CaficultorDto>> GetCaficultoresAsync(CancellationToken ct)
    {
        var list = await _caficultores.ListAsync(ct);
        return list.Select(Map).ToArray();
    }

    public async Task<OperationResult<CaficultorDto>> GetCaficultorAsync(
        int caficultorId,
        CancellationToken ct)
    {
        var caficultor = await _caficultores.FindAsync(caficultorId, ct);
        return caficultor is null
            ? OperationResult<CaficultorDto>.NotFound()
            : OperationResult<CaficultorDto>.Success(Map(caficultor));
    }

    public async Task<OperationResult<int>> CreateCaficultorAsync(
        UpsertCaficultorRequest request,
        CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        if (!TryNormalize(request, out var data, out var errors))
        {
            return OperationResult<int>.Validation(errors);
        }

        if (await _caficultores.NumeroIdentificacionExistsAsync(
                data.NumeroIdentificacion,
                null,
                ct))
        {
            return OperationResult<int>.Validation(Error(
                nameof(UpsertCaficultorRequest.NumeroIdentificacion),
                "Ya existe un caficultor con ese número de identificación."));
        }

        var caficultor = new Caficultor
        {
            TipoIdentificacion = data.TipoIdentificacion,
            NumeroIdentificacion = data.NumeroIdentificacion,
            Nombre = data.Nombre,
            Telefono = data.Telefono,
            Vereda = data.Vereda,
            Finca = data.Finca,
            Observacion = data.Observacion,
            Estado = data.Estado ?? EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };

        try
        {
            await _caficultores.AddAsync(caficultor, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            return OperationResult<int>.Success(caficultor.CaficultorId);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<int>.Conflict();
        }
    }

    public async Task<OperationResult> UpdateCaficultorAsync(
        int caficultorId,
        UpsertCaficultorRequest request,
        CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        if (!TryNormalize(request, out var data, out var errors))
        {
            return OperationResult.Validation(errors);
        }

        var caficultor = await _caficultores.FindAsync(caficultorId, ct);
        if (caficultor is null)
        {
            return OperationResult.NotFound();
        }

        if (await _caficultores.NumeroIdentificacionExistsAsync(
                data.NumeroIdentificacion,
                caficultorId,
                ct))
        {
            return OperationResult.Validation(Error(
                nameof(UpsertCaficultorRequest.NumeroIdentificacion),
                "Ya existe un caficultor con ese número de identificación."));
        }

        caficultor.TipoIdentificacion = data.TipoIdentificacion;
        caficultor.NumeroIdentificacion = data.NumeroIdentificacion;
        caficultor.Nombre = data.Nombre;
        caficultor.Telefono = data.Telefono;
        caficultor.Vereda = data.Vereda;
        caficultor.Finca = data.Finca;
        caficultor.Observacion = data.Observacion;
        if (data.Estado is { } estado)
        {
            caficultor.Estado = estado;
        }
        caficultor.ActualizadoEn = now;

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

    public async Task<OperationResult> DeleteCaficultorAsync(
        int caficultorId,
        CancellationToken ct)
    {
        var caficultor = await _caficultores.FindAsync(caficultorId, ct);
        if (caficultor is null)
        {
            return OperationResult.NotFound();
        }

        caficultor.Estado = EstadoCatalogoCafe.Eliminado;
        caficultor.ActualizadoEn = _timeProvider.GetUtcNow().UtcDateTime;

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
        UpsertCaficultorRequest request,
        out CaficultorNormalizado data,
        out Dictionary<string, string[]> errors)
    {
        data = new CaficultorNormalizado();
        errors = new Dictionary<string, string[]>();

        var tipo = (request.TipoIdentificacion ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(tipo))
        {
            AddError(
                errors,
                nameof(UpsertCaficultorRequest.TipoIdentificacion),
                "El tipo de identificación es requerido.");
        }
        else if (tipo.Length > 10)
        {
            AddError(
                errors,
                nameof(UpsertCaficultorRequest.TipoIdentificacion),
                "El tipo de identificación no puede exceder 10 caracteres.");
        }
        else
        {
            data.TipoIdentificacion = tipo;
        }

        var numero = (request.NumeroIdentificacion ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(numero))
        {
            AddError(
                errors,
                nameof(UpsertCaficultorRequest.NumeroIdentificacion),
                "El número de identificación es requerido.");
        }
        else if (numero.Length > 30)
        {
            AddError(
                errors,
                nameof(UpsertCaficultorRequest.NumeroIdentificacion),
                "El número de identificación no puede exceder 30 caracteres.");
        }
        else
        {
            data.NumeroIdentificacion = numero;
        }

        var nombre = (request.Nombre ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(nombre))
        {
            AddError(
                errors,
                nameof(UpsertCaficultorRequest.Nombre),
                "El nombre del caficultor es requerido.");
        }
        else if (nombre.Length > 150)
        {
            AddError(
                errors,
                nameof(UpsertCaficultorRequest.Nombre),
                "El nombre no puede exceder 150 caracteres.");
        }
        else
        {
            data.Nombre = nombre;
        }

        data.Telefono = ValidateOptional(
            request.Telefono,
            30,
            nameof(UpsertCaficultorRequest.Telefono),
            "El teléfono",
            errors);
        data.Vereda = ValidateOptional(
            request.Vereda,
            120,
            nameof(UpsertCaficultorRequest.Vereda),
            "La vereda",
            errors);
        data.Finca = ValidateOptional(
            request.Finca,
            120,
            nameof(UpsertCaficultorRequest.Finca),
            "La finca",
            errors);
        data.Observacion = ValidateOptional(
            request.Observacion,
            250,
            nameof(UpsertCaficultorRequest.Observacion),
            "La observación",
            errors);

        ValidateEstado(request.Estado, errors, nameof(UpsertCaficultorRequest.Estado));
        data.Estado = request.Estado;

        return errors.Count == 0;
    }

    private static string? ValidateOptional(
        string? value,
        int maxLength,
        string key,
        string label,
        Dictionary<string, string[]> errors)
    {
        var normalized = NormalizeOptional(value);
        if (normalized is { Length: > 0 } && normalized.Length > maxLength)
        {
            AddError(errors, key, $"{label} no puede exceder {maxLength} caracteres.");
            return null;
        }

        return normalized;
    }

    private static void ValidateEstado(
        EstadoCatalogoCafe? estado,
        Dictionary<string, string[]> errors,
        string key)
    {
        if (estado is null)
        {
            return;
        }

        if (!Enum.IsDefined(estado.Value))
        {
            AddError(errors, key, "El estado no es válido.");
            return;
        }

        if (estado == EstadoCatalogoCafe.Eliminado)
        {
            AddError(errors, key, "Use la operación de eliminación para retirar el caficultor.");
        }
    }

    private static string? NormalizeOptional(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        return normalized.Length == 0 ? null : normalized;
    }

    private static CaficultorDto Map(Caficultor caficultor) =>
        new()
        {
            CaficultorId = caficultor.CaficultorId,
            TipoIdentificacion = caficultor.TipoIdentificacion,
            NumeroIdentificacion = caficultor.NumeroIdentificacion,
            Nombre = caficultor.Nombre,
            Telefono = caficultor.Telefono,
            Vereda = caficultor.Vereda,
            Finca = caficultor.Finca,
            Observacion = caficultor.Observacion,
            Estado = caficultor.Estado,
            CreadoEn = caficultor.CreadoEn,
            ActualizadoEn = caficultor.ActualizadoEn,
        };

    private static Dictionary<string, string[]> Error(string key, string message) =>
        new() { [key] = [message] };

    private static void AddError(
        Dictionary<string, string[]> errors,
        string key,
        string message)
    {
        if (errors.TryGetValue(key, out var current))
        {
            errors[key] = [.. current, message];
            return;
        }

        errors[key] = [message];
    }

    private sealed class CaficultorNormalizado
    {
        public string TipoIdentificacion { get; set; } = string.Empty;
        public string NumeroIdentificacion { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string? Vereda { get; set; }
        public string? Finca { get; set; }
        public string? Observacion { get; set; }
        public EstadoCatalogoCafe? Estado { get; set; }
    }
}
