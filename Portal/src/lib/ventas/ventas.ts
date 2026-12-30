export {
  buildVentasHistorialQuery,
  ESTADO_PAGO_SIN_COBRO,
  SIN_CLIENTE_FILTRO,
  type VentasHistorialDireccion,
  type VentasHistorialFiltros,
  type VentasHistorialOrdenPor,
} from './historial';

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
  descuentoMonto: number;
  descuentoPorcentaje?: number | null;
  subtotalNeto?: number;
  esObsequio?: boolean;
  motivoObsequio?: string | null;
  precioReferenciaUnitario?: number | null;
  loteCafeId?: number | null;
  codigoLote?: string | null;
};

type DetalleVentaMontos = {
  subtotal: number;
  descuentoMonto?: number | null;
  descuentoPorcentaje?: number | null;
  subtotalNeto?: number | null;
  esObsequio?: boolean;
};

/**
 * Monto descontado de una línea de venta. Usa el descuento devuelto por el
 * backend y, si no viene, lo deduce a partir del subtotal y el subtotal neto.
 */
export function getDescuentoMontoDetalle(detalle: DetalleVentaMontos): number {
  if (detalle.esObsequio) return 0;
  if (typeof detalle.descuentoMonto === 'number' && Number.isFinite(detalle.descuentoMonto)) {
    return Math.max(0, detalle.descuentoMonto);
  }
  if (
    typeof detalle.subtotalNeto === 'number' &&
    Number.isFinite(detalle.subtotalNeto) &&
    Number.isFinite(detalle.subtotal)
  ) {
    return Math.max(0, detalle.subtotal - detalle.subtotalNeto);
  }
  return 0;
}

/**
 * Subtotal neto de una línea de venta. Usa subtotalNeto del backend y, si no
 * viene, resta el descuento al subtotal. Los obsequios siempre valen cero.
 */
export function getSubtotalNetoDetalle(detalle: DetalleVentaMontos): number {
  if (detalle.esObsequio) return 0;
  if (typeof detalle.subtotalNeto === 'number' && Number.isFinite(detalle.subtotalNeto)) {
    return Math.max(0, detalle.subtotalNeto);
  }
  const subtotal = Number.isFinite(detalle.subtotal) ? detalle.subtotal : 0;
  const descuento = getDescuentoMontoDetalle(detalle);
  return redondearMoneda(Math.max(0, subtotal - descuento));
}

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
  anuladoEn?: string | null;
  anuladoPorUsuarioId?: number | null;
  motivoAnulacion?: string | null;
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
  descuentoTotal?: number;
  creadoEn: string;
  detalles: VentaDetalleHistorial[];
  pagos: PagoVentaHistorial[];
};

export type PresentacionVentaHistorial = {
  presentacionCafeId: number;
  presentacionCodigo: string;
  presentacionNombre: string;
  pesoUnitarioGramos: number;
  cantidadPaquetes: number;
};

export type VentaHistorialItem = {
  ventaId: number;
  numeroVenta: number;
  fechaVenta: string;
  clienteId?: number | null;
  clienteNombre?: string | null;
  estado: VentaEstado | number;
  estadoEntrega: number;
  estadoPago: number | null;
  montoPagado: number;
  saldoPendiente: number;
  total: number;
  descuentoTotal?: number;
  unidades: number;
  codigosLote: string[];
  presentaciones?: PresentacionVentaHistorial[];
};

export type DesglosePresentacionVenta = {
  presentacionCafeId: number | null;
  presentacionNombre: string | null;
  pesoUnitarioGramos: number;
  cantidadPaquetes: number;
};

/** Pesos estándar que siempre se muestran en el desglose del historial. */
export const PESOS_PRESENTACIONES_VENTA = [250, 454, 2500] as const;

/**
 * Consolida las unidades vendidas por presentación. Garantiza las tres
 * presentaciones estándar (250 g, 454 g y 2.500 g), incluidas las que quedaron
 * en cero, y conserva cualquier otra presentación del catálogo para no perder
 * información.
 */
