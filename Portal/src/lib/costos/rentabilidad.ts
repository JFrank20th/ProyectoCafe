/**
 * Contratos y transformaciones de presentación para el dashboard de
 * rentabilidad.
 *
 * La API entrega los importes y márgenes ya calculados. Estas funciones solo
 * normalizan la respuesta para las tablas y gráficos: ordenan series, calculan
 * el acumulado visual del Pareto y arman el comparativo de la simulación. No
 * recalculan métricas de negocio ni inventan valores cuando falta información.
 */

import {
  addMonthsDateOnly,
  businessDateFromInstant,
  isValidDateOnly,
  todayBusinessDate,
} from '@/lib/fechas';
import { COSTOS_ROUTE, VENTAS_ROUTE } from '@/lib/routes';

import type { ClaseCostoLote, EstadoCosteoLote } from './lote';

export type RentabilidadPeriodo = {
  etiqueta: string;
  desde?: string | null;
  hasta?: string | null;
};

export type KpiRentabilidad = {
  ingresos: number;
  costoVendido: number;
  comision: number;
  gastosComercializacion: number;
  utilidadBruta: number;
  utilidadNeta: number;
  margenBruto?: number | null;
  margenNeto?: number | null;
  lotesAnalizados: number;
  lotesConCosteoPendiente: number;
};

export type SerieRentabilidad = {
  anio: number;
  mes: number;
  etiqueta: string;
  ingresos: number;
  costoVendido: number;
  comision: number;
  utilidadNeta: number;
  margenNeto?: number | null;
};

export type ParetoConcepto = {
  claseCostoLote: ClaseCostoLote;
  conceptoNombre: string;
  etapa: number;
  monto: number;
  porcentaje: number;
  acumuladoPorcentaje: number;
};

export type RentabilidadLoteResumen = {
  loteCafeId: number;
  codigoLote: string;
  fechaProduccion: string;
  unidadesProducidas: number;
  unidadesVendidas: number;
  unidadesObsequiadas?: number;
  valorListaObsequiado?: number;
  unidadesDisponibles: number;
  kgProducidos: number;
  costoPorKg: number;
  ingresos: number;
  costoVendido: number;
  comision: number;
  utilidadNeta: number;
  margenNeto?: number | null;
  estadoCosteo: EstadoCosteoLote;
};

export type RentabilidadPresentacionResumen = {
  presentacionCafeId: number;
  presentacionCodigo: string;
  presentacionNombre: string;
  tipoCafeId?: number | null;
  tipoCafeCodigo?: string | null;
  tipoCafeNombre?: string | null;
  unidadesVendidas: number;
  unidadesObsequiadas?: number;
  valorListaObsequiado?: number;
  ingresos: number;
  costoVendido: number;
  comision: number;
  utilidadNeta: number;
  margenNeto?: number | null;
};

export type RentabilidadResumen = {
  periodo: RentabilidadPeriodo;
  kpis: KpiRentabilidad;
  lineasVenta: number;
  lineasConCosto: number;
  coberturaPorcentaje: number;
  unidadesVendidas?: number;
  unidadesObsequiadas?: number;
  valorListaObsequiado?: number;
  series: SerieRentabilidad[];
  pareto: ParetoConcepto[];
  topLotes: RentabilidadLoteResumen[];
  topPresentaciones: RentabilidadPresentacionResumen[];
  advertencias: string[];
};

export type SimulacionEscenario = {
  ingresos: number;
  costoVendido: number;
  comision: number;
  gastosComercializacion: number;
  utilidadBruta: number;
  utilidadNeta: number;
  margenBruto?: number | null;
  margenNeto?: number | null;
};

export type SimulacionLote = {
  loteCafeId: number;
  codigoLote: string;
  actual: SimulacionEscenario;
  simulado: SimulacionEscenario;
};

export type SimulacionRequest = {
  ajustePrecioPorcentaje: number;
  ajusteCostoPorcentaje: number;
  ajusteVolumenPorcentaje: number;
  loteCafeId?: number | null;
  loteCafeIds?: number[] | null;
  incluirInventarioDisponible?: boolean;
  periodo?: string | null;
};

export type SimulacionResponse = {
  ajustePrecioPorcentaje: number;
  ajusteCostoPorcentaje: number;
  ajusteVolumenPorcentaje: number;
  incluyeInventarioDisponible: boolean;
  periodo: RentabilidadPeriodo;
  lotes: SimulacionLote[];
  actual: SimulacionEscenario;
  simulado: SimulacionEscenario;
};

export type PeriodoRentabilidadOpcion = 'historico' | 'mesActual' | 'mesAnterior' | 'anioActual';

export const PERIODO_RENTABILIDAD_OPCIONES: readonly PeriodoRentabilidadOpcion[] = [
  'historico',
  'mesActual',
  'mesAnterior',
  'anioActual',
];

