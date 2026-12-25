import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import test from 'node:test';

import {
  derivarEstadoUnificadoCompra,
  estadoUnificadoKey,
  type CompraCafeDetalle,
  type InventarioCompraCafeDetalle,
  type InventarioCompraCafeResumen,
} from '@/lib/compras/cafe';
import {
  esDetalleCompraCafe,
  normalizarDetalleCompraUnificado,
} from '@/lib/compras/detalle-unificado';

function inventarioResumen(
  overrides: Partial<InventarioCompraCafeResumen> = {},
): InventarioCompraCafeResumen {
  const compraCafeId = overrides.compraCafeId ?? 7;
  return {
    compraCafeId,
    numeroCompra: 70,
    fechaCompra: '2026-11-20T15:30:00Z',
    caficultorId: 1,
    caficultorNombreAplicado: 'Caficultor',
    caficultorIdentificacionAplicada: '123',
    tipoCompraCafeId: 1,
    tipoCompraCodigoAplicado: 'T1',
    tipoCompraNombreAplicado: 'Tipo',
    variedadCafeId: 1,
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
    estado: 1,
    cantidadEtapasSecado: 0,
    creadoEn: '2026-11-20T15:30:00Z',
    ...overrides,
  };
}

function compraDetalle(
  overrides: Partial<CompraCafeDetalle> = {},
): CompraCafeDetalle {
  return {
    compraCafeId: 7,
    numeroCompra: 70,
    fechaCompra: '2026-11-20T15:30:00Z',
    caficultorId: 1,
    caficultorNombreAplicado: 'Caficultor',
    caficultorIdentificacionAplicada: '123',
    tipoCompraCafeId: 1,
    tipoCompraCodigoAplicado: 'T1',
    tipoCompraNombreAplicado: 'Tipo',
    variedadCafeId: 1,
    variedadCodigoAplicado: 'V1',
    variedadNombreAplicado: 'Variedad',
    requiereSecadoAplicado: true,
    pesoInicialKg: 125,
    pesoFinalKg: 125,
    precioCargaAplicado: 1_000_000,
    pesoCargaKgAplicado: 125,
    porcentajePrecioCargaAplicado: 100,
    valorBase: 1_000_000,
    valorIncentivos: 50_000,
    totalPagar: 1_050_000,
    estado: 1,
    observacion: 'Observación de la compra',
    creadoEn: '2026-11-20T15:30:00Z',
    puedeEliminarse: true,
    motivoBloqueoEliminacion: null,
    incentivos: [
      {
        compraCafeIncentivoId: 3,
        modalidadAplicada: 1,
        valorAplicado: 400,
        montoCalculado: 50_000,
      },
    ],
    secados: [
      {
        secadoCompraCafeId: 9,
        compraCafeId: 7,
        fechaRecoleccion: '2026-11-21',
        pesoFinalKg: 100,
        completo: true,
        reduccionKg: 25,
        reduccionPorcentaje: 20,
        creadoEn: '2026-11-21T10:00:00Z',
      },
    ],
    inventario: inventarioResumen(),
    movimientosInventario: [
      {
        movimientoInventarioCompraCafeId: 11,
        compraCafeId: 7,
        tipoMovimiento: 1,
        pesoKg: 125,
        fechaMovimiento: '2026-11-20T15:30:00Z',
        referencia: 'Compra 70',
        observacion: 'Entrada inicial',
        creadoEn: '2026-11-20T15:30:00Z',
      },
    ],
    consumosLote: [
      {
        movimientoInventarioCompraCafeId: 12,
        loteCafeId: 5,
        codigoLote: 'L-005',
        pesoKg: 10,
        fechaMovimiento: '2026-11-22T09:00:00Z',
        esMezcla: false,
      },
    ],
    eventos: [
      {
        compraCafeEventoId: 2,
        tipoEvento: 2,
        fechaEvento: '2026-11-21T10:00:00Z',
        descripcion: 'Secado',
      },
      {
        compraCafeEventoId: 1,
        tipoEvento: 1,
        fechaEvento: '2026-11-20T15:30:00Z',
        descripcion: 'Registro',
      },
    ],
    ...overrides,
  };
}

