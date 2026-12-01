import assert from 'node:assert/strict';
import test from 'node:test';

import {
  CAFICULTOR_NOMBRE_MAX_LENGTH,
  CATALOGO_CODIGO_MAX_LENGTH,
  CATALOGO_NOMBRE_MAX_LENGTH,
  NUMERO_IDENTIFICACION_MAX_LENGTH,
  TIPO_IDENTIFICACION_MAX_LENGTH,
  buildCaficultorPayload,
  buildTipoCompraCafePayload,
  buildVariedadCafePayload,
  catalogoCompraCafePath,
  toTipoCompraCafeRow,
  toVariedadCafeRow,
  validateCaficultorInput,
  validateTipoCompraCafeInput,
  validateVariedadCafeInput,
  type CaficultorFormValues,
  type TipoCompraCafeFormValues,
  type VariedadCafeFormValues,
} from '@/lib/compras/catalogos';

function caficultor(
  patch: Partial<CaficultorFormValues> = {},
): CaficultorFormValues {
  return {
    tipoIdentificacion: 'CC',
    numeroIdentificacion: '123456',
    nombre: 'María Caficultora',
    telefono: '3001234567',
    vereda: 'La Esperanza',
    finca: 'El Paraíso',
    observacion: '',
    estado: 1,
    ...patch,
  };
}

function tipo(
  patch: Partial<TipoCompraCafeFormValues> = {},
): TipoCompraCafeFormValues {
  return {
    codigo: 'lavado',
    nombre: 'Café lavado',
    requiereSecado: true,
    porcentajePrecioCarga: '50',
    estado: 1,
    ...patch,
  };
}

function variedad(
  patch: Partial<VariedadCafeFormValues> = {},
): VariedadCafeFormValues {
  return {
    codigo: 'castillo',
    nombre: 'Castillo',
    estado: 1,
    ...patch,
  };
}

test('caficultor validation accepts a complete record and enforces limits', () => {
  assert.deepEqual(validateCaficultorInput(caficultor()), {});
  assert.deepEqual(
    validateCaficultorInput(caficultor({ tipoIdentificacion: ' ' })),
    { tipoIdentificacion: 'required' },
  );
  assert.deepEqual(
    validateCaficultorInput(
      caficultor({
        tipoIdentificacion: 'X'.repeat(TIPO_IDENTIFICACION_MAX_LENGTH + 1),
      }),
    ),
    { tipoIdentificacion: 'maxLength' },
  );
  assert.deepEqual(
    validateCaficultorInput(
      caficultor({
        numeroIdentificacion: 'X'.repeat(NUMERO_IDENTIFICACION_MAX_LENGTH + 1),
      }),
    ),
    { numeroIdentificacion: 'maxLength' },
  );
  assert.deepEqual(
    validateCaficultorInput(
      caficultor({ nombre: 'X'.repeat(CAFICULTOR_NOMBRE_MAX_LENGTH + 1) }),
    ),
    { nombre: 'maxLength' },
  );
  assert.deepEqual(
    validateCaficultorInput(caficultor({ estado: 3 as 1 | 2 })),
    { estado: 'invalidState' },
  );
});

test('type validation requires code and name with their maximum lengths', () => {
  assert.deepEqual(validateTipoCompraCafeInput(tipo()), {});
  assert.deepEqual(validateTipoCompraCafeInput(tipo({ codigo: ' ' })), {
    codigo: 'required',
  });
  assert.deepEqual(validateTipoCompraCafeInput(tipo({ nombre: '' })), {
    nombre: 'required',
  });
  assert.deepEqual(
    validateTipoCompraCafeInput(
      tipo({ codigo: 'X'.repeat(CATALOGO_CODIGO_MAX_LENGTH + 1) }),
    ),
    { codigo: 'maxLength' },
  );
  assert.deepEqual(
    validateTipoCompraCafeInput(
      tipo({ nombre: 'X'.repeat(CATALOGO_NOMBRE_MAX_LENGTH + 1) }),
    ),
    { nombre: 'maxLength' },
  );
});

