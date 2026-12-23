import assert from 'node:assert/strict';
import test from 'node:test';

import type { PublicProduct } from '../lib/api/types';
import {
  addCartItem,
  CART_STORAGE_KEY,
  clearCartItems,
  getCartItemCount,
  getCartSubtotal,
  loadCartFromStorage,
  MAX_CART_LINE_QUANTITY,
  parseCartLines,
  removeCartItem,
  sanitizeCartLine,
  saveCartToStorage,
  serializeCartLines,
  toCartCatalog,
  updateCartItemQuantity,
  validateCart,
  type CartCatalogProduct,
  type CartLine,
  type CartStorage,
} from '../lib/cart';
import type { CartAddDetail } from '../lib/cart-bridge';

function makePublicProduct(overrides: Partial<PublicProduct> = {}): PublicProduct {
  return {
    productoPublicoId: 1,
    slug: 'huila-demo',
    nombre: 'Café Huila Demo',
    tituloEditorial: null,
    resumen: null,
    historia: null,
    notasCata: null,
    alturaMsnm: null,
    variedadTexto: null,
    proceso: 'Lavado',
    cosecha: null,
    tueste: null,
    finca: null,
    region: null,
    productorPublico: null,
    destacado: false,
    orden: 1,
    seoTitle: null,
    seoDescription: null,
    precioDesde: 42000,
    variantes: [
      {
        productoPublicoVarianteId: 10,
        presentacionGramos: 250,
        molienda: 'GranoEntero',
        precio: 42000,
        sku: 'DEMO-250-GE',
        activo: true,
        stockPublico: 12,
      },
      {
        productoPublicoVarianteId: 11,
        presentacionGramos: 250,
        molienda: 'V60',
        precio: 44000,
        sku: 'DEMO-250-V60',
        activo: true,
        stockPublico: 3,
      },
      {
        productoPublicoVarianteId: 12,
        presentacionGramos: 500,
        molienda: 'GranoEntero',
        precio: 78000,
        sku: 'DEMO-500-GE',
        activo: false,
        stockPublico: 5,
      },
    ],
    ...overrides,
  };
}

function makeCatalog(): CartCatalogProduct[] {
  return toCartCatalog([makePublicProduct()]);
}

function makeDetail(overrides: Partial<CartAddDetail> = {}): CartAddDetail {
  return {
    productoPublicoId: 1,
    slug: 'huila-demo',
    nombre: 'Café Huila Demo',
    productoPublicoVarianteId: 10,
    presentacionGramos: 250,
    molienda: 'GranoEntero',
    precio: 42000,
    stockPublico: 12,
    cantidad: 1,
    proceso: 'Lavado',
    ...overrides,
  };
}

function makeLine(overrides: Partial<CartLine> = {}): CartLine {
  return {
    productoPublicoId: 1,
    productoPublicoVarianteId: 10,
    slug: 'huila-demo',
    nombre: 'Café Huila Demo',
    presentacionGramos: 250,
    molienda: 'GranoEntero',
    precio: 42000,
    stockPublico: 12,
    cantidad: 1,
    proceso: 'Lavado',
    ...overrides,
  };
}

function createMemoryStorage(initial: Record<string, string> = {}): CartStorage & {
  data: Map<string, string>;
} {
  const data = new Map(Object.entries(initial));
  return {
    data,
    getItem: (key) => data.get(key) ?? null,
    setItem: (key, value) => {
      data.set(key, value);
    },
    removeItem: (key) => {
      data.delete(key);
    },
  };
}

test('persistencia: guarda, recupera y elimina el carrito en el almacenamiento', () => {
  const storage = createMemoryStorage();
  const lines = [makeLine({ cantidad: 2 })];

  assert.equal(saveCartToStorage(storage, lines), true);
  assert.ok(storage.data.has(CART_STORAGE_KEY));

  const loaded = loadCartFromStorage(storage);
  assert.deepEqual(loaded, lines);

  assert.equal(saveCartToStorage(storage, []), true);
  assert.equal(storage.data.has(CART_STORAGE_KEY), false);
  assert.deepEqual(loadCartFromStorage(storage), []);
});

