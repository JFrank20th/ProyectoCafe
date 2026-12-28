import {
  addDaysDateOnly,
  businessDateFromInstant,
  compareDateOnly,
  formatDateOnly,
  isValidDateOnly,
  todayBusinessDate,
} from '@/lib/fechas';

import type {
  DashboardFilter,
  DashboardPeriod,
  DashboardPeriodo,
  DashboardSectionSelection,
} from './types';

/** Códigos de período predefinidos aceptados por `GET /api/v1/dashboard/*?periodo=`. */
export const DASHBOARD_PERIODS: readonly DashboardPeriod[] = ['7d', '30d', '90d', 'mes'];

/** Opciones visibles del selector de período. */
export const DASHBOARD_FILTER_OPTIONS = [
  '7d',
  '30d',
  '90d',
  'mes',
  'personalizado',
  'todo',
] as const;

export type DashboardFilterOption = (typeof DASHBOARD_FILTER_OPTIONS)[number];

/** Período por defecto acordado con la API. */
export const DEFAULT_DASHBOARD_PERIOD: DashboardPeriod = '30d';

export const DEFAULT_DASHBOARD_FILTER: DashboardFilter = {
  mode: 'preset',
  period: DEFAULT_DASHBOARD_PERIOD,
};

/** Claves i18n (namespace `dashboard`) para cada período predefinido. */
export const DASHBOARD_PERIOD_LABEL_KEYS: Record<DashboardPeriod, string> = {
  '7d': 'period7d',
  '30d': 'period30d',
  '90d': 'period90d',
  mes: 'periodMonth',
};

/** Claves i18n (namespace `dashboard`) para cada opción del selector. */
export const DASHBOARD_FILTER_LABEL_KEYS: Record<DashboardFilterOption, string> = {
  ...DASHBOARD_PERIOD_LABEL_KEYS,
  personalizado: 'periodCustom',
  todo: 'periodAll',
};

export function isDashboardPeriod(value: unknown): value is DashboardPeriod {
  return typeof value === 'string' && (DASHBOARD_PERIODS as readonly string[]).includes(value);
}

/** Valida una fecha `YYYY-MM-DD` real, sin aceptar desbordes como 2026-02-31. */
export { isValidDateOnly };

export function isCustomRangeValid(desde: string, hasta: string): boolean {
  return isValidDateOnly(desde) && isValidDateOnly(hasta) && compareDateOnly(desde, hasta) <= 0;
}

/**
 * Construye la query string que entiende la API del Dashboard.
 * Los valores se codifican para no romper la URL con caracteres especiales.
 */
export function buildDashboardQueryString(filter: DashboardFilter): string {
  if (filter.mode === 'preset') {
    return `periodo=${encodeURIComponent(filter.period)}`;
  }

  if (filter.mode === 'all') {
    return 'periodo=todo';
  }

  return [
    'periodo=personalizado',
    `desde=${encodeURIComponent(filter.desde)}`,
    `hasta=${encodeURIComponent(filter.hasta)}`,
  ].join('&');
}

/** Clave estable para detectar cambios de filtro en efectos y cachés. */
export function dashboardFilterKey(filter: DashboardFilter): string {
  return buildDashboardQueryString(filter);
}

/** Rango inicial razonable para el modo personalizado: últimos 30 días inclusivos. */
export function getDefaultCustomRange(today?: Date): {
  desde: string;
  hasta: string;
} {
  const hasta = today ? businessDateFromInstant(today) : todayBusinessDate();
  const end = isValidDateOnly(hasta) ? hasta : todayBusinessDate();
  const start = addDaysDateOnly(end, -29);
  return { desde: start, hasta: end };
}

/**
 * Formatea el rango devuelto por la API. Las fechas son `DateOnly`, por lo que
 * se formatean sin conversión de zona horaria para evitar desplazamientos.
 */
export function formatPeriodRange(
  periodo: Pick<DashboardPeriodo, 'desde' | 'hasta'>,
  locale: string,
): string {
  const options: Intl.DateTimeFormatOptions = {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
  };
  const desde = formatDateOnly(locale, periodo.desde, options);
  const hasta = formatDateOnly(locale, periodo.hasta, options);
  if (!desde || !hasta) return '';

  if (periodo.desde === periodo.hasta) {
    return desde;
  }

  return `${desde} – ${hasta}`;
}

/**
 * Determina qué secciones puede consultar el usuario. La API sigue siendo la
 * autoridad final; esta función solo evita llamadas y tarjetas innecesarias.
 */
export function selectDashboardSections(
  has: (modulo: string, accion: string) => boolean,
): DashboardSectionSelection {
  const inventario =
    has('Inventario.Lotes', 'Ver') && has('Inventario.Existencias', 'Ver');

  return {
    ventas: has('Ventas.Ventas', 'Ver'),
    compras: has('Compras.Compras', 'Ver'),
    inventario,
    movimientos: inventario && has('Inventario.Movimientos', 'Ver'),
    clientes: has('Ventas.Clientes', 'Ver'),
  };
}

export function hasAnyDashboardSection(selection: DashboardSectionSelection): boolean {
  return Object.values(selection).some(Boolean);
}
