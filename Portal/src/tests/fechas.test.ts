import assert from 'node:assert/strict';
import { test } from 'node:test';

import { formatDateTime as formatAdminDateTime } from '@/lib/admin/users';
import { formatCostDate, formatFechaHora as formatCostFechaHora } from '@/lib/costos/format';
import { formatDate as formatDashboardDate } from '@/lib/dashboard/format';
import {
  BUSINESS_TIME_ZONE,
  addDaysDateOnly,
  addMonthsDateOnly,
  businessDateFromInstant,
  compareDateOnly,
  formatBusinessDate,
  formatDateOnly,
  formatDateTimeLocalValue,
  formatInstant,
  fromBusinessDateTimeLocalValue,
  isDateOnlyAfter,
  isDateOnlyBefore,
  isDateOnlyInRange,
  isValidDateOnly,
  parseDateOnly,
  todayBusinessDate,
} from '@/lib/fechas';
import { formatDateTime as formatInventoryDateTime, formatDate as formatInventoryDate } from '@/lib/inventario/cafe';
import { buildOrderQuery, EMPTY_ORDER_FILTERS, formatWebDateTime } from '@/lib/web/orders';

function normalizeSpaces(value: string): string {
  return value.replace(/\u00A0/g, ' ').replace(/\s+/g, ' ').trim();
}

test('formatInstant muestra un instante UTC en America/Bogota', () => {
  assert.equal(BUSINESS_TIME_ZONE, 'America/Bogota');
  assert.equal(
    formatInstant('es-CO', '2026-12-27T22:36:56Z'),
    '27/12/2026 17:36',
  );
  assert.equal(formatInstant('es', '2026-12-27T22:36:56Z'), '27/12/2026 17:36');

  // Un offset explícito también se respeta y se muestra en Bogotá.
  assert.equal(
    formatInstant('es-CO', '2026-12-28T01:00:00-05:00'),
    '28/12/2026 01:00',
  );
});

test('formatInstant mantiene el día anterior en Bogotá para instantes cercanos a medianoche UTC', () => {
  assert.equal(
    formatInstant('es-CO', '2026-12-28T01:00:00Z'),
    '27/12/2026 20:00',
  );
  assert.match(
    formatInstant('es-CO', '2026-12-28T01:00:00Z', {
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
    }),
    /27\/12\/2026/,
  );
});

test('formatDateOnly conserva el día de una fecha de negocio sin conversión de zona', () => {
  assert.equal(
    formatDateOnly('es-CO', '2026-12-27', {
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
    }),
    '27/12/2026',
  );
  assert.equal(formatDateOnly('es-CO', '2026-12-27', { day: '2-digit' }), '27');
  assert.equal(formatBusinessDate('es-CO', '2026-12-27', { day: '2-digit' }), '27');
  assert.equal(formatDateOnly('es-CO', '2026-12-32'), '');
  assert.equal(formatDateOnly('es-CO', null), '');
});

test('todayBusinessDate usa el día de America/Bogota y no UTC', () => {
  assert.equal(todayBusinessDate(new Date('2026-12-27T22:36:56Z')), '2026-12-27');
  assert.equal(todayBusinessDate(new Date('2026-12-28T01:00:00Z')), '2026-12-27');
  assert.equal(todayBusinessDate(new Date('2026-12-28T04:59:59Z')), '2026-12-27');
  assert.equal(todayBusinessDate(new Date('2026-12-28T05:00:00Z')), '2026-12-28');
  assert.equal(businessDateFromInstant('2026-12-28T01:00:00Z'), '2026-12-27');
  assert.match(todayBusinessDate(), /^\d{4}-\d{2}-\d{2}$/);
});

test('los helpers de fechas de negocio validan, comparan y calculan sin zona horaria', () => {
  assert.equal(isValidDateOnly('2026-12-27'), true);
  assert.equal(isValidDateOnly('2026-02-31'), false);
  assert.equal(isValidDateOnly('2026-2-3'), false);
  assert.deepEqual(parseDateOnly('2026-12-27'), { year: 2026, month: 12, day: 27 });

  assert.equal(compareDateOnly('2026-12-27', '2026-12-28'), -1);
  assert.equal(compareDateOnly('2026-12-27', '2026-12-27'), 0);
  assert.equal(isDateOnlyBefore('2026-12-27', '2026-12-28'), true);
  assert.equal(isDateOnlyAfter('2026-12-28', '2026-12-27'), true);
  assert.equal(isDateOnlyInRange('2026-12-27', '2026-12-01', '2026-12-31'), true);
  assert.equal(isDateOnlyInRange('2026-12-27', '2026-12-28', '2026-12-31'), false);

  assert.equal(addDaysDateOnly('2026-12-27', 5), '2027-01-01');
  assert.equal(addMonthsDateOnly('2026-01-31', 1), '2026-02-28');
});

test('los formateadores existentes del Portal muestran instantes en Bogotá', () => {
  const instant = '2026-12-27T22:36:56Z';
  assert.equal(normalizeSpaces(formatDashboardDate('es-CO', instant)), '27/12/2026');
  assert.equal(normalizeSpaces(formatInventoryDate('es-CO', '2026-12-27')), '27/12/2026');
  assert.match(formatInventoryDateTime('es-CO', instant), /27\/12\/26.*17:36/);
  assert.match(formatAdminDateTime('es-CO', instant), /27\/12\/26.*17:36/);
  assert.match(formatCostDate('es-CO', '2026-12-27'), /27.*2026/);
  assert.match(formatCostFechaHora('es-CO', instant), /27.*2026.*17:36/);
  assert.match(formatWebDateTime('es-CO', '2026-12-28T01:00:00Z'), /27.*2026.*20:00/);

  // Una fecha de negocio nunca se desplaza al día anterior.
  assert.equal(normalizeSpaces(formatCostDate('es-CO', '2026-12-27')), '27/12/2026');
  assert.equal(normalizeSpaces(formatDashboardDate('es-CO', '2026-12-27')), '27/12/2026');
});

test('los filtros de pedidos web envían fechas de negocio YYYY-MM-DD', () => {
  const query = buildOrderQuery(
    {
      ...EMPTY_ORDER_FILTERS,
      fechaDesde: '2026-12-01',
      fechaHasta: '2026-12-22',
    },
    1,
    25,
  );
  assert.equal(query.fechaDesde, '2026-12-01');
  assert.equal(query.fechaHasta, '2026-12-22');

  const invalid = buildOrderQuery({
    ...EMPTY_ORDER_FILTERS,
    fechaDesde: '2026-12-01T00:00:00.000Z',
  });
  assert.equal(invalid.fechaDesde, undefined);
});

test('datetime-local se muestra y se interpreta en America/Bogota', () => {
  assert.equal(
    formatDateTimeLocalValue('2026-12-28T01:00:00Z'),
    '2026-12-27T20:00',
  );
  assert.equal(
    fromBusinessDateTimeLocalValue('2026-12-27T20:00'),
    '2026-12-28T01:00:00.000Z',
  );
  assert.equal(fromBusinessDateTimeLocalValue(''), null);
});
