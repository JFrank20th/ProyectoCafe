import {
  formatBusinessDate,
  formatDateOnly,
  formatInstant,
  isDateOnlyInRange,
  isValidDateOnly,
} from '@/lib/fechas';

export type EstadoLoteCafe = 1 | 2 | 3 | 4;

export type EstadoLoteFiltro = 'all' | EstadoLoteCafe;

export type TipoMovimientoLoteCafe = 1 | 2 | 3 | 4;

export type OrigenMovimientoLoteCafe = 1 | 2 | 3 | 4 | 5 | 6;

export type EstadoCatalogoCafe = 1 | 2 | 3;

export type PresentacionCafe = {
  presentacionCafeId: number;
  codigo: string;
  nombre: string;
  pesoUnitarioGramos: number;
  estado: EstadoCatalogoCafe;
  creadoEn: string;
  actualizadoEn?: string | null;
};

export type TipoCafe = {
  tipoCafeId: number;
  codigo: string;
  nombre: string;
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

export type TipoTuesteCafe = {
  tipoTuesteCafeId: number;
  codigo: string;
  nombre: string;
  estado: EstadoCatalogoCafe;
  creadoEn: string;
  actualizadoEn?: string | null;
};

export type LoteCafeResumen = {
  loteCafeId: number;
  codigoLote: string;
  fechaProduccion: string;
  fechaEnvasado?: string | null;
  fechaVencimiento?: string | null;
  estado: EstadoLoteCafe;
  observacion?: string | null;
  creadoEn: string;
  actualizadoEn?: string | null;
  variedadCafeId?: number | null;
  variedadCafeNombre?: string | null;
  tipoTuesteCafeId?: number | null;
  tipoTuesteCafeNombre?: string | null;
  tipoCompraCafeId?: number | null;
  tipoCompraCafeNombre?: string | null;
  esMezcla?: boolean;
  pesoMateriaPrimaKg?: number | null;
  pesoProducidoKg?: number | null;
  rendimientoPorcentaje?: number | null;
  trazabilidadCompleta?: boolean;
  trazabilidadRegularizadaEn?: string | null;
  regularizadoPorUsuarioId?: number | null;
  puedeEliminarse?: boolean;
  puedeEditarMateriaPrima?: boolean;
  puedeEditarLote?: boolean;
  motivosNoEditarMateriaPrima?: string[];
  motivosNoEditarLote?: string[];
  motivosNoEliminarLote?: string[];
  variedades?: LoteCafeVariedad[];
  tiposCompra?: LoteCafeTipoCompra[];
  consumos?: LoteCafeConsumo[];
  paquetesProduccionInicial?: PaquetePorPresentacion[];
  totalPaquetes: number;
  totalPesoNetoKg: number;
};

export type LoteCafeVariedad = {
  variedadCafeId: number;
  nombre: string;
};

export type LoteCafeTipoCompra = {
  tipoCompraCafeId: number;
  nombre: string;
};

export type LoteCafeConsumo = {
  movimientoInventarioCompraCafeId: number;
  compraCafeId: number;
  numeroCompra: number;
  caficultorNombreAplicado: string;
  variedadCafeId?: number | null;
  variedadNombreAplicado?: string | null;
  tipoCompraCafeId: number;
  tipoCompraNombreAplicado: string;
  pesoKg: number;
  fechaMovimiento: string;
};

export type LoteCafeDetalle = LoteCafeResumen;

export type ExistenciaCafe = {
  loteCafeExistenciaId: number;
  loteCafeId: number;
  presentacionCafeId: number;
  presentacionCodigo: string;
  presentacionNombre: string;
  presentacionEstado: EstadoCatalogoCafe;
  tipoCafeId: number;
  tipoCafeCodigo: string;
  tipoCafeNombre: string;
  tipoCafeEstado: EstadoCatalogoCafe;
  cantidadPaquetes: number;
  pesoUnitarioGramos: number;
  pesoNetoKg: number;
  actualizadoEn?: string | null;
};

export type PaquetePorPresentacion = {
  presentacionCafeId: number;
  presentacionNombre: string;
  pesoUnitarioGramos: number;
  cantidadPaquetes: number;
};

export type MovimientoCafe = {
  movimientoLoteCafeId: number;
  loteCafeExistenciaId: number;
  loteCafeId: number;
  tipoMovimiento: TipoMovimientoLoteCafe;
  origenMovimiento: OrigenMovimientoLoteCafe;
  cantidadPaquetes: number;
  pesoNetoKg: number;
  fechaMovimiento: string;
  referencia?: string | null;
  observacion?: string | null;
  usuarioId?: number | null;
  creadoEn: string;
  presentacionCafeId: number;
  presentacionCodigo: string;
  presentacionNombre: string;
  tipoCafeId: number;
  tipoCafeCodigo: string;
  tipoCafeNombre: string;
};

export type ChipColor = 'default' | 'info' | 'success' | 'warning' | 'error';

export type LoteFiltroOptions = {
  query?: string;
  codigo?: string;
  estado?: EstadoLoteFiltro;
  fechaDesde?: string | null;
  fechaHasta?: string | null;
  fechaProduccionDesde?: string | null;
  fechaProduccionHasta?: string | null;
  from?: string | null;
  to?: string | null;
  startDate?: string | null;
  endDate?: string | null;
};

export function filterLotes(
  lotes: readonly LoteCafeResumen[],
  queryOrFilters: string | LoteFiltroOptions = '',
  estado: EstadoLoteFiltro = 'all',
  fechaDesde?: string | null,
  fechaHasta?: string | null,
): LoteCafeResumen[] {
  const filters =
    typeof queryOrFilters === 'string'
      ? {
          query: queryOrFilters,
          estado,
          fechaDesde,
          fechaHasta,
        }
      : (queryOrFilters ?? {});

  const normalizedQuery = String(filters.query ?? filters.codigo ?? '')
    .trim()
    .toLowerCase();
  const normalizedEstado = (filters.estado ?? estado ?? 'all') as EstadoLoteFiltro;
  const normalizedDesde = filters.fechaDesde ?? filters.fechaProduccionDesde ?? filters.from ?? filters.startDate;
  const normalizedHasta = filters.fechaHasta ?? filters.fechaProduccionHasta ?? filters.to ?? filters.endDate;

  return lotes.filter((lote) => {
    if (normalizedEstado !== 'all' && lote.estado !== normalizedEstado) {
      return false;
    }

    if (
      normalizedQuery &&
      !lote.codigoLote.toLowerCase().includes(normalizedQuery)
    ) {
      return false;
    }

    const fechaProduccion = lote.fechaProduccion?.slice(0, 10) ?? '';
    const desdeValid = normalizedDesde && isValidDateOnly(normalizedDesde) ? normalizedDesde : undefined;
    const hastaValid = normalizedHasta && isValidDateOnly(normalizedHasta) ? normalizedHasta : undefined;
    if (
      (desdeValid || hastaValid) &&
      !isDateOnlyInRange(fechaProduccion, desdeValid, hastaValid)
    ) {
      return false;
    }

    return true;
  });
}

export function agruparPaquetesPorLote(
  existencias: readonly ExistenciaCafe[],
): Map<number, PaquetePorPresentacion[]> {
  const paquetesPorLote = new Map<number, Map<number, PaquetePorPresentacion>>();

  for (const existencia of existencias) {
    if (existencia.cantidadPaquetes <= 0) {
      continue;
    }

    let paquetesPorPresentacion = paquetesPorLote.get(existencia.loteCafeId);
    if (!paquetesPorPresentacion) {
      paquetesPorPresentacion = new Map<number, PaquetePorPresentacion>();
      paquetesPorLote.set(existencia.loteCafeId, paquetesPorPresentacion);
    }

    const paquete = paquetesPorPresentacion.get(existencia.presentacionCafeId);
    if (paquete) {
      paquete.cantidadPaquetes += existencia.cantidadPaquetes;
    } else {
      paquetesPorPresentacion.set(existencia.presentacionCafeId, {
        presentacionCafeId: existencia.presentacionCafeId,
        presentacionNombre: existencia.presentacionNombre,
        pesoUnitarioGramos: existencia.pesoUnitarioGramos,
        cantidadPaquetes: existencia.cantidadPaquetes,
      });
    }
  }

  const resultado = new Map<number, PaquetePorPresentacion[]>();
  for (const [loteCafeId, paquetesPorPresentacion] of paquetesPorLote) {
    resultado.set(
      loteCafeId,
      ordenarPaquetesPorPresentacion(
        Array.from(paquetesPorPresentacion.values()),
      ),
    );
  }

  return resultado;
}

function ordenarPaquetesPorPresentacion(
  paquetes: readonly PaquetePorPresentacion[],
): PaquetePorPresentacion[] {
  return [...paquetes]
    .map((paquete) => ({ ...paquete }))
    .sort(
      (a, b) =>
        a.pesoUnitarioGramos - b.pesoUnitarioGramos ||
        a.presentacionNombre.localeCompare(b.presentacionNombre),
    );
}

/**
 * Resuelve el desglose visible de paquetes por lote. La producción inicial del
 * lote tiene prioridad para conservar las cantidades originales; si un lote no
 * tiene producción inicial registrada se mantiene el respaldo basado en las
 * existencias actuales.
 */
export function resolverPaquetesPorLote(
  lotes: readonly LoteCafeResumen[],
  existencias: readonly ExistenciaCafe[],
): Map<number, PaquetePorPresentacion[]> {
  const resultado = agruparPaquetesPorLote(existencias);

  for (const lote of lotes) {
    const produccionInicial = (lote.paquetesProduccionInicial ?? []).filter(
      (paquete) => paquete.cantidadPaquetes > 0,
    );

    if (produccionInicial.length > 0) {
      resultado.set(
        lote.loteCafeId,
        ordenarPaquetesPorPresentacion(produccionInicial),
      );
    }
  }

  return resultado;
}

export function totalPaquetesPorPresentacion(
  paquetes: readonly PaquetePorPresentacion[] | undefined,
): number {
  return (paquetes ?? []).reduce(
    (total, paquete) => total + paquete.cantidadPaquetes,
    0,
  );
}

export function estadoLoteKey(estado: EstadoLoteCafe): string {
  switch (estado) {
    case 1:
      return 'lotStateActive';
    case 2:
      return 'lotStateAgotado';
    case 3:
      return 'lotStateBloqueado';
    default:
      return 'lotStateEliminado';
  }
}

export function estadoLoteColor(estado: EstadoLoteCafe): ChipColor {
  switch (estado) {
    case 1:
      return 'success';
    case 2:
      return 'warning';
    case 3:
      return 'error';
    default:
      return 'default';
  }
}

export function tipoMovimientoKey(tipo: TipoMovimientoLoteCafe): string {
  switch (tipo) {
    case 1:
      return 'movementIngreso';
    case 2:
      return 'movementSalida';
    case 3:
      return 'movementAjustePositivo';
    default:
      return 'movementAjusteNegativo';
  }
}

export function tipoMovimientoColor(tipo: TipoMovimientoLoteCafe): ChipColor {
  switch (tipo) {
    case 1:
      return 'success';
    case 2:
      return 'warning';
    case 3:
      return 'info';
    default:
      return 'error';
  }
}

export function origenMovimientoKey(origen: OrigenMovimientoLoteCafe): string {
  switch (origen) {
    case 1:
      return 'originProductionInitial';
    case 2:
      return 'originSale';
    case 3:
      return 'originSaleCancellation';
    case 4:
      return 'originSaleAnnulment';
    case 5:
      return 'originAdjustment';
    default:
      return 'originOther';
  }
}

export function origenMovimientoColor(origen: OrigenMovimientoLoteCafe): ChipColor {
  switch (origen) {
    case 1:
      return 'success';
    case 2:
      return 'info';
    case 3:
      return 'warning';
    case 4:
      return 'warning';
    case 5:
      return 'info';
    default:
      return 'default';
  }
}

export function tieneTrazabilidadCompleta(lote: LoteCafeResumen): boolean {
  return lote.trazabilidadCompleta !== false;
}

export function puedoEliminarLote(lote: LoteCafeResumen): boolean {
  return lote.estado !== 4 && lote.puedeEliminarse === true;
}

export function puedoEditarMateriaPrima(lote: LoteCafeResumen): boolean {
  return (
    lote.estado !== 3 &&
    lote.estado !== 4 &&
    lote.trazabilidadCompleta !== false &&
    lote.puedeEditarMateriaPrima === true
  );
}

export function puedoEditarLote(lote: LoteCafeResumen): boolean {
  return (
    (lote.estado === 1 || lote.estado === 2) &&
    lote.puedeEditarLote === true
  );
}

/**
 * El backend solo emite `VentaActiva` en los motivos de eliminación desde que
 * las ventas activas dejaron de bloquear la edición. Se usa para avisar que la
 * edición recalculará costos mediante ajustes, sin deshabilitar las acciones.
 */
export function loteTieneVentasActivas(lote: LoteCafeResumen): boolean {
  return (lote.motivosNoEliminarLote ?? []).includes('VentaActiva');
}

export const MOTIVOS_NO_ELEGIBILIDAD_LOTE_CAFE = [
  'EstadoInvalido',
  'SinTrazabilidad',
  'VentaActiva',
  'MovimientoBloqueante',
  'CosteoNoDisponible',
  'FechaAnteriorInicioCosteo',
] as const;

export type MotivoNoElegibilidadLoteCafe =
  (typeof MOTIVOS_NO_ELEGIBILIDAD_LOTE_CAFE)[number];

const MOTIVO_NO_ELEGIBILIDAD_LOTE_KEYS: Record<
  MotivoNoElegibilidadLoteCafe,
  string
> = {
  EstadoInvalido: 'ineligibleReasonInvalidState',
  SinTrazabilidad: 'ineligibleReasonIncompleteTraceability',
  VentaActiva: 'ineligibleReasonActiveSale',
  MovimientoBloqueante: 'ineligibleReasonBlockingMovement',
  CosteoNoDisponible: 'ineligibleReasonCostingUnavailable',
  FechaAnteriorInicioCosteo: 'ineligibleReasonBeforeCostingStart',
};

export function motivoNoElegibilidadLoteKey(motivo: string): string | null {
  return Object.prototype.hasOwnProperty.call(
    MOTIVO_NO_ELEGIBILIDAD_LOTE_KEYS,
    motivo,
  )
    ? MOTIVO_NO_ELEGIBILIDAD_LOTE_KEYS[motivo as MotivoNoElegibilidadLoteCafe]
    : null;
}

export function motivosNoElegibilidadLoteKeys(
  motivos: readonly string[] | undefined,
): string[] {
  const keys = (motivos ?? [])
    .map((motivo) => motivoNoElegibilidadLoteKey(motivo))
    .filter((key): key is string => key !== null);

  return Array.from(new Set(keys));
}

/** Motivos visibles para edición: `VentaActiva` solo aplica a la eliminación. */
export function motivosNoElegibilidadEdicionLoteKeys(
  motivos: readonly string[] | undefined,
): string[] {
  return motivosNoElegibilidadLoteKeys(
    (motivos ?? []).filter((motivo) => motivo !== 'VentaActiva'),
  );
}

export function isCatalogoActivo(estado: EstadoCatalogoCafe): boolean {
  return estado === 1;
}

export function estadoCatalogoKey(estado: EstadoCatalogoCafe): string {
  switch (estado) {
    case 1:
      return 'catalogStateActive';
    case 2:
      return 'catalogStateInactive';
    default:
      return 'catalogStateDeleted';
  }
}

export function estadoCatalogoColor(estado: EstadoCatalogoCafe): ChipColor {
  switch (estado) {
    case 1:
      return 'success';
    case 2:
      return 'default';
    default:
      return 'error';
  }
}

export function formatDate(locale: string, value?: string | null): string {
  if (!value) return '—';

  const formatted = formatBusinessDate(locale, value, { dateStyle: 'medium' });
  return formatted || '—';
}

export function formatDateTime(locale: string, value?: string | null): string {
  if (!value) return '—';

  const trimmed = value.trim();
  if (isValidDateOnly(trimmed)) {
    return formatDateOnly(locale, trimmed, { dateStyle: 'short' }) || '—';
  }

  const formatted = formatInstant(locale, value, {
    dateStyle: 'short',
    timeStyle: 'short',
    hourCycle: 'h23',
  });
  return formatted || '—';
}

export function formatNumber(locale: string, value: number): string {
  return new Intl.NumberFormat(locale, { maximumFractionDigits: 0 }).format(value);
}

export function formatGrams(locale: string, value: number): string {
  return `${new Intl.NumberFormat(locale, { maximumFractionDigits: 0 }).format(value)} g`;
}

export function formatKg(locale: string, value: number): string {
  return `${new Intl.NumberFormat(locale, {
    minimumFractionDigits: 0,
    maximumFractionDigits: 3,
  }).format(value)} kg`;
}


