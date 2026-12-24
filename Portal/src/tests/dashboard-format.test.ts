import assert from 'node:assert/strict';
import { test } from 'node:test';

import {
  formatCop,
  formatCopCompact,
  formatDate,
  formatInteger,
  formatKg,
  formatPercent,
  formatVariation,
  getVariationDirection,
} from '@/lib/dashboard/format';

function normalized(value: string) {
  return value.replace(/\u00A0/g, ' ');
}

test('formatCop muestra el valor completo en COP sin decimales', () => {
  assert.equal(normalized(formatCop('es-CO', 1234567.89)), '$ 1.234.568');
  assert.equal(normalized(formatCop('es-CO', 4_900_000)), '$ 4.900.000');
  assert.equal(normalized(formatCop('es-CO', 0)), '$ 0');
});

test('formatCopCompact usa notación corta para los KPI', () => {
  assert.equal(formatCopCompact('es-CO', 12_400_000), '$12,4 M');
  assert.equal(formatCopCompact('es-CO', 2_500_000), '$2,5 M');
  assert.equal(formatCopCompact('es-CO', 850), '$850');
  assert.equal(formatCopCompact('es-CO', 0), '$0');
  // El Portal usa el locale corto `es`; debe conservar el símbolo $ y no "COP".
  assert.equal(formatCopCompact('es', 12_400_000), '$12,4 M');
});

test('formatKg conserva hasta tres decimales y elimina ceros innecesarios', () => {
  assert.equal(normalized(formatKg('es-CO', 1234.5678)), '1.234,568 kg');
  assert.equal(normalized(formatKg('es-CO', 12.5000)), '12,5 kg');
  assert.equal(normalized(formatKg('es-CO', 10)), '10 kg');
});

test('formatInteger agrupa miles sin decimales', () => {
  assert.equal(formatInteger('es-CO', 1250), '1.250');
  assert.equal(formatInteger('es-CO', 4700), '4.700');
  assert.equal(formatInteger('es-CO', 0), '0');
});

test('formatPercent interpreta el valor como puntos porcentuales', () => {
  assert.equal(formatPercent('es-CO', 27.55, 1), '27,6 %');
  assert.equal(formatPercent('es-CO', 12, 1), '12,0 %');
  assert.equal(formatPercent('es-CO', 12.345, 2), '12,35 %');
});

test('la variación agrega signo y usa un decimal', () => {
  assert.equal(formatVariation('es-CO', 12.34), '+12,3 %');
  assert.equal(formatVariation('es-CO', -5.6), '-5,6 %');
  assert.equal(formatVariation('es-CO', 0), '0,0 %');
});

test('sin base comparativa no se muestra 0 %', () => {
  assert.equal(formatVariation('es-CO', null), null);
  assert.equal(formatVariation('es-CO', undefined), null);
  assert.equal(getVariationDirection(null), 'none');
});

test('getVariationDirection distingue subida, bajada y sin cambio', () => {
  assert.equal(getVariationDirection(1), 'up');
  assert.equal(getVariationDirection(-1), 'down');
  assert.equal(getVariationDirection(0), 'flat');
  assert.equal(getVariationDirection(undefined), 'none');
});

test('formatDate conserva el día de las fechas DateOnly y acepta marcas de tiempo', () => {
  assert.equal(formatDate('es-CO', '2026-11-30', { day: '2-digit' }), '30');
  assert.equal(formatDate('es-CO', '2026-11-30T12:00:00', { day: '2-digit' }), '30');
  assert.equal(formatDate('es-CO', 'fecha inválida'), '');
  assert.equal(formatDate('es-CO', null), '');
});
