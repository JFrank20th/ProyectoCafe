import { ApiError, apiFetch } from '@/lib/api/client';
import type {
  AdminOrderDetailDto,
  AdminOrderQuery,
  AdminOrderSummaryDto,
  AdminProductDto,
  AdminSiteSettingsDto,
  AdminStoryDto,
  EstadoContenidoPublico,
  EstadoPagoPedidoPublico,
  EstadoPedidoPublico,
  MediaUploadResultDto,
  MediaVariantDto,
  PagedResult,
  UpsertProductRequest,
  UpsertSiteSettingsRequest,
  UpsertStoryRequest,
} from '@/lib/web/types';

export const WEB_API_BASE = '/api/v1/web';

export type WebErrorMessages = {
  conflict?: string;
  forbidden?: string;
  notFound?: string;
};

export function resolveWebError(
  error: unknown,
  fallback: string,
  messages: WebErrorMessages = {},
): string {
  if (error instanceof ApiError) {
    switch (error.status) {
      case 409:
        return messages.conflict ?? error.message ?? fallback;
      case 403:
        return messages.forbidden ?? fallback;
      case 404:
        return messages.notFound ?? fallback;
      default:
        return error.message || fallback;
    }
  }

  return error instanceof Error && error.message ? error.message : fallback;
}

export function listAdminProducts(): Promise<AdminProductDto[]> {
  return apiFetch<AdminProductDto[]>(`${WEB_API_BASE}/products`, { cache: 'no-store' });
}

export function getAdminProduct(id: number): Promise<AdminProductDto> {
  return apiFetch<AdminProductDto>(`${WEB_API_BASE}/products/${id}`, { cache: 'no-store' });
}

export async function createAdminProduct(payload: UpsertProductRequest): Promise<number> {
  const created = await apiFetch<{ productoPublicoId: number }>(`${WEB_API_BASE}/products`, {
    method: 'POST',
    body: JSON.stringify(payload),
  });
  return created.productoPublicoId;
}

