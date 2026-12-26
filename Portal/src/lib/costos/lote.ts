import type { EstadoLoteCafe } from '@/lib/inventario/cafe';

import type {
  CategoriaCosto,
  ClaseCostoLote,
  EtapaCosto,
  MetodoDistribucionCosto,
} from './types';

export type { ClaseCostoLote };

export type ChipColor = 'default' | 'info' | 'success' | 'warning' | 'error';

export type TipoCosteo = 1 | 2 | 3;
export type OrigenCosto = 1 | 2 | 3 | 4;
export type EstadoCosto = 1 | 2;
export type EstadoCosteoLote = 1 | 2 | 3 | 4;
export type TipoCosteoAplicado = 1 | 2 | 3 | 4;

export type CostoLoteRegistro = {
  costoLoteId: number;
  loteCafeId: number;
  claseCostoLote?: ClaseCostoLote;
  concepto?: string | null;
  conceptoCostoId?: number | null;
  conceptoCodigoAplicado?: string | null;
  conceptoNombreAplicado?: string | null;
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
  claseCostoLote?: ClaseCostoLote;
  conceptoCostoId?: number | null;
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
  costoGastosAdicionales?: number;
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
  unidadesObsequiadas?: number;
  valorListaObsequiado?: number;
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
  esObsequio?: boolean;
  motivoObsequio?: string | null;
  precioReferenciaUnitario?: number | null;
  costoAplicado?: number | null;
  costoAjustes?: number;
  costoAplicadoActualizado?: number | null;
  costoActual?: number | null;
  comisionAsignada: number;
  utilidad?: number | null;
  margen?: number | null;
  tipoCosteoAplicado?: TipoCosteoAplicado | null;
  tieneCosto: boolean;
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
  unidadesObsequiadas?: number;
  valorListaObsequiado?: number;
  unidadesDisponibles: number;
  kgProducidos: number;
  costoPorKg: number;
  lineasVenta: number;
  lineasConCosto: number;
  coberturaPorcentaje: number;
  presentaciones: RentabilidadPresentacion[];
  ventas: VentaLote[];
  pareto: unknown[];
  advertencias: string[];
};

export type RegistrarCostoLotePayload = {
  concepto: string;
  monto: number;
};

export type ActualizarCostoLotePayload = RegistrarCostoLotePayload;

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
  materiaPrima: number;
  gastosAdicionales: number;
  ajustes: number;
  total: number;
  totalEstimado: number;
  totalReal: number;
  totalAjuste: number;
  totalVigente: number;
  diferencia: number;
};

