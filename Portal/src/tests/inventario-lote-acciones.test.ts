import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import test from 'node:test';

import {
  MOTIVOS_NO_ELEGIBILIDAD_LOTE_CAFE,
  motivoNoElegibilidadLoteKey,
  motivosNoElegibilidadLoteKeys,
  puedoEditarLote,
  puedoEditarMateriaPrima,
  puedoEliminarLote,
  type LoteCafeResumen,
} from '@/lib/inventario/cafe';

function readSource(...pathParts: string[]): string {
  return readFileSync(join(process.cwd(), ...pathParts), 'utf8');
}

const loteElegible: LoteCafeResumen = {
  loteCafeId: 1,
  codigoLote: 'LOTE-2026-001',
  fechaProduccion: '2026-01-11T00:00:00Z',
  estado: 1,
  creadoEn: '2026-01-11T00:00:00Z',
  totalPaquetes: 10,
  totalPesoNetoKg: 10,
  trazabilidadCompleta: true,
  puedeEditarMateriaPrima: true,
  puedeEditarLote: true,
  puedeEliminarse: true,
  motivosNoEditarMateriaPrima: [],
  motivosNoEditarLote: [],
  motivosNoEliminarLote: [],
};

test('los motivos de no elegibilidad del backend se traducen a claves estables', () => {
  const expectedKeys: Record<string, string> = {
    EstadoInvalido: 'ineligibleReasonInvalidState',
    SinTrazabilidad: 'ineligibleReasonIncompleteTraceability',
    VentaActiva: 'ineligibleReasonActiveSale',
    MovimientoBloqueante: 'ineligibleReasonBlockingMovement',
    CosteoNoDisponible: 'ineligibleReasonCostingUnavailable',
    FechaAnteriorInicioCosteo: 'ineligibleReasonBeforeCostingStart',
  };

  for (const motivo of MOTIVOS_NO_ELEGIBILIDAD_LOTE_CAFE) {
    assert.equal(motivoNoElegibilidadLoteKey(motivo), expectedKeys[motivo]);
  }
  assert.equal(motivoNoElegibilidadLoteKey('MotivoDesconocido'), null);
});

test('los motivos traducibles se deduplican y omiten códigos desconocidos', () => {
  assert.deepEqual(
    motivosNoElegibilidadLoteKeys([
      'VentaActiva',
      'VentaActiva',
      'MovimientoBloqueante',
      'MotivoDesconocido',
    ]),
    ['ineligibleReasonActiveSale', 'ineligibleReasonBlockingMovement'],
  );
  assert.deepEqual(motivosNoElegibilidadLoteKeys(undefined), []);
  assert.deepEqual(motivosNoElegibilidadLoteKeys([]), []);
});

test('las acciones del lote están habilitadas cuando el lote es elegible', () => {
  assert.equal(puedoEditarMateriaPrima(loteElegible), true);
  assert.equal(puedoEditarLote(loteElegible), true);
  assert.equal(puedoEliminarLote(loteElegible), true);

  assert.equal(
    puedoEditarMateriaPrima({
      ...loteElegible,
      puedeEditarMateriaPrima: false,
      motivosNoEditarMateriaPrima: ['VentaActiva'],
    }),
    false,
  );
  assert.equal(
    puedoEditarLote({
      ...loteElegible,
      puedeEditarLote: false,
      motivosNoEditarLote: ['EstadoInvalido'],
    }),
    false,
  );
  assert.equal(
    puedoEliminarLote({
      ...loteElegible,
      puedeEliminarse: false,
      motivosNoEliminarLote: ['MovimientoBloqueante'],
    }),
    false,
  );
});

test('el detalle muestra las acciones deshabilitadas con motivo visible y accesible', () => {
  const dialogSource = readSource(
    'src',
    'components',
    'inventario',
    'lote-cafe-detalle-dialog.tsx',
  );

  assert.match(dialogSource, /disabled=\{disabled\}/);
  assert.match(dialogSource, /aria-describedby=/);
  assert.match(dialogSource, /visibleReasons\.map/);
  assert.match(
    dialogSource,
    /motivosNoElegibilidadLoteKeys\(motivos\)/,
  );
  assert.match(dialogSource, /lote\.motivosNoEditarMateriaPrima/);
  assert.match(dialogSource, /lote\.motivosNoEditarLote/);
  assert.match(dialogSource, /lote\.motivosNoEliminarLote/);
  assert.match(dialogSource, /ineligibleReasonGeneric/);

  assert.match(dialogSource, /disabled=\{!puedeEditarMateriaPrimaAhora\}/);
  assert.match(dialogSource, /disabled=\{!puedeEditarLoteAhora\}/);
  assert.match(dialogSource, /disabled=\{!puedeEliminarLoteAhora\}/);
});

test('el detalle oculta cada acción cuando falta su permiso base', () => {
  const dialogSource = readSource(
    'src',
    'components',
    'inventario',
    'lote-cafe-detalle-dialog.tsx',
  );

  assert.match(
    dialogSource,
    /\{canEditMateriaPrima \? \(\s*<LoteDetailAction[\s\S]*?editRawMaterialAction[\s\S]*?\) : null\}/,
  );
  assert.match(
    dialogSource,
    /\{canEditLotes \? \(\s*<LoteDetailAction[\s\S]*?editLoteAction[\s\S]*?\) : null\}/,
  );
  assert.match(
    dialogSource,
    /\{canDeleteLotes \? \(\s*<LoteDetailAction[\s\S]*?deleteLoteAction[\s\S]*?\) : null\}/,
  );
  assert.doesNotMatch(
    dialogSource,
    /lote\.puedeEliminarse && canDeleteLotes/,
  );
});

test('la página mantiene las guardas de permisos y elegibilidad en sus handlers', () => {
  const pageSource = readSource(
    'src',
    'app',
    'inventario',
    'CafeTostado',
    'page.tsx',
  );

  assert.match(
    pageSource,
    /function openEditMateriaPrimaDialog\(\)[\s\S]*?!canEditMateriaPrima[\s\S]*?!\(selectedLote\.puedeEditarMateriaPrima === true\)[\s\S]*?!puedoEditarMateriaPrima\(selectedLote\)[\s\S]*?return;/,
  );
  assert.match(
    pageSource,
    /function openEditLoteDialog\(\)[\s\S]*?!canEditLotes[\s\S]*?selectedLote\.puedeEditarLote !== true[\s\S]*?!puedoEditarLote\(selectedLote\)[\s\S]*?return;/,
  );
  assert.match(
    pageSource,
    /function openDeleteLoteDialog\(\)[\s\S]*?!canDeleteLotes[\s\S]*?!selectedLote\.puedeEliminarse[\s\S]*?!puedoEliminarLote\(selectedLote\)[\s\S]*?return;/,
  );
});

test('los textos de motivos de no elegibilidad existen en los cuatro idiomas', () => {
  const keys = [
    'ineligibleReasonInvalidState',
    'ineligibleReasonIncompleteTraceability',
    'ineligibleReasonActiveSale',
    'ineligibleReasonBlockingMovement',
    'ineligibleReasonCostingUnavailable',
    'ineligibleReasonBeforeCostingStart',
    'ineligibleReasonGeneric',
  ];

  for (const locale of ['es', 'en', 'fr', 'pt']) {
    const messages = JSON.parse(
      readSource('messages', `${locale}.json`),
    ) as { inventory: Record<string, string> };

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
