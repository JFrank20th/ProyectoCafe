using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;

namespace ProyectoCafe.Application.Services;

/// <summary>
/// Casos de uso de los parámetros globales de costeo.
/// </summary>
public sealed class ParametroCosteoService(
    ICatalogoCostoRepository catalogos,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    private readonly ICatalogoCostoRepository _catalogos = catalogos;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<ParametroCosteoDto> GetParametrosAsync(CancellationToken ct)
    {
        var parametros = await _catalogos.GetParametrosAsync(ct);
        return parametros is null
            ? DefaultParametrosDto()
            : MapParametros(parametros);
    }

    public async Task<OperationResult<ParametroCosteoDto>> UpdateParametrosAsync(
        UpsertParametroCosteoRequest request,
        CancellationToken ct,
        int? usuarioId = null)
    {
        var now = BusinessTime.GetUtcNow(_timeProvider);
        var today = BusinessTime.GetToday(_timeProvider);
        var parametros = await _catalogos.GetParametrosAsync(ct);
        var errors = new Dictionary<string, string[]>();

        var margen = request.MargenObjetivoPorcentaje
            ?? parametros?.MargenObjetivoPorcentaje
            ?? 30m;
        var dias = request.DiasAlertaCostoPendiente
            ?? parametros?.DiasAlertaCostoPendiente
            ?? 7;
        var fechaInicio = request.FechaInicioCosteo
            ?? parametros?.FechaInicioCosteo
            ?? today;

        if (margen < 0m || margen > 100m)
        {
            AddError(
                errors,
                nameof(UpsertParametroCosteoRequest.MargenObjetivoPorcentaje),
                "El margen objetivo debe estar entre 0 y 100.");
        }
        else if (CosteoReglas.RedondearPorcentaje(margen) != margen)
        {
            AddError(
                errors,
                nameof(UpsertParametroCosteoRequest.MargenObjetivoPorcentaje),
                "El margen objetivo no puede tener más de 4 decimales.");
        }

        if (dias is < 1 or > 365)
        {
            AddError(
                errors,
                nameof(UpsertParametroCosteoRequest.DiasAlertaCostoPendiente),
                "Los días de alerta deben estar entre 1 y 365.");
        }

        if (fechaInicio == default)
        {
            AddError(
                errors,
                nameof(UpsertParametroCosteoRequest.FechaInicioCosteo),
                "La fecha de inicio de costeo es requerida.");
        }

        if (errors.Count > 0)
        {
            return OperationResult<ParametroCosteoDto>.Validation(errors);
        }

        if (parametros is null)
        {
            parametros = new ParametroCosteo
            {
                ParametroCosteoId = ParametroCosteo.FilaUnicaId,
                CreadoPorUsuarioId = usuarioId,
                CreadoEn = now,
            };
            await _catalogos.AddParametrosAsync(parametros, ct);
        }

        parametros.MargenObjetivoPorcentaje = margen;
        parametros.DiasAlertaCostoPendiente = dias;
        parametros.FechaInicioCosteo = fechaInicio;
        parametros.ActualizadoPorUsuarioId = usuarioId;
        parametros.ActualizadoEn = now;

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
            return OperationResult<ParametroCosteoDto>.Success(MapParametros(parametros));
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<ParametroCosteoDto>.Conflict();
        }
    }

    private ParametroCosteoDto DefaultParametrosDto() =>
        new()
        {
            ParametroCosteoId = ParametroCosteo.FilaUnicaId,
            MargenObjetivoPorcentaje = 30m,
            DiasAlertaCostoPendiente = 7,
            FechaInicioCosteo = BusinessTime.GetToday(_timeProvider),
            CreadoEn = BusinessTime.GetUtcNow(_timeProvider),
        };

    private static ParametroCosteoDto MapParametros(ParametroCosteo parametros) =>
        new()
        {
            ParametroCosteoId = parametros.ParametroCosteoId,
            MargenObjetivoPorcentaje = parametros.MargenObjetivoPorcentaje,
            DiasAlertaCostoPendiente = parametros.DiasAlertaCostoPendiente,
            FechaInicioCosteo = parametros.FechaInicioCosteo,
            CreadoPorUsuarioId = parametros.CreadoPorUsuarioId,
            ActualizadoPorUsuarioId = parametros.ActualizadoPorUsuarioId,
            CreadoEn = parametros.CreadoEn,
            ActualizadoEn = parametros.ActualizadoEn,
        };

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
}
