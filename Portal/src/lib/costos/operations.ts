import type {
  BaseCalculoConcepto,
  ConceptoCosto,
  ConceptoCostoFormValues,
  EstadoCatalogoCafe,
  ParametroCosteoFormValues,
  TarifaConcepto,
  TarifaConceptoFormValues,
} from './types';
import { esBasePorcentual } from './types';
import type { EstadoComision } from '@/lib/ventas/comisiones';

export {
  BASE_CALCULO_OPTIONS,
  CATEGORIA_COSTO_OPTIONS,
  ETAPA_COSTO_OPTIONS,
  METODO_DISTRIBUCION_OPTIONS,
  baseCalculoKey,
  categoriaCostoKey,
  etapaCostoKey,
  metodoDistribucionKey,
} from './types';
export { categoriaCostoKey as categoriaKey, etapaCostoKey as etapaKey } from './types';

export type ValidationErrors<T> = Partial<Record<keyof T, string>>;

export type ChipColor = 'default' | 'info' | 'success' | 'warning' | 'error';

export type {
  ConceptoCostoFormValues,
  ParametroCosteoFormValues,
  TarifaConceptoFormValues,
};

const VALID_ETAPAS = new Set(['1', '2']);
const VALID_CATEGORIAS = new Set(['1', '2', '3', '4', '5', '6', '7', '8', '9', '10', '99']);
const VALID_BASES = new Set(['1', '2', '3', '4', '5', '6', '7']);
const VALID_METODOS = new Set(['1', '2', '3', '4', '5', '6']);

export function parseDecimalInput(value: string): number | null {
  const normalized = value.trim().replace(',', '.');
  if (!normalized) return null;
  const parsed = Number(normalized);
  return Number.isFinite(parsed) ? parsed : null;
}

export function hasMaxDecimals(value: number, decimals: number): boolean {
  const factor = 10 ** decimals;
  return Math.abs(value * factor - Math.round(value * factor)) < 1e-6;
}

export function toDateInputValue(value?: string | null): string {
  if (!value) return '';
  const match = /^(\d{4}-\d{2}-\d{2})/.exec(value);
  return match ? match[1] : '';
}

export function todayDateInput(): string {
  return new Date().toISOString().slice(0, 10);
}

// Alias usados por las pantallas del módulo de costos.
export const toDateInput = toDateInputValue;
export const todayIsoDate = todayDateInput;

export function estadoCatalogoKey(estado: EstadoCatalogoCafe): string {
  switch (estado) {
    case 1:
      return 'statusActive';
    case 2:
      return 'statusInactive';
    default:
      return 'statusDeleted';
  }
}

export function estadoCatalogoColor(estado: EstadoCatalogoCafe): ChipColor {
  switch (estado) {
    case 1:
      return 'success';
    case 2:
      return 'warning';
    default:
      return 'default';
  }
}

export function estadoComisionKey(estado: EstadoComision): string {
  switch (estado) {
    case 1:
      return 'statusPending';
    case 2:
      return 'statusPaid';
    default:
      return 'statusAnnulled';
  }
}

export function estadoComisionColor(estado: EstadoComision): ChipColor {
  switch (estado) {
    case 1:
      return 'warning';
    case 2:
      return 'success';
    default:
      return 'default';
  }
}

export function esModalidadPorcentual(modalidad: number): boolean {
  return modalidad === 1 || modalidad === 4;
}

const MODALIDAD_COMISION_KEYS: Record<number, string> = {
  1: 'modalidadPorcentajeVenta',
  2: 'modalidadValorFijoVenta',
  3: 'modalidadValorFijoUnidad',
  4: 'modalidadPorcentajeUtilidad',
};

export function modalidadComisionKey(modalidad: number): string {
  return MODALIDAD_COMISION_KEYS[modalidad] ?? 'modalidadPorcentajeVenta';
}

export function sortTarifasPorVigencia(tarifas: readonly TarifaConcepto[]): TarifaConcepto[] {
  return [...tarifas].sort((a, b) => {
    const byDate = toDateInput(b.vigenteDesde).localeCompare(toDateInput(a.vigenteDesde));
    if (byDate !== 0) return byDate;
    return b.tarifaConceptoId - a.tarifaConceptoId;
  });
}

export function validateConceptoCostoInput(
  values: ConceptoCostoFormValues,
): ValidationErrors<ConceptoCostoFormValues> {
  const errors: ValidationErrors<ConceptoCostoFormValues> = {};

  const codigo = values.codigo.trim();
  if (!codigo) errors.codigo = 'required';
  else if (codigo.length > 50) errors.codigo = 'maxLength';

  const nombre = values.nombre.trim();
  if (!nombre) errors.nombre = 'required';
  else if (nombre.length > 150) errors.nombre = 'maxLength';

  if (values.descripcion.trim().length > 500) errors.descripcion = 'maxLength';

  if (!VALID_ETAPAS.has(String(values.etapa))) errors.etapa = 'invalid';
  if (!VALID_CATEGORIAS.has(String(values.categoria))) errors.categoria = 'invalid';
  if (!VALID_BASES.has(String(values.baseCalculo))) errors.baseCalculo = 'invalid';
  if (!VALID_METODOS.has(String(values.metodoDistribucion))) {
    errors.metodoDistribucion = 'invalid';
  }

  if (values.baseCalculo === 6 && values.etapa !== 2) {
    errors.baseCalculo = 'baseRequiresCommercialization';
  }

  if (!values.orden.trim()) {
    errors.orden = 'required';
  } else {
    const orden = Number(values.orden.trim());
    if (!Number.isInteger(orden) || orden < 0) errors.orden = 'invalid';
  }

  if (![1, 2].includes(values.estado)) errors.estado = 'invalid';

  return errors;
}

