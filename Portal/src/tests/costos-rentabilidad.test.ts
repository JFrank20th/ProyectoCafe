import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import test from 'node:test';

import { canAccessRoute } from '@/lib/auth/route-access';
import { formatCop, formatKg, formatPercent } from '@/lib/costos/format';
import {
  buildKpisResumen,
  buildPeriodoRentabilidad,
  buildParetoFilas,
  buildPrimerosPasosRutas,
  buildSerieMargen,
  buildSimulacionComparativo,
  coberturaBaja,
  COBERTURA_COSTOS_MINIMA,
  debeMostrarPrimerosPasos,
  partitionKpisResumen,
  type KpiRentabilidad,
  type SimulacionResponse,
} from '@/lib/costos/rentabilidad';
import { COSTOS_LOTE_ROUTE, COSTOS_ROUTE, VENTAS_ROUTE } from '@/lib/routes';
import {
  buildPrevisualizacionVentaQuery,
  tieneCostoPrevisualizacion,
  type PrevisualizacionVenta,
} from '@/lib/ventas/previsualizacion';

function readMessages(locale: string): Record<string, Record<string, string>> {
  return JSON.parse(
    readFileSync(join(process.cwd(), 'messages', `${locale}.json`), 'utf8'),
  ) as Record<string, Record<string, string>>;
}

test('la serie de margen se ordena por año y mes y conserva márgenes nulos', () => {
  const rows = buildSerieMargen([
    {
      anio: 2026,
      mes: 11,
      etiqueta: '2026-11',
      ingresos: 720000,
      costoVendido: 251802.4,
      comision: 36000,
      utilidadNeta: 432197.6,
      margenNeto: 60.03,
    },
    {
      anio: 2026,
      mes: 9,
      etiqueta: '2026-09',
      ingresos: 100000,
      costoVendido: 50000,
      comision: 5000,
      utilidadNeta: 45000,
      margenNeto: null,
    },
    {
      anio: 2025,
      mes: 12,
      etiqueta: '2025-12',
      ingresos: 90000,
      costoVendido: 40000,
      comision: 0,
      utilidadNeta: 50000,
      margenNeto: 55.55,
    },
  ]);

  assert.deepEqual(
    rows.map((row) => row.key),
    ['2025-12', '2026-09', '2026-11'],
  );
  assert.equal(rows[1].margenNeto, null);
  assert.equal(rows[2].margenNeto, 60.03);
});

test('el Pareto ordena por monto, calcula participación y cierra en 100 %', () => {
  const rows = buildParetoFilas([
    {
      claseCostoLote: 2,
      conceptoNombre: 'Tostión',
      etapa: 1,
      monto: 101976,
      porcentaje: 0,
      acumuladoPorcentaje: 0,
    },
    {
      claseCostoLote: 1,
      conceptoNombre: 'Materia prima',
      etapa: 1,
      monto: 444000,
      porcentaje: 0,
      acumuladoPorcentaje: 0,
    },
    {
      claseCostoLote: 2,
      conceptoNombre: 'Transporte',
      etapa: 1,
      monto: 50000,
      porcentaje: 0,
      acumuladoPorcentaje: 0,
    },
  ]);

  assert.deepEqual(
    rows.map((row) => row.conceptoNombre),
    ['Materia prima', 'Tostión', 'Transporte'],
  );
  assert.equal(rows[0].porcentaje, 74.5);
  assert.equal(rows[rows.length - 1].acumuladoPorcentaje, 100);
  assert.ok(rows.every((row) => row.porcentaje > 0));
});

