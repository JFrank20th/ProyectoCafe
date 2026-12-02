import type { EstadoLoteCafe } from '@/lib/inventario/cafe';

import type {
  BaseCalculoConcepto,
  CategoriaCosto,
  ConceptoCosto,
  EtapaCosto,
  MetodoDistribucionCosto,
  TarifaConcepto,
} from './types';

export type ChipColor = 'default' | 'info' | 'success' | 'warning' | 'error';

export type TipoCosteo = 1 | 2 | 3;
export type OrigenCosto = 1 | 2 | 3 | 4;
export type EstadoCosto = 1 | 2;
export type EstadoCosteoLote = 1 | 2 | 3 | 4;
export type TipoCosteoAplicado = 1 | 2 | 3 | 4;

export type CostoLoteRegistro = {
  costoLoteId: number;
  loteCafeId: number;
  conceptoCostoId: number;
  conceptoCodigoAplicado: string;
  conceptoNombreAplicado: string;
  presentacionCafeId?: number | null;
  presentacionCodigo?: string | null;
  presentacionNombre?: string | null;
  tipoCafeId?: number | null;
  tipoCafeCodigo?: string | null;
  tipoCafeNombre?: string | null;
  etapaAplicada: EtapaCosto;
  categoriaAplicada: CategoriaCosto;
  tipoCosteo: TipoCosteo;
  origenCosto: OrigenCosto;
  movimientoInventarioCompraCafeId?: number | null;
  costoRelacionadoId?: number | null;
  baseCantidad?: number | null;
  tarifaAplicada?: number | null;
  porcentajeDesperdicioAplicado: number;
  monto: number;
  fechaCosto: string;
  estadoCosto: EstadoCosto;
  proveedorNombre?: string | null;
  referenciaDocumento?: string | null;
  observacion?: string | null;
  usuarioId?: number | null;
  creadoEn: string;
  actualizadoEn?: string | null;
};

export type CostosLoteLedger = {
  loteCafeId: number;
  codigoLote: string;
  fechaProduccion: string;
  loteTieneVentas: boolean;
  totalEstimado: number;
  totalReal: number;
  totalAjustes: number;
  costos: CostoLoteRegistro[];
};

export type CostoConceptoCalculado = {
  conceptoCostoId: number;
  conceptoCodigo: string;
  conceptoNombre: string;
  etapa: EtapaCosto;
  categoria: CategoriaCosto;
  metodoDistribucion: MetodoDistribucionCosto;
  presentacionCafeId?: number | null;
  presentacionCodigo?: string | null;
  tipoCafeId?: number | null;
  tipoCafeCodigo?: string | null;
  baseCantidad?: number | null;
  tarifaAplicada?: number | null;
  estimado: number;
  real: number;
  ajuste: number;
  vigente: number;
  diferencia: number;
  variacionPorcentaje?: number | null;
  esDirecto: boolean;
  distribuido: boolean;
  advertencia?: string | null;
};

export type CostoPresentacion = {
  presentacionCafeId: number;
  presentacionCodigo: string;
  presentacionNombre: string;
  tipoCafeId?: number | null;
  tipoCafeCodigo?: string | null;
  tipoCafeNombre?: string | null;
  producidas: number;
  vendidas: number;
  disponibles: number;
  kgProducidos: number;
  costoDirecto: number;
  costoCompartido: number;
  costoTotal: number;
  costoMateriaPrima?: number;
  costoUnitario?: number | null;
  costoUnitarioMateriaPrima?: number | null;
  tipoCosteoAplicado: TipoCosteoAplicado;
  costoInventario: number;
  tieneProduccion: boolean;
};

export type CosteoLote = {
  loteCafeId: number;
  codigoLote: string;
  fechaProduccion: string;
  estadoLote: EstadoLoteCafe;
  esLoteHistorico: boolean;
  estadoCosteo: EstadoCosteoLote;
  kgMateriaPrima: number;
  kgProducidos: number;
  unidadesProducidas: number;
  rendimientoPorcentaje: number;
  kgMerma: number;
  costoMermaAproximado: number;
  costoMateriaPrima: number;
  costoMateriaPrimaPorKgProducido: number;
  costoMateriaPrimaPorKgConsumido: number;
  costoTotal: number;
  costoPorKg: number;
  costoUnitarioPromedio: number;
  costoTotalEstimado: number;
  costoTotalReal: number;
  diferenciaTotal: number;
  variacionTotalPorcentaje: number;
  costoComercializacion: number;
  costoNoDistribuido: number;
  conceptos: CostoConceptoCalculado[];
  presentaciones: CostoPresentacion[];
  advertencias: string[];
};

