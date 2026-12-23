import assert from 'node:assert/strict';
import test from 'node:test';

import type { PublicStorySummary } from '../lib/api/types';
import {
  STORY_CATEGORIES,
  buildStoriesHref,
  getPaginationItems,
  getRelatedStories,
  getStoryArt,
  isOptimizableImageSrc,
  normalizeStoryBlocks,
  parseStoryListParams,
  resolveStoryCategory,
} from '../lib/stories';

function story(id: number, slug: string, categoria: string | null): PublicStorySummary {
  return {
    articuloHistoriaId: id,
    slug,
    titulo: `Historia ${id}`,
    extracto: null,
    imagenPortadaId: null,
    categoria,
    tags: [],
    autor: null,
    destacado: false,
    publicadoEn: null,
    seoTitle: null,
    seoDescription: null,
  };
}

test('las categorías editoriales oficiales son las cuatro esperadas', () => {
  assert.deepEqual([...STORY_CATEGORIES], ['Origen', 'Procesos', 'Cultura', 'Recetas']);
});

test('resolveStoryCategory normaliza mayúsculas y rechaza categorías desconocidas', () => {
  assert.equal(resolveStoryCategory('origen'), 'Origen');
  assert.equal(resolveStoryCategory(' PROCESOS '), 'Procesos');
  assert.equal(resolveStoryCategory('Recetas'), 'Recetas');
  assert.equal(resolveStoryCategory('Turismo'), null);
  assert.equal(resolveStoryCategory(null), null);
});

test('parseStoryListParams sanea página y categoría', () => {
  assert.deepEqual(parseStoryListParams({}), { page: 1, categoria: null });
  assert.deepEqual(parseStoryListParams({ categoria: 'cultura', pagina: '3' }), {
    page: 3,
    categoria: 'Cultura',
  });
  assert.deepEqual(parseStoryListParams({ categoria: 'desconocida', pagina: '-2' }), {
    page: 1,
    categoria: null,
  });
});

test('buildStoriesHref arma URLs limpias y conserva categoría/página', () => {
  assert.equal(buildStoriesHref({}), '/historias');
  assert.equal(buildStoriesHref({ categoria: 'Origen', page: 1 }), '/historias?categoria=Origen');
  assert.equal(buildStoriesHref({ categoria: 'Cultura', page: 2 }), '/historias?categoria=Cultura&pagina=2');
  assert.equal(buildStoriesHref({ categoria: 'Otra', page: 3 }), '/historias?pagina=3');
});

test('getPaginationItems genera una ventana compacta y accesible', () => {
  assert.deepEqual(getPaginationItems(1, 0), []);
  assert.deepEqual(getPaginationItems(1, 1), [1]);
  assert.deepEqual(getPaginationItems(2, 4), [1, 2, 3, 4]);
  assert.deepEqual(getPaginationItems(5, 10), [1, 'ellipsis', 4, 5, 6, 'ellipsis', 10]);
  assert.deepEqual(getPaginationItems(1, 10), [1, 2, 'ellipsis', 10]);
});

test('getRelatedStories prioriza misma categoría, excluye actual y no repite', () => {
  const current = story(1, 'actual', 'Origen');
  const candidates = [
    story(2, 'actual', 'Origen'),
    story(3, 'proceso-1', 'Procesos'),
    story(4, 'origen-2', 'Origen'),
    story(5, 'origen-2', 'Origen'),
    story(6, 'receta-1', 'Recetas'),
    story(7, 'origen-3', 'Origen'),
  ];

  const related = getRelatedStories(current, candidates, 3);
  assert.deepEqual(
    related.map((item) => item.slug),
    ['origen-2', 'origen-3', 'proceso-1'],
  );
});

test('getStoryArt devuelve ilustración de marca por categoría con alt descriptivo', () => {
  const origen = getStoryArt('Origen');
  assert.equal(origen.src, '/brand/editorial/cosecha.svg');
  assert.ok(origen.alt.length > 10);

  const recetas = getStoryArt('recetas');
  assert.equal(recetas.src, '/brand/editorial/galeria-taza.svg');

  const fallback = getStoryArt(null);
  assert.ok(fallback.src.startsWith('/brand/editorial/'));
  assert.ok(fallback.alt.length > 10);
});

test('normalizeStoryBlocks soporta los cinco bloques tipados y descarta vacíos', () => {
  const raw = [
    { tipo: 'parrafo', texto: '  Un párrafo con historia.  ' },
    { tipo: 'imagen', url: 'https://storage.blob.core.windows.net/web-media/a.webp', alt: 'Finca', credito: 'Grieta' },
    { tipo: 'cita', texto: 'Cosechar a mano.', autor: 'Productor' },
    {
      tipo: 'galeria',
      imagenes: [{ url: '/brand/editorial/cosecha.svg', alt: 'Cerezas' }, { Url: '/brand/editorial/taza.svg' }],
    },
    { tipo: 'datos', titulo: 'Ficha', items: [{ etiqueta: 'Altura', valor: '1750 msnm' }] },
    { tipo: 'parrafo', texto: '   ' },
    { tipo: 'imagen', url: '' },
    { tipo: 'desconocido', texto: 'no va' },
  ];

  const blocks = normalizeStoryBlocks(raw);
  assert.deepEqual(
    blocks.map((block) => block.tipo),
    ['parrafo', 'imagen', 'cita', 'galeria', 'datos'],
  );

  const quote = blocks[2];
  assert.ok(quote.tipo === 'cita' && quote.autor === 'Productor');
  const gallery = blocks[3];
  assert.ok(gallery.tipo === 'galeria' && gallery.imagenes.length === 2);
  const data = blocks[4];
  assert.ok(data.tipo === 'datos' && data.items[0].valor === '1750 msnm');
});

test('normalizeStoryBlocks acepta JSON en texto y devuelve arreglo vacío ante basura', () => {
  const json = JSON.stringify([{ tipo: 'parrafo', texto: 'Desde JSON' }]);
  assert.equal(normalizeStoryBlocks(json).length, 1);
  assert.deepEqual(normalizeStoryBlocks('no-es-json'), []);
  assert.deepEqual(normalizeStoryBlocks({ otro: true }), []);
});

test('isOptimizableImageSrc solo acepta rutas locales y el contenedor web-media', () => {
  assert.equal(isOptimizableImageSrc('/brand/editorial/cosecha.svg'), true);
  assert.equal(
    isOptimizableImageSrc('https://storagecoffedev.blob.core.windows.net/web-media/stories/a.webp'),
    true,
  );
  assert.equal(isOptimizableImageSrc('https://example.com/foto.jpg'), false);
  assert.equal(isOptimizableImageSrc('//example.com/foto.jpg'), false);
  assert.equal(isOptimizableImageSrc(''), false);
});
