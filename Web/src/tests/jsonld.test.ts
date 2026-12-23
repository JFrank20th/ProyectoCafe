import assert from 'node:assert/strict';
import test from 'node:test';

import {
  articleJsonLd,
  breadcrumbJsonLd,
  organizationJsonLd,
  productJsonLd,
  serializeJsonLd,
  websiteJsonLd,
} from '../lib/jsonld';
import type { PublicProduct, PublicStorySummary } from '../lib/api/types';

const product: PublicProduct = {
  productoPublicoId: 1,
  slug: 'huila-demo',
  nombre: 'Café Huila Demo',
  tituloEditorial: 'El filo de la montaña',
  resumen: 'Notas florales y dulces.',
  historia: null,
  notasCata: 'Jazmín, panela, cítricos.',
  alturaMsnm: 1750,
  variedadTexto: 'Castillo',
  proceso: 'Lavado',
  cosecha: '2026',
  tueste: 'Medio',
  finca: 'La Esperanza',
  region: 'Huila',
  productorPublico: null,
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
};

const story: PublicStorySummary = {
  articuloHistoriaId: 2,
  slug: 'donde-nace',
  titulo: 'Donde nace el café',
  extracto: 'Un relato de origen.',
  imagenPortadaId: null,
  categoria: 'Origen',
  tags: ['origen', 'huila'],
  autor: 'Equipo Grieta',
  destacado: true,
  publicadoEn: '2026-12-01T12:00:00Z',
  seoTitle: null,
  seoDescription: null,
};

test('serializeJsonLd escapa caracteres peligrosos para script', () => {
  const serialized = serializeJsonLd({ name: '</script><script>alert(1)</script>' });
  assert.ok(!serialized.includes('</script>'));
  assert.ok(!serialized.includes('<'));
  assert.ok(serialized.includes('\\u003c'));
  assert.deepEqual(JSON.parse(serialized), {
    name: '</script><script>alert(1)</script>',
  });
});

test('productJsonLd expone oferta en COP y disponibilidad según stock', () => {
  const ld = productJsonLd(product, 'https://cafe.example');
  assert.equal(ld['@type'], 'Product');
  assert.equal(ld.url, 'https://cafe.example/tienda/huila-demo');
  const offers = ld.offers as Array<Record<string, unknown>>;
  assert.equal(offers.length, 1);
  assert.equal(offers[0].priceCurrency, 'COP');
  assert.equal(offers[0].price, 42000);
  assert.equal(offers[0].availability, 'https://schema.org/InStock');
});

test('articleJsonLd y breadcrumbJsonLd generan estructuras válidas', () => {
  const article = articleJsonLd(story, 'https://cafe.example');
  assert.equal(article['@type'], 'Article');
  assert.equal(article.url, 'https://cafe.example/historias/donde-nace');
  assert.equal(article.articleSection, 'Origen');

  const breadcrumb = breadcrumbJsonLd(
    [
      { name: 'Inicio', path: '/' },
      { name: 'Origen', path: '/origen' },
    ],
    'https://cafe.example',
  );
  const items = breadcrumb.itemListElement as Array<Record<string, unknown>>;
  assert.equal(items.length, 2);
  assert.equal(items[1].item, 'https://cafe.example/origen');
});

test('organizationJsonLd y websiteJsonLd conservan idioma y origen', () => {
  const org = organizationJsonLd('Grieta Café');
  assert.equal(org['@type'], 'Organization');
  const site = websiteJsonLd('Grieta Café', 'https://cafe.example');
  assert.equal(site['@type'], 'WebSite');
  assert.equal(site.inLanguage, 'es-CO');
});
