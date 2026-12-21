import type { EstadoCatalogoCafe } from './types';
import type { EstadoComision } from '@/lib/ventas/comisiones';

export type ValidationErrors<T> = Partial<Record<keyof T, string>>;

export type ChipColor = 'default' | 'info' | 'success' | 'warning' | 'error';

export function parseDecimalInput(value: string): number | null {
  const normalized = value.trim().replace(',', '.');
  if (!normalized) return null;
  const parsed = Number(normalized);
  return Number.isFinite(parsed) ? parsed : null;
}

export function hasMaxDecimals(value: number, decimals: number): boolean {
  const factor = 10 ** decimals;
  return Math.abs(value * factor - Math.round(value * factor)) < 1e-6;
}

export function toDateInputValue(value?: string | null): string {
  if (!value) return '';
  const match = /^(\d{4}-\d{2}-\d{2})/.exec(value);
  return match ? match[1] : '';
}

export function todayDateInput(): string {
  return new Date().toISOString().slice(0, 10);
}

export function estadoCatalogoKey(estado: EstadoCatalogoCafe): string {
  switch (estado) {
    case 1:
      return 'statusActive';
    case 2:
      return 'statusInactive';
    default:
      return 'statusDeleted';
  }
}

export function estadoCatalogoColor(estado: EstadoCatalogoCafe): ChipColor {
  switch (estado) {
    case 1:
      return 'success';
    case 2:
      return 'warning';
    default:
      return 'default';
  }
}

export function estadoComisionKey(estado: EstadoComision): string {
  switch (estado) {
    case 1:
      return 'statusPending';
    case 2:
      return 'statusPaid';
    default:
      return 'statusAnnulled';
  }
}

export function estadoComisionColor(estado: EstadoComision): ChipColor {
  switch (estado) {
    case 1:
      return 'warning';
    case 2:
      return 'success';
    default:
      return 'default';
  }
}

export function esModalidadPorcentual(modalidad: number): boolean {
  return modalidad === 1 || modalidad === 4;
}

const MODALIDAD_COMISION_KEYS: Record<number, string> = {
  1: 'modalityPercentageSale',
  2: 'modalityFixedSale',
  3: 'modalityFixedUnit',
  4: 'modalityPercentageProfit',
};

export function modalidadComisionKey(modalidad: number): string {
  return MODALIDAD_COMISION_KEYS[modalidad] ?? 'modalityPercentageSale';
}
