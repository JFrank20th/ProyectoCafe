import assert from 'node:assert/strict';
import test from 'node:test';

import {
  BUSINESS_TIME_ZONE,
  formatCop,
  formatDate,
  formatDateTime,
  getBusinessYear,
  getProcessDetails,
  parseInstantDate,
} from '../lib/format';

function normalizeSpaces(value: string | null): string {
  return (value ?? '').replace(/\u00A0/g, ' ').replace(/\s+/g, ' ').trim();
}

test('formatCop formatea pesos colombianos sin decimales', () => {
  const formatted = formatCop(42000);
  assert.ok(formatted.includes('42'));
  assert.ok(formatted.includes('000'));
  assert.ok(!formatted.includes(',00'));
});

test('formatCop devuelve texto de respaldo para valores vacíos', () => {
  assert.equal(formatCop(null), 'Precio por confirmar');
  assert.equal(formatCop(undefined), 'Precio por confirmar');
});

test('formatDate muestra instantes UTC en el día calendario de America/Bogota', () => {
  assert.equal(BUSINESS_TIME_ZONE, 'America/Bogota');

  assert.equal(
    normalizeSpaces(formatDate('2026-12-27T22:36:56Z')),
    '27 de diciembre de 2026',
  );
  assert.equal(
    normalizeSpaces(formatDate('2026-12-28T01:00:00Z')),
    '27 de diciembre de 2026',
  );
  assert.equal(
    normalizeSpaces(formatDate('2026-12-27T17:36:56-05:00')),
    '27 de diciembre de 2026',
  );
});

test('formatDate conserva las fechas de negocio YYYY-MM-DD sin conversión de zona', () => {
  assert.equal(normalizeSpaces(formatDate('2026-12-27')), '27 de diciembre de 2026');
  assert.equal(normalizeSpaces(formatDate('2026-12-28')), '28 de diciembre de 2026');
});

test('formatDateTime formatea fecha y hora en America/Bogota', () => {
  const first = normalizeSpaces(formatDateTime('2026-12-27T22:36:56Z'));
  assert.ok(first.includes('27 de diciembre de 2026'));
  assert.ok(first.includes('5:36'));

  const second = normalizeSpaces(formatDateTime('2026-12-28T01:00:00Z'));
  assert.ok(second.includes('27 de diciembre de 2026'));
  assert.ok(second.includes('8:00'));
});

test('formatDate y formatDateTime toleran valores inválidos y vacíos', () => {
  assert.equal(formatDate(null), null);
  assert.equal(formatDate(undefined), null);
  assert.equal(formatDate(''), null);
  assert.equal(formatDate('no-es-fecha'), null);
  assert.equal(formatDate('2026-02-31'), null);
  assert.equal(formatDate('2026-12-27T25:00:00Z'), null);
  assert.equal(formatDateTime(null), null);
  assert.equal(formatDateTime('no-es-fecha'), null);
  assert.equal(formatDateTime('2026-02-31T10:00:00Z'), null);
});

test('parseInstantDate interpreta Z, offset y fechas sin zona como UTC', () => {
  assert.equal(
    parseInstantDate('2026-12-27T22:36:56Z')?.toISOString(),
    '2026-12-27T22:36:56.000Z',
  );
  assert.equal(
    parseInstantDate('2026-12-27T17:36:56-05:00')?.toISOString(),
    '2026-12-27T22:36:56.000Z',
  );
  assert.equal(
    parseInstantDate('2026-12-27T22:36:56')?.toISOString(),
    '2026-12-27T22:36:56.000Z',
  );
  assert.equal(parseInstantDate('2026-12-27'), null);
  assert.equal(parseInstantDate('no-es-fecha'), null);
});

test('getBusinessYear usa el año de America/Bogota', () => {
  assert.equal(getBusinessYear('2026-12-31T23:30:00Z'), 2026);
  assert.equal(getBusinessYear('2027-01-01T04:59:59Z'), 2026);
  assert.equal(getBusinessYear('2027-01-01T05:00:00Z'), 2027);
});

test('getProcessDetails reconoce procesos y cae a etiqueta genérica', () => {
  assert.equal(getProcessDetails('Honey').label, 'Honey');
  assert.ok(getProcessDetails('Honey').detail.length > 20);
  assert.equal(getProcessDetails(null).label, 'Origen');
  assert.equal(getProcessDetails('Otro').label, 'Otro');
});