export function desglosarPresentacionesVenta(
  presentaciones: readonly PresentacionVentaHistorial[] | null | undefined,
): DesglosePresentacionVenta[] {
  const porPeso = new Map<number, DesglosePresentacionVenta>();

  for (const presentacion of presentaciones ?? []) {
    const cantidad = Number.isFinite(presentacion.cantidadPaquetes)
      ? presentacion.cantidadPaquetes
      : 0;
    const peso = Number.isFinite(presentacion.pesoUnitarioGramos)
      ? presentacion.pesoUnitarioGramos
      : 0;
    const existente = porPeso.get(peso);
    if (existente) {
      existente.cantidadPaquetes += cantidad;
      continue;
    }
    porPeso.set(peso, {
      presentacionCafeId: presentacion.presentacionCafeId,
      presentacionNombre: presentacion.presentacionNombre?.trim() || null,
      pesoUnitarioGramos: peso,
      cantidadPaquetes: cantidad,
    });
  }

  const desglose = PESOS_PRESENTACIONES_VENTA.map<DesglosePresentacionVenta>((peso) => {
    const existente = porPeso.get(peso);
    if (existente) {
      porPeso.delete(peso);
      return existente;
    }
    return {
      presentacionCafeId: null,
      presentacionNombre: null,
      pesoUnitarioGramos: peso,
      cantidadPaquetes: 0,
    };
  });

  const adicionales = Array.from(porPeso.values()).sort(
    (a, b) =>
      a.pesoUnitarioGramos - b.pesoUnitarioGramos ||
      (a.presentacionNombre ?? '').localeCompare(b.presentacionNombre ?? '', 'es', {
        sensitivity: 'base',
      }),
  );

  return [...desglose, ...adicionales];
}

export type TotalesHistorial = {
  productos: number;
  total: number;
  pagado: number;
  saldo: number;
};

export type VentasHistorialResponse = {
  items: VentaHistorialItem[];
  total: number;
  pagina: number;
  tamanoPagina: number;
  totalPaginas: number;
  resumen: TotalesHistorial;
};

export type VentaResumenClientesItem = {
  clienteId: number | null;
  clienteNombre: string | null;
  ventasRegistradas: number;
  ventasNoComputables: number;
  unidades: number;
  total: number;
  pagado: number;
  saldo: number;
  ultimaVenta: string;
};

export type VentasResumenClientesResponse = {
  items: VentaResumenClientesItem[];
  totalGrupos: number;
  totalVentas: number;
  totalVentasRegistradas: number;
  totalVentasNoComputables: number;
  pagina: number;
  tamanoPagina: number;
  totalPaginas: number;
  resumen: TotalesHistorial;
};

/** Indica si una venta está registrada (estado 1) y, por tanto, computa en totales. */
export function esVentaRegistrada(
  venta: { estado?: VentaEstado | number | null } | null | undefined,
): boolean {
  return venta?.estado === 1;
}

/** Suma las unidades (cantidadPaquetes) de todos los detalles de una venta, incluidos obsequios. */
export function contarUnidadesVenta(
  detalles: readonly Pick<VentaDetalleHistorial, 'cantidadPaquetes'>[] | null | undefined,
): number {
  return (detalles ?? []).reduce(
    (total, detalle) =>
      total + (Number.isFinite(detalle.cantidadPaquetes) ? detalle.cantidadPaquetes : 0),
    0,
  );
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
      productos: acumulado.productos + contarUnidadesVenta(venta.detalles),
      total: acumulado.total + totalVenta,
      pagado: acumulado.pagado + venta.montoPagado,
      saldo: acumulado.saldo + venta.saldoPendiente,
    };
  }, { productos: 0, total: 0, pagado: 0, saldo: 0 });
}

