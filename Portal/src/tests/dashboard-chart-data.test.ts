import assert from 'node:assert/strict';
import { test } from 'node:test';

import {
  buildSalesTrendDataset,
  buildTopClientBars,
  buildTopProductBars,
  calculateCollectionPercentage,
  enumeratePeriodDates,
  orderPaymentStatuses,
  relativePercentage,
} from '@/lib/dashboard/chart-data';

test('mapea ventas y compras al mismo conjunto de días del período', () => {
  const dataset = buildSalesTrendDataset({
    periodo: { desde: '2026-11-01', hasta: '2026-11-03' },
    ventas: [
      { fecha: '2026-11-01', monto: 120000, cantidad: 2 },
      { fecha: '2026-11-03', monto: 80000, cantidad: 1 },
    ],
    compras: [
      { fecha: '2026-11-02', total: 50000, kg: 25, compras: 1 },
      { fecha: '2026-11-03', total: 30000, kg: 10, compras: 1 },
    ],
  });

  assert.deepEqual(dataset.fechas, ['2026-11-01', '2026-11-02', '2026-11-03']);
  assert.deepEqual(dataset.ventas, [120000, 0, 80000]);
  assert.deepEqual(dataset.compras, [0, 50000, 30000]);
  assert.equal(dataset.totalVentas, 200000);
  assert.equal(dataset.totalCompras, 80000);
  assert.equal(dataset.hasVentas, true);
  assert.equal(dataset.hasCompras, true);
  assert.equal(dataset.hasData, true);
});

test('rellena con 0 los días que la API omite y no inventa otros valores', () => {
  const dataset = buildSalesTrendDataset({
    periodo: { desde: '2026-10-30', hasta: '2026-11-02' },
    ventas: [{ fecha: '2026-11-01', monto: 45000, cantidad: 1 }],
    compras: [],
  });

  assert.deepEqual(dataset.fechas, ['2026-10-30', '2026-10-31', '2026-11-01', '2026-11-02']);
  assert.deepEqual(dataset.ventas, [0, 0, 45000, 0]);
  assert.deepEqual(dataset.compras, [0, 0, 0, 0]);
  assert.equal(dataset.hasData, true);
});

test('ignora fechas inválidas y suma filas duplicadas de la API', () => {
  const dataset = buildSalesTrendDataset({
    periodo: { desde: '2026-11-01', hasta: '2026-11-02' },
    ventas: [
      { fecha: '2026-11-01', monto: 100, cantidad: 1 },
      { fecha: '2026-11-01T00:00:00', monto: 50, cantidad: 1 },
      { fecha: 'sin-fecha', monto: 999, cantidad: 1 },
    ],
    compras: [],
  });

  assert.deepEqual(dataset.ventas, [150, 0]);
  assert.equal(dataset.totalVentas, 150);
});

test('si falta una sección, su serie queda en null y no se dibuja en cero', () => {
  const dataset = buildSalesTrendDataset({
    periodo: { desde: '2026-11-01', hasta: '2026-11-02' },
    ventas: null,
    compras: [{ fecha: '2026-11-02', total: 70000, kg: 35, compras: 1 }],
  });

  assert.deepEqual(dataset.ventas, [null, null]);
  assert.deepEqual(dataset.compras, [0, 70000]);
  assert.equal(dataset.hasVentas, false);
  assert.equal(dataset.hasCompras, true);
  assert.equal(dataset.totalVentas, null);
  assert.equal(dataset.totalCompras, 70000);
});

test('un período sin movimientos deja hasData en false con ceros reales', () => {
  const dataset = buildSalesTrendDataset({
    periodo: { desde: '2026-11-01', hasta: '2026-11-02' },
    ventas: [
      { fecha: '2026-11-01', monto: 0, cantidad: 0 },
      { fecha: '2026-11-02', monto: 0, cantidad: 0 },
    ],
    compras: [],
  });

  assert.deepEqual(dataset.ventas, [0, 0]);
  assert.equal(dataset.hasData, false);
});

test('enumera días inclusivos sin desplazarse por zona horaria', () => {
  assert.deepEqual(enumeratePeriodDates('2026-02-27', '2026-03-01'), [
    '2026-02-27',
    '2026-02-28',
    '2026-03-01',
  ]);
  assert.deepEqual(enumeratePeriodDates('2026-03-02', '2026-03-01'), []);
  assert.deepEqual(enumeratePeriodDates('fecha', '2026-03-01'), []);
});

test('el avance de cobro solo se calcula con facturación mayor que cero', () => {
  assert.equal(calculateCollectionPercentage(250000, 1000000), 25);
  assert.equal(calculateCollectionPercentage(0, 1000000), 0);
  assert.equal(calculateCollectionPercentage(100, 0), null);
  assert.equal(calculateCollectionPercentage(100, -1), null);
  assert.equal(calculateCollectionPercentage(Number.NaN, 100), null);
  assert.equal(calculateCollectionPercentage(150, 100), 150);
});

test('las barras relativas usan el mayor valor sin reordenar la API', () => {
  assert.equal(relativePercentage(50, 100), 50);
  assert.equal(relativePercentage(200, 100), 100);
  assert.equal(relativePercentage(50, 0), 0);

  const bars = buildTopClientBars([
    { clienteId: null, nombre: 'Sin cliente', ventas: 2, total: 50000 },
    { clienteId: 7, nombre: 'Cliente A', ventas: 4, total: 100000 },
    { clienteId: 9, nombre: 'Cliente B', ventas: 1, total: 25000 },
  ]);

  assert.deepEqual(
    bars.map((row) => row.nombre),
    ['Sin cliente', 'Cliente A', 'Cliente B'],
  );
  assert.deepEqual(
    bars.map((row) => row.relativePercent),
    [50, 100, 25],
  );
});

test('los top productos conservan el orden de la API y componen su etiqueta', () => {
  const bars = buildTopProductBars([
    { presentacion: '250 g', tipoCafe: 'Tostado', paquetes: 10, total: 200000 },
    { presentacion: '500 g', tipoCafe: 'Molido', paquetes: 5, total: 100000 },
  ]);

  assert.deepEqual(
    bars.map((row) => row.label),
    ['250 g · Tostado', '500 g · Molido'],
  );
  assert.deepEqual(
    bars.map((row) => row.relativePercent),
    [100, 50],
  );
  assert.equal(bars[0].paquetes, 10);
});

test('los estados de pago respetan la API y se ordenan por código sin inventar filas', () => {
  const statuses = orderPaymentStatuses([
    { estado: 3, cantidad: 2, monto: 90000 },
    { estado: 1, cantidad: 5, monto: 100000 },
  ]);

  assert.deepEqual(
    statuses.map((row) => row.estado),
    [1, 3],
  );
  assert.deepEqual(
    statuses.map((row) => row.cantidad),
    [5, 2],
  );
});