test('los KPIs mapean los ocho valores y no inventan márgenes ausentes', () => {
  const kpis: KpiRentabilidad = {
    ingresos: 1425000,
    costoVendido: 495884.55,
    comision: 71250,
    gastosComercializacion: 0,
    utilidadBruta: 929115.45,
    utilidadNeta: 857865.45,
    margenBruto: 65.2,
    margenNeto: null,
    lotesAnalizados: 3,
    lotesConCosteoPendiente: 1,
  };

  const items = buildKpisResumen(kpis);

  assert.equal(items.length, 8);
  assert.deepEqual(
    items.map((item) => item.key),
    [
      'ingresos',
      'costoVendido',
      'comision',
      'utilidadBruta',
      'utilidadNeta',
      'margenBruto',
      'margenNeto',
      'lotesPendientes',
    ],
  );
  assert.equal(items[0].value, 1425000);
  assert.equal(items[5].value, 65.2);
  assert.equal(items[6].value, null);
  assert.equal(items[7].value, 1);
  assert.equal(items[7].kind, 'integer');

  const agrupados = partitionKpisResumen(items);
  assert.deepEqual(
    agrupados.principales.map((item) => item.key),
    ['ingresos', 'costoVendido', 'utilidadNeta', 'margenNeto'],
  );
  assert.deepEqual(
    agrupados.secundarios.map((item) => item.key),
    ['comision', 'utilidadBruta', 'margenBruto', 'lotesPendientes'],
  );

  assert.ok(buildKpisResumen(null).every((item) => item.value === null));
});

test('los primeros pasos respetan permisos y desaparecen con datos o al cerrarse', () => {
  assert.deepEqual(
    buildPrimerosPasosRutas({
      canViewConfiguracion: true,
      canViewLotes: true,
      canViewVentas: true,
    }),
    [
      {
        key: 'configuracion',
        number: 1,
        href: `${COSTOS_ROUTE}?seccion=configuracion&config=comisiones`,
      },
      { key: 'lotes', number: 2, href: `${COSTOS_ROUTE}?seccion=lotes` },
      { key: 'ventas', number: 3, href: VENTAS_ROUTE },
    ],
  );

  assert.deepEqual(
    buildPrimerosPasosRutas({ canViewLotes: true, canViewVentas: false }),
    [{ key: 'lotes', number: 1, href: `${COSTOS_ROUTE}?seccion=lotes` }],
  );
  assert.deepEqual(buildPrimerosPasosRutas({}), []);

  assert.equal(debeMostrarPrimerosPasos({ lineasVenta: 0 }), true);
  assert.equal(debeMostrarPrimerosPasos({ lineasVenta: 2 }), false);
  assert.equal(
    debeMostrarPrimerosPasos({ lineasVenta: 0 }, { cerrado: true }),
    false,
  );
  assert.equal(debeMostrarPrimerosPasos(null), false);
});

test('la simulación compara actual vs simulado por lote y en total', () => {
  const response: SimulacionResponse = {
    ajustePrecioPorcentaje: 10,
    ajusteCostoPorcentaje: 5,
    ajusteVolumenPorcentaje: 0,
    incluyeInventarioDisponible: false,
    periodo: { etiqueta: 'Histórico' },
    lotes: [
      {
        loteCafeId: 1,
        codigoLote: 'L-2026-001',
        actual: {
          ingresos: 1425000,
          costoVendido: 495884.55,
          comision: 71250,
          gastosComercializacion: 0,
          utilidadBruta: 929115.45,
          utilidadNeta: 857865.45,
          margenBruto: 65.2,
          margenNeto: 60.2,
        },
        simulado: {
          ingresos: 1567500,
          costoVendido: 507348,
          comision: 78375,
          gastosComercializacion: 0,
          utilidadBruta: 1060152,
          utilidadNeta: 981777,
          margenBruto: 67.64,
          margenNeto: 62.63,
        },
      },
    ],
    actual: {
      ingresos: 1425000,
      costoVendido: 495884.55,
      comision: 71250,
      gastosComercializacion: 0,
      utilidadBruta: 929115.45,
      utilidadNeta: 857865.45,
      margenBruto: 65.2,
      margenNeto: 60.2,
    },
    simulado: {
      ingresos: 1567500,
      costoVendido: 507348,
      comision: 78375,
      gastosComercializacion: 0,
      utilidadBruta: 1060152,
      utilidadNeta: 981777,
      margenBruto: 67.64,
      margenNeto: 62.63,
    },
  };

  const comparativo = buildSimulacionComparativo(response);

  assert.equal(comparativo.filas.length, 1);
  assert.equal(comparativo.filas[0].codigoLote, 'L-2026-001');
  assert.equal(comparativo.filas[0].delta.ingresos, 142500);
  assert.ok(Math.abs(comparativo.filas[0].delta.utilidadNeta - 123911.55) < 0.01);
  assert.ok(Math.abs((comparativo.filas[0].delta.margenNeto ?? 0) - 2.43) < 0.01);
  assert.equal(comparativo.total.actual.ingresos, 1425000);
  assert.equal(comparativo.total.simulado.utilidadNeta, 981777);

  const empty = buildSimulacionComparativo(null);
  assert.equal(empty.filas.length, 0);
  assert.equal(empty.total.actual.utilidadNeta, 0);
});

