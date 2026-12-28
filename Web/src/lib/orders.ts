import type { MoliendaPublica, PublicProduct, PublicSite } from './api/types';
import type { CartLine, CartLineView } from './cart';
import { parseInstantDate } from './format';

/**
 * Utilidades puras del flujo de pedidos públicos (checkout y seguimiento).
 *
 * El navegador solo habla con este mismo origen (`/api/public/...`), que es
 * atendido por los route handlers BFF de Next. Nunca se usa `PC_WEB_API_URL`
 * en cliente ni se envían cookies al BFF (`credentials: 'omit'`).
 */

export type MetodoEntrega = 'Envio' | 'Recogida';
export type MetodoPago = 'Contraentrega' | 'Transferencia' | 'CoordinarPorWhatsApp';
export type EstadoPedidoPublico =
  | 'Nuevo'
  | 'Confirmado'
  | 'EnPreparacion'
  | 'Enviado'
  | 'Entregado'
  | 'Cancelado';
export type EstadoPagoPublico = 'Pendiente' | 'Pagado' | 'Rechazado' | 'Reembolsado';

export const METODOS_ENTREGA: readonly MetodoEntrega[] = ['Envio', 'Recogida'];
export const METODOS_PAGO: readonly MetodoPago[] = [
  'Contraentrega',
  'Transferencia',
  'CoordinarPorWhatsApp',
];

export const ORDER_BFF_BASE = '/api/public/orders';
export const PRODUCTS_BFF_PATH = '/api/public/products';

export const ORDER_TOKEN_STORAGE_PREFIX = 'grieta:order-token:v1:';
export const ORDER_TOKEN_EXPIRATION_COPY =
  'El enlace de consulta expiró o el token no es válido. Por seguridad, el token solo se entrega al crear el pedido y tiene vigencia limitada.';

export type CheckoutFormValues = {
  clienteNombre: string;
  clienteEmail: string;
  clienteTelefono: string;
  clienteDocumento: string;
  metodoEntrega: MetodoEntrega;
  direccionEntrega: string;
  ciudad: string;
  departamento: string;
  codigoPostal: string;
  metodoPago: MetodoPago;
  notas: string;
  aceptaHabeasData: boolean;
  /** Campo trampa invisible para humanos; siempre debe viajar vacío. */
  honeypot: string;
};

export type CheckoutFieldErrors = Partial<Record<keyof CheckoutFormValues, string>>;

export type CreatePublicOrderItemRequest = {
  productoSlug: string;
  presentacionGramos: number;
  molienda: MoliendaPublica;
  cantidad: number;
};

export type CreatePublicOrderRequest = {
  items: CreatePublicOrderItemRequest[];
  clienteNombre: string;
  clienteEmail: string;
  clienteTelefono: string;
  clienteDocumento?: string;
  metodoEntrega: MetodoEntrega;
  direccionEntrega?: string;
  ciudad?: string;
  departamento?: string;
  codigoPostal?: string;
  metodoPago: MetodoPago;
  notas?: string;
  aceptaHabeasData: boolean;
  honeypot: string;
  utmSource?: string;
  utmMedium?: string;
  utmCampaign?: string;
};

export type OrderSnapshotItem = {
  nombreProducto: string;
  slugProducto: string;
  presentacionGramos: number;
  molienda: MoliendaPublica;
  precioUnitario: number;
  cantidad: number;
  subtotal: number;
};

export type CreatePublicOrderResponse = {
  pedidoPublicoId: number;
  codigoPublico: string;
  tokenConsulta: string | null;
  tokenConsultaExpiraEn: string;
  estado: EstadoPedidoPublico;
  estadoPago: EstadoPagoPublico;
  moneda: string;
  subtotal: number;
  envio: number;
  total: number;
  esReintentoIdempotente: boolean;
  items: OrderSnapshotItem[];
};

