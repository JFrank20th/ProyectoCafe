import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import test from 'node:test';

import { canAccessRoute, getRouteAccess } from '@/lib/auth/route-access';
import { formatCop, formatKg, formatPercent } from '@/lib/costos/format';
import {
  agruparEstimadoReal,
  calcularResumenCostos,
  calcularTotalesDistribucion,
  calcularTotalesVentas,
  conceptosSinTarifa,
  construirDistribucionPresentaciones,
  esCostoAjustable,
  esCostoAnulable,
  esCostoEditable,
  estadoCosteoColor,
  estadoCosteoKey,
  type CosteoLote,
  type CostoLoteRegistro,
  type RentabilidadLote,
  type VentaLote,
} from '@/lib/costos/lote';
import type { ConceptoCosto, TarifaConcepto } from '@/lib/costos/types';
import { COSTOS_LOTE_ROUTE } from '@/lib/routes';

function conceptoCalculado(
  overrides: Partial<CosteoLote['conceptos'][number]> &
    Pick<CosteoLote['conceptos'][number], 'conceptoCostoId' | 'conceptoNombre' | 'categoria'>,
): CosteoLote['conceptos'][number] {
  return {
    conceptoCodigo: overrides.conceptoCodigo ?? `C${overrides.conceptoCostoId}`,
    etapa: 1,
    metodoDistribucion: 1,
    estimado: 0,
    real: 0,
    ajuste: 0,
    vigente: 0,
    diferencia: 0,
    esDirecto: false,
    distribuido: true,
    ...overrides,
  };
}

const costeo: CosteoLote = {
  loteCafeId: 1,
  codigoLote: 'L-2026-001',
  fechaProduccion: '2026-12-01T00:00:00',
  estadoLote: 1,
  esLoteHistorico: false,
  estadoCosteo: 2,
  kgMateriaPrima: 80,
  kgProducidos: 67.984,
  unidadesProducidas: 196,
  rendimientoPorcentaje: 84.98,
  kgMerma: 12.016,
  costoMermaAproximado: 66688.8,
  costoMateriaPrima: 444000,
  costoMateriaPrimaPorKgProducido: 6530.95,
  costoMateriaPrimaPorKgConsumido: 5550,
  costoTotal: 826406,
  costoPorKg: 12155.56,
  costoUnitarioPromedio: 4216.36,
  costoTotalEstimado: 820000,
  costoTotalReal: 826406,
  diferenciaTotal: 6406,
  variacionTotalPorcentaje: 0.78,
  costoComercializacion: 0,
  costoNoDistribuido: 0,
  conceptos: [
    conceptoCalculado({
      conceptoCostoId: 1,
      conceptoNombre: 'Materia prima',
      categoria: 1,
      estimado: 444000,
      real: 444000,
      vigente: 444000,
      diferencia: 0,
    }),
    conceptoCalculado({
      conceptoCostoId: 2,
      conceptoNombre: 'Maquila',
      categoria: 2,
      estimado: 100000,
      real: 117976,
      vigente: 117976,
      diferencia: 17976,
    }),
    conceptoCalculado({
      conceptoCostoId: 3,
      conceptoNombre: 'Empaque',
      categoria: 3,
      estimado: 140000,
      real: 142700,
      vigente: 142700,
      diferencia: 2700,
    }),
    conceptoCalculado({
      conceptoCostoId: 4,
      conceptoNombre: 'Etiqueta',
      categoria: 4,
      estimado: 31000,
      real: 31730,
      vigente: 31730,
      diferencia: 730,
    }),
    conceptoCalculado({
      conceptoCostoId: 5,
      conceptoNombre: 'Transporte',
      categoria: 5,
      estimado: 50000,
      real: 50000,
      vigente: 50000,
      diferencia: 0,
    }),
    conceptoCalculado({
      conceptoCostoId: 6,
      conceptoNombre: 'Selección',
      categoria: 6,
      estimado: 40000,
      real: 40000,
      vigente: 40000,
      diferencia: 0,
    }),
    conceptoCalculado({
      conceptoCostoId: 7,
      conceptoNombre: 'Otros',
      categoria: 99,
      estimado: 15000,
      real: 0,
      vigente: 15000,
      diferencia: -15000,
    }),
  ],
  presentaciones: [
    {
      presentacionCafeId: 1,
      presentacionCodigo: '250',
      presentacionNombre: '250 g',
      tipoCafeId: 1,
      producidas: 123,
      vendidas: 80,
      disponibles: 43,
      kgProducidos: 30.75,
      costoDirecto: 92250,
      costoCompartido: 294896.77,
      costoTotal: 387146.77,
      costoUnitario: 3147.53,
      tipoCosteoAplicado: 2,
      costoInventario: 135343.79,
      tieneProduccion: true,
    },
    {
      presentacionCafeId: 2,
      presentacionCodigo: '454',
      presentacionNombre: '454 g',
      tipoCafeId: 1,
      producidas: 71,
      vendidas: 40,
      disponibles: 31,
      kgProducidos: 32.234,
      costoDirecto: 76680,
      costoCompartido: 309128.54,
      costoTotal: 385808.54,
      costoUnitario: 5433.92,
      tipoCosteoAplicado: 2,
      costoInventario: 168451.52,
      tieneProduccion: true,
    },
    {
      presentacionCafeId: 3,
      presentacionCodigo: '2500',
      presentacionNombre: '2.500 g',
      tipoCafeId: 1,
      producidas: 2,
      vendidas: 1,
      disponibles: 1,
      kgProducidos: 5,
      costoDirecto: 5500,
      costoCompartido: 47950.69,
      costoTotal: 53450.69,
      costoUnitario: 26725.35,
      tipoCosteoAplicado: 2,
      costoInventario: 26725.35,
      tieneProduccion: true,
    },
  ],
  advertencias: [],
};