export const PERIODO_RENTABILIDAD_LABEL_KEYS: Record<PeriodoRentabilidadOpcion, string> = {
  historico: 'periodHistorico',
  mesActual: 'periodMesActual',
  mesAnterior: 'periodMesAnterior',
  anioActual: 'periodAnioActual',
};

/** Cobertura mínima aceptada antes de advertir que los márgenes son parciales. */
export const COBERTURA_COSTOS_MINIMA = 95;

function safeNumber(value: number | null | undefined): number {
  return value !== null && value !== undefined && Number.isFinite(value) ? value : 0;
}

function safeNullableNumber(value: number | null | undefined): number | null {
  return value !== null && value !== undefined && Number.isFinite(value) ? value : null;
}

function pad2(value: number): string {
  return String(value).padStart(2, '0');
}

/**
 * Traduce la opción del selector al formato que acepta
 * `GET /costos/rentabilidad/resumen?periodo=`. `historico` no envía query.
 */
export function buildPeriodoRentabilidad(
  opcion: PeriodoRentabilidadOpcion,
  now?: Date,
): string | undefined {
  const today = now ? businessDateFromInstant(now) : todayBusinessDate();
  if (!isValidDateOnly(today)) return undefined;
  const [year, month] = today.split('-');
  switch (opcion) {
    case 'mesActual':
      return `${year}-${month}`;
    case 'mesAnterior': {
      const previous = addMonthsDateOnly(`${year}-${month}-01`, -1);
      return previous ? previous.slice(0, 7) : undefined;
    }
    case 'anioActual':
      return year;
    default:
      return undefined;
  }
}

export type PrimerosPasosClave = 'configuracion' | 'lotes' | 'ventas';

export type PrimerosPasosRuta = {
  key: PrimerosPasosClave;
  number: number;
  href: string;
};

export type PrimerosPasosPermisos = {
  canViewConfiguracion?: boolean;
  canViewLotes?: boolean;
  canViewVentas?: boolean;
};

/**
 * Arma los pasos de inicio visibles según permisos y numera solo los visibles.
 */
export function buildPrimerosPasosRutas(
  permisos: PrimerosPasosPermisos,
): PrimerosPasosRuta[] {
  const rutas: Omit<PrimerosPasosRuta, 'number'>[] = [];

  if (permisos.canViewConfiguracion) {
    rutas.push({
      key: 'configuracion',
      href: `${COSTOS_ROUTE}?seccion=configuracion&config=comisiones`,
    });
  }
  if (permisos.canViewLotes) {
    rutas.push({ key: 'lotes', href: `${COSTOS_ROUTE}?seccion=lotes` });
  }
  if (permisos.canViewVentas) {
    rutas.push({ key: 'ventas', href: VENTAS_ROUTE });
  }

  return rutas.map((ruta, index) => ({ ...ruta, number: index + 1 }));
}

/**
 * La tarjeta de primeros pasos se muestra cuando el período no tiene ventas.
 * Desaparece al cerrarla o cuando ya existen datos.
 */
export function debeMostrarPrimerosPasos(
  resumen: Pick<RentabilidadResumen, 'lineasVenta'> | null | undefined,
  opciones: { cerrado?: boolean } = {},
): boolean {
  if (!resumen || opciones.cerrado) return false;
  return (resumen.lineasVenta ?? 0) <= 0;
}

export type SerieMargenPunto = {
  key: string;
  etiqueta: string;
  anio: number;
  mes: number;
  ingresos: number;
  costoVendido: number;
  comision: number;
  utilidadNeta: number;
  margenNeto: number | null;
};

/** Ordena cronológicamente la serie mensual y normaliza sus importes. */
export function buildSerieMargen(
  series: readonly SerieRentabilidad[] | null | undefined,
): SerieMargenPunto[] {
  return (series ?? [])
    .filter(
      (punto) =>
        Number.isInteger(punto.anio) &&
        Number.isInteger(punto.mes) &&
        punto.mes >= 1 &&
        punto.mes <= 12,
    )
    .map((punto) => ({
      key: `${punto.anio}-${pad2(punto.mes)}`,
      etiqueta: punto.etiqueta || `${punto.anio}-${pad2(punto.mes)}`,
      anio: punto.anio,
      mes: punto.mes,
      ingresos: safeNumber(punto.ingresos),
      costoVendido: safeNumber(punto.costoVendido),
      comision: safeNumber(punto.comision),
      utilidadNeta: safeNumber(punto.utilidadNeta),
      margenNeto: safeNullableNumber(punto.margenNeto),
    }))
    .sort((a, b) => a.anio - b.anio || a.mes - b.mes);
}

export type ParetoFila = {
  key: string;
  claseCostoLote: ClaseCostoLote;
  conceptoNombre: string;
  monto: number;
  porcentaje: number;
  acumuladoPorcentaje: number;
};

