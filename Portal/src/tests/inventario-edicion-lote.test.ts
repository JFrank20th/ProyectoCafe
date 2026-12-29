import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import test from 'node:test';

import { ApiError } from '@/lib/api/client';
import {
  loteTieneVentasActivas,
  puedoEditarLote,
  puedoEliminarLote,
  type LoteCafeResumen,
} from '@/lib/inventario/cafe';
import {
  LOTE_CODE_MAX_LENGTH,
  buildEditarLotePayload,
  calcularFechaVencimiento,
  resolveEditarLoteError,
  validateEditarLoteInput,
} from '@/lib/inventario/operations';
import { isAllowedBackendRoute } from '@/lib/server/backend-proxy';

function readSource(...pathParts: string[]): string {
  return readFileSync(join(process.cwd(), ...pathParts), 'utf8');
}

const loteBase: LoteCafeResumen = {
  loteCafeId: 1,
  codigoLote: 'LOTE-2026-001',
  fechaProduccion: '2026-01-11T00:00:00Z',
  estado: 1,
  creadoEn: '2026-01-11T00:00:00Z',
  totalPaquetes: 10,
  totalPesoNetoKg: 10,
  puedeEditarLote: true,
};

test('validación de edición de lote exige código y fecha de tueste válidos', () => {
  const today = '2026-06-15';

  assert.deepEqual(
    validateEditarLoteInput(
      { codigoLote: '  lote-001  ', fechaProduccion: '2026-06-15' },
      today,
    ),
    {},
  );

  assert.deepEqual(
    validateEditarLoteInput({ codigoLote: '   ', fechaProduccion: '' }, today),
    { codigoLote: 'required', fechaProduccion: 'required' },
  );
  assert.equal(
    validateEditarLoteInput(
      { codigoLote: 'A'.repeat(LOTE_CODE_MAX_LENGTH + 1), fechaProduccion: '2026-06-01' },
      today,
    ).codigoLote,
    'maxLength',
  );
  assert.equal(
    validateEditarLoteInput(
      { codigoLote: 'LOTE-1', fechaProduccion: '2026-02-30' },
      today,
    ).fechaProduccion,
    'invalidDate',
  );
  assert.equal(
    validateEditarLoteInput(
      { codigoLote: 'LOTE-1', fechaProduccion: '2026-06-16' },
      today,
    ).fechaProduccion,
    'futureDate',
  );
});

test('payload de edición normaliza código y envía solo código y fecha de tueste', () => {
  assert.deepEqual(
    buildEditarLotePayload({
      codigoLote: '  lote-nuevo-01  ',
      fechaProduccion: ' 2026-03-05 ',
    }),
    {
      codigoLote: 'LOTE-NUEVO-01',
      fechaProduccion: '2026-03-05',
    },
  );
});

test('la vista previa de vencimiento suma tres meses a la fecha de tueste', () => {
  assert.equal(calcularFechaVencimiento('2026-01-31'), '2026-04-30');
  assert.equal(calcularFechaVencimiento('2026-11-30'), '2027-02-28');
  assert.equal(calcularFechaVencimiento(''), '');
});

test('errores de edición de lote conservan mensaje 400 y traducen 403/404/409', () => {
  const messages = {
    conflict: 'conflicto',
    forbidden: 'prohibido',
    notFound: 'no-encontrado',
    validation: 'validacion',
  };

  assert.equal(
    resolveEditarLoteError(
      new ApiError('Ya existe un lote con ese código.', 400),
      'fallback',
      messages,
    ),
    'Ya existe un lote con ese código.',
  );
  assert.equal(
    resolveEditarLoteError(new ApiError('', 400), 'fallback', messages),
    'validacion',
  );
  assert.equal(
    resolveEditarLoteError(new ApiError('x', 403), 'fallback', messages),
    'prohibido',
  );
  assert.equal(
    resolveEditarLoteError(new ApiError('x', 404), 'fallback', messages),
    'no-encontrado',
  );
  assert.equal(
    resolveEditarLoteError(new ApiError('x', 409), 'fallback', messages),
    'conflicto',
  );
});

test('puedoEditarLote exige estado activo o agotado y puedeEditarLote true', () => {
  assert.equal(puedoEditarLote(loteBase), true);
  assert.equal(puedoEditarLote({ ...loteBase, puedeEditarLote: false }), false);
  assert.equal(puedoEditarLote({ ...loteBase, puedeEditarLote: undefined }), false);
  assert.equal(puedoEditarLote({ ...loteBase, estado: 2 }), true);
  assert.equal(puedoEditarLote({ ...loteBase, estado: 3 }), false);
  assert.equal(puedoEditarLote({ ...loteBase, estado: 4 }), false);
});

test('el proxy del BFF permite PUT en el detalle de lote', () => {
  assert.equal(isAllowedBackendRoute('/api/v1/inventario/lotes/42', 'PUT'), true);
  assert.equal(isAllowedBackendRoute('/api/v1/inventario/lotes/42', 'GET'), true);
  assert.equal(isAllowedBackendRoute('/api/v1/inventario/lotes/42', 'DELETE'), true);
});