export type PublicOrderStatus = {
  codigoPublico: string;
  estado: EstadoPedidoPublico;
  estadoPago: EstadoPagoPublico;
  metodoEntrega: MetodoEntrega;
  metodoPago: MetodoPago;
  moneda: string;
  subtotal: number;
  envio: number;
  total: number;
  creadoEn: string;
  actualizadoEn: string | null;
  items: OrderSnapshotItem[];
};

export type OrderErrorKind =
  | 'validation'
  | 'stock'
  | 'rate-limit'
  | 'not-found'
  | 'expired'
  | 'network'
  | 'server';

export type OrderRequestError = {
  status: number;
  kind: OrderErrorKind;
  title: string;
  message: string;
  fieldErrors: Record<string, string[]>;
  retryAfterSeconds: number | null;
};

const EMAIL_PATTERN = /^[^@\s]+@[^@\s]+\.[^@\s]+$/;
const PHONE_PATTERN = /^[0-9+()\-\s.]{7,30}$/;
const ORDER_CODE_PATTERN = /^[A-Za-z0-9][A-Za-z0-9_-]{2,63}$/;
const ORDER_TOKEN_PATTERN = /^[A-Za-z0-9_-]{20,256}$/;

export const DEFAULT_TARIFA_ENVIO = 12000;
export const DEFAULT_UMBRAL_ENVIO_GRATIS = 150000;

function roundMoney(value: number): number {
  return Math.round((value + Number.EPSILON) * 100) / 100;
}

function trimText(value: string | null | undefined): string {
  return (value ?? '').trim();
}

function optionalText(value: string | null | undefined): string | undefined {
  const trimmed = trimText(value);
  return trimmed ? trimmed : undefined;
}

export function createEmptyCheckoutForm(): CheckoutFormValues {
  return {
    clienteNombre: '',
    clienteEmail: '',
    clienteTelefono: '',
    clienteDocumento: '',
    metodoEntrega: 'Envio',
    direccionEntrega: '',
    ciudad: '',
    departamento: '',
    codigoPostal: '',
    metodoPago: 'Contraentrega',
    notas: '',
    aceptaHabeasData: false,
    honeypot: '',
  };
}

export function calculateShipping(options: {
  metodoEntrega: MetodoEntrega;
  subtotal: number;
  tarifaEnvio?: number | null;
  umbralEnvioGratis?: number | null;
}): number {
  if (options.metodoEntrega === 'Recogida') {
    return 0;
  }

  const tarifa =
    typeof options.tarifaEnvio === 'number' && Number.isFinite(options.tarifaEnvio)
      ? Math.max(0, options.tarifaEnvio)
      : DEFAULT_TARIFA_ENVIO;
  const umbral =
    typeof options.umbralEnvioGratis === 'number' && Number.isFinite(options.umbralEnvioGratis)
      ? options.umbralEnvioGratis
      : DEFAULT_UMBRAL_ENVIO_GRATIS;

  if (umbral > 0 && options.subtotal >= umbral) {
    return 0;
  }

  return roundMoney(tarifa);
}

export function buildOrderTotals(options: {
  subtotal: number;
  metodoEntrega: MetodoEntrega;
  site: Pick<PublicSite, 'tarifaEnvio' | 'umbralEnvioGratis'>;
}): { subtotal: number; envio: number; total: number } {
  const subtotal = roundMoney(Math.max(0, options.subtotal));
  const envio = calculateShipping({
    metodoEntrega: options.metodoEntrega,
    subtotal,
    tarifaEnvio: options.site.tarifaEnvio,
    umbralEnvioGratis: options.site.umbralEnvioGratis,
  });
  return { subtotal, envio, total: roundMoney(subtotal + envio) };
}

