import assert from 'node:assert/strict';
import test from 'node:test';

import type {
  CompraCafeResumen,
  EstadoCompraCafe,
  EstadoInventarioCompraCafe,
  InventarioCompraCafeResumen,
} from '@/lib/compras/cafe';
import {
  combinarFilas,
  filtrarFilas,
  filtrosVacios,
  type FilaCompraUnificada,
} from '@/lib/compras/unificacion';

function compra(
  overrides: Partial<CompraCafeResumen> = {},
): CompraCafeResumen {
  const compraCafeId = overrides.compraCafeId ?? 1;
  return {
    compraCafeId,
    numeroCompra: overrides.numeroCompra ?? compraCafeId * 10,
    fechaCompra: overrides.fechaCompra ?? '2026-11-20T15:30:00Z',
    caficultorId: overrides.caficultorId ?? 1,
    caficultorNombreAplicado: 'Caficultor',
    caficultorIdentificacionAplicada: '123',
    tipoCompraCafeId: overrides.tipoCompraCafeId ?? 1,
    tipoCompraCodigoAplicado: 'T1',
    tipoCompraNombreAplicado: 'Tipo',
    variedadCafeId: overrides.variedadCafeId ?? 1,
    variedadCodigoAplicado: 'V1',
    variedadNombreAplicado: 'Variedad',
    requiereSecadoAplicado: true,
    pesoInicialKg: 125,
    pesoFinalKg: 125,
    precioCargaAplicado: 1_000_000,
    pesoCargaKgAplicado: 125,
    porcentajePrecioCargaAplicado: 100,
    valorBase: 1_000_000,
    valorIncentivos: 0,
    totalPagar: 1_000_000,
    estado: overrides.estado ?? 1,
    creadoEn: '2026-11-20T15:30:00Z',
    ...overrides,
  };
}

function inventario(
  overrides: Partial<InventarioCompraCafeResumen> = {},
): InventarioCompraCafeResumen {
  const compraCafeId = overrides.compraCafeId ?? 1;
  return {
    compraCafeId,
    numeroCompra: overrides.numeroCompra ?? compraCafeId * 10,
    fechaCompra: overrides.fechaCompra ?? '2026-11-20T15:30:00Z',
    caficultorId: overrides.caficultorId ?? 1,
    caficultorNombreAplicado: 'Caficultor',
    caficultorIdentificacionAplicada: '123',
    tipoCompraCafeId: overrides.tipoCompraCafeId ?? 1,
    tipoCompraCodigoAplicado: 'T1',
    tipoCompraNombreAplicado: 'Tipo',
    variedadCafeId: overrides.variedadCafeId ?? 1,
    variedadCodigoAplicado: 'V1',
    variedadNombreAplicado: 'Variedad',
    requiereSecadoAplicado: true,
    pesoInicialKg: 125,
    pesoEntradaSecadoKg: 0,
    pesoFinalSecadoKg: 125,
    pesoPendienteSecadoKg: 0,
    pesoConsumidoKg: 0,
    pesoAjustadoKg: 0,
    pesoDisponibleKg: 125,
    estado: overrides.estado ?? 1,
    cantidadEtapasSecado: 1,
    creadoEn: '2026-11-20T15:30:00Z',
    ...overrides,
  };
}

function fila(
  compraCafeId: number,
  options: {
    compra?: Partial<CompraCafeResumen> | null;
    inventario?: Partial<InventarioCompraCafeResumen> | null;
  } = {},
): FilaCompraUnificada {
  return {
    compraCafeId,
    compra:
      options.compra === null
        ? null
        : compra({ compraCafeId, ...options.compra }),
    inventario:
      options.inventario === null
        ? null
        : inventario({ compraCafeId, ...options.inventario }),
  };
}

test('combina compras e inventario por compraCafeId conservando el orden', () => {
  const compras = [
    compra({ compraCafeId: 1 }),
    compra({ compraCafeId: 2 }),
    compra({ compraCafeId: 3 }),
  ];
  const inventarios = [
    inventario({ compraCafeId: 3 }),
    inventario({ compraCafeId: 2 }),
    inventario({ compraCafeId: 4 }),
    inventario({ compraCafeId: 5 }),
  ];

  const filas = combinarFilas(compras, inventarios);

  assert.deepEqual(
    filas.map((item) => item.compraCafeId),
    [1, 2, 3, 4, 5],
  );
  assert.equal(filas[0].inventario, null);
  assert.equal(filas[1].compra?.compraCafeId, 2);
  assert.equal(filas[1].inventario?.compraCafeId, 2);
  assert.equal(filas[3].compra, null);
  assert.equal(filas[3].inventario?.compraCafeId, 4);
  assert.equal(filas[4].compra, null);
  assert.equal(filas[4].inventario?.compraCafeId, 5);
});

