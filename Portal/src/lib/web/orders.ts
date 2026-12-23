import type {
  AdminOrderDetailDto,
  AdminOrderEventDto,
  AdminOrderQuery,
  AdminOrderSummaryDto,
  EstadoPagoPedidoPublico,
  EstadoPedidoPublico,
  MetodoEntregaPedido,
  MetodoPagoPedido,
  TipoEventoPedidoPublico,
} from '@/lib/web/types';
import { ESTADOS_PEDIDO, ESTADOS_PAGO } from '@/lib/web/types';

export type OrderStatusFilter = 'all' | EstadoPedidoPublico;
export type OrderPaymentFilter = 'all' | EstadoPagoPedidoPublico;

export type OrderFilters = {
  estado: OrderStatusFilter;
  estadoPago: OrderPaymentFilter;
  fechaDesde: string;
  fechaHasta: string;
  codigo: string;
};

export const EMPTY_ORDER_FILTERS: OrderFilters = {
  estado: 'all',
  estadoPago: 'all',
  fechaDesde: '',
  fechaHasta: '',
  codigo: '',
};

const ORDER_STATUS_ORDER: Record<EstadoPedidoPublico, number> = {
  Nuevo: 1,
  Confirmado: 2,
  EnPreparacion: 3,
  Enviado: 4,
  Entregado: 5,
  Cancelado: 6,
};

export function estadoPedidoKey(estado: EstadoPedidoPublico): string {
  switch (estado) {
    case 'Confirmado':
      return 'orderStatusConfirmado';
    case 'EnPreparacion':
      return 'orderStatusEnPreparacion';
    case 'Enviado':
      return 'orderStatusEnviado';
    case 'Entregado':
      return 'orderStatusEntregado';
    case 'Cancelado':
      return 'orderStatusCancelado';
    default:
      return 'orderStatusNuevo';
  }
}

export function estadoPedidoColor(
  estado: EstadoPedidoPublico,
): 'default' | 'info' | 'warning' | 'success' | 'error' {
  switch (estado) {
    case 'Confirmado':
      return 'info';
    case 'EnPreparacion':
      return 'warning';
    case 'Enviado':
      return 'info';
    case 'Entregado':
      return 'success';
    case 'Cancelado':
      return 'error';
    default:
      return 'default';
  }
}

export function estadoPagoKey(estadoPago: EstadoPagoPedidoPublico): string {
  switch (estadoPago) {
    case 'Pagado':
      return 'paymentStatusPagado';
    case 'Rechazado':
      return 'paymentStatusRechazado';
    case 'Reembolsado':
      return 'paymentStatusReembolsado';
    default:
      return 'paymentStatusPendiente';
  }
}

export function estadoPagoColor(
  estadoPago: EstadoPagoPedidoPublico,
): 'default' | 'success' | 'warning' | 'error' {
  switch (estadoPago) {
    case 'Pagado':
      return 'success';
    case 'Rechazado':
      return 'error';
    case 'Reembolsado':
      return 'warning';
    default:
      return 'default';
  }
}

export function metodoEntregaKey(metodo: MetodoEntregaPedido): string {
  return metodo === 'Recogida' ? 'deliveryPickup' : 'deliveryShipping';
}

export function metodoPagoKey(metodo: MetodoPagoPedido): string {
  switch (metodo) {
    case 'Transferencia':
      return 'paymentMethodTransfer';
    case 'CoordinarPorWhatsApp':
      return 'paymentMethodWhatsApp';
    default:
      return 'paymentMethodCashOnDelivery';
  }
}

export function eventoPedidoKey(tipo: TipoEventoPedidoPublico): string {
  switch (tipo) {
    case 'CambioEstado':
      return 'eventChangeStatus';
    case 'CambioPago':
      return 'eventChangePayment';
    case 'ConversionVenta':
      return 'eventSaleConversion';
    case 'NotaInterna':
      return 'eventInternalNote';
    default:
      return 'eventCreation';
  }
}

/**
 * Réplica de la regla del backend: un pedido cancelado o entregado es terminal;
 * desde cualquier otro estado se puede avanzar a uno superior o cancelar.
 */