test('el diálogo de edición de lote precarga, valida, previsualiza vencimiento y envía PUT', () => {
  const source = readSource(
    'src',
    'components',
    'inventario',
    'editar-lote-dialog.tsx',
  );

  assert.match(source, /method:\s*'PUT'/);
  assert.match(source, /\/api\/v1\/inventario\/lotes\/\$\{lote\.loteCafeId\}/);
  assert.match(source, /buildEditarLotePayload/);
  assert.match(source, /validateEditarLoteInput/);
  assert.match(source, /calcularFechaVencimiento/);
  assert.match(source, /todayBusinessDate/);
  assert.match(source, /LOTE_CODE_MAX_LENGTH/);
  assert.match(source, /readOnly:\s*true/);
  assert.match(source, /resolveEditarLoteError/);
  assert.match(source, /onUpdated\(updated\)/);
  assert.match(source, /editLoteTitle/);
  assert.match(source, /editLoteExpirationHelp/);
  assert.match(source, /loteTieneVentasActivas/);
  assert.match(source, /tieneVentasActivas \? \([\s\S]*?editLoteActiveSalesWarning[\s\S]*?\) : null/);
  assert.doesNotMatch(source, /observacion/i);
});

test('la edición de lote con ventas activas advierte el recálculo sin agregar campos', () => {
  const loteConVentasActivas: LoteCafeResumen = {
    ...loteBase,
    puedeEliminarse: false,
    motivosNoEliminarLote: ['VentaActiva'],
  };

  assert.equal(loteTieneVentasActivas(loteConVentasActivas), true);
  assert.equal(puedoEditarLote(loteConVentasActivas), true);
  assert.equal(puedoEliminarLote(loteConVentasActivas), false);

  const source = readSource(
    'src',
    'components',
    'inventario',
    'editar-lote-dialog.tsx',
  );
  assert.match(source, /editLoteActiveSalesWarning/);
  assert.match(
    source,
    /buildEditarLotePayload\(\{ codigoLote, fechaProduccion \}\)/,
  );
  assert.doesNotMatch(source, /<TextField[\s\S]*?(activeSales|tieneVentasActivas)/);
});

test('el detalle muestra Editar lote solo con permiso y elegibilidad y la página actualiza listado y detalle', () => {
  const pageSource = readSource(
    'src',
    'app',
    'inventario',
    'CafeTostado',
    'page.tsx',
  );
  const dialogSource = readSource(
    'src',
    'components',
    'inventario',
    'lote-cafe-detalle-dialog.tsx',
  );

  assert.match(dialogSource, /canEditLotes/);
  assert.match(dialogSource, /onEditLote/);
  assert.match(dialogSource, /lote\.puedeEditarLote === true/);
  assert.match(dialogSource, /puedoEditarLote\(lote\)/);
  assert.match(dialogSource, /ti\('editLoteAction'\)/);

  assert.match(pageSource, /puedoEditarLote/);
  assert.match(pageSource, /canEditLotes=\{canEditLotes\}/);
  assert.match(pageSource, /onEditLote=\{openEditLoteDialog\}/);
  assert.match(pageSource, /selectedLote\.puedeEditarLote !== true/);
  assert.match(pageSource, /<EditarLoteDialog/);
  assert.match(pageSource, /onUpdated=\{onLoteActualizado\}/);
  assert.match(pageSource, /setItems\(\(current\)/);
  assert.match(pageSource, /loadLotes\(\)/);
  assert.match(pageSource, /\/api\/v1\/inventario\/lotes\/\$\{lote\.loteCafeId\}/);
});

test('tras guardar lote se recargan detalle y listado y se invalida la caché de costos', () => {
  const source = readSource(
    'src',
    'app',
    'inventario',
    'CafeTostado',
    'page.tsx',
  );

  assert.match(
    source,
    /function onLoteActualizado[\s\S]*?invalidateApiCache\(\)[\s\S]*?\/api\/v1\/inventario\/lotes\/\$\{lote\.loteCafeId\}[\s\S]*?cache:\s*'reload'[\s\S]*?loadLotes\(\)/,
  );
});

test('los textos de edición de lote existen en los cuatro idiomas', () => {
  const keys = [
    'editLoteAction',
    'editLoteTitle',
    'editLoteExpirationHelp',
    'editLoteActiveSalesWarning',
    'editLoteValidationSummary',
    'editLoteError',
    'editLoteSuccess',
    'editLoteSubmit',
    'editLoteSaving',
  ];

  for (const locale of ['es', 'en', 'fr', 'pt']) {
    const messages = JSON.parse(readSource('messages', `${locale}.json`)) as {
      inventory: Record<string, string>;
    };

    for (const key of keys) {
      assert.equal(
        typeof messages.inventory[key],
        'string',
        `${locale}.inventory.${key}`,
      );
      assert.ok(
        messages.inventory[key].trim().length > 0,
        `${locale}.inventory.${key} no debe estar vacío`,
      );
    }
  }
});
