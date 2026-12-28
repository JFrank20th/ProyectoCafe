export function formatCop(value: number | null | undefined): string {
  if (value === null || value === undefined || Number.isNaN(value)) {
    return 'Precio por confirmar';
  }

  return new Intl.NumberFormat('es-CO', {
    style: 'currency',
    currency: 'COP',
    maximumFractionDigits: 0,
  }).format(value);
}

/**
 * Utilidades centrales de fecha y hora de la tienda pública.
 *
 * - Los instantes ISO 8601 (con `Z` u offset) se muestran siempre en la zona
 *   fija del negocio, America/Bogota.
 * - Las fechas de negocio (`YYYY-MM-DD`) representan un día calendario y se
 *   formatean sin conversión de zona horaria.
 */

export const BUSINESS_TIME_ZONE = 'America/Bogota';

export type DateOnlyParts = {
  year: number;
  month: number;
  day: number;
};

const DATE_ONLY_PATTERN = /^(\d{4})-(\d{2})-(\d{2})$/;
const ISO_DATE_TIME_PATTERN =
  /^(\d{4})-(\d{2})-(\d{2})[T ](\d{2}):(\d{2})(?::(\d{2})(?:\.(\d{1,9}))?)?(?:\s*(Z|[+-]\d{2}:?\d{2}))?$/i;
const OFFSET_PATTERN = /^([+-])(\d{2}):?(\d{2})$/;

