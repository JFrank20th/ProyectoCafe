import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import test from 'node:test';

import { canAccessRoute, getRouteAccess } from '@/lib/auth/route-access';
import { getConceptosSugeridos } from '@/lib/costos/api';
import { formatCop, formatKg, formatPercent } from '@/lib/costos/format';
import {
  buildCostoLotePayload,
  calcularResumenCostos,
  calcularTotalesDistribucion,
  calcularTotalesVentas,
  construirDistribucionPresentaciones,
  construirFilasCostos,
  defaultCostoLoteValues,
  esCostoAnulable,
  esCostoEditable,
  estadoCosteoColor,
  estadoCosteoKey,
  estadosCosteoDisponibles,
  normalizarMontoInput,
  tiposCosteoFila,
  tiposCosteoVisibles,
  validateCostoLoteInput,
  type CosteoLote,
  type CostoLoteFormValues,
  type CostoLoteRegistro,
  type CostosLoteLedger,
  type RentabilidadLote,
  type VentaLote,
} from '@/lib/costos/lote';
import { COSTOS_LOTE_ROUTE } from '@/lib/routes';

function conceptoCalculado(
  overrides: Partial<CosteoLote['conceptos'][number]> & {
    conceptoCodigo: string;
    conceptoNombre: string;
    categoria: CosteoLote['conceptos'][number]['categoria'];
    claseCostoLote: CosteoLote['conceptos'][number]['claseCostoLote'];
  },
): CosteoLote['conceptos'][number] {
  return {
    conceptoCostoId: null,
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
  estadoCosteo: 3,
  kgMateriaPrima: 80,
  kgProducidos: 67.984,
  unidadesProducidas: 196,
  rendimientoPorcentaje: 84.98,
  kgMerma: 12.016,
  costoMermaAproximado: 66688.8,
  costoMateriaPrima: 444000,
  costoGastosAdicionales: 382406,
  costoMateriaPrimaPorKgProducido: 6530.95,
  costoMateriaPrimaPorKgConsumido: 5550,
  costoTotal: 826406,
  costoPorKg: 12155.56,
  costoUnitarioPromedio: 4216.36,
  costoTotalEstimado: 0,
  costoTotalReal: 826406,
  diferenciaTotal: 0,
  variacionTotalPorcentaje: 0,
  costoComercializacion: 0,
  costoNoDistribuido: 0,
  conceptos: [
    conceptoCalculado({
      claseCostoLote: 1,
      conceptoNombre: 'Materia prima',
      conceptoCodigo: 'MATERIA_PRIMA',
      categoria: 1,
      real: 444000,
      vigente: 444000,
    }),
    conceptoCalculado({
      claseCostoLote: 2,
      conceptoNombre: 'Maquila',
      conceptoCodigo: '',
      categoria: 99,
      real: 117976,
      vigente: 117976,
    }),
    conceptoCalculado({
      claseCostoLote: 2,
      conceptoNombre: 'Empaque',
      conceptoCodigo: '',
      categoria: 99,
      real: 142700,
      vigente: 142700,
    }),
    conceptoCalculado({
      claseCostoLote: 2,
      conceptoNombre: 'Etiqueta',
      conceptoCodigo: '',
      categoria: 99,
      real: 31730,
      vigente: 31730,
    }),
    conceptoCalculado({
      claseCostoLote: 2,
      conceptoNombre: 'Transporte',
      conceptoCodigo: '',
      categoria: 99,
      real: 50000,
      vigente: 50000,
    }),
    conceptoCalculado({
      claseCostoLote: 2,
      conceptoNombre: 'Selección',
      conceptoCodigo: '',
      categoria: 99,
      real: 40000,
      vigente: 40000,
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
  claseCostoLote: 2,
  concepto: 'Maquila',
  conceptoCostoId: null,
  conceptoCodigoAplicado: '',
  conceptoNombreAplicado: 'Maquila',
  etapaAplicada: 1,
  categoriaAplicada: 99,
  tipoCosteo: 2,
  origenCosto: 3,
  porcentajeDesperdicioAplicado: 0,
  monto: 117976,
  fechaCosto: '2026-12-01T00:00:00',
  estadoCosto: 1,
  creadoEn: '2026-12-01T00:00:00',
};

const materiaPrimaRow: CostoLoteRegistro = {
  costoLoteId: 9,
  loteCafeId: 1,
  claseCostoLote: 1,
  concepto: 'Materia prima',
  conceptoCostoId: null,
  conceptoCodigoAplicado: 'MATERIA_PRIMA',
  conceptoNombreAplicado: 'Materia prima',
  etapaAplicada: 1,
  categoriaAplicada: 1,
  tipoCosteo: 2,
  origenCosto: 1,
  porcentajeDesperdicioAplicado: 0,
  baseCantidad: 80,
  tarifaAplicada: 5550,
  monto: 444000,
  fechaCosto: '2026-12-01T00:00:00',
  estadoCosto: 1,
  creadoEn: '2026-12-01T00:00:00',
};

function readMessages(locale: string): Record<string, Record<string, string>> {
  return JSON.parse(
    readFileSync(join(process.cwd(), 'messages', `${locale}.json`), 'utf8'),
  ) as Record<string, Record<string, string>>;
}

test('cost rows keep raw material blocked and group additional expenses by class', () => {
  const ledger: CostosLoteLedger = {
    loteCafeId: 1,
    codigoLote: 'L-2026-001',
    fechaProduccion: '2026-12-01T00:00:00',
    loteTieneVentas: false,
    totalEstimado: 0,
    totalReal: 501976,
    totalAjustes: 0,
    costos: [materiaPrimaRow, costoRow],
  };
  const filas = construirFilasCostos(costeo, ledger);
  const materia = filas.find((fila) => fila.claseCostoLote === 1);
  const maquila = filas.find(
    (fila) => fila.claseCostoLote === 2 && fila.conceptoNombre === 'Maquila',
  );

  assert.equal(filas.length, 6);
  assert.equal(materia?.conceptoNombre, 'Materia prima');
  assert.equal(materia?.filas[0].costoLoteId, materiaPrimaRow.costoLoteId);
  assert.equal(maquila?.filas[0].costoLoteId, costoRow.costoLoteId);
  assert.deepEqual(tiposCosteoFila(maquila!), [2]);
  assert.deepEqual(tiposCosteoVisibles(2, [2]), []);
  assert.deepEqual(tiposCosteoVisibles(1, [2]), []);
  assert.deepEqual(tiposCosteoVisibles(3, [3]), []);
  assert.deepEqual(tiposCosteoVisibles(2, [1]), [1]);
  assert.deepEqual(tiposCosteoVisibles(2, [1, 2]), [1, 2]);

  const soloLedger = construirFilasCostos(null, ledger);
  const materiaLedger = soloLedger.find((fila) => fila.claseCostoLote === 1);
  const maquilaLedger = soloLedger.find(
    (fila) => fila.claseCostoLote === 2 && fila.conceptoNombre === 'Maquila',
  );
  assert.equal(materiaLedger?.vigente, 444000);
  assert.equal(maquilaLedger?.vigente, 117976);
});

test('cost summary adds raw material, additional expenses and adjustments', () => {
  const resumen = calcularResumenCostos(costeo);

  assert.equal(resumen.materiaPrima, 444000);
  assert.equal(resumen.gastosAdicionales, 382406);
  assert.equal(resumen.ajustes, 0);
  assert.equal(resumen.total, 826406);
  assert.equal(resumen.totalVigente, 826406);

  const conAjuste: CosteoLote = {
    ...costeo,
    conceptos: [
      ...costeo.conceptos,
      conceptoCalculado({
        claseCostoLote: 3,
        conceptoNombre: 'Maquila',
        conceptoCodigo: '',
        categoria: 99,
        ajuste: -1000,
        vigente: -1000,
      }),
    ],
  };
  const resumenAjustado = calcularResumenCostos(conAjuste);

  assert.equal(resumenAjustado.materiaPrima, 444000);
  assert.equal(resumenAjustado.gastosAdicionales, 382406);
  assert.equal(resumenAjustado.ajustes, -1000);
  assert.equal(resumenAjustado.total, 825406);
  assert.equal(
    resumenAjustado.total,
    resumenAjustado.materiaPrima +
      resumenAjustado.gastosAdicionales +
      resumenAjustado.ajustes,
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
  assert.equal(first?.costoTotal, 387146.77);
  assert.equal(first?.costoUnitario, 3147.53);
  assert.equal(first?.precioPromedio, 9000);
});

test('sales totals add cost, commission and margin from the frozen snapshot', () => {
  const total = calcularTotalesVentas(ventas);

  assert.equal(total.lineas, 3);
  assert.equal(total.cantidadPaquetes, 121);
  assert.equal(total.ingresos, 1425000);
  assert.equal(total.costoAplicado, 495884.55);
  assert.equal(total.costoAjustes, 0);
  assert.equal(total.costoAplicadoActualizado, 495884.55);
  assert.equal(total.comisionAsignada, 71250);
  assert.equal(total.utilidad, 929115.45);
  assert.equal(total.margen, 65.2);

  const conAjuste = calcularTotalesVentas([
    { ...ventas[0], costoAjustes: 1200, costoAplicadoActualizado: 253002.4 },
  ]);
  assert.equal(conAjuste.costoAplicado, 251802.4);
  assert.equal(conAjuste.costoAjustes, 1200);
  assert.equal(conAjuste.costoAplicadoActualizado, 253002.4);
});

test('gift lines add gifted units and list value without counting as sold revenue', () => {
  const total = calcularTotalesVentas([
    ...ventas,
    venta({
      ventaDetalleId: 4,
      cantidadPaquetes: 2,
      precioUnitario: 0,
      subtotal: 0,
      esObsequio: true,
      motivoObsequio: 'Degustación en tienda',
      precioReferenciaUnitario: 9000,
      costoAplicado: 6295.06,
      costoAplicadoActualizado: 6295.06,
      utilidad: -6295.06,
      margen: null,
    }),
  ]);

  assert.equal(total.cantidadPaquetes, 123);
  assert.equal(total.unidadesObsequiadas, 2);
  assert.equal(total.valorListaObsequiado, 18000);
  assert.equal(total.ingresos, 1425000);
});

test('costing states map to labels, colors and historical constraints', () => {
  assert.equal(estadoCosteoKey(1), 'costingStateSinCosteo');
  assert.equal(estadoCosteoKey(2), 'costingStateEstimado');
  assert.equal(estadoCosteoKey(3), 'costingStateReal');
  assert.equal(estadoCosteoKey(4), 'costingStateConciliado');
  assert.equal(estadoCosteoColor(4), 'success');
  assert.deepEqual(estadosCosteoDisponibles([3, 1, 3]), [1, 3]);
  assert.deepEqual(estadosCosteoDisponibles([3]), [3]);
  assert.deepEqual(estadosCosteoDisponibles([]), []);

  const ajusteRow: CostoLoteRegistro = {
    ...costoRow,
    costoLoteId: 11,
    claseCostoLote: 3,
    tipoCosteo: 3,
    origenCosto: 4,
    monto: -500,
  };

  assert.equal(
    esCostoEditable(costoRow, { loteTieneVentas: false, esLoteHistorico: false }),
    true,
  );
  assert.equal(
    esCostoEditable(costoRow, { loteTieneVentas: true, esLoteHistorico: false }),
    true,
  );
  assert.equal(
    esCostoAnulable(costoRow, { loteTieneVentas: true, esLoteHistorico: false }),
    true,
  );
  assert.equal(
    esCostoEditable(costoRow, { loteTieneVentas: true, esLoteHistorico: true }),
    false,
  );
  assert.equal(
    esCostoAnulable(costoRow, { loteTieneVentas: true, esLoteHistorico: true }),
    false,
  );
  assert.equal(
    esCostoEditable(materiaPrimaRow, { loteTieneVentas: false, esLoteHistorico: false }),
    false,
  );
  assert.equal(
    esCostoAnulable(materiaPrimaRow, { loteTieneVentas: false, esLoteHistorico: false }),
    false,
  );
  assert.equal(
    esCostoEditable(ajusteRow, { loteTieneVentas: false, esLoteHistorico: false }),
    true,
  );
  assert.equal(
    esCostoEditable(ajusteRow, { loteTieneVentas: true, esLoteHistorico: false }),
    true,
  );
  assert.equal(
    esCostoAnulable(ajusteRow, { loteTieneVentas: true, esLoteHistorico: false }),
    true,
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
  assert.equal(canAccessRoute(['perm:Ventas.Comisiones:Ver'], path), false);
});

test('getConceptosSugeridos fetches suggestions from the API', async () => {
  const originalFetch = globalThis.fetch;
  const originalWindow = (globalThis as { window?: unknown }).window;
  const originalDocument = (globalThis as { document?: unknown }).document;
  let calledUrl = '';
  try {
    (globalThis as { window?: unknown }).window = {
      __RUNTIME_ENV__: { API_URL: 'https://api.test/' },
      location: { pathname: '/costos', search: '' },
    };
    (globalThis as { document?: unknown }).document = { cookie: '' };
    globalThis.fetch = async (input) => {
      calledUrl = String(input);
      return new Response(JSON.stringify(['Trilla', 'Tostión']), {
        status: 200,
        headers: { 'content-type': 'application/json' },
      });
    };

    const result = await getConceptosSugeridos();
    assert.deepEqual(result, ['Trilla', 'Tostión']);
    assert.equal(calledUrl, '/api/backend/api/v1/costos/conceptos-sugeridos');
  } finally {
    globalThis.fetch = originalFetch;
    (globalThis as { window?: unknown }).window = originalWindow;
    (globalThis as { document?: unknown }).document = originalDocument;
  }
});

test('cost lot sheet uses suggestions and omits configuration, tariffs and estimates', () => {
  const pageSource = readFileSync(
    join(process.cwd(), 'src', 'app', 'costos', 'lotes', '[id]', 'page.tsx'),
    'utf8',
  );

  assert.match(pageSource, /getConceptosSugeridos/);
  assert.match(pageSource, /sugerencias=\{sugerencias\}/);
  assert.match(pageSource, /salesAdjustmentsNotice/);
  assert.match(pageSource, /const canRegister = canCreate && !esLoteHistorico;/);
  assert.doesNotMatch(
    pageSource,
    /const canRegister = canCreate && !esLoteHistorico && !loteTieneVentas;/,
  );
  assert.match(pageSource, /registerPostSaleExpense/);
  assert.match(pageSource, /postSale=\{loteTieneVentas\}/);
  assert.match(pageSource, /moreIndicatorsTitle/);
  assert.match(pageSource, /defaultExpanded=\{false\}/);
  assert.match(pageSource, /<Accordion/);
  assert.match(pageSource, /TablaCostosLote/);
  assert.match(pageSource, /TablaDistribucionPresentacion/);
  assert.match(pageSource, /TablaVentasLote/);
  assert.match(pageSource, /ResumenCostosLote/);
  assert.match(pageSource, /AlertasLote/);
  assert.match(pageSource, /adjustmentsTitle/);
  assert.match(pageSource, /netProfit/);
  assert.match(pageSource, /netMargin/);

  assert.doesNotMatch(pageSource, /getConceptos\(/);
  assert.doesNotMatch(pageSource, /getAllTarifas/);
  assert.doesNotMatch(pageSource, /getParametros/);
  assert.doesNotMatch(pageSource, /completarCostosAutomaticos/);
  assert.doesNotMatch(pageSource, /PanelEstimadoReal/);
  assert.doesNotMatch(pageSource, /agruparEstimadoReal/);
  assert.doesNotMatch(pageSource, /completeAutomatically/);
  assert.doesNotMatch(pageSource, /advancedAnalysisTitle/);
  assert.doesNotMatch(
    pageSource,
    /AjusteCostoDialog|openAdjust|canAdjust|onAdjust|adjustmentSaved/,
  );
  assert.equal(
    existsSync(
      join(process.cwd(), 'src', 'components', 'costos', 'dialogo-ajuste-costo.tsx'),
    ),
    false,
  );
});

test('cost table shows automatic raw material, expenses, adjustments and total', () => {
  const tableSource = readFileSync(
    join(process.cwd(), 'src', 'components', 'costos', 'tabla-costos-lote.tsx'),
    'utf8',
  );

  assert.match(tableSource, /claseCostoLote/);
  assert.match(tableSource, /rawMaterialAutomatic/);
  assert.match(tableSource, /rawMaterialAutomaticHint/);
  assert.match(tableSource, /additionalExpense/);
  assert.match(tableSource, /costTotalLot/);
  assert.match(tableSource, /currentAmount/);
  assert.match(tableSource, /formatCostDate/);
  assert.match(tableSource, /esCostoEditable/);
  assert.match(tableSource, /esCostoAnulable/);
  assert.doesNotMatch(
    tableSource,
    /esCostoAjustable|adjustCost|onAdjust|canAdjust/,
  );
  assert.doesNotMatch(tableSource, /ExpandMoreIcon|ExpandLessIcon/);
  assert.doesNotMatch(tableSource, /Collapse|Tooltip|IconButton/);
  assert.doesNotMatch(tableSource, /rowDetail|hideRowDetail|relatedRows/);
  assert.doesNotMatch(tableSource, /<TextField/);
  assert.doesNotMatch(tableSource, /costProvider/);
  assert.doesNotMatch(tableSource, /costReference/);
  assert.doesNotMatch(tableSource, /costObservation/);
});

test('sale lot table shows updated applied cost and traceable adjustments', () => {
  const source = readFileSync(
    join(process.cwd(), 'src', 'components', 'costos', 'tabla-ventas-lote.tsx'),
    'utf8',
  );

  assert.match(source, /costoAplicadoActualizado/);
  assert.match(source, /costoAjustes/);
  assert.match(source, /costAdjustments/);
  assert.match(source, /total\.costoAplicadoActualizado/);
});

test('cost summary lists raw material, additional expenses, adjustments and total', () => {
  const summarySource = readFileSync(
    join(process.cwd(), 'src', 'components', 'costos', 'resumen-costos-lote.tsx'),
    'utf8',
  );

  assert.match(summarySource, /materiaPrima/);
  assert.match(summarySource, /gastosAdicionales/);
  assert.match(summarySource, /resumen\.ajustes/);
  assert.match(summarySource, /resumen\.total/);
  assert.match(summarySource, /rawMaterialAutomatic/);
  assert.match(summarySource, /additionalExpenses/);
  assert.match(summarySource, /costTotalLot/);
});

test('lot alerts show only operational warnings without collapsed notices', () => {
  const alertsSource = readFileSync(
    join(process.cwd(), 'src', 'components', 'costos', 'alertas-lote.tsx'),
    'utf8',
  );

  assert.doesNotMatch(alertsSource, /Accordion/);
  assert.doesNotMatch(alertsSource, /defaultExpanded/);
  assert.doesNotMatch(alertsSource, /moreAlertsTitle/);
  assert.doesNotMatch(alertsSource, /historicalLoteTitle|firstSaleAdjustmentInfo|noFirstSaleEditInfo/);
  assert.doesNotMatch(alertsSource, /noCostsHint/);
  assert.match(alertsSource, /salesWithoutCost/);
  assert.match(alertsSource, /lotWarningsTitle/);
  assert.doesNotMatch(alertsSource, /missingTariff/);
  assert.doesNotMatch(alertsSource, /marginBelowTarget/);
});

test('cost defaults keep only concept and total amount, preloading edits', () => {
  const defaults = defaultCostoLoteValues();

  assert.equal(defaults.concepto, '');
  assert.equal(defaults.monto, '');

  const values = defaultCostoLoteValues({
    editing: {
      ...costoRow,
      concepto: 'Tostión',
      monto: 12500.5,
    },
  });

  assert.equal(values.concepto, 'Tostión');
  assert.equal(values.monto, '12500.5');
});

test('cost validation and payload use concept and total amount with two decimals', () => {
  const base: CostoLoteFormValues = { concepto: ' Maquila ', monto: '12500,50' };

  assert.deepEqual(validateCostoLoteInput(base), {});
  assert.deepEqual(buildCostoLotePayload(base), {
    concepto: 'Maquila',
    monto: 12500.5,
  });

  assert.deepEqual(validateCostoLoteInput({ concepto: '', monto: '' }), {
    concepto: 'required',
    monto: 'amountRequired',
  });
  assert.equal(
    validateCostoLoteInput({ concepto: 'x'.repeat(151), monto: '10' }).concepto,
    'maxLength',
  );
  assert.equal(
    validateCostoLoteInput({ concepto: 'Maquila', monto: 'abc' }).monto,
    'amountInvalid',
  );
  assert.equal(
    validateCostoLoteInput({ concepto: 'Maquila', monto: '-1' }).monto,
    'amountInvalid',
  );
  assert.equal(
    validateCostoLoteInput({ concepto: 'Maquila', monto: '0' }).monto,
    'amountInvalid',
  );
  assert.equal(
    validateCostoLoteInput({ concepto: 'Maquila', monto: '10,123' }).monto,
    'maxDecimals',
  );
});

test('amount input keeps at most two decimal digits', () => {
  assert.equal(normalizarMontoInput('12500,505'), '12500,50');
  assert.equal(normalizarMontoInput('12500.5'), '12500.5');
  assert.equal(normalizarMontoInput('abc12.345,67'), '12.34');
  assert.equal(normalizarMontoInput('1000'), '1000');
});

test('cost dialog has only concept autocomplete and total amount fields', () => {
  const costDialogSource = readFileSync(
    join(process.cwd(), 'src', 'components', 'costos', 'dialogo-costo-lote.tsx'),
    'utf8',
  );
  assert.match(costDialogSource, /Autocomplete/);
  assert.match(costDialogSource, /freeSolo/);
  assert.match(costDialogSource, /sugerencias/);
  assert.match(costDialogSource, /normalizarMontoInput/);
  assert.match(costDialogSource, /registrarCostoLote/);
  assert.match(costDialogSource, /actualizarCostoLote/);
  assert.match(costDialogSource, /postSale/);
  assert.match(costDialogSource, /postSaleCostDialogTitle/);
  assert.match(costDialogSource, /postSaleCostDialogSubtitle/);
  assert.match(costDialogSource, /registerPostSaleExpense/);
  assert.doesNotMatch(costDialogSource, /<Accordion/);
  assert.doesNotMatch(costDialogSource, /advancedOptions/);
  assert.doesNotMatch(costDialogSource, /costEstimateSwitch/);
  assert.doesNotMatch(costDialogSource, /costPresentation/);
  assert.doesNotMatch(costDialogSource, /costCoffeeType/);
  assert.doesNotMatch(costDialogSource, /costRate/);
  assert.doesNotMatch(costDialogSource, /costProvider/);
  assert.doesNotMatch(costDialogSource, /costReference/);
  assert.doesNotMatch(costDialogSource, /costObservation/);
  assert.doesNotMatch(costDialogSource, /tarifaConceptoId/);
  assert.doesNotMatch(costDialogSource, /presentacionCafeId/);
  assert.doesNotMatch(costDialogSource, /tipoCafeId/);
});

test('create lot dialog and cost screens no longer show obsolete cost messages', () => {
  const createLoteSource = readFileSync(
    join(process.cwd(), 'src', 'components', 'inventario', 'create-lote-dialog.tsx'),
    'utf8',
  );
  assert.doesNotMatch(createLoteSource, /costEstimateNote/);
  assert.doesNotMatch(createLoteSource, /costos estimados con las tarifas vigentes/);

  const costScreens = [
    ['src', 'components', 'costos', 'resumen-rentabilidad-panel.tsx'],
    ['src', 'components', 'costos', 'alertas-lote.tsx'],
    ['src', 'app', 'costos', 'lotes', '[id]', 'page.tsx'],
  ];
  for (const path of costScreens) {
    const source = readFileSync(join(process.cwd(), ...path), 'utf8');
    assert.doesNotMatch(source, /No hay parámetros de costeo configurados/);
    assert.doesNotMatch(source, /se usaron valores por defecto/);
  }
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
    assert.ok(messages.inventory.openCostSheet, `inventory.openCostSheet missing in ${locale}`);
  }

  for (const locale of ['es', 'en', 'pt', 'fr']) {
    assert.equal(
      readMessages(locale).inventory.costEstimateNote,
      undefined,
      `inventory.costEstimateNote should be removed in ${locale}.json`,
    );
    for (const removedKey of [
      'adjustCost',
      'errorSavingAjuste',
      'adjustmentDialogTitle',
      'adjustmentDialogSubtitle',
      'adjustmentAmountLabel',
      'adjustmentMotiveLabel',
      'saveAdjustment',
      'adjustmentSaved',
      'costDate',
      'costProvider',
      'costReference',
      'advancedOptions',
    ]) {
      assert.equal(
        readMessages(locale).costos[removedKey],
        undefined,
        `costos.${removedKey} should be removed in ${locale}.json`,
      );
    }
  }

  for (const key of [
    'loteSheetTitle',
    'registerCost',
    'registerPostSaleExpense',
    'distributionTitle',
    'distributionSubtitle',
    'assignedCost',
    'costingStateSinCosteo',
    'moreIndicatorsTitle',
    'salesAdjustmentsNotice',
    'salesWithoutCost',
    'lotWarningsTitle',
    'currentAmount',
    'rawMaterialAutomatic',
    'rawMaterialAutomaticHint',
    'additionalExpense',
    'additionalExpenses',
    'expenseValue',
    'costTotalLot',
    'costAdjustments',
    'costDialogCreateTitle',
    'costDialogEditTitle',
    'costDialogSubtitle',
    'postSaleCostDialogTitle',
    'postSaleCostDialogSubtitle',
    'costAmount',
    'conceptPlaceholder',
    'adjustments',
    'adjustmentsTitle',
    'adjustmentsSubtitle',
    'noAdjustments',
    'adjustmentAmount',
    'adjustmentMotive',
    'adjustmentUser',
    'errorAmountMaxDecimals',
  ]) {
    assert.ok(reference[key], `missing costos.${key} in es.json`);
  }
});