test('combina cuando solo hay una fuente o faltan ambas', () => {
  const soloCompras = combinarFilas([compra({ compraCafeId: 7 })], null);
  assert.equal(soloCompras.length, 1);
  assert.equal(soloCompras[0].compra?.compraCafeId, 7);
  assert.equal(soloCompras[0].inventario, null);

  const soloInventario = combinarFilas(undefined, [inventario({ compraCafeId: 8 })]);
  assert.equal(soloInventario.length, 1);
  assert.equal(soloInventario[0].compra, null);
  assert.equal(soloInventario[0].inventario?.compraCafeId, 8);

  assert.deepEqual(combinarFilas(), []);
  assert.deepEqual(combinarFilas([], []), []);
});

test('filtrarFilas con filtros vacíos conserva todas las filas', () => {
  const filas = [
    fila(1, { inventario: null }),
    fila(2, { compra: null }),
  ];

  assert.deepEqual(filtrarFilas(filas, filtrosVacios()), filas);
  assert.deepEqual(filtrosVacios(), {
    numero: '',
    caficultorId: 'all',
    tipoCompraCafeId: 'all',
    variedadCafeId: 'all',
    estadoCompra: 'all',
    estadoInventario: 'all',
    fechaDesde: '',
    fechaHasta: '',
    soloDisponibles: false,
  });
});

test('filtra por número ignorando el # inicial y usando la fuente disponible', () => {
  const filas = [
    fila(1, { compra: { numeroCompra: 1042 } }),
    fila(2, { compra: null, inventario: { numeroCompra: 42 } }),
    fila(3, { compra: { numeroCompra: 999 } }),
  ];

  assert.deepEqual(
    filtrarFilas(filas, { ...filtrosVacios(), numero: '  #42 ' }).map(
      (item) => item.compraCafeId,
    ),
    [1, 2],
  );
  assert.deepEqual(
    filtrarFilas(filas, { ...filtrosVacios(), numero: '#999' }).map(
      (item) => item.compraCafeId,
    ),
    [3],
  );
});

test('filtra por caficultor, tipo y variedad usando la fuente disponible', () => {
  const filas = [
    fila(1, {
      compra: { caficultorId: 10, tipoCompraCafeId: 20, variedadCafeId: 30 },
    }),
    fila(2, {
      compra: null,
      inventario: { caficultorId: 11, tipoCompraCafeId: 21, variedadCafeId: 31 },
    }),
    fila(3, {
      compra: { caficultorId: 10, tipoCompraCafeId: 21, variedadCafeId: 31 },
    }),
  ];

  const porCaficultor = filtrarFilas(filas, {
    ...filtrosVacios(),
    caficultorId: '10',
  });
  assert.deepEqual(
    porCaficultor.map((item) => item.compraCafeId),
    [1, 3],
  );

  const porTipo = filtrarFilas(filas, {
    ...filtrosVacios(),
    tipoCompraCafeId: '21',
  });
  assert.deepEqual(
    porTipo.map((item) => item.compraCafeId),
    [2, 3],
  );

  const porVariedad = filtrarFilas(filas, {
    ...filtrosVacios(),
    variedadCafeId: '31',
  });
  assert.deepEqual(
    porVariedad.map((item) => item.compraCafeId),
    [2, 3],
  );
});

