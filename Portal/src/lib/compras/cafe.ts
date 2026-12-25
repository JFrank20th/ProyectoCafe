import type { EstadoCatalogoCafe } from '@/lib/inventario/cafe';

export type { EstadoCatalogoCafe };

/** Una carga de café para materia prima siempre pesa 125 kg. */
export const PESO_CARGA_CAFE_KG = 125;

export const COMPRAS_CAFE_API_BASE = '/api/v1/compras';
export const COMPRAS_CAFE_PATH = `${COMPRAS_CAFE_API_BASE}/compras`;
export const INVENTARIO_CAFE_PATH = `${COMPRAS_CAFE_API_BASE}/inventario`;
export const OBSERVACION_MAX_LENGTH = 250;

export type EstadoInventarioCompraCafe = 1 | 2 | 3 | 4 | 5;

export type EstadoUnificadoCompraCafe =
  | 'pendienteSecado'
  | 'enSecado'
  | 'disponible'
  | 'parcialmenteUtilizada'
  | 'agotada';

export type TipoMovimientoInventarioCompraCafe = 1 | 2 | 3 | 4 | 5 | 6;

export type ModalidadIncentivoCompraCafe = 1 | 2;

export type TipoEventoCompraCafe = 1 | 2;

export type MotivoBloqueoEliminacionCompraCafe = 1 | 2 | 3 | 4 | 5 | 6;

export type Caficultor = {
  caficultorId: number;
  tipoIdentificacion: string;
  numeroIdentificacion: string;
  nombre: string;
  telefono?: string | null;
  vereda?: string | null;
  finca?: string | null;
  observacion?: string | null;
  estado: EstadoCatalogoCafe;
  creadoEn: string;
  actualizadoEn?: string | null;
};

export type TipoCompraCafe = {
  tipoCompraCafeId: number;
  codigo: string;
  nombre: string;
  requiereSecado: boolean;
  porcentajePrecioCarga: number;
  estado: EstadoCatalogoCafe;
  creadoEn: string;
  actualizadoEn?: string | null;
};

export type VariedadCafe = {
  variedadCafeId: number;
  codigo: string;
  nombre: string;
  estado: EstadoCatalogoCafe;
  creadoEn: string;
  actualizadoEn?: string | null;
};

export type CompraCafeIncentivo = {
  compraCafeIncentivoId: number;
  modalidadAplicada: ModalidadIncentivoCompraCafe;
  valorAplicado: number;
  montoCalculado: number;
};

export type SecadoCompraCafe = {
  secadoCompraCafeId: number;
  compraCafeId: number;
  fechaRecoleccion: string;
  pesoFinalKg: number;
  fechaPesajeFinal?: string | null;
  completo: boolean;
  reduccionKg: number;
  reduccionPorcentaje: number;
  observacion?: string | null;
  registradoPorUsuarioId?: number | null;
  creadoEn: string;
};

export type MovimientoInventarioCompraCafe = {
  movimientoInventarioCompraCafeId: number;
  compraCafeId: number;
  tipoMovimiento: TipoMovimientoInventarioCompraCafe;
  pesoKg: number;
  fechaMovimiento: string;
  secadoCompraCafeId?: number | null;
  loteCafeId?: number | null;
  referencia?: string | null;
  observacion?: string | null;
  usuarioId?: number | null;
  creadoEn: string;
};

export type InventarioCompraCafeResumen = {
  compraCafeId: number;
  numeroCompra: number;
  fechaCompra: string;
  caficultorId: number;
  caficultorNombreAplicado: string;
  caficultorIdentificacionAplicada: string;
  tipoCompraCafeId: number;
  tipoCompraCodigoAplicado: string;
  tipoCompraNombreAplicado: string;
  variedadCafeId?: number | null;
  variedadCodigoAplicado?: string | null;
  variedadNombreAplicado?: string | null;
  requiereSecadoAplicado: boolean;
  pesoInicialKg: number;
  pesoEntradaSecadoKg: number;
  pesoFinalSecadoKg: number;
  pesoPendienteSecadoKg: number;
  pesoConsumidoKg: number;
  pesoAjustadoKg: number;
  pesoDisponibleKg: number;
  estado: EstadoInventarioCompraCafe;
  cantidadEtapasSecado: number;
  creadoEn: string;
  actualizadoEn?: string | null;
};

