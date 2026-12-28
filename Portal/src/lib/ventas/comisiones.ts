import { apiFetch } from '@/lib/api/client';
import { compareDateOnly, isValidDateOnly, toBusinessDateString } from '@/lib/fechas';
import type { EstadoCatalogoCafe } from '@/lib/inventario/cafe';

import { hasMaxDecimals, parseDecimalInput, toDateInputValue, todayDateInput } from '@/lib/costos/operations';

export type ModalidadComision = 1 | 2 | 3 | 4;

export type EstadoComision = 1 | 2 | 3;

export type Vendedor = {
  vendedorId: number;
  nombre: string;
  documento?: string | null;
  usuarioId?: number | null;
  reglaComisionId?: number | null;
  reglaComisionNombre?: string | null;
  estado: EstadoCatalogoCafe;
  creadoEn: string;
  actualizadoEn?: string | null;
};

export type ReglaComision = {
  reglaComisionId: number;
  nombre: string;
  modalidad: ModalidadComision;
  valor: number;
  vigenteDesde: string;
  vigenteHasta?: string | null;
  estado: EstadoCatalogoCafe;
  observacion?: string | null;
  creadoEn: string;
  actualizadoEn?: string | null;
};

export type ComisionVenta = {
  comisionVentaId: number;
  ventaId: number;
  numeroVenta?: number | null;
  vendedorId: number;
  vendedorNombre: string;
  reglaComisionId?: number | null;
  vendedorNombreAplicado: string;
  modalidadAplicada: ModalidadComision;
  valorAplicado: number;
  baseCalculo: number;
  monto: number;
  estadoComision: EstadoComision;
  fechaCalculo: string;
  fechaPago?: string | null;
  referenciaPago?: string | null;
  anuladaEn?: string | null;
  motivoAnulacion?: string | null;
  observacion?: string | null;
  creadoEn: string;
  actualizadoEn?: string | null;
};

export type UpsertVendedorPayload = {
  nombre: string;
  documento?: string | null;
  usuarioId?: number | null;
  reglaComisionId?: number | null;
  estado: EstadoCatalogoCafe;
};

export type UpsertReglaComisionPayload = {
  nombre: string;
  modalidad: ModalidadComision;
  valor: number;
  vigenteDesde: string;
  vigenteHasta?: string | null;
  estado: EstadoCatalogoCafe;
  observacion?: string | null;
};

export type ComisionVentaFiltro = {
  vendedorId?: number;
  estadoComision?: EstadoComision;
  fechaDesde?: string;
  fechaHasta?: string;
};

/** Alias usados por los componentes del módulo de costos. */
export type VendedorPayload = UpsertVendedorPayload;
export type ReglaComisionPayload = UpsertReglaComisionPayload;
export type PagoComisionPayload = {
  fechaPago?: string | null;
  referenciaPago?: string | null;
  observacion?: string | null;
};

const MODALIDAD_KEYS: Record<ModalidadComision, string> = {
  1: 'modalityPercentageSale',
  2: 'modalityFixedSale',
  3: 'modalityFixedUnit',
  4: 'modalityPercentageProfit',
};

const MODALIDAD_RESUMEN_KEYS: Record<ModalidadComision, string> = {
  1: 'ruleSummaryPercentageSale',
  2: 'ruleSummaryFixedSale',
  3: 'ruleSummaryFixedUnit',
  4: 'ruleSummaryPercentageProfit',
};

const ESTADO_COMISION_KEYS: Record<EstadoComision, string> = {
  1: 'commissionPending',
  2: 'commissionPaid',
  3: 'commissionAnnulled',
};

export type ComisionesTab = 'pending' | 'paid' | 'all';

export const DEFAULT_COMISIONES_TAB: ComisionesTab = 'pending';
export const COMISIONES_TABS: readonly ComisionesTab[] = ['pending', 'paid', 'all'];

export const MODALIDAD_COMISION_OPTIONS: readonly ModalidadComision[] = [1, 2, 3, 4];

export function modalidadComisionKey(modalidad: number): string {
  return MODALIDAD_KEYS[modalidad as ModalidadComision] ?? 'modalityPercentageSale';
}

export function reglaComisionResumenKey(modalidad: number): string {
  return (
    MODALIDAD_RESUMEN_KEYS[modalidad as ModalidadComision] ?? 'ruleSummaryPercentageSale'
  );
}

export function estadoComisionDeTab(
  tab: ComisionesTab,
): EstadoComision | undefined {
  if (tab === 'pending') return 1;
  if (tab === 'paid') return 2;
  return undefined;
}

export function estadoComisionKey(estado: number): string {
  return ESTADO_COMISION_KEYS[estado as EstadoComision] ?? 'commissionPending';
}

export function esModalidadPorcentual(modalidad: ModalidadComision): boolean {
  return modalidad === 1 || modalidad === 4;
}

