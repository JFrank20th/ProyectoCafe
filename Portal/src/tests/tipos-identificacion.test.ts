import assert from 'node:assert/strict';
import test from 'node:test';

import {
  TIPOS_IDENTIFICACION_COLOMBIA,
  TIPO_IDENTIFICACION_PREDETERMINADO,
  formatearTipoIdentificacion,
  normalizarTipoIdentificacion,
  obtenerTipoIdentificacion,
} from '@/lib/tipos-identificacion';

test('catalog lists the official Colombian identification types and defaults to CC', () => {
  assert.deepEqual(
    TIPOS_IDENTIFICACION_COLOMBIA.map((opcion) => opcion.codigo),
    ['CC', 'CE', 'TI', 'NIT', 'PPT', 'PA'],
  );
  assert.deepEqual(
    TIPOS_IDENTIFICACION_COLOMBIA.map((opcion) => opcion.nombre),
    [
      'Cédula de ciudadanía',
      'Cédula de extranjería',
      'Tarjeta de identidad',
      'Número de Identificación Tributaria',
      'Permiso por Protección Temporal',
      'Pasaporte',
    ],
  );
  assert.equal(TIPO_IDENTIFICACION_PREDETERMINADO, 'CC');
});

test('identification type lookup is case-insensitive and ignores unknown values', () => {
  assert.equal(
    obtenerTipoIdentificacion(' cc ')?.nombre,
    'Cédula de ciudadanía',
  );
  assert.equal(normalizarTipoIdentificacion(' ppt '), 'PPT');
  assert.equal(obtenerTipoIdentificacion('NIT')?.codigo, 'NIT');
  assert.equal(obtenerTipoIdentificacion('XYZ'), undefined);
  assert.equal(obtenerTipoIdentificacion('   '), undefined);
});

test('identification type labels show the code together with the official name', () => {
  assert.equal(
    formatearTipoIdentificacion({
      codigo: 'NIT',
      nombre: 'Número de Identificación Tributaria',
    }),
    'NIT — Número de Identificación Tributaria',
  );
});
