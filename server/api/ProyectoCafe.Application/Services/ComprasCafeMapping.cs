using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;

namespace ProyectoCafe.Application.Services;

/// <summary>
/// Mapeos compartidos entre Compras y su inventario de materia prima. Centraliza
/// el cálculo del estado y los totales para no duplicar la lógica.
/// </summary>
public static class ComprasCafeMapping
{
    public static SecadoCompraCafeDto MapSecado(SecadoCompraCafe secado) =>
        new()
        {
            SecadoCompraCafeId = secado.SecadoCompraCafeId,
            CompraCafeId = secado.CompraCafeId,
            FechaRecoleccion = secado.FechaRecoleccion,
            PesoEntradaKg = secado.PesoEntradaKg,
            PesoFinalKg = secado.PesoFinalKg,
            FechaPesajeFinal = secado.FechaPesajeFinal,
            ReduccionKg = secado.ReduccionKg,
            ReduccionPorcentaje = secado.ReduccionPorcentaje,
            Observacion = secado.Observacion,
            RegistradoPorUsuarioId = secado.RegistradoPorUsuarioId,
            CreadoEn = secado.CreadoEn,
        };

    public static MovimientoInventarioCompraCafeDto MapMovimiento(
        MovimientoInventarioCompraCafe movimiento) =>
        new()
        {
            MovimientoInventarioCompraCafeId = movimiento.MovimientoInventarioCompraCafeId,
            CompraCafeId = movimiento.CompraCafeId,
            TipoMovimiento = movimiento.TipoMovimiento,
            PesoKg = movimiento.PesoKg,
            FechaMovimiento = movimiento.FechaMovimiento,
            SecadoCompraCafeId = movimiento.SecadoCompraCafeId,
            LoteCafeId = movimiento.LoteCafeId,
            Referencia = movimiento.Referencia,
            Observacion = movimiento.Observacion,
            UsuarioId = movimiento.UsuarioId,
            CreadoEn = movimiento.CreadoEn,
        };

    public static CompraCafeEventoDto MapEvento(CompraCafeEvento evento) =>
        new()
        {
            CompraCafeEventoId = evento.CompraCafeEventoId,
            TipoEvento = evento.TipoEvento,
            FechaEvento = evento.FechaEvento,
            Descripcion = evento.Descripcion,
            UsuarioId = evento.UsuarioId,
        };

    public static InventarioCompraCafeResumenDto MapInventario(CompraCafe compra)
    {
        var secados = compra.Secados;
        var pesoEntradaSecado = secados.Sum(x => x.PesoEntradaKg);
        var pesoFinalSecado = secados.Sum(x => x.PesoFinalKg);
        var pendiente = compra.RequiereSecadoAplicado
            ? Math.Max(0m, compra.PesoInicialKg - pesoEntradaSecado)
            : 0m;
        var disponible = compra.Inventario?.PesoDisponibleKg ?? 0m;
        var consumido = compra.Inventario?.PesoConsumidoKg ?? 0m;
        var ajustado = compra.MovimientosInventario.Sum(movimiento =>
            movimiento.TipoMovimiento switch
            {
                TipoMovimientoInventarioCompraCafe.AjustePositivo => movimiento.PesoKg,
                TipoMovimientoInventarioCompraCafe.AjusteNegativo => -movimiento.PesoKg,
                _ => 0m,
            });

        return new InventarioCompraCafeResumenDto
        {
            CompraCafeId = compra.CompraCafeId,
            NumeroCompra = compra.NumeroCompra,
            FechaCompra = compra.FechaCompra,
            CaficultorId = compra.CaficultorId,
            CaficultorNombreAplicado = compra.CaficultorNombreAplicado,
            CaficultorIdentificacionAplicada = compra.CaficultorIdentificacionAplicada,
            TipoCompraCafeId = compra.TipoCompraCafeId,
            TipoCompraCodigoAplicado = compra.TipoCompraCodigoAplicado,
            TipoCompraNombreAplicado = compra.TipoCompraNombreAplicado,
            VariedadCafeId = compra.VariedadCafeId,
            VariedadCodigoAplicado = compra.VariedadCodigoAplicado,
            VariedadNombreAplicado = compra.VariedadNombreAplicado,
            RequiereSecadoAplicado = compra.RequiereSecadoAplicado,
            PesoInicialKg = compra.PesoInicialKg,
            PesoEntradaSecadoKg = CompraCafeReglas.RedondearPeso(pesoEntradaSecado),
            PesoFinalSecadoKg = CompraCafeReglas.RedondearPeso(pesoFinalSecado),
            PesoPendienteSecadoKg = CompraCafeReglas.RedondearPeso(pendiente),
            PesoConsumidoKg = CompraCafeReglas.RedondearPeso(consumido),
            PesoAjustadoKg = CompraCafeReglas.RedondearPeso(ajustado),
            PesoDisponibleKg = CompraCafeReglas.RedondearPeso(disponible),
            Estado = InventarioCompraCafeReglas.CalcularEstado(
                compra.RequiereSecadoAplicado,
                compra.PesoInicialKg,
                pesoEntradaSecado,
                disponible,
                consumido),
            CantidadEtapasSecado = secados.Count,
            CreadoEn = compra.Inventario?.CreadoEn ?? compra.CreadoEn,
            ActualizadoEn = compra.Inventario?.ActualizadoEn,
        };
    }

    public static InventarioCompraCafeDetalleDto MapInventarioDetalle(
        InventarioCompraCafe inventario)
    {
        var compra = inventario.CompraCafe
            ?? throw new InvalidOperationException(
                "El inventario de la compra no tiene la compra cargada.");

        return new InventarioCompraCafeDetalleDto
        {
            Inventario = MapInventario(compra),
            Secados = compra.Secados
                .OrderBy(x => x.FechaRecoleccion)
                .ThenBy(x => x.SecadoCompraCafeId)
                .Select(MapSecado)
                .ToList(),
            Movimientos = compra.MovimientosInventario
                .OrderBy(x => x.FechaMovimiento)
                .ThenBy(x => x.MovimientoInventarioCompraCafeId)
                .Select(MapMovimiento)
                .ToList(),
            Eventos = compra.Eventos
                .OrderBy(x => x.FechaEvento)
                .ThenBy(x => x.CompraCafeEventoId)
                .Select(MapEvento)
                .ToList(),
        };
    }
}