const rentabilidad: RentabilidadLote = {
  loteCafeId: 1,
  codigoLote: 'L-2026-001',
  fechaProduccion: '2026-12-01T00:00:00',
  estadoLote: 1,
  esLoteHistorico: false,
  estadoCosteo: 3,
  ingresos: 1425000,
  costoVendido: 495884.55,
  utilidadBruta: 929115.45,
  comisionAsignada: 71250,
  gastosComercializacion: 0,
  utilidadNeta: 857865.45,
  margenBruto: 65.2,
  margenNeto: 60.2,
  costoProduccionLote: 826406,
  costoInventarioDisponible: 330520.66,
  utilidadProyectada: 1188386.11,
  unidadesProducidas: 196,
  unidadesVendidas: 121,
  unidadesDisponibles: 75,
  kgProducidos: 67.984,
  costoPorKg: 12155.56,
  lineasVenta: 3,
  lineasConCosto: 3,
  coberturaPorcentaje: 100,
  presentaciones: [
    {
      presentacionCafeId: 1,
      presentacionCodigo: '250',
      presentacionNombre: '250 g',
      tipoCafeId: 1,
      producidas: 123,
      vendidas: 80,
      disponibles: 43,
      kgProducidos: 30.75,
      costoUnitario: 3147.53,
      costoVendido: 251802.4,
      costoInventario: 135343.79,
      ingresos: 720000,
      precioPromedio: 9000,
      comisionAsignada: 36000,
      utilidadBruta: 468197.6,
      utilidadNeta: 432197.6,
      margenBruto: 65.03,
      margenNeto: 60.03,
    },
    {
      presentacionCafeId: 2,
      presentacionCodigo: '454',
      presentacionNombre: '454 g',
      tipoCafeId: 1,
      producidas: 71,
      vendidas: 40,
      disponibles: 31,
      kgProducidos: 32.234,
      costoUnitario: 5433.92,
      costoVendido: 217356.8,
      costoInventario: 168451.52,
      ingresos: 640000,
      precioPromedio: 16000,
      comisionAsignada: 32000,
      utilidadBruta: 422643.2,
      utilidadNeta: 390643.2,
      margenBruto: 66.04,
      margenNeto: 61.04,
    },
    {
      presentacionCafeId: 3,
      presentacionCodigo: '2500',
      presentacionNombre: '2.500 g',
      tipoCafeId: 1,
      producidas: 2,
      vendidas: 1,
      disponibles: 1,
      kgProducidos: 5,
      costoUnitario: 26725.35,
      costoVendido: 26725.35,
      costoInventario: 26725.35,
      ingresos: 65000,
      precioPromedio: 65000,
      comisionAsignada: 3250,
      utilidadBruta: 38274.65,
      utilidadNeta: 35024.65,
      margenBruto: 58.88,
      margenNeto: 53.88,
    },
  ],
  ventas: [],
  pareto: [],
  variacionEstimadoReal: [],
  advertencias: [],
};

function venta(
  overrides: Partial<VentaLote> &
    Pick<VentaLote, 'ventaDetalleId' | 'cantidadPaquetes' | 'subtotal' | 'costoAplicado'>,
): VentaLote {
  return {
    ventaId: 1,
    numeroVenta: 1,
    fechaVenta: '2026-12-02T00:00:00',
    presentacionCafeId: 1,
    presentacionCodigo: '250',
    presentacionNombre: '250 g',
    tipoCafeId: 1,
    tipoCafeCodigo: 'T1',
    tipoCafeNombre: 'Tostado',
    precioUnitario: 9000,
    comisionAsignada: 0,
    tieneCosto: true,
    ...overrides,
  };
}