export type RentabilidadPresentacion = {
  presentacionCafeId: number;
  presentacionCodigo: string;
  presentacionNombre: string;
  tipoCafeId?: number | null;
  tipoCafeCodigo?: string | null;
  tipoCafeNombre?: string | null;
  producidas: number;
  vendidas: number;
  disponibles: number;
  kgProducidos: number;
  costoUnitario?: number | null;
  costoVendido: number;
  costoInventario: number;
  ingresos: number;
  precioPromedio: number;
  comisionAsignada: number;
  utilidadBruta: number;
  utilidadNeta: number;
  margenBruto?: number | null;
  margenNeto?: number | null;
};

export type VentaLote = {
  ventaId: number;
  numeroVenta: number;
  fechaVenta: string;
  clienteNombre?: string | null;
  ventaDetalleId: number;
  presentacionCafeId: number;
  presentacionCodigo: string;
  presentacionNombre: string;
  tipoCafeId: number;
  tipoCafeCodigo: string;
  tipoCafeNombre: string;
  cantidadPaquetes: number;
  precioUnitario: number;
  subtotal: number;
  costoAplicado?: number | null;
  costoActual?: number | null;
  comisionAsignada: number;
  utilidad?: number | null;
  margen?: number | null;
  tipoCosteoAplicado?: TipoCosteoAplicado | null;
  tieneCosto: boolean;
};

export type VariacionConcepto = {
  conceptoCostoId: number;
  conceptoCodigo: string;
  conceptoNombre: string;
  estimado: number;
  real: number;
  diferencia: number;
  variacionPorcentaje?: number | null;
  superaUmbral: boolean;
};

export type RentabilidadLote = {
  loteCafeId: number;
  codigoLote: string;
  fechaProduccion: string;
  estadoLote: EstadoLoteCafe;
  esLoteHistorico: boolean;
  estadoCosteo: EstadoCosteoLote;
  ingresos: number;
  costoVendido: number;
  utilidadBruta: number;
  comisionAsignada: number;
  gastosComercializacion: number;
  utilidadNeta: number;
  margenBruto?: number | null;
  margenNeto?: number | null;
  costoProduccionLote: number;
  costoInventarioDisponible: number;
  utilidadProyectada: number;
  unidadesProducidas: number;
  unidadesVendidas: number;
  unidadesDisponibles: number;
  kgProducidos: number;
  costoPorKg: number;
  lineasVenta: number;
  lineasConCosto: number;
  coberturaPorcentaje: number;
  presentaciones: RentabilidadPresentacion[];
  ventas: VentaLote[];
  pareto: unknown[];
  variacionEstimadoReal: VariacionConcepto[];
  advertencias: string[];
};

export type RegistrarCostoLotePayload = {
  conceptoCostoId: number;
  presentacionCafeId?: number | null;
  tipoCafeId?: number | null;
  tipoCosteo: TipoCosteo;
  tarifaConceptoId?: number | null;
  tarifaAplicada?: number | null;
  baseCantidad?: number | null;
  monto?: number | null;
  fechaCosto?: string | null;
  proveedorNombre?: string | null;
  referenciaDocumento?: string | null;
  observacion?: string | null;
};

export type ActualizarCostoLotePayload = Omit<
  RegistrarCostoLotePayload,
  'conceptoCostoId' | 'tipoCosteo'
>;

export type RegistrarAjusteCostoLotePayload = {
  costoRelacionadoId: number;
  monto: number;
  fechaCosto?: string | null;
  motivo: string;
  proveedorNombre?: string | null;
  referenciaDocumento?: string | null;
};

export type ResumenCostoCategoria =
  | 'materiaPrima'
  | 'maquila'
  | 'empaque'
  | 'etiqueta'
  | 'transporte'
  | 'seleccion'
  | 'otros';

export type ResumenCostoItem = {
  categoria: ResumenCostoCategoria;
  estimado: number;
  real: number;
  ajuste: number;
  vigente: number;
  diferencia: number;
};

export type ResumenCostosLote = {
  items: ResumenCostoItem[];
  totalEstimado: number;
  totalReal: number;
  totalAjuste: number;
  totalVigente: number;
  diferencia: number;
};

export type CostoLoteFila = {
  key: string;
  conceptoCostoId: number;
  conceptoCodigo: string;
  conceptoNombre: string;
  etapa: EtapaCosto;
  categoria: CategoriaCosto;
  metodoDistribucion: MetodoDistribucionCosto;
  baseCalculo?: BaseCalculoConcepto | null;
  presentacionCafeId?: number | null;
  presentacionNombre?: string | null;
  tipoCafeId?: number | null;
  tipoCafeNombre?: string | null;
  baseCantidad?: number | null;
  tarifaAplicada?: number | null;
  estimado: number;
  real: number;
  ajuste: number;
  vigente: number;
  diferencia: number;
  esDirecto: boolean;
  distribuido: boolean;
  advertencia?: string | null;
  filas: CostoLoteRegistro[];
};

