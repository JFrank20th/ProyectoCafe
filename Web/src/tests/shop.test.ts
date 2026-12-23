import assert from 'node:assert/strict';
import test from 'node:test';

import type { PublicProduct } from '../lib/api/types';
import { CART_ADD_EVENT, emitCartAdd } from '../lib/cart-bridge';
import {
  GRIND_OPTIONS,
  buildShopHref,
  extractNoteTokens,
  filterProducts,
  findVariant,
  formatAltitude,
  getActiveVariants,
  getFilterOptions,
  getGrindLabel,
  getMethodGuide,
  getProductFacts,
  getProductGallery,
  getProductPrice,
  getProductStoryParagraphs,
  getSizeOptions,
  hasGrind,
  hasSize,
  normalizeText,
  parseProductListParams,
  resolveDefaultSelection,
  resolveGrindForSize,
  resolveProceso,
} from '../lib/shop';

function makeProduct(overrides: Partial<PublicProduct> = {}): PublicProduct {
  return {
    productoPublicoId: 1,
    slug: 'huila-demo',
    nombre: 'Café Huila Demo',
    tituloEditorial: 'El filo de la montaña',
    resumen: 'Microlote de demostración con notas florales y dulces.',
    historia: null,
    notasCata: 'Jazmín, panela, cítricos.',
    alturaMsnm: 1750,
    variedadTexto: 'Castillo',
    proceso: 'Lavado',
    cosecha: '2026',
    tueste: 'Medio',
    finca: 'La Esperanza',
    region: 'Huila',
    productorPublico: 'Familia caficultora',
    destacado: true,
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
        sku: 'DEMO-250',
        activo: true,
        stockPublico: 20,
      },
    ],
    ...overrides,
  };
}

test('normalizeText y resolveProceso normalizan sin acentos ni mayúsculas', () => {
  assert.equal(normalizeText('  Cítricos  '), 'citricos');
  assert.equal(resolveProceso('lavado'), 'Lavado');
  assert.equal(resolveProceso(' HONEY '), 'Honey');
  assert.equal(resolveProceso('Natural'), 'Natural');
  assert.equal(resolveProceso('Fermentado'), null);
  assert.equal(resolveProceso(null), null);
});

test('parseProductListParams sanea filtros y buildShopHref conserva los activos', () => {
  assert.deepEqual(parseProductListParams({}), {
    proceso: null,
    tueste: null,
    nota: null,
    busqueda: null,
  });

  const parsed = parseProductListParams({
    proceso: 'honey',
    tueste: ' Medio ',
    notas: 'Panela',
    busqueda: 'Huila',
  });
  assert.deepEqual(parsed, {
    proceso: 'Honey',
    tueste: 'Medio',
    nota: 'Panela',
    busqueda: 'Huila',
  });

  assert.equal(buildShopHref(), '/tienda');
  assert.equal(
    buildShopHref({ proceso: 'lavado', tueste: 'Medio', nota: 'Cítricos', busqueda: '' }),
    '/tienda?proceso=Lavado&tueste=Medio&nota=C%C3%ADtricos',
  );
});

test('extractNoteTokens separa notas discretas y elimina duplicados', () => {
  assert.deepEqual(extractNoteTokens('Jazmín, panela, cítricos.'), [
    'Jazmín',
    'panela',
    'cítricos',
  ]);
  assert.deepEqual(extractNoteTokens('Panela · Cacao · panela'), ['Panela', 'Cacao']);
  assert.deepEqual(extractNoteTokens(null), []);
});

test('getFilterOptions deriva procesos, tuestes y notas del catálogo', () => {
  const products = [
    makeProduct(),
    makeProduct({
      productoPublicoId: 2,
      slug: 'honey-demo',
      proceso: 'Honey',
      tueste: 'Claro',
      notasCata: 'Panela, cacao',
    }),
    makeProduct({
      productoPublicoId: 3,
      slug: 'natural-demo',
      proceso: 'Natural',
      tueste: 'Medio',
      notasCata: 'Cacao, frutos rojos',
    }),
  ];

  const options = getFilterOptions(products);
  assert.deepEqual(options.procesos, ['Lavado', 'Honey', 'Natural']);
  assert.deepEqual(options.tuestes, ['Medio', 'Claro']);
  const notas = options.notas.map(normalizeText);
  assert.ok(notas.includes('panela'));
  assert.ok(notas.includes('cacao'));
  assert.ok(notas.includes('jazmin'));
});

test('filterProducts combina proceso, tueste, nota y búsqueda', () => {
  const lavado = makeProduct();
  const honey = makeProduct({
    productoPublicoId: 2,
    slug: 'honey-demo',
    nombre: 'Café Honey Demo',
    proceso: 'Honey',
    tueste: 'Claro',
    notasCata: 'Panela, cacao',
    finca: 'El Mirador',
    region: 'Nariño',
  });
  const natural = makeProduct({
    productoPublicoId: 3,
    slug: 'natural-demo',
    nombre: 'Café Natural Demo',
    proceso: 'Natural',
    tueste: 'Oscuro',
    notasCata: 'Frutos rojos, cacao',
  });

  const products = [lavado, honey, natural];
  assert.deepEqual(
    filterProducts(products, { proceso: 'Honey' }).map((item) => item.slug),
    ['honey-demo'],
  );
  assert.deepEqual(
    filterProducts(products, { tueste: 'oscuro' }).map((item) => item.slug),
    ['natural-demo'],
  );
  assert.deepEqual(
    filterProducts(products, { nota: 'cacao' }).map((item) => item.slug),
    ['honey-demo', 'natural-demo'],
  );
  assert.deepEqual(
    filterProducts(products, { busqueda: 'nariño panela' }).map((item) => item.slug),
    ['honey-demo'],
  );
  assert.deepEqual(
    filterProducts(products, { proceso: 'Lavado', tueste: 'Claro' }),
    [],
  );
});