export function validateCheckoutForm(
  values: CheckoutFormValues,
  options: { habilitarRecogida?: boolean } = {},
): CheckoutFieldErrors {
  const errors: CheckoutFieldErrors = {};
  const nombre = trimText(values.clienteNombre);
  if (!nombre) {
    errors.clienteNombre = 'Escribe tu nombre completo.';
  } else if (nombre.length > 150) {
    errors.clienteNombre = 'El nombre no puede exceder 150 caracteres.';
  }

  const email = trimText(values.clienteEmail);
  if (!email) {
    errors.clienteEmail = 'Escribe tu correo electrónico.';
  } else if (email.length > 150 || !EMAIL_PATTERN.test(email)) {
    errors.clienteEmail = 'Escribe un correo electrónico válido.';
  }

  const telefono = trimText(values.clienteTelefono);
  if (!telefono) {
    errors.clienteTelefono = 'Escribe un teléfono de contacto.';
  } else if (!PHONE_PATTERN.test(telefono)) {
    errors.clienteTelefono = 'Escribe un teléfono válido (7 a 30 dígitos).';
  }

  const documento = trimText(values.clienteDocumento);
  if (documento.length > 30) {
    errors.clienteDocumento = 'El documento no puede exceder 30 caracteres.';
  }

  if (values.metodoEntrega === 'Recogida' && options.habilitarRecogida === false) {
    errors.metodoEntrega = 'La recogida no está habilitada en este momento.';
  }

  if (values.metodoEntrega === 'Envio') {
    const direccion = trimText(values.direccionEntrega);
    if (!direccion) {
      errors.direccionEntrega = 'Escribe la dirección de entrega.';
    } else if (direccion.length > 250) {
      errors.direccionEntrega = 'La dirección no puede exceder 250 caracteres.';
    }

    const ciudad = trimText(values.ciudad);
    if (!ciudad) {
      errors.ciudad = 'Escribe la ciudad.';
    } else if (ciudad.length > 100) {
      errors.ciudad = 'La ciudad no puede exceder 100 caracteres.';
    }

    const departamento = trimText(values.departamento);
    if (!departamento) {
      errors.departamento = 'Escribe el departamento.';
    } else if (departamento.length > 100) {
      errors.departamento = 'El departamento no puede exceder 100 caracteres.';
    }
  }

  const postal = trimText(values.codigoPostal);
  if (postal.length > 20) {
    errors.codigoPostal = 'El código postal no puede exceder 20 caracteres.';
  }

  if (!METODOS_PAGO.includes(values.metodoPago)) {
    errors.metodoPago = 'Selecciona un método de pago válido.';
  }

  const notas = trimText(values.notas);
  if (notas.length > 500) {
    errors.notas = 'Las notas no pueden exceder 500 caracteres.';
  }

  if (!values.aceptaHabeasData) {
    errors.aceptaHabeasData = 'Debes aceptar la política de Habeas Data para continuar.';
  }

  return errors;
}

export function hasCheckoutErrors(errors: CheckoutFieldErrors): boolean {
  return Object.keys(errors).length > 0;
}

export function buildOrderRequest(
  values: CheckoutFormValues,
  lines: ReadonlyArray<Pick<CartLine, 'slug' | 'presentacionGramos' | 'molienda' | 'cantidad'>>,
  utm?: { source?: string | null; medium?: string | null; campaign?: string | null },
): CreatePublicOrderRequest {
  const request: CreatePublicOrderRequest = {
    items: lines.map((line) => ({
      productoSlug: trimText(line.slug).toLowerCase(),
      presentacionGramos: line.presentacionGramos,
      molienda: line.molienda,
      cantidad: line.cantidad,
    })),
    clienteNombre: trimText(values.clienteNombre),
    clienteEmail: trimText(values.clienteEmail),
    clienteTelefono: trimText(values.clienteTelefono),
    metodoEntrega: values.metodoEntrega,
    metodoPago: values.metodoPago,
    aceptaHabeasData: Boolean(values.aceptaHabeasData),
    honeypot: values.honeypot ?? '',
  };

  const documento = optionalText(values.clienteDocumento);
  if (documento) {
    request.clienteDocumento = documento;
  }

  if (values.metodoEntrega === 'Envio') {
    request.direccionEntrega = trimText(values.direccionEntrega);
    request.ciudad = trimText(values.ciudad);
    request.departamento = trimText(values.departamento);
    const postal = optionalText(values.codigoPostal);
    if (postal) {
      request.codigoPostal = postal;
    }
  }

  const notas = optionalText(values.notas);
  if (notas) {
    request.notas = notas;
  }

  const utmSource = optionalText(utm?.source);
  const utmMedium = optionalText(utm?.medium);
  const utmCampaign = optionalText(utm?.campaign);
  if (utmSource) request.utmSource = utmSource;
  if (utmMedium) request.utmMedium = utmMedium;
  if (utmCampaign) request.utmCampaign = utmCampaign;

  return request;
}