export function roundMoney(value: number): number {
  return (Math.sign(value) * Math.round((Math.abs(value) + Number.EPSILON) * 100)) / 100;
}

export type CalculoComision = {
  base: number;
  monto: number;
};

/**
 * Vista previa de la comisión con las mismas fórmulas del dominio. Para
 * `PorcentajeUtilidad` el costo es obligatorio: si aún no se conoce, devuelve
 * `null` en lugar de inventar una base.
 */
export function calcularComisionVenta(input: {
  modalidad: ModalidadComision;
  valor: number;
  totalVenta: number;
  unidadesVendidas: number;
  costoProduccionAplicado?: number | null;
}): CalculoComision | null {
  const valor = Math.max(0, input.valor);
  const total = roundMoney(input.totalVenta);
  const unidades = Math.max(0, Math.trunc(input.unidadesVendidas));

  switch (input.modalidad) {
    case 1:
      return { base: total, monto: Math.max(0, roundMoney((total * valor) / 100)) };
    case 2:
      return { base: total, monto: Math.max(0, roundMoney(valor)) };
    case 3:
      return { base: unidades, monto: Math.max(0, roundMoney(valor * unidades)) };
    case 4: {
      if (input.costoProduccionAplicado === null || input.costoProduccionAplicado === undefined) {
        return null;
      }
      const base = roundMoney(total - input.costoProduccionAplicado);
      return { base, monto: Math.max(0, roundMoney((base * valor) / 100)) };
    }
    default:
      return null;
  }
}

function businessDate(value: Date | string): string {
  if (typeof value === 'string') {
    const trimmed = value.trim();
    if (isValidDateOnly(trimmed)) return trimmed;
    return toBusinessDateString(trimmed) ?? trimmed.slice(0, 10);
  }
  return toBusinessDateString(value) ?? '';
}

export function isReglaVigente(regla: ReglaComision, fecha: Date | string = new Date()): boolean {
  if (regla.estado !== 1) return false;
  const day = businessDate(fecha);
  const desde = businessDate(regla.vigenteDesde);
  const hasta = regla.vigenteHasta ? businessDate(regla.vigenteHasta) : null;
  return (
    compareDateOnly(desde, day) <= 0 &&
    (hasta === null || compareDateOnly(hasta, day) >= 0)
  );
}

export function findReglaVigente(
  reglaComisionId: number | null | undefined,
  reglas: readonly ReglaComision[],
  fecha: Date | string = new Date(),
): ReglaComision | null {
  if (!reglaComisionId) return null;
  return (
    reglas.find(
      (regla) => regla.reglaComisionId === reglaComisionId && isReglaVigente(regla, fecha),
    ) ?? null
  );
}

/**
 * Vendedores que se pueden elegir en una venta: activos y con una regla de
 * comisión vigente. Si el usuario no puede consultar las reglas, se exige al
 * menos que tenga una asignada; la API valida la vigencia al guardar.
 */
export function vendedoresSeleccionables(
  vendedores: readonly Vendedor[],
  reglas?: readonly ReglaComision[],
  fecha: Date | string = new Date(),
): Vendedor[] {
  return vendedores.filter((vendedor) => {
    if (vendedor.estado !== 1 || !vendedor.reglaComisionId) return false;
    if (!reglas) return true;
    return findReglaVigente(vendedor.reglaComisionId, reglas, fecha) !== null;
  });
}

export type VendedorFormValues = {
  nombre: string;
  documento: string;
  reglaComisionId: string;
  estado: EstadoCatalogoCafe;
};

export type ReglaComisionFormValues = {
  nombre: string;
  modalidad: number;
  valor: string;
  vigenteDesde: string;
  vigenteHasta: string;
  estado: EstadoCatalogoCafe;
  observacion: string;
};

export function validateVendedorInput(
  values: VendedorFormValues,
): Partial<Record<keyof VendedorFormValues, string>> {
  const errors: Partial<Record<keyof VendedorFormValues, string>> = {};

  const nombre = values.nombre.trim();
  if (!nombre) errors.nombre = 'required';
  else if (nombre.length > 150) errors.nombre = 'maxLength';

  if (values.documento.trim().length > 30) errors.documento = 'maxLength';
  if (![1, 2].includes(values.estado)) errors.estado = 'invalid';

  return errors;
}

