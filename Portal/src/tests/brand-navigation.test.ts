import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import test from 'node:test';

import { BRAND_ASSETS } from '@/brand/tokens';

function readPortalSource(path: string) {
  return readFileSync(join(process.cwd(), path), 'utf8');
}

const brandLogoSidebar = readPortalSource('src/components/brand/brand-logo.tsx');
const sidebarSource = readPortalSource('src/components/layout/app-sidebar.tsx');
const headerSource = readPortalSource('src/components/layout/header.tsx');
const footerSource = readPortalSource('src/components/layout/footer.tsx');

test('BrandLogo expone variantes, tonos y área de resguardo sin deformar el SVG', () => {
  assert.match(brandLogoSidebar, /variant\?:\s*BrandLogoVariant/);
  assert.match(brandLogoSidebar, /tone\?:\s*BrandLogoTone/);
  assert.match(brandLogoSidebar, /withTagline\?:\s*boolean/);
  assert.match(brandLogoSidebar, /decorative\?:\s*boolean/);
  assert.match(brandLogoSidebar, /unoptimized/);
  assert.match(brandLogoSidebar, /objectFit:\s*'contain'/);
  assert.match(brandLogoSidebar, /0\.25/);
  assert.match(brandLogoSidebar, /decorative \? '' : 'Grieta'/);
});

test('todos los logotipos referenciados por los tokens existen en public', () => {
  for (const asset of Object.values(BRAND_ASSETS.logos)) {
    const path = join(process.cwd(), 'public', asset.replace(/^\//, ''));
    assert.equal(existsSync(path), true, `Falta el logotipo ${asset}`);
  }
});

test('el sidebar no duplica el logotipo y conserva la versión', () => {
  assert.doesNotMatch(sidebarSource, /BrandLogo/);
  assert.doesNotMatch(sidebarSource, /variant="horizontal"/);
  assert.doesNotMatch(sidebarSource, /variant="isotipo"/);
  assert.doesNotMatch(sidebarSource, /user\.name/);
  assert.doesNotMatch(sidebarSource, /user\.email/);
  assert.match(sidebarSource, /APP_VERSION/);
  assert.doesNotMatch(sidebarSource, /initials/);
  assert.doesNotMatch(sidebarSource, /<Avatar/);
});

test('el header muestra el logotipo horizontal en la barra superior sin depender del sidebar', () => {
  assert.match(headerSource, /BrandLogo/);
  assert.match(headerSource, /variant="horizontal"/);
  assert.match(headerSource, /variant="isotipo"/);
  assert.match(headerSource, /variant="h4"/);
  assert.doesNotMatch(headerSource, /drawerOpen/);
  assert.doesNotMatch(headerSource, /!drawerOpen/);
});

test('el footer muestra copyright y tagline de marca', () => {
  assert.match(footerSource, /t\('copyright'/);
  assert.match(footerSource, /BRAND\.tagline/);
  assert.match(footerSource, /APP_VERSION/);
});