function inventarioDetalle(
  overrides: Partial<InventarioCompraCafeDetalle> = {},
): InventarioCompraCafeDetalle {
  return {
    inventario: inventarioResumen(),
    secados: [
      {
        secadoCompraCafeId: 9,
        compraCafeId: 7,
        fechaRecoleccion: '2026-11-21',
        pesoFinalKg: 100,
        completo: true,
        reduccionKg: 25,
        reduccionPorcentaje: 20,
        creadoEn: '2026-11-21T10:00:00Z',
      },
    ],
    movimientos: [
      {
        movimientoInventarioCompraCafeId: 11,
        compraCafeId: 7,
        tipoMovimiento: 1,
        pesoKg: 125,
        fechaMovimiento: '2026-11-20T15:30:00Z',
        referencia: 'Compra 70',
        observacion: 'Entrada inicial',
        creadoEn: '2026-11-20T15:30:00Z',
      },
    ],
    eventos: [
      {
        compraCafeEventoId: 1,
        tipoEvento: 1,
        fechaEvento: '2026-11-20T15:30:00Z',
        descripcion: 'Registro',
      },
    ],
    ...overrides,
  };
}

test('detecta el origen según la forma del DTO', () => {
  assert.equal(esDetalleCompraCafe(compraDetalle()), true);
  assert.equal(esDetalleCompraCafe(inventarioDetalle()), false);
});

test('normaliza el detalle de origen compras con todas sus secciones', () => {
  const dto = compraDetalle();
  const normalizado = normalizarDetalleCompraUnificado(dto);

  assert.equal(normalizado.origen, 'compras');
  assert.deepEqual(normalizado.general, {
    compraCafeId: 7,
    numeroCompra: 70,
    fechaCompra: '2026-11-20T15:30:00Z',
    caficultorNombreAplicado: 'Caficultor',
    caficultorIdentificacionAplicada: '123',
    tipoCompraNombreAplicado: 'Tipo',
    tipoCompraCodigoAplicado: 'T1',
    variedadNombreAplicado: 'Variedad',
    variedadCodigoAplicado: 'V1',
    requiereSecadoAplicado: true,
    pesoInicialKg: 125,
    estadoCompra: 1,
    observacion: 'Observación de la compra',
  });
  assert.deepEqual(normalizado.liquidacion, {
    precioCargaAplicado: 1_000_000,
    pesoCargaKgAplicado: 125,
    porcentajePrecioCargaAplicado: 100,
    valorBase: 1_000_000,
    incentivos: dto.incentivos,
    valorIncentivos: 50_000,
    totalPagar: 1_050_000,
  });
  assert.equal(normalizado.inventario?.compraCafeId, 7);
  assert.deepEqual(normalizado.secados, dto.secados);
  assert.deepEqual(normalizado.movimientos, dto.movimientosInventario);
  assert.deepEqual(normalizado.consumosLote, dto.consumosLote);
  assert.deepEqual(normalizado.eventos, dto.eventos);
  assert.deepEqual(normalizado.eliminacion, {
    puedeEliminarse: true,
    motivoBloqueoEliminacion: null,
  });
});

test('normaliza el detalle de origen inventario sin fabricar liquidación ni eliminación', () => {
  const dto = inventarioDetalle();
  const normalizado = normalizarDetalleCompraUnificado(dto);

  assert.equal(normalizado.origen, 'inventario');
  assert.deepEqual(normalizado.general, {
    compraCafeId: 7,
    numeroCompra: 70,
    fechaCompra: '2026-11-20T15:30:00Z',
    caficultorNombreAplicado: 'Caficultor',
    caficultorIdentificacionAplicada: '123',
    tipoCompraNombreAplicado: 'Tipo',
    tipoCompraCodigoAplicado: 'T1',
    variedadNombreAplicado: 'Variedad',
    variedadCodigoAplicado: 'V1',
    requiereSecadoAplicado: true,
    pesoInicialKg: 125,
  });
  assert.equal(normalizado.inventario?.compraCafeId, 7);
  assert.deepEqual(normalizado.secados, dto.secados);
  assert.deepEqual(normalizado.movimientos, dto.movimientos);
  assert.deepEqual(normalizado.consumosLote, []);
  assert.deepEqual(normalizado.eventos, []);

  assert.equal(normalizado.liquidacion, undefined);
  assert.equal('liquidacion' in normalizado, false);
  assert.equal(normalizado.eliminacion, undefined);
  assert.equal('eliminacion' in normalizado, false);
  assert.equal('estadoCompra' in normalizado.general, false);
  assert.equal('observacion' in normalizado.general, false);
});

