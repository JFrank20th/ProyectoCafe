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
    /// Deriva el estado del inventario de una compra a partir de los pesos y de
    /// la marca <c>Completo</c> del registro único de secado. Mientras el secado
    /// no esté completo, ese estado manda sobre el consumo.
    /// </summary>
    public static EstadoInventarioCompraCafe CalcularEstado(
        bool requiereSecado,
        bool tieneSecado,
        bool secadoCompleto,
        decimal pesoDisponibleKg,
        decimal pesoConsumidoKg)
    {
        if (requiereSecado && !secadoCompleto)
        {
            return tieneSecado
                ? EstadoInventarioCompraCafe.EnSecado
                : EstadoInventarioCompraCafe.PendienteSecado;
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
