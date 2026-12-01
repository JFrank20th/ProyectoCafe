import assert from 'node:assert/strict';
import test from 'node:test';

import {
  PESO_CARGA_CAFE_KG,
  calcularLiquidacionCompra,
  calcularMontoIncentivo,
  calcularPendienteSecado,
  calcularPrecioFinalPorKg,
  calcularReduccionSecado,
  calcularValorBase,
  estadoCompraColor,
  estadoCompraKey,
  estadoInventarioColor,
  estadoInventarioKey,
  formatCop,
  formatKg,
  formatPorcentaje,
  modalidadIncentivoKey,
  movimientoInventarioEsEntrada,
  movimientoInventarioKey,
  ordenarEventosCompra,
  redondearMoneda,
  redondearPorcentaje,
  redondearPeso,
  tipoEventoCompraKey,
  type CompraCafeEvento,
} from '@/lib/compras/cafe';

test('the coffee load is always 125 kg', () => {
  assert.equal(PESO_CARGA_CAFE_KG, 125);
});

test('base value uses the agreed percentage and additional value per type', () => {
  assert.equal(calcularValorBase(250, 1_000_000, 100, 0), 2_000_000);
  assert.equal(calcularValorBase(250, 1_000_000, 50, 0), 1_000_000);
  assert.equal(calcularValorBase(250, 1_000_000, 50, 500), 1_125_000);
  assert.equal(calcularValorBase(125, 1_000_000, 100, 0), 1_000_000);
});

test('base value rounds to two decimals with AwayFromZero', () => {
  assert.equal(calcularValorBase(125, 1.005, 100, 0), 1.01);
  assert.equal(calcularValorBase(250, 1_000_000, 50, 500.005), 1_125_001.25);
});

test('incentive amounts use fixed per kg and percentage modalities', () => {
  const valorBase = calcularValorBase(250, 1_000_000, 100, 0);

  assert.equal(calcularMontoIncentivo(1, 500, 250, valorBase), 125_000);
  assert.equal(calcularMontoIncentivo(2, 10, 250, valorBase), 200_000);
});

test('liquidation sums several incentives without cascading', () => {
  const liquidacion = calcularLiquidacionCompra({
    pesoKg: 250,
    precioCarga: 1_000_000,
    porcentajePrecioCarga: 100,
    valorAdicionalPorKg: 0,
    incentivos: [
      { incentivoCompraCafeId: 1, modalidad: 1, valor: 500 },
      { incentivoCompraCafeId: 2, modalidad: 2, valor: 10 },
    ],
  });

  assert.equal(liquidacion.valorBase, 2_000_000);
  assert.deepEqual(
    liquidacion.incentivos.map((incentivo) => incentivo.montoCalculado),
    [125_000, 200_000],
  );
  assert.equal(liquidacion.valorIncentivos, 325_000);
  assert.equal(liquidacion.totalPagar, 2_325_000);
});

test('incentives are calculated over the adjusted type base value', () => {
  const liquidacion = calcularLiquidacionCompra({
    pesoKg: 250,
    precioCarga: 1_000_000,
    porcentajePrecioCarga: 50,
    valorAdicionalPorKg: 500,
    incentivos: [
      { incentivoCompraCafeId: 1, modalidad: 1, valor: 500 },
      { incentivoCompraCafeId: 2, modalidad: 2, valor: 10 },
    ],
  });

  assert.equal(liquidacion.valorBase, 1_125_000);
  assert.deepEqual(
    liquidacion.incentivos.map((incentivo) => incentivo.montoCalculado),
    [125_000, 112_500],
  );
  assert.equal(liquidacion.valorIncentivos, 237_500);
  assert.equal(liquidacion.totalPagar, 1_362_500);
});

test('two percentage incentives are both calculated over the original base value', () => {
  const liquidacion = calcularLiquidacionCompra({
    pesoKg: 250,
    precioCarga: 1_000_000,
    porcentajePrecioCarga: 100,
    valorAdicionalPorKg: 0,
    incentivos: [
      { modalidad: 2, valor: 10 },
      { modalidad: 2, valor: 5 },
    ],
  });

  assert.deepEqual(
    liquidacion.incentivos.map((incentivo) => incentivo.montoCalculado),
    [200_000, 100_000],
  );
  assert.equal(liquidacion.valorIncentivos, 300_000);
  assert.equal(liquidacion.totalPagar, 2_300_000);
});

