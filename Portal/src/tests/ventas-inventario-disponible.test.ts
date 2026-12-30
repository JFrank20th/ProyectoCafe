import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { test } from 'node:test';

import type { ExistenciaCafe } from '@/lib/inventario/cafe';
import {
  agruparExistenciasPorLote,
  calcularPesoNetoKg,
  contarPaquetesDisponibles,
  contarPaquetesLote,
  contarPaquetesPorPresentacion,
  contarPresentacionesDisponibles,
  filtrarExistenciasDisponibles,
  listarLotesConStock,
  listarTiposTuesteDisponibles,
  normalizarTipoTueste,
} from '@/lib/ventas/inventario-disponible';

function existenciaCafe(overrides: Partial<ExistenciaCafe>): ExistenciaCafe {
  return {
    loteCafeExistenciaId: 1,
    loteCafeId: 1,
    presentacionCafeId: 1,
    presentacionCodigo: '250G',
    presentacionNombre: '250 g',
    presentacionEstado: 1,
    tipoCafeId: 1,
    tipoCafeCodigo: 'GRANO',
    tipoCafeNombre: 'Grano',
    tipoCafeEstado: 1,
    cantidadPaquetes: 1,
    pesoUnitarioGramos: 250,
    pesoNetoKg: 0.25,
    ...overrides,
  };
}

test('agrupa existencias por lote y gramaje ordenando por peso unitario', () => {
  const existencias = [
    existenciaCafe({
      loteCafeExistenciaId: 1,
      loteCafeId: 1,
      presentacionCafeId: 2,
      presentacionNombre: '2.500 g',
      pesoUnitarioGramos: 2500,
      cantidadPaquetes: 2,
    }),
    existenciaCafe({
      loteCafeExistenciaId: 2,
      loteCafeId: 1,
      presentacionCafeId: 1,
      presentacionNombre: '250 g',
      pesoUnitarioGramos: 250,
      tipoCafeId: 2,
      tipoCafeCodigo: 'MOLIDO',
      tipoCafeNombre: 'Molido',
      cantidadPaquetes: 4,
    }),
    existenciaCafe({
      loteCafeExistenciaId: 3,
      loteCafeId: 1,
      presentacionCafeId: 1,
      presentacionNombre: '250 g',
      pesoUnitarioGramos: 250,
      tipoCafeId: 1,
      tipoCafeCodigo: 'GRANO',
      tipoCafeNombre: 'Grano',
      cantidadPaquetes: 10,
    }),
  ];
  const lotesReferencia = [
    {
      loteCafeId: 1,
      codigoLote: 'L-2026-0001',
      fechaProduccion: '2026-01-15',
      tipoTuesteCafeNombre: '  Tueste medio  ',
    },
  ];

  const resultado = agruparExistenciasPorLote(existencias, lotesReferencia);

  assert.equal(resultado.length, 1);
  assert.equal(resultado[0].loteCodigo, 'L-2026-0001');
  assert.equal(resultado[0].fechaProduccion, '2026-01-15');
  assert.equal(resultado[0].tipoTuesteCafeNombre, 'Tueste medio');
  assert.deepEqual(
    resultado[0].gramajes.map((gramaje) => gramaje.presentacionNombre),
    ['250 g', '2.500 g'],
  );
  assert.deepEqual(
    resultado[0].gramajes[0].presentaciones.map((presentacion) => ({
      nombre: presentacion.tipoCafeNombre,
      cantidad: presentacion.cantidadPaquetes,
    })),
    [
      { nombre: 'Grano', cantidad: 10 },
      { nombre: 'Molido', cantidad: 4 },
    ],
  );
  assert.equal(contarPresentacionesDisponibles(resultado), 3);
  assert.equal(contarPaquetesLote(resultado[0]), 16);
  assert.equal(contarPaquetesDisponibles(resultado), 16);
  assert.equal(calcularPesoNetoKg(resultado), 8.5);
  assert.deepEqual(
    contarPaquetesPorPresentacion(resultado).map((item) => ({
      nombre: item.presentacionNombre,
      cantidad: item.cantidadPaquetes,
    })),
    [
      { nombre: '250 g', cantidad: 14 },
      { nombre: '2.500 g', cantidad: 2 },
    ],
  );
});