export function parseDateOnly(value: string | null | undefined): DateOnlyParts | null {
  if (typeof value !== 'string') {
    return null;
  }

  const match = DATE_ONLY_PATTERN.exec(value.trim());
  if (!match) {
    return null;
  }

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
export function isValidDateOnly(value: unknown): value is string {
  return typeof value === 'string' && parseDateOnly(value) !== null;
}

/**
 * Interpreta un instante ISO 8601 con `Z` u offset. Si un valor de fecha/hora
 * llega sin zona explícita se asume UTC para no depender de la zona local.
 * Devuelve `null` si el valor no es una fecha válida.
 */
export function parseInstantDate(
  value: string | Date | number | null | undefined,
): Date | null {
  if (value === null || value === undefined) {
    return null;
  }

  if (value instanceof Date) {
    return Number.isNaN(value.getTime()) ? null : value;
  }

  if (typeof value === 'number') {
    if (!Number.isFinite(value)) {
      return null;
    }
    const date = new Date(value);
    return Number.isNaN(date.getTime()) ? null : date;
  }

  if (typeof value !== 'string') {
    return null;
  }

  const raw = value.trim();
  if (!raw || DATE_ONLY_PATTERN.test(raw)) {
    return null;
  }

  const match = ISO_DATE_TIME_PATTERN.exec(raw);
  if (match) {
    const [, year, month, day, hourText, minuteText, secondText, fraction, zone] = match;
    if (!isValidDateOnly(`${year}-${month}-${day}`)) {
      return null;
    }

    const hour = Number(hourText);
    const minute = Number(minuteText);
    const second = secondText ? Number(secondText) : 0;
    if (hour > 23 || minute > 59 || second > 59) {
      return null;
    }

    let offset = 'Z';
    if (zone) {
      if (zone.toUpperCase() === 'Z') {
        offset = 'Z';
      } else {
        const offsetMatch = OFFSET_PATTERN.exec(zone);
        if (!offsetMatch) {
          return null;
        }
        const offsetHour = Number(offsetMatch[2]);
        const offsetMinute = Number(offsetMatch[3]);
        if (offsetHour > 23 || offsetMinute > 59) {
          return null;
        }
        offset = `${offsetMatch[1]}${offsetMatch[2]}:${offsetMatch[3]}`;
      }
    }

    const milliseconds = fraction ? `.${fraction.slice(0, 3).padEnd(3, '0')}` : '';
    const date = new Date(
      `${year}-${month}-${day}T${hourText}:${minuteText}:${secondText ?? '00'}${milliseconds}${offset}`,
    );
    return Number.isNaN(date.getTime()) ? null : date;
  }

  const fallback = new Date(raw);
  return Number.isNaN(fallback.getTime()) ? null : fallback;
}

/**
 * Formatea una fecha de negocio `YYYY-MM-DD` usando un calendario UTC fijo,
 * de modo que el día mostrado no dependa de la zona del navegador/servidor.
 */
export function formatDateOnly(
  value: string | null | undefined,
  options: Intl.DateTimeFormatOptions = {
    day: 'numeric',
    month: 'long',
    year: 'numeric',
  },
): string | null {
  const parts = parseDateOnly(value);
  if (!parts) {
    return null;
  }

  const date = new Date(Date.UTC(parts.year, parts.month - 1, parts.day));
  try {
    return new Intl.DateTimeFormat('es-CO', {
      ...options,
      timeZone: 'UTC',
    }).format(date);
  } catch {
    return null;
  }
}

export function formatDate(
  value: string | Date | number | null | undefined,
  options?: Intl.DateTimeFormatOptions,
): string | null {
  if (value === null || value === undefined) {
    return null;
  }

  if (typeof value === 'string') {
    const trimmed = value.trim();
    if (!trimmed) {
      return null;
    }
    if (isValidDateOnly(trimmed)) {
      return formatDateOnly(trimmed, options);
    }
  }

  const date = parseInstantDate(value);
  if (!date) {
    return null;
  }

  try {
    return new Intl.DateTimeFormat('es-CO', {
      day: 'numeric',
      month: 'long',
      year: 'numeric',
      ...options,
      timeZone: BUSINESS_TIME_ZONE,
    }).format(date);
  } catch {
    return null;
  }
}

/**
 * Formatea un instante ISO mostrando fecha y hora en America/Bogota. Si recibe
 * una fecha de negocio `YYYY-MM-DD`, la conserva sin conversión de zona.
 */
export function formatDateTime(
  value: string | Date | number | null | undefined,
  options?: Intl.DateTimeFormatOptions,
): string | null {
  if (value === null || value === undefined) {
    return null;
  }

  if (typeof value === 'string') {
    const trimmed = value.trim();
    if (!trimmed) {
      return null;
    }
    if (isValidDateOnly(trimmed)) {
      return formatDateOnly(trimmed, options);
    }
  }

  const date = parseInstantDate(value);
  if (!date) {
    return null;
  }

  try {
    return new Intl.DateTimeFormat('es-CO', {
      day: 'numeric',
      month: 'long',
      year: 'numeric',
      hour: '2-digit',
      minute: '2-digit',
      ...options,
      timeZone: BUSINESS_TIME_ZONE,
    }).format(date);
  } catch {
    return null;
  }
}

/** Año calendario actual en America/Bogota, independiente de la zona local. */
export function getBusinessYear(value: Date | string | number = new Date()): number | null {
  const date = parseInstantDate(value);
  if (!date) {
    return null;
  }

  const parts = new Intl.DateTimeFormat('en-US', {
    timeZone: BUSINESS_TIME_ZONE,
    year: 'numeric',
  }).formatToParts(date);
  const year = Number(parts.find((part) => part.type === 'year')?.value ?? '');
  return Number.isInteger(year) ? year : null;
}

export const PROCESS_DETAILS: Record<
  string,
  { label: string; description: string; detail: string; pattern: string }
> = {
  Lavado: {
    label: 'Lavado',
    description: 'Claridad, acidez limpia y notas florales o cítricas.',
    detail:
      'El fruto se despulpa y el mucílago se fermenta en agua antes de lavarlo. El resultado es un café transparente, de taza limpia y acidez brillante.',
    pattern: '/brand/patterns/ramas-linea.svg',
  },
  Honey: {
    label: 'Honey',
    description: 'Dulzor envolvente, cuerpo sedoso y fruta madura.',
    detail:
      'Se despulpa el fruto y se seca con parte del mucílago adherido al grano. La fermentación azucarada aporta dulzor y una textura más untuosa.',
    pattern: '/brand/patterns/espirales.svg',
  },
  Natural: {
    label: 'Natural',
    description: 'Fruta intensa, fermentos y cuerpo exuberante.',
    detail:
      'El fruto entero se seca al sol. La pulpa y el mucílago permanecen durante todo el proceso, intensificando aromas frutales y fermentados.',
    pattern: '/brand/patterns/arcos.svg',
  },
};

export function getProcessDetails(proceso: string | null | undefined) {
  if (proceso && PROCESS_DETAILS[proceso]) {
    return PROCESS_DETAILS[proceso];
  }

  return {
    label: proceso?.trim() || 'Origen',
    description: 'Un microlote seleccionado por su taza y su historia.',
    detail:
      'Cada lote se elige por su perfil de taza, su trazabilidad y el trabajo de quienes lo cultivan.',
    pattern: '/brand/patterns/grieta.svg',
  };
}