export function validateReglaComisionInput(
  values: ReglaComisionFormValues,
): Partial<Record<keyof ReglaComisionFormValues, string>> {
  const errors: Partial<Record<keyof ReglaComisionFormValues, string>> = {};

  const nombre = values.nombre.trim();
  if (!nombre) errors.nombre = 'required';
  else if (nombre.length > 150) errors.nombre = 'maxLength';

  const modalidad = values.modalidad;
  if (![1, 2, 3, 4].includes(modalidad)) errors.modalidad = 'invalid';

  const valor = parseDecimalInput(values.valor);
  if (!values.valor.trim()) {
    errors.valor = 'required';
  } else if (valor === null || valor < 0) {
    errors.valor = 'invalid';
  } else if (esModalidadPorcentual(modalidad as ModalidadComision) && valor > 100) {
    errors.valor = 'percentageRange';
  } else if (!hasMaxDecimals(valor, 4)) {
    errors.valor = 'maxDecimals';
  }

  if (!values.vigenteDesde) errors.vigenteDesde = 'required';
  if (
    values.vigenteHasta &&
    values.vigenteDesde &&
    compareDateOnly(values.vigenteHasta, values.vigenteDesde) < 0
  ) {
    errors.vigenteHasta = 'dateRange';
  }

  if (values.observacion.trim().length > 250) errors.observacion = 'maxLength';
  if (![1, 2].includes(values.estado)) errors.estado = 'invalid';

  return errors;
}

export function vendedorToFormValues(vendedor?: Vendedor | null): VendedorFormValues {
  return {
    nombre: vendedor?.nombre ?? '',
    documento: vendedor?.documento ?? '',
    reglaComisionId: vendedor?.reglaComisionId ? String(vendedor.reglaComisionId) : '',
    estado: vendedor?.estado === 2 || vendedor?.estado === 3 ? 2 : 1,
  };
}

export function reglaComisionToFormValues(regla?: ReglaComision | null): ReglaComisionFormValues {
  return {
    nombre: regla?.nombre ?? '',
    modalidad: regla?.modalidad ?? 1,
    valor: regla ? String(regla.valor) : '',
    vigenteDesde: toDateInputValue(regla?.vigenteDesde) || todayDateInput(),
    vigenteHasta: toDateInputValue(regla?.vigenteHasta),
    estado: regla?.estado === 2 || regla?.estado === 3 ? 2 : 1,
    observacion: regla?.observacion ?? '',
  };
}

export async function fetchVendedores(): Promise<Vendedor[]> {
  return apiFetch<Vendedor[]>('/api/v1/ventas/vendedores');
}

export async function createVendedor(
  payload: UpsertVendedorPayload,
): Promise<{ vendedorId: number }> {
  return apiFetch<{ vendedorId: number }>('/api/v1/ventas/vendedores', {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function updateVendedor(
  vendedorId: number,
  payload: UpsertVendedorPayload,
): Promise<void> {
  await apiFetch<void>(`/api/v1/ventas/vendedores/${vendedorId}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export async function deleteVendedor(vendedorId: number): Promise<void> {
  await apiFetch<void>(`/api/v1/ventas/vendedores/${vendedorId}`, {
    method: 'DELETE',
  });
}

export async function fetchReglasComision(): Promise<ReglaComision[]> {
  return apiFetch<ReglaComision[]>('/api/v1/ventas/reglas-comision');
}

export async function createReglaComision(
  payload: UpsertReglaComisionPayload,
): Promise<{ reglaComisionId: number }> {
  return apiFetch<{ reglaComisionId: number }>('/api/v1/ventas/reglas-comision', {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function updateReglaComision(
  reglaComisionId: number,
  payload: UpsertReglaComisionPayload,
): Promise<void> {
  await apiFetch<void>(`/api/v1/ventas/reglas-comision/${reglaComisionId}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export async function deleteReglaComision(reglaComisionId: number): Promise<void> {
  await apiFetch<void>(`/api/v1/ventas/reglas-comision/${reglaComisionId}`, {
    method: 'DELETE',
  });
}

export async function fetchComisiones(
  filtro: ComisionVentaFiltro = {},
): Promise<ComisionVenta[]> {
  const params = new URLSearchParams();
  if (filtro.vendedorId) params.set('vendedorId', String(filtro.vendedorId));
  if (filtro.estadoComision) params.set('estado', String(filtro.estadoComision));
  if (filtro.fechaDesde) params.set('fechaDesde', filtro.fechaDesde);
  if (filtro.fechaHasta) params.set('fechaHasta', filtro.fechaHasta);
  const query = params.toString();
  return apiFetch<ComisionVenta[]>(
    `/api/v1/ventas/comisiones${query ? `?${query}` : ''}`,
  );
}

export async function pagarComision(
  comisionVentaId: number,
  payload: { fechaPago?: string | null; referenciaPago?: string | null; observacion?: string | null },
): Promise<void> {
  await apiFetch<void>(`/api/v1/ventas/comisiones/${comisionVentaId}/pagar`, {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function anularComision(
  comisionVentaId: number,
  motivo: string,
): Promise<void> {
  await apiFetch<void>(`/api/v1/ventas/comisiones/${comisionVentaId}/anular`, {
    method: 'POST',
    body: JSON.stringify({ motivo }),
  });
}