test('calcula totales de paquetes y peso neto entre varios lotes', () => {
  const existencias = [
    existenciaCafe({
      loteCafeExistenciaId: 1,
      loteCafeId: 1,
      cantidadPaquetes: 3,
      pesoUnitarioGramos: 250,
    }),
    existenciaCafe({
      loteCafeExistenciaId: 2,
      loteCafeId: 2,
      presentacionCafeId: 2,
      presentacionNombre: '1.000 g',
      cantidadPaquetes: 2,
      pesoUnitarioGramos: 1000,
    }),
  ];

  const resultado = agruparExistenciasPorLote(existencias, [
    { loteCafeId: 1, codigoLote: 'L-1', fechaProduccion: '2026-01-02' },
    { loteCafeId: 2, codigoLote: 'L-2', fechaProduccion: '2026-01-03' },
  ]);

  assert.equal(contarPaquetesDisponibles(resultado), 5);
  assert.equal(calcularPesoNetoKg(resultado), 2.75);
});

test('separa lotes, ignora existencias en cero y usa el id como respaldo de código', () => {
  const existencias = [
    existenciaCafe({ loteCafeId: 2, cantidadPaquetes: 3 }),
    existenciaCafe({
      loteCafeExistenciaId: 2,
      loteCafeId: 1,
      cantidadPaquetes: 0,
    }),
    existenciaCafe({
      loteCafeExistenciaId: 3,
      loteCafeId: 3,
      cantidadPaquetes: 1,
    }),
  ];
  const lotesReferencia = [
    {
      loteCafeId: 2,
      codigoLote: 'L-2026-0002',
      fechaProduccion: '2026-01-20',
    },
  ];

  const resultado = agruparExistenciasPorLote(existencias, lotesReferencia);

  assert.deepEqual(
    resultado.map((lote) => lote.loteCodigo),
    ['L-2026-0002', '3'],
  );
  assert.equal(contarPresentacionesDisponibles(resultado), 2);
});

test('ordena las tarjetas por fecha de tueste ascendente y deja los lotes sin fecha al final', () => {
  const existencias = [1, 2, 3, 4, 5, 6].map((loteCafeId) =>
    existenciaCafe({ loteCafeExistenciaId: loteCafeId, loteCafeId }),
  );
  const lotesReferencia = [
    { loteCafeId: 1, codigoLote: 'L-B', fechaProduccion: '2026-03-01' },
    { loteCafeId: 2, codigoLote: 'L-A', fechaProduccion: '2026-01-15' },
    { loteCafeId: 3, codigoLote: 'L-D', fechaProduccion: null },
    { loteCafeId: 4, codigoLote: 'L-E', fechaProduccion: '2026-01-15' },
    { loteCafeId: 5, codigoLote: 'L-C', fechaProduccion: 'fecha-invalida' },
    { loteCafeId: 6, codigoLote: 'L-F', fechaProduccion: '2026-02-01T00:00:00Z' },
  ];

  const resultado = agruparExistenciasPorLote(existencias, lotesReferencia);

  assert.deepEqual(
    resultado.map((lote) => lote.loteCodigo),
    ['L-A', 'L-E', 'L-F', 'L-B', 'L-C', 'L-D'],
  );
  assert.equal(resultado[4].fechaProduccion, null);
  assert.equal(resultado[5].fechaProduccion, null);
  assert.equal(resultado[4].tipoTuesteCafeNombre, null);
});

test('mantiene el orden por fecha de tueste al filtrar existencias', () => {
  const existencias = [1, 2, 3].map((loteCafeId) =>
    existenciaCafe({ loteCafeExistenciaId: loteCafeId, loteCafeId }),
  );
  const lotesReferencia = [
    { loteCafeId: 1, codigoLote: 'L-ANTIGUO', fechaProduccion: '2026-01-02' },
    { loteCafeId: 2, codigoLote: 'L-RECIENTE', fechaProduccion: '2026-04-10' },
    { loteCafeId: 3, codigoLote: 'L-MEDIO', fechaProduccion: '2026-02-20' },
  ];

  const todos = agruparExistenciasPorLote(existencias, lotesReferencia);
  const filtradas = agruparExistenciasPorLote(
    existencias.filter((existencia) => existencia.loteCafeId !== 1),
    lotesReferencia,
  );

  assert.deepEqual(
    todos.map((lote) => lote.loteCodigo),
    ['L-ANTIGUO', 'L-MEDIO', 'L-RECIENTE'],
  );
  assert.deepEqual(
    filtradas.map((lote) => lote.loteCodigo),
    ['L-MEDIO', 'L-RECIENTE'],
  );
});

