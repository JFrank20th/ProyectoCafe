import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import test from 'node:test';

import { formatCop, formatKg, formatPercent } from '@/lib/costos/format';
import {
  parseDecimalInput,
  seSolapanVigencias,
  toDateInputValue,
  validateConceptoCostoInput,
  validateParametroCosteoInput,
  validateTarifaConceptoInput,
  type ConceptoCostoFormValues,
  type ParametroCosteoFormValues,
  type TarifaConceptoFormValues,
} from '@/lib/costos/operations';
import {
  baseCalculoKey,
  categoriaCostoKey,
  etapaCostoKey,
  metodoDistribucionKey,
} from '@/lib/costos/types';

function readMessages(locale: string): Record<string, Record<string, string>> {
  return JSON.parse(
    readFileSync(join(process.cwd(), 'messages', `${locale}.json`), 'utf8'),
  ) as Record<string, Record<string, string>>;
}

const validConcepto: ConceptoCostoFormValues = {
  codigo: ' MAQUILA_TOSTION ',
  nombre: 'Tostión',
  descripcion: '',
  etapa: 2,
  categoria: 2,
  baseCalculo: 6,
  metodoDistribucion: 1,
  requierePresentacion: false,
  generaEstimadoAutomatico: true,
  estado: 1,
  orden: '3',
};

test('parseDecimalInput accepts comma decimals and rejects empty or invalid values', () => {
  assert.equal(parseDecimalInput(' 12,5 '), 12.5);
  assert.equal(parseDecimalInput('0'), 0);
  assert.equal(parseDecimalInput(''), null);
  assert.equal(parseDecimalInput('abc'), null);
});

test('toDateInputValue keeps the ISO business date without time', () => {
  assert.equal(toDateInputValue('2026-12-02T00:00:00'), '2026-12-02');
  assert.equal(toDateInputValue(null), '');
  assert.equal(toDateInputValue('sin-fecha'), '');
});

test('percentage-of-sale base requires the commercialization stage', () => {
  const errors = validateConceptoCostoInput({ ...validConcepto, etapa: 1 });

  assert.equal(errors.baseCalculo, 'baseRequiresCommercialization');
  assert.deepEqual(validateConceptoCostoInput(validConcepto), {});
});

test('concept validation enforces required fields, lengths and order', () => {
  const errors = validateConceptoCostoInput({
    ...validConcepto,
    codigo: '',
    nombre: '',
    descripcion: 'x'.repeat(501),
    orden: '-1',
  });

  assert.equal(errors.codigo, 'required');
  assert.equal(errors.nombre, 'required');
  assert.equal(errors.descripcion, 'maxLength');
  assert.equal(errors.orden, 'invalid');
});

test('tariff validation controls presentation, percentage, waste and validity dates', () => {
  const values: TarifaConceptoFormValues = {
    presentacionCafeId: '',
    valor: '0',
    porcentajeDesperdicio: '101',
    vigenteDesde: '2026-06-10',
    vigenteHasta: '2026-06-01',
    estado: 1,
    observacion: '',
  };

  const errors = validateTarifaConceptoInput(values, {
    requierePresentacion: true,
    esPorcentual: true,
  });

  assert.equal(errors.presentacionCafeId, 'required');
  assert.equal(errors.valor, 'percentagePositive');
  assert.equal(errors.porcentajeDesperdicio, 'percentageRange');
  assert.equal(errors.vigenteHasta, 'dateRange');

  const overLimit = validateTarifaConceptoInput(
    { ...values, presentacionCafeId: '3', valor: '120', porcentajeDesperdicio: '0' },
    { requierePresentacion: true, esPorcentual: true },
  );
  assert.equal(overLimit.valor, 'percentageRange');

  const fixed = validateTarifaConceptoInput(
    {
      ...values,
      presentacionCafeId: '3',
      valor: '1500',
      porcentajeDesperdicio: '0',
      vigenteHasta: '',
    },
    { requierePresentacion: true, esPorcentual: false },
  );
  assert.deepEqual(fixed, {});
});

test('costing parameters validate margin, alert days and variation threshold', () => {
  const values: ParametroCosteoFormValues = {
    margenObjetivoPorcentaje: '120',
    diasAlertaCostoPendiente: '0',
    umbralVariacionPorcentaje: 'abc',
    fechaInicioCosteo: '',
  };

  const errors = validateParametroCosteoInput(values);

  assert.equal(errors.margenObjetivoPorcentaje, 'percentageRange');
  assert.equal(errors.diasAlertaCostoPendiente, 'invalid');
  assert.equal(errors.umbralVariacionPorcentaje, 'percentageRange');
  assert.equal(errors.fechaInicioCosteo, 'required');

  assert.deepEqual(
    validateParametroCosteoInput({
      margenObjetivoPorcentaje: '30',
      diasAlertaCostoPendiente: '7',
      umbralVariacionPorcentaje: '10',
      fechaInicioCosteo: '2026-12-01',
    }),
    {},
  );
});

test('validity overlap is inclusive on both ends', () => {
  assert.equal(seSolapanVigencias('2026-01-01', '2026-01-31', '2026-01-15', null), true);
  assert.equal(seSolapanVigencias('2026-01-01', '2026-01-31', '2026-02-01', null), false);
  assert.equal(seSolapanVigencias('2026-01-01', null, '2026-12-31', null), true);
});

test('cost formatting uses COP, kilograms and percentages', () => {
  const cop = formatCop('es', 1234.5);
  assert.match(cop, /1\.?234,50/);
  assert.match(cop, /COP|\$/);

  assert.equal(formatKg('es', 67.984), '67,984 kg');
  assert.equal(formatPercent('es', 84.98), '84,98 %');
});

test('catalog key helpers cover every enum value', () => {
  assert.equal(etapaCostoKey(1), 'etapaProduccion');
  assert.equal(etapaCostoKey(2), 'etapaComercializacion');
  assert.equal(categoriaCostoKey(99), 'categoriaOtro');
  assert.equal(baseCalculoKey(5), 'basePorcentajeCostoMateriaPrima');
  assert.equal(metodoDistribucionKey(6), 'metodoNoDistribuir');
});

test('costos translations exist in the four languages with the same keys', () => {
  const reference = readMessages('es').costos;
  const referenceKeys = Object.keys(reference).sort();

  for (const locale of ['en', 'pt', 'fr']) {
    const messages = readMessages(locale);
    assert.deepEqual(
      Object.keys(messages.costos).sort(),
      referenceKeys,
      `costos keys differ in ${locale}.json`,
    );
    assert.ok(messages.navigation.costos, `navigation.costos missing in ${locale}.json`);
  }

  for (const key of [
    'tabConceptos',
    'tabComisiones',
    'conceptosTitle',
    'tarifasTitle',
    'parametrosTitle',
    'subTabVendedores',
    'subTabReglas',
    'subTabComisiones',
  ]) {
    assert.ok(reference[key], `missing costos.${key} in es.json`);
  }
});
