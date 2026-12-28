export type VentaEstado = 1 | 2 | 3;

export type VentaDetalleHistorial = {
  ventaDetalleId: number;
  presentacionCafeId: number;
  presentacionCodigo: string;
  presentacionNombre: string;
  tipoCafeId: number;
  tipoCafeCodigo: string;
  tipoCafeNombre: string;
  precioVentaId: number;
  cantidadPaquetes: number;
  precioUnitario: number;
  subtotal: number;
  esObsequio?: boolean;
  motivoObsequio?: string | null;
  precioReferenciaUnitario?: number | null;
  loteCafeId?: number | null;
  codigoLote?: string | null;
};

export type LoteVentaOpcion = {
  loteCafeId: number;
  codigoLote: string;
  fechaProduccion: string;
};

/** Códigos de lote únicos de los detalles de una venta, en el orden en que aparecen. */
export function getCodigosLoteVenta(
  detalles: readonly Pick<VentaDetalleHistorial, 'codigoLote'>[] | null | undefined,
): string[] {
  const codigos: string[] = [];
  const vistos = new Set<string>();
  for (const detalle of detalles ?? []) {
    const codigo = detalle.codigoLote?.trim();
    if (!codigo || vistos.has(codigo)) continue;
    vistos.add(codigo);
    codigos.push(codigo);
  }
  return codigos;
}

export type PagoVentaHistorial = {
  pagoVentaId: number;
  ventaId: number;
  monto: number;
  fechaPago: string;
  metodoPago: string;
  referencia?: string | null;
  usuarioId?: number | null;
  creadoEn: string;
};

export type VentaHistorial = {
  ventaId: number;
  numeroVenta: number;
  fechaVenta: string;
  clienteId?: number | null;
  clienteNombre?: string | null;
  estado: VentaEstado | number;
  estadoEntrega: number;
  canceladoEn?: string | null;
  motivoCancelacion?: string | null;
  anuladoEn?: string | null;
  motivoAnulacion?: string | null;
  estadoPago: number;
  montoPagado: number;
  saldoPendiente: number;
  observacion?: string | null;
  total: number;
  creadoEn: string;
  detalles: VentaDetalleHistorial[];
  pagos: PagoVentaHistorial[];
};

export type TotalesHistorial = {
  productos: number;
  total: number;
  pagado: number;
  saldo: number;
};

/** Indica si una venta está registrada (estado 1) y, por tanto, computa en totales. */
export function esVentaRegistrada(
  venta: { estado?: VentaEstado | number | null } | null | undefined,
): boolean {
  return venta?.estado === 1;
}

/** Consolida los totales de las ventas visibles en el historial. */
export function calcularTotalesHistorial(
  ventas: readonly (Pick<
    VentaHistorial,
    'detalles' | 'total' | 'montoPagado' | 'saldoPendiente' | 'estado'
  > & { totalNeto?: number | null })[],
): TotalesHistorial {
  return ventas.reduce<TotalesHistorial>((acumulado, venta) => {
    if (!esVentaRegistrada(venta)) return acumulado;
    const totalVenta = venta.totalNeto ?? venta.total;
    return {
      productos: acumulado.productos + venta.detalles.length,
      total: acumulado.total + totalVenta,
      pagado: acumulado.pagado + venta.montoPagado,
      saldo: acumulado.saldo + venta.saldoPendiente,
    };
  }, { productos: 0, total: 0, pagado: 0, saldo: 0 });
}

import { apiFetch } from '@/lib/api/client';
import type { LoteCafeResumen } from '@/lib/inventario/cafe';

export type EstadoEntregaVenta = 1 | 3 | 4;

export const ESTADO_ENTREGA_PENDIENTE_PREPARACION: EstadoEntregaVenta = 1;
export const ESTADOS_ENTREGA_VENTA: readonly EstadoEntregaVenta[] = [1, 3, 4];

export const METODOS_PAGO_VENTA = ['Efectivo', 'Transferencia', 'Consignación', 'Otro'] as const;

const ESTADO_ENTREGA_KEYS: Record<number, string> = {
  1: 'deliveryStatusPendingPreparation',
  3: 'deliveryStatusReadyToDeliver',
  4: 'deliveryStatusDelivered',
};

const ESTADO_PAGO_KEYS: Record<number, string> = {
  1: 'paymentStatusPending',
  2: 'paymentStatusPartial',
  3: 'paymentStatusPaid',
};

export function estadoEntregaTranslationKey(value: number): string {
  return ESTADO_ENTREGA_KEYS[value] ?? ESTADO_ENTREGA_KEYS[ESTADO_ENTREGA_PENDIENTE_PREPARACION];
}

export function estadoPagoTranslationKey(value: number): string {
  return ESTADO_PAGO_KEYS[value] ?? ESTADO_PAGO_KEYS[1];
}

/**
 * Estado de pago de una venta en borrador. Una venta con total cero (por
 * ejemplo, compuesta solo por obsequios) no requiere cobro.
 */
export function estadoPagoBorradorTranslationKey(
  totalVenta: number,
  totalPagado: number,
): string {
  if (totalVenta <= 0) return 'paymentStatusNoCharge';
  if (totalPagado <= 0) return estadoPagoTranslationKey(1);
  if (totalPagado >= totalVenta) return estadoPagoTranslationKey(3);
  return estadoPagoTranslationKey(2);
}

