/**
 * Transformaciones puras para las visualizaciones del Dashboard.
 *
 * El frontend no recalcula métricas de negocio: solo alinea las series que
 * entrega la API, rellena con 0 los días sin datos y calcula proporciones de
 * presentación (barras y avance de cobro) a partir de valores ya recibidos.
 */

import type {
  CompraTipoDashboard,
  DashboardPeriodo,
  ExistenciaPresentacionDashboard,
  SerieComprasDashboard,
  SerieVentasDashboard,
  TopClienteDashboard,
  TopProductoDashboard,
  VentaEstadoPagoDashboard,
} from './types';

const DATE_ONLY_PATTERN = /^(\d{4})-(\d{2})-(\d{2})/;
const MAX_PERIOD_DAYS = 1000;

function parseDateKey(value: string): number | null {
  const match = DATE_ONLY_PATTERN.exec(value);
  if (!match) return null;

  const year = Number(match[1]);
  const month = Number(match[2]);
  const day = Number(match[3]);
  if (!Number.isInteger(year) || !Number.isInteger(month) || !Number.isInteger(day)) {
    return null;
  }

  const timestamp = Date.UTC(year, month - 1, day);
  const date = new Date(timestamp);
  if (
    date.getUTCFullYear() !== year ||
    date.getUTCMonth() !== month - 1 ||
    date.getUTCDate() !== day
  ) {
    return null;
  }

  return timestamp;
}

/** Devuelve la clave `YYYY-MM-DD` de una fecha de la API. */
export function toDateKey(value: string): string | null {
  const timestamp = parseDateKey(value);
  if (timestamp === null) return null;
  return new Date(timestamp).toISOString().slice(0, 10);
}

function keyToTimestamp(key: string): number {
  const timestamp = parseDateKey(key);
  return timestamp ?? Number.NaN;
}

function safeAmount(value: number): number {
  return Number.isFinite(value) ? value : 0;
}

/**
 * Enumera los días inclusivos del período devuelto por la API. Usa UTC para
 * evitar desplazamientos por zona horaria o cambios de horario.
 */
export function enumeratePeriodDates(desde: string, hasta: string): string[] {
  const start = parseDateKey(desde);
  const end = parseDateKey(hasta);
  if (start === null || end === null || end < start) return [];

  const dayCount = Math.round((end - start) / 86_400_000) + 1;
  if (dayCount > MAX_PERIOD_DAYS) return [];

  const dates: string[] = [];
  for (let offset = 0; offset < dayCount; offset += 1) {
    dates.push(new Date(start + offset * 86_400_000).toISOString().slice(0, 10));
  }
  return dates;
}

function sumByDate(
  rows: ReadonlyArray<{ fecha: string; value: number }>,
): Map<string, number> {
  const totals = new Map<string, number>();

  for (const row of rows) {
    const key = toDateKey(row.fecha);
    if (!key) continue;
    totals.set(key, (totals.get(key) ?? 0) + safeAmount(row.value));
  }

  return totals;
}

export type SalesTrendDataset = {
  /** Días inclusivos del período, en orden ascendente. */
  fechas: string[];
  /** Monto diario de ventas; `null` si la sección no está disponible. */
  ventas: Array<number | null>;
  /** Monto diario de compras; `null` si la sección no está disponible. */
  compras: Array<number | null>;
  hasVentas: boolean;
  hasCompras: boolean;
  totalVentas: number | null;
  totalCompras: number | null;
  /** `true` solo cuando al menos una serie disponible tiene algún monto > 0. */
  hasData: boolean;
};

export type BuildSalesTrendOptions = {
  periodo: Pick<DashboardPeriodo, 'desde' | 'hasta'> | null;
  /** Serie de ventas recibida; `null` si no hay permiso o falló la sección. */
  ventas: readonly SerieVentasDashboard[] | null | undefined;
  /** Serie de compras recibida; `null` si no hay permiso o falló la sección. */
  compras: readonly SerieComprasDashboard[] | null | undefined;
};

/**
 * Alinea las series de ventas y compras por día.
 *
 * - Respeta el orden ascendente de fechas.
 * - Si la API omite un día dentro del período, se rellena con 0 (nunca con
 *   datos inventados ni con el valor de otro día).
 * - La serie de una sección sin datos disponibles queda en `null` para que el
 *   gráfico no dibuje una línea en cero.
 */
