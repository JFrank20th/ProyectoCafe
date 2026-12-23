import assert from 'node:assert/strict';
import test from 'node:test';

import { ApiError } from '@/lib/api/client';
import { webHistoriaPath, webProductoPath } from '@/lib/routes';
import { resolveWebError } from '@/lib/web/api';
import {
  buildProductPayload,
  buildStoryPayload,
  emptyProductFormValues,
  emptyStoryFormValues,
  estadoContenidoKey,
  filterAdminProducts,
  formatCop,
  isValidWebSlug,
  moliendaKey,
  normalizeStoryBlocks,
  parseTags,
  procesoKey,
  serializeStoryBlocks,
  validateProductForm,
  validateStoryBlocks,
  validateStoryForm,
  type StoryBlock,
} from '@/lib/web/content';
import {
  applyMediaMetaOverrides,
  filterMediaForContext,
  findMediaUrlById,
  groupMediaByImage,
  mediaGroupKeyFromBlobName,
  sortMediaGroups,
} from '@/lib/web/media';
import type { AdminProductDto, MediaVariantDto } from '@/lib/web/types';

function variant(overrides: Partial<MediaVariantDto> = {}): MediaVariantDto {
  return {
    recursoMultimediaId: 1,
    blobName: 'products/geisha/0123456789abcdef-960.webp',
    url: 'https://storage.test/web-media/products/geisha/0123456789abcdef-960.webp',
    ancho: 960,
    alto: 640,
    mime: 'image/webp',
    formato: 'webp',
    alt: 'Café',
    credito: 'Grieta',
    ...overrides,
  };
}

test('web route helpers build detail paths', () => {
  assert.equal(webProductoPath(12), '/web/productos/12');
  assert.equal(webHistoriaPath('abc'), '/web/historias/abc');
});

test('slug validation mirrors backend rules', () => {
  assert.equal(isValidWebSlug('geisha-lavado-250'), true);
  assert.equal(isValidWebSlug('Geisha Lavado'), false);
  assert.equal(isValidWebSlug(''), false);
  assert.equal(isValidWebSlug('a'.repeat(121)), false);
});

test('label helpers map domain values to translation keys', () => {
  assert.equal(estadoContenidoKey('Publicado'), 'statusPublicado');
  assert.equal(estadoContenidoKey('Archivado'), 'statusArchivado');
  assert.equal(procesoKey('Lavado'), 'procesoLavado');
  assert.equal(procesoKey('Honey'), 'procesoHoney');
  assert.equal(procesoKey('Natural'), 'procesoNatural');
  assert.equal(moliendaKey('GranoEntero'), 'moliendaGranoEntero');
  assert.equal(moliendaKey('PrensaFrancesa'), 'moliendaPrensaFrancesa');
  assert.match(formatCop('es-CO', 52000), /52[.,]?000/);
});

test('product validation and payload normalize values', () => {
  const values = emptyProductFormValues();
  values.nombre = '  Geisha  ';
  values.slug = '  geisha-lavado  ';
  values.alturaMsnm = '1750';
  values.variantes[0] = {
    ...values.variantes[0],
    precio: '52000',
    sku: 'GEO-250',
    stockPublico: '12',
  };

  assert.deepEqual(validateProductForm(values), []);
  const payload = buildProductPayload(values);
  assert.equal(payload.slug, 'geisha-lavado');
  assert.equal(payload.nombre, 'Geisha');
  assert.equal(payload.alturaMsnm, 1750);
  assert.equal(payload.variantes.length, 1);
  assert.equal(payload.variantes[0]?.precio, 52000);
  assert.equal(payload.variantes[0]?.stockPublico, 12);
  assert.equal(payload.variantes[0]?.sku, 'GEO-250');

  values.variantes.push({ ...values.variantes[0], key: 'dup', sku: 'GEO-250' });
  const errors = validateProductForm(values);
  assert.ok(errors.includes('validationVariantDuplicate'));
  assert.ok(errors.includes('validationVariantSkuDuplicate'));
});

