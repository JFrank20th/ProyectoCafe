using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;

namespace ProyectoCafe.Application.Services;

/// <summary>
/// Catálogo de reglas de comisión con vigencia. El nombre agrupa el historial de
/// una misma regla: dos vigencias activas no pueden cruzarse.
/// </summary>
public sealed class ReglaComisionService(
    IReglaComisionRepository reglas,
    IVendedorRepository vendedores,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    private readonly IReglaComisionRepository _reglas = reglas;
    private readonly IVendedorRepository _vendedores = vendedores;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<IReadOnlyList<ReglaComisionDto>> GetReglasAsync(CancellationToken ct)
    {
        var list = await _reglas.ListAsync(ct);
        return list.Select(Map).ToArray();
    }

    public async Task<OperationResult<ReglaComisionDto>> GetReglaAsync(
        int reglaComisionId,
        CancellationToken ct)
    {
        var regla = await _reglas.FindAsync(reglaComisionId, ct);
        return regla is null
            ? OperationResult<ReglaComisionDto>.NotFound()
            : OperationResult<ReglaComisionDto>.Success(Map(regla));
    }

    public async Task<OperationResult<int>> CreateReglaAsync(
        UpsertReglaComisionRequest request,
        CancellationToken ct)
    {
        var now = BusinessTime.GetUtcNow(_timeProvider);

        if (!TryNormalize(
                request,
                BusinessTime.GetToday(_timeProvider),
                out var data,
                out var errors))
        {
            return OperationResult<int>.Validation(errors);
        }

        if (await _reglas.ExisteSolapamientoAsync(
                data.Nombre,
                data.VigenteDesde,
                data.VigenteHasta,
                null,
                ct))
        {
            return OperationResult<int>.Validation(Error(
                nameof(UpsertReglaComisionRequest.VigenteDesde),
                "La vigencia se cruza con otra regla activa del mismo nombre."));
        }

        var regla = new ReglaComision
        {
            Nombre = data.Nombre,
            Modalidad = data.Modalidad,
            Valor = CosteoReglas.RedondearTarifa(data.Valor),
            VigenteDesde = data.VigenteDesde,
            VigenteHasta = data.VigenteHasta,
            Estado = data.Estado ?? EstadoCatalogoCafe.Activo,
            Observacion = data.Observacion,
            CreadoEn = now,
        };

        try
        {
            await _reglas.AddAsync(regla, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            return OperationResult<int>.Success(regla.ReglaComisionId);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<int>.Conflict();
        }
    }

    public async Task<OperationResult> UpdateReglaAsync(
        int reglaComisionId,
        UpsertReglaComisionRequest request,
        CancellationToken ct)
    {
        var now = BusinessTime.GetUtcNow(_timeProvider);

        var regla = await _reglas.FindAsync(reglaComisionId, ct);
        if (regla is null)
        {
            return OperationResult.NotFound();
        }

        // Un PUT puede enviar solo los campos a cambiar; los omitidos conservan
        // el valor actual de la regla.
        var effectiveRequest = new UpsertReglaComisionRequest
        {
            Nombre = request.Nombre ?? regla.Nombre,
            Modalidad = request.Modalidad ?? regla.Modalidad,
            Valor = request.Valor ?? regla.Valor,
            VigenteDesde = request.VigenteDesde ?? regla.VigenteDesde,
            VigenteHasta = request.VigenteHasta ?? regla.VigenteHasta,
            Estado = request.Estado,
            Observacion = request.Observacion ?? regla.Observacion,
        };

        if (!TryNormalize(
                effectiveRequest,
                BusinessTime.GetToday(_timeProvider),
                out var data,
                out var errors))
        {
            return OperationResult.Validation(errors);
        }

        if (await _reglas.ExisteSolapamientoAsync(
                data.Nombre,
                data.VigenteDesde,
                data.VigenteHasta,
                reglaComisionId,
                ct))
        {
            return OperationResult.Validation(Error(
                nameof(UpsertReglaComisionRequest.VigenteDesde),
                "La vigencia se cruza con otra regla activa del mismo nombre."));
        }

        regla.Nombre = data.Nombre;
        regla.Modalidad = data.Modalidad;
        regla.Valor = CosteoReglas.RedondearTarifa(data.Valor);
        regla.VigenteDesde = data.VigenteDesde;
        regla.VigenteHasta = data.VigenteHasta;
        if (data.Estado is { } estado)
        {
            regla.Estado = estado;
        }

        regla.Observacion = data.Observacion;
        regla.ActualizadoEn = now;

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

    public async Task<OperationResult> DeleteReglaAsync(
        int reglaComisionId,
        CancellationToken ct)
    {
        var regla = await _reglas.FindAsync(reglaComisionId, ct);
        if (regla is null)
        {
            return OperationResult.NotFound();
        }

        // Una regla asignada a un vendedor se desactiva; así no se borra su
        // historial de vigencias.
        regla.Estado = await _vendedores.ReglaAsignadaAsync(reglaComisionId, ct)
            ? EstadoCatalogoCafe.Inactivo
            : EstadoCatalogoCafe.Eliminado;
        regla.ActualizadoEn = BusinessTime.GetUtcNow(_timeProvider);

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
        UpsertReglaComisionRequest request,
        DateOnly today,
        out ReglaNormalizada data,
        out Dictionary<string, string[]> errors)
    {
        data = new ReglaNormalizada();
        errors = new Dictionary<string, string[]>();

        var nombre = (request.Nombre ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(nombre))
        {
            AddError(errors, nameof(UpsertReglaComisionRequest.Nombre), "El nombre es requerido.");
        }
        else if (nombre.Length > 150)
        {
            AddError(errors, nameof(UpsertReglaComisionRequest.Nombre), "El nombre no puede exceder 150 caracteres.");
        }
        else
        {
            data.Nombre = nombre;
        }

        if (request.Modalidad is not { } modalidad || !Enum.IsDefined(modalidad))
        {
            AddError(errors, nameof(UpsertReglaComisionRequest.Modalidad), "La modalidad no es válida.");
        }
        else
        {
            data.Modalidad = modalidad;
        }

        var valor = request.Valor ?? 0m;
        if (valor < 0m)
        {
            AddError(errors, nameof(UpsertReglaComisionRequest.Valor), "El valor no puede ser negativo.");
        }
        else if (CosteoReglas.RedondearTarifa(valor) != valor)
        {
            AddError(errors, nameof(UpsertReglaComisionRequest.Valor), "El valor no puede tener más de 4 decimales.");
        }
        else if (EsModalidadPorcentual(data.Modalidad) && valor > 100m)
        {
            AddError(errors, nameof(UpsertReglaComisionRequest.Valor), "El porcentaje no puede ser mayor que 100.");
        }
        else
        {
            data.Valor = valor;
        }

        var vigenteDesde = request.VigenteDesde ?? today;
        data.VigenteDesde = vigenteDesde;

        if (request.VigenteHasta is { } vigenteHasta)
        {
            if (vigenteHasta < vigenteDesde)
            {
                AddError(errors, nameof(UpsertReglaComisionRequest.VigenteHasta), "La fecha final no puede ser anterior a la inicial.");
            }
            else
            {
                data.VigenteHasta = vigenteHasta;
            }
        }

        var observacion = NormalizeOptional(request.Observacion);
        if (observacion is { Length: > 250 })
        {
            AddError(errors, nameof(UpsertReglaComisionRequest.Observacion), "La observación no puede exceder 250 caracteres.");
        }
        else
        {
            data.Observacion = observacion;
        }

        if (request.Estado is { } estado)
        {
            if (!Enum.IsDefined(estado))
            {
                AddError(errors, nameof(UpsertReglaComisionRequest.Estado), "El estado no es válido.");
            }
            else if (estado == EstadoCatalogoCafe.Eliminado)
            {
                AddError(errors, nameof(UpsertReglaComisionRequest.Estado), "Use la operación de eliminación para retirar la regla.");
            }
            else
            {
                data.Estado = estado;
            }
        }

        return errors.Count == 0;
    }

    private static bool EsModalidadPorcentual(ModalidadComision modalidad) =>
        modalidad is ModalidadComision.PorcentajeVenta or
            ModalidadComision.PorcentajeUtilidad;

    private static string? NormalizeOptional(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        return normalized.Length == 0 ? null : normalized;
    }

    private static ReglaComisionDto Map(ReglaComision regla) =>
        new()
        {
            ReglaComisionId = regla.ReglaComisionId,
            Nombre = regla.Nombre,
            Modalidad = regla.Modalidad,
            Valor = regla.Valor,
            VigenteDesde = regla.VigenteDesde,
            VigenteHasta = regla.VigenteHasta,
            Estado = regla.Estado,
            Observacion = regla.Observacion,
            CreadoEn = regla.CreadoEn,
            ActualizadoEn = regla.ActualizadoEn,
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

    private sealed class ReglaNormalizada
    {
        public string Nombre { get; set; } = string.Empty;
        public ModalidadComision Modalidad { get; set; }
        public decimal Valor { get; set; }
        public DateOnly VigenteDesde { get; set; }
        public DateOnly? VigenteHasta { get; set; }
        public string? Observacion { get; set; }
        public EstadoCatalogoCafe? Estado { get; set; }
    }
}