export function buildSalesTrendDataset({
  periodo,
  ventas,
  compras,
}: BuildSalesTrendOptions): SalesTrendDataset {
  const ventasDisponibles = ventas !== null && ventas !== undefined;
  const comprasDisponibles = compras !== null && compras !== undefined;

  const ventasPorFecha = sumByDate(
    (ventas ?? []).map((row) => ({ fecha: row.fecha, value: row.monto })),
  );
  const comprasPorFecha = sumByDate(
    (compras ?? []).map((row) => ({ fecha: row.fecha, value: row.total })),
  );

  let fechas = periodo ? enumeratePeriodDates(periodo.desde, periodo.hasta) : [];

  if (fechas.length === 0) {
    const keys = new Set<string>([...ventasPorFecha.keys(), ...comprasPorFecha.keys()]);
    fechas = Array.from(keys)
      .filter((key) => Number.isFinite(keyToTimestamp(key)))
      .sort((a, b) => keyToTimestamp(a) - keyToTimestamp(b));
  }

  const ventasValues = fechas.map((fecha) =>
    ventasDisponibles ? (ventasPorFecha.get(fecha) ?? 0) : null,
  );
  const comprasValues = fechas.map((fecha) =>
    comprasDisponibles ? (comprasPorFecha.get(fecha) ?? 0) : null,
  );

  const totalVentas = ventasDisponibles
    ? ventasValues.reduce<number>((total, value) => total + (value ?? 0), 0)
    : null;
  const totalCompras = comprasDisponibles
    ? comprasValues.reduce<number>((total, value) => total + (value ?? 0), 0)
    : null;

  return {
    fechas,
    ventas: ventasValues,
    compras: comprasValues,
    hasVentas: ventasDisponibles,
    hasCompras: comprasDisponibles,
    totalVentas,
    totalCompras,
    hasData:
      (ventasDisponibles && ventasValues.some((value) => (value ?? 0) > 0)) ||
      (comprasDisponibles && comprasValues.some((value) => (value ?? 0) > 0)),
  };
}

/**
 * Avance de cobro de las ventas del período. Devuelve `null` cuando no hay
 * facturación real; nunca se muestra una barra contra un denominador inventado.
 */
export function calculateCollectionPercentage(
  cobrado: number,
  facturado: number,
): number | null {
  if (!Number.isFinite(cobrado) || !Number.isFinite(facturado) || facturado <= 0) {
    return null;
  }

  return Math.max(0, (cobrado / facturado) * 100);
}

/** Porcentaje relativo a un máximo; se usa solo para el ancho visual de barras. */
export function relativePercentage(value: number, max: number): number {
  if (!Number.isFinite(value) || !Number.isFinite(max) || max <= 0) return 0;
  return Math.max(0, Math.min(100, (value / max) * 100));
}

/**
 * Ordena los estados de pago por su código y conserva exactamente las filas
 * que devolvió la API. No agrega estados con cantidad 0.
 */
export function orderPaymentStatuses(
  rows: readonly VentaEstadoPagoDashboard[],
): VentaEstadoPagoDashboard[] {
  return rows
    .filter(
      (row) =>
        Number.isFinite(row.estado) &&
        Number.isFinite(row.cantidad) &&
        Number.isFinite(row.monto),
    )
    .slice()
    .sort((a, b) => a.estado - b.estado);
}

export type TopClientBar = TopClienteDashboard & {
  relativePercent: number;
};

/** Conserva el orden de la API y calcula la barra relativa al mayor total. */
export function buildTopClientBars(
  rows: readonly TopClienteDashboard[],
): TopClientBar[] {
  const max = rows.reduce((current, row) => Math.max(current, safeAmount(row.total)), 0);

  return rows.map((row) => ({
    ...row,
    total: safeAmount(row.total),
    relativePercent: relativePercentage(row.total, max),
  }));
}

export type TopProductBar = TopProductoDashboard & {
  key: string;
  label: string;
  relativePercent: number;
};

