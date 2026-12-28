/**
 * Utilidades centrales de fecha y hora del Portal.
 *
 * - Los instantes ISO 8601 (con `Z` u offset) se muestran siempre en la zona
 *   fija del negocio, America/Bogota.
 * - Las fechas de negocio (`YYYY-MM-DD`) representan un día calendario y se
 *   formatean/comparan sin conversión de zona horaria.
 */

export const BUSINESS_TIME_ZONE = 'America/Bogota';

export type DateOnlyParts = {
  year: number;
  month: number;
  day: number;
};

const DATE_ONLY_PATTERN = /^(\d{4})-(\d{2})-(\d{2})$/;

function pad2(value: number): string {
  return String(value).padStart(2, '0');
}

export function parseDateOnly(value: string | null | undefined): DateOnlyParts | null {
  if (typeof value !== 'string') return null;

  const match = DATE_ONLY_PATTERN.exec(value.trim());
  if (!match) return null;

  const year = Number(match[1]);
  const month = Number(match[2]);
  const day = Number(match[3]);
  if (!Number.isInteger(year) || !Number.isInteger(month) || !Number.isInteger(day)) {
    return null;
  }

  const date = new Date(Date.UTC(year, month - 1, day));
  if (
    Number.isNaN(date.getTime()) ||
    date.getUTCFullYear() !== year ||
    date.getUTCMonth() !== month - 1 ||
    date.getUTCDate() !== day
  ) {
    return null;
  }

  return { year, month, day };
}

/** Valida que el valor sea una fecha de negocio real `YYYY-MM-DD`. */
export function isValidDateOnly(value: unknown): boolean {
  return typeof value === 'string' && parseDateOnly(value) !== null;
}

export const isDateOnly = isValidDateOnly;

function partsToDateOnly(parts: DateOnlyParts): string {
  return `${String(parts.year).padStart(4, '0')}-${pad2(parts.month)}-${pad2(parts.day)}`;
}

/**
 * Extrae la parte de fecha `YYYY-MM-DD` de un valor que empieza con una fecha
 * de negocio válida (por ejemplo, respuestas antiguas con `T...`). No convierte
 * de zona horaria.
 */
export function extractDateOnly(value: string | null | undefined): string {
  if (!value) return '';
  const trimmed = value.trim();
  const candidate = trimmed.length > 10 ? trimmed.slice(0, 10) : trimmed;
  return isValidDateOnly(candidate) ? candidate : '';
}

/** Fecha de negocio actual (`YYYY-MM-DD`) en America/Bogota. */
export function todayBusinessDate(now: Date | string | number = new Date()): string {
  return businessDateFromInstant(now);
}

/**
 * Normaliza un valor a fecha de negocio `YYYY-MM-DD`: las fechas DateOnly se
 * conservan tal cual y los instantes se convierten en America/Bogota.
 */
export function toBusinessDateString(
  value: Date | string | number | null | undefined,
): string | null {
  if (value === null || value === undefined) return null;
  if (typeof value === 'string') {
    const trimmed = value.trim();
    if (!trimmed) return null;
    if (isValidDateOnly(trimmed)) return trimmed;
  }
  const date = value instanceof Date ? value : parseInstantDate(value);
  if (!date || Number.isNaN(date.getTime())) return null;
  const result = businessDateFromInstant(date);
  return result || null;
}

/** Convierte un instante a su fecha de negocio (`YYYY-MM-DD`) en America/Bogota. */
export function businessDateFromInstant(value: Date | string | number): string {
  const date = value instanceof Date ? value : parseInstantDate(value);
  if (!date || Number.isNaN(date.getTime())) return '';

  const parts = new Intl.DateTimeFormat('en-US', {
    timeZone: BUSINESS_TIME_ZONE,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).formatToParts(date);

  const get = (type: Intl.DateTimeFormatPartTypes) =>
    parts.find((part) => part.type === type)?.value ?? '';

  const year = get('year');
  const month = get('month');
  const day = get('day');
  if (!year || !month || !day) return '';

  return `${year}-${month}-${day}`;
}

function parseInstantDate(value: Date | string | number): Date | null {
  if (value instanceof Date) {
    return Number.isNaN(value.getTime()) ? null : value;
  }

  if (typeof value === 'number') {
    const date = new Date(value);
    return Number.isNaN(date.getTime()) ? null : date;
  }

  if (typeof value !== 'string') return null;

  let raw = value.trim();
  if (!raw || isValidDateOnly(raw)) return null;

  if (/^\d{4}-\d{2}-\d{2}[T ]\d{2}:\d{2}(?::\d{2}(?:\.\d+)?)?$/.test(raw)) {
    raw = `${raw.replace(' ', 'T')}Z`;
  } else if (
    /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}/.test(raw) &&
    !/(?:[zZ]|[+-]\d{2}:?\d{2})$/.test(raw)
  ) {
    raw = `${raw}Z`;
  }

  const date = new Date(raw);
  return Number.isNaN(date.getTime()) ? null : date;
}

