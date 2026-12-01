using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Domain.Rules;

/// <summary>
/// Reglas compartidas del inventario de materia prima por compra.
/// </summary>
public static class InventarioCompraCafeReglas
{
    /// <summary>Tolerancia en kilogramos para comparar pendientes y saldos.</summary>
    public const decimal ToleranciaKg = 0.001m;

    /// <summary>
    /// Deriva el estado del inventario de una compra a partir de los pesos.
    /// Mientras haya porciones pendientes de secado, el estado de secado manda
    /// sobre el consumo.
    /// </summary>
    public static EstadoInventarioCompraCafe CalcularEstado(
        bool requiereSecado,
        decimal pesoInicialKg,
        decimal pesoEntradaSecadoKg,
        decimal pesoDisponibleKg,
        decimal pesoConsumidoKg)
    {
        var pendiente = pesoInicialKg - pesoEntradaSecadoKg;

        if (requiereSecado && pesoEntradaSecadoKg <= ToleranciaKg)
        {
            return EstadoInventarioCompraCafe.PendienteSecado;
        }

        if (requiereSecado && pendiente > ToleranciaKg)
        {
            return EstadoInventarioCompraCafe.EnSecado;
        }

        if (pesoDisponibleKg <= ToleranciaKg)
        {
            return EstadoInventarioCompraCafe.Agotada;
        }

        if (pesoConsumidoKg > ToleranciaKg)
        {
            return EstadoInventarioCompraCafe.ParcialmenteUtilizada;
        }

        return EstadoInventarioCompraCafe.SecadoCompletado;
    }

    /// <summary>
    /// Convierte un peso con signo según el tipo de movimiento. Los tipos de
    /// entrada suman y los de salida restan.
    /// </summary>
    public static decimal PesoConSigno(
        TipoMovimientoInventarioCompraCafe tipo,
        decimal pesoKg) =>
        tipo switch
        {
            TipoMovimientoInventarioCompraCafe.EntradaCompra => pesoKg,
            TipoMovimientoInventarioCompraCafe.EntradaSecado => pesoKg,
            TipoMovimientoInventarioCompraCafe.ReversaConsumo => pesoKg,
            TipoMovimientoInventarioCompraCafe.AjustePositivo => pesoKg,
            TipoMovimientoInventarioCompraCafe.ConsumoLote => -pesoKg,
            TipoMovimientoInventarioCompraCafe.AjusteNegativo => -pesoKg,
            _ => throw new ArgumentOutOfRangeException(
                nameof(tipo),
                tipo,
                "Tipo de movimiento de inventario no soportado."),
        };
}
