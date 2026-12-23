import assert from 'node:assert/strict';
import test from 'node:test';

import {
  getLegalDocument,
  isLegalSlug,
  LEGAL_SLUGS,
} from '../content/legal';

test('los documentos legales cubren Habeas Data, términos y envíos', () => {
  assert.deepEqual([...LEGAL_SLUGS], ['privacidad', 'terminos', 'envios']);
  for (const slug of LEGAL_SLUGS) {
    const document = getLegalDocument(slug);
    assert.ok(document.title.length > 5);
    assert.ok(document.intro.length > 40);
    assert.ok(document.sections.length >= 4);
    for (const section of document.sections) {
      assert.ok(section.heading.length > 3);
      assert.ok(section.paragraphs.length > 0);
    }
  }
});

test('isLegalSlug valida solo slugs conocidos', () => {
  assert.equal(isLegalSlug('privacidad'), true);
  assert.equal(isLegalSlug('terminos'), true);
  assert.equal(isLegalSlug('envios'), true);
  assert.equal(isLegalSlug('otro'), false);
  assert.equal(isLegalSlug('../privacidad'), false);
});

test('getLegalDocument usa texto del Portal solo si es un documento sustancial', () => {
  const base = getLegalDocument('privacidad');
  const demo = getLegalDocument('privacidad', {
    tarifaEnvio: 12000,
    umbralEnvioGratis: 150000,
    habilitarRecogida: true,
    contactoEmail: null,
    whatsApp: null,
    telefono: null,
    instagramUrl: null,
    facebookUrl: null,
    tikTokUrl: null,
    textoLegalPrivacidad: 'Política de privacidad de demostración (Ley 1581 de 2012).',
    textoLegalTerminos: null,
    textoLegalEnvios: null,
    seoTituloGlobal: null,
    seoDescripcionGlobal: null,
  });
  assert.equal(demo.intro, base.intro);

  const custom = getLegalDocument('privacidad', {
    tarifaEnvio: 12000,
    umbralEnvioGratis: 150000,
    habilitarRecogida: true,
    contactoEmail: null,
    whatsApp: null,
    telefono: null,
    instagramUrl: null,
    facebookUrl: null,
    tikTokUrl: null,
    textoLegalPrivacidad: `${'Tratamos tus datos con cuidado y de forma transparente. '.repeat(4)}\n\nSegundo párrafo con más detalle sobre la conservación de la información y los derechos del titular.`,
    textoLegalTerminos: null,
    textoLegalEnvios: null,
    seoTituloGlobal: null,
    seoDescripcionGlobal: null,
  });
  assert.ok(custom.intro.startsWith('Tratamos tus datos'));
  assert.equal(custom.sections.length, 1);
});
