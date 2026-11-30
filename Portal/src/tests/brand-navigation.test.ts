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

test('el sidebar usa horizontal al abrirse, isotipo al colapsarse y conserva usuario y versión', () => {
  assert.match(sidebarSource, /BrandLogo/);
  assert.match(sidebarSource, /variant="horizontal"/);
  assert.match(sidebarSource, /variant="isotipo"/);
  assert.match(sidebarSource, /user\.name/);
  assert.match(sidebarSource, /user\.email/);
  assert.match(sidebarSource, /APP_VERSION/);
  assert.doesNotMatch(sidebarSource, /initials/);
  assert.doesNotMatch(sidebarSource, /<Avatar/);
});

test('el header usa el logo o el nombre en Fraunces sin duplicar el sidebar abierto', () => {
  assert.match(headerSource, /BrandLogo/);
  assert.match(headerSource, /drawerOpen/);
  assert.match(headerSource, /variant="horizontal"/);
  assert.match(headerSource, /variant="isotipo"/);
  assert.match(headerSource, /variant="h4"/);
});

test('el footer muestra copyright y tagline de marca', () => {
  assert.match(footerSource, /t\('copyright'/);
  assert.match(footerSource, /BRAND\.tagline/);
  assert.match(footerSource, /APP_VERSION/);
});