test('la cobertura de costos se considera baja solo con ventas y bajo el mínimo', () => {
  assert.equal(coberturaBaja(94.99, 10), true);
  assert.equal(coberturaBaja(COBERTURA_COSTOS_MINIMA, 10), false);
  assert.equal(coberturaBaja(100, 10), false);
  assert.equal(coberturaBaja(0, 0), false);
  assert.equal(coberturaBaja(null, 3), true);
});

test('el período del selector usa el formato del contrato de rentabilidad', () => {
  const now = new Date(2026, 11, 2);

  assert.equal(buildPeriodoRentabilidad('historico', now), undefined);
  assert.equal(buildPeriodoRentabilidad('mesActual', now), '2026-12');
  assert.equal(buildPeriodoRentabilidad('mesAnterior', now), '2026-11');
  assert.equal(buildPeriodoRentabilidad('anioActual', now), '2026');
});

test('la previsualización de venta arma la query y detecta lotes sin costeo', () => {
  const query = buildPrevisualizacionVentaQuery({
    loteCafeId: 4,
    presentacionCafeId: 2,
    tipoCafeId: 1,
    cantidad: 8,
    precioVentaId: 9,
  });

  assert.match(query, /loteCafeId=4/);
  assert.match(query, /presentacionCafeId=2/);
  assert.match(query, /tipoCafeId=1/);
  assert.match(query, /cantidad=8/);
  assert.match(query, /precioVentaId=9/);

  const sinCosto: PrevisualizacionVenta = {
    loteCafeId: 4,
    codigoLote: 'L-1',
    presentacionCafeId: 2,
    presentacionCodigo: '250',
    presentacionNombre: '250 g',
    tipoCafeId: 1,
    tipoCafeCodigo: 'T',
    tipoCafeNombre: 'Tostado',
    cantidadPaquetes: 8,
    tipoCosteoAplicado: 3,
    advertencia: 'Sin costeo',
  };

  assert.equal(tieneCostoPrevisualizacion(sinCosto), false);
  assert.equal(
    tieneCostoPrevisualizacion({
      ...sinCosto,
      tipoCosteoAplicado: 2,
      costoProduccionTotal: 24000,
      utilidad: 48000,
      margenPorcentaje: 66.67,
    }),
    true,
  );
});

test('los formatos de moneda, peso y porcentaje respetan el locale', () => {
  assert.match(formatCop('es', 1425000, 0), /1\.?425\.?000/);
  assert.equal(formatKg('es', 67.984), '67,984 kg');
  assert.equal(formatPercent('es', 60.2), '60,2 %');
  assert.equal(formatPercent('es', null), '-');
});