test('estadoCompra y estadoInventario filtran de forma independiente', () => {
  const filas = [
    fila(1, {
      compra: { estado: 1 },
      inventario: { estado: 3 },
    }),
    fila(2, {
      compra: { estado: 2 },
      inventario: { estado: 4 },
    }),
    fila(3, {
      compra: null,
      inventario: { estado: 2 },
    }),
    fila(4, {
      compra: { estado: 2 },
      inventario: null,
    }),
  ];

  const estadoCompra1: EstadoCompraCafe = 1;
  assert.deepEqual(
    filtrarFilas(filas, {
      ...filtrosVacios(),
      estadoCompra: `${estadoCompra1}`,
    }).map((item) => item.compraCafeId),
    [1],
  );

  assert.deepEqual(
    filtrarFilas(filas, {
      ...filtrosVacios(),
      estadoCompra: '2',
    }).map((item) => item.compraCafeId),
    [2, 4],
  );

  const estadoInventario4: EstadoInventarioCompraCafe = 4;
  assert.deepEqual(
    filtrarFilas(filas, {
      ...filtrosVacios(),
      estadoInventario: `${estadoInventario4}`,
    }).map((item) => item.compraCafeId),
    [2],
  );

  assert.deepEqual(
    filtrarFilas(filas, {
      ...filtrosVacios(),
      estadoInventario: '2',
    }).map((item) => item.compraCafeId),
    [3],
  );

  assert.deepEqual(
    filtrarFilas(filas, {
      ...filtrosVacios(),
      estadoCompra: '2',
      estadoInventario: '4',
    }).map((item) => item.compraCafeId),
    [2],
  );
});

test('filtra por rango de fechas comparando solo la fecha', () => {
  const filas = [
    fila(1, { compra: { fechaCompra: '2026-11-19T23:59:59Z' } }),
    fila(2, { compra: { fechaCompra: '2026-11-20T00:00:00Z' } }),
    fila(3, { compra: null, inventario: { fechaCompra: '2026-11-21T08:00:00Z' } }),
    fila(4, { compra: { fechaCompra: '2026-11-22T00:00:00Z' } }),
  ];

  assert.deepEqual(
    filtrarFilas(filas, {
      ...filtrosVacios(),
      fechaDesde: '2026-11-20',
      fechaHasta: '2026-11-21',
    }).map((item) => item.compraCafeId),
    [2, 3],
  );

  assert.deepEqual(
    filtrarFilas(filas, {
      ...filtrosVacios(),
      fechaDesde: '2026-11-21',
    }).map((item) => item.compraCafeId),
    [3, 4],
  );

  assert.deepEqual(
    filtrarFilas(filas, {
      ...filtrosVacios(),
      fechaHasta: '2026-11-19',
    }).map((item) => item.compraCafeId),
    [1],
  );
});

test('soloDisponibles exige inventario con peso disponible mayor a 0.001', () => {
  const filas = [
    fila(1, { inventario: { pesoDisponibleKg: 0.001 } }),
    fila(2, { inventario: { pesoDisponibleKg: 0.0011 } }),
    fila(3, { inventario: { pesoDisponibleKg: 0 } }),
    fila(4, { inventario: { pesoDisponibleKg: 10 } }),
    fila(5, { inventario: null }),
  ];

  assert.deepEqual(
    filtrarFilas(filas, { ...filtrosVacios(), soloDisponibles: true }).map(
      (item) => item.compraCafeId,
    ),
    [2, 4],
  );
});

test('excluye filas que no tienen el dato requerido por un filtro activo', () => {
  const filas = [
    fila(1, {
      compra: {
        caficultorId: 10,
        tipoCompraCafeId: 20,
        variedadCafeId: undefined,
        fechaCompra: '',
      },
      inventario: null,
    }),
    fila(2, {
      compra: null,
      inventario: { variedadCafeId: 31, fechaCompra: '' },
    }),
  ];

  assert.deepEqual(
    filtrarFilas(filas, { ...filtrosVacios(), variedadCafeId: '31' }).map(
      (item) => item.compraCafeId,
    ),
    [2],
  );

  assert.deepEqual(
    filtrarFilas(filas, { ...filtrosVacios(), estadoCompra: '1' }).map(
      (item) => item.compraCafeId,
    ),
    [1],
  );

  assert.deepEqual(
    filtrarFilas(filas, { ...filtrosVacios(), estadoInventario: '1' }).map(
      (item) => item.compraCafeId,
    ),
    [2],
  );

  assert.deepEqual(
    filtrarFilas(filas, { ...filtrosVacios(), fechaDesde: '2026-01-01' }).map(
      (item) => item.compraCafeId,
    ),
    [],
  );

  assert.deepEqual(
    filtrarFilas(filas, { ...filtrosVacios(), soloDisponibles: true }).map(
      (item) => item.compraCafeId,
    ),
    [2],
  );
});
