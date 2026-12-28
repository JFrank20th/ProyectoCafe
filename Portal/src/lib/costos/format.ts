import {
  formatBusinessDate,
  formatInstant,
  isValidDateOnly,
  todayBusinessDate,
} from '@/lib/fechas';

const CURRENCY = 'COP';

export function formatCop(
  locale: string,
  value: number | null | undefined,
  fractionDigits = 2,
): string {
  if (value === null || value === undefined || !Number.isFinite(value)) return '-';
  return new Intl.NumberFormat(locale, {
    style: 'currency',
    currency: CURRENCY,
    minimumFractionDigits: fractionDigits,
    maximumFractionDigits: fractionDigits,
  }).format(value);
}

export function formatKg(locale: string, value: number | null | undefined): string {
  if (value === null || value === undefined || !Number.isFinite(value)) return '-';
  return `${new Intl.NumberFormat(locale, {
    minimumFractionDigits: 0,
    maximumFractionDigits: 3,
  }).format(value)} kg`;
}

export function formatPercent(
  locale: string,
  value: number | null | undefined,
  decimals = 2,
): string {
  if (value === null || value === undefined || !Number.isFinite(value)) return '-';
  return `${new Intl.NumberFormat(locale, {
    minimumFractionDigits: 0,
    maximumFractionDigits: decimals,
  }).format(value)} %`;
}

export const formatPorcentaje = formatPercent;

export function formatNumber(locale: string, value: number | null | undefined): string {
  if (value === null || value === undefined || !Number.isFinite(value)) return '-';
  return new Intl.NumberFormat(locale, { maximumFractionDigits: 4 }).format(value);
}

export const formatNumero = formatNumber;

export function formatCostDate(locale: string, value?: string | null): string {
  if (!value) return '-';
  const formatted = formatBusinessDate(locale, value, { dateStyle: 'medium' });
  return formatted || '-';
}

export function todayIsoDate(): string {
  return todayBusinessDate();
}

export const formatFecha = formatCostDate;

export function formatFechaHora(locale: string, value?: string | null): string {
  if (!value) return '-';
  const trimmed = value.trim();
  if (isValidDateOnly(trimmed)) {
    return formatBusinessDate(locale, trimmed, { dateStyle: 'medium' }) || '-';
  }
  const formatted = formatInstant(locale, value, {
    dateStyle: 'medium',
    timeStyle: 'short',
    hourCycle: 'h23',
  });
  return formatted || '-';
}
