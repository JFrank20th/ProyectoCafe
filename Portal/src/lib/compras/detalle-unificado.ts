import type {
  CompraCafeConsumoLote,
  CompraCafeDetalle,
  CompraCafeEvento,
  CompraCafeIncentivo,
  InventarioCompraCafeDetalle,
  InventarioCompraCafeResumen,
  MotivoBloqueoEliminacionCompraCafe,
  MovimientoInventarioCompraCafe,
  SecadoCompraCafe,
} from '@/lib/compras/cafe';

export type OrigenDetalleCompraUnificado = 'compras' | 'inventario';

export type DatosGeneralesDetalleCompra = {
  compraCafeId: number;
  numeroCompra: number;
  fechaCompra: string;
  caficultorNombreAplicado: string;
  caficultorIdentificacionAplicada: string;
  tipoCompraNombreAplicado: string;
  tipoCompraCodigoAplicado?: string;
  variedadNombreAplicado?: string | null;
  variedadCodigoAplicado?: string | null;
  requiereSecadoAplicado: boolean;
  pesoInicialKg: number;
  observacion?: string | null;
};

export type LiquidacionDetalleCompra = {
  precioCargaAplicado: number;
  pesoCargaKgAplicado: number;
  porcentajePrecioCargaAplicado: number;
  valorBase: number;
  incentivos: CompraCafeIncentivo[];
  valorIncentivos: number;
  totalPagar: number;
};

export type EliminacionDetalleCompra = {
  puedeEliminarse: boolean;
  motivoBloqueoEliminacion: MotivoBloqueoEliminacionCompraCafe | null;
};

export type EdicionDetalleCompra = {
  puedeEditarse: boolean;
  motivoBloqueoEdicion: MotivoBloqueoEliminacionCompraCafe | null;
};

export type AjusteInventarioDetalleCompra = {
  puedeAjustarInventario: boolean;
  motivoBloqueoAjusteInventario: MotivoBloqueoEliminacionCompraCafe | null;
};

export type DetalleCompraUnificado = {
  origen: OrigenDetalleCompraUnificado;
  general: DatosGeneralesDetalleCompra;
  liquidacion?: LiquidacionDetalleCompra;
  inventario: InventarioCompraCafeResumen | null;
  secados: SecadoCompraCafe[];
  movimientos: MovimientoInventarioCompraCafe[];
  consumosLote: CompraCafeConsumoLote[];
  eventos: CompraCafeEvento[];
  edicion?: EdicionDetalleCompra;
  ajusteInventario?: AjusteInventarioDetalleCompra;
  eliminacion?: EliminacionDetalleCompra;
};

export type CompraCafeDetalleUnificado = CompraCafeDetalle | InventarioCompraCafeDetalle;

export function esDetalleCompraCafe(
  detalle: CompraCafeDetalleUnificado,
): detalle is CompraCafeDetalle {
  return 'compraCafeId' in detalle && 'numeroCompra' in detalle;
}

export function normalizarDetalleCompraUnificado(
  detalle: CompraCafeDetalleUnificado,
): DetalleCompraUnificado {
  if (esDetalleCompraCafe(detalle)) {
    return {
      origen: 'compras',
      general: {
        compraCafeId: detalle.compraCafeId,
        numeroCompra: detalle.numeroCompra,
        fechaCompra: detalle.fechaCompra,
        caficultorNombreAplicado: detalle.caficultorNombreAplicado,
        caficultorIdentificacionAplicada:
          detalle.caficultorIdentificacionAplicada,
        tipoCompraNombreAplicado: detalle.tipoCompraNombreAplicado,
        tipoCompraCodigoAplicado: detalle.tipoCompraCodigoAplicado,
        variedadNombreAplicado: detalle.variedadNombreAplicado,
        variedadCodigoAplicado: detalle.variedadCodigoAplicado,
        requiereSecadoAplicado: detalle.requiereSecadoAplicado,
        pesoInicialKg: detalle.pesoInicialKg,
        observacion: detalle.observacion,
      },
      liquidacion: {
        precioCargaAplicado: detalle.precioCargaAplicado,
        pesoCargaKgAplicado: detalle.pesoCargaKgAplicado,
        porcentajePrecioCargaAplicado: detalle.porcentajePrecioCargaAplicado,
        valorBase: detalle.valorBase,
        incentivos: [...detalle.incentivos],
        valorIncentivos: detalle.valorIncentivos,
        totalPagar: detalle.totalPagar,
      },
      inventario: detalle.inventario,
      secados: [...detalle.secados],
      movimientos: [...detalle.movimientosInventario],
      consumosLote: [...(detalle.consumosLote ?? [])],
      eventos: [...detalle.eventos],
      edicion: {
        puedeEditarse: detalle.puedeEditarse,
        motivoBloqueoEdicion: detalle.motivoBloqueoEdicion ?? null,
      },
      ajusteInventario: {
        puedeAjustarInventario: detalle.puedeAjustarInventario,
        motivoBloqueoAjusteInventario:
          detalle.motivoBloqueoAjusteInventario ?? null,
      },
      eliminacion: {
        puedeEliminarse: detalle.puedeEliminarse,
        motivoBloqueoEliminacion: detalle.motivoBloqueoEliminacion ?? null,
      },
    };
  }

  const { inventario } = detalle;

  return {
    origen: 'inventario',
    general: {
      compraCafeId: inventario.compraCafeId,
      numeroCompra: inventario.numeroCompra,
      fechaCompra: inventario.fechaCompra,
      caficultorNombreAplicado: inventario.caficultorNombreAplicado,
      caficultorIdentificacionAplicada:
        inventario.caficultorIdentificacionAplicada,
      tipoCompraNombreAplicado: inventario.tipoCompraNombreAplicado,
      tipoCompraCodigoAplicado: inventario.tipoCompraCodigoAplicado,
      variedadNombreAplicado: inventario.variedadNombreAplicado,
      variedadCodigoAplicado: inventario.variedadCodigoAplicado,
      requiereSecadoAplicado: inventario.requiereSecadoAplicado,
      pesoInicialKg: inventario.pesoInicialKg,
    },
    inventario,
    secados: [...detalle.secados],
    movimientos: [...detalle.movimientos],
    consumosLote: [],
    eventos: [],
  };
}