export function generateIdempotencyKey(): string {
  const cryptoApi = globalThis.crypto;
  if (cryptoApi && typeof cryptoApi.randomUUID === 'function') {
    return `web-${cryptoApi.randomUUID()}`;
  }

  const random = Math.random().toString(36).slice(2);
  return `web-${Date.now().toString(36)}-${random}`;
}

export function isValidOrderCode(code: string | null | undefined): boolean {
  return ORDER_CODE_PATTERN.test(trimText(code));
}

export function normalizeOrderCode(code: string | null | undefined): string {
  return trimText(code).toUpperCase();
}

export function isValidOrderToken(token: string | null | undefined): boolean {
  return ORDER_TOKEN_PATTERN.test(trimText(token));
}

export function orderPath(code: string): string {
  return `/pedido/${encodeURIComponent(trimText(code))}`;
}

export function orderStatusBffPath(code: string): string {
  return `${ORDER_BFF_BASE}/${encodeURIComponent(trimText(code))}`;
}

/* -------------------------------------------------------------------------- */
/* Token de consulta: guardado local, expiración y mensaje de WhatsApp         */
/* -------------------------------------------------------------------------- */

export type StoredOrderToken = {
  token: string;
  expiresAt: string | null;
};

function getStorage(storage?: Storage | null): Storage | null {
  if (storage) {
    return storage;
  }
  if (typeof window === 'undefined') {
    return null;
  }
  try {
    return window.sessionStorage;
  } catch {
    return null;
  }
}

export function orderTokenStorageKey(code: string): string {
  return `${ORDER_TOKEN_STORAGE_PREFIX}${normalizeOrderCode(code)}`;
}

export function saveOrderToken(
  storage: Storage | null | undefined,
  code: string,
  entry: StoredOrderToken,
): boolean {
  const target = getStorage(storage);
  if (!target || !isValidOrderToken(entry.token)) {
    return false;
  }

  try {
    target.setItem(
      orderTokenStorageKey(code),
      JSON.stringify({ token: entry.token.trim(), expiresAt: entry.expiresAt }),
    );
    return true;
  } catch {
    return false;
  }
}

export function loadOrderToken(
  storage: Storage | null | undefined,
  code: string,
): StoredOrderToken | null {
  const target = getStorage(storage);
  if (!target) {
    return null;
  }

  try {
    const raw = target.getItem(orderTokenStorageKey(code));
    if (!raw) {
      return null;
    }
    const parsed: unknown = JSON.parse(raw);
    if (!parsed || typeof parsed !== 'object') {
      return null;
    }
    const record = parsed as Record<string, unknown>;
    const token = typeof record.token === 'string' ? record.token.trim() : '';
    if (!isValidOrderToken(token)) {
      return null;
    }
    const expiresAt = typeof record.expiresAt === 'string' ? record.expiresAt : null;
    return { token, expiresAt };
  } catch {
    return null;
  }
}

export function removeOrderToken(
  storage: Storage | null | undefined,
  code: string,
): void {
  const target = getStorage(storage);
  if (!target) {
    return;
  }
  try {
    target.removeItem(orderTokenStorageKey(code));
  } catch {
    // sessionStorage puede no estar disponible; no es bloqueante.
  }
}

export function isStoredOrderTokenExpired(
  entry: Pick<StoredOrderToken, 'expiresAt'> | null | undefined,
  now: number = Date.now(),
): boolean {
  if (!entry?.expiresAt) {
    return false;
  }
  const expiration = parseInstantDate(entry.expiresAt)?.getTime() ?? Number.NaN;
  return Number.isFinite(expiration) && expiration <= now;
}