const ventas: VentaLote[] = [
  venta({
    ventaDetalleId: 1,
    cantidadPaquetes: 80,
    subtotal: 720000,
    costoAplicado: 251802.4,
    comisionAsignada: 36000,
    utilidad: 468197.6,
    margen: 65.03,
  }),
  venta({
    ventaDetalleId: 2,
    presentacionCafeId: 2,
    presentacionNombre: '454 g',
    cantidadPaquetes: 40,
    subtotal: 640000,
    precioUnitario: 16000,
    costoAplicado: 217356.8,
    comisionAsignada: 32000,
    utilidad: 422643.2,
    margen: 66.04,
  }),
  venta({
    ventaDetalleId: 3,
    presentacionCafeId: 3,
    presentacionNombre: '2.500 g',
    cantidadPaquetes: 1,
    subtotal: 65000,
    precioUnitario: 65000,
    costoAplicado: 26725.35,
    comisionAsignada: 3250,
    utilidad: 38274.65,
    margen: 58.88,
  }),
];

const costoRow: CostoLoteRegistro = {
  costoLoteId: 10,
  loteCafeId: 1,
  conceptoCostoId: 2,
  conceptoCodigoAplicado: 'MAQUILA_TOSTION',
  conceptoNombreAplicado: 'Tostión',
  etapaAplicada: 1,
  categoriaAplicada: 2,
  tipoCosteo: 1,
  origenCosto: 2,
  porcentajeDesperdicioAplicado: 0,
  monto: 100000,
  fechaCosto: '2026-12-01T00:00:00',
  estadoCosto: 1,
  creadoEn: '2026-12-01T00:00:00',
};

function readMessages(locale: string): Record<string, Record<string, string>> {
  return JSON.parse(
    readFileSync(join(process.cwd(), 'messages', `${locale}.json`), 'utf8'),
  ) as Record<string, Record<string, string>>;
}

test('cost summary totals match the validation example', () => {
  const resumen = calcularResumenCostos(costeo);

  assert.equal(resumen.totalEstimado, 820000);
  assert.equal(resumen.totalReal, 826406);
  assert.equal(resumen.totalVigente, 841406);
  assert.equal(resumen.diferencia, 6406);
  assert.equal(
    resumen.items.find((item) => item.categoria === 'materiaPrima')?.real,
    444000,
  );
  assert.equal(
    resumen.items.find((item) => item.categoria === 'maquila')?.diferencia,
    17976,
  );
});

test('presentation distribution merges costing and profitability totals', () => {
  const filas = construirDistribucionPresentaciones(costeo, rentabilidad);
  const total = calcularTotalesDistribucion(filas);

  assert.equal(filas.length, 3);
  assert.equal(total.producidas, 196);
  assert.equal(total.vendidas, 121);
  assert.equal(total.disponibles, 75);
  assert.equal(total.kgProducidos, 67.984);
  assert.equal(total.costoDirecto, 174430);
  assert.equal(total.costoCompartido, 651976);
  assert.equal(total.costoTotal, 826406);
  assert.equal(total.ingresos, 1425000);
  assert.equal(total.costoVendido, 495884.55);
  assert.equal(total.comisionAsignada, 71250);
  assert.equal(total.utilidad, 857865.45);
  assert.equal(total.margen, 60.2);

  const first = filas.find((fila) => fila.presentacionCafeId === 1);
  assert.equal(first?.costoDirecto, 92250);
  assert.equal(first?.costoCompartido, 294896.77);
  assert.equal(first?.costoUnitario, 3147.53);
  assert.equal(first?.precioPromedio, 9000);
});

test('sales totals add cost, commission and margin from the frozen snapshot', () => {
  const total = calcularTotalesVentas(ventas);

  assert.equal(total.lineas, 3);
  assert.equal(total.cantidadPaquetes, 121);
  assert.equal(total.ingresos, 1425000);
  assert.equal(total.costoAplicado, 495884.55);
  assert.equal(total.comisionAsignada, 71250);
  assert.equal(total.utilidad, 929115.45);
  assert.equal(total.margen, 65.2);
});

test('estimated vs actual groups by concept and flags the threshold', () => {
  const resumen = agruparEstimadoReal(costeo, 10);

  assert.equal(resumen.totalEstimado, 820000);
  assert.equal(resumen.totalReal, 826406);
  assert.equal(resumen.totalDiferencia, 6406);
  assert.equal(resumen.totalVariacionPorcentaje, 0.78);

  const maquila = resumen.filas.find((fila) => fila.conceptoCostoId === 2);
  assert.equal(maquila?.diferencia, 17976);
  assert.equal(maquila?.variacionPorcentaje, 17.98);
  assert.equal(maquila?.superaUmbral, true);
});

