import type { EstadoCatalogoCafe } from '@/lib/inventario/cafe';

export type { EstadoCatalogoCafe };

export type EtapaCosto = 1 | 2;

export type CategoriaCosto = 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 99;

export type BaseCalculoConcepto = 1 | 2 | 3 | 4 | 5 | 6 | 7;

export type MetodoDistribucionCosto = 1 | 2 | 3 | 4 | 5 | 6;

export type ConceptoCosto = {
  conceptoCostoId: number;
  codigo: string;
  nombre: string;
  descripcion?: string | null;
  etapa: EtapaCosto;
  categoria: CategoriaCosto;
  baseCalculo: BaseCalculoConcepto;
  metodoDistribucion: MetodoDistribucionCosto;
  requierePresentacion: boolean;
  generaEstimadoAutomatico: boolean;
  esSistema: boolean;
  estado: EstadoCatalogoCafe;
  orden: number;
  creadoPorUsuarioId?: number | null;
  actualizadoPorUsuarioId?: number | null;
  creadoEn: string;
  actualizadoEn?: string | null;
};

export type TarifaConcepto = {
  tarifaConceptoId: number;
  conceptoCostoId: number;
  conceptoCodigo: string;
  conceptoNombre: string;
  presentacionCafeId?: number | null;
  presentacionCodigo?: string | null;
  presentacionNombre?: string | null;
  valor: number;
  porcentajeDesperdicio: number;
  vigenteDesde: string;
  vigenteHasta?: string | null;
  estado: EstadoCatalogoCafe;
  observacion?: string | null;
  creadoPorUsuarioId?: number | null;
  actualizadoPorUsuarioId?: number | null;
  creadoEn: string;
  actualizadoEn?: string | null;
};

export type ParametroCosteo = {
  parametroCosteoId: number;
  margenObjetivoPorcentaje: number;
  diasAlertaCostoPendiente: number;
  umbralVariacionPorcentaje: number;
  fechaInicioCosteo: string;
  creadoPorUsuarioId?: number | null;
  actualizadoPorUsuarioId?: number | null;
  creadoEn: string;
  actualizadoEn?: string | null;
};

export type ResultadoPlantillaConceptos = {
  creados: number;
  existentes: number;
  codigosExistentes: string[];
  conceptos: ConceptoCosto[];
};

export type UpsertConceptoCostoPayload = {
  codigo: string;
  nombre: string;
  descripcion?: string | null;
  etapa: EtapaCosto;
  categoria: CategoriaCosto;
  baseCalculo: BaseCalculoConcepto;
  metodoDistribucion: MetodoDistribucionCosto;
  requierePresentacion: boolean;
  generaEstimadoAutomatico: boolean;
  estado: EstadoCatalogoCafe;
  orden: number;
};

export type UpsertTarifaConceptoPayload = {
  presentacionCafeId?: number | null;
  valor: number;
  porcentajeDesperdicio: number;
  vigenteDesde: string;
  vigenteHasta?: string | null;
  estado: EstadoCatalogoCafe;
  observacion?: string | null;
};

export type UpsertParametroCosteoPayload = {
  margenObjetivoPorcentaje: number;
  diasAlertaCostoPendiente: number;
  umbralVariacionPorcentaje: number;
  fechaInicioCosteo: string;
};

/** Compatibilidad con los componentes del módulo de costos. */
export type ConceptoCostoPayload = UpsertConceptoCostoPayload;
export type TarifaConceptoPayload = UpsertTarifaConceptoPayload;
export type ParametroCosteoPayload = UpsertParametroCosteoPayload;

export type ConceptoCostoFormValues = {
  codigo: string;
  nombre: string;
  descripcion: string;
  etapa: EtapaCosto;
  categoria: CategoriaCosto;
  baseCalculo: BaseCalculoConcepto;
  metodoDistribucion: MetodoDistribucionCosto;
  requierePresentacion: boolean;
  generaEstimadoAutomatico: boolean;
  estado: EstadoCatalogoCafe;
  orden: string;
};

export type TarifaConceptoFormValues = {
  presentacionCafeId: string;
  valor: string;
  porcentajeDesperdicio: string;
  vigenteDesde: string;
  vigenteHasta: string;
  estado: EstadoCatalogoCafe;
  observacion: string;
};

export type ParametroCosteoFormValues = {
  margenObjetivoPorcentaje: string;
  diasAlertaCostoPendiente: string;
  umbralVariacionPorcentaje: string;
  fechaInicioCosteo: string;
};

const ETAPA_COSTO_KEYS: Record<EtapaCosto, string> = {
  1: 'etapaProduccion',
  2: 'etapaComercializacion',
};

const CATEGORIA_COSTO_KEYS: Record<CategoriaCosto, string> = {
  1: 'categoriaMateriaPrima',
  2: 'categoriaMaquila',
  3: 'categoriaEmpaque',
  4: 'categoriaEtiqueta',
  5: 'categoriaTransporte',
  6: 'categoriaSeleccion',
  7: 'categoriaManoObra',
  8: 'categoriaServicio',
  9: 'categoriaAdministrativo',
  10: 'categoriaFinanciero',
  99: 'categoriaOtro',
};

const BASE_CALCULO_KEYS: Record<BaseCalculoConcepto, string> = {
  1: 'baseFijoPorLote',
  2: 'basePorKgMateriaPrima',
  3: 'basePorKgProducido',
  4: 'basePorUnidadEmpacada',
  5: 'basePorcentajeCostoMateriaPrima',
  6: 'basePorcentajeVenta',
  7: 'baseManual',
};

const METODO_DISTRIBUCION_KEYS: Record<MetodoDistribucionCosto, string> = {
  1: 'metodoPorKgNeto',
  2: 'metodoPorUnidades',
  3: 'metodoPorValorVenta',
  4: 'metodoPartesIguales',
  5: 'metodoDirectoPresentacion',
  6: 'metodoNoDistribuir',
};

export const ETAPA_COSTO_OPTIONS: readonly EtapaCosto[] = [1, 2];
export const CATEGORIA_COSTO_OPTIONS: readonly CategoriaCosto[] = [
  1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 99,
];
export const BASE_CALCULO_OPTIONS: readonly BaseCalculoConcepto[] = [1, 2, 3, 4, 5, 6, 7];
export const METODO_DISTRIBUCION_OPTIONS: readonly MetodoDistribucionCosto[] = [
  1, 2, 3, 4, 5, 6,
];

export function etapaCostoKey(value: number): string {
  return ETAPA_COSTO_KEYS[value as EtapaCosto] ?? 'etapaProduccion';
}

export function categoriaCostoKey(value: number): string {
  return CATEGORIA_COSTO_KEYS[value as CategoriaCosto] ?? 'categoriaOtro';
}

export function baseCalculoKey(value: number): string {
  return BASE_CALCULO_KEYS[value as BaseCalculoConcepto] ?? 'baseManual';
}

export function metodoDistribucionKey(value: number): string {
  return METODO_DISTRIBUCION_KEYS[value as MetodoDistribucionCosto] ?? 'distNoDistribuir';
}

export function esBasePorcentual(base: BaseCalculoConcepto): boolean {
  return base === 5 || base === 6;
}

export function esEtapaComercializacion(etapa: EtapaCosto): boolean {
  return etapa === 2;
}