test('suma cantidades si se repite la combinación lote, gramaje y presentación', () => {
  const existencias = [
    existenciaCafe({ loteCafeExistenciaId: 1, cantidadPaquetes: 2 }),
    existenciaCafe({ loteCafeExistenciaId: 2, cantidadPaquetes: 5 }),
  ];

  const resultado = agruparExistenciasPorLote(existencias, []);

  assert.equal(resultado[0].gramajes[0].presentaciones.length, 1);
  assert.equal(resultado[0].gramajes[0].presentaciones[0].cantidadPaquetes, 7);
});

test('lista los tipos de tueste disponibles sin duplicados ni valores vacíos', () => {
  const lotesReferencia = [
    { loteCafeId: 1, codigoLote: 'L-1', tipoTuesteCafeNombre: '  Oscuro  ' },
    { loteCafeId: 2, codigoLote: 'L-2', tipoTuesteCafeNombre: 'Medio' },
    { loteCafeId: 3, codigoLote: 'L-3', tipoTuesteCafeNombre: 'Oscuro' },
    { loteCafeId: 4, codigoLote: 'L-4', tipoTuesteCafeNombre: '   ' },
    { loteCafeId: 5, codigoLote: 'L-5', tipoTuesteCafeNombre: null },
    { loteCafeId: 6, codigoLote: 'L-6', tipoTuesteCafeNombre: 'Claro' },
  ];

  assert.deepEqual(listarTiposTuesteDisponibles(lotesReferencia), [
    'Claro',
    'Medio',
    'Oscuro',
  ]);
  assert.equal(normalizarTipoTueste('  Medio '), 'Medio');
  assert.equal(normalizarTipoTueste('  '), null);
});

test('lista solo los lotes que tienen existencias con stock disponible', () => {
  const lotes = [
    { loteCafeId: 1, codigoLote: 'L-1', extra: 'conserva referencia' },
    { loteCafeId: 2, codigoLote: 'L-2' },
    { loteCafeId: 3, codigoLote: 'L-3' },
    { loteCafeId: 4, codigoLote: 'L-4' },
  ];
  const existencias = [
    existenciaCafe({
      loteCafeExistenciaId: 1,
      loteCafeId: 1,
      cantidadPaquetes: 0,
    }),
    existenciaCafe({
      loteCafeExistenciaId: 2,
      loteCafeId: 1,
      cantidadPaquetes: 2,
    }),
    existenciaCafe({
      loteCafeExistenciaId: 3,
      loteCafeId: 2,
      cantidadPaquetes: -1,
    }),
    existenciaCafe({
      loteCafeExistenciaId: 4,
      loteCafeId: 3,
      cantidadPaquetes: 1,
    }),
  ];

  const resultado = listarLotesConStock(lotes, existencias);

  assert.deepEqual(
    resultado.map((lote) => lote.loteCafeId),
    [1, 3],
  );
  assert.equal(resultado[0], lotes[0]);
  assert.deepEqual(
    lotes.map((lote) => lote.loteCafeId),
    [1, 2, 3, 4],
  );
});

test('listarLotesConStock devuelve una lista vacía si no hay existencias con stock', () => {
  const lotes = [
    { loteCafeId: 1, codigoLote: 'L-1' },
    { loteCafeId: 2, codigoLote: 'L-2' },
  ];

  assert.deepEqual(listarLotesConStock(lotes, []), []);
  assert.deepEqual(
    listarLotesConStock(lotes, [
      existenciaCafe({ loteCafeId: 1, cantidadPaquetes: 0 }),
      existenciaCafe({ loteCafeId: 2, cantidadPaquetes: -3 }),
      existenciaCafe({ loteCafeId: 99, cantidadPaquetes: 5 }),
    ]),
    [],
  );
  assert.deepEqual(listarLotesConStock([], [existenciaCafe({ cantidadPaquetes: 1 })]), []);
});

