using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;

namespace ProyectoCafe.Application.Services;

/// <summary>
/// Comisiones de venta. La comisión se crea una sola vez al registrar la venta y
/// después solo cambia de estado: pagada o anulada, conservando siempre monto,
/// base y snapshots.
/// </summary>
public sealed class ComisionVentaService(
    IComisionVentaRepository comisiones,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    private readonly IComisionVentaRepository _comisiones = comisiones;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<IReadOnlyList<ComisionVentaDto>> GetComisionesAsync(
        ComisionVentaFiltro? filtro,
        CancellationToken ct)
    {
        var list = await _comisiones.ListAsync(filtro ?? new ComisionVentaFiltro(), ct);
        return list.Select(Map).ToArray();
    }

    public async Task<OperationResult<ComisionVentaDto>> GetComisionAsync(
        int comisionVentaId,
        CancellationToken ct)
    {
        var comision = await _comisiones.FindAsync(comisionVentaId, ct);
        return comision is null
            ? OperationResult<ComisionVentaDto>.NotFound()
            : OperationResult<ComisionVentaDto>.Success(Map(comision));
    }

    /// <summary>
    /// Crea la comisión de una venta. No guarda cambios: el llamador la incluye
    /// en la misma transacción de la venta. Devuelve conflicto de validación si
    /// la venta ya tiene comisión.
    /// </summary>
    public async Task<OperationResult> RegistrarComisionAsync(
        Venta venta,
        Vendedor vendedor,
        ReglaComision regla,
        decimal totalVenta,
        int unidadesVendidas,
        decimal? costoProduccionAplicado,
        DateTime fechaCalculo,
        int? usuarioId,
        CancellationToken ct)
    {
        if (venta.ComisionVenta is not null)
        {
            return OperationResult.Validation(Error(
                nameof(ComisionVenta.VentaId),
                "La venta ya tiene una comisión registrada."));
        }

        if (venta.VentaId > 0 &&
            await _comisiones.FindByVentaAsync(venta.VentaId, ct) is not null)
        {
            return OperationResult.Validation(Error(
                nameof(ComisionVenta.VentaId),
                "La venta ya tiene una comisión registrada."));
        }

        if (vendedor.ReglaComisionId is null)
        {
            return OperationResult.Validation(Error(
                nameof(Vendedor.ReglaComisionId),
                "El vendedor no tiene una regla de comisión asignada."));
        }

        if (vendedor.ReglaComisionId != regla.ReglaComisionId)
        {
            return OperationResult.Validation(Error(
                nameof(Vendedor.ReglaComisionId),
                "La regla de comisión no corresponde al vendedor."));
        }

        if (regla.Modalidad == ModalidadComision.PorcentajeUtilidad &&
            costoProduccionAplicado is null)
        {
            return OperationResult.Validation(Error(
                nameof(ModalidadComision.PorcentajeUtilidad),
                "La modalidad PorcentajeUtilidad requiere costo aplicado en todas las líneas de la venta."));
        }

        var (baseCalculo, monto) = ComisionReglas.Calcular(
            regla.Modalidad,
            regla.Valor,
            totalVenta,
            unidadesVendidas,
            costoProduccionAplicado);

        if (baseCalculo == 0m || unidadesVendidas <= 0)
        {
            return OperationResult.Success();
        }

        var fechaCalculoUtc = BusinessTime.NormalizeUtc(fechaCalculo);
        var comision = new ComisionVenta
        {
            VentaId = venta.VentaId,
            Venta = venta,
            VendedorId = vendedor.VendedorId,
            Vendedor = vendedor,
            ReglaComisionId = regla.ReglaComisionId,
            VendedorNombreAplicado = vendedor.Nombre,
            ModalidadAplicada = regla.Modalidad,
            ValorAplicado = regla.Valor,
            BaseCalculo = baseCalculo,
            Monto = monto,
            EstadoComision = EstadoComision.Pendiente,
            FechaCalculo = fechaCalculoUtc,
            UsuarioId = usuarioId,
            CreadoEn = fechaCalculoUtc,
        };

        venta.ComisionVenta = comision;

        if (venta.VentaId > 0)
        {
            await _comisiones.AddAsync(comision, ct);
        }

        return OperationResult.Success();
    }

    public async Task<OperationResult> MarcarPagadaAsync(
        int comisionVentaId,
        PagarComisionVentaRequest request,
        int? usuarioId,
        CancellationToken ct)
    {
        var comision = await _comisiones.FindAsync(comisionVentaId, ct);
        if (comision is null)
        {
            return OperationResult.NotFound();
        }

        if (comision.EstadoComision == EstadoComision.Anulada)
        {
            return OperationResult.Validation(Error(
                nameof(ComisionVenta.EstadoComision),
                "Una comisión anulada no se puede marcar como pagada."));
        }

        var now = BusinessTime.GetUtcNow(_timeProvider);
        var today = BusinessTime.GetToday(_timeProvider);
        var fechaPago = request.FechaPago ?? today;
        if (fechaPago > today)
        {
            return OperationResult.Validation(Error(
                nameof(PagarComisionVentaRequest.FechaPago),
                "La fecha de pago no puede ser futura."));
        }

        var referencia = NormalizeOptional(request.ReferenciaPago);
        if (referencia is { Length: > 100 })
        {
            return OperationResult.Validation(Error(
                nameof(PagarComisionVentaRequest.ReferenciaPago),
                "La referencia no puede exceder 100 caracteres."));
        }

        var observacion = NormalizeOptional(request.Observacion);
        if (observacion is { Length: > 250 })
        {
            return OperationResult.Validation(Error(
                nameof(PagarComisionVentaRequest.Observacion),
                "La observación no puede exceder 250 caracteres."));
        }

        comision.EstadoComision = EstadoComision.Pagada;
        comision.FechaPago = fechaPago;
        comision.ReferenciaPago = referencia;
        if (observacion is not null)
        {
            comision.Observacion = observacion;
        }

        comision.UsuarioId = usuarioId ?? comision.UsuarioId;
        comision.ActualizadoEn = now;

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

    public async Task<OperationResult> AnularAsync(
        int comisionVentaId,
        string motivo,
        int? usuarioId,
        CancellationToken ct)
    {
        var comision = await _comisiones.FindAsync(comisionVentaId, ct);
        if (comision is null)
        {
            return OperationResult.NotFound();
        }

        var motivoNormalizado = (motivo ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(motivoNormalizado))
        {
            return OperationResult.Validation(Error(
                nameof(AnularComisionVentaRequest.Motivo),
                "El motivo es requerido."));
        }

        if (motivoNormalizado.Length > 250)
        {
            return OperationResult.Validation(Error(
                nameof(AnularComisionVentaRequest.Motivo),
                "El motivo no puede exceder 250 caracteres."));
        }

        if (comision.EstadoComision == EstadoComision.Anulada)
        {
            return OperationResult.Success();
        }

        var now = BusinessTime.GetUtcNow(_timeProvider);
        comision.EstadoComision = EstadoComision.Anulada;
        comision.AnuladaEn = now;
        comision.MotivoAnulacion = motivoNormalizado;
        comision.UsuarioId = usuarioId ?? comision.UsuarioId;
        comision.ActualizadoEn = now;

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

    private static string? NormalizeOptional(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        return normalized.Length == 0 ? null : normalized;
    }

    private static ComisionVentaDto Map(ComisionVenta comision) =>
        new()
        {
            ComisionVentaId = comision.ComisionVentaId,
            VentaId = comision.VentaId,
            NumeroVenta = comision.Venta?.NumeroVenta,
            VendedorId = comision.VendedorId,
            VendedorNombre = comision.Vendedor?.Nombre ?? comision.VendedorNombreAplicado,
            ReglaComisionId = comision.ReglaComisionId,
            VendedorNombreAplicado = comision.VendedorNombreAplicado,
            ModalidadAplicada = comision.ModalidadAplicada,
            ValorAplicado = comision.ValorAplicado,
            BaseCalculo = comision.BaseCalculo,
            Monto = comision.Monto,
            EstadoComision = comision.EstadoComision,
            FechaCalculo = comision.FechaCalculo,
            FechaPago = comision.FechaPago,
            ReferenciaPago = comision.ReferenciaPago,
            AnuladaEn = comision.AnuladaEn,
            MotivoAnulacion = comision.MotivoAnulacion,
            UsuarioId = comision.UsuarioId,
            Observacion = comision.Observacion,
            CreadoEn = comision.CreadoEn,
            ActualizadoEn = comision.ActualizadoEn,
        };

    private static Dictionary<string, string[]> Error(string key, string message) =>
        new() { [key] = [message] };
}