export type DistribucionPresentacionFila = {
  key: string;
  presentacionCafeId: number;
  presentacionCodigo: string;
  presentacionNombre: string;
  tipoCafeId?: number | null;
  tipoCafeCodigo?: string | null;
  tipoCafeNombre?: string | null;
  producidas: number;
  vendidas: number;
  disponibles: number;
  kgProducidos: number;
  costoDirecto: number;
  costoCompartido: number;
  costoTotal: number;
  costoUnitario?: number | null;
  precioPromedio: number;
  ingresos: number;
  costoVendido: number;
  comisionAsignada: number;
  utilidad: number;
  margen?: number | null;
};

export type TotalesDistribucion = {
  producidas: number;
  vendidas: number;
  disponibles: number;
  kgProducidos: number;
  costoDirecto: number;
  costoCompartido: number;
  costoTotal: number;
  ingresos: number;
  costoVendido: number;
  comisionAsignada: number;
  utilidad: number;
  margen?: number | null;
};

export type EstimadoRealFila = {
  conceptoCostoId: number;
  conceptoCodigo: string;
  conceptoNombre: string;
  estimado: number;
  real: number;
  ajuste: number;
  diferencia: number;
  variacionPorcentaje?: number | null;
  superaUmbral: boolean;
};

export type EstimadoRealResumen = {
  filas: EstimadoRealFila[];
  totalEstimado: number;
  totalReal: number;
  totalAjuste: number;
  totalDiferencia: number;
  totalVariacionPorcentaje?: number | null;
};

export type TotalesVentas = {
  lineas: number;
  cantidadPaquetes: number;
  ingresos: number;
  costoAplicado: number;
  costoActual: number;
  comisionAsignada: number;
  utilidad: number;
  margen?: number | null;
};

export type CostoLoteFormValues = {
  tipoCosteo: '1' | '2';
  conceptoCostoId: string;
  scope: 'shared' | 'direct';
  presentacionCafeId: string;
  tipoCafeId: string;
  rateMode: 'tariff' | 'manual';
  tarifaConceptoId: string;
  monto: string;
  fechaCosto: string;
  proveedorNombre: string;
  referenciaDocumento: string;
  observacion: string;
};

export type CostoLoteFieldError =
  | 'required'
  | 'invalid'
  | 'maxLength'
  | 'maxDecimals'
  | 'presentationRequired'
  | 'tariffRequired'
  | 'amountRequired'
  | 'amountInvalid'
  | 'dateBeforeProduction'
  | 'futureDate'
  | 'salesRequired';

export type CostoLoteFormErrors = Partial<Record<keyof CostoLoteFormValues, CostoLoteFieldError>>;

export type AjusteCostoFormValues = {
  monto: string;
  motivo: string;
  fechaCosto: string;
  proveedorNombre: string;
  referenciaDocumento: string;
};

export type AjusteCostoFormErrors = Partial<
  Record<keyof AjusteCostoFormValues, CostoLoteFieldError>
>;

export type AjusteCostoFieldError = CostoLoteFieldError;

const ESTADO_COSTEO_KEYS: Record<EstadoCosteoLote, string> = {
  1: 'costingStateSinCosteo',
  2: 'costingStateEstimado',
  3: 'costingStateReal',
  4: 'costingStateConciliado',
};

const TIPO_COSTEO_KEYS: Record<TipoCosteo, string> = {
  1: 'typeEstimado',
  2: 'typeReal',
  3: 'typeAjuste',
};

const ORIGEN_COSTO_KEYS: Record<OrigenCosto, string> = {
  1: 'sourceMateriaPrimaAutomatica',
  2: 'sourceEstimadoAutomatico',
  3: 'sourceManual',
  4: 'sourceAjuste',
};

const ESTADO_COSTO_KEYS: Record<EstadoCosto, string> = {
  1: 'rowStateActive',
  2: 'rowStateAnnulled',
};

const TIPO_COSTEO_APLICADO_KEYS: Record<TipoCosteoAplicado, string> = {
  1: 'typeEstimado',
  2: 'typeReal',
  3: 'costingStateSinCosteo',
  4: 'typeMixto',
};

const CATEGORIA_RESUMEN: Record<CategoriaCosto, ResumenCostoCategoria> = {
  1: 'materiaPrima',
  2: 'maquila',
  3: 'empaque',
  4: 'etiqueta',
  5: 'transporte',
  6: 'seleccion',
  7: 'otros',
  8: 'otros',
  9: 'otros',
  10: 'otros',
  99: 'otros',
};

export const RESUMEN_CATEGORIAS: readonly ResumenCostoCategoria[] = [
  'materiaPrima',
  'maquila',
  'empaque',
  'etiqueta',
  'transporte',
  'seleccion',
  'otros',
];

export function estadoCosteoKey(value: EstadoCosteoLote): string {
  return ESTADO_COSTEO_KEYS[value] ?? 'costingStateSinCosteo';
}

export function estadoCosteoColor(value: EstadoCosteoLote): ChipColor {
  switch (value) {
    case 2:
      return 'info';
    case 3:
      return 'warning';
    case 4:
      return 'success';
    default:
      return 'default';
  }
}