test('filtrarExistenciasDisponibles aplica OR dentro de cada filtro y AND entre filtros', () => {
  const existencias = [
    existenciaCafe({
      loteCafeExistenciaId: 1,
      loteCafeId: 1,
      presentacionCafeId: 1,
      tipoCafeId: 1,
      cantidadPaquetes: 2,
    }),
    existenciaCafe({
      loteCafeExistenciaId: 2,
      loteCafeId: 1,
      presentacionCafeId: 2,
      tipoCafeId: 2,
      cantidadPaquetes: 3,
    }),
    existenciaCafe({
      loteCafeExistenciaId: 3,
      loteCafeId: 2,
      presentacionCafeId: 1,
      tipoCafeId: 1,
      cantidadPaquetes: 0,
    }),
    existenciaCafe({
      loteCafeExistenciaId: 4,
      loteCafeId: 4,
      presentacionCafeId: 1,
      tipoCafeId: 1,
      cantidadPaquetes: 5,
    }),
  ];
  const permitidos = new Set([1, 2, 4]);
  const tuestePorLote = new Map<number, string | null>([
    [1, 'Medio'],
    [2, 'Oscuro'],
    [4, null],
  ]);

  const sinFiltros = filtrarExistenciasDisponibles(
    existencias,
    permitidos,
    { lotes: [], presentaciones: [], tiposCafe: [], tiposTueste: [] },
    tuestePorLote,
  );
  assert.deepEqual(
    sinFiltros.map((item) => item.loteCafeExistenciaId),
    [1, 2, 4],
  );

  const porPresentacion = filtrarExistenciasDisponibles(
    existencias,
    permitidos,
    { presentaciones: [1, 2] },
    tuestePorLote,
  );
  assert.deepEqual(
    porPresentacion.map((item) => item.loteCafeExistenciaId),
    [1, 2, 4],
  );

  const porTipoCafe = filtrarExistenciasDisponibles(
    existencias,
    permitidos,
    { lotes: [1], tiposCafe: [2] },
    tuestePorLote,
  );
  assert.deepEqual(
    porTipoCafe.map((item) => item.loteCafeExistenciaId),
    [2],
  );

  const porTuesteMulti = filtrarExistenciasDisponibles(
    existencias,
    permitidos,
    { tiposTueste: ['Medio', 'Oscuro'] },
    tuestePorLote,
  );
  assert.deepEqual(
    porTuesteMulti.map((item) => item.loteCafeExistenciaId),
    [1, 2],
  );

  const sinTueste = filtrarExistenciasDisponibles(
    existencias,
    permitidos,
    { lotes: [4], tiposTueste: ['Medio'] },
    tuestePorLote,
  );
  assert.deepEqual(sinTueste, []);
});

test('filtrarExistenciasDisponibles combina selección múltiple de lotes y gramajes', () => {
  const existencias = [
    existenciaCafe({ loteCafeExistenciaId: 1, loteCafeId: 10, presentacionCafeId: 1 }),
    existenciaCafe({ loteCafeExistenciaId: 2, loteCafeId: 10, presentacionCafeId: 2 }),
    existenciaCafe({ loteCafeExistenciaId: 3, loteCafeId: 20, presentacionCafeId: 1 }),
    existenciaCafe({ loteCafeExistenciaId: 4, loteCafeId: 20, presentacionCafeId: 2 }),
    existenciaCafe({ loteCafeExistenciaId: 5, loteCafeId: 30, presentacionCafeId: 1 }),
  ];

  const resultado = filtrarExistenciasDisponibles(
    existencias,
    new Set([10, 20, 30]),
    { lotes: [10, 20], presentaciones: [1] },
    new Map(),
  );

  assert.deepEqual(
    resultado.map((item) => item.loteCafeExistenciaId),
    [1, 3],
  );
  assert.equal(existencias.length, 5);
});

test('la tarjeta de lote muestra siempre la cantidad por presentación y no el total en la esquina', () => {
  const source = readFileSync(
    join(process.cwd(), 'src', 'components', 'ventas', 'lote-inventario-card.tsx'),
    'utf8',
  );

  assert.equal(source.includes('isSingleEntry'), false);
  assert.equal(source.includes('totalPackages'), false);
  assert.match(source, /formatNumber\(locale, presentacion\.cantidadPaquetes\)/);
});

test('el panel usa filtros múltiples y limita las opciones de lote a lotes con stock', () => {
  const source = readFileSync(
    join(process.cwd(), 'src', 'components', 'ventas', 'inventario-disponible-panel.tsx'),
    'utf8',
  );

  assert.match(source, /listarLotesConStock\(traceableLotes, existencias\)/);
  assert.match(source, /filtrarExistenciasDisponibles\(/);
  assert.match(source, /lotesConStock\.map\(\(lote\) =>/);
  assert.match(source, /from '@mui\/material\/Checkbox'/);
  assert.ok((source.match(/\bmultiple\b/g) ?? []).length >= 4);
  assert.equal(source.includes('value="all"'), false);
  assert.match(source, /setLotesFiltro\(\(current\) =>/);

  for (const locale of ['es', 'en', 'fr', 'pt']) {
    const messages = JSON.parse(
      readFileSync(join(process.cwd(), 'messages', `${locale}.json`), 'utf8'),
    ) as { sales?: Record<string, string> };
    assert.equal(messages.sales?.inventoryMoreSelected, '+{count}');
    assert.ok(messages.sales?.filterByCoffeeType);
  }
});