export type InventarioCompraCafeDetalle = {
  inventario: InventarioCompraCafeResumen;
  secados: SecadoCompraCafe[];
  movimientos: MovimientoInventarioCompraCafe[];
  eventos: CompraCafeEvento[];
};

export type InventarioCompraCafeFiltro = {
  numeroCompra?: number | null;
  caficultorId?: number | null;
  variedadCafeId?: number | null;
  tipoCompraCafeId?: number | null;
  estado?: number | null;
  soloDisponibles?: boolean | null;
};

export type CompraCafeEvento = {
  compraCafeEventoId: number;
  tipoEvento: TipoEventoCompraCafe;
  fechaEvento: string;
  descripcion?: string | null;
  usuarioId?: number | null;
};

export type CompraCafeResumen = {
  compraCafeId: number;
  numeroCompra: number;
  fechaCompra: string;
  caficultorId: number;
  caficultorNombreAplicado: string;
  caficultorIdentificacionAplicada: string;
  tipoCompraCafeId: number;
  tipoCompraCodigoAplicado: string;
  tipoCompraNombreAplicado: string;
  variedadCafeId?: number | null;
  variedadCodigoAplicado?: string | null;
  variedadNombreAplicado?: string | null;
  requiereSecadoAplicado: boolean;
  pesoInicialKg: number;
  /** Peso final del café seco: inicial si no requiere secado o sigue pendiente; final registrado si el secado está completo. */
  pesoFinalKg: number;
  precioCargaAplicado: number;
  pesoCargaKgAplicado: number;
  porcentajePrecioCargaAplicado: number;
  valorBase: number;
  valorIncentivos: number;
  totalPagar: number;
  observacion?: string | null;
  creadoEn: string;
};

export type CompraCafeConsumoLote = {
  movimientoInventarioCompraCafeId: number;
  loteCafeId: number;
  codigoLote: string;
  pesoKg: number;
  fechaMovimiento: string;
  esMezcla: boolean;
  pesoMateriaPrimaKg?: number | null;
  pesoProducidoKg?: number | null;
};

export type CompraCafeDetalle = CompraCafeResumen & {
  registradoPorUsuarioId?: number | null;
  actualizadoEn?: string | null;
  puedeEditarse: boolean;
  motivoBloqueoEdicion?: MotivoBloqueoEliminacionCompraCafe | null;
  puedeAjustarInventario: boolean;
  motivoBloqueoAjusteInventario?: MotivoBloqueoEliminacionCompraCafe | null;
  puedeEliminarse: boolean;
  motivoBloqueoEliminacion?: MotivoBloqueoEliminacionCompraCafe | null;
  incentivos: CompraCafeIncentivo[];
  secados: SecadoCompraCafe[];
  inventario: InventarioCompraCafeResumen | null;
  movimientosInventario: MovimientoInventarioCompraCafe[];
  consumosLote?: CompraCafeConsumoLote[];
  eventos: CompraCafeEvento[];
};

export type CompraCafeFiltro = {
  numeroCompra?: number | null;
  caficultorId?: number | null;
  tipoCompraCafeId?: number | null;
  estado?: number | null;
  fechaDesde?: string | null;
  fechaHasta?: string | null;
};

export type CreateCompraCafeIncentivoPayload = {
  modalidad: ModalidadIncentivoCompraCafe;
  valor: number;
};

export type CreateCompraCafePayload = {
  caficultorId: number;
  fechaCompra?: string | null;
  tipoCompraCafeId: number;
  variedadCafeId: number;
  pesoInicialKg: number;
  precioCarga: number;
  incentivo: CreateCompraCafeIncentivoPayload | null;
  observacion?: string | null;
};

export type RegistrarSecadoCompraCafePayload = {
  fechaRecoleccion: string;
  pesoFinalKg: number;
  fechaPesajeFinal?: string | null;
  completo: boolean;
  observacion?: string | null;
};

/** Alias con el nombre exacto del DTO del backend. */
export type CreateCompraCafeRequest = CreateCompraCafePayload;
export type UpdateCompraCafePayload = CreateCompraCafePayload;
export type UpdateCompraCafeRequest = UpdateCompraCafePayload;
export type RegistrarSecadoCompraCafeRequest = RegistrarSecadoCompraCafePayload;