export function normalizeWhatsAppNumber(value: string | null | undefined): string | null {
  const digits = (value ?? '').replace(/\D/g, '');
  if (digits.length < 7) {
    return null;
  }
  if (digits.startsWith('57') && digits.length >= 10) {
    return digits;
  }
  return `57${digits}`;
}

/**
 * Enlace de notificación gratuita por WhatsApp (`wa.me`). Solo incluye el
 * código público: nunca el token de consulta ni datos personales.
 */
export function buildWhatsAppOrderUrl(
  whatsApp: string | null | undefined,
  code: string,
): string | null {
  const number = normalizeWhatsAppNumber(whatsApp);
  if (!number) {
    return null;
  }
  const normalizedCode = trimText(code);
  if (!normalizedCode) {
    return null;
  }
  const message = `Hola Grieta Café, acabo de crear el pedido ${normalizedCode}. Quisiera coordinar la entrega y el pago.`;
  return `https://wa.me/${number}?text=${encodeURIComponent(message)}`;
}

/* -------------------------------------------------------------------------- */
/* Estados, pagos y copys de confirmación/error                                */
/* -------------------------------------------------------------------------- */

export const ORDER_STATUS_LABELS: Record<EstadoPedidoPublico, string> = {
  Nuevo: 'Pedido recibido',
  Confirmado: 'Confirmado',
  EnPreparacion: 'En preparación',
  Enviado: 'Enviado',
  Entregado: 'Entregado',
  Cancelado: 'Cancelado',
};

export const PAYMENT_STATUS_LABELS: Record<EstadoPagoPublico, string> = {
  Pendiente: 'Pago pendiente',
  Pagado: 'Pagado',
  Rechazado: 'Pago rechazado',
  Reembolsado: 'Reembolsado',
};

export const DELIVERY_METHOD_LABELS: Record<MetodoEntrega, string> = {
  Envio: 'Envío nacional',
  Recogida: 'Recogida en tostaduría',
};

export const PAYMENT_METHOD_LABELS: Record<MetodoPago, string> = {
  Contraentrega: 'Contraentrega',
  Transferencia: 'Transferencia bancaria',
  CoordinarPorWhatsApp: 'Coordinar por WhatsApp',
};

export const ORDER_STATUS_STEPS: ReadonlyArray<{
  estado: Exclude<EstadoPedidoPublico, 'Cancelado'>;
  label: string;
}> = [
  { estado: 'Nuevo', label: 'Recibido' },
  { estado: 'Confirmado', label: 'Confirmado' },
  { estado: 'EnPreparacion', label: 'En preparación' },
  { estado: 'Enviado', label: 'Enviado' },
  { estado: 'Entregado', label: 'Entregado' },
];

export function isTerminalOrderStatus(estado: EstadoPedidoPublico): boolean {
  return estado === 'Cancelado' || estado === 'Entregado';
}

export function getOrderStatusDescription(
  estado: EstadoPedidoPublico,
  metodoPago?: MetodoPago | null,
): string {
  switch (estado) {
    case 'Nuevo':
      return metodoPago === 'Transferencia'
        ? 'Recibimos tu pedido. Te contactaremos con los datos para realizar la transferencia y confirmar la preparación.'
        : metodoPago === 'CoordinarPorWhatsApp'
          ? 'Recibimos tu pedido. Escríbenos por WhatsApp para coordinar el pago y la entrega.'
          : 'Recibimos tu pedido. Te contactaremos para confirmar la entrega y el pago contraentrega.';
    case 'Confirmado':
      return 'Confirmamos tu pedido y pronto empezaremos a prepararlo.';
    case 'EnPreparacion':
      return 'Estamos seleccionando y empacando tu café. Te avisaremos cuando salga.';
    case 'Enviado':
      return 'Tu pedido va en camino. Conserva tu código para cualquier consulta.';
    case 'Entregado':
      return 'Pedido entregado. Gracias por elegir café de origen Grieta.';
    case 'Cancelado':
      return 'Este pedido fue cancelado. Si tienes dudas, escríbenos por WhatsApp indicando tu código.';
    default:
      return 'Consulta el estado de tu pedido con tu código y token.';
  }
}

