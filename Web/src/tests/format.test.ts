import assert from 'node:assert/strict';
import test from 'node:test';

import { formatCop, formatDate, getProcessDetails } from '../lib/format';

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

test('formatDate formatea fechas ISO y tolera valores inválidos', () => {
  const formatted = formatDate('2026-12-01T12:00:00Z');
  assert.ok(formatted?.includes('2026'));
  assert.equal(formatDate(null), null);
  assert.equal(formatDate('no-es-fecha'), null);
});

test('getProcessDetails reconoce procesos y cae a etiqueta genérica', () => {
  assert.equal(getProcessDetails('Honey').label, 'Honey');
  assert.ok(getProcessDetails('Honey').detail.length > 20);
  assert.equal(getProcessDetails(null).label, 'Origen');
  assert.equal(getProcessDetails('Otro').label, 'Otro');
});
