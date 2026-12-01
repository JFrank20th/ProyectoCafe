using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;

namespace ProyectoCafe.Application.Services;

public sealed class CompraCafeCatalogoService(
    ITipoCompraCafeRepository tiposCompra,
    IVariedadCafeRepository variedades,
    IIncentivoCompraCafeRepository incentivos,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    private readonly ITipoCompraCafeRepository _tiposCompra = tiposCompra;
    private readonly IVariedadCafeRepository _variedades = variedades;
    private readonly IIncentivoCompraCafeRepository _incentivos = incentivos;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<IReadOnlyList<TipoCompraCafeDto>> GetTiposAsync(CancellationToken ct)
    {
        var list = await _tiposCompra.ListAsync(ct);
        return list.Select(MapTipo).ToArray();
    }

    public async Task<OperationResult<TipoCompraCafeDto>> GetTipoAsync(
        int tipoCompraCafeId,
        CancellationToken ct)
    {
        var tipo = await _tiposCompra.FindAsync(tipoCompraCafeId, ct);
        return tipo is null
            ? OperationResult<TipoCompraCafeDto>.NotFound()
            : OperationResult<TipoCompraCafeDto>.Success(MapTipo(tipo));
    }

    public async Task<OperationResult<int>> CreateTipoAsync(
        UpsertTipoCompraCafeRequest request,
        CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        if (!TryNormalizeTipo(request, out var data, out var errors))
        {
            return OperationResult<int>.Validation(errors);
        }

        if (await _tiposCompra.CodigoExistsAsync(data.Codigo, null, ct))
        {
            return OperationResult<int>.Validation(Error(
                nameof(UpsertTipoCompraCafeRequest.Codigo),
                "Ya existe un tipo de compra con ese código."));
        }

        if (await _tiposCompra.NombreExistsAsync(data.Nombre, null, ct))
        {
            return OperationResult<int>.Validation(Error(
                nameof(UpsertTipoCompraCafeRequest.Nombre),
                "Ya existe un tipo de compra con ese nombre."));
        }

        var tipo = new TipoCompraCafe
        {
            Codigo = data.Codigo,
            Nombre = data.Nombre,
            RequiereSecado = data.RequiereSecado,
            PorcentajePrecioCarga = data.PorcentajePrecioCarga,
            ValorAdicionalPorKg = data.ValorAdicionalPorKg,
            Estado = data.Estado ?? EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };

        try
        {
            await _tiposCompra.AddAsync(tipo, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            return OperationResult<int>.Success(tipo.TipoCompraCafeId);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<int>.Conflict();
        }
    }

    public async Task<OperationResult> UpdateTipoAsync(
        int tipoCompraCafeId,
        UpsertTipoCompraCafeRequest request,
        CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        if (!TryNormalizeTipo(request, out var data, out var errors))
        {
            return OperationResult.Validation(errors);
        }

        var tipo = await _tiposCompra.FindAsync(tipoCompraCafeId, ct);
        if (tipo is null)
        {
            return OperationResult.NotFound();
        }

        if (await _tiposCompra.CodigoExistsAsync(data.Codigo, tipoCompraCafeId, ct))
        {
            return OperationResult.Validation(Error(
                nameof(UpsertTipoCompraCafeRequest.Codigo),
                "Ya existe un tipo de compra con ese código."));
        }

        if (await _tiposCompra.NombreExistsAsync(data.Nombre, tipoCompraCafeId, ct))
        {
            return OperationResult.Validation(Error(
                nameof(UpsertTipoCompraCafeRequest.Nombre),
                "Ya existe un tipo de compra con ese nombre."));
        }

        tipo.Codigo = data.Codigo;
        tipo.Nombre = data.Nombre;
        tipo.RequiereSecado = data.RequiereSecado;
        tipo.PorcentajePrecioCarga = data.PorcentajePrecioCarga;
        tipo.ValorAdicionalPorKg = data.ValorAdicionalPorKg;
        if (data.Estado is { } estado)
        {
            tipo.Estado = estado;
        }
        tipo.ActualizadoEn = now;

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

    public async Task<OperationResult> DeleteTipoAsync(
        int tipoCompraCafeId,
        CancellationToken ct)
    {
        var tipo = await _tiposCompra.FindAsync(tipoCompraCafeId, ct);
        if (tipo is null)
        {
            return OperationResult.NotFound();
        }

        tipo.Estado = EstadoCatalogoCafe.Eliminado;
        tipo.ActualizadoEn = _timeProvider.GetUtcNow().UtcDateTime;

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

    public async Task<IReadOnlyList<VariedadCafeDto>> GetVariedadesAsync(CancellationToken ct)
    {
        var list = await _variedades.ListAsync(ct);
        return list.Select(MapVariedad).ToArray();
    }

    public async Task<OperationResult<VariedadCafeDto>> GetVariedadAsync(
        int variedadCafeId,
        CancellationToken ct)
    {
        var variedad = await _variedades.FindAsync(variedadCafeId, ct);
        return variedad is null
            ? OperationResult<VariedadCafeDto>.NotFound()
            : OperationResult<VariedadCafeDto>.Success(MapVariedad(variedad));
    }

    public async Task<OperationResult<int>> CreateVariedadAsync(
        UpsertVariedadCafeRequest request,
        CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        if (!TryNormalizeVariedad(request, out var data, out var errors))
        {
            return OperationResult<int>.Validation(errors);
        }

        if (await _variedades.CodigoExistsAsync(data.Codigo, null, ct))
        {
            return OperationResult<int>.Validation(Error(
                nameof(UpsertVariedadCafeRequest.Codigo),
                "Ya existe una variedad con ese código."));
        }

        if (await _variedades.NombreExistsAsync(data.Nombre, null, ct))
        {
            return OperationResult<int>.Validation(Error(
                nameof(UpsertVariedadCafeRequest.Nombre),
                "Ya existe una variedad con ese nombre."));
        }

        var variedad = new VariedadCafe
        {
            Codigo = data.Codigo,
            Nombre = data.Nombre,
            Estado = data.Estado ?? EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };

        try
        {
            await _variedades.AddAsync(variedad, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            return OperationResult<int>.Success(variedad.VariedadCafeId);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<int>.Conflict();
        }
    }

    public async Task<OperationResult> UpdateVariedadAsync(
        int variedadCafeId,
        UpsertVariedadCafeRequest request,
        CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        if (!TryNormalizeVariedad(request, out var data, out var errors))
        {
            return OperationResult.Validation(errors);
        }

        var variedad = await _variedades.FindAsync(variedadCafeId, ct);
        if (variedad is null)
        {
            return OperationResult.NotFound();
        }

        if (await _variedades.CodigoExistsAsync(data.Codigo, variedadCafeId, ct))
        {
            return OperationResult.Validation(Error(
                nameof(UpsertVariedadCafeRequest.Codigo),
                "Ya existe una variedad con ese código."));
        }

        if (await _variedades.NombreExistsAsync(data.Nombre, variedadCafeId, ct))
        {
            return OperationResult.Validation(Error(
                nameof(UpsertVariedadCafeRequest.Nombre),
                "Ya existe una variedad con ese nombre."));
        }

        variedad.Codigo = data.Codigo;
        variedad.Nombre = data.Nombre;
        if (data.Estado is { } estado)
        {
            variedad.Estado = estado;
        }
        variedad.ActualizadoEn = now;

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

    public async Task<OperationResult> DeleteVariedadAsync(
        int variedadCafeId,
        CancellationToken ct)
    {
        var variedad = await _variedades.FindAsync(variedadCafeId, ct);
        if (variedad is null)
        {
            return OperationResult.NotFound();
        }

        variedad.Estado = EstadoCatalogoCafe.Eliminado;
        variedad.ActualizadoEn = _timeProvider.GetUtcNow().UtcDateTime;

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

    public async Task<IReadOnlyList<IncentivoCompraCafeDto>> GetIncentivosAsync(
        CancellationToken ct)
    {
        var list = await _incentivos.ListAsync(ct);
        return list.Select(MapIncentivo).ToArray();
    }

    public async Task<OperationResult<IncentivoCompraCafeDto>> GetIncentivoAsync(
        int incentivoCompraCafeId,
        CancellationToken ct)
    {
        var incentivo = await _incentivos.FindAsync(incentivoCompraCafeId, ct);
        return incentivo is null
            ? OperationResult<IncentivoCompraCafeDto>.NotFound()
            : OperationResult<IncentivoCompraCafeDto>.Success(MapIncentivo(incentivo));
    }

    public async Task<OperationResult<int>> CreateIncentivoAsync(
        UpsertIncentivoCompraCafeRequest request,
        CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        if (!TryNormalizeIncentivo(request, out var data, out var errors))
        {
            return OperationResult<int>.Validation(errors);
        }

        if (await _incentivos.CodigoExistsAsync(data.Codigo, null, ct))
        {
            return OperationResult<int>.Validation(Error(
                nameof(UpsertIncentivoCompraCafeRequest.Codigo),
                "Ya existe un incentivo con ese código."));
        }

        if (await _incentivos.NombreExistsAsync(data.Nombre, null, ct))
        {
            return OperationResult<int>.Validation(Error(
                nameof(UpsertIncentivoCompraCafeRequest.Nombre),
                "Ya existe un incentivo con ese nombre."));
        }

        var incentivo = new IncentivoCompraCafe
        {
            Codigo = data.Codigo,
            Nombre = data.Nombre,
            Modalidad = data.Modalidad,
            Valor = data.Valor,
            Estado = data.Estado ?? EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };

        try
        {
            await _incentivos.AddAsync(incentivo, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            return OperationResult<int>.Success(incentivo.IncentivoCompraCafeId);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<int>.Conflict();
        }
    }

    public async Task<OperationResult> UpdateIncentivoAsync(
        int incentivoCompraCafeId,
        UpsertIncentivoCompraCafeRequest request,
        CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        if (!TryNormalizeIncentivo(request, out var data, out var errors))
        {
            return OperationResult.Validation(errors);
        }

        var incentivo = await _incentivos.FindAsync(incentivoCompraCafeId, ct);
        if (incentivo is null)
        {
            return OperationResult.NotFound();
        }

        if (await _incentivos.CodigoExistsAsync(data.Codigo, incentivoCompraCafeId, ct))
        {
            return OperationResult.Validation(Error(
                nameof(UpsertIncentivoCompraCafeRequest.Codigo),
                "Ya existe un incentivo con ese código."));
        }

        if (await _incentivos.NombreExistsAsync(data.Nombre, incentivoCompraCafeId, ct))
        {
            return OperationResult.Validation(Error(
                nameof(UpsertIncentivoCompraCafeRequest.Nombre),
                "Ya existe un incentivo con ese nombre."));
        }

        incentivo.Codigo = data.Codigo;
        incentivo.Nombre = data.Nombre;
        incentivo.Modalidad = data.Modalidad;
        incentivo.Valor = data.Valor;
        if (data.Estado is { } estado)
        {
            incentivo.Estado = estado;
        }
        incentivo.ActualizadoEn = now;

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

    public async Task<OperationResult> DeleteIncentivoAsync(
        int incentivoCompraCafeId,
        CancellationToken ct)
    {
        var incentivo = await _incentivos.FindAsync(incentivoCompraCafeId, ct);
        if (incentivo is null)
        {
            return OperationResult.NotFound();
        }

        incentivo.Estado = EstadoCatalogoCafe.Eliminado;
        incentivo.ActualizadoEn = _timeProvider.GetUtcNow().UtcDateTime;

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

    private static bool TryNormalizeTipo(
        UpsertTipoCompraCafeRequest request,
        out TipoNormalizado data,
        out Dictionary<string, string[]> errors)
    {
        data = new TipoNormalizado();
        errors = new Dictionary<string, string[]>();

        var codigo = NormalizeCode(request.Codigo);
        if (string.IsNullOrWhiteSpace(codigo))
        {
            AddError(
                errors,
                nameof(UpsertTipoCompraCafeRequest.Codigo),
                "El código del tipo de compra es requerido.");
        }
        else if (codigo.Length > 20)
        {
            AddError(
                errors,
                nameof(UpsertTipoCompraCafeRequest.Codigo),
                "El código no puede exceder 20 caracteres.");
        }
        else
        {
            data.Codigo = codigo;
        }

        var nombre = NormalizeOptionalText(request.Nombre);
        if (string.IsNullOrWhiteSpace(nombre))
        {
            AddError(
                errors,
                nameof(UpsertTipoCompraCafeRequest.Nombre),
                "El nombre del tipo de compra es requerido.");
        }
        else if (nombre.Length > 80)
        {
            AddError(
                errors,
                nameof(UpsertTipoCompraCafeRequest.Nombre),
                "El nombre no puede exceder 80 caracteres.");
        }
        else
        {
            data.Nombre = nombre;
        }

        data.RequiereSecado = request.RequiereSecado;
        ValidateEstado(request.Estado, errors, nameof(UpsertTipoCompraCafeRequest.Estado));
        data.Estado = request.Estado;

        if (request.PorcentajePrecioCarga is null)
        {
            AddError(
                errors,
                nameof(UpsertTipoCompraCafeRequest.PorcentajePrecioCarga),
                "El porcentaje sobre el precio de la carga es requerido.");
        }
        else if (request.PorcentajePrecioCarga <= 0)
        {
            AddError(
                errors,
                nameof(UpsertTipoCompraCafeRequest.PorcentajePrecioCarga),
                "El porcentaje sobre el precio de la carga debe ser mayor que cero.");
        }
        else if (request.PorcentajePrecioCarga > 100)
        {
            AddError(
                errors,
                nameof(UpsertTipoCompraCafeRequest.PorcentajePrecioCarga),
                "El porcentaje sobre el precio de la carga no puede exceder 100.");
        }
        else if (CompraCafeReglas.RedondearPorcentaje(request.PorcentajePrecioCarga.Value) !=
                 request.PorcentajePrecioCarga)
        {
            AddError(
                errors,
                nameof(UpsertTipoCompraCafeRequest.PorcentajePrecioCarga),
                "El porcentaje sobre el precio de la carga no puede tener más de 4 decimales.");
        }
        else
        {
            data.PorcentajePrecioCarga = request.PorcentajePrecioCarga.Value;
        }

        if (request.ValorAdicionalPorKg is null)
        {
            AddError(
                errors,
                nameof(UpsertTipoCompraCafeRequest.ValorAdicionalPorKg),
                "El valor adicional por kg es requerido.");
        }
        else if (request.ValorAdicionalPorKg < 0)
        {
            AddError(
                errors,
                nameof(UpsertTipoCompraCafeRequest.ValorAdicionalPorKg),
                "El valor adicional por kg debe ser mayor o igual a cero.");
        }
        else if (Math.Round(
                     request.ValorAdicionalPorKg.Value,
                     4,
                     MidpointRounding.AwayFromZero) != request.ValorAdicionalPorKg)
        {
            AddError(
                errors,
                nameof(UpsertTipoCompraCafeRequest.ValorAdicionalPorKg),
                "El valor adicional por kg no puede tener más de 4 decimales.");
        }
        else
        {
            data.ValorAdicionalPorKg = request.ValorAdicionalPorKg.Value;
        }

        return errors.Count == 0;
    }

    private static bool TryNormalizeVariedad(
        UpsertVariedadCafeRequest request,
        out VariedadNormalizada data,
        out Dictionary<string, string[]> errors)
    {
        data = new VariedadNormalizada();
        errors = new Dictionary<string, string[]>();

        var codigo = NormalizeCode(request.Codigo);
        if (string.IsNullOrWhiteSpace(codigo))
        {
            AddError(
                errors,
                nameof(UpsertVariedadCafeRequest.Codigo),
                "El código de la variedad es requerido.");
        }
        else if (codigo.Length > 20)
        {
            AddError(
                errors,
                nameof(UpsertVariedadCafeRequest.Codigo),
                "El código no puede exceder 20 caracteres.");
        }
        else
        {
            data.Codigo = codigo;
        }

        var nombre = NormalizeOptionalText(request.Nombre);
        if (string.IsNullOrWhiteSpace(nombre))
        {
            AddError(
                errors,
                nameof(UpsertVariedadCafeRequest.Nombre),
                "El nombre de la variedad es requerido.");
        }
        else if (nombre.Length > 80)
        {
            AddError(
                errors,
                nameof(UpsertVariedadCafeRequest.Nombre),
                "El nombre no puede exceder 80 caracteres.");
        }
        else
        {
            data.Nombre = nombre;
        }

        ValidateEstado(request.Estado, errors, nameof(UpsertVariedadCafeRequest.Estado));
        data.Estado = request.Estado;

        return errors.Count == 0;
    }

    private static bool TryNormalizeIncentivo(
        UpsertIncentivoCompraCafeRequest request,
        out IncentivoNormalizado data,
        out Dictionary<string, string[]> errors)
    {
        data = new IncentivoNormalizado();
        errors = new Dictionary<string, string[]>();

        var codigo = NormalizeCode(request.Codigo);
        if (string.IsNullOrWhiteSpace(codigo))
        {
            AddError(
                errors,
                nameof(UpsertIncentivoCompraCafeRequest.Codigo),
                "El código del incentivo es requerido.");
        }
        else if (codigo.Length > 20)
        {
            AddError(
                errors,
                nameof(UpsertIncentivoCompraCafeRequest.Codigo),
                "El código no puede exceder 20 caracteres.");
        }
        else
        {
            data.Codigo = codigo;
        }

        var nombre = NormalizeOptionalText(request.Nombre);
        if (string.IsNullOrWhiteSpace(nombre))
        {
            AddError(
                errors,
                nameof(UpsertIncentivoCompraCafeRequest.Nombre),
                "El nombre del incentivo es requerido.");
        }
        else if (nombre.Length > 80)
        {
            AddError(
                errors,
                nameof(UpsertIncentivoCompraCafeRequest.Nombre),
                "El nombre no puede exceder 80 caracteres.");
        }
        else
        {
            data.Nombre = nombre;
        }

        if (!Enum.IsDefined(request.Modalidad))
        {
            AddError(
                errors,
                nameof(UpsertIncentivoCompraCafeRequest.Modalidad),
                "La modalidad del incentivo no es válida.");
        }
        else
        {
            data.Modalidad = request.Modalidad;
        }

        if (request.Valor is null || request.Valor <= 0)
        {
            AddError(
                errors,
                nameof(UpsertIncentivoCompraCafeRequest.Valor),
                "El valor del incentivo debe ser mayor que cero.");
        }
        else if (request.Modalidad ==
                     ModalidadIncentivoCompraCafe.PorcentajeSobreValorBase &&
                 request.Valor > 100)
        {
            AddError(
                errors,
                nameof(UpsertIncentivoCompraCafeRequest.Valor),
                "El porcentaje del incentivo no puede exceder 100.");
        }
        else
        {
            data.Valor = request.Valor.Value;
        }

        ValidateEstado(request.Estado, errors, nameof(UpsertIncentivoCompraCafeRequest.Estado));
        data.Estado = request.Estado;

        return errors.Count == 0;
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
            AddError(errors, key, "Use la operación de eliminación para retirar el registro.");
        }
    }

    private static string NormalizeCode(string? value) =>
        (value ?? string.Empty).Trim().ToUpperInvariant();

    private static string? NormalizeOptionalText(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        return normalized.Length == 0 ? null : normalized;
    }

    private static TipoCompraCafeDto MapTipo(TipoCompraCafe tipo) =>
        new()
        {
            TipoCompraCafeId = tipo.TipoCompraCafeId,
            Codigo = tipo.Codigo,
            Nombre = tipo.Nombre,
            RequiereSecado = tipo.RequiereSecado,
            PorcentajePrecioCarga = tipo.PorcentajePrecioCarga,
            ValorAdicionalPorKg = tipo.ValorAdicionalPorKg,
            Estado = tipo.Estado,
            CreadoEn = tipo.CreadoEn,
            ActualizadoEn = tipo.ActualizadoEn,
        };

    private static VariedadCafeDto MapVariedad(VariedadCafe variedad) =>
        new()
        {
            VariedadCafeId = variedad.VariedadCafeId,
            Codigo = variedad.Codigo,
            Nombre = variedad.Nombre,
            Estado = variedad.Estado,
            CreadoEn = variedad.CreadoEn,
            ActualizadoEn = variedad.ActualizadoEn,
        };

    private static IncentivoCompraCafeDto MapIncentivo(IncentivoCompraCafe incentivo) =>
        new()
        {
            IncentivoCompraCafeId = incentivo.IncentivoCompraCafeId,
            Codigo = incentivo.Codigo,
            Nombre = incentivo.Nombre,
            Modalidad = incentivo.Modalidad,
            Valor = incentivo.Valor,
            Estado = incentivo.Estado,
            CreadoEn = incentivo.CreadoEn,
            ActualizadoEn = incentivo.ActualizadoEn,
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

    private sealed class TipoNormalizado
    {
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public bool RequiereSecado { get; set; }
        public decimal PorcentajePrecioCarga { get; set; }
        public decimal ValorAdicionalPorKg { get; set; }
        public EstadoCatalogoCafe? Estado { get; set; }
    }

    private sealed class VariedadNormalizada
    {
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public EstadoCatalogoCafe? Estado { get; set; }
    }

    private sealed class IncentivoNormalizado
    {
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public ModalidadIncentivoCompraCafe Modalidad { get; set; }
        public decimal Valor { get; set; }
        public EstadoCatalogoCafe? Estado { get; set; }
    }
}
