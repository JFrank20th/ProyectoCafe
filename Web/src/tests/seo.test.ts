import assert from 'node:assert/strict';
import test from 'node:test';

import { absoluteUrl, buildPageMetadata, getSiteOrigin } from '../lib/seo';

test('absoluteUrl resuelve rutas relativas con el origen público', () => {
  const previous = process.env.PC_WEB_PUBLIC_ORIGIN;
  process.env.PC_WEB_PUBLIC_ORIGIN = 'https://cafe.example/';
  try {
    assert.equal(getSiteOrigin(), 'https://cafe.example');
    assert.equal(absoluteUrl('/origen'), 'https://cafe.example/origen');
    assert.equal(absoluteUrl('https://externo.example/x'), 'https://externo.example/x');
  } finally {
    if (previous === undefined) {
      delete process.env.PC_WEB_PUBLIC_ORIGIN;
    } else {
      process.env.PC_WEB_PUBLIC_ORIGIN = previous;
    }
  }
});

test('buildPageMetadata genera canonical, Open Graph y Twitter coherentes', () => {
  const metadata = buildPageMetadata({
    title: 'Origen',
    description: 'Del territorio a la taza.',
    path: '/origen',
  });

  assert.equal(metadata.title, 'Origen');
  assert.deepEqual(metadata.alternates, { canonical: '/origen' });
  assert.equal(metadata.openGraph?.url, '/origen');
  assert.equal(metadata.openGraph?.locale, 'es_CO');
  assert.equal(metadata.openGraph && 'type' in metadata.openGraph && metadata.openGraph.type, 'website');
  const images = metadata.openGraph?.images;
  assert.ok(Array.isArray(images));
  const firstImage = images[0];
  assert.ok(firstImage && typeof firstImage !== 'string' && !(firstImage instanceof URL));
  assert.equal(firstImage.url, '/opengraph-image');
  assert.equal(metadata.twitter && 'card' in metadata.twitter && metadata.twitter.card, 'summary_large_image');
});

test('buildPageMetadata soporta título absoluto y tipo article', () => {
  const metadata = buildPageMetadata({
    title: 'Grieta Café - Café de origen',
    path: '/',
    absoluteTitle: true,
    type: 'article',
  });

  assert.deepEqual(metadata.title, { absolute: 'Grieta Café - Café de origen' });
  assert.equal(metadata.openGraph && 'type' in metadata.openGraph && metadata.openGraph.type, 'article');
});

test('buildPageMetadata añade metadatos de artículo cuando se indican', () => {
  const metadata = buildPageMetadata({
    title: 'Donde nace el café',
    path: '/historias/donde-nace',
    type: 'article',
    article: {
      publishedTime: '2026-12-01T12:00:00Z',
      authors: ['Equipo Grieta'],
      section: 'Origen',
      tags: ['origen', 'huila'],
    },
  });

  assert.deepEqual(metadata.alternates, { canonical: '/historias/donde-nace' });
  assert.ok(metadata.openGraph && 'type' in metadata.openGraph && metadata.openGraph.type === 'article');

  const openGraph = metadata.openGraph as Record<string, unknown>;
  assert.equal(openGraph.type, 'article');
  assert.equal(openGraph.publishedTime, '2026-12-01T12:00:00Z');
  assert.deepEqual(openGraph.authors, ['Equipo Grieta']);
  assert.equal(openGraph.section, 'Origen');
  assert.deepEqual(openGraph.tags, ['origen', 'huila']);
});