export async function updateAdminProduct(
  id: number,
  payload: UpsertProductRequest,
): Promise<void> {
  await apiFetch<void>(`${WEB_API_BASE}/products/${id}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export async function changeAdminProductState(
  id: number,
  estado: EstadoContenidoPublico,
): Promise<void> {
  await apiFetch<void>(`${WEB_API_BASE}/products/${id}/estado`, {
    method: 'POST',
    body: JSON.stringify({ estado }),
  });
}

export async function deleteAdminProduct(id: number): Promise<void> {
  await apiFetch<void>(`${WEB_API_BASE}/products/${id}`, { method: 'DELETE' });
}

export function listAdminStories(): Promise<AdminStoryDto[]> {
  return apiFetch<AdminStoryDto[]>(`${WEB_API_BASE}/stories`, { cache: 'no-store' });
}

export function getAdminStory(id: number): Promise<AdminStoryDto> {
  return apiFetch<AdminStoryDto>(`${WEB_API_BASE}/stories/${id}`, { cache: 'no-store' });
}

export async function createAdminStory(payload: UpsertStoryRequest): Promise<number> {
  const created = await apiFetch<{ articuloHistoriaId: number }>(`${WEB_API_BASE}/stories`, {
    method: 'POST',
    body: JSON.stringify(payload),
  });
  return created.articuloHistoriaId;
}

export async function updateAdminStory(id: number, payload: UpsertStoryRequest): Promise<void> {
  await apiFetch<void>(`${WEB_API_BASE}/stories/${id}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export async function changeAdminStoryState(
  id: number,
  estado: EstadoContenidoPublico,
): Promise<void> {
  await apiFetch<void>(`${WEB_API_BASE}/stories/${id}/estado`, {
    method: 'POST',
    body: JSON.stringify({ estado }),
  });
}

export async function deleteAdminStory(id: number): Promise<void> {
  await apiFetch<void>(`${WEB_API_BASE}/stories/${id}`, { method: 'DELETE' });
}

export function listWebMedia(): Promise<MediaVariantDto[]> {
  return apiFetch<MediaVariantDto[]>(`${WEB_API_BASE}/media?take=200`, { cache: 'no-store' });
}

export type MediaUploadParams = {
  contexto: 'products' | 'stories' | 'og';
  slug: string;
  alt?: string;
  credito?: string;
  puntoFocal?: string;
  generarOg?: boolean;
};

export async function uploadWebMedia(
  file: File,
  params: MediaUploadParams,
): Promise<MediaUploadResultDto> {
  const form = new FormData();
  form.append('file', file);
  form.append('contexto', params.contexto);
  form.append('slug', params.slug);
  if (params.alt) form.append('alt', params.alt);
  if (params.credito) form.append('credito', params.credito);
  if (params.puntoFocal) form.append('puntoFocal', params.puntoFocal);
  if (params.generarOg) form.append('generarOg', 'true');

  return apiFetch<MediaUploadResultDto>(`${WEB_API_BASE}/media/upload`, {
    method: 'POST',
    body: form,
  });
}

export async function deleteWebMedia(recursoId: number): Promise<void> {
  await apiFetch<void>(`${WEB_API_BASE}/media/${recursoId}`, { method: 'DELETE' });
}

function buildQueryString(query: AdminOrderQuery): string {
  const params = new URLSearchParams();
  if (query.estado) params.set('estado', query.estado);
  if (query.estadoPago) params.set('estadoPago', query.estadoPago);
  if (query.fechaDesde) params.set('fechaDesde', query.fechaDesde);
  if (query.fechaHasta) params.set('fechaHasta', query.fechaHasta);
  if (query.codigo?.trim()) params.set('codigo', query.codigo.trim());
  if (query.page != null) params.set('page', String(query.page));
  if (query.pageSize != null) params.set('pageSize', String(query.pageSize));
  const serialized = params.toString();
  return serialized ? `?${serialized}` : '';
}

export function listAdminOrders(
  query: AdminOrderQuery = {},
): Promise<PagedResult<AdminOrderSummaryDto>> {
  return apiFetch<PagedResult<AdminOrderSummaryDto>>(
    `${WEB_API_BASE}/orders${buildQueryString(query)}`,
    { cache: 'no-store' },
  );
}

export function getAdminOrder(id: number): Promise<AdminOrderDetailDto> {
  return apiFetch<AdminOrderDetailDto>(`${WEB_API_BASE}/orders/${id}`, { cache: 'no-store' });
}

export async function changeAdminOrderState(
  id: number,
  estado: EstadoPedidoPublico,
  nota?: string | null,
): Promise<void> {
  await apiFetch<void>(`${WEB_API_BASE}/orders/${id}/estado`, {
    method: 'POST',
    body: JSON.stringify({ estado, nota: nota?.trim() || null }),
  });
}

export async function markAdminOrderPayment(
  id: number,
  estadoPago: EstadoPagoPedidoPublico,
  nota?: string | null,
): Promise<void> {
  await apiFetch<void>(`${WEB_API_BASE}/orders/${id}/pago`, {
    method: 'POST',
    body: JSON.stringify({ estadoPago, nota: nota?.trim() || null }),
  });
}

export async function addAdminOrderNote(id: number, nota: string): Promise<void> {
  await apiFetch<void>(`${WEB_API_BASE}/orders/${id}/notas`, {
    method: 'POST',
    body: JSON.stringify({ nota: nota.trim() }),
  });
}

export async function convertAdminOrderToSale(id: number, ventaId: number): Promise<void> {
  await apiFetch<void>(`${WEB_API_BASE}/orders/${id}/convertir-venta`, {
    method: 'POST',
    body: JSON.stringify({ ventaId }),
  });
}

export function getAdminSiteSettings(): Promise<AdminSiteSettingsDto> {
  return apiFetch<AdminSiteSettingsDto>(`${WEB_API_BASE}/settings`, { cache: 'no-store' });
}

export function updateAdminSiteSettings(
  payload: UpsertSiteSettingsRequest,
): Promise<AdminSiteSettingsDto> {
  return apiFetch<AdminSiteSettingsDto>(`${WEB_API_BASE}/settings`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}