export function validateTarifaConceptoInput(
  values: TarifaConceptoFormValues,
  contexto: {
    requierePresentacion: boolean;
    esPorcentual?: boolean;
    baseCalculo?: BaseCalculoConcepto;
  },
): ValidationErrors<TarifaConceptoFormValues> {
  const errors: ValidationErrors<TarifaConceptoFormValues> = {};
  const esPorcentual =
    contexto.esPorcentual ??
    esBasePorcentual(contexto.baseCalculo ?? (7 as BaseCalculoConcepto));

  if (contexto.requierePresentacion && !values.presentacionCafeId) {
    errors.presentacionCafeId = 'required';
  }

  const valor = parseDecimalInput(values.valor);
  if (!values.valor.trim()) {
    errors.valor = 'required';
  } else if (valor === null || valor < 0) {
    errors.valor = 'invalid';
  } else if (esPorcentual && valor <= 0) {
    errors.valor = 'percentagePositive';
  } else if (esPorcentual && valor > 100) {
    errors.valor = 'percentageRange';
  } else if (!hasMaxDecimals(valor, 4)) {
    errors.valor = 'maxDecimals';
  }

  const desperdicio = values.porcentajeDesperdicio.trim()
    ? parseDecimalInput(values.porcentajeDesperdicio)
    : 0;
  if (desperdicio === null || desperdicio < 0 || desperdicio > 100) {
    errors.porcentajeDesperdicio = 'percentageRange';
  } else if (!hasMaxDecimals(desperdicio, 4)) {
    errors.porcentajeDesperdicio = 'maxDecimals';
  }

  if (!values.vigenteDesde) {
    errors.vigenteDesde = 'required';
  }

  if (values.vigenteHasta && values.vigenteDesde && values.vigenteHasta < values.vigenteDesde) {
    errors.vigenteHasta = 'dateRange';
  }

  if (values.observacion.trim().length > 250) errors.observacion = 'maxLength';
  if (![1, 2].includes(values.estado)) errors.estado = 'invalid';

  return errors;
}

export function validateParametroCosteoInput(
  values: ParametroCosteoFormValues,
): ValidationErrors<ParametroCosteoFormValues> {
  const errors: ValidationErrors<ParametroCosteoFormValues> = {};

  const margen = parseDecimalInput(values.margenObjetivoPorcentaje);
  if (!values.margenObjetivoPorcentaje.trim()) {
    errors.margenObjetivoPorcentaje = 'required';
  } else if (margen === null || margen < 0 || margen > 100) {
    errors.margenObjetivoPorcentaje = 'percentageRange';
  } else if (!hasMaxDecimals(margen, 4)) {
    errors.margenObjetivoPorcentaje = 'maxDecimals';
  }

  const dias = Number(values.diasAlertaCostoPendiente.trim());
  if (!values.diasAlertaCostoPendiente.trim()) {
    errors.diasAlertaCostoPendiente = 'required';
  } else if (!Number.isInteger(dias) || dias < 1 || dias > 365) {
    errors.diasAlertaCostoPendiente = 'invalid';
  }

  const umbral = parseDecimalInput(values.umbralVariacionPorcentaje);
  if (!values.umbralVariacionPorcentaje.trim()) {
    errors.umbralVariacionPorcentaje = 'required';
  } else if (umbral === null || umbral < 0 || umbral > 100) {
    errors.umbralVariacionPorcentaje = 'percentageRange';
  } else if (!hasMaxDecimals(umbral, 4)) {
    errors.umbralVariacionPorcentaje = 'maxDecimals';
  }

  if (!values.fechaInicioCosteo) errors.fechaInicioCosteo = 'required';

  return errors;
}

export function seSolapanVigencias(
  desdeA: string,
  hastaA: string | null | undefined,
  desdeB: string,
  hastaB: string | null | undefined,
): boolean {
  const finA = hastaA ?? '9999-12-31';
  const finB = hastaB ?? '9999-12-31';
  return desdeA <= finB && desdeB <= finA;
}

export function conceptoCostoToFormValues(concepto: ConceptoCosto): ConceptoCostoFormValues {
  return {
    codigo: concepto.codigo,
    nombre: concepto.nombre,
    descripcion: concepto.descripcion ?? '',
    etapa: concepto.etapa,
    categoria: concepto.categoria,
    baseCalculo: concepto.baseCalculo,
    metodoDistribucion: concepto.metodoDistribucion,
    requierePresentacion: concepto.requierePresentacion,
    generaEstimadoAutomatico: concepto.generaEstimadoAutomatico,
    orden: String(concepto.orden),
    estado: concepto.estado === 3 ? 2 : concepto.estado,
  };
}

export function tarifaConceptoToFormValues(
  tarifa?: TarifaConcepto | null,
): TarifaConceptoFormValues {
  return {
    presentacionCafeId: tarifa?.presentacionCafeId
      ? String(tarifa.presentacionCafeId)
      : '',
    valor: tarifa ? String(tarifa.valor) : '',
    porcentajeDesperdicio: tarifa ? String(tarifa.porcentajeDesperdicio) : '0',
    vigenteDesde: toDateInputValue(tarifa?.vigenteDesde) || todayDateInput(),
    vigenteHasta: toDateInputValue(tarifa?.vigenteHasta),
    estado: tarifa?.estado === 3 || tarifa?.estado === 2 ? 2 : 1,
    observacion: tarifa?.observacion ?? '',
  };
}