export function getOrderStepIndex(estado: EstadoPedidoPublico): number {
  if (estado === 'Cancelado') {
    return -1;
  }
  return ORDER_STATUS_STEPS.findIndex((step) => step.estado === estado);
}

/* -------------------------------------------------------------------------- */
/* Errores del BFF / API                                                       */
/* -------------------------------------------------------------------------- */

function safeFieldErrors(value: unknown): Record<string, string[]> {
  if (!value || typeof value !== 'object' || Array.isArray(value)) {
    return {};
  }
  const result: Record<string, string[]> = {};
  for (const [key, raw] of Object.entries(value as Record<string, unknown>)) {
    if (Array.isArray(raw)) {
      const messages = raw.filter((item): item is string => typeof item === 'string');
      if (messages.length > 0) {
        result[key] = messages;
      }
    } else if (typeof raw === 'string') {
      result[key] = [raw];
    }
  }
  return result;
}

function parseRetryAfter(value: string | null | undefined): number | null {
  if (!value) {
    return null;
  }
  const seconds = Number(value);
  if (Number.isFinite(seconds) && seconds >= 0) {
    return Math.ceil(seconds);
  }
  const date = parseInstantDate(value)?.getTime() ?? Number.NaN;
  if (!Number.isFinite(date)) {
    return null;
  }
  return Math.max(0, Math.ceil((date - Date.now()) / 1000));
}

export function buildOrderError(
  status: number,
  bodyText: string,
  fallback = 'No pudimos completar la solicitud.',
  retryAfterHeader?: string | null,
): OrderRequestError {
  let parsed: Record<string, unknown> = {};
  if (bodyText) {
    try {
      const json: unknown = JSON.parse(bodyText);
      if (json && typeof json === 'object' && !Array.isArray(json)) {
        parsed = json as Record<string, unknown>;
      }
    } catch {
      // El cuerpo no es JSON; se usa el mensaje de respaldo.
    }
  }

  const fieldErrors = safeFieldErrors(parsed.errors);
  const detail =
    typeof parsed.detail === 'string' && parsed.detail.trim()
      ? parsed.detail.trim()
      : typeof parsed.message === 'string' && parsed.message.trim()
        ? parsed.message.trim()
        : null;
  const title =
    typeof parsed.title === 'string' && parsed.title.trim()
      ? parsed.title.trim()
      : status === 409
        ? 'Stock insuficiente'
        : status === 429
          ? 'Demasiadas solicitudes'
          : status === 404
            ? 'Pedido no encontrado'
            : 'Error';

  const firstFieldMessage = Object.values(fieldErrors).flat()[0] ?? null;

  let kind: OrderErrorKind;
  if (status === 409) kind = 'stock';
  else if (status === 429) kind = 'rate-limit';
  else if (status === 404) kind = 'not-found';
  else if (status === 400 || status === 413 || status === 415) kind = 'validation';
  else kind = 'server';

  let message = detail ?? firstFieldMessage ?? fallback;
  if (status === 409 && !detail) {
    message = 'Algún producto de tu selección ya no tiene el stock solicitado. Revisa tu carrito.';
  } else if (status === 429 && !detail) {
    message = 'Has hecho demasiados intentos. Espera un momento e inténtalo de nuevo.';
  } else if (status === 404 && !detail) {
    message = ORDER_TOKEN_EXPIRATION_COPY;
  }

  return {
    status,
    kind,
    title,
    message,
    fieldErrors,
    retryAfterSeconds: parseRetryAfter(retryAfterHeader),
  };
}

export async function readOrderResponseError(
  response: Response,
  fallback?: string,
): Promise<OrderRequestError> {
  let bodyText = '';
  try {
    bodyText = await response.text();
  } catch {
    bodyText = '';
  }
  const status = response.status === 0 ? 502 : response.status;
  return buildOrderError(
    status,
    bodyText,
    fallback,
    response.headers.get('retry-after'),
  );
}