test('final price per kg uses the paid total over the purchased weight', () => {
  assert.equal(calcularPrecioFinalPorKg(2_325_000, 250), 9_300);
  assert.equal(calcularPrecioFinalPorKg(1_362_500, 250), 5_450);
  assert.equal(calcularPrecioFinalPorKg(1_000_000, 0), 0);
});

test('drying reduction returns kilograms and percentage over the initial weight', () => {
  assert.deepEqual(calcularReduccionSecado(250, 200), {
    kg: 50,
    porcentaje: 20,
  });
});

test('rounding matches the backend AwayFromZero behaviour', () => {
  assert.equal(redondearMoneda(1.005), 1.01);
  assert.equal(redondearMoneda(-1.005), -1.01);
  assert.equal(redondearPeso(1.2345), 1.235);
  assert.equal(redondearPorcentaje(1.23455), 1.2346);
});

test('currency, weight and percentage formatters use Intl', () => {
  assert.match(formatCop('es-CO', 2_000_000), /2\.000\.000/);
  assert.match(formatKg('es-CO', 250), /250\s*kg/);
  assert.match(formatPorcentaje('es-CO', 20), /20\s*%/);
});

test('state and incentive helpers expose translation keys', () => {
  assert.equal(estadoCompraKey(1), 'purchaseStateRegistered');
  assert.equal(estadoCompraKey(2), 'purchaseStateDried');
  assert.equal(estadoCompraColor(1), 'info');
  assert.equal(estadoCompraColor(2), 'success');
  assert.equal(modalidadIncentivoKey(1), 'incentiveFixedPerKg');
  assert.equal(modalidadIncentivoKey(2), 'incentivePercentage');
  assert.equal(tipoEventoCompraKey(1), 'eventRegistered');
  assert.equal(tipoEventoCompraKey(2), 'eventDryingRegistered');
});

test('inventory states and movements expose translation keys and colors', () => {
  assert.equal(estadoInventarioKey(1), 'inventoryStatePendingDrying');
  assert.equal(estadoInventarioKey(2), 'inventoryStateDrying');
  assert.equal(estadoInventarioKey(3), 'inventoryStateDried');
  assert.equal(estadoInventarioKey(4), 'inventoryStatePartiallyUsed');
  assert.equal(estadoInventarioKey(5), 'inventoryStateDepleted');
  assert.equal(estadoInventarioColor(1), 'warning');
  assert.equal(estadoInventarioColor(3), 'success');
  assert.equal(estadoInventarioColor(5), 'default');
  assert.equal(movimientoInventarioKey(1), 'movementPurchaseEntry');
  assert.equal(movimientoInventarioKey(2), 'movementDryingEntry');
  assert.equal(movimientoInventarioKey(6), 'movementNegativeAdjustment');
  assert.equal(movimientoInventarioEsEntrada(2), true);
  assert.equal(movimientoInventarioEsEntrada(6), false);
});

test('pending drying uses the same three-decimal tolerance', () => {
  assert.equal(calcularPendienteSecado(250, 100), 150);
  assert.equal(calcularPendienteSecado(250, 250), 0);
  assert.equal(calcularPendienteSecado(250, 250.001), 0);
});

test('traceability events are ordered chronologically with a stable tie-breaker', () => {
  const eventos: CompraCafeEvento[] = [
    { compraCafeEventoId: 3, tipoEvento: 2, fechaEvento: '2026-11-30T10:00:00Z' },
    { compraCafeEventoId: 1, tipoEvento: 1, fechaEvento: '2026-11-29T10:00:00Z' },
    { compraCafeEventoId: 2, tipoEvento: 1, fechaEvento: '2026-11-30T10:00:00Z' },
  ];

  assert.deepEqual(
    ordenarEventosCompra(eventos).map((evento) => evento.compraCafeEventoId),
    [1, 2, 3],
  );
  assert.deepEqual(
    eventos.map((evento) => evento.compraCafeEventoId),
    [3, 1, 2],
  );
});