export function tipoCosteoKey(value: TipoCosteo): string {
  return TIPO_COSTEO_KEYS[value] ?? 'typeReal';
}

export function origenCostoKey(value: OrigenCosto): string {
  return ORIGEN_COSTO_KEYS[value] ?? 'sourceManual';
}

export function estadoCostoKey(value: EstadoCosto): string {
  return ESTADO_COSTO_KEYS[value] ?? 'rowStateActive';
}

export function estadoCostoColor(value: EstadoCosto): ChipColor {
  return value === 1 ? 'success' : 'default';
}

export function tipoCosteoAplicadoKey(value: TipoCosteoAplicado): string {
  return TIPO_COSTEO_APLICADO_KEYS[value] ?? 'costingStateSinCosteo';
}

export function round2(value: number): number {
  return Math.round((value + Number.EPSILON) * 100) / 100;
}

export function round3(value: number): number {
  return Math.round((value + Number.EPSILON) * 1000) / 1000;
}

export function porcentaje(parte: number, total: number): number | null {
  if (!Number.isFinite(parte) || !Number.isFinite(total) || total <= 0) return null;
  return round2((parte / total) * 100);
}

export function calcularResumenCostos(costeo: CosteoLote | null): ResumenCostosLote {
  const items = new Map<ResumenCostoCategoria, ResumenCostoItem>();
  for (const categoria of RESUMEN_CATEGORIAS) {
    items.set(categoria, {
      categoria,
      estimado: 0,
      real: 0,
      ajuste: 0,
      vigente: 0,
      diferencia: 0,
    });
  }

  for (const concepto of costeo?.conceptos ?? []) {
    const item = items.get(CATEGORIA_RESUMEN[concepto.categoria] ?? 'otros');
    if (!item) continue;
    item.estimado += concepto.estimado;
    item.real += concepto.real;
    item.ajuste += concepto.ajuste;
    item.vigente += concepto.vigente;
    item.diferencia += concepto.diferencia;
  }

  const rows = RESUMEN_CATEGORIAS.map((categoria) => {
    const item = items.get(categoria)!;
    return {
      categoria,
      estimado: round2(item.estimado),
      real: round2(item.real),
      ajuste: round2(item.ajuste),
      vigente: round2(item.vigente),
      diferencia: round2(item.diferencia),
    };
  });

  const totalEstimado = round2(rows.reduce((total, item) => total + item.estimado, 0));
  const totalReal = round2(rows.reduce((total, item) => total + item.real, 0));
  const totalAjuste = round2(rows.reduce((total, item) => total + item.ajuste, 0));
  const totalVigente = round2(rows.reduce((total, item) => total + item.vigente, 0));

  return {
    items: rows,
    totalEstimado,
    totalReal,
    totalAjuste,
    totalVigente,
    diferencia: round2(totalReal - totalEstimado),
  };
}

function skuKey(
  presentacionCafeId: number | null | undefined,
  tipoCafeId: number | null | undefined,
): string {
  return `${presentacionCafeId ?? 0}:${tipoCafeId ?? 0}`;
}

export function construirFilasCostos(
  costeo: CosteoLote | null,
  ledger: CostosLoteLedger | null,
  conceptos: readonly ConceptoCosto[] = [],
): CostoLoteFila[] {
  const registros = ledger?.costos ?? [];
  const conceptosPorId = new Map(conceptos.map((concepto) => [concepto.conceptoCostoId, concepto]));
  const filas =
    costeo?.conceptos.length && costeo.conceptos.length > 0
      ? costeo.conceptos.map((concepto) => {
          const key = skuKey(concepto.presentacionCafeId, concepto.tipoCafeId);
          const related = registros.filter(
            (registro) =>
              registro.conceptoCostoId === concepto.conceptoCostoId &&
              skuKey(registro.presentacionCafeId, registro.tipoCafeId) === key,
          );

          return {
            key: `${concepto.conceptoCostoId}:${key}`,
            conceptoCostoId: concepto.conceptoCostoId,
            conceptoCodigo: concepto.conceptoCodigo,
            conceptoNombre: concepto.conceptoNombre,
            etapa: concepto.etapa,
            categoria: concepto.categoria,
            metodoDistribucion: concepto.metodoDistribucion,
            baseCalculo: conceptosPorId.get(concepto.conceptoCostoId)?.baseCalculo ?? null,
            presentacionCafeId: concepto.presentacionCafeId,
            presentacionNombre:
              related.find((row) => row.presentacionNombre)?.presentacionNombre ?? null,
            tipoCafeId: concepto.tipoCafeId,
            tipoCafeNombre: related.find((row) => row.tipoCafeNombre)?.tipoCafeNombre ?? null,
            baseCantidad: concepto.baseCantidad,
            tarifaAplicada: concepto.tarifaAplicada,
            estimado: concepto.estimado,
            real: concepto.real,
            ajuste: concepto.ajuste,
            vigente: concepto.vigente,
            diferencia: concepto.diferencia,
            esDirecto: concepto.esDirecto,
            distribuido: concepto.distribuido,
            advertencia: concepto.advertencia,
            filas: related,
          };
        })
      : agruparRegistros(registros, conceptosPorId);

  return filas.sort((a, b) => {
    if (a.etapa !== b.etapa) return a.etapa - b.etapa;
    return a.conceptoNombre.localeCompare(b.conceptoNombre);
  });
}