export function isCreateOrderResponse(value: unknown): value is CreatePublicOrderResponse {
  if (!value || typeof value !== 'object' || Array.isArray(value)) {
    return false;
  }
  const record = value as Record<string, unknown>;
  return (
    typeof record.codigoPublico === 'string' &&
    record.codigoPublico.trim().length > 0 &&
    typeof record.tokenConsultaExpiraEn === 'string' &&
    typeof record.total === 'number' &&
    Array.isArray(record.items)
  );
}

export function isPublicOrderStatus(value: unknown): value is PublicOrderStatus {
  if (!value || typeof value !== 'object' || Array.isArray(value)) {
    return false;
  }
  const record = value as Record<string, unknown>;
  return (
    typeof record.codigoPublico === 'string' &&
    typeof record.estado === 'string' &&
    typeof record.total === 'number' &&
    Array.isArray(record.items)
  );
}

/* -------------------------------------------------------------------------- */
/* Catálogo fresco a través del BFF (mismo origen)                             */
/* -------------------------------------------------------------------------- */

type PagedProducts = {
  items?: PublicProduct[];
  page?: number;
  totalPages?: number;
};

export async function fetchCatalogViaBff(
  fetcher: typeof fetch = fetch,
  maxProducts = 200,
): Promise<PublicProduct[]> {
  const products: PublicProduct[] = [];
  const seen = new Set<string>();
  const pageSize = 48;
  const maxPages = Math.max(1, Math.ceil(maxProducts / pageSize));

  for (let page = 1; page <= maxPages; page += 1) {
    const response = await fetcher(`${PRODUCTS_BFF_PATH}?page=${page}&pageSize=${pageSize}`, {
      method: 'GET',
      headers: { Accept: 'application/json' },
      cache: 'no-store',
      credentials: 'omit',
    });

    if (!response.ok) {
      throw new Error('No se pudo actualizar el catálogo.');
    }

    const data = (await response.json()) as PagedProducts;
    const items = Array.isArray(data.items) ? data.items : [];
    for (const product of items) {
      if (product.slug && !seen.has(product.slug)) {
        seen.add(product.slug);
        products.push(product);
      }
    }

    const totalPages =
      typeof data.totalPages === 'number' && Number.isFinite(data.totalPages)
        ? data.totalPages
        : 1;
    if (page >= totalPages || items.length === 0 || products.length >= maxProducts) {
      break;
    }
  }

  return products.slice(0, maxProducts);
}

const API_TO_FORM_FIELD: Record<string, keyof CheckoutFormValues> = {
  clientenombre: 'clienteNombre',
  clienteemail: 'clienteEmail',
  clientetelefono: 'clienteTelefono',
  clientedocumento: 'clienteDocumento',
  metodoentrega: 'metodoEntrega',
  direccionentrega: 'direccionEntrega',
  ciudad: 'ciudad',
  departamento: 'departamento',
  codigopostal: 'codigoPostal',
  metodopago: 'metodoPago',
  notas: 'notas',
  aceptahabeasdata: 'aceptaHabeasData',
  honeypot: 'honeypot',
};

export function mapApiFieldErrorsToCheckout(
  fieldErrors: Record<string, string[]>,
): { formErrors: CheckoutFieldErrors; generalErrors: string[] } {
  const formErrors: CheckoutFieldErrors = {};
  const generalErrors: string[] = [];

  for (const [rawKey, messages] of Object.entries(fieldErrors)) {
    const message = messages[0];
    if (!message) {
      continue;
    }
    const normalized = rawKey.split(/[.[\]]/)[0].trim().toLowerCase();
    const field = API_TO_FORM_FIELD[normalized];
    if (field) {
      if (!formErrors[field]) {
        formErrors[field] = message;
      }
    } else {
      generalErrors.push(message);
    }
  }

  return { formErrors, generalErrors };
}

export type CheckoutLineView = CartLineView;
