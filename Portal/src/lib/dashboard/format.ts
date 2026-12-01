/**
 * Formato de presentación del Dashboard.
 *
 * Los importes llegan ya calculados desde la API. Estas funciones no hacen
 * operaciones de negocio: solo convierten números a texto localizado.
 */

function toFiniteNumber(value: number): number {
  return Number.isFinite(value) ? value : 0;
}

const currencySymbolCache = new Map<string, string>();

function getCurrencySymbol(locale: string): string {
  const cached = currencySymbolCache.get(locale);
  if (cached) return cached;

  const parts = new Intl.NumberFormat(locale, {
    style: 'currency',
    currency: 'COP',
    currencyDisplay: 'narrowSymbol',
    maximumFractionDigits: 0,
  }).formatToParts(0);

  const symbol = parts.find((part) => part.type === 'currency')?.value ?? '$';
  currencySymbolCache.set(locale, symbol);
  return symbol;
}

/** COP completo, sin decimales, para tablas y tooltips. */
export function formatCop(locale: string, value: number): string {
  return new Intl.NumberFormat(locale, {
    style: 'currency',
    currency: 'COP',
    currencyDisplay: 'narrowSymbol',
    minimumFractionDigits: 0,
    maximumFractionDigits: 0,
  }).format(toFiniteNumber(value));
}

/**
 * COP compacto para KPI: `$12,4 M`. El valor completo debe exponerse en el
 * `aria-label` o en el tooltip.
 */
export function formatCopCompact(locale: string, value: number): string {
  const number = toFiniteNumber(value);
  const absolute = Math.abs(number);

  let divisor = 1;
  let suffix = '';

  if (absolute >= 1_000_000_000) {
    divisor = 1_000_000_000;
    suffix = 'B';
  } else if (absolute >= 1_000_000) {
    divisor = 1_000_000;
    suffix = 'M';
  } else if (absolute >= 1_000) {
    divisor = 1_000;
    suffix = 'K';
  }

  const formatted = new Intl.NumberFormat(locale, {
    minimumFractionDigits: 0,
    maximumFractionDigits: 1,
  }).format(number / divisor);

  return `${getCurrencySymbol(locale)}${formatted}${suffix ? ` ${suffix}` : ''}`;
}

/** Kilogramos con hasta tres decimales y sin ceros innecesarios. */
export function formatKg(locale: string, value: number): string {
  return new Intl.NumberFormat(locale, {
    style: 'unit',
    unit: 'kilogram',
    unitDisplay: 'short',
    minimumFractionDigits: 0,
    maximumFractionDigits: 3,
  }).format(toFiniteNumber(value));
}

/** Conteos enteros (paquetes, lotes, ventas). */
export function formatInteger(locale: string, value: number): string {
  return new Intl.NumberFormat(locale, {
    minimumFractionDigits: 0,
    maximumFractionDigits: 0,
  }).format(toFiniteNumber(value));
}

/**
 * Porcentaje a partir de un valor ya expresado en puntos porcentuales
 * (27.5 significa 27,5 %).
 */
export function formatPercent(locale: string, value: number, fractionDigits = 1): string {
  const digits = Math.max(0, Math.min(2, fractionDigits));
  const formatted = new Intl.NumberFormat(locale, {
    minimumFractionDigits: digits,
    maximumFractionDigits: digits,
  }).format(toFiniteNumber(value));

  return `${formatted} %`;
}

/**
 * Texto de variación con signo. Devuelve `null` cuando la API no tiene base de
 * comparación; la UI debe mostrar "Sin comparación", nunca `0 %`.
 */
export function formatVariation(
  locale: string,
  value: number | null | undefined,
): string | null {
  if (value === null || value === undefined || !Number.isFinite(value)) {
    return null;
  }

  const sign = value > 0 ? '+' : '';
  return `${sign}${formatPercent(locale, value, 1)}`;
}

export type VariationDirection = 'up' | 'down' | 'flat' | 'none';

export function getVariationDirection(
  value: number | null | undefined,
): VariationDirection {
  if (value === null || value === undefined || !Number.isFinite(value)) return 'none';
  if (value > 0) return 'up';
  if (value < 0) return 'down';
  return 'flat';
}

/**
 * Fecha legible para tablas, ejes y tooltips.
 *
 * Las fechas `DateOnly` de la API (`YYYY-MM-DD`) se interpretan como UTC para
 * que no cambien de día según la zona horaria del navegador. Las marcas de
 * tiempo completas usan la zona local, igual que el módulo de Ventas.
 */
export function formatDate(
  locale: string,
  value: string | Date | number | null | undefined,
  options: Intl.DateTimeFormatOptions = { dateStyle: 'medium' },
): string {
  if (value === null || value === undefined) return '';

  let date: Date;
  let timeZone = options.timeZone;

  if (typeof value === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(value)) {
    const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value);
    if (!match) return '';
    date = new Date(Date.UTC(Number(match[1]), Number(match[2]) - 1, Number(match[3])));
    timeZone = timeZone ?? 'UTC';
  } else {
    date = value instanceof Date ? value : new Date(value);
  }

  if (Number.isNaN(date.getTime())) return '';

  return new Intl.DateTimeFormat(locale, { ...options, timeZone }).format(date);
}

/** Hora local de la última actualización. */
export function formatTime(
  locale: string,
  value: Date | string | number | null | undefined,
): string {
  if (value === null || value === undefined) return '';

  const date = value instanceof Date ? value : new Date(value);
  if (Number.isNaN(date.getTime())) return '';

  return new Intl.DateTimeFormat(locale, {
    hour: '2-digit',
    minute: '2-digit',
  }).format(date);
}