export type AjustarInventarioCompraCafePayload = {
  pesoDisponibleObjetivoKg: number;
  observacion: string;
};

export type AjustarInventarioCompraCafeRequest = {
  pesoDisponibleObjetivoKg?: number | null;
  pesoDisponibleKg?: number | null;
  observacion?: string | null;
};

export type LiquidacionCompraIncentivoInput = {
  modalidad: ModalidadIncentivoCompraCafe;
  valor: number;
};

export type LiquidacionCompraIncentivoDetalle = LiquidacionCompraIncentivoInput & {
  montoCalculado: number;
};

export type CalcularLiquidacionCompraInput = {
  pesoKg: number;
  precioCarga: number;
  porcentajePrecioCarga: number;
  incentivo?: LiquidacionCompraIncentivoInput | null;
};

export type LiquidacionCompra = {
  valorBase: number;
  incentivo: LiquidacionCompraIncentivoDetalle | null;
  valorIncentivos: number;
  totalPagar: number;
};

export type ReduccionSecado = {
  kg: number;
  porcentaje: number;
};

export type ChipColor = 'default' | 'info' | 'success' | 'warning' | 'error';

/**
 * Redondea a los decimales indicados con semántica AwayFromZero, equivalente
 * a Math.Round(value, decimals, MidpointRounding.AwayFromZero) del backend.
 */
export function redondear(valor: number, decimales: number): number {
  if (!Number.isFinite(valor)) return valor;
  if (decimales < 0) return valor;

  const factor = 10 ** decimales;
  const escalado = valor * factor;
  const absoluto = Math.abs(escalado);
  // Corrige la representación binaria en los valores que caen justo en .5.
  const ajustado = absoluto + Number.EPSILON * Math.max(1, absoluto);
  const redondeado = Math.round(ajustado) / factor;

  return escalado < 0 ? -redondeado : redondeado;
}

export const roundAwayFromZero = redondear;

export function redondearMoneda(valor: number): number {
  return redondear(valor, 2);
}

export function redondearPeso(valor: number): number {
  return redondear(valor, 3);
}

export function redondearPorcentaje(valor: number): number {
  return redondear(valor, 4);
}

export function calcularValorBase(
  pesoKg: number,
  precioCarga: number,
  porcentajePrecioCarga: number,
): number {
  return redondearMoneda(
    (pesoKg / PESO_CARGA_CAFE_KG) *
      precioCarga *
      (porcentajePrecioCarga / 100),
  );
}

/** Precio final por kilogramo a pagar, calculado sobre el total liquidado. */
export function calcularPrecioFinalPorKg(
  totalPagar: number,
  pesoKg: number,
): number {
  return pesoKg > 0 ? redondearMoneda(totalPagar / pesoKg) : 0;
}

export function calcularMontoIncentivo(
  modalidad: ModalidadIncentivoCompraCafe,
  valor: number,
  pesoKg: number,
  valorBase: number,
): number {
  switch (modalidad) {
    case 1:
      return redondearMoneda(valor * pesoKg);
    case 2:
      return redondearMoneda((valorBase * valor) / 100);
    default:
      throw new Error(`Modalidad de incentivo no soportada: ${modalidad}`);
  }
}

export function calcularLiquidacionCompra({
  pesoKg,
  precioCarga,
  porcentajePrecioCarga,
  incentivo,
}: CalcularLiquidacionCompraInput): LiquidacionCompra {
  const valorBase = calcularValorBase(
    pesoKg,
    precioCarga,
    porcentajePrecioCarga,
  );
  // El incentivo único usa el valor base original: no hay cascada.
  const detalle = incentivo
    ? {
        ...incentivo,
        montoCalculado: calcularMontoIncentivo(
          incentivo.modalidad,
          incentivo.valor,
          pesoKg,
          valorBase,
        ),
      }
    : null;
  const valorIncentivos = detalle ? detalle.montoCalculado : 0;

  return {
    valorBase,
    incentivo: detalle,
    valorIncentivos,
    totalPagar: redondearMoneda(valorBase + valorIncentivos),
  };
}

