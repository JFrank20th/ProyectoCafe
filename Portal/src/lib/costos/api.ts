import { apiFetch } from '@/lib/api/client';
import type {
  ActualizarCostoLotePayload,
  CosteoLote,
  CostosLoteLedger,
  RegistrarCostoLotePayload,
  RentabilidadLote,
} from '@/lib/costos/lote';
import type {
  RentabilidadResumen,
  SimulacionRequest,
  SimulacionResponse,
} from '@/lib/costos/rentabilidad';
import type {
  ComisionVenta,
  ComisionVentaFiltro,
  PagoComisionPayload,
  ReglaComision,
  ReglaComisionPayload,
  Vendedor,
  VendedorPayload,
} from '@/lib/ventas/comisiones';

export const COSTOS_API_BASE = '/api/v1/costos';
export const VENTAS_API_BASE = '/api/v1/ventas';

export const CONCEPTOS_SUGERIDOS_PATH = `${COSTOS_API_BASE}/conceptos-sugeridos`;
export const VENDEDORES_PATH = `${VENTAS_API_BASE}/vendedores`;
export const REGLAS_COMISION_PATH = `${VENTAS_API_BASE}/reglas-comision`;
export const COMISIONES_PATH = `${VENTAS_API_BASE}/comisiones`;
export const RENTABILIDAD_RESUMEN_PATH = `${COSTOS_API_BASE}/rentabilidad/resumen`;
export const RENTABILIDAD_SIMULACION_PATH = `${COSTOS_API_BASE}/rentabilidad/simulacion`;

export function vendedorPath(id: number): string {
  return `${VENDEDORES_PATH}/${id}`;
}

export function reglaComisionPath(id: number): string {
  return `${REGLAS_COMISION_PATH}/${id}`;
}

export function comisionPagarPath(id: number): string {
  return `${COMISIONES_PATH}/${id}/pagar`;
}

export function comisionAnularPath(id: number): string {
  return `${COMISIONES_PATH}/${id}/anular`;
}

export function loteCostosPath(loteId: number | string): string {
  return `${COSTOS_API_BASE}/lotes/${loteId}/costos`;
}

export function loteCosteoPath(loteId: number | string): string {
  return `${COSTOS_API_BASE}/lotes/${loteId}/costeo`;
}

export function loteRentabilidadPath(loteId: number | string): string {
  return `${COSTOS_API_BASE}/lotes/${loteId}/rentabilidad`;
}

export function buildComisionesQuery(filtro: ComisionVentaFiltro = {}): string {
  const params = new URLSearchParams();

  if (filtro.vendedorId != null) params.set('vendedorId', String(filtro.vendedorId));
  if (filtro.estadoComision != null) {
    params.set('estado', String(filtro.estadoComision));
  }
  if (filtro.fechaDesde) params.set('fechaDesde', filtro.fechaDesde);
  if (filtro.fechaHasta) params.set('fechaHasta', filtro.fechaHasta);

  const query = params.toString();
  return query ? `${COMISIONES_PATH}?${query}` : COMISIONES_PATH;
}

export async function getConceptosSugeridos(): Promise<string[]> {
  return apiFetch<string[]>(CONCEPTOS_SUGERIDOS_PATH);
}

export async function getLoteCostos(loteId: number | string): Promise<CostosLoteLedger> {
  return apiFetch<CostosLoteLedger>(loteCostosPath(loteId));
}

export async function getCosteoLote(loteId: number | string): Promise<CosteoLote> {
  return apiFetch<CosteoLote>(loteCosteoPath(loteId));
}

export async function getRentabilidadLote(loteId: number | string): Promise<RentabilidadLote> {
  return apiFetch<RentabilidadLote>(loteRentabilidadPath(loteId));
}

export async function registrarCostoLote(
  loteId: number | string,
  payload: RegistrarCostoLotePayload,
): Promise<{ costoLoteId: number }> {
  return apiFetch<{ costoLoteId: number }>(loteCostosPath(loteId), {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function actualizarCostoLote(
  loteId: number | string,
  costoLoteId: number,
  payload: ActualizarCostoLotePayload,
): Promise<void> {
  await apiFetch<void>(`${loteCostosPath(loteId)}/${costoLoteId}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export async function anularCostoLote(
  loteId: number | string,
  costoLoteId: number,
): Promise<void> {
  await apiFetch<void>(`${loteCostosPath(loteId)}/${costoLoteId}`, {
    method: 'DELETE',
  });
}

export async function getVendedores(): Promise<Vendedor[]> {
  return apiFetch<Vendedor[]>(VENDEDORES_PATH);
}

export async function createVendedor(
  payload: VendedorPayload,
): Promise<{ vendedorId: number }> {
  return apiFetch<{ vendedorId: number }>(VENDEDORES_PATH, {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function updateVendedor(id: number, payload: VendedorPayload): Promise<void> {
  await apiFetch<void>(vendedorPath(id), {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export async function deleteVendedor(id: number): Promise<void> {
  await apiFetch<void>(vendedorPath(id), { method: 'DELETE' });
}

export async function getReglasComision(): Promise<ReglaComision[]> {
  return apiFetch<ReglaComision[]>(REGLAS_COMISION_PATH);
}

export async function createReglaComision(
  payload: ReglaComisionPayload,
): Promise<{ reglaComisionId: number }> {
  return apiFetch<{ reglaComisionId: number }>(REGLAS_COMISION_PATH, {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function updateReglaComision(
  id: number,
  payload: ReglaComisionPayload,
): Promise<void> {
  await apiFetch<void>(reglaComisionPath(id), {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export async function deleteReglaComision(id: number): Promise<void> {
  await apiFetch<void>(reglaComisionPath(id), { method: 'DELETE' });
}

export async function getComisiones(filtro: ComisionVentaFiltro = {}): Promise<ComisionVenta[]> {
  return apiFetch<ComisionVenta[]>(buildComisionesQuery(filtro));
}

export async function pagarComision(id: number, payload: PagoComisionPayload): Promise<void> {
  await apiFetch<void>(comisionPagarPath(id), {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function anularComision(id: number, motivo: string): Promise<void> {
  await apiFetch<void>(comisionAnularPath(id), {
    method: 'POST',
    body: JSON.stringify({ motivo }),
  });
}

export function buildRentabilidadResumenQuery(
  periodo?: string | null,
  incluirSinVentas = false,
): string {
  const params = new URLSearchParams();
  const texto = (periodo ?? '').trim();
  if (texto) params.set('periodo', texto);
  if (incluirSinVentas) params.set('incluirSinVentas', 'true');
  const query = params.toString();
  return query ? `${RENTABILIDAD_RESUMEN_PATH}?${query}` : RENTABILIDAD_RESUMEN_PATH;
}

export async function getResumenRentabilidad(
  periodo?: string | null,
  signal?: AbortSignal,
  opciones: { incluirSinVentas?: boolean } = {},
): Promise<RentabilidadResumen> {
  return apiFetch<RentabilidadResumen>(
    buildRentabilidadResumenQuery(periodo, opciones.incluirSinVentas ?? false),
    { signal },
  );
}

/** Cálculo en memoria: no persiste ni modifica ventas, costos o comisiones. */
export async function simularRentabilidad(
  payload: SimulacionRequest,
  signal?: AbortSignal,
): Promise<SimulacionResponse> {
  return apiFetch<SimulacionResponse>(RENTABILIDAD_SIMULACION_PATH, {
    method: 'POST',
    body: JSON.stringify(payload),
    signal,
  });
}
