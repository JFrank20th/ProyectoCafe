import type {
  DashboardPeriod,
  DashboardPeriodo,
  DashboardSectionSelection,
} from './types';

/** Códigos aceptados por `GET /api/v1/dashboard/*?periodo=`. */
export const DASHBOARD_PERIODS: readonly DashboardPeriod[] = ['7d', '30d', '90d', 'mes'];

/** Período por defecto acordado con la API. */
export const DEFAULT_DASHBOARD_PERIOD: DashboardPeriod = '30d';

/** Claves i18n (namespace `dashboard`) para cada opción del selector. */
export const DASHBOARD_PERIOD_LABEL_KEYS: Record<DashboardPeriod, string> = {
  '7d': 'period7d',
  '30d': 'period30d',
  '90d': 'period90d',
  mes: 'periodMonth',
};

export function isDashboardPeriod(value: unknown): value is DashboardPeriod {
  return typeof value === 'string' && (DASHBOARD_PERIODS as readonly string[]).includes(value);
}

function parseDateOnly(value: string): Date | null {
  const match = /^(\d{4})-(\d{2})-(\d{2})/.exec(value);
  if (!match) return null;

  const year = Number(match[1]);
  const month = Number(match[2]);
  const day = Number(match[3]);
  if (!Number.isInteger(year) || !Number.isInteger(month) || !Number.isInteger(day)) {
    return null;
  }

  const date = new Date(Date.UTC(year, month - 1, day));
  return Number.isNaN(date.getTime()) ? null : date;
}

/**
 * Formatea el rango devuelto por la API. Las fechas son `DateOnly`, por lo que
 * se interpretan como UTC para evitar desplazamientos de zona horaria.
 */
export function formatPeriodRange(
  periodo: Pick<DashboardPeriodo, 'desde' | 'hasta'>,
  locale: string,
): string {
  const desde = parseDateOnly(periodo.desde);
  const hasta = parseDateOnly(periodo.hasta);
  if (!desde || !hasta) return '';

  const formatter = new Intl.DateTimeFormat(locale, {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
    timeZone: 'UTC',
  });

  if (periodo.desde === periodo.hasta) {
    return formatter.format(desde);
  }

  return `${formatter.format(desde)} – ${formatter.format(hasta)}`;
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