function agruparRegistros(
  registros: readonly CostoLoteRegistro[],
  conceptosPorId: ReadonlyMap<number, ConceptoCosto>,
): CostoLoteFila[] {
  const groups = new Map<string, CostoLoteRegistro[]>();
  for (const registro of registros) {
    const key = `${registro.conceptoCostoId}:${skuKey(
      registro.presentacionCafeId,
      registro.tipoCafeId,
    )}`;
    const list = groups.get(key) ?? [];
    list.push(registro);
    groups.set(key, list);
  }

  return [...groups.entries()].map(([key, filas]) => {
    const first = filas[0];
    const real = filas
      .filter((fila) => fila.tipoCosteo === 2 && fila.estadoCosto === 1)
      .reduce((total, fila) => total + fila.monto, 0);
    const estimado = filas
      .filter((fila) => fila.tipoCosteo === 1 && fila.estadoCosto === 1)
      .reduce((total, fila) => total + fila.monto, 0);
    const ajuste = filas
      .filter((fila) => fila.tipoCosteo === 3 && fila.estadoCosto === 1)
      .reduce((total, fila) => total + fila.monto, 0);
    const vigente = real > 0 ? real : estimado;

    return {
      key,
      conceptoCostoId: first.conceptoCostoId,
      conceptoCodigo: first.conceptoCodigoAplicado,
      conceptoNombre: first.conceptoNombreAplicado,
      etapa: first.etapaAplicada,
      categoria: first.categoriaAplicada,
      metodoDistribucion: 1,
      baseCalculo: conceptosPorId.get(first.conceptoCostoId)?.baseCalculo ?? null,
      presentacionCafeId: first.presentacionCafeId,
      presentacionNombre: first.presentacionNombre ?? null,
      tipoCafeId: first.tipoCafeId,
      tipoCafeNombre: first.tipoCafeNombre ?? null,
      baseCantidad: filas.find((fila) => fila.baseCantidad != null)?.baseCantidad ?? null,
      tarifaAplicada: filas.find((fila) => fila.tarifaAplicada != null)?.tarifaAplicada ?? null,
      estimado: round2(estimado),
      real: round2(real),
      ajuste: round2(ajuste),
      vigente: round2(vigente + ajuste),
      diferencia: round2(real - estimado),
      esDirecto: first.presentacionCafeId != null,
      distribuido: false,
      advertencia: null,
      filas,
    };
  });
}

export function construirDistribucionPresentaciones(
  costeo: CosteoLote | null,
  rentabilidad: RentabilidadLote | null,
): DistribucionPresentacionFila[] {
  const costos = new Map<string, CostoPresentacion>();
  for (const presentacion of costeo?.presentaciones ?? []) {
    costos.set(skuKey(presentacion.presentacionCafeId, presentacion.tipoCafeId), presentacion);
  }

  const ventas = new Map<string, RentabilidadPresentacion>();
  for (const presentacion of rentabilidad?.presentaciones ?? []) {
    ventas.set(skuKey(presentacion.presentacionCafeId, presentacion.tipoCafeId), presentacion);
  }

  const keys = new Set([...costos.keys(), ...ventas.keys()]);
  const rows: DistribucionPresentacionFila[] = [];

  for (const key of keys) {
    const costo = costos.get(key);
    const venta = ventas.get(key);
    const costoDirecto = costo?.costoDirecto ?? 0;
    const costoCompartido = costo?.costoCompartido ?? 0;
    const costoTotal = costo?.costoTotal ?? costoDirecto + costoCompartido;
    const ingresos = venta?.ingresos ?? 0;
    const utilidad = venta?.utilidadNeta ?? 0;

    rows.push({
      key,
      presentacionCafeId: costo?.presentacionCafeId ?? venta!.presentacionCafeId,
      presentacionCodigo: costo?.presentacionCodigo ?? venta!.presentacionCodigo,
      presentacionNombre: costo?.presentacionNombre ?? venta!.presentacionNombre,
      tipoCafeId: costo?.tipoCafeId ?? venta?.tipoCafeId ?? null,
      tipoCafeCodigo: costo?.tipoCafeCodigo ?? venta?.tipoCafeCodigo ?? null,
      tipoCafeNombre: costo?.tipoCafeNombre ?? venta?.tipoCafeNombre ?? null,
      producidas: costo?.producidas ?? venta?.producidas ?? 0,
      vendidas: venta?.vendidas ?? costo?.vendidas ?? 0,
      disponibles: costo?.disponibles ?? venta?.disponibles ?? 0,
      kgProducidos: costo?.kgProducidos ?? venta?.kgProducidos ?? 0,
      costoDirecto: round2(costoDirecto),
      costoCompartido: round2(costoCompartido),
      costoTotal: round2(costoTotal),
      costoUnitario: costo?.costoUnitario ?? venta?.costoUnitario ?? null,
      precioPromedio: round2(venta?.precioPromedio ?? 0),
      ingresos: round2(ingresos),
      costoVendido: round2(venta?.costoVendido ?? 0),
      comisionAsignada: round2(venta?.comisionAsignada ?? 0),
      utilidad: round2(utilidad),
      margen: venta?.margenNeto ?? porcentaje(utilidad, ingresos),
    });
  }

  return rows.sort((a, b) => a.presentacionNombre.localeCompare(b.presentacionNombre));
}

