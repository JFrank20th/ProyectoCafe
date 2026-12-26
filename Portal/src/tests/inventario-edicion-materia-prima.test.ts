import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import test from 'node:test';

import { ApiError } from '@/lib/api/client';
import type { InventarioCompraCafeResumen } from '@/lib/compras/cafe';
import {
  puedoEditarMateriaPrima,
  type LoteCafeResumen,
} from '@/lib/inventario/cafe';
import {
  consumosActualesDesdeLote,
  crearLineasConsumoEdicion,
  resolveEdicionMateriaPrimaError,
  validateEdicionMateriaPrima,
} from '@/lib/inventario/operations';

function readSource(...pathParts: string[]): string {
  return readFileSync(join(process.cwd(), ...pathParts), 'utf8');
}

const inventarioBase: InventarioCompraCafeResumen = {
  compraCafeId: 1,
  numeroCompra: 10,
  fechaCompra: '2026-01-10',
  caficultorId: 1,
  caficultorNombreAplicado: 'Finca Uno',
  caficultorIdentificacionAplicada: '1',
  tipoCompraCafeId: 1,
  tipoCompraCodigoAplicado: 'LAVADO',
  tipoCompraNombreAplicado: 'Lavado',
  variedadCafeId: 1,
  variedadCodigoAplicado: 'CAT',
  variedadNombreAplicado: 'Caturra',
  requiereSecadoAplicado: false,
  pesoInicialKg: 100,
  pesoEntradaSecadoKg: 0,
  pesoFinalSecadoKg: 0,
  pesoPendienteSecadoKg: 0,
  pesoConsumidoKg: 0,
  pesoAjustadoKg: 0,
  pesoDisponibleKg: 100,
  estado: 1,
  cantidadEtapasSecado: 0,
  creadoEn: '2026-01-10T00:00:00Z',
};

const loteBase: LoteCafeResumen = {
  loteCafeId: 1,
  codigoLote: 'LOTE-2026-001',
  fechaProduccion: '2026-01-11T00:00:00Z',
  estado: 1,
  creadoEn: '2026-01-11T00:00:00Z',
  totalPaquetes: 10,
  totalPesoNetoKg: 10,
};

test('la edición precarga los consumos actuales agrupados por compra', () => {
  const consumos = [
    { compraCafeId: 1, pesoKg: 12.5 },
    { compraCafeId: 1, pesoKg: 0 },
    { compraCafeId: 2, pesoKg: 8 },
    { compraCafeId: 3, pesoKg: 5 },
    { compraCafeId: 3, pesoKg: 2.25 },
  ];

  assert.deepEqual(consumosActualesDesdeLote(consumos), [
    { compraCafeId: 1, pesoKg: 12.5 },
    { compraCafeId: 2, pesoKg: 8 },
    { compraCafeId: 3, pesoKg: 7.25 },
  ]);
  assert.deepEqual(crearLineasConsumoEdicion(consumos, 'edicion'), [
    { id: 'edicion-1', compraCafeId: '1', pesoKg: '12.5' },
    { id: 'edicion-2', compraCafeId: '2', pesoKg: '8' },
    { id: 'edicion-3', compraCafeId: '3', pesoKg: '7.25' },
  ]);
});

test('la lógica de edición usa la disponibilidad efectiva y exige observación', () => {
  const consumosActuales = consumosActualesDesdeLote([
    { compraCafeId: 1, pesoKg: 100 },
  ]);
  const sinSaldo = { ...inventarioBase, pesoDisponibleKg: 0 };
  const lineas = crearLineasConsumoEdicion(
    [{ compraCafeId: 1, pesoKg: 100 }],
    'edicion',
  );

  const valido = validateEdicionMateriaPrima(
    { observacion: 'Corrección de consumo' },
    lineas,
    [sinSaldo],
    consumosActuales,
  );
  assert.deepEqual(valido.fieldErrors, {});
  assert.equal(valido.totalPesoKg, 100);

  const sinMotivo = validateEdicionMateriaPrima(
    { observacion: '' },
    lineas,
    [sinSaldo],
    consumosActuales,
  );
  assert.equal(sinMotivo.fieldErrors.observacion, 'required');

  const excedido = validateEdicionMateriaPrima(
    { observacion: 'Ajuste' },
    [{ id: 'edicion-1', compraCafeId: '1', pesoKg: '100.001' }],
    [sinSaldo],
    consumosActuales,
  );
  assert.equal(excedido.errors['edicion-1']?.pesoKg, 'insufficient');
});

test('la acción de edición se oculta en lotes bloqueados o sin trazabilidad', () => {
  assert.equal(
    puedoEditarMateriaPrima({ ...loteBase, puedeEditarMateriaPrima: true }),
    true,
  );
  assert.equal(
    puedoEditarMateriaPrima({
      ...loteBase,
      estado: 2,
      puedeEditarMateriaPrima: true,
    }),
    true,
  );
  assert.equal(
    puedoEditarMateriaPrima({ ...loteBase, puedeEditarMateriaPrima: false }),
    false,
  );
  assert.equal(
    puedoEditarMateriaPrima({
      ...loteBase,
      estado: 3,
      puedeEditarMateriaPrima: true,
    }),
    false,
  );
  assert.equal(
    puedoEditarMateriaPrima({
      ...loteBase,
      estado: 4,
      puedeEditarMateriaPrima: true,
    }),
    false,
  );
  assert.equal(
    puedoEditarMateriaPrima({
      ...loteBase,
      trazabilidadCompleta: false,
      puedeEditarMateriaPrima: true,
    }),
    false,
  );
});

