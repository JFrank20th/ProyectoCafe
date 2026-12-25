using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Services;

/// <summary>
/// Resultado compartido de las reglas de elegibilidad de una compra de café.
/// </summary>
public sealed class CompraCafeElegibilidad
{
    public required bool TieneLoteCafeVigenteAsociado { get; init; }

    public required bool TieneCostosHistoricosAsociados { get; init; }

    public bool PuedeEditar => !TieneLoteCafeVigenteAsociado;

    public bool PuedeAjustarInventario => !TieneLoteCafeVigenteAsociado;

    public bool PuedeEliminar =>
        !TieneLoteCafeVigenteAsociado && !TieneCostosHistoricosAsociados;

    public MotivoBloqueoEliminacionCompraCafe? MotivoBloqueoEdicion =>
        TieneLoteCafeVigenteAsociado
            ? MotivoBloqueoEliminacionCompraCafe.AsociadoLoteCafeTostado
            : null;

    public MotivoBloqueoEliminacionCompraCafe? MotivoBloqueoAjusteInventario =>
        TieneLoteCafeVigenteAsociado
            ? MotivoBloqueoEliminacionCompraCafe.AsociadoLoteCafeTostado
            : null;

    public MotivoBloqueoEliminacionCompraCafe? MotivoBloqueoEliminacion
    {
        get
        {
            if (TieneLoteCafeVigenteAsociado)
            {
                return MotivoBloqueoEliminacionCompraCafe.AsociadoLoteCafeTostado;
            }

            return TieneCostosHistoricosAsociados
                ? MotivoBloqueoEliminacionCompraCafe.CostosLote
                : null;
        }
    }

    public static bool EsMovimientoAsociadoLote(
        MovimientoInventarioCompraCafe movimiento) =>
        movimiento.TipoMovimiento is
            TipoMovimientoInventarioCompraCafe.ConsumoLote or
            TipoMovimientoInventarioCompraCafe.ReversaConsumo ||
        movimiento.LoteCafeId.HasValue;

    /// <summary>
    /// Un movimiento bloquea cuando referencia un lote que no está eliminado
    /// (incluidos lotes activos, agotados o bloqueados). Los lotes eliminados
    /// se conservan como historial y no bloquean.
    /// </summary>
    public static bool EsMovimientoConLoteVigente(
        MovimientoInventarioCompraCafe movimiento)
    {
        if (!EsMovimientoAsociadoLote(movimiento))
        {
            return false;
        }

        // Si la navegación no fue cargada, se conserva el bloqueo por seguridad.
        return movimiento.LoteCafe is null ||
               movimiento.LoteCafe.Estado != EstadoLoteCafe.Eliminado;
    }
}

/// <summary>
/// Servicio compartido para decidir si una compra puede editarse, ajustarse o
/// eliminarse según sus asociaciones con lotes de café tostado y costos.
/// </summary>
public sealed class CompraCafeElegibilidadService(ICompraCafeRepository compras)
{
    private readonly ICompraCafeRepository _compras = compras;

    public async Task<CompraCafeElegibilidad> EvaluarAsync(
        CompraCafe compra,
        CancellationToken ct)
    {
        var tieneLoteVigente = compra.MovimientosInventario.Any(
            CompraCafeElegibilidad.EsMovimientoConLoteVigente);
        var tieneCostosHistoricos = await _compras.TieneCostosLoteAsync(
            compra.CompraCafeId,
            ct);

        return new CompraCafeElegibilidad
        {
            TieneLoteCafeVigenteAsociado = tieneLoteVigente,
            TieneCostosHistoricosAsociados = tieneCostosHistoricos,
        };
    }
}