export function calcularTotalesDistribucion(
  rows: readonly DistribucionPresentacionFila[],
): TotalesDistribucion {
  const total = rows.reduce(
    (acc, row) => ({
      producidas: acc.producidas + row.producidas,
      vendidas: acc.vendidas + row.vendidas,
      disponibles: acc.disponibles + row.disponibles,
      kgProducidos: acc.kgProducidos + row.kgProducidos,
      costoDirecto: acc.costoDirecto + row.costoDirecto,
      costoCompartido: acc.costoCompartido + row.costoCompartido,
      costoTotal: acc.costoTotal + row.costoTotal,
      ingresos: acc.ingresos + row.ingresos,
      costoVendido: acc.costoVendido + row.costoVendido,
      comisionAsignada: acc.comisionAsignada + row.comisionAsignada,
      utilidad: acc.utilidad + row.utilidad,
    }),
    {
      producidas: 0,
      vendidas: 0,
      disponibles: 0,
      kgProducidos: 0,
      costoDirecto: 0,
      costoCompartido: 0,
      costoTotal: 0,
      ingresos: 0,
      costoVendido: 0,
      comisionAsignada: 0,
      utilidad: 0,
    },
  );

  return {
    ...total,
    kgProducidos: round3(total.kgProducidos),
    costoDirecto: round2(total.costoDirecto),
    costoCompartido: round2(total.costoCompartido),
    costoTotal: round2(total.costoTotal),
    ingresos: round2(total.ingresos),
    costoVendido: round2(total.costoVendido),
    comisionAsignada: round2(total.comisionAsignada),
    utilidad: round2(total.utilidad),
    margen: porcentaje(total.utilidad, total.ingresos),
  };
}

export function calcularTotalesVentas(rows: readonly VentaLote[]): TotalesVentas {
  const total = rows.reduce(
    (acc, row) => ({
      cantidadPaquetes: acc.cantidadPaquetes + row.cantidadPaquetes,
      ingresos: acc.ingresos + row.subtotal,
      costoAplicado: acc.costoAplicado + (row.costoAplicado ?? 0),
      costoActual: acc.costoActual + (row.costoActual ?? 0),
      comisionAsignada: acc.comisionAsignada + row.comisionAsignada,
      utilidad: acc.utilidad + (row.utilidad ?? 0),
    }),
    {
      cantidadPaquetes: 0,
      ingresos: 0,
      costoAplicado: 0,
      costoActual: 0,
      comisionAsignada: 0,
      utilidad: 0,
    },
  );

  return {
    lineas: rows.length,
    cantidadPaquetes: total.cantidadPaquetes,
    ingresos: round2(total.ingresos),
    costoAplicado: round2(total.costoAplicado),
    costoActual: round2(total.costoActual),
    comisionAsignada: round2(total.comisionAsignada),
    utilidad: round2(total.utilidad),
    margen: porcentaje(total.utilidad, total.ingresos),
  };
}

