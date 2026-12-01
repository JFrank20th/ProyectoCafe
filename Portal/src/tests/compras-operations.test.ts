import assert from 'node:assert/strict';
import test from 'node:test';

import {
  OBSERVACION_MAX_LENGTH,
  buildAjusteInventarioPayload,
  buildCompraCafePayload,
  buildSecadoCafePayload,
  validateAjusteInventarioInput,
  validateCompraCafeInput,
  validateSecadoCafeInput,
  type CompraCafeFormValues,
  type SecadoCafeFormValues,
} from '@/lib/compras/operations';

const today = '2026-11-30';

function compra(patch: Partial<CompraCafeFormValues> = {}): CompraCafeFormValues {
  return {
    caficultorId: '1',
    fechaCompra: today,
    tipoCompraCafeId: '2',
    variedadCafeId: '4',
    pesoInicialKg: '250',
    precioCarga: '1000000',
    incentivoModalidad: '',
    incentivoValor: '',
    observacion: '',
    ...patch,
  };
}

function secado(patch: Partial<SecadoCafeFormValues> = {}): SecadoCafeFormValues {
  return {
    fechaRecoleccion: '2026-11-25',
    pesoEntradaKg: '250',
    pesoFinalKg: '200',
    fechaPesajeFinal: today,
    observacion: '',
    ...patch,
  };
}

test('purchase validation accepts a complete record with or without one incentive', () => {
  assert.deepEqual(validateCompraCafeInput(compra(), today), {});
  assert.deepEqual(
    validateCompraCafeInput(
      compra({ incentivoModalidad: '1', incentivoValor: '500' }),
      { todayIso: today },
    ),
    {},
  );
  assert.deepEqual(
    validateCompraCafeInput(
      compra({ incentivoModalidad: '2', incentivoValor: '10' }),
      { todayIso: today },
    ),
    {},
  );
});

test('purchase validation requires farmer, date, type and variety', () => {
  assert.deepEqual(
    validateCompraCafeInput(compra({ caficultorId: '' }), today),
    { caficultorId: 'required' },
  );
  assert.deepEqual(
    validateCompraCafeInput(compra({ tipoCompraCafeId: '0' }), today),
    { tipoCompraCafeId: 'required' },
  );
  assert.deepEqual(
    validateCompraCafeInput(compra({ variedadCafeId: '0' }), today),
    { variedadCafeId: 'required' },
  );
  assert.deepEqual(validateCompraCafeInput(compra({ fechaCompra: '' }), today), {
    fechaCompra: 'required',
  });
  assert.deepEqual(
    validateCompraCafeInput(compra({ fechaCompra: '2026-11-31' }), today),
    { fechaCompra: 'invalidDate' },
  );
  assert.deepEqual(
    validateCompraCafeInput(compra({ fechaCompra: '2026-12-01' }), today),
    { fechaCompra: 'futureDate' },
  );
});

test('purchase validation checks positive weight and at most three decimals', () => {
  assert.deepEqual(
    validateCompraCafeInput(compra({ pesoInicialKg: '' }), today),
    { pesoInicialKg: 'required' },
  );
  assert.deepEqual(
    validateCompraCafeInput(compra({ pesoInicialKg: '0' }), today),
    { pesoInicialKg: 'invalidWeight' },
  );
  assert.deepEqual(
    validateCompraCafeInput(compra({ pesoInicialKg: '-1' }), today),
    { pesoInicialKg: 'invalidWeight' },
  );
  assert.deepEqual(
    validateCompraCafeInput(compra({ pesoInicialKg: '1.2345' }), today),
    { pesoInicialKg: 'tooManyDecimals' },
  );
  assert.deepEqual(
    validateCompraCafeInput(compra({ pesoInicialKg: '1.2300' }), today),
    {},
  );
});

