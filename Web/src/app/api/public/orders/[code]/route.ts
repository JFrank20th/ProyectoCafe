import { isValidOrderCode, isValidOrderToken } from '@/lib/orders';
import {
  BFF_QUERY_TIMEOUT_MS,
  checkBffRateLimit,
  createProblemResponse,
  forwardToPublicApi,
  getForwardedClientIp,
  rejectCrossOrigin,
} from '@/lib/server/bff';

export const dynamic = 'force-dynamic';
export const runtime = 'nodejs';

type OrderLookupContext = {
  params: Promise<{ code: string }>;
};

/**
 * BFF de consulta de pedido (`GET /api/public/orders/{code}`).
 * El token opaco viaja en `X-Order-Token` hacia `pc-api`; nunca se incluye en
 * la URL, no se reenvían cookies del navegador y no se registra en logs.
 */
export async function GET(request: Request, context: OrderLookupContext): Promise<Response> {
  const crossOrigin = rejectCrossOrigin(request);
  if (crossOrigin) {
    return crossOrigin;
  }

  const rate = checkBffRateLimit('orderQuery', request);
  if (!rate.allowed) {
    return createProblemResponse(
      429,
      'Demasiadas solicitudes',
      'Has consultado el pedido demasiadas veces. Espera un momento antes de reintentar.',
      { 'Retry-After': String(rate.retryAfterSeconds) },
    );
  }

  const { code: rawCode } = await context.params;
  const code = (rawCode ?? '').trim();
  if (!isValidOrderCode(code)) {
    return createProblemResponse(400, 'Código inválido', 'El código de pedido no es válido.');
  }

  const token = (request.headers.get('x-order-token') ?? '').trim();
  if (!isValidOrderToken(token)) {
    return createProblemResponse(
      400,
      'Token requerido',
      'Incluye un token de consulta válido en la cabecera X-Order-Token.',
    );
  }

  const clientIp = getForwardedClientIp(request);
  return forwardToPublicApi({
    path: `/orders/${encodeURIComponent(code)}`,
    method: 'GET',
    headers: {
      'X-Order-Token': token,
      ...(clientIp ? { 'X-Forwarded-For': clientIp } : {}),
    },
    timeoutMs: BFF_QUERY_TIMEOUT_MS,
  });
}