/**
 * Formatea un instante ISO con zona fija America/Bogota. Si no se pasan
 * opciones, usa fecha numérica de 4 dígitos y hora de 24 horas con minutos:
 * `27/12/2026 17:36`.
 */
export function formatInstant(
  locale: string,
  value: string | Date | number | null | undefined,
  options?: Intl.DateTimeFormatOptions,
): string {
  if (value === null || value === undefined) return '';
  if (typeof value === 'string' && value.trim() === '') return '';

  if (typeof value === 'string' && isValidDateOnly(value.trim())) {
    return formatDateOnly(locale, value.trim(), options ?? { dateStyle: 'medium' });
  }

  const date = parseInstantDate(value);
  if (!date) return '';

  const resolvedLocale = locale || 'es-CO';

  try {
    if (options && Object.keys(options).length > 0) {
      return new Intl.DateTimeFormat(resolvedLocale, {
        ...options,
        timeZone: BUSINESS_TIME_ZONE,
      }).format(date);
    }

    const dateText = new Intl.DateTimeFormat(resolvedLocale, {
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
      timeZone: BUSINESS_TIME_ZONE,
    }).format(date);
    const timeText = new Intl.DateTimeFormat(resolvedLocale, {
      hour: '2-digit',
      minute: '2-digit',
      hourCycle: 'h23',
      timeZone: BUSINESS_TIME_ZONE,
    }).format(date);
    return `${dateText} ${timeText}`;
  } catch {
    return '';
  }
}

/**
 * Formatea una fecha de negocio `YYYY-MM-DD` sin convertir zona horaria ni
 * cambiar de día. El cálculo se hace en calendario UTC fijo para que el
 * resultado sea independiente de la zona del navegador.
 */
export function formatDateOnly(
  locale: string,
  value: string | null | undefined,
  options: Intl.DateTimeFormatOptions = { dateStyle: 'medium' },
): string {
  if (!value) return '';

  const parts = parseDateOnly(value);
  if (!parts) return '';

  const date = new Date(Date.UTC(parts.year, parts.month - 1, parts.day));
  try {
    return new Intl.DateTimeFormat(locale || 'es-CO', {
      ...options,
      timeZone: 'UTC',
    }).format(date);
  } catch {
    return '';
  }
}

/**
 * Formatea un valor que puede ser fecha de negocio o instante. Las fechas
 * `YYYY-MM-DD` se tratan como DateOnly; los instantes se muestran en Bogotá.
 */
export function formatBusinessDate(
  locale: string,
  value: string | Date | number | null | undefined,
  options: Intl.DateTimeFormatOptions = { dateStyle: 'medium' },
): string {
  if (value === null || value === undefined) return '';
  if (typeof value === 'string') {
    const trimmed = value.trim();
    if (!trimmed) return '';
    if (isValidDateOnly(trimmed)) {
      return formatDateOnly(locale, trimmed, options);
    }
  }
  return formatInstant(locale, value, options);
}

/** Compara dos fechas de negocio `YYYY-MM-DD`. */
export function compareDateOnly(a: string, b: string): number {
  const left = parseDateOnly(a);
  const right = parseDateOnly(b);
  if (!left || !right) return 0;

  if (left.year !== right.year) return left.year - right.year;
  if (left.month !== right.month) return left.month - right.month;
  return left.day - right.day;
}

export function isDateOnlyBefore(a: string, b: string): boolean {
  return compareDateOnly(a, b) < 0;
}

export function isDateOnlyAfter(a: string, b: string): boolean {
  return compareDateOnly(a, b) > 0;
}

export function isDateOnlyOnOrBefore(a: string, b: string): boolean {
  return compareDateOnly(a, b) <= 0;
}

export function isDateOnlyOnOrAfter(a: string, b: string): boolean {
  return compareDateOnly(a, b) >= 0;
}

export function isDateOnlyInRange(
  value: string,
  desde?: string | null,
  hasta?: string | null,
): boolean {
  if (!isValidDateOnly(value)) return false;
  if (desde && isValidDateOnly(desde) && isDateOnlyBefore(value, desde)) return false;
  if (hasta && isValidDateOnly(hasta) && isDateOnlyAfter(value, hasta)) return false;
  return true;
}

/** Suma días calendario a una fecha `YYYY-MM-DD` sin usar zona horaria. */
export function addDaysDateOnly(value: string, days: number): string {
  const parts = parseDateOnly(value);
  if (!parts) return '';

  const date = new Date(Date.UTC(parts.year, parts.month - 1, parts.day + days));
  if (Number.isNaN(date.getTime())) return '';

  return partsToDateOnly({
    year: date.getUTCFullYear(),
    month: date.getUTCMonth() + 1,
    day: date.getUTCDate(),
  });
}