test('purchase validation requires a positive price with at most two decimals', () => {
  assert.deepEqual(
    validateCompraCafeInput(compra({ precioCarga: '' }), today),
    { precioCarga: 'required' },
  );
  assert.deepEqual(
    validateCompraCafeInput(compra({ precioCarga: '0' }), today),
    { precioCarga: 'invalidPrice' },
  );
  assert.deepEqual(
    validateCompraCafeInput(compra({ precioCarga: '-1' }), today),
    { precioCarga: 'invalidPrice' },
  );
  assert.deepEqual(
    validateCompraCafeInput(compra({ precioCarga: 'abc' }), today),
    { precioCarga: 'invalidPrice' },
  );
  assert.deepEqual(
    validateCompraCafeInput(compra({ precioCarga: '1.234' }), today),
    { precioCarga: 'priceTooManyDecimals' },
  );
  assert.deepEqual(
    validateCompraCafeInput(compra({ precioCarga: '1.2300' }), today),
    {},
  );
});

test('purchase validation requires modality and value together', () => {
  assert.deepEqual(
    validateCompraCafeInput(compra({ incentivoModalidad: '1' }), today),
    { incentivoValor: 'required' },
  );
  assert.deepEqual(
    validateCompraCafeInput(compra({ incentivoValor: '500' }), today),
    { incentivoModalidad: 'required' },
  );
});

test('purchase validation checks the manual incentive value', () => {
  for (const incentivoValor of ['0', '-1', 'abc']) {
    assert.deepEqual(
      validateCompraCafeInput(
        compra({ incentivoModalidad: '1', incentivoValor }),
        today,
      ),
      { incentivoValor: 'invalidIncentive' },
    );
  }

  assert.deepEqual(
    validateCompraCafeInput(
      compra({ incentivoModalidad: '1', incentivoValor: '1.23456' }),
      today,
    ),
    { incentivoValor: 'incentiveTooManyDecimals' },
  );
  assert.deepEqual(
    validateCompraCafeInput(
      compra({ incentivoModalidad: '1', incentivoValor: '1.2345' }),
      today,
    ),
    {},
  );
});

test('purchase validation limits the percentage incentive to 100', () => {
  assert.deepEqual(
    validateCompraCafeInput(
      compra({ incentivoModalidad: '2', incentivoValor: '100' }),
      today,
    ),
    {},
  );
  assert.deepEqual(
    validateCompraCafeInput(
      compra({ incentivoModalidad: '2', incentivoValor: '100.0001' }),
      today,
    ),
    { incentivoValor: 'percentageTooHigh' },
  );
  assert.deepEqual(
    validateCompraCafeInput(
      compra({ incentivoModalidad: '1', incentivoValor: '150' }),
      today,
    ),
    {},
  );
});

test('purchase validation limits the observation length', () => {
  assert.deepEqual(
    validateCompraCafeInput(
      compra({ observacion: 'X'.repeat(OBSERVACION_MAX_LENGTH + 1) }),
      today,
    ),
    { observacion: 'maxLength' },
  );
});

test('drying validation checks weight, dates and order', () => {
  assert.deepEqual(validateSecadoCafeInput(secado(), 250, today), {});
  assert.deepEqual(
    validateSecadoCafeInput(secado({ pesoFinalKg: '0' }), 250, today),
    { pesoFinalKg: 'invalidWeight' },
  );
  assert.deepEqual(
    validateSecadoCafeInput(secado({ pesoFinalKg: '251' }), 250, today),
    { pesoFinalKg: 'greaterThanEntry' },
  );
  assert.deepEqual(
    validateSecadoCafeInput(secado({ pesoFinalKg: '1.2345' }), 250, today),
    { pesoFinalKg: 'tooManyDecimals' },
  );
  assert.deepEqual(
    validateSecadoCafeInput(secado({ fechaRecoleccion: '' }), 250, today),
    { fechaRecoleccion: 'required' },
  );
  assert.deepEqual(
    validateSecadoCafeInput(
      secado({ fechaRecoleccion: '2026-12-01' }),
      250,
      today,
    ),
    { fechaRecoleccion: 'futureDate' },
  );
  assert.deepEqual(
    validateSecadoCafeInput(
      secado({ fechaPesajeFinal: '2026-11-24' }),
      250,
      today,
    ),
    { fechaPesajeFinal: 'beforeRecoleccion' },
  );
  assert.deepEqual(
    validateSecadoCafeInput(
      secado({ fechaPesajeFinal: '2026-12-01' }),
      250,
      today,
    ),
    { fechaPesajeFinal: 'futureDate' },
  );
});

