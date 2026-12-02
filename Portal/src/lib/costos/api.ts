import { apiFetch } from '@/lib/api/client';
import type {
  ConceptoCosto,
  ConceptoCostoPayload,
  ParametroCosteo,
  ParametroCosteoPayload,
  ResultadoPlantillaConceptos,
  TarifaConcepto,
  TarifaConceptoPayload,
} from '@/lib/costos/types';
import type {
  ActualizarCostoLotePayload,
  CosteoLote,
  CostosLoteLedger,
  RegistrarAjusteCostoLotePayload,
  RegistrarCostoLotePayload,
  RentabilidadLote,
} from '@/lib/costos/lote';
import type {
  AlertaCosto,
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

export const CONCEPTOS_PATH = `${COSTOS_API_BASE}/conceptos`;
export const PARAMETROS_PATH = `${COSTOS_API_BASE}/parametros`;
export const VENDEDORES_PATH = `${VENTAS_API_BASE}/vendedores`;
export const REGLAS_COMISION_PATH = `${VENTAS_API_BASE}/reglas-comision`;
export const COMISIONES_PATH = `${VENTAS_API_BASE}/comisiones`;
export const RENTABILIDAD_RESUMEN_PATH = `${COSTOS_API_BASE}/rentabilidad/resumen`;
export const RENTABILIDAD_ALERTAS_PATH = `${COSTOS_API_BASE}/rentabilidad/alertas`;
export const RENTABILIDAD_SIMULACION_PATH = `${COSTOS_API_BASE}/rentabilidad/simulacion`;

export function conceptoPath(id: number): string {
  return `${CONCEPTOS_PATH}/${id}`;
}

export function tarifasPath(conceptoId: number): string {
  return `${conceptoPath(conceptoId)}/tarifas`;
}

export function tarifaPath(id: number): string {
  return `${COSTOS_API_BASE}/tarifas/${id}`;
}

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

export function loteAjustesPath(loteId: number | string): string {
  return `${COSTOS_API_BASE}/lotes/${loteId}/ajustes`;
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

export async function getConceptos(): Promise<ConceptoCosto[]> {
  return apiFetch<ConceptoCosto[]>(CONCEPTOS_PATH);
}

export async function createConcepto(
  payload: ConceptoCostoPayload,
): Promise<{ conceptoCostoId: number }> {
  return apiFetch<{ conceptoCostoId: number }>(CONCEPTOS_PATH, {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function updateConcepto(id: number, payload: ConceptoCostoPayload): Promise<void> {
  await apiFetch<void>(conceptoPath(id), {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export async function deleteConcepto(id: number): Promise<void> {
  await apiFetch<void>(conceptoPath(id), { method: 'DELETE' });
}

export async function createPlantillaConceptos(): Promise<ResultadoPlantillaConceptos> {
  return apiFetch<ResultadoPlantillaConceptos>(`${CONCEPTOS_PATH}/plantilla`, {
    method: 'POST',
  });
}

export async function getTarifas(conceptoId: number): Promise<TarifaConcepto[]> {
  return apiFetch<TarifaConcepto[]>(tarifasPath(conceptoId));
}

export async function createTarifa(
  conceptoId: number,
  payload: TarifaConceptoPayload,
): Promise<{ tarifaConceptoId: number }> {
  return apiFetch<{ tarifaConceptoId: number }>(tarifasPath(conceptoId), {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function updateTarifa(id: number, payload: TarifaConceptoPayload): Promise<void> {
  await apiFetch<void>(tarifaPath(id), {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export async function deleteTarifa(id: number): Promise<void> {
  await apiFetch<void>(tarifaPath(id), { method: 'DELETE' });
}

export async function getParametros(): Promise<ParametroCosteo> {
  return apiFetch<ParametroCosteo>(PARAMETROS_PATH);
}

export async function updateParametros(payload: ParametroCosteoPayload): Promise<void> {
  await apiFetch<void>(PARAMETROS_PATH, {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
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

export async function registrarAjusteCostoLote(
  loteId: number | string,
  payload: RegistrarAjusteCostoLotePayload,
): Promise<{ costoLoteId: number }> {
  return apiFetch<{ costoLoteId: number }>(loteAjustesPath(loteId), {
    method: 'POST',
    body: JSON.stringify(payload),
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

export function buildRentabilidadResumenQuery(periodo?: string | null): string {
  const texto = (periodo ?? '').trim();
  return texto
    ? `${RENTABILIDAD_RESUMEN_PATH}?periodo=${encodeURIComponent(texto)}`
    : RENTABILIDAD_RESUMEN_PATH;
}

export async function getResumenRentabilidad(
  periodo?: string | null,
  signal?: AbortSignal,
): Promise<RentabilidadResumen> {
  return apiFetch<RentabilidadResumen>(buildRentabilidadResumenQuery(periodo), { signal });
}

export async function getAlertasRentabilidad(signal?: AbortSignal): Promise<AlertaCosto[]> {
  return apiFetch<AlertaCosto[]>(RENTABILIDAD_ALERTAS_PATH, { signal });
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