export function allowedOrderTransitions(estado: EstadoPedidoPublico): EstadoPedidoPublico[] {
  if (estado === 'Cancelado' || estado === 'Entregado') return [];

  const current = ORDER_STATUS_ORDER[estado];
  const next = ESTADOS_PEDIDO.filter(
    (candidate) => candidate !== 'Cancelado' && ORDER_STATUS_ORDER[candidate] > current,
  );
  return [...next, 'Cancelado'];
}

export function canConvertOrderToSale(
  detail: Pick<AdminOrderDetailDto, 'ventaId' | 'estado'>,
): boolean {
  return !detail.ventaId && detail.estado !== 'Cancelado';
}

export function isOrderTerminal(estado: EstadoPedidoPublico): boolean {
  return estado === 'Cancelado' || estado === 'Entregado';
}

function toDateBoundaryIso(value: string, endOfDay: boolean): string | undefined {
  const normalized = (value ?? '').trim();
  if (!normalized) return undefined;

  const dateOnly = /^\d{4}-\d{2}-\d{2}$/.test(normalized);
  const parsed = dateOnly
    ? new Date(`${normalized}T${endOfDay ? '23:59:59.999' : '00:00:00.000'}`)
    : new Date(normalized);
  if (Number.isNaN(parsed.getTime())) return undefined;
  return parsed.toISOString();
}

export function buildOrderQuery(filters: OrderFilters, page = 1, pageSize = 25): AdminOrderQuery {
  const query: AdminOrderQuery = { page, pageSize };
  if (filters.estado !== 'all') query.estado = filters.estado;
  if (filters.estadoPago !== 'all') query.estadoPago = filters.estadoPago;
  const desde = toDateBoundaryIso(filters.fechaDesde, false);
  const hasta = toDateBoundaryIso(filters.fechaHasta, true);
  if (desde) query.fechaDesde = desde;
  if (hasta) query.fechaHasta = hasta;
  const codigo = (filters.codigo ?? '').trim();
  if (codigo) query.codigo = codigo;
  return query;
}

export function hasActiveOrderFilters(filters: OrderFilters): boolean {
  return (
    filters.estado !== 'all' ||
    filters.estadoPago !== 'all' ||
    Boolean(filters.fechaDesde) ||
    Boolean(filters.fechaHasta) ||
    Boolean((filters.codigo ?? '').trim())
  );
}

export function sumOrdersTotal(orders: readonly AdminOrderSummaryDto[]): number {
  return orders.reduce((total, order) => total + (Number.isFinite(order.total) ? order.total : 0), 0);
}

export function sortOrderEvents(events: readonly AdminOrderEventDto[]): AdminOrderEventDto[] {
  return [...events].sort((a, b) => {
    const first = new Date(a.fechaEvento).getTime();
    const second = new Date(b.fechaEvento).getTime();
    if (Number.isNaN(first) || Number.isNaN(second)) return 0;
    return first - second;
  });
}

export function validateInternalNote(value: string): string | null {
  const normalized = (value ?? '').trim();
  if (!normalized) return 'validationNoteRequired';
  if (normalized.length > 1000) return 'validationNoteMaxLength';
  return null;
}

export function validateOptionalNote(value: string): string | null {
  return (value ?? '').trim().length > 1000 ? 'validationNoteMaxLength' : null;
}

export function parseSaleId(value: string): number | null {
  const normalized = (value ?? '').trim();
  if (!/^\d+$/.test(normalized)) return null;
  const parsed = Number(normalized);
  return Number.isSafeInteger(parsed) && parsed > 0 ? parsed : null;
}

export function formatWebDateTime(locale: string, value: string | null | undefined): string {
  if (!value) return '—';
  const parsed = new Date(value);
  if (Number.isNaN(parsed.getTime())) return value;
  try {
    return new Intl.DateTimeFormat(locale || 'es-CO', {
      year: 'numeric',
      month: 'short',
      day: '2-digit',
      hour: '2-digit',
      minute: '2-digit',
    }).format(parsed);
  } catch {
    return parsed.toISOString().slice(0, 16).replace('T', ' ');
  }
}

export function paymentStatuses(): readonly EstadoPagoPedidoPublico[] {
  return ESTADOS_PAGO;
}