test('persistencia: tolera JSON inválido, almacenamiento ausente y errores de cuota', () => {
  const broken = createMemoryStorage({ [CART_STORAGE_KEY]: '{no-json' });
  assert.deepEqual(loadCartFromStorage(broken), []);
  assert.deepEqual(loadCartFromStorage(null), []);

  const throwing: CartStorage = {
    getItem: () => {
      throw new Error('blocked');
    },
    setItem: () => {
      throw new Error('quota');
    },
    removeItem: () => {
      throw new Error('blocked');
    },
  };

  assert.deepEqual(loadCartFromStorage(throwing), []);
  assert.equal(saveCartToStorage(throwing, [makeLine()]), false);
});

test('persistencia: sanea líneas inválidas, duplica variantes y respeta topes', () => {
  const parsed = parseCartLines(
    JSON.stringify({
      version: 1,
      lines: [
        makeLine({ productoPublicoVarianteId: 10, cantidad: 2 }),
        makeLine({ productoPublicoVarianteId: 10, cantidad: 3 }),
        makeLine({ productoPublicoVarianteId: 11, cantidad: 99, stockPublico: 4 }),
        makeLine({ productoPublicoVarianteId: 12, precio: 0 }),
        { foo: 'bar' },
      ],
    }),
  );

  assert.equal(parsed.length, 2);
  const first = parsed.find((line) => line.productoPublicoVarianteId === 10);
  assert.equal(first?.cantidad, Math.min(5, MAX_CART_LINE_QUANTITY));
  const second = parsed.find((line) => line.productoPublicoVarianteId === 11);
  assert.equal(second?.cantidad, 4);
});

test('sanitizeCartLine rechaza molienda inválida y datos incompletos', () => {
  assert.equal(sanitizeCartLine({ ...makeLine(), molienda: 'Turco' }), null);
  assert.equal(sanitizeCartLine({ ...makeLine(), slug: ' ' }), null);
  assert.equal(sanitizeCartLine(null), null);

  const clean = sanitizeCartLine({
    ...makeLine({ cantidad: 50, stockPublico: 7 }),
    nombre: '  Café limpio  ',
  });
  assert.equal(clean?.nombre, 'Café limpio');
  assert.equal(clean?.cantidad, 7);
  assert.equal(serializeCartLines([makeLine()]).includes('"version":1'), true);
});

test('agregar: valida contra el catálogo público y usa precio/stock autoritativos', () => {
  const catalog = makeCatalog();

  const first = addCartItem([], makeDetail({ precio: 1, stockPublico: 999 }), catalog);
  assert.equal(first.ok, true);
  if (first.ok) {
    assert.equal(first.action, 'added');
    assert.equal(first.line.precio, 42000);
    assert.equal(first.line.stockPublico, 12);
    assert.equal(first.line.cantidad, 1);
    assert.equal(first.line.proceso, 'Lavado');
  }

  const missing = addCartItem(
    [],
    makeDetail({ productoPublicoVarianteId: 999 }),
    catalog,
  );
  assert.equal(missing.ok, false);
  if (!missing.ok) {
    assert.equal(missing.reason, 'no-disponible');
  }

  const inactive = addCartItem(
    [],
    makeDetail({ productoPublicoVarianteId: 12, presentacionGramos: 500, precio: 78000 }),
    catalog,
  );
  assert.equal(inactive.ok, false);
  if (!inactive.ok) {
    assert.equal(inactive.reason, 'no-disponible');
  }
});

