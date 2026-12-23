import {
  BFF_PRODUCTS_TIMEOUT_MS,
  buildProductsUpstreamPath,
  checkBffRateLimit,
  createProblemResponse,
  forwardToPublicApi,
  rejectCrossOrigin,
} from '@/lib/server/bff';

export const dynamic = 'force-dynamic';
export const runtime = 'nodejs';

/**
 * BFF de lectura fresca del catálogo para el checkout.
 * Permite refrescar precio/stock del mismo origen antes de confirmar el pedido,
 * sin exponer la URL interna de la API al navegador.
 */
export async function GET(request: Request): Promise<Response> {
  const crossOrigin = rejectCrossOrigin(request);
  if (crossOrigin) {
    return crossOrigin;
  }

  const rate = checkBffRateLimit('products', request);
  if (!rate.allowed) {
    return createProblemResponse(
      429,
      'Demasiadas solicitudes',
      'Espera un momento antes de volver a consultar el catálogo.',
      { 'Retry-After': String(rate.retryAfterSeconds) },
    );
  }

  return forwardToPublicApi({
    path: buildProductsUpstreamPath(request.url),
    method: 'GET',
    timeoutMs: BFF_PRODUCTS_TIMEOUT_MS,
  });
}
