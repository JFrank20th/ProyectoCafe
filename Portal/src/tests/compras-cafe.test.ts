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
  derivarEstadoUnificadoCompra,
  estadoInventarioColor,
  estadoInventarioKey,
  estadoUnificadoColor,
  estadoUnificadoKey,
  formatCop,
  formatKg,
  formatPorcentaje,
  modalidadIncentivoKey,
  motivoBloqueoAjusteKey,
  motivoBloqueoEdicionKey,
  motivoBloqueoEliminacionKey,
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

test('base value uses the agreed percentage of the load price', () => {
  assert.equal(calcularValorBase(250, 1_000_000, 100), 2_000_000);
  assert.equal(calcularValorBase(250, 1_000_000, 50), 1_000_000);
  assert.equal(calcularValorBase(125, 1_000_000, 100), 1_000_000);
});

test('base value rounds to two decimals with AwayFromZero', () => {
  assert.equal(calcularValorBase(125, 1.005, 100), 1.01);
});

test('incentive amounts use fixed per kg and percentage modalities', () => {
  const valorBase = calcularValorBase(250, 1_000_000, 100);

  assert.equal(calcularMontoIncentivo(1, 500, 250, valorBase), 125_000);
  assert.equal(calcularMontoIncentivo(2, 10, 250, valorBase), 200_000);
});

test('liquidation without an incentive only pays the base value', () => {
  const liquidacion = calcularLiquidacionCompra({
    pesoKg: 250,
    precioCarga: 1_000_000,
    porcentajePrecioCarga: 100,
  });

  assert.equal(liquidacion.valorBase, 2_000_000);
  assert.equal(liquidacion.incentivo, null);
  assert.equal(liquidacion.valorIncentivos, 0);
  assert.equal(liquidacion.totalPagar, 2_000_000);
});

test('liquidation adds a single fixed incentive calculated over the initial weight', () => {
  const liquidacion = calcularLiquidacionCompra({
    pesoKg: 250,
    precioCarga: 1_000_000,
    porcentajePrecioCarga: 100,
    incentivo: { modalidad: 1, valor: 500 },
  });

  assert.equal(liquidacion.valorBase, 2_000_000);
  assert.deepEqual(liquidacion.incentivo, {
    modalidad: 1,
    valor: 500,
    montoCalculado: 125_000,
  });
  assert.equal(liquidacion.valorIncentivos, 125_000);
  assert.equal(liquidacion.totalPagar, 2_125_000);
});

test('liquidation adds a single percentage incentive over the base value', () => {
  const liquidacion = calcularLiquidacionCompra({
    pesoKg: 250,
    precioCarga: 1_000_000,
    porcentajePrecioCarga: 100,
    incentivo: { modalidad: 2, valor: 10 },
  });

  assert.equal(liquidacion.valorBase, 2_000_000);
  assert.deepEqual(liquidacion.incentivo, {
    modalidad: 2,
    valor: 10,
    montoCalculado: 200_000,
  });
  assert.equal(liquidacion.valorIncentivos, 200_000);
  assert.equal(liquidacion.totalPagar, 2_200_000);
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
  assert.equal(modalidadIncentivoKey(1), 'incentiveFixedPerKg');
  assert.equal(modalidadIncentivoKey(2), 'incentivePercentage');
  assert.equal(tipoEventoCompraKey(1), 'eventRegistered');
  assert.equal(tipoEventoCompraKey(2), 'eventDryingRegistered');
});

test('inventory states and movements expose translation keys and colors', () => {
  assert.equal(estadoInventarioKey(1), 'inventoryStatePendingDrying');
  assert.equal(estadoInventarioKey(2), 'inventoryStateDrying');
  assert.equal(estadoInventarioKey(3), 'inventoryStateAvailable');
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

test('unified purchase state maps the five inventory states directly', () => {
  assert.equal(derivarEstadoUnificadoCompra(1), 'pendienteSecado');
  assert.equal(derivarEstadoUnificadoCompra(2), 'enSecado');
  assert.equal(derivarEstadoUnificadoCompra(3), 'disponible');
  assert.equal(derivarEstadoUnificadoCompra(4), 'parcialmenteUtilizada');
  assert.equal(derivarEstadoUnificadoCompra(5), 'agotada');
  assert.equal(derivarEstadoUnificadoCompra(null), null);
  assert.equal(derivarEstadoUnificadoCompra(undefined), null);

  assert.equal(estadoUnificadoKey('pendienteSecado'), 'inventoryStatePendingDrying');
  assert.equal(estadoUnificadoKey('enSecado'), 'inventoryStateDrying');
  assert.equal(estadoUnificadoKey('disponible'), 'inventoryStateAvailable');
  assert.equal(
    estadoUnificadoKey('parcialmenteUtilizada'),
    'inventoryStatePartiallyUsed',
  );
  assert.equal(estadoUnificadoKey('agotada'), 'inventoryStateDepleted');
  assert.equal(estadoUnificadoColor('disponible'), 'success');
  assert.equal(estadoUnificadoColor('enSecado'), 'info');
  assert.equal(estadoUnificadoColor('agotada'), 'default');
  assert.equal(estadoUnificadoColor('pendienteSecado'), 'warning');
});

test('purchase deletion, edit and adjustment blocks expose translation keys', () => {
  assert.equal(
    motivoBloqueoEliminacionKey(6),
    'deleteBlockedAssociatedRoastLot',
  );
  assert.equal(motivoBloqueoEliminacionKey(4), 'deleteBlockedCosts');
  assert.equal(motivoBloqueoEliminacionKey(1), 'deleteBlockedGeneric');
  assert.equal(motivoBloqueoEliminacionKey(null), 'deleteBlockedGeneric');
  assert.equal(motivoBloqueoEliminacionKey(undefined), 'deleteBlockedGeneric');

  assert.equal(
    motivoBloqueoEdicionKey(6),
    'editBlockedAssociatedRoastLot',
  );
  assert.equal(motivoBloqueoEdicionKey(4), 'editBlockedGeneric');
  assert.equal(motivoBloqueoEdicionKey(null), 'editBlockedGeneric');

  assert.equal(
    motivoBloqueoAjusteKey(6),
    'adjustBlockedAssociatedRoastLot',
  );
  assert.equal(motivoBloqueoAjusteKey(4), 'adjustBlockedGeneric');
  assert.equal(motivoBloqueoAjusteKey(undefined), 'adjustBlockedGeneric');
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