test('variantes activas, precio y selección por defecto prefieren stock', () => {
  const product = makeProduct({
    precioDesde: null,
    variantes: [
      {
        productoPublicoVarianteId: 1,
        presentacionGramos: 250,
        molienda: 'V60',
        precio: 45000,
        sku: 'A',
        activo: true,
        stockPublico: 0,
      },
      {
        productoPublicoVarianteId: 2,
        presentacionGramos: 340,
        molienda: 'GranoEntero',
        precio: 58000,
        sku: 'B',
        activo: true,
        stockPublico: 6,
      },
      {
        productoPublicoVarianteId: 3,
        presentacionGramos: 500,
        molienda: 'GranoEntero',
        precio: 80000,
        sku: 'C',
        activo: false,
        stockPublico: 10,
      },
    ],
  });

  const active = getActiveVariants(product);
  assert.equal(active.length, 2);
  assert.equal(getProductPrice(product), 45000);
  assert.deepEqual(resolveDefaultSelection(product), {
    presentacionGramos: 340,
    molienda: 'GranoEntero',
  });
  assert.equal(findVariant(active, 250, 'V60')?.sku, 'A');
  assert.equal(findVariant(active, 250, 'GranoEntero'), undefined);
  assert.equal(resolveGrindForSize(active, 250, 'GranoEntero'), 'V60');
  assert.equal(resolveGrindForSize(active, 500), null);
});

test('getSizeOptions incluye 250/340/500 g y gramajes extra; hasSize/hasGrind validan', () => {
  const variants = [
    {
      productoPublicoVarianteId: 1,
      presentacionGramos: 250,
      molienda: 'GranoEntero' as const,
      precio: 42000,
      sku: 'A',
      activo: true,
      stockPublico: 5,
    },
    {
      productoPublicoVarianteId: 2,
      presentacionGramos: 1000,
      molienda: 'Espresso' as const,
      precio: 120000,
      sku: 'B',
      activo: true,
      stockPublico: 2,
    },
  ];

  assert.deepEqual(getSizeOptions(variants), [250, 340, 500, 1000]);
  assert.equal(hasSize(variants, 250), true);
  assert.equal(hasSize(variants, 340), false);
  assert.equal(hasGrind(variants, 250, 'GranoEntero'), true);
  assert.equal(hasGrind(variants, 250, 'V60'), false);
  assert.equal(hasGrind(variants, 1000, 'Espresso'), true);
});

test('ficha: galería, datos de origen, historia y método sugerido', () => {
  const product = makeProduct({
    historia:
      '{"bloques":[{"tipo":"parrafo","texto":"Primer párrafo del lote."},{"tipo":"cita","texto":"Cosechar a mano.","autor":"Productor"}]}',
  });

  const gallery = getProductGallery(product);
  assert.equal(gallery.length, 3);
  assert.ok(gallery.every((image) => image.src.startsWith('/brand/editorial/')));
  assert.ok(gallery[0].alt.includes(product.nombre));

  assert.deepEqual(getProductStoryParagraphs(product), [
    'Primer párrafo del lote.',
    '«Cosechar a mano.» — Productor',
  ]);
  assert.deepEqual(getProductStoryParagraphs(makeProduct({ historia: 'Línea uno\n\nLínea dos' })), [
    'Línea uno',
    'Línea dos',
  ]);
  const fallbackStory = getProductStoryParagraphs(makeProduct({ historia: null }));
  assert.ok(fallbackStory.length >= 2);

  assert.equal(formatAltitude(1750), '1.750 msnm');
  assert.equal(formatAltitude(null), null);
  const facts = getProductFacts(product);
  assert.ok(facts.some((fact) => fact.label === 'Altura' && fact.value === '1.750 msnm'));
  assert.ok(facts.some((fact) => fact.label === 'Proceso' && fact.value === 'Lavado'));
  assert.ok(facts.some((fact) => fact.label === 'Finca' && fact.value === 'La Esperanza'));

  for (const option of GRIND_OPTIONS) {
    const guide = getMethodGuide(option.value);
    assert.ok(guide.title.length > 0);
    assert.ok(guide.recipe.length > 0);
  }
  assert.equal(getGrindLabel('PrensaFrancesa'), 'Prensa francesa');
  assert.equal(getGrindLabel('desconocido'), 'Grano entero');
});

test('el puente de carrito expone el evento y no falla en servidor', () => {
  assert.equal(CART_ADD_EVENT, 'grieta:cart:add');
  const emitted = emitCartAdd({
    productoPublicoId: 1,
    slug: 'huila-demo',
    nombre: 'Café Huila Demo',
    productoPublicoVarianteId: 10,
    presentacionGramos: 250,
    molienda: 'GranoEntero',
    precio: 42000,
    stockPublico: 20,
    cantidad: 1,
  });
  assert.equal(emitted, false);
});
