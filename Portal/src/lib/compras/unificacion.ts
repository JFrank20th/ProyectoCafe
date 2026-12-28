import {
  derivarEstadoUnificadoCompra,
  toDateOnly,
  type CompraCafeResumen,
  type EstadoUnificadoCompraCafe,
  type InventarioCompraCafeResumen,
} from '@/lib/compras/cafe';
import {
  compareDateOnly,
  isDateOnlyBefore,
  isValidDateOnly,
} from '@/lib/fechas';

export type FilaCompraUnificada = {
  compraCafeId: number;
  compra: CompraCafeResumen | null;
  inventario: InventarioCompraCafeResumen | null;
};

export type FiltrosCompraUnificados = {
  numero: string;
  caficultorId: string;
  tipoCompraCafeId: string;
  variedadCafeId: string;
  estado: 'all' | EstadoUnificadoCompraCafe;
  fechaDesde: string;
  fechaHasta: string;
  soloDisponibles: boolean;
};

export function filtrosVacios(): FiltrosCompraUnificados {
  return {
    numero: '',
    caficultorId: 'all',
    tipoCompraCafeId: 'all',
    variedadCafeId: 'all',
    estado: 'all',
    fechaDesde: '',
    fechaHasta: '',
    soloDisponibles: false,
  };
}

export function combinarFilas(
  compras?: readonly CompraCafeResumen[] | null,
  inventario?: readonly InventarioCompraCafeResumen[] | null,
): FilaCompraUnificada[] {
  const comprasPorId = new Map<number, CompraCafeResumen>();
  for (const compra of compras ?? []) {
    if (!comprasPorId.has(compra.compraCafeId)) {
      comprasPorId.set(compra.compraCafeId, compra);
    }
  }

  const inventarioPorId = new Map<number, InventarioCompraCafeResumen>();
  for (const item of inventario ?? []) {
    if (!inventarioPorId.has(item.compraCafeId)) {
      inventarioPorId.set(item.compraCafeId, item);
    }
  }

  const filas: FilaCompraUnificada[] = [];
  const idsAgregados = new Set<number>();

  for (const compra of compras ?? []) {
    if (idsAgregados.has(compra.compraCafeId)) continue;
    idsAgregados.add(compra.compraCafeId);
    filas.push({
      compraCafeId: compra.compraCafeId,
      compra: comprasPorId.get(compra.compraCafeId) ?? null,
      inventario: inventarioPorId.get(compra.compraCafeId) ?? null,
    });
  }

  for (const item of inventario ?? []) {
    if (idsAgregados.has(item.compraCafeId)) continue;
    idsAgregados.add(item.compraCafeId);
    filas.push({
      compraCafeId: item.compraCafeId,
      compra: null,
      inventario: inventarioPorId.get(item.compraCafeId) ?? null,
    });
  }

  return filas;
}

function coincideId(valor: number | null | undefined, filtro: string): boolean {
  if (filtro === 'all') return true;
  if (valor === null || valor === undefined) return false;
  return String(valor) === filtro;
}

export function filtrarFilas(
  filas: readonly FilaCompraUnificada[],
  filtros: FiltrosCompraUnificados,
): FilaCompraUnificada[] {
  const numero = filtros.numero.trim().replace(/^#/, '');

  return filas.filter((fila) => {
    const fuente = fila.compra ?? fila.inventario;

    if (numero) {
      if (!fuente) return false;
      if (!String(fuente.numeroCompra).includes(numero)) return false;
    }

    if (filtros.caficultorId !== 'all') {
      if (!fuente || !coincideId(fuente.caficultorId, filtros.caficultorId)) return false;
    }

    if (filtros.tipoCompraCafeId !== 'all') {
      if (!fuente || !coincideId(fuente.tipoCompraCafeId, filtros.tipoCompraCafeId)) {
        return false;
      }
    }

    if (filtros.variedadCafeId !== 'all') {
      if (!fuente || !coincideId(fuente.variedadCafeId, filtros.variedadCafeId)) {
        return false;
      }
    }

    if (filtros.estado !== 'all') {
      if (!fila.inventario) return false;
      const estado = derivarEstadoUnificadoCompra(fila.inventario.estado);
      if (estado !== filtros.estado) return false;
    }

    if (filtros.fechaDesde || filtros.fechaHasta) {
      if (!fuente || !fuente.fechaCompra) return false;
      const fecha = toDateOnly(fuente.fechaCompra);
      if (!isValidDateOnly(fecha)) return false;
      if (
        filtros.fechaDesde &&
        isValidDateOnly(filtros.fechaDesde) &&
        isDateOnlyBefore(fecha, filtros.fechaDesde)
      ) {
        return false;
      }
      if (
        filtros.fechaHasta &&
        isValidDateOnly(filtros.fechaHasta) &&
        compareDateOnly(fecha, filtros.fechaHasta) > 0
      ) {
        return false;
      }
    }

    if (filtros.soloDisponibles) {
      if (!fila.inventario || !(fila.inventario.pesoDisponibleKg > 0.001)) {
        return false;
      }
    }

    return true;
  });
}
