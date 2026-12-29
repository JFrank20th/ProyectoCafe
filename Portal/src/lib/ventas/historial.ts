export type HistorialQueryValue = string | number;

export type VentasHistorialFiltros = {
  numeroVenta?: string | null;
  clienteIds?: readonly HistorialQueryValue[] | null;
  loteCafeIds?: readonly HistorialQueryValue[] | null;
  estados?: readonly HistorialQueryValue[] | null;
  estadosPago?: readonly HistorialQueryValue[] | null;
  estadosEntrega?: readonly HistorialQueryValue[] | null;
  fechaDesde?: string | null;
  fechaHasta?: string | null;
  pagina?: number | string | null;
  tamanoPagina?: number | string | null;
};

/** Código del backend para el estado de pago "Sin cobro". */
export const ESTADO_PAGO_SIN_COBRO = '4';

function appendMultiValue(
  params: URLSearchParams,
  key: string,
  values: readonly HistorialQueryValue[] | null | undefined,
) {
  for (const rawValue of values ?? []) {
    const value = String(rawValue).trim();
    if (value) params.append(key, value);
  }
}

function appendPositiveInteger(
  params: URLSearchParams,
  key: string,
  rawValue: number | string | null | undefined,
) {
  if (rawValue === null || rawValue === undefined) return;
  const value = typeof rawValue === 'string' ? rawValue.trim() : rawValue;
  if (value === '') return;
  const parsed = Number(value);
  if (!Number.isInteger(parsed) || parsed < 1) return;
  params.set(key, String(parsed));
}

/**
 * Construye la query string del historial de ventas. Cada valor de un filtro
 * múltiple se envía como parámetro repetido y una lista vacía no genera
 * parámetros (el backend interpreta la ausencia como "Todos").
 */
export function buildVentasHistorialQuery(filtros: VentasHistorialFiltros): string {
  const params = new URLSearchParams();
  const numeroVenta = filtros.numeroVenta?.trim();
  const fechaDesde = filtros.fechaDesde?.trim();
  const fechaHasta = filtros.fechaHasta?.trim();

  if (numeroVenta) params.set('numeroVenta', numeroVenta);
  appendMultiValue(params, 'clienteId', filtros.clienteIds);
  appendMultiValue(params, 'loteCafeId', filtros.loteCafeIds);
  appendMultiValue(params, 'estado', filtros.estados);
  appendMultiValue(params, 'estadoPago', filtros.estadosPago);
  appendMultiValue(params, 'estadoEntrega', filtros.estadosEntrega);
  if (fechaDesde) params.set('fechaDesde', fechaDesde);
  if (fechaHasta) params.set('fechaHasta', fechaHasta);
  appendPositiveInteger(params, 'pagina', filtros.pagina);
  appendPositiveInteger(params, 'tamanoPagina', filtros.tamanoPagina);

  return params.toString();
}