/** Conserva el orden de la API y compone la etiqueta presentación · tipo. */
export function buildTopProductBars(
  rows: readonly TopProductoDashboard[],
): TopProductBar[] {
  const max = rows.reduce((current, row) => Math.max(current, safeAmount(row.total)), 0);

  return rows.map((row) => {
    const presentacion = row.presentacion.trim();
    const tipoCafe = row.tipoCafe.trim();
    const label = tipoCafe ? `${presentacion} · ${tipoCafe}` : presentacion;

    return {
      ...row,
      total: safeAmount(row.total),
      key: `${presentacion}::${tipoCafe}`,
      label,
      relativePercent: relativePercentage(row.total, max),
    };
  });
}

export type PurchaseTypeBar = CompraTipoDashboard & {
  key: string;
  label: string;
  relativePercent: number;
};

/** Conserva el orden de la API y calcula la barra relativa al mayor total. */
export function buildPurchaseTypeBars(
  rows: readonly CompraTipoDashboard[],
): PurchaseTypeBar[] {
  const max = rows.reduce((current, row) => Math.max(current, safeAmount(row.total)), 0);

  return rows.map((row, index) => {
    const label = row.tipo.trim();

    return {
      ...row,
      tipo: label,
      total: safeAmount(row.total),
      kg: safeAmount(row.kg),
      key: label ? `${label}::${index}` : `tipo-${index}`,
      label,
      relativePercent: relativePercentage(row.total, max),
    };
  });
}

export type PresentationBar = ExistenciaPresentacionDashboard & {
  key: string;
  label: string;
  /** Proporción visual frente a la presentación con más paquetes. */
  relativePercent: number;
  /** Participación de esta presentación en el total de paquetes. */
  sharePercent: number;
};

function safePackages(value: number): number {
  return Number.isFinite(value) ? Math.max(0, Math.trunc(value)) : 0;
}

/**
 * Tarjetas de paquetes disponibles por presentación.
 *
 * Se ordenan de mayor a menor cantidad de paquetes para priorizar lo que más
 * hay disponible para vender. Las proporciones usan paquetes, no kg ni un
 * stock mínimo inexistente.
 */
export function buildPresentationBars(
  rows: readonly ExistenciaPresentacionDashboard[],
): PresentationBar[] {
  const normalized = rows.map((row, index) => {
    const label = row.presentacion.trim();

    return {
      ...row,
      presentacion: label,
      paquetes: safePackages(row.paquetes),
      kg: safeAmount(row.kg),
      key: label ? `${label}::${index}` : `presentacion-${index}`,
      label,
      originalIndex: index,
    };
  });

  const total = normalized.reduce((current, row) => current + row.paquetes, 0);
  const max = normalized.reduce((current, row) => Math.max(current, row.paquetes), 0);

  return normalized
    .slice()
    .sort((a, b) => b.paquetes - a.paquetes || a.originalIndex - b.originalIndex)
    .map((row) => ({
      presentacion: row.presentacion,
      paquetes: row.paquetes,
      kg: row.kg,
      key: row.key,
      label: row.label,
      relativePercent: relativePercentage(row.paquetes, max),
      sharePercent: total > 0 ? Math.max(0, Math.min(100, (row.paquetes / total) * 100)) : 0,
    }));
}

/**
 * Presentaciones con al menos un paquete disponible para la venta.
 * Conserva el orden de mayor a menor cantidad de paquetes.
 */
export function buildAvailablePresentationBars(
  rows: readonly ExistenciaPresentacionDashboard[],
): PresentationBar[] {
  return buildPresentationBars(rows).filter((row) => row.paquetes > 0);
}

export type DryingProgress = {
  /** `null` cuando no hay compras que requieran secado. */
  percentage: number | null;
  completadas: number;
  pendientes: number;
  total: number;
};

/**
 * Progreso real del secado: completadas / (completadas + pendientes). No usa
 * una meta ni un denominador inventado.
 */
export function buildDryingProgress(
  completadas: number,
  pendientes: number,
): DryingProgress {
  const completed = Number.isFinite(completadas) ? Math.max(0, Math.trunc(completadas)) : 0;
  const pending = Number.isFinite(pendientes) ? Math.max(0, Math.trunc(pendientes)) : 0;
  const total = completed + pending;

  return {
    percentage: total > 0 ? (completed / total) * 100 : null,
    completadas: completed,
    pendientes: pending,
    total,
  };
}