test('agregar: detecta stock agotado y cantidades por encima del stock o del tope', () => {
  const catalog = makeCatalog();
  const outOfStockCatalog: CartCatalogProduct[] = [
    {
      ...catalog[0],
      variantes: catalog[0].variantes.map((variant) =>
        variant.productoPublicoVarianteId === 11 ? { ...variant, stockPublico: 0 } : variant,
      ),
    },
  ];

  const soldOut = addCartItem(
    [],
    makeDetail({ productoPublicoVarianteId: 11, molienda: 'V60', precio: 44000 }),
    outOfStockCatalog,
  );
  assert.equal(soldOut.ok, false);
  if (!soldOut.ok) {
    assert.equal(soldOut.reason, 'sin-stock');
  }

  const limited = addCartItem([], makeDetail({ cantidad: 20 }), catalog);
  assert.equal(limited.ok, true);
  if (limited.ok) {
    assert.equal(limited.adjusted, true);
    assert.equal(limited.line.cantidad, 12);
  }

  const capped = addCartItem(
    [],
    makeDetail({ productoPublicoVarianteId: 11, molienda: 'V60', cantidad: 10 }),
    catalog,
  );
  assert.equal(capped.ok, true);
  if (capped.ok) {
    assert.equal(capped.adjusted, true);
    assert.equal(capped.line.cantidad, 3);
  }
});

test('agregar: fusiona variantes iguales y rechaza al superar el límite disponible', () => {
  const catalog = makeCatalog();
  const first = addCartItem([], makeDetail({ cantidad: 2 }), catalog);
  assert.equal(first.ok, true);
  if (!first.ok) {
    return;
  }

  const second = addCartItem(first.lines, makeDetail({ cantidad: 1 }), catalog);
  assert.equal(second.ok, true);
  if (second.ok) {
    assert.equal(second.action, 'incremented');
    assert.equal(second.lines.length, 1);
    assert.equal(second.lines[0].cantidad, 3);
  }

  const maxed = addCartItem(
    [makeLine({ productoPublicoVarianteId: 11, molienda: 'V60', precio: 44000, stockPublico: 3, cantidad: 3 })],
    makeDetail({ productoPublicoVarianteId: 11, molienda: 'V60', cantidad: 1 }),
    catalog,
  );
  assert.equal(maxed.ok, false);
  if (!maxed.ok) {
    assert.equal(maxed.reason, 'limite');
  }
});

test('cantidades: actualizar respeta mínimo 1, stock y tope; eliminar y limpiar', () => {
  const lines = [
    makeLine({ productoPublicoVarianteId: 10, stockPublico: 5, cantidad: 2 }),
    makeLine({ productoPublicoVarianteId: 11, molienda: 'V60', precio: 44000, stockPublico: 3, cantidad: 1 }),
  ];

  const increased = updateCartItemQuantity(lines, 10, 4);
  assert.equal(increased[0].cantidad, 4);

  const clampedToStock = updateCartItemQuantity(lines, 10, 99);
  assert.equal(clampedToStock[0].cantidad, 5);

  const clampedToMin = updateCartItemQuantity(lines, 10, 0);
  assert.equal(clampedToMin[0].cantidad, 1);

  const clampedToMax = updateCartItemQuantity(
    [makeLine({ stockPublico: 100, cantidad: 1 })],
    10,
    MAX_CART_LINE_QUANTITY + 5,
  );
  assert.equal(clampedToMax[0].cantidad, MAX_CART_LINE_QUANTITY);

  const unknown = updateCartItemQuantity(lines, 999, 4);
  assert.deepEqual(unknown, lines);

  const removed = removeCartItem(lines, 10);
  assert.equal(removed.length, 1);
  assert.equal(removed[0].productoPublicoVarianteId, 11);

  assert.deepEqual(removeCartItem(lines, 999), lines);
  assert.deepEqual(clearCartItems(), []);
});

test('validación: recalcula precio vigente, subtotal y marca precio actualizado', () => {
  const catalog = makeCatalog();
  const lines = [
    makeLine({ productoPublicoVarianteId: 10, precio: 40000, cantidad: 2 }),
    makeLine({
      productoPublicoVarianteId: 11,
      molienda: 'V60',
      precio: 44000,
      cantidad: 1,
    }),
  ];

  const result = validateCart(lines, catalog);
  assert.equal(result.lines.length, 2);
  assert.equal(result.subtotal, 42000 * 2 + 44000);
  assert.equal(result.cantidadTotal, 3);
  assert.equal(result.hayNoDisponibles, false);
  assert.equal(result.canCheckout, true);
  assert.equal(result.lines[0].precioActualizado, true);
  assert.equal(result.lines[0].precioUnitario, 42000);
  assert.equal(result.lines[1].precioActualizado, false);
  assert.equal(getCartItemCount(lines), 3);
  assert.equal(getCartSubtotal(lines), 40000 * 2 + 44000);
});