test('conserva listas vacías y valores opcionales del origen compras', () => {
  const normalizado = normalizarDetalleCompraUnificado(
    compraDetalle({
      inventario: null,
      consumosLote: undefined,
      eventos: [],
      secados: [],
      movimientosInventario: [],
      incentivos: [],
      puedeEliminarse: false,
      motivoBloqueoEliminacion: 2,
    }),
  );

  assert.equal(normalizado.origen, 'compras');
  assert.equal(normalizado.inventario, null);
  assert.deepEqual(normalizado.consumosLote, []);
  assert.deepEqual(normalizado.eventos, []);
  assert.deepEqual(normalizado.secados, []);
  assert.deepEqual(normalizado.movimientos, []);
  assert.deepEqual(normalizado.liquidacion?.incentivos, []);
  assert.deepEqual(normalizado.eliminacion, {
    puedeEliminarse: false,
    motivoBloqueoEliminacion: 2,
  });
});

test('no muta las listas originales del DTO', () => {
  const dto = compraDetalle();
  const normalizado = normalizarDetalleCompraUnificado(dto);

  assert.notEqual(normalizado.secados, dto.secados);
  assert.notEqual(normalizado.eventos, dto.eventos);
  assert.notEqual(normalizado.movimientos, dto.movimientosInventario);
  assert.notEqual(normalizado.consumosLote, dto.consumosLote);
  assert.notEqual(normalizado.liquidacion?.incentivos, dto.incentivos);
});

test('deriva el estado contextual del detalle según secado e inventario', () => {
  const sinSecado = normalizarDetalleCompraUnificado(
    compraDetalle({
      requiereSecadoAplicado: false,
      inventario: inventarioResumen({
        requiereSecadoAplicado: false,
        estado: 3,
      }),
    }),
  );
  const estadoSinSecado = derivarEstadoUnificadoCompra(
    sinSecado.general.requiereSecadoAplicado,
    sinSecado.inventario?.estado,
  );
  assert.equal(sinSecado.general.requiereSecadoAplicado, false);
  assert.equal(sinSecado.inventario?.estado, 3);
  assert.equal(estadoSinSecado, 'disponible');
  assert.equal(estadoUnificadoKey(estadoSinSecado!), 'inventoryStateAvailable');

  const secadoIncompleto = normalizarDetalleCompraUnificado(
    inventarioDetalle({
      inventario: inventarioResumen({
        requiereSecadoAplicado: true,
        estado: 2,
      }),
    }),
  );
  assert.equal(
    derivarEstadoUnificadoCompra(
      secadoIncompleto.general.requiereSecadoAplicado,
      secadoIncompleto.inventario?.estado,
    ),
    'enSecado',
  );

  const secadoCompleto = normalizarDetalleCompraUnificado(
    compraDetalle({
      requiereSecadoAplicado: true,
      inventario: inventarioResumen({
        requiereSecadoAplicado: true,
        estado: 3,
      }),
    }),
  );
  assert.equal(
    derivarEstadoUnificadoCompra(
      secadoCompleto.general.requiereSecadoAplicado,
      secadoCompleto.inventario?.estado,
    ),
    'secadoCompletado',
  );
  assert.equal(
    derivarEstadoUnificadoCompra(
      secadoCompleto.general.requiereSecadoAplicado,
      undefined,
    ),
    null,
  );
});

test('el diálogo de detalle solo carga el endpoint de compras y no depende del permiso de inventario', () => {
  const source = readFileSync(
    join(
      process.cwd(),
      'src/components/compras/compra-cafe-detalle-unificado-dialog.tsx',
    ),
    'utf8',
  );

  assert.match(source, /COMPRAS_CAFE_PATH/);
  assert.doesNotMatch(source, /INVENTARIO_CAFE_PATH/);
  assert.doesNotMatch(source, /Compras\.Inventario/);
  assert.doesNotMatch(source, /canViewInventario/);
});