/**
 * Ordena el Pareto de mayor a menor monto y calcula participación y acumulado
 * a partir de los montos. Los porcentajes son una proporción de presentación:
 * los importes de negocio siguen siendo los de la API.
 */
export function buildParetoFilas(
  rows: readonly ParetoConcepto[] | null | undefined,
): ParetoFila[] {
  const normalized = (rows ?? [])
    .filter(
      (row) =>
        Number.isFinite(row.monto) &&
        row.monto > 0 &&
        typeof row.conceptoNombre === 'string',
    )
    .map((row) => ({
      key: `${row.claseCostoLote}:${row.conceptoNombre}`,
      claseCostoLote: row.claseCostoLote,
      conceptoNombre: row.conceptoNombre,
      monto: safeNumber(row.monto),
    }))
    .sort((a, b) => b.monto - a.monto);

  const total = normalized.reduce((sum, row) => sum + row.monto, 0);
  if (total <= 0) return [];

  let acumulado = 0;
  return normalized.map((row, index) => {
    const porcentaje = Math.round((row.monto / total) * 10000) / 100;
    acumulado = Math.min(100, Math.round((acumulado + porcentaje) * 100) / 100);

    return {
      ...row,
      porcentaje,
      // El último tramo absorbe el residual de redondeo para cerrar en 100.
      acumuladoPorcentaje: index === normalized.length - 1 ? 100 : acumulado,
    };
  });
}

export type KpiResumenKey =
  | 'ingresos'
  | 'costoVendido'
  | 'comision'
  | 'utilidadBruta'
  | 'utilidadNeta'
  | 'margenBruto'
  | 'margenNeto'
  | 'lotesPendientes';

export type KpiResumenKind = 'currency' | 'percent' | 'integer';

export type KpiResumenItem = {
  key: KpiResumenKey;
  kind: KpiResumenKind;
  value: number | null;
};

export const KPI_RESUMEN_ITEMS: readonly {
  key: KpiResumenKey;
  kind: KpiResumenKind;
}[] = [
  { key: 'ingresos', kind: 'currency' },
  { key: 'costoVendido', kind: 'currency' },
  { key: 'comision', kind: 'currency' },
  { key: 'utilidadBruta', kind: 'currency' },
  { key: 'utilidadNeta', kind: 'currency' },
  { key: 'margenBruto', kind: 'percent' },
  { key: 'margenNeto', kind: 'percent' },
  { key: 'lotesPendientes', kind: 'integer' },
];

export const KPI_RESUMEN_PRINCIPALES_KEYS: readonly KpiResumenKey[] = [
  'ingresos',
  'costoVendido',
  'utilidadNeta',
  'margenNeto',
];

export const KPI_RESUMEN_SECUNDARIOS_KEYS: readonly KpiResumenKey[] = [
  'comision',
  'utilidadBruta',
  'margenBruto',
  'lotesPendientes',
];

export type KpisResumenAgrupados = {
  principales: KpiResumenItem[];
  secundarios: KpiResumenItem[];
};

/** Divide los KPIs en los cuatro principales y los indicadores adicionales. */
export function partitionKpisResumen(
  items: readonly KpiResumenItem[],
): KpisResumenAgrupados {
  return {
    principales: items.filter((item) =>
      KPI_RESUMEN_PRINCIPALES_KEYS.includes(item.key),
    ),
    secundarios: items.filter((item) =>
      KPI_RESUMEN_SECUNDARIOS_KEYS.includes(item.key),
    ),
  };
}

/** Prepara los ocho KPIs del período. Los márgenes nulos se conservan nulos. */
export function buildKpisResumen(
  kpis: KpiRentabilidad | null | undefined,
): KpiResumenItem[] {
  if (!kpis) return KPI_RESUMEN_ITEMS.map((item) => ({ ...item, value: null }));

  return KPI_RESUMEN_ITEMS.map((item) => {
    switch (item.key) {
      case 'ingresos':
        return { ...item, value: safeNumber(kpis.ingresos) };
      case 'costoVendido':
        return { ...item, value: safeNumber(kpis.costoVendido) };
      case 'comision':
        return { ...item, value: safeNumber(kpis.comision) };
      case 'utilidadBruta':
        return { ...item, value: safeNumber(kpis.utilidadBruta) };
      case 'utilidadNeta':
        return { ...item, value: safeNumber(kpis.utilidadNeta) };
      case 'margenBruto':
        return { ...item, value: safeNullableNumber(kpis.margenBruto) };
      case 'margenNeto':
        return { ...item, value: safeNullableNumber(kpis.margenNeto) };
      case 'lotesPendientes':
        return { ...item, value: safeNumber(kpis.lotesConCosteoPendiente) };
      default:
        return { ...item, value: null };
    }
  });
}