test('product validation rejects empty names and invalid slugs', () => {
  const values = emptyProductFormValues();
  values.slug = 'con espacio';
  values.variantes = [];
  const errors = validateProductForm(values);
  assert.ok(errors.includes('validationNameRequired'));
  assert.ok(errors.includes('validationSlugFormat'));
  assert.ok(errors.includes('validationVariantsRequired'));
});

test('product list filtering matches name, slug and status', () => {
  const base: AdminProductDto = {
    productoPublicoId: 1,
    slug: 'geisha-lavado',
    nombre: 'Geisha Lavado',
    proceso: 'Lavado',
    estado: 'Publicado',
    destacado: false,
    orden: 0,
    creadoEn: '2026-12-22T00:00:00Z',
    variantes: [],
  };
  const other: AdminProductDto = {
    ...base,
    productoPublicoId: 2,
    slug: 'honey-cidra',
    nombre: 'Honey Cidra',
    estado: 'Borrador',
  };

  assert.deepEqual(filterAdminProducts([base, other], 'cidra', 'all').map((p) => p.productoPublicoId), [2]);
  assert.deepEqual(filterAdminProducts([base, other], '', 'Publicado').map((p) => p.productoPublicoId), [1]);
  assert.deepEqual(filterAdminProducts([base, other], 'nada', 'all'), []);
});

test('story blocks normalize seed JSON, serialize cleanly and validate', () => {
  const raw = [
    { tipo: 'parrafo', texto: 'El café nace en la grieta.' },
    { tipo: 'cita', texto: 'Cosechar a mano.', autor: 'Tostador' },
    {
      tipo: 'datos',
      titulo: 'Ficha',
      items: [
        { etiqueta: 'Altura', valor: '1750 msnm' },
        { etiqueta: 'Proceso', valor: 'Lavado' },
      ],
    },
    { tipo: 'galeria', imagenes: [{ url: 'https://img.test/a.webp', alt: 'Finca' }, 'https://img.test/b.webp'] },
    { tipo: 'imagen', url: 'https://img.test/c.webp', alt: 'Grano', credito: 'Grieta' },
    { tipo: 'desconocido', texto: 'ignorar' },
  ];

  const blocks = normalizeStoryBlocks(raw);
  assert.equal(blocks.length, 5);
  assert.deepEqual(blocks[0], { tipo: 'parrafo', texto: 'El café nace en la grieta.' });
  assert.deepEqual(blocks[1], { tipo: 'cita', texto: 'Cosechar a mano.', autor: 'Tostador' });
  assert.deepEqual(blocks[3], {
    tipo: 'galeria',
    imagenes: [{ url: 'https://img.test/a.webp', alt: 'Finca' }, { url: 'https://img.test/b.webp' }],
  });
  assert.deepEqual(validateStoryBlocks(blocks), []);

  const serialized = serializeStoryBlocks(blocks);
  assert.deepEqual(serialized[0], { tipo: 'parrafo', texto: 'El café nace en la grieta.' });
  assert.equal(serialized.length, 5);

  const invalid: StoryBlock[] = [
    { tipo: 'parrafo', texto: ' ' },
    { tipo: 'imagen', url: '' },
    { tipo: 'galeria', imagenes: [] },
    { tipo: 'datos', items: [{ etiqueta: '', valor: '' }] },
  ];
  const errors = validateStoryBlocks(invalid);
  assert.ok(errors.includes('validationBlockParagraph'));
  assert.ok(errors.includes('validationBlockImage'));
  assert.ok(errors.includes('validationBlockGallery'));
  assert.ok(errors.includes('validationBlockData'));
});