test('drying validation accepts the backend default of today when weighing date is empty', () => {
  assert.deepEqual(
    validateSecadoCafeInput(secado({ fechaPesajeFinal: '' }), {
      pesoPendienteKg: 250,
      todayIso: today,
    }),
    {},
  );
});

test('drying validation rejects an entry weight above the pending weight', () => {
  assert.deepEqual(
    validateSecadoCafeInput(secado({ pesoEntradaKg: '251' }), {
      pesoPendienteKg: 250,
      todayIso: today,
    }),
    { pesoEntradaKg: 'greaterThanPending' },
  );
  assert.deepEqual(
    validateSecadoCafeInput(secado({ pesoEntradaKg: '0' }), {
      pesoPendienteKg: 250,
      todayIso: today,
    }),
    { pesoEntradaKg: 'invalidWeight' },
  );
  assert.deepEqual(
    validateSecadoCafeInput(secado({ pesoEntradaKg: '1.2345' }), {
      pesoPendienteKg: 250,
      todayIso: today,
    }),
    { pesoEntradaKg: 'tooManyDecimals' },
  );
});

test('inventory adjustment validates type, weight, balance and reason', () => {
  assert.deepEqual(
    validateAjusteInventarioInput(
      { tipoMovimiento: '5', pesoKg: '10', observacion: 'Corrección' },
      { pesoDisponibleKg: 25 },
    ),
    {},
  );
  assert.deepEqual(
    validateAjusteInventarioInput(
      { tipoMovimiento: '6', pesoKg: '30', observacion: 'Merma' },
      { pesoDisponibleKg: 25 },
    ),
    { pesoKg: 'greaterThanAvailable' },
  );
  assert.deepEqual(
    validateAjusteInventarioInput(
      { tipoMovimiento: '1', pesoKg: '10', observacion: '' },
      { pesoDisponibleKg: 25 },
    ),
    {
      tipoMovimiento: 'invalidType',
      observacion: 'required',
    },
  );
});

test('purchase payload converts values and sends null or one manual incentive', () => {
  assert.deepEqual(
    buildCompraCafePayload(
      compra({
        caficultorId: '7',
        tipoCompraCafeId: '3',
        variedadCafeId: '5',
        pesoInicialKg: '125,5',
        precioCarga: '1000000',
        incentivoModalidad: '2',
        incentivoValor: '12,5',
        observacion: '  Lote uno  ',
      }),
    ),
    {
      caficultorId: 7,
      fechaCompra: today,
      tipoCompraCafeId: 3,
      variedadCafeId: 5,
      pesoInicialKg: 125.5,
      precioCarga: 1_000_000,
      incentivo: { modalidad: 2, valor: 12.5 },
      observacion: 'Lote uno',
    },
  );
  assert.deepEqual(buildCompraCafePayload(compra()).incentivo, null);
  assert.deepEqual(buildCompraCafePayload(compra({ observacion: ' ' })).observacion, null);
});

test('drying payload converts the weight and normalizes the optional date', () => {
  assert.deepEqual(
    buildSecadoCafePayload(
      secado({
        pesoFinalKg: '200,5',
        fechaPesajeFinal: '',
        observacion: '  Secado  ',
      }),
    ),
    {
      fechaRecoleccion: '2026-11-25',
      pesoEntradaKg: 250,
      pesoFinalKg: 200.5,
      fechaPesajeFinal: null,
      observacion: 'Secado',
    },
  );
});

test('inventory adjustment payload converts type and weight', () => {
  assert.deepEqual(
    buildAjusteInventarioPayload({
      tipoMovimiento: '6',
      pesoKg: '1,5',
      observacion: '  Merma  ',
    }),
    {
      tipoMovimiento: 6,
      pesoKg: 1.5,
      observacion: 'Merma',
    },
  );
});