export function agruparEstimadoReal(
  costeo: CosteoLote | null,
  umbralPorcentaje = 10,
): EstimadoRealResumen {
  const groups = new Map<number, EstimadoRealFila>();

  for (const concepto of costeo?.conceptos ?? []) {
    const current = groups.get(concepto.conceptoCostoId) ?? {
      conceptoCostoId: concepto.conceptoCostoId,
      conceptoCodigo: concepto.conceptoCodigo,
      conceptoNombre: concepto.conceptoNombre,
      estimado: 0,
      real: 0,
      ajuste: 0,
      diferencia: 0,
      variacionPorcentaje: null,
      superaUmbral: false,
    };

    current.estimado += concepto.estimado;
    current.real += concepto.real;
    current.ajuste += concepto.ajuste;
    groups.set(concepto.conceptoCostoId, current);
  }

  const filas = [...groups.values()]
    .map((fila) => {
      const diferencia = round2(fila.real - fila.estimado);
      const variacion = porcentaje(diferencia, fila.estimado);
      return {
        ...fila,
        estimado: round2(fila.estimado),
        real: round2(fila.real),
        ajuste: round2(fila.ajuste),
        diferencia,
        variacionPorcentaje: variacion,
        superaUmbral: variacion != null && Math.abs(variacion) > umbralPorcentaje,
      };
    })
    .sort((a, b) => a.conceptoNombre.localeCompare(b.conceptoNombre));

  const totalEstimado = round2(filas.reduce((total, fila) => total + fila.estimado, 0));
  const totalReal = round2(filas.reduce((total, fila) => total + fila.real, 0));
  const totalAjuste = round2(filas.reduce((total, fila) => total + fila.ajuste, 0));
  const totalDiferencia = round2(totalReal - totalEstimado);

  return {
    filas,
    totalEstimado,
    totalReal,
    totalAjuste,
    totalDiferencia,
    totalVariacionPorcentaje: porcentaje(totalDiferencia, totalEstimado),
  };
}

export function esCostoEditable(
  costo: CostoLoteRegistro,
  options: { loteTieneVentas: boolean; esLoteHistorico: boolean },
): boolean {
  return (
    !options.esLoteHistorico &&
    !options.loteTieneVentas &&
    costo.estadoCosto === 1 &&
    costo.tipoCosteo !== 3 &&
    costo.origenCosto !== 1
  );
}

export function esCostoAnulable(
  costo: CostoLoteRegistro,
  options: { loteTieneVentas: boolean; esLoteHistorico: boolean },
): boolean {
  return esCostoEditable(costo, options);
}

export function esCostoAjustable(
  costo: CostoLoteRegistro,
  options: { loteTieneVentas: boolean; esLoteHistorico: boolean },
): boolean {
  return (
    !options.esLoteHistorico &&
    options.loteTieneVentas &&
    costo.estadoCosto === 1 &&
    costo.tipoCosteo !== 3
  );
}

export function estaVigenteTarifa(tarifa: TarifaConcepto, fecha: string): boolean {
  const target = fecha.slice(0, 10);
  const desde = tarifa.vigenteDesde?.slice(0, 10) ?? '';
  const hasta = tarifa.vigenteHasta?.slice(0, 10) ?? '';
  return desde <= target && (!hasta || hasta >= target);
}

export function buscarTarifaVigente(
  tarifas: readonly TarifaConcepto[],
  conceptoCostoId: number,
  presentacionCafeId: number | null | undefined,
  fecha: string,
): TarifaConcepto | null {
  return (
    tarifas
      .filter(
        (tarifa) =>
          tarifa.conceptoCostoId === conceptoCostoId &&
          tarifa.estado === 1 &&
          (tarifa.presentacionCafeId ?? null) === (presentacionCafeId ?? null) &&
          estaVigenteTarifa(tarifa, fecha),
      )
      .sort((a, b) => {
        const byDate = b.vigenteDesde.localeCompare(a.vigenteDesde);
        return byDate !== 0 ? byDate : b.tarifaConceptoId - a.tarifaConceptoId;
      })[0] ?? null
  );
}

export function conceptosSinTarifa(
  conceptos: readonly ConceptoCosto[],
  tarifas: readonly TarifaConcepto[],
  fecha: string,
): ConceptoCosto[] {
  return conceptos.filter((concepto) => {
    if (
      concepto.estado !== 1 ||
      concepto.esSistema ||
      !concepto.generaEstimadoAutomatico ||
      concepto.baseCalculo === 6 ||
      concepto.baseCalculo === 7
    ) {
      return false;
    }

    return !tarifas.some(
      (tarifa) =>
        tarifa.conceptoCostoId === concepto.conceptoCostoId &&
        tarifa.estado === 1 &&
        estaVigenteTarifa(tarifa, fecha) &&
        (concepto.requierePresentacion
          ? tarifa.presentacionCafeId != null
          : tarifa.presentacionCafeId == null),
    );
  });
}