test('las rutas de costos respetan el permiso Costos.Rentabilidad:Ver', () => {
  assert.equal(canAccessRoute(['perm:Costos.Rentabilidad:Ver'], COSTOS_ROUTE), true);
  assert.equal(
    canAccessRoute(['perm:Costos.Rentabilidad:Ver'], `${COSTOS_LOTE_ROUTE}/42`),
    true,
  );
  assert.equal(canAccessRoute(['perm:Costos.Lotes:Ver'], COSTOS_ROUTE), false);
  assert.equal(canAccessRoute(['perm:Ventas.Vendedores:Ver'], COSTOS_ROUTE), true);
  assert.equal(canAccessRoute(['perm:Ventas.Comisiones:Ver'], COSTOS_ROUTE), true);
  assert.equal(canAccessRoute(['perm:Costos.Conceptos:Ver'], COSTOS_ROUTE), false);
});

test('las claves del dashboard de rentabilidad existen en es/en/fr/pt', () => {
  const reference = readMessages('es');
  const requiredCostos = [
    'resumenTitle',
    'kpiIngresos',
    'kpiMargenNeto',
    'moreIndicatorsTitle',
    'analysisAccordionTitle',
    'firstStepsTitle',
    'firstStepsDismiss',
    'firstStepConfigTitle',
    'firstStepLotesTitle',
    'firstStepVentasTitle',
    'firstStepVentasAction',
    'lotesFiltrosTitle',
    'marginNegative',
    'simuladorTitle',
    'simuladorNoWrite',
    'simuladorCoverageWarning',
    'simuladorScope',
    'simuladorCommission',
    'simuladorDetailTitle',
  ];
  const requiredSales = [
    'lineCostLabel',
    'lineProfitLabel',
    'lineMarginLabel',
    'lineNoCostWarning',
    'lineCostError',
    'availableLabel',
    'remainingLabel',
  ];

  for (const key of requiredCostos) {
    assert.ok(reference.costos[key], `missing costos.${key}`);
  }
  for (const key of requiredSales) {
    assert.ok(reference.sales[key], `missing sales.${key}`);
  }

  for (const locale of ['en', 'pt', 'fr']) {
    const messages = readMessages(locale);
    assert.deepEqual(
      Object.keys(messages.costos).sort(),
      Object.keys(reference.costos).sort(),
      `costos keys differ in ${locale}.json`,
    );
    assert.deepEqual(
      Object.keys(messages.sales).sort(),
      Object.keys(reference.sales).sort(),
      `sales keys differ in ${locale}.json`,
    );
  }
});

test('el resumen prioriza KPIs y análisis con simulador simple', () => {
  const resumenSource = readFileSync(
    join(process.cwd(), 'src', 'components', 'costos', 'resumen-rentabilidad-panel.tsx'),
    'utf8',
  );
  const simuladorSource = readFileSync(
    join(process.cwd(), 'src', 'components', 'costos', 'simulador-rentabilidad-panel.tsx'),
    'utf8',
  );

  assert.match(resumenSource, /partitionKpisResumen/);
  assert.match(resumenSource, /moreIndicatorsTitle/);
  assert.match(resumenSource, /firstStepsTitle/);
  assert.doesNotMatch(resumenSource, /getConceptos/);
  assert.doesNotMatch(resumenSource, /config=costos/);
  assert.doesNotMatch(resumenSource, /AlertasRentabilidad|getAlertasRentabilidad/);
  assert.match(resumenSource, /analysisAccordionTitle/);
  assert.match(resumenSource, /defaultExpanded=\{false\}/);
  assert.match(resumenSource, /TablaLotesRentabilidad/);
  assert.match(resumenSource, /MargenSeriesChart/);

  assert.match(simuladorSource, /simuladorCommission/);
  assert.match(simuladorSource, /simuladorDetailTitle/);
  assert.match(simuladorSource, /simuladorScope/);
  assert.match(simuladorSource, /<Accordion/);
  assert.match(simuladorSource, /defaultExpanded=\{false\}/);
});
