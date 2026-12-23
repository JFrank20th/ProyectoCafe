import {
  BFF_ORDER_BODY_LIMIT,
  BFF_ORDER_TIMEOUT_MS,
  BodyTooLargeError,
  checkBffRateLimit,
  createProblemResponse,
  forwardToPublicApi,
  getForwardedClientIp,
  parseJsonObject,
  readLimitedBody,
  rejectCrossOrigin,
} from '@/lib/server/bff';

export const dynamic = 'force-dynamic';
export const runtime = 'nodejs';

/**
 * BFF de creación de pedidos (`POST /api/public/orders` → `POST /api/public/v1/orders`).
 * Solo reenvía cabeceras seguras: nunca `Cookie` ni `Authorization` del navegador.
 */
export async function POST(request: Request): Promise<Response> {
  const crossOrigin = rejectCrossOrigin(request);
  if (crossOrigin) {
    return crossOrigin;
  }

  const rate = checkBffRateLimit('orders', request);
  if (!rate.allowed) {
    return createProblemResponse(
      429,
      'Demasiadas solicitudes',
      'Has realizado demasiados intentos. Espera un momento antes de volver a intentarlo.',
      { 'Retry-After': String(rate.retryAfterSeconds) },
    );
  }

  const contentType = (request.headers.get('content-type') ?? '').split(';')[0].trim().toLowerCase();
  if (contentType !== 'application/json') {
    return createProblemResponse(
      415,
      'Tipo de contenido no soportado',
      'Envía el pedido como JSON.',
    );
  }

  const idempotencyKey = (request.headers.get('idempotency-key') ?? '').trim();
  if (!idempotencyKey || idempotencyKey.length > 128 || /[\r\n]/.test(idempotencyKey)) {
    return createProblemResponse(
      400,
      'Solicitud inválida',
      'La cabecera Idempotency-Key es requerida y debe tener máximo 128 caracteres.',
    );
  }

  let bodyBytes: Uint8Array;
  try {
    bodyBytes = await readLimitedBody(request, BFF_ORDER_BODY_LIMIT);
  } catch (error) {
    if (error instanceof BodyTooLargeError) {
      return createProblemResponse(
        413,
        'Solicitud demasiado grande',
        'El tamaño del pedido supera el límite permitido.',
      );
    }
    return createProblemResponse(400, 'Solicitud inválida', 'No se pudo leer el contenido enviado.');
  }

  if (!parseJsonObject(bodyBytes)) {
    return createProblemResponse(400, 'Solicitud inválida', 'El cuerpo debe ser un objeto JSON válido.');
  }

  const clientIp = getForwardedClientIp(request);
  return forwardToPublicApi({
    path: '/orders',
    method: 'POST',
    body: bodyBytes,
    headers: {
      'Content-Type': 'application/json',
      'Idempotency-Key': idempotencyKey,
      ...(clientIp ? { 'X-Forwarded-For': clientIp } : {}),
    },
    timeoutMs: BFF_ORDER_TIMEOUT_MS,
  });
}