export type EscenarioDelta = {
  ingresos: number;
  costoVendido: number;
  comision: number;
  gastosComercializacion: number;
  utilidadBruta: number;
  utilidadNeta: number;
  margenBruto: number | null;
  margenNeto: number | null;
};

export type SimulacionFilaComparativa = {
  key: string;
  loteCafeId: number | null;
  codigoLote: string;
  actual: SimulacionEscenario;
  simulado: SimulacionEscenario;
  delta: EscenarioDelta;
};

export type SimulacionComparativo = {
  filas: SimulacionFilaComparativa[];
  total: SimulacionFilaComparativa;
};

function buildDelta(actual: SimulacionEscenario, simulado: SimulacionEscenario): EscenarioDelta {
  const margenBrutoActual = safeNullableNumber(actual.margenBruto);
  const margenBrutoSimulado = safeNullableNumber(simulado.margenBruto);
  const margenNetoActual = safeNullableNumber(actual.margenNeto);
  const margenNetoSimulado = safeNullableNumber(simulado.margenNeto);

  return {
    ingresos: safeNumber(simulado.ingresos) - safeNumber(actual.ingresos),
    costoVendido: safeNumber(simulado.costoVendido) - safeNumber(actual.costoVendido),
    comision: safeNumber(simulado.comision) - safeNumber(actual.comision),
    gastosComercializacion:
      safeNumber(simulado.gastosComercializacion) -
      safeNumber(actual.gastosComercializacion),
    utilidadBruta: safeNumber(simulado.utilidadBruta) - safeNumber(actual.utilidadBruta),
    utilidadNeta: safeNumber(simulado.utilidadNeta) - safeNumber(actual.utilidadNeta),
    margenBruto:
      margenBrutoActual !== null && margenBrutoSimulado !== null
        ? Math.round((margenBrutoSimulado - margenBrutoActual) * 100) / 100
        : null,
    margenNeto:
      margenNetoActual !== null && margenNetoSimulado !== null
        ? Math.round((margenNetoSimulado - margenNetoActual) * 100) / 100
        : null,
  };
}

function normalizeEscenario(escenario: SimulacionEscenario): SimulacionEscenario {
  return {
    ingresos: safeNumber(escenario.ingresos),
    costoVendido: safeNumber(escenario.costoVendido),
    comision: safeNumber(escenario.comision),
    gastosComercializacion: safeNumber(escenario.gastosComercializacion),
    utilidadBruta: safeNumber(escenario.utilidadBruta),
    utilidadNeta: safeNumber(escenario.utilidadNeta),
    margenBruto: safeNullableNumber(escenario.margenBruto),
    margenNeto: safeNullableNumber(escenario.margenNeto),
  };
}

/** Compara el escenario actual contra el simulado, por lote y en total. */
export function buildSimulacionComparativo(
  response: SimulacionResponse | null | undefined,
): SimulacionComparativo {
  const empty: SimulacionEscenario = {
    ingresos: 0,
    costoVendido: 0,
    comision: 0,
    gastosComercializacion: 0,
    utilidadBruta: 0,
    utilidadNeta: 0,
    margenBruto: null,
    margenNeto: null,
  };

  if (!response) {
    return {
      filas: [],
      total: {
        key: 'total',
        loteCafeId: null,
        codigoLote: '',
        actual: empty,
        simulado: empty,
        delta: buildDelta(empty, empty),
      },
    };
  }

  const filas = (response.lotes ?? []).map((lote) => {
    const actual = normalizeEscenario(lote.actual);
    const simulado = normalizeEscenario(lote.simulado);

    return {
      key: `lote-${lote.loteCafeId}`,
      loteCafeId: lote.loteCafeId,
      codigoLote: lote.codigoLote,
      actual,
      simulado,
      delta: buildDelta(actual, simulado),
    };
  });

  const totalActual = normalizeEscenario(response.actual ?? empty);
  const totalSimulado = normalizeEscenario(response.simulado ?? empty);

  return {
    filas,
    total: {
      key: 'total',
      loteCafeId: null,
      codigoLote: '',
      actual: totalActual,
      simulado: totalSimulado,
      delta: buildDelta(totalActual, totalSimulado),
    },
  };
}

/** `true` cuando hay ventas pero no todas las líneas tienen costo trazable. */
export function coberturaBaja(
  coberturaPorcentaje: number | null | undefined,
  lineasVenta = 1,
  minima = COBERTURA_COSTOS_MINIMA,
): boolean {
  if (lineasVenta <= 0) return false;
  const coverage = safeNullableNumber(coberturaPorcentaje);
  return coverage === null || coverage < minima;
}

export function estadoCosteoEsPendiente(estado: EstadoCosteoLote): boolean {
  return estado === 1;
}