test('story form validates required fields and builds payload', () => {
  const values = emptyStoryFormValues();
  assert.ok(validateStoryForm(values).includes('validationTitleRequired'));
  assert.ok(validateStoryForm(values).includes('validationSlugRequired'));

  values.titulo = '  Origen  ';
  values.slug = 'origen';
  values.tags = 'origen, tueste, Origen';
  values.publicadoEn = '2026-12-22T10:30';
  values.contenido = [{ tipo: 'parrafo', texto: 'Hola' }];
  values.imagenPortadaId = 9;

  assert.deepEqual(validateStoryForm(values), []);
  const payload = buildStoryPayload(values);
  assert.equal(payload.titulo, 'Origen');
  assert.deepEqual(payload.tags, ['origen', 'tueste']);
  assert.equal(payload.imagenPortadaId, 9);
  assert.ok(payload.publicadoEn && payload.publicadoEn.startsWith('2026-12-22'));
  assert.deepEqual(payload.contenido, [{ tipo: 'parrafo', texto: 'Hola' }]);
  assert.deepEqual(parseTags(' a, b , a '), ['a', 'b']);
});

test('media grouping deduplicates variants and picks a webp preview', () => {
  const media = [
    variant({ recursoMultimediaId: 1, ancho: 480, blobName: 'products/geisha/0123456789abcdef-480.webp', url: 'u-480' }),
    variant({ recursoMultimediaId: 2, ancho: 960, blobName: 'products/geisha/0123456789abcdef-960.webp', url: 'u-960' }),
    variant({
      recursoMultimediaId: 3,
      ancho: 960,
      mime: 'image/avif',
      formato: 'avif',
      blobName: 'products/geisha/0123456789abcdef-960.avif',
      url: 'u-960-avif',
    }),
    variant({ recursoMultimediaId: 4, blobName: 'products/otro/abcdef0123456789-960.webp' }),
    variant({ recursoMultimediaId: 5, blobName: 'og/geisha.jpg', mime: 'image/jpeg' }),
  ];

  const filtered = filterMediaForContext(media, 'products', 'geisha');
  assert.equal(filtered.length, 3);

  const groups = groupMediaByImage(filtered);
  assert.equal(groups.length, 1);
  assert.equal(groups[0]?.primary.recursoMultimediaId, 2);
  assert.equal(groups[0]?.primary.url, 'u-960');
  assert.equal(groups[0]?.alt, 'Café');
  assert.equal(mediaGroupKeyFromBlobName('products/geisha/abc-960.webp'), 'products/geisha/abc');

  const overridden = applyMediaMetaOverrides(groups, {
    [groups[0].key]: { alt: 'Nuevo alt', credito: 'Crédito nuevo' },
  });
  assert.equal(overridden[0]?.alt, 'Nuevo alt');
  assert.equal(overridden[0]?.credito, 'Crédito nuevo');

  const secondGroup = groupMediaByImage(filterMediaForContext(media, 'products', 'otro'));
  const sorted = sortMediaGroups([...groups, ...secondGroup], [secondGroup[0].key, groups[0].key]);
  assert.equal(sorted[0]?.key, secondGroup[0].key);
  assert.equal(findMediaUrlById(media, 3), 'u-960-avif');
  assert.equal(findMediaUrlById(media, 4), 'https://storage.test/web-media/products/geisha/0123456789abcdef-960.webp');
});

test('web error resolver maps HTTP statuses to friendly messages', () => {
  assert.equal(
    resolveWebError(new ApiError('conflict', 409), 'fallback', { conflict: 'Conflicto' }),
    'Conflicto',
  );
  assert.equal(
    resolveWebError(new ApiError('forbidden', 403), 'fallback', { forbidden: 'Prohibido' }),
    'Prohibido',
  );
  assert.equal(
    resolveWebError(new ApiError('missing', 404), 'fallback', { notFound: 'No existe' }),
    'No existe',
  );
  assert.equal(resolveWebError(new Error('boom'), 'fallback'), 'boom');
});
