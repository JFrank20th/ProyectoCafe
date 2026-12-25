import assert from 'node:assert/strict';
import test from 'node:test';

import {
  OBSERVACION_MAX_LENGTH,
  PESO_MAX_DECIMALES,
  buildAjusteInventarioPayload,
  buildCompraCafePayload,
  buildSecadoCafePayload,
  buildUpdateCompraCafePayload,
  compraCafeFormValuesFromDetalle,
  validateAjusteInventarioInput,
  validateCompraCafeInput,
  validateSecadoCafeInput,
  validateUpdateCompraCafeInput,
  type AjusteInventarioFormValues,
  type CompraCafeFormValues,
  type SecadoCafeFormValues,
} from '@/lib/compras/operations';
import type { CompraCafeDetalle } from '@/lib/compras/cafe';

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
    pesoFinalKg: '200',
    completo: false,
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

test('drying validation checks the dried weight and harvest date', () => {
  assert.deepEqual(validateSecadoCafeInput(secado(), 250, today), {});
  assert.deepEqual(
    validateSecadoCafeInput(secado({ pesoFinalKg: '0' }), 250, today),
    { pesoFinalKg: 'invalidWeight' },
  );
  assert.deepEqual(
    validateSecadoCafeInput(secado({ pesoFinalKg: '251' }), 250, today),
    { pesoFinalKg: 'greaterThanInitial' },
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
});

test('drying validation checks the dried weight against the initial weight', () => {
  assert.deepEqual(
    validateSecadoCafeInput(secado({ pesoFinalKg: '' }), {
      pesoInicialKg: 250,
      todayIso: today,
    }),
    { pesoFinalKg: 'required' },
  );
  assert.deepEqual(
    validateSecadoCafeInput(secado({ pesoFinalKg: '251' }), {
      pesoInicialKg: 250,
      todayIso: today,
    }),
    { pesoFinalKg: 'greaterThanInitial' },
  );
  assert.deepEqual(
    validateSecadoCafeInput(secado({ pesoFinalKg: '250' }), {
      pesoInicialKg: 250,
      todayIso: today,
    }),
    {},
  );
  assert.deepEqual(
    validateSecadoCafeInput(secado({ pesoFinalKg: '0' }), {
      pesoInicialKg: 250,
      todayIso: today,
    }),
    { pesoFinalKg: 'invalidWeight' },
  );
  assert.deepEqual(
    validateSecadoCafeInput(secado({ pesoFinalKg: '1.2345' }), {
      pesoInicialKg: 250,
      todayIso: today,
    }),
    { pesoFinalKg: 'tooManyDecimals' },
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

test('drying payload converts the weight, sends the complete flag and normalizes the observation', () => {
  assert.deepEqual(
    buildSecadoCafePayload(
      secado({
        pesoFinalKg: '200,5',
        completo: true,
        observacion: '  Secado  ',
      }),
    ),
    {
      fechaRecoleccion: '2026-11-25',
      pesoFinalKg: 200.5,
      completo: true,
      observacion: 'Secado',
    },
  );
});

test('edit mode reuses purchase validation and builds the update payload', () => {
  const values = compra({
    caficultorId: '9',
    pesoInicialKg: '300,25',
    precioCarga: '1250000',
    incentivoModalidad: '1',
    incentivoValor: '250',
    observacion: '  Compra corregida  ',
  });

  assert.deepEqual(validateUpdateCompraCafeInput(values, today), {});
  assert.deepEqual(
    buildUpdateCompraCafePayload(values),
    buildCompraCafePayload(values),
  );
  assert.deepEqual(buildUpdateCompraCafePayload(values), {
    caficultorId: 9,
    fechaCompra: today,
    tipoCompraCafeId: 2,
    variedadCafeId: 4,
    pesoInicialKg: 300.25,
    precioCarga: 1_250_000,
    incentivo: { modalidad: 1, valor: 250 },
    observacion: 'Compra corregida',
  });
});

test('purchase initial values for editing map a detail DTO', () => {
  const detalle = {
    compraCafeId: 7,
    numeroCompra: 70,
    fechaCompra: '2026-11-20T15:30:00Z',
    caficultorId: 3,
    caficultorNombreAplicado: 'Caficultor',
    caficultorIdentificacionAplicada: '123',
    tipoCompraCafeId: 2,
    tipoCompraCodigoAplicado: 'T2',
    tipoCompraNombreAplicado: 'Tipo',
    variedadCafeId: 4,
    variedadCodigoAplicado: 'V4',
    variedadNombreAplicado: 'Variedad',
    requiereSecadoAplicado: true,
    pesoInicialKg: 125.5,
    pesoFinalKg: 125.5,
    precioCargaAplicado: 1_000_000,
    pesoCargaKgAplicado: 125,
    porcentajePrecioCargaAplicado: 100,
    valorBase: 1_000_000,
    valorIncentivos: 500,
    totalPagar: 1_000_500,
    observacion: 'Observación previa',
    creadoEn: '2026-11-20T15:30:00Z',
    puedeEditarse: true,
    motivoBloqueoEdicion: null,
    puedeAjustarInventario: true,
    motivoBloqueoAjusteInventario: null,
    puedeEliminarse: true,
    motivoBloqueoEliminacion: null,
    incentivos: [
      {
        compraCafeIncentivoId: 1,
        modalidadAplicada: 2,
        valorAplicado: 10,
        montoCalculado: 100_000,
      },
    ],
    secados: [],
    inventario: null,
    movimientosInventario: [],
    eventos: [],
  } satisfies CompraCafeDetalle;

  assert.deepEqual(compraCafeFormValuesFromDetalle(detalle), {
    caficultorId: '3',
    fechaCompra: '2026-11-20',
    tipoCompraCafeId: '2',
    variedadCafeId: '4',
    pesoInicialKg: '125.5',
    precioCarga: '1000000',
    incentivoModalidad: '2',
    incentivoValor: '10',
    observacion: 'Observación previa',
  });

  const sinIncentivo = compraCafeFormValuesFromDetalle({
    ...detalle,
    incentivos: [],
    observacion: null,
  });
  assert.equal(sinIncentivo.incentivoModalidad, '');
  assert.equal(sinIncentivo.incentivoValor, '');
  assert.equal(sinIncentivo.observacion, '');
});

function ajuste(
  patch: Partial<AjusteInventarioFormValues> = {},
): AjusteInventarioFormValues {
  return {
    pesoDisponibleObjetivoKg: '120.5',
    observacion: 'Conteo físico mensual',
    ...patch,
  };
}

test('inventory adjustment validation requires a non-negative target weight and observation', () => {
  assert.deepEqual(validateAjusteInventarioInput(ajuste()), {});
  assert.deepEqual(
    validateAjusteInventarioInput(ajuste({ pesoDisponibleObjetivoKg: '0' })),
    {},
  );
  assert.deepEqual(
    validateAjusteInventarioInput(
      ajuste({ pesoDisponibleObjetivoKg: '' }),
    ),
    { pesoDisponibleObjetivoKg: 'required' },
  );
  assert.deepEqual(
    validateAjusteInventarioInput({
      pesoDisponibleObjetivoKg: '1.25',
      observacion: '0',
    }),
    {},
  );
  assert.deepEqual(
    validateAjusteInventarioInput(
      ajuste({ pesoDisponibleObjetivoKg: '-0.001' }),
    ),
    { pesoDisponibleObjetivoKg: 'invalidWeight' },
  );
  assert.deepEqual(
    validateAjusteInventarioInput(
      ajuste({
        pesoDisponibleObjetivoKg: `1.${'0'.repeat(PESO_MAX_DECIMALES)}1`,
      }),
    ),
    { pesoDisponibleObjetivoKg: 'tooManyDecimals' },
  );
  assert.deepEqual(
    validateAjusteInventarioInput(ajuste({ observacion: '   ' })),
    { observacion: 'required' },
  );
  assert.deepEqual(
    validateAjusteInventarioInput(
      ajuste({ observacion: 'X'.repeat(OBSERVACION_MAX_LENGTH + 1) }),
    ),
    { observacion: 'maxLength' },
  );
});

test('inventory adjustment payload converts the target weight and trims the observation', () => {
  assert.deepEqual(
    buildAjusteInventarioPayload(
      ajuste({
        pesoDisponibleObjetivoKg: '120,5',
        observacion: '  Conteo físico  ',
      }),
    ),
    {
      pesoDisponibleObjetivoKg: 120.5,
      observacion: 'Conteo físico',
    },
  );
});