test('costing states map to labels, colors and historical constraints', () => {
  assert.equal(estadoCosteoKey(1), 'costingStateSinCosteo');
  assert.equal(estadoCosteoKey(2), 'costingStateEstimado');
  assert.equal(estadoCosteoKey(3), 'costingStateReal');
  assert.equal(estadoCosteoKey(4), 'costingStateConciliado');
  assert.equal(estadoCosteoColor(4), 'success');

  assert.equal(
    esCostoEditable(costoRow, { loteTieneVentas: false, esLoteHistorico: false }),
    true,
  );
  assert.equal(
    esCostoEditable(costoRow, { loteTieneVentas: true, esLoteHistorico: false }),
    false,
  );
  assert.equal(
    esCostoAnulable(costoRow, { loteTieneVentas: true, esLoteHistorico: false }),
    false,
  );
  assert.equal(
    esCostoAjustable(costoRow, { loteTieneVentas: true, esLoteHistorico: false }),
    true,
  );
  assert.equal(
    esCostoAjustable(costoRow, { loteTieneVentas: true, esLoteHistorico: true }),
    false,
  );
});

test('cost formatting uses COP, kilograms and percentages', () => {
  assert.match(formatCop('es', 826406), /826\.?406,00/);
  assert.equal(formatKg('es', 67.984), '67,984 kg');
  assert.equal(formatPercent('es', 84.98), '84,98 %');
});

test('cost lot route allows lot or profitability read permission', () => {
  const path = `${COSTOS_LOTE_ROUTE}/42`;
  const access = getRouteAccess(path);

  assert.deepEqual(
    access,
    {
      access: 'protected',
      permission: 'perm:Costos.Lotes:Ver',
      permissions: ['perm:Costos.Lotes:Ver', 'perm:Costos.Rentabilidad:Ver'],
    },
  );
  assert.equal(canAccessRoute(['perm:Costos.Lotes:Ver'], path), true);
  assert.equal(canAccessRoute(['perm:Costos.Rentabilidad:Ver'], path), true);
  assert.equal(canAccessRoute(['perm:Costos.Conceptos:Ver'], path), false);
});

test('missing rates are detected against the production date', () => {
  const baseConcept: ConceptoCosto = {
    conceptoCostoId: 2,
    codigo: 'MAQUILA_TOSTION',
    nombre: 'Tostión',
    etapa: 1,
    categoria: 2,
    baseCalculo: 3,
    metodoDistribucion: 1,
    requierePresentacion: false,
    generaEstimadoAutomatico: true,
    esSistema: false,
    estado: 1,
    orden: 1,
    creadoEn: '2026-01-01T00:00:00',
  };
  const tarifa: TarifaConcepto = {
    tarifaConceptoId: 1,
    conceptoCostoId: 2,
    conceptoCodigo: 'MAQUILA_TOSTION',
    conceptoNombre: 'Tostión',
    valor: 1500,
    porcentajeDesperdicio: 0,
    vigenteDesde: '2026-01-01',
    estado: 1,
    creadoEn: '2026-01-01T00:00:00',
  };

  assert.equal(conceptosSinTarifa([baseConcept], [tarifa], '2026-12-01').length, 0);
  assert.equal(
    conceptosSinTarifa([baseConcept], [tarifa], '2025-12-31').length,
    1,
  );
  assert.equal(
    conceptosSinTarifa([baseConcept], [], '2026-12-01').length,
    1,
  );
});

test('cost lot translations exist in the four languages with the same keys', () => {
  const reference = readMessages('es').costos;
  const referenceKeys = Object.keys(reference).sort();

  for (const locale of ['en', 'pt', 'fr']) {
    const messages = readMessages(locale);
    assert.deepEqual(
      Object.keys(messages.costos).sort(),
      referenceKeys,
      `costos keys differ in ${locale}.json`,
    );
    assert.ok(messages.inventory.costEstimateNote, `inventory.costEstimateNote missing in ${locale}`);
    assert.ok(messages.inventory.openCostSheet, `inventory.openCostSheet missing in ${locale}`);
  }

  for (const key of [
    'loteSheetTitle',
    'registerCost',
    'adjustCost',
    'distributionTitle',
    'salesTitle',
    'estimateVsActualTitle',
    'historicalLoteTitle',
    'missingTariffTitle',
    'costingStateSinCosteo',
    'costingStateConciliado',
  ]) {
    assert.ok(reference[key], `missing costos.${key} in es.json`);
  }
});