/** Suma meses calendario a una fecha `YYYY-MM-DD`, ajustando el día al último del mes. */
export function addMonthsDateOnly(value: string, months: number): string {
  const parts = parseDateOnly(value);
  if (!parts) return '';

  const totalMonths = parts.year * 12 + (parts.month - 1) + months;
  const year = Math.floor(totalMonths / 12);
  const monthIndex = ((totalMonths % 12) + 12) % 12;
  const lastDay = new Date(Date.UTC(year, monthIndex + 1, 0)).getUTCDate();
  const day = Math.min(parts.day, lastDay);

  return partsToDateOnly({ year, month: monthIndex + 1, day });
}

/** Diferencia en días calendario entre dos fechas `YYYY-MM-DD` (b - a). */
export function dateOnlyDiffInDays(a: string, b: string): number | null {
  const left = parseDateOnly(a);
  const right = parseDateOnly(b);
  if (!left || !right) return null;

  const leftUtc = Date.UTC(left.year, left.month - 1, left.day);
  const rightUtc = Date.UTC(right.year, right.month - 1, right.day);
  return Math.round((rightUtc - leftUtc) / 86_400_000);
}

function getTimeZoneOffsetMs(date: Date, timeZone: string): number {
  const parts = new Intl.DateTimeFormat('en-US', {
    timeZone,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
    hourCycle: 'h23',
  }).formatToParts(date);

  const get = (type: Intl.DateTimeFormatPartTypes) =>
    Number(parts.find((part) => part.type === type)?.value ?? 0);

  const asUtc = Date.UTC(
    get('year'),
    get('month') - 1,
    get('day'),
    get('hour'),
    get('minute'),
    get('second'),
  );
  return asUtc - date.getTime();
}

function zonedPartsToUtcDate(
  year: number,
  month: number,
  day: number,
  hour: number,
  minute: number,
  second: number,
): Date {
  const guess = Date.UTC(year, month - 1, day, hour, minute, second);
  const firstOffset = getTimeZoneOffsetMs(new Date(guess), BUSINESS_TIME_ZONE);
  const result = new Date(guess - firstOffset);
  const secondOffset = getTimeZoneOffsetMs(result, BUSINESS_TIME_ZONE);
  return secondOffset === firstOffset ? result : new Date(guess - secondOffset);
}

/** Convierte un instante a `YYYY-MM-DDTHH:mm` en America/Bogota para `datetime-local`. */
export function formatDateTimeLocalValue(
  value: string | Date | null | undefined,
): string {
  if (!value) return '';
  const date = value instanceof Date ? value : parseInstantDate(value);
  if (!date || Number.isNaN(date.getTime())) return '';

  const parts = new Intl.DateTimeFormat('en-US', {
    timeZone: BUSINESS_TIME_ZONE,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    hourCycle: 'h23',
  }).formatToParts(date);

  const get = (type: Intl.DateTimeFormatPartTypes) =>
    parts.find((part) => part.type === type)?.value ?? '';

  return `${get('year')}-${get('month')}-${get('day')}T${get('hour')}:${get('minute')}`;
}

/**
 * Interpreta un valor `datetime-local` como hora local de America/Bogota y
 * devuelve el instante ISO UTC correspondiente.
 */
export function fromBusinessDateTimeLocalValue(value: string): string | null {
  const normalized = (value ?? '').trim();
  if (!normalized) return null;

  if (/(?:[zZ]|[+-]\d{2}:?\d{2})$/.test(normalized)) {
    const parsed = new Date(normalized);
    return Number.isNaN(parsed.getTime()) ? null : parsed.toISOString();
  }

  const match =
    /^(\d{4})-(\d{2})-(\d{2})[T ](\d{2}):(\d{2})(?::(\d{2})(?:\.(\d{1,3}))?)?$/.exec(
      normalized,
    );
  if (!match) {
    const parsed = new Date(normalized);
    return Number.isNaN(parsed.getTime()) ? null : parsed.toISOString();
  }

  const year = Number(match[1]);
  const month = Number(match[2]);
  const day = Number(match[3]);
  const hour = Number(match[4]);
  const minute = Number(match[5]);
  const second = match[6] ? Number(match[6]) : 0;
  const millisecond = match[7] ? Number(match[7].padEnd(3, '0')) : 0;

  if (
    !isValidDateOnly(`${match[1]}-${match[2]}-${match[3]}`) ||
    hour > 23 ||
    minute > 59 ||
    second > 59
  ) {
    return null;
  }

  const date = zonedPartsToUtcDate(year, month, day, hour, minute, second);
  if (Number.isNaN(date.getTime())) return null;

  return new Date(date.getTime() + millisecond).toISOString();
}