import { apiFetch } from '@/lib/api/client';
import {
  fromBusinessDateTimeLocalValue,
  isDateOnlyAfter,
  isDateOnlyBefore,
  isValidDateOnly,
  todayBusinessDate,
} from '@/lib/fechas';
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
  venta: Pick<VentaHistorial, 'total'> & { estadoPago: number | null },
): string {
  if (venta.estadoPago == null) return 'paymentStatusNotApplicable';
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

export const MOTIVO_ANULACION_PAGO_MAX_LENGTH = 250;

export type MotivoAnulacionPagoValidationResult = 'required' | 'maxLength' | null;

export function validateMotivoAnulacionPago(
  motivo: string,
): MotivoAnulacionPagoValidationResult {
  const trimmed = motivo.trim();
  if (!trimmed) return 'required';
  if (trimmed.length > MOTIVO_ANULACION_PAGO_MAX_LENGTH) return 'maxLength';
  return null;
}

export type AnularPagoVentaPayload = {
  motivo: string;
};

export type CreatePagoVentaPayload = {
  monto: number;
  fechaPago: string;
  metodoPago: string;
  referencia: string | null;
};

export type DescuentoVentaModalidad = 1 | 2;

export type VentaDescuento = {
  modalidad: DescuentoVentaModalidad;
  valor: number;
};

export type DescuentoLineaValidationResult =
  | 'invalid'
  | 'percentageRange'
  | 'exceedsSubtotal'
  | 'giftNotAllowed'
  | null;

export type VentaLineaCalculo = {
  cantidad: number;
  precioUnitario: number;
  descuento?: VentaDescuento | null;
  esObsequio?: boolean;
};

export type VentaTotales = {
  subtotalBruto: number;
  descuentoTotal: number;
  total: number;
};

/** Redondea un valor monetario a 2 decimales (AwayFromZero), igual que CosteoReglas en el backend. */
export function redondearMoneda(valor: number): number {
  if (!Number.isFinite(valor)) return 0;
  if (valor === 0) return 0;
  const abs = Math.abs(valor);
  const redondeado = Math.round((abs + Number.EPSILON * abs) * 100) / 100;
  return Math.sign(valor) * redondeado;
}

/** Redondea un porcentaje a 4 decimales (AwayFromZero), igual que CosteoReglas en el backend. */
export function redondearPorcentaje(valor: number): number {
  if (!Number.isFinite(valor)) return 0;
  if (valor === 0) return 0;
  const abs = Math.abs(valor);
  const redondeado = Math.round((abs + Number.EPSILON * abs) * 10000) / 10000;
  return Math.sign(valor) * redondeado;
}

export function calcularSubtotalBruto(cantidad: number, precioUnitario: number): number {
  if (
    !Number.isFinite(cantidad) ||
    !Number.isFinite(precioUnitario) ||
    cantidad <= 0 ||
    precioUnitario < 0
  ) {
    return 0;
  }
  return redondearMoneda(cantidad * precioUnitario);
}

export function calcularDescuentoLinea(
  subtotalBruto: number,
  descuento: VentaDescuento | null | undefined,
): number {
  if (!descuento || !Number.isFinite(subtotalBruto) || subtotalBruto <= 0) return 0;
  if (!Number.isFinite(descuento.valor) || descuento.valor <= 0) return 0;
  if (descuento.modalidad === 1) {
    const porcentaje = redondearPorcentaje(descuento.valor);
    if (porcentaje <= 0 || porcentaje >= 100) return 0;
    return redondearMoneda((subtotalBruto * porcentaje) / 100);
  }
  if (descuento.modalidad === 2) {
    return redondearMoneda(descuento.valor);
  }
  return 0;
}

export function calcularSubtotalNeto(
  subtotalBruto: number,
  descuento: VentaDescuento | null | undefined,
  esObsequio = false,
): number {
  if (esObsequio) return 0;
  const descuentoLinea = calcularDescuentoLinea(subtotalBruto, descuento);
  return redondearMoneda(Math.max(0, subtotalBruto - descuentoLinea));
}

export function validarDescuentoLinea(
  subtotalBruto: number,
  descuento: VentaDescuento | null | undefined,
  esObsequio = false,
): DescuentoLineaValidationResult {
  if (!descuento) return null;
  if (esObsequio) return 'giftNotAllowed';
  if (descuento.modalidad !== 1 && descuento.modalidad !== 2) return 'invalid';
  if (!Number.isFinite(descuento.valor) || descuento.valor <= 0) return 'invalid';
  if (descuento.modalidad === 1) {
    const porcentaje = redondearPorcentaje(descuento.valor);
    if (porcentaje <= 0 || porcentaje >= 100) return 'percentageRange';
  }
  if (!Number.isFinite(subtotalBruto) || subtotalBruto <= 0) return null;
  const descuentoMonto = calcularDescuentoLinea(subtotalBruto, descuento);
  if (!Number.isFinite(descuentoMonto) || descuentoMonto <= 0 || descuentoMonto >= subtotalBruto) {
    return 'exceedsSubtotal';
  }
  return null;
}

export function calcularTotalesVenta(
  lineas: readonly VentaLineaCalculo[],
): VentaTotales {
  let subtotalBrutoTotal = 0;
  let descuentoTotal = 0;
  let total = 0;

  for (const linea of lineas) {
    if (linea.esObsequio) continue;
    const subtotalBruto = calcularSubtotalBruto(linea.cantidad, linea.precioUnitario);
    if (subtotalBruto <= 0) continue;
    const descuentoLinea = calcularDescuentoLinea(subtotalBruto, linea.descuento);
    const subtotalNeto = calcularSubtotalNeto(subtotalBruto, linea.descuento);
    subtotalBrutoTotal += subtotalBruto;
    descuentoTotal += descuentoLinea;
    total += subtotalNeto;
  }

  return {
    subtotalBruto: redondearMoneda(subtotalBrutoTotal),
    descuentoTotal: redondearMoneda(descuentoTotal),
    total: redondearMoneda(total),
  };
}

export function calcularTotalVenta(lineas: readonly VentaLineaCalculo[]): number {
  return calcularTotalesVenta(lineas).total;
}

export type CreateVentaDetallePayload = {
  loteCafeId: number;
  presentacionCafeId: number;
  tipoCafeId: number;
  precioVentaId: number;
  cantidadPaquetes: number;
  esObsequio?: boolean;
  motivoObsequio?: string | null;
  descuento?: VentaDescuento | null;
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
  pagos: readonly { monto: number; anuladoEn?: string | null }[],
): VentaPaymentSummary {
  const totalPagado = pagos.reduce(
    (sum, pago) => (pago.anuladoEn ? sum : sum + pago.monto),
    0,
  );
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
  if (!fecha || !isValidDateOnly(fecha)) {
    return 'dateRequired';
  }
  if (isDateOnlyAfter(fecha, todayBusinessDate())) {
    return 'dateInvalid';
  }
  return null;
}

export type FechaVentaValidationResult =
  | 'required'
  | 'invalid'
  | 'future'
  | null;

export function validateFechaVentaInput(
  fechaInput: string,
  today: string = todayBusinessDate(),
): FechaVentaValidationResult {
  const fecha = fechaInput.trim();
  if (!fecha) return 'required';
  if (!isValidDateOnly(fecha)) return 'invalid';
  if (isDateOnlyAfter(fecha, today)) return 'future';
  return null;
}

/**
 * Convierte la fecha de venta seleccionada al payload del backend. La fecha
 * actual se sigue enviando como `null` para conservar el comportamiento
 * existente; una fecha anterior se envía como el inicio de ese día de negocio
 * en America/Bogota representado en ISO UTC.
 */
export function buildFechaVentaPayload(
  fechaInput: string,
  today: string = todayBusinessDate(),
): string | null {
  const fecha = fechaInput.trim();
  if (!isValidDateOnly(fecha)) return null;
  if (!isDateOnlyBefore(fecha, today)) return null;
  return fromBusinessDateTimeLocalValue(`${fecha}T00:00`);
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

export async function anularPagoVenta(
  ventaId: number,
  pagoId: number,
  payload: AnularPagoVentaPayload,
): Promise<void> {
  await apiFetch<void>(`/api/v1/ventas/ventas/${ventaId}/pagos/${pagoId}/anular`, {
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