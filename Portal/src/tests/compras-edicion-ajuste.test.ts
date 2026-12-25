import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import test from 'node:test';

function readSource(...pathParts: string[]): string {
  return readFileSync(join(process.cwd(), ...pathParts), 'utf8');
}

test('la página lee el permiso de edición y lo pasa al detalle y al ajuste', () => {
  const source = readSource('src/app/compras/cafe/page.tsx');

  assert.match(source, /has\('Compras\.Compras',\s*'Editar'\)/);
  assert.match(source, /canEditCompra=\{canEditCompras\}/);
  assert.match(source, /canAdjustInventory=\{canEditCompras\}/);
  assert.match(source, /canLoadCaficultores=\{canViewCaficultores\}/);
  assert.match(source, /canLoadTipos=\{canViewTipos\}/);
  assert.match(source, /canLoadVariedades=\{canViewVariedades\}/);
  assert.match(source, /onCompraUpdated=\{onCompraUpdated\}/);
  assert.match(source, /onInventarioAdjusted=\{onCompraUpdated\}/);
});

test('el formulario de compra reutiliza la validación y envía PUT al editar', () => {
  const source = readSource(
    'src/components/compras/compra-cafe-form-dialog.tsx',
  );

  assert.match(source, /compraCafeFormValuesFromDetalle/);
  assert.match(source, /buildUpdateCompraCafePayload/);
  assert.match(source, /method:\s*'PUT'/);
  assert.match(source, /`\$\{COMPRAS_CAFE_PATH\}\/\$\{compra\.compraCafeId\}`/);
  assert.match(source, /editCompraTitle/);
  assert.match(source, /saveCompraChanges/);
  assert.match(source, /errorUpdatingCompra/);
});

test('el diálogo de eliminación respeta la elegibilidad del backend y muestra el motivo', () => {
  const source = readSource(
    'src/components/compras/eliminar-compra-dialog.tsx',
  );

  assert.match(source, /motivoBloqueoEliminacionKey/);
  assert.match(source, /compra\.puedeEliminarse/);
  assert.match(source, /deleteCompraWarning/);
  assert.match(source, /deleteCompraAvailableHint/);
  assert.doesNotMatch(source, /deleteBlockedDrying|deleteBlockedLots/);
});

test('el ajuste de materia prima usa el endpoint de ajustes y no edita el consumo', () => {
  const source = readSource(
    'src/components/compras/ajustar-inventario-compra-dialog.tsx',
  );

  assert.match(source, /INVENTARIO_CAFE_PATH/);
  assert.match(source, /\/ajustes/);
  assert.match(source, /method:\s*'POST'/);
  assert.match(source, /validateAjusteInventarioInput/);
  assert.match(source, /buildAjusteInventarioPayload/);
  assert.match(source, /pesoDisponibleObjetivoKg/);
  assert.match(source, /observacion/);
  assert.doesNotMatch(source, /pesoConsumidoKg/);
  assert.doesNotMatch(source, /PesoConsumidoKg/);
});

test('los mensajes incluyen edición, ajuste y nuevos motivos en los cuatro idiomas', () => {
  const requiredKeys = [
    'editCompraAction',
    'editCompraTitle',
    'editCompraSectionTitle',
    'compraUpdated',
    'editBlockedAssociatedRoastLot',
    'editBlockedGeneric',
    'adjustRawMaterialAction',
    'adjustRawMaterialTitle',
    'adjustRawMaterialSuccess',
    'adjustBlockedAssociatedRoastLot',
    'deleteBlockedAssociatedRoastLot',
    'deleteBlockedCosts',
  ];
  const obsoleteKeys = [
    'deleteBlockedDrying',
    'deleteBlockedLots',
    'deleteBlockedMovements',
    'deleteBlockedConsumedBalance',
  ];

  for (const locale of ['es', 'en', 'pt', 'fr']) {
    const messages = JSON.parse(
      readSource('messages', `${locale}.json`),
    ) as { compras: Record<string, string> };

    for (const key of requiredKeys) {
      assert.equal(
        typeof messages.compras[key],
        'string',
        `${locale}.compras.${key} debe existir`,
      );
      assert.ok(
        messages.compras[key].trim().length > 0,
        `${locale}.compras.${key} no debe estar vacío`,
      );
    }
    for (const key of obsoleteKeys) {
      assert.equal(
        key in messages.compras,
        false,
        `${locale}.compras.${key} debe retirarse`,
      );
    }
  }
});