/** Una venta con total cero (por ejemplo, solo obsequios) no requiere cobro. */
export function esVentaSinCobro(
  venta: Pick<VentaHistorial, 'total'> | null | undefined,
): boolean {
  return Boolean(venta && Number.isFinite(venta.total) && venta.total <= 0);
}

/**
 * Etiqueta de estado de pago para una venta ya registrada. Las ventas sin
 * cobro no se presentan como pendientes/deuda aunque el backend las marque
 * como pagadas por tener total cero.
 */
export function estadoPagoVentaTranslationKey(
  venta: Pick<VentaHistorial, 'total' | 'estadoPago'>,
): string {
  if (esVentaSinCobro(venta)) return 'paymentStatusNoCharge';
  return estadoPagoTranslationKey(venta.estadoPago);
}

export const MOTIVO_OBSEQUIO_MAX_LENGTH = 250;

export type MotivoObsequioValidationResult = 'required' | 'maxLength' | null;

export function validateMotivoObsequio(motivo: string): MotivoObsequioValidationResult {
  const trimmed = motivo.trim();
  if (!trimmed) return 'required';
  if (trimmed.length > MOTIVO_OBSEQUIO_MAX_LENGTH) return 'maxLength';
  return null;
}

export type CreatePagoVentaPayload = {
  monto: number;
  fechaPago: string;
  metodoPago: string;
  referencia: string | null;
};

export type CreateVentaDetallePayload = {
  loteCafeId: number;
  presentacionCafeId: number;
  tipoCafeId: number;
  precioVentaId: number;
  cantidadPaquetes: number;
  esObsequio?: boolean;
  motivoObsequio?: string | null;
};

export type CreateVentaPayload = {
  clienteId: number | null;
  vendedorId: number | null;
  fechaVenta: string | null;
  observacion: string | null;
  estadoEntrega: number;
  pagos: CreatePagoVentaPayload[];
  detalles: CreateVentaDetallePayload[];
};

export type VentaPaymentSummary = {
  totalVenta: number;
  totalPagado: number;
  saldoPendiente: number;
};

export function calculateVentaPaymentSummary(
  totalVenta: number,
  pagos: readonly { monto: number }[],
): VentaPaymentSummary {
  const totalPagado = pagos.reduce((sum, pago) => sum + pago.monto, 0);
  return {
    totalVenta,
    totalPagado,
    saldoPendiente: totalVenta - totalPagado,
  };
}

export type PagoVentaValidationResult =
  | 'invalid'
  | 'exceeds'
  | 'dateRequired'
  | 'dateInvalid'
  | null;

function todayIsoDate(): string {
  const now = new Date();
  const month = String(now.getMonth() + 1).padStart(2, '0');
  const day = String(now.getDate()).padStart(2, '0');
  return `${now.getFullYear()}-${month}-${day}`;
}

export function validatePagoVentaInput(
  montoInput: string,
  saldoPendiente: number,
  fechaInput = '',
): PagoVentaValidationResult {
  const monto = Number(montoInput.trim());
  if (!Number.isFinite(monto) || monto <= 0) {
    return 'invalid';
  }
  if (monto > saldoPendiente) {
    return 'exceeds';
  }
  const fecha = fechaInput.trim();
  if (!fecha || Number.isNaN(new Date(fecha).getTime())) {
    return 'dateRequired';
  }
  if (fecha > todayIsoDate()) {
    return 'dateInvalid';
  }
  return null;
}

export function isLoteVendible(lote: LoteCafeResumen): boolean {
  return lote.trazabilidadCompleta !== false;
}

export function filterLotesVendibles(
  lotes: readonly LoteCafeResumen[],
): LoteCafeResumen[] {
  return lotes.filter(isLoteVendible);
}

export function countLotesSinTrazabilidad(
  lotes: readonly LoteCafeResumen[],
): number {
  return lotes.filter((lote) => !isLoteVendible(lote)).length;
}

export type MovimientoAsociado = {
  movimientoLoteCafeId: number;
  loteCodigo: string;
  tipoMovimiento: number;
  cantidadPaquetes: number;
  fechaMovimiento: string;
  referencia?: string | null;
};

export async function cancelVenta(ventaId: number, motivo: string): Promise<void> {
  await apiFetch<void>(`/api/v1/ventas/ventas/${ventaId}/cancelar`, {
    method: 'POST',
    body: JSON.stringify({ motivo }),
  });
}

export async function anulateVenta(ventaId: number, motivo: string): Promise<void> {
  await apiFetch<void>(`/api/v1/ventas/ventas/${ventaId}/anular`, {
    method: 'POST',
    body: JSON.stringify({ motivo }),
  });
}

export async function createVenta(payload: CreateVentaPayload): Promise<{ ventaId: number }> {
  return apiFetch<{ ventaId: number }>('/api/v1/ventas/ventas', {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function registerPagoVenta(
  ventaId: number,
  payload: CreatePagoVentaPayload,
): Promise<PagoVentaHistorial> {
  return apiFetch<PagoVentaHistorial>(`/api/v1/ventas/ventas/${ventaId}/pagos`, {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function updateEstadoEntregaVenta(
  ventaId: number,
  estadoEntrega: number,
): Promise<void> {
  await apiFetch<void>(`/api/v1/ventas/ventas/${ventaId}/estado-entrega`, {
    method: 'PUT',
    body: JSON.stringify({ estadoEntrega }),
  });
}