test('type validation checks the percentage of the load price', () => {
  assert.deepEqual(validateTipoCompraCafeInput(tipo()), {});
  assert.deepEqual(
    validateTipoCompraCafeInput(tipo({ porcentajePrecioCarga: '' })),
    { porcentajePrecioCarga: 'required' },
  );
  assert.deepEqual(
    validateTipoCompraCafeInput(tipo({ porcentajePrecioCarga: '0' })),
    { porcentajePrecioCarga: 'invalidPercentage' },
  );
  assert.deepEqual(
    validateTipoCompraCafeInput(tipo({ porcentajePrecioCarga: '-1' })),
    { porcentajePrecioCarga: 'invalidPercentage' },
  );
  assert.deepEqual(
    validateTipoCompraCafeInput(tipo({ porcentajePrecioCarga: '100.0001' })),
    { porcentajePrecioCarga: 'percentageTooHigh' },
  );
  assert.deepEqual(
    validateTipoCompraCafeInput(tipo({ porcentajePrecioCarga: '50.00001' })),
    { porcentajePrecioCarga: 'percentageTooManyDecimals' },
  );
  assert.deepEqual(
    validateTipoCompraCafeInput(tipo({ porcentajePrecioCarga: '100' })),
    {},
  );
});

test('variety validation requires code, name and a valid state', () => {
  assert.deepEqual(validateVariedadCafeInput(variedad()), {});
  assert.deepEqual(validateVariedadCafeInput(variedad({ codigo: ' ' })), {
    codigo: 'required',
  });
  assert.deepEqual(validateVariedadCafeInput(variedad({ nombre: '' })), {
    nombre: 'required',
  });
  assert.deepEqual(
    validateVariedadCafeInput(
      variedad({ codigo: 'X'.repeat(CATALOGO_CODIGO_MAX_LENGTH + 1) }),
    ),
    { codigo: 'maxLength' },
  );
  assert.deepEqual(
    validateVariedadCafeInput(variedad({ estado: 3 as 1 | 2 })),
    { estado: 'invalidState' },
  );
});

test('catalog payloads trim, normalize codes and convert numeric fields', () => {
  assert.deepEqual(
    buildCaficultorPayload(
      caficultor({
        tipoIdentificacion: ' cc ',
        numeroIdentificacion: ' 123 ',
        nombre: '  María  ',
        telefono: ' ',
        observacion: '  Nota  ',
        estado: 2,
      }),
    ),
    {
      tipoIdentificacion: 'CC',
      numeroIdentificacion: '123',
      nombre: 'María',
      telefono: null,
      vereda: 'La Esperanza',
      finca: 'El Paraíso',
      observacion: 'Nota',
      estado: 2,
    },
  );
  assert.deepEqual(
    buildTipoCompraCafePayload(
      tipo({
        codigo: ' lavado ',
        nombre: ' Lavado ',
        porcentajePrecioCarga: '50',
      }),
    ),
    {
      codigo: 'LAVADO',
      nombre: 'Lavado',
      requiereSecado: true,
      porcentajePrecioCarga: 50,
      estado: 1,
    },
  );
  assert.deepEqual(
    buildVariedadCafePayload(
      variedad({ codigo: ' castillo ', nombre: ' Castillo ', estado: 2 }),
    ),
    {
      codigo: 'CASTILLO',
      nombre: 'Castillo',
      estado: 2,
    },
  );
});

test('catalog row mappers expose the fields used by the purchase panels', () => {
  assert.deepEqual(
    toTipoCompraCafeRow({
      tipoCompraCafeId: 1,
      codigo: 'LAVADO',
      nombre: 'Café lavado',
      requiereSecado: true,
      porcentajePrecioCarga: 50,
      estado: 1,
      creadoEn: '2026-11-01T00:00:00',
    }),
    {
      id: 1,
      codigo: 'LAVADO',
      nombre: 'Café lavado',
      estado: 1,
      actualizadoEn: undefined,
      requiereSecado: true,
      porcentajePrecioCarga: 50,
    },
  );

  const variedadRow = toVariedadCafeRow({
    variedadCafeId: 8,
    codigo: 'CASTILLO',
    nombre: 'Castillo',
    estado: 1,
    creadoEn: '2026-11-01T00:00:00',
  });
  assert.equal(variedadRow.id, 8);
  assert.equal(variedadRow.codigo, 'CASTILLO');
  assert.equal(variedadRow.nombre, 'Castillo');
});

test('catalog paths follow the HTTP contract', () => {
  assert.equal(catalogoCompraCafePath('caficultor'), '/api/v1/compras/caficultores');
  assert.equal(catalogoCompraCafePath('tipoCompra'), '/api/v1/compras/tipos-compra');
  assert.equal(catalogoCompraCafePath('variedad'), '/api/v1/compras/variedades');
});