test('validación: ajusta cantidades al stock actual y conserva precio de referencia', () => {
  const catalog: CartCatalogProduct[] = [
    {
      ...makeCatalog()[0],
      variantes: makeCatalog()[0].variantes.map((variant) =>
        variant.productoPublicoVarianteId === 11 ? { ...variant, stockPublico: 2 } : variant,
      ),
    },
  ];
  const lines = [
    makeLine({ productoPublicoVarianteId: 11, molienda: 'V60', precio: 44000, stockPublico: 5, cantidad: 4 }),
  ];

  const result = validateCart(lines, catalog);
  assert.equal(result.lines[0].disponible, true);
  assert.equal(result.lines[0].cantidad, 2);
  assert.equal(result.lines[0].cantidadAjustada, true);
  assert.equal(result.lines[0].subtotal, 88000);
  assert.equal(result.subtotal, 88000);
  assert.equal(result.needsSync, true);
  assert.equal(result.linesActualizadas[0].cantidad, 2);
  assert.equal(result.linesActualizadas[0].stockPublico, 2);
  assert.equal(result.linesActualizadas[0].precio, 44000);
});

test('validación: líneas no disponibles se conservan, no suman y bloquean checkout', () => {
  const catalog = makeCatalog();
  const lines = [
    makeLine({ productoPublicoVarianteId: 999, nombre: 'Lote retirado' }),
    makeLine({ productoPublicoVarianteId: 12, presentacionGramos: 500, precio: 78000 }),
    makeLine({ productoPublicoVarianteId: 10, cantidad: 1 }),
  ];

  const result = validateCart(lines, catalog);
  assert.equal(result.lines.length, 3);
  assert.equal(result.lines[0].disponible, false);
  assert.equal(result.lines[1].disponible, false);
  assert.equal(result.lines[1].motivo, 'Esta presentación ya no está disponible.');
  assert.equal(result.lines[2].disponible, true);
  assert.equal(result.hayNoDisponibles, true);
  assert.equal(result.canCheckout, false);
  assert.equal(result.subtotal, 42000);
  assert.equal(result.cantidadTotal, 1);
});

test('validación: stock en cero deja la línea agotada y fuera del subtotal', () => {
  const catalog: CartCatalogProduct[] = [
    {
      ...makeCatalog()[0],
      variantes: makeCatalog()[0].variantes.map((variant) =>
        variant.productoPublicoVarianteId === 10 ? { ...variant, stockPublico: 0 } : variant,
      ),
    },
  ];

  const result = validateCart([makeLine({ cantidad: 2 })], catalog);
  assert.equal(result.lines[0].disponible, false);
  assert.equal(result.lines[0].motivo, 'Agotado por ahora.');
  assert.equal(result.subtotal, 0);
  assert.equal(result.cantidadTotal, 0);
  assert.equal(result.canCheckout, false);
  assert.equal(result.hayNoDisponibles, true);
});

test('toCartCatalog recorta el catálogo público a los campos del carrito', () => {
  const product = makePublicProduct();
  const catalog = toCartCatalog([product]);
  assert.deepEqual(catalog, [
    {
      productoPublicoId: 1,
      slug: 'huila-demo',
      nombre: 'Café Huila Demo',
      proceso: 'Lavado',
      variantes: product.variantes.map((variant) => ({
        productoPublicoVarianteId: variant.productoPublicoVarianteId,
        presentacionGramos: variant.presentacionGramos,
        molienda: variant.molienda,
        precio: variant.precio,
        activo: variant.activo,
        stockPublico: variant.stockPublico,
      })),
    },
  ]);
});