test('el manejo de errores de edición distingue 400, 403, 404 y 409', () => {
  const messages = {
    conflict: 'conflicto',
    forbidden: 'prohibido',
    notFound: 'no-encontrado',
    insufficientRawMaterial: 'materia-prima-insuficiente',
    validation: 'validacion',
  };

  assert.equal(
    resolveEdicionMateriaPrimaError(
      new ApiError(
        'No hay materia prima suficiente para realizar la producción.',
        400,
        JSON.stringify({
          errors: {
            Consumos: [
              'No hay materia prima suficiente para realizar la producción.',
            ],
          },
        }),
      ),
      'fallback',
      messages,
    ),
    'materia-prima-insuficiente',
  );
  assert.equal(
    resolveEdicionMateriaPrimaError(
      new ApiError('La observación es requerida.', 400),
      'fallback',
      messages,
    ),
    'La observación es requerida.',
  );
  assert.equal(
    resolveEdicionMateriaPrimaError(new ApiError('x', 403), 'fallback', messages),
    'prohibido',
  );
  assert.equal(
    resolveEdicionMateriaPrimaError(new ApiError('x', 404), 'fallback', messages),
    'no-encontrado',
  );
  assert.equal(
    resolveEdicionMateriaPrimaError(new ApiError('x', 409), 'fallback', messages),
    'conflicto',
  );
});

test('el diálogo de edición precarga, valida, advierte y envía PUT al endpoint', () => {
  const source = readSource(
    'src',
    'components',
    'inventario',
    'editar-materia-prima-dialog.tsx',
  );

  assert.match(source, /lote\?\.consumos/);
  assert.match(source, /crearLineasConsumoEdicion/);
  assert.match(source, /consumosActualesDesdeLote/);
  assert.match(source, /calcularDisponibleEfectivoKg/);
  assert.match(source, /validateEdicionMateriaPrima/);
  assert.match(source, /buildActualizarConsumosLotePayload/);
  assert.match(source, /method:\s*'PUT'/);
  assert.match(source, /\/api\/v1\/inventario\/lotes\/\$\{lote\.loteCafeId\}\/consumos/);
  assert.match(source, /resolveEdicionMateriaPrimaError/);
  assert.match(source, /editRawMaterialImpactInventory/);
  assert.match(source, /editRawMaterialImpactCost/);
  assert.match(source, /addLine/);
  assert.match(source, /removeLine/);
  assert.match(source, /OBSERVACION_MAX_LENGTH/);
  assert.match(source, /observationRequired/);
  assert.match(source, /insufficientPurchaseBalance/);
});

test('la página muestra la acción solo con permiso y elegibilidad y refresca todo', () => {
  const source = readSource(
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

  assert.match(source, /has\('Inventario\.Lotes',\s*'Editar'\)/);
  assert.match(source, /has\('Compras\.Inventario',\s*'Ver'\)/);
  assert.match(source, /has\('Compras\.Inventario',\s*'Crear'\)/);
  assert.match(source, /canEditMateriaPrima\s*=/);
  assert.match(source, /selectedLote\.puedeEditarMateriaPrima === true/);
  assert.match(source, /puedoEditarMateriaPrima\(selectedLote\)/);
  assert.match(source, /canEditMateriaPrima/);
  assert.match(dialogSource, /ti\('editRawMaterialAction'\)/);
  assert.match(source, /openEditMateriaPrimaDialog/);
  assert.match(source, /onEditMateriaPrima=\{openEditMateriaPrimaDialog\}/);
  assert.match(source, /loadInventarioCompras\(false\)/);
  assert.match(source, /\/api\/v1\/inventario\/lotes\/\$\{lote\.loteCafeId\}/);
  assert.match(source, /onMateriaPrimaUpdated/);
  assert.match(source, /<EditarMateriaPrimaDialog/);
});

test('los textos de edición de materia prima existen en los cuatro idiomas', () => {
  const keys = [
    'editRawMaterialAction',
    'editRawMaterialTitle',
    'editRawMaterialImpactTitle',
    'editRawMaterialImpactInventory',
    'editRawMaterialImpactCost',
    'editRawMaterialNoPurchases',
    'effectiveAvailableKg',
    'editRawMaterialEffectiveBreakdown',
    'editRawMaterialObservationHelp',
    'editRawMaterialValidationSummary',
    'editRawMaterialError',
    'editRawMaterialSuccess',
    'editRawMaterialConsumptionsRequired',
    'editRawMaterialInitialKg',
    'editRawMaterialNewKg',
    'editRawMaterialDeltaKg',
    'editRawMaterialSubmit',
    'editRawMaterialSaving',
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