export function validateCostoLoteInput(
  values: CostoLoteFormValues,
  options: {
    concepto?: ConceptoCosto | null;
    tarifas: readonly TarifaConcepto[];
    fechaProduccion: string;
    hoy: string;
    loteTieneVentas?: boolean;
  },
): CostoLoteFormErrors {
  const errors: CostoLoteFormErrors = {};
  const concepto = options.concepto;

  if (!values.conceptoCostoId.trim()) {
    errors.conceptoCostoId = 'required';
  } else if (!concepto) {
    errors.conceptoCostoId = 'invalid';
  }

  const presentacionId = Number(values.presentacionCafeId);
  if (concepto?.requierePresentacion || values.scope === 'direct') {
    if (!values.presentacionCafeId.trim() || !Number.isInteger(presentacionId)) {
      errors.presentacionCafeId = 'presentationRequired';
    }
  }

  if (concepto?.baseCalculo === 6 && options.loteTieneVentas === false) {
    errors.conceptoCostoId = 'salesRequired';
  }

  if (values.rateMode === 'tariff') {
    if (!values.tarifaConceptoId.trim()) {
      errors.tarifaConceptoId = 'tariffRequired';
    }
    const tarifa = options.tarifas.find(
      (item) => item.tarifaConceptoId === Number(values.tarifaConceptoId),
    );
    if (!tarifa) {
      errors.tarifaConceptoId = 'tariffRequired';
    } else if (!estaVigenteTarifa(tarifa, values.fechaCosto)) {
      errors.tarifaConceptoId = 'invalid';
    }
  } else {
    const monto = Number(values.monto.replace(',', '.'));
    if (!values.monto.trim()) {
      errors.monto = 'amountRequired';
    } else if (!Number.isFinite(monto) || monto < 0) {
      errors.monto = 'amountInvalid';
    } else if (Math.abs(monto * 100 - Math.round(monto * 100)) > 1e-6) {
      errors.monto = 'maxDecimals';
    }
  }

  if (!values.fechaCosto) {
    errors.fechaCosto = 'required';
  } else if (values.fechaCosto < options.fechaProduccion.slice(0, 10)) {
    errors.fechaCosto = 'dateBeforeProduction';
  } else if (values.fechaCosto > options.hoy) {
    errors.fechaCosto = 'futureDate';
  }

  if (values.proveedorNombre.trim().length > 150) errors.proveedorNombre = 'maxLength';
  if (values.referenciaDocumento.trim().length > 100) {
    errors.referenciaDocumento = 'maxLength';
  }
  if (values.observacion.trim().length > 250) errors.observacion = 'maxLength';

  return errors;
}

export function buildCostoLotePayload(
  values: CostoLoteFormValues,
  concepto: ConceptoCosto,
): RegistrarCostoLotePayload {
  const presentation =
    concepto.requierePresentacion || values.scope === 'direct'
      ? Number(values.presentacionCafeId)
      : null;
  const tipoCafeId = values.tipoCafeId.trim() ? Number(values.tipoCafeId) : null;

  return {
    conceptoCostoId: concepto.conceptoCostoId,
    presentacionCafeId: Number.isInteger(presentation) && presentation! > 0 ? presentation : null,
    tipoCafeId: tipoCafeId && Number.isInteger(tipoCafeId) && tipoCafeId > 0 ? tipoCafeId : null,
    tipoCosteo: Number(values.tipoCosteo) as TipoCosteo,
    tarifaConceptoId:
      values.rateMode === 'tariff' && values.tarifaConceptoId.trim()
        ? Number(values.tarifaConceptoId)
        : null,
    monto:
      values.rateMode === 'manual' && values.monto.trim()
        ? Number(values.monto.replace(',', '.'))
        : null,
    fechaCosto: values.fechaCosto || null,
    proveedorNombre: values.proveedorNombre.trim() || null,
    referenciaDocumento: values.referenciaDocumento.trim() || null,
    observacion: values.observacion.trim() || null,
  };
}

export function validateAjusteCostoInput(
  values: AjusteCostoFormValues,
  options: { fechaProduccion: string; hoy: string },
): AjusteCostoFormErrors {
  const errors: AjusteCostoFormErrors = {};
  const monto = Number(values.monto.replace(',', '.'));

  if (!values.monto.trim()) {
    errors.monto = 'amountRequired';
  } else if (!Number.isFinite(monto) || monto === 0) {
    errors.monto = 'amountInvalid';
  } else if (Math.abs(monto * 100 - Math.round(monto * 100)) > 1e-6) {
    errors.monto = 'maxDecimals';
  }

  if (!values.motivo.trim()) {
    errors.motivo = 'required';
  } else if (values.motivo.trim().length > 250) {
    errors.motivo = 'maxLength';
  }

  if (!values.fechaCosto) {
    errors.fechaCosto = 'required';
  } else if (values.fechaCosto < options.fechaProduccion.slice(0, 10)) {
    errors.fechaCosto = 'dateBeforeProduction';
  } else if (values.fechaCosto > options.hoy) {
    errors.fechaCosto = 'futureDate';
  }

  if (values.proveedorNombre.trim().length > 150) errors.proveedorNombre = 'maxLength';
  if (values.referenciaDocumento.trim().length > 100) {
    errors.referenciaDocumento = 'maxLength';
  }

  return errors;
}

export function buildAjusteCostoPayload(
  values: AjusteCostoFormValues,
  costoRelacionadoId: number,
): RegistrarAjusteCostoLotePayload {
  return {
    costoRelacionadoId,
    monto: Number(values.monto.replace(',', '.')),
    motivo: values.motivo.trim(),
    fechaCosto: values.fechaCosto || null,
    proveedorNombre: values.proveedorNombre.trim() || null,
    referenciaDocumento: values.referenciaDocumento.trim() || null,
  };
}
