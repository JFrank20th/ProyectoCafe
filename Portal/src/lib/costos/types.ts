import type { EstadoCatalogoCafe } from '@/lib/inventario/cafe';

export type { EstadoCatalogoCafe };

export type EtapaCosto = 1 | 2;

export type ClaseCostoLote = 1 | 2 | 3;

export type CategoriaCosto = 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 99;

export type MetodoDistribucionCosto = 1 | 2 | 3 | 4 | 5 | 6;

const ETAPA_COSTO_KEYS: Record<EtapaCosto, string> = {
  1: 'etapaProduccion',
  2: 'etapaComercializacion',
};

export function etapaCostoKey(value: number): string {
  return ETAPA_COSTO_KEYS[value as EtapaCosto] ?? 'etapaProduccion';
}