export type CostoLoteFila = {
  key: string;
  claseCostoLote: ClaseCostoLote;
  conceptoCostoId?: number | null;
  conceptoCodigo: string;
  conceptoNombre: string;
  etapa: EtapaCosto;
  categoria: CategoriaCosto;
  metodoDistribucion: MetodoDistribucionCosto;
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
  unidadesObsequiadas?: number;
  valorListaObsequiado?: number;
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
  unidadesObsequiadas: number;
  valorListaObsequiado: number;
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

export type TotalesVentas = {
  lineas: number;
  cantidadPaquetes: number;
  unidadesObsequiadas: number;
  valorListaObsequiado: number;
  ingresos: number;
  costoAplicado: number;
  costoAjustes: number;
  costoAplicadoActualizado: number;
  costoActual: number;
  comisionAsignada: number;
  utilidad: number;
  margen?: number | null;
};

export type CostoLoteFormValues = {
  concepto: string;
  monto: string;
};

export type CostoLoteFieldError =
  | 'required'
  | 'invalid'
  | 'maxLength'
  | 'maxDecimals'
  | 'amountRequired'
  | 'amountInvalid'
  | 'dateBeforeProduction'
  | 'futureDate';

export type CostoLoteFormErrors = Partial<Record<keyof CostoLoteFormValues, CostoLoteFieldError>>;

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

const ESTADOS_COSTEO_ORDEN: readonly EstadoCosteoLote[] = [1, 2, 3, 4];

export function estadosCosteoDisponibles(
  estados: readonly EstadoCosteoLote[],
): EstadoCosteoLote[] {
  const presentes = new Set(estados);
  return ESTADOS_COSTEO_ORDEN.filter((estado) => presentes.has(estado));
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

export function claseCostoLoteRegistro(costo: CostoLoteRegistro): ClaseCostoLote {
  if (
    costo.claseCostoLote === 1 ||
    costo.claseCostoLote === 2 ||
    costo.claseCostoLote === 3
  ) {
    return costo.claseCostoLote;
  }
  if (costo.tipoCosteo === 3 || costo.origenCosto === 4) return 3;
  if (
    costo.origenCosto === 1 ||
    costo.conceptoCodigoAplicado?.trim() === 'MATERIA_PRIMA'
  ) {
    return 1;
  }
  return 2;
}

export function nombreConceptoRegistro(costo: CostoLoteRegistro): string {
  const nombre = (costo.concepto ?? costo.conceptoNombreAplicado ?? '').trim();
  if (nombre) return nombre;

  const clase = claseCostoLoteRegistro(costo);
  if (clase === 1) return 'Materia prima';
  if (clase === 3) return 'Ajuste';
  return 'Gasto adicional';
}

export function esMateriaPrimaRegistro(costo: CostoLoteRegistro): boolean {
  return claseCostoLoteRegistro(costo) === 1;
}

function claseCostoCalculado(
  concepto: CosteoLote['conceptos'][number],
): ClaseCostoLote {
  if (
    concepto.claseCostoLote === 1 ||
    concepto.claseCostoLote === 2 ||
    concepto.claseCostoLote === 3
  ) {
    return concepto.claseCostoLote;
  }
  return concepto.categoria === 1 ? 1 : 2;
}

export function calcularResumenCostos(
  costeo: CosteoLote | null,
  _ledger: CostosLoteLedger | null = null,
): ResumenCostosLote {
  void _ledger;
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

  const conceptos = costeo?.conceptos ?? [];
  let materiaPrima = 0;
  let gastosAdicionales = 0;
  let ajustes = 0;

  for (const concepto of conceptos) {
    const item = items.get(CATEGORIA_RESUMEN[concepto.categoria] ?? 'otros');
    if (item) {
      item.estimado += concepto.estimado;
      item.real += concepto.real;
      item.ajuste += concepto.ajuste;
      item.vigente += concepto.vigente;
      item.diferencia += concepto.diferencia;
    }

    const clase = claseCostoCalculado(concepto);
    if (clase === 1) {
      materiaPrima += concepto.vigente - concepto.ajuste;
      ajustes += concepto.ajuste;
    } else if (clase === 2) {
      gastosAdicionales += concepto.vigente - concepto.ajuste;
      ajustes += concepto.ajuste;
    } else {
      ajustes += concepto.vigente;
    }
  }

  if (conceptos.length === 0) {
    materiaPrima = costeo?.costoMateriaPrima ?? 0;
    gastosAdicionales = costeo?.costoGastosAdicionales ?? 0;
    const totalCosteo = costeo?.costoTotal ?? 0;
    ajustes = round2(totalCosteo - materiaPrima - gastosAdicionales);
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

  materiaPrima = round2(materiaPrima);
  gastosAdicionales = round2(gastosAdicionales);
  ajustes = round2(ajustes);
  const total =
    conceptos.length > 0
      ? round2(materiaPrima + gastosAdicionales + ajustes)
      : round2(costeo?.costoTotal ?? materiaPrima + gastosAdicionales + ajustes);

  return {
    items: rows,
    materiaPrima,
    gastosAdicionales,
    ajustes,
    total,
    totalEstimado,
    totalReal,
    totalAjuste,
    totalVigente: conceptos.length > 0 ? total : totalVigente,
    diferencia: round2(totalReal - totalEstimado),
  };
}

function skuKey(
  presentacionCafeId: number | null | undefined,
  tipoCafeId: number | null | undefined,
): string {
  return `${presentacionCafeId ?? 0}:${tipoCafeId ?? 0}`;
}

const CLASE_ORDEN: Record<ClaseCostoLote, number> = {
  1: 0,
  2: 1,
  3: 2,
};

export function construirFilasCostos(
  costeo: CosteoLote | null,
  ledger: CostosLoteLedger | null,
): CostoLoteFila[] {
  const registros = ledger?.costos ?? [];
  const filas =
    costeo?.conceptos.length && costeo.conceptos.length > 0
      ? costeo.conceptos.map((concepto) => {
          const clase = claseCostoCalculado(concepto);
          const nombre = concepto.conceptoNombre;
          const key = skuKey(concepto.presentacionCafeId, concepto.tipoCafeId);
          const related = registros.filter(
            (registro) =>
              claseCostoLoteRegistro(registro) === clase &&
              nombreConceptoRegistro(registro) === nombre &&
              skuKey(registro.presentacionCafeId, registro.tipoCafeId) === key,
          );

          return {
            key: `${clase}:${nombre}:${key}`,
            claseCostoLote: clase,
            conceptoCostoId: concepto.conceptoCostoId ?? null,
            conceptoCodigo: concepto.conceptoCodigo,
            conceptoNombre: nombre,
            etapa: concepto.etapa,
            categoria: concepto.categoria,
            metodoDistribucion: concepto.metodoDistribucion,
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
      : agruparRegistros(registros);

  return filas.sort((a, b) => {
    if (a.claseCostoLote !== b.claseCostoLote) {
      return CLASE_ORDEN[a.claseCostoLote] - CLASE_ORDEN[b.claseCostoLote];
    }
    if (a.etapa !== b.etapa) return a.etapa - b.etapa;
    return a.conceptoNombre.localeCompare(b.conceptoNombre);
  });
}

export function tiposCosteoFila(fila: CostoLoteFila): TipoCosteo[] {
  const tipos = new Set<TipoCosteo>();
  for (const costo of fila.filas) {
    tipos.add(costo.tipoCosteo);
  }

  if (fila.filas.length === 0) {
    if (fila.ajuste !== 0) tipos.add(3);
    if (fila.real !== 0) tipos.add(2);
    if (fila.estimado !== 0) tipos.add(1);
    if (tipos.size === 0 && fila.vigente !== 0) tipos.add(1);
  }

  return [...tipos].sort((a, b) => a - b);
}

export function tiposCosteoVisibles(
  claseCostoLote: ClaseCostoLote,
  tipos: readonly TipoCosteo[],
): TipoCosteo[] {
  if (claseCostoLote === 1) return [];
  const sinDuplicarAjuste =
    claseCostoLote === 3 ? tipos.filter((tipo) => tipo !== 3) : [...tipos];
  if (
    claseCostoLote === 2 &&
    sinDuplicarAjuste.length === 1 &&
    sinDuplicarAjuste[0] === 2
  ) {
    return [];
  }
  return sinDuplicarAjuste;
}

function agruparRegistros(registros: readonly CostoLoteRegistro[]): CostoLoteFila[] {
  const groups = new Map<string, CostoLoteRegistro[]>();
  for (const registro of registros) {
    const clase = claseCostoLoteRegistro(registro);
    const nombre = nombreConceptoRegistro(registro);
    const key = `${clase}:${nombre}:${skuKey(
      registro.presentacionCafeId,
      registro.tipoCafeId,
    )}`;
    const list = groups.get(key) ?? [];
    list.push(registro);
    groups.set(key, list);
  }

  return [...groups.entries()].map(([key, filas]) => {
    const first = filas[0];
    const clase = claseCostoLoteRegistro(first);
    const real = filas
      .filter((fila) => fila.tipoCosteo === 2 && fila.estadoCosto === 1)
      .reduce((total, fila) => total + fila.monto, 0);
    const estimado = filas
      .filter((fila) => fila.tipoCosteo === 1 && fila.estadoCosto === 1)
      .reduce((total, fila) => total + fila.monto, 0);
    const ajuste = filas
      .filter((fila) => fila.tipoCosteo === 3 && fila.estadoCosto === 1)
      .reduce((total, fila) => total + fila.monto, 0);
    const vigente = clase === 3 ? ajuste : (real !== 0 ? real : estimado) + ajuste;

    return {
      key,
      claseCostoLote: clase,
      conceptoCostoId: first.conceptoCostoId ?? null,
      conceptoCodigo: first.conceptoCodigoAplicado ?? '',
      conceptoNombre: nombreConceptoRegistro(first),
      etapa: first.etapaAplicada,
      categoria: first.categoriaAplicada,
      metodoDistribucion: 1 as const,
      presentacionCafeId: first.presentacionCafeId,
      presentacionNombre: first.presentacionNombre ?? null,
      tipoCafeId: first.tipoCafeId,
      tipoCafeNombre: first.tipoCafeNombre ?? null,
      baseCantidad: filas.find((fila) => fila.baseCantidad != null)?.baseCantidad ?? null,
      tarifaAplicada: filas.find((fila) => fila.tarifaAplicada != null)?.tarifaAplicada ?? null,
      estimado: round2(estimado),
      real: round2(real),
      ajuste: round2(ajuste),
      vigente: round2(vigente),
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
      unidadesObsequiadas: venta?.unidadesObsequiadas ?? 0,
      valorListaObsequiado: venta?.valorListaObsequiado ?? 0,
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
      unidadesObsequiadas:
        acc.unidadesObsequiadas + (row.unidadesObsequiadas ?? 0),
      valorListaObsequiado:
        acc.valorListaObsequiado + (row.valorListaObsequiado ?? 0),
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
      unidadesObsequiadas: 0,
      valorListaObsequiado: 0,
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
    valorListaObsequiado: round2(total.valorListaObsequiado),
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
      unidadesObsequiadas:
        acc.unidadesObsequiadas + (row.esObsequio ? row.cantidadPaquetes : 0),
      valorListaObsequiado:
        acc.valorListaObsequiado +
        (row.esObsequio
          ? row.cantidadPaquetes * (row.precioReferenciaUnitario ?? 0)
          : 0),
      ingresos: acc.ingresos + row.subtotal,
      costoAplicado: acc.costoAplicado + (row.costoAplicado ?? 0),
      costoAjustes: acc.costoAjustes + (row.costoAjustes ?? 0),
      costoAplicadoActualizado:
        acc.costoAplicadoActualizado +
        (row.costoAplicadoActualizado ?? row.costoAplicado ?? 0),
      costoActual: acc.costoActual + (row.costoActual ?? 0),
      comisionAsignada: acc.comisionAsignada + row.comisionAsignada,
      utilidad: acc.utilidad + (row.utilidad ?? 0),
    }),
    {
      cantidadPaquetes: 0,
      unidadesObsequiadas: 0,
      valorListaObsequiado: 0,
      ingresos: 0,
      costoAplicado: 0,
      costoAjustes: 0,
      costoAplicadoActualizado: 0,
      costoActual: 0,
      comisionAsignada: 0,
      utilidad: 0,
    },
  );

  return {
    lineas: rows.length,
    cantidadPaquetes: total.cantidadPaquetes,
    unidadesObsequiadas: total.unidadesObsequiadas,
    valorListaObsequiado: round2(total.valorListaObsequiado),
    ingresos: round2(total.ingresos),
    costoAplicado: round2(total.costoAplicado),
    costoAjustes: round2(total.costoAjustes),
    costoAplicadoActualizado: round2(total.costoAplicadoActualizado),
    costoActual: round2(total.costoActual),
    comisionAsignada: round2(total.comisionAsignada),
    utilidad: round2(total.utilidad),
    margen: porcentaje(total.utilidad, total.ingresos),
  };
}

export function esCostoEditable(
  costo: CostoLoteRegistro,
  options: { loteTieneVentas: boolean; esLoteHistorico: boolean },
): boolean {
  void options.loteTieneVentas;
  return (
    !options.esLoteHistorico &&
    costo.estadoCosto === 1 &&
    !esMateriaPrimaRegistro(costo)
  );
}

export function esCostoAnulable(
  costo: CostoLoteRegistro,
  options: { loteTieneVentas: boolean; esLoteHistorico: boolean },
): boolean {
  return esCostoEditable(costo, options);
}

export function normalizarMontoInput(value: string): string {
  const cleaned = value.replace(/[^\d.,]/g, '');
  const separatorIndex = cleaned.search(/[.,]/);
  if (separatorIndex === -1) return cleaned;

  const integerPart = cleaned.slice(0, separatorIndex);
  const separator = cleaned[separatorIndex];
  const decimalPart = cleaned
    .slice(separatorIndex + 1)
    .replace(/[.,]/g, '')
    .slice(0, 2);
  return `${integerPart}${separator}${decimalPart}`;
}

export function defaultCostoLoteValues(
  options: { editing?: CostoLoteRegistro | null } = {},
): CostoLoteFormValues {
  const editing = options.editing ?? null;

  return {
    concepto: editing
      ? (editing.concepto ?? editing.conceptoNombreAplicado ?? '')
      : '',
    monto: editing ? String(editing.monto) : '',
  };
}

export function validateCostoLoteInput(values: CostoLoteFormValues): CostoLoteFormErrors {
  const errors: CostoLoteFormErrors = {};

  if (!values.concepto.trim()) {
    errors.concepto = 'required';
  } else if (values.concepto.trim().length > 150) {
    errors.concepto = 'maxLength';
  }

  const montoText = values.monto.trim();
  if (!montoText) {
    errors.monto = 'amountRequired';
  } else {
    const monto = Number(montoText.replace(',', '.'));
    if (!Number.isFinite(monto) || monto <= 0) {
      errors.monto = 'amountInvalid';
    } else if (Math.abs(monto * 100 - Math.round(monto * 100)) > 1e-6) {
      errors.monto = 'maxDecimals';
    }
  }

  return errors;
}

export function buildCostoLotePayload(
  values: CostoLoteFormValues,
): RegistrarCostoLotePayload {
  return {
    concepto: values.concepto.trim(),
    monto: Number(values.monto.trim().replace(',', '.')),
  };
}