export function calcularReduccionSecado(
  pesoInicialKg: number,
  pesoFinalKg: number,
): ReduccionSecado {
  const diferenciaKg = pesoInicialKg - pesoFinalKg;

  return {
    kg: redondearPeso(diferenciaKg),
    porcentaje:
      pesoInicialKg > 0
        ? redondearPorcentaje((diferenciaKg / pesoInicialKg) * 100)
        : 0,
  };
}

export function formatCop(locale: string, value: number): string {
  return new Intl.NumberFormat(locale, {
    style: 'currency',
    currency: 'COP',
    minimumFractionDigits: 0,
    maximumFractionDigits: 2,
  }).format(value);
}

export const formatCurrencyCop = formatCop;

export function formatFecha(locale: string, value: string | null | undefined): string {
  if (!value) return '—';

  const dateOnly = value.slice(0, 10);
  if (isIsoDate(dateOnly)) {
    const [year, month, day] = dateOnly.split('-').map(Number);
    return new Intl.DateTimeFormat(locale, {
      dateStyle: 'medium',
      timeZone: 'UTC',
    }).format(new Date(Date.UTC(year, month - 1, day)));
  }

  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;

  return new Intl.DateTimeFormat(locale, { dateStyle: 'medium' }).format(date);
}

export function formatFechaHora(locale: string, value: string | null | undefined): string {
  if (!value) return '—';

  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;

  return new Intl.DateTimeFormat(locale, {
    dateStyle: 'medium',
    timeStyle: 'short',
  }).format(date);
}

export function toDateOnly(value: string | null | undefined): string {
  return value ? value.slice(0, 10) : '';
}

export function formatKg(locale: string, value: number): string {
  return new Intl.NumberFormat(locale, {
    style: 'unit',
    unit: 'kilogram',
    unitDisplay: 'short',
    maximumFractionDigits: 3,
  }).format(value);
}

export function formatPorcentaje(locale: string, value: number): string {
  return new Intl.NumberFormat(locale, {
    style: 'percent',
    maximumFractionDigits: 4,
  }).format(value / 100);
}

export const formatPercentage = formatPorcentaje;

export function estadoCatalogoCompraKey(
  estado: EstadoCatalogoCafe,
): 'catalogStateActive' | 'catalogStateInactive' | 'catalogStateDeleted' {
  if (estado === 2) return 'catalogStateInactive';
  if (estado === 3) return 'catalogStateDeleted';
  return 'catalogStateActive';
}

export function derivarEstadoUnificadoCompra(
  estadoInventario: EstadoInventarioCompraCafe | null | undefined,
): EstadoUnificadoCompraCafe | null {
  if (estadoInventario === null || estadoInventario === undefined) return null;

  switch (estadoInventario) {
    case 1:
      return 'pendienteSecado';
    case 2:
      return 'enSecado';
    case 3:
      return 'disponible';
    case 4:
      return 'parcialmenteUtilizada';
    default:
      return 'agotada';
  }
}

export function estadoUnificadoKey(estado: EstadoUnificadoCompraCafe): string {
  switch (estado) {
    case 'pendienteSecado':
      return 'inventoryStatePendingDrying';
    case 'enSecado':
      return 'inventoryStateDrying';
    case 'disponible':
      return 'inventoryStateAvailable';
    case 'parcialmenteUtilizada':
      return 'inventoryStatePartiallyUsed';
    default:
      return 'inventoryStateDepleted';
  }
}

export function estadoUnificadoColor(
  estado: EstadoUnificadoCompraCafe,
): ChipColor {
  switch (estado) {
    case 'pendienteSecado':
      return 'warning';
    case 'enSecado':
      return 'info';
    case 'disponible':
      return 'success';
    case 'parcialmenteUtilizada':
      return 'info';
    default:
      return 'default';
  }
}

export function estadoInventarioKey(estado: EstadoInventarioCompraCafe): string {
  switch (estado) {
    case 1:
      return 'inventoryStatePendingDrying';
    case 2:
      return 'inventoryStateDrying';
    case 3:
      return 'inventoryStateAvailable';
    case 4:
      return 'inventoryStatePartiallyUsed';
    default:
      return 'inventoryStateDepleted';
  }
}

