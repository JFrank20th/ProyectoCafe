import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import test from 'node:test';

type Messages = Record<string, Record<string, string> | unknown>;

const locales = ['es', 'en', 'fr', 'pt'] as const;

function loadMessages(locale: string): Messages {
  return JSON.parse(
    readFileSync(join(process.cwd(), 'messages', `${locale}.json`), 'utf8'),
  ) as Messages;
}

function sortedKeys(value: unknown): string[] {
  if (!value || typeof value !== 'object' || Array.isArray(value)) return [];
  return Object.keys(value as Record<string, unknown>).sort();
}

test('todos los idiomas declaran los mismos namespaces', () => {
  const reference = loadMessages('es');
  const referenceNamespaces = sortedKeys(reference);

  for (const locale of locales) {
    assert.deepEqual(sortedKeys(loadMessages(locale)), referenceNamespaces, locale);
  }
});

test('cada namespace mantiene exactamente las mismas claves en es/en/fr/pt', () => {
  const reference = loadMessages('es');

  for (const namespace of sortedKeys(reference)) {
    const expected = sortedKeys(reference[namespace]);

    for (const locale of locales) {
      assert.deepEqual(
        sortedKeys(loadMessages(locale)[namespace]),
        expected,
        `${locale}.${namespace}`,
      );
    }
  }
});

test('costos y las claves nuevas de ventas existen en los cuatro idiomas', () => {
  for (const locale of locales) {
    const messages = loadMessages(locale);
    assert.ok(messages.costos, locale);
    assert.ok(messages.sales, locale);

    for (const key of [
      'tabResumen',
      'tabLotes',
      'tabConfiguracion',
      'noPermission',
      'rawMaterialAutomatic',
      'additionalExpenses',
    ]) {
      assert.ok(
        (messages.costos as Record<string, string>)[key],
        `${locale}.costos.${key}`,
      );
    }

    for (const removedKey of [
      'conceptosTitle',
      'tarifasTitle',
      'parametrosTitle',
      'subTabCostos',
      'plantillaButton',
      'calcularEstimado',
    ]) {
      assert.equal(
        (messages.costos as Record<string, string>)[removedKey],
        undefined,
        `${locale}.costos.${removedKey} debe estar retirada`,
      );
    }

    for (const key of [
      'vendedorOptional',
      'noVendedor',
      'commissionPreviewTitle',
      'commissionPreviewRequiresCost',
      'noInventoryForSale',
    ]) {
      assert.ok(
        (messages.sales as Record<string, string>)[key],
        `${locale}.sales.${key}`,
      );
    }

    for (const key of [
      'deleteCompraSectionTitle',
      'deleteCompraAction',
      'deleteCompraTitle',
      'deleteCompraWarning',
      'deleteBlockedDrying',
      'deleteBlockedLots',
      'deleteBlockedMovements',
      'deleteBlockedCosts',
      'deleteBlockedConsumedBalance',
    ]) {
      assert.ok(
        (messages.compras as Record<string, string>)[key],
        `${locale}.compras.${key}`,
      );
    }
  }
});
