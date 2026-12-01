using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;

namespace ProyectoCafe.Application.Services;

public sealed class InventarioCompraCafeService(
    IInventarioCompraCafeRepository inventarios,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    private readonly IInventarioCompraCafeRepository _inventarios = inventarios;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<IReadOnlyList<InventarioCompraCafeResumenDto>> GetInventarioAsync(
        InventarioCompraCafeFiltro? filtro,
        CancellationToken ct)
    {
        var list = await _inventarios.ListAsync(filtro, ct);
        var mapped = list
            .Select(x => ComprasCafeMapping.MapInventario(
                x.CompraCafe ?? throw new InvalidOperationException(
                    "El inventario de la compra no tiene la compra cargada.")))
            .AsEnumerable();

        if (filtro?.Estado is int estado)
        {
            mapped = mapped.Where(x => (int)x.Estado == estado);
        }

        if (filtro?.SoloDisponibles == true)
        {
            mapped = mapped.Where(x =>
                x.PesoDisponibleKg > InventarioCompraCafeReglas.ToleranciaKg);
        }

        return mapped.ToArray();
    }

    public async Task<OperationResult<InventarioCompraCafeDetalleDto>> GetDetalleAsync(
        int compraCafeId,
        CancellationToken ct)
    {
        var inventario = await _inventarios.FindByCompraIdAsync(compraCafeId, ct);
        return inventario is null
            ? OperationResult<InventarioCompraCafeDetalleDto>.NotFound()
            : OperationResult<InventarioCompraCafeDetalleDto>.Success(
                ComprasCafeMapping.MapInventarioDetalle(inventario));
    }

    public async Task<OperationResult<IReadOnlyList<MovimientoInventarioCompraCafeDto>>>
        GetMovimientosAsync(int compraCafeId, CancellationToken ct)
    {
        var inventario = await _inventarios.FindByCompraIdAsync(compraCafeId, ct);
        if (inventario is null || inventario.CompraCafe is null)
        {
            return OperationResult<IReadOnlyList<MovimientoInventarioCompraCafeDto>>
                .NotFound();
        }

        var movimientos = await _inventarios.ListMovimientosAsync(compraCafeId, ct);
        var mapped = movimientos
            .Select(ComprasCafeMapping.MapMovimiento)
            .ToArray();

        return OperationResult<IReadOnlyList<MovimientoInventarioCompraCafeDto>>
            .Success(mapped);
    }

    public async Task<OperationResult<InventarioCompraCafeDetalleDto>> RegistrarAjusteAsync(
        int compraCafeId,
        AjusteInventarioCompraCafeRequest request,
        int? usuarioId,
        CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        if (!TryNormalizeAjuste(request, out var data, out var errors))
        {
            return OperationResult<InventarioCompraCafeDetalleDto>.Validation(errors);
        }

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                var inventario = await _inventarios.FindByCompraIdAsync(compraCafeId, token);
                if (inventario is null || inventario.CompraCafe is null)
                {
                    return OperationResult<InventarioCompraCafeDetalleDto>.NotFound();
                }

                var compra = inventario.CompraCafe;
                var disponible = inventario.PesoDisponibleKg;

                if (data.TipoMovimiento ==
                        TipoMovimientoInventarioCompraCafe.AjusteNegativo &&
                    data.PesoKg > disponible)
                {
                    return OperationResult<InventarioCompraCafeDetalleDto>.Validation(
                        Error(
                            nameof(AjusteInventarioCompraCafeRequest.PesoKg),
                            "El ajuste negativo no puede superar el saldo disponible."));
                }

                var nuevoDisponible = data.TipoMovimiento ==
                    TipoMovimientoInventarioCompraCafe.AjustePositivo
                        ? disponible + data.PesoKg
                        : disponible - data.PesoKg;

                nuevoDisponible = CompraCafeReglas.RedondearPeso(nuevoDisponible);
                if (nuevoDisponible < 0m)
                {
                    return OperationResult<InventarioCompraCafeDetalleDto>.Validation(
                        Error(
                            nameof(AjusteInventarioCompraCafeRequest.PesoKg),
                            "El ajuste dejaría el saldo disponible en negativo."));
                }

                inventario.PesoDisponibleKg = nuevoDisponible;
                inventario.ActualizadoEn = now;

                compra.MovimientosInventario.Add(new MovimientoInventarioCompraCafe
                {
                    CompraCafeId = compra.CompraCafeId,
                    TipoMovimiento = data.TipoMovimiento,
                    PesoKg = data.PesoKg,
                    FechaMovimiento = now,
                    Referencia = data.TipoMovimiento ==
                        TipoMovimientoInventarioCompraCafe.AjustePositivo
                            ? "AJUSTE-POSITIVO"
                            : "AJUSTE-NEGATIVO",
                    Observacion = data.Observacion,
                    UsuarioId = usuarioId,
                    CreadoEn = now,
                });

                compra.ActualizadoEn = now;

                await _unitOfWork.SaveChangesAsync(token);

                return OperationResult<InventarioCompraCafeDetalleDto>.Success(
                    ComprasCafeMapping.MapInventarioDetalle(inventario));
            }, ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<InventarioCompraCafeDetalleDto>.Conflict();
        }
    }

    private static bool TryNormalizeAjuste(
        AjusteInventarioCompraCafeRequest request,
        out AjusteNormalizado data,
        out Dictionary<string, string[]> errors)
    {
        data = new AjusteNormalizado();
        errors = new Dictionary<string, string[]>();

        if (request.TipoMovimiento is not (
                TipoMovimientoInventarioCompraCafe.AjustePositivo or
                TipoMovimientoInventarioCompraCafe.AjusteNegativo))
        {
            errors[nameof(AjusteInventarioCompraCafeRequest.TipoMovimiento)] =
                ["El tipo de ajuste debe ser positivo o negativo."];
        }
        else
        {
            data.TipoMovimiento = request.TipoMovimiento;
        }

        if (request.PesoKg <= 0m)
        {
            errors[nameof(AjusteInventarioCompraCafeRequest.PesoKg)] =
                ["El peso del ajuste debe ser mayor que cero."];
        }
        else if (CompraCafeReglas.RedondearPeso(request.PesoKg) != request.PesoKg)
        {
            errors[nameof(AjusteInventarioCompraCafeRequest.PesoKg)] =
                ["El peso del ajuste no puede tener más de 3 decimales."];
        }
        else
        {
            data.PesoKg = request.PesoKg;
        }

        var observacion = (request.Observacion ?? string.Empty).Trim();
        if (observacion.Length == 0)
        {
            errors[nameof(AjusteInventarioCompraCafeRequest.Observacion)] =
                ["La observación del ajuste es obligatoria."];
        }
        else if (observacion.Length > 250)
        {
            errors[nameof(AjusteInventarioCompraCafeRequest.Observacion)] =
                ["La observación no puede exceder 250 caracteres."];
        }
        else
        {
            data.Observacion = observacion;
        }

        return errors.Count == 0;
    }

    private static Dictionary<string, string[]> Error(string key, string message) =>
        new() { [key] = [message] };

    private sealed class AjusteNormalizado
    {
        public TipoMovimientoInventarioCompraCafe TipoMovimiento { get; set; }
        public decimal PesoKg { get; set; }
        public string Observacion { get; set; } = string.Empty;
    }
}