export function estadoInventarioColor(
  estado: EstadoInventarioCompraCafe,
): ChipColor {
  switch (estado) {
    case 1:
      return 'warning';
    case 2:
      return 'info';
    case 3:
      return 'success';
    case 4:
      return 'info';
    default:
      return 'default';
  }
}

export function movimientoInventarioKey(tipo: TipoMovimientoInventarioCompraCafe): string {
  switch (tipo) {
    case 2:
      return 'movementDryingEntry';
    case 3:
      return 'movementLotConsumption';
    case 4:
      return 'movementConsumptionReversal';
    case 5:
      return 'movementPositiveAdjustment';
    case 6:
      return 'movementNegativeAdjustment';
    default:
      return 'movementPurchaseEntry';
  }
}

export function movimientoInventarioEsEntrada(
  tipo: TipoMovimientoInventarioCompraCafe,
): boolean {
  return tipo === 1 || tipo === 2 || tipo === 4 || tipo === 5;
}

/** Pendiente de secado con la misma tolerancia de 0.001 kg del backend. */
export function calcularPendienteSecado(
  pesoInicialKg: number,
  pesoEntradaSecadoKg: number,
): number {
  return Math.max(0, redondearPeso(pesoInicialKg - pesoEntradaSecadoKg));
}

export function modalidadIncentivoKey(
  modalidad: ModalidadIncentivoCompraCafe,
): string {
  return modalidad === 2 ? 'incentivePercentage' : 'incentiveFixedPerKg';
}

export function tipoEventoCompraKey(tipo: TipoEventoCompraCafe): string {
  return tipo === 2 ? 'eventDryingRegistered' : 'eventRegistered';
}

export function motivoBloqueoEliminacionKey(
  motivo: MotivoBloqueoEliminacionCompraCafe | null | undefined,
): string {
  switch (motivo) {
    case 6:
      return 'deleteBlockedAssociatedRoastLot';
    case 4:
      return 'deleteBlockedCosts';
    default:
      return 'deleteBlockedGeneric';
  }
}

export function motivoBloqueoEdicionKey(
  motivo: MotivoBloqueoEliminacionCompraCafe | null | undefined,
): string {
  switch (motivo) {
    case 6:
      return 'editBlockedAssociatedRoastLot';
    default:
      return 'editBlockedGeneric';
  }
}

export function motivoBloqueoAjusteKey(
  motivo: MotivoBloqueoEliminacionCompraCafe | null | undefined,
): string {
  switch (motivo) {
    case 6:
      return 'adjustBlockedAssociatedRoastLot';
    default:
      return 'adjustBlockedGeneric';
  }
}

/**
 * Ordena los eventos de trazabilidad de forma cronológica y usa el id como
 * desempate estable cuando comparten el mismo instante.
 */
export function ordenarEventosCompra(
  eventos: readonly CompraCafeEvento[],
): CompraCafeEvento[] {
  return [...eventos].sort((a, b) => {
    const fechaA = new Date(a.fechaEvento).getTime();
    const fechaB = new Date(b.fechaEvento).getTime();

    if (Number.isFinite(fechaA) && Number.isFinite(fechaB) && fechaA !== fechaB) {
      return fechaA - fechaB;
    }

    return a.compraCafeEventoId - b.compraCafeEventoId;
  });
}

export function isIsoDate(value: string): boolean {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(value)) return false;

  const [year, month, day] = value.split('-').map(Number);
  const date = new Date(Date.UTC(year, month - 1, day));

  return (
    date.getUTCFullYear() === year &&
    date.getUTCMonth() === month - 1 &&
    date.getUTCDate() === day
  );
}

export function parseDecimalInput(value: string): number | null {
  const normalized = value.trim().replace(',', '.');
  if (!normalized) return null;
  if (!/^[+-]?(?:\d+|\d*\.\d+)$/.test(normalized)) return null;

  const parsed = Number(normalized);
  return Number.isFinite(parsed) ? parsed : null;
}

export function decimalPlaces(value: string): number {
  const normalized = value.trim().replace(',', '.');
  const fraction = normalized.split('.')[1] ?? '';

  return fraction.replace(/0+$/, '').length;
}
