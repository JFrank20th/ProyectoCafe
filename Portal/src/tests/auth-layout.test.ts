import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import test from 'node:test';

function readPortalSource(path: string) {
  return readFileSync(join(process.cwd(), path), 'utf8');
}

const authCardSource = readPortalSource('src/components/auth/AuthCardWrapper.tsx');
const authWrapperSource = readPortalSource('src/components/auth/AuthWrapper1.tsx');
const loginSource = readPortalSource('src/app/login/page.tsx');
const registerSource = readPortalSource('src/app/register/page.tsx');

test('login and register share the same responsive card dimensions', () => {
  // La tarjeta debe ocupar el ancho disponible para que Login no se encoja
  // cuando Register tiene más contenido, manteniendo los máximos del diseño.
  assert.match(authCardSource, /width:\s*'100%'/);
  assert.match(authCardSource, /maxWidth:\s*\{\s*xs:\s*400,\s*lg:\s*475\s*\}/);

  for (const source of [loginSource, registerSource]) {
    assert.match(source, /<AuthCardWrapper>/);
    assert.match(source, /alignSelf:\s*'stretch'/);
    assert.match(source, /justifyContent:\s*'center'/);
  }
});

test('el fondo de autenticación usa Hueso y un patrón decorativo con máscara', () => {
  assert.match(authWrapperSource, /BRAND_ASSETS\.patterns\.grieta/);
  assert.match(authWrapperSource, /background\.default/);
  assert.match(authWrapperSource, /aria-hidden="true"/);
  assert.match(authWrapperSource, /pointerEvents:\s*'none'/);
  assert.match(authWrapperSource, /opacity:\s*0\.1/);
  assert.match(authWrapperSource, /maskImage/);
  assert.match(authWrapperSource, /WebkitMaskImage/);
});

test('la tarjeta de autenticación usa Paper con borde Arena y la sombra actual', () => {
  assert.match(authCardSource, /import Paper from '@mui\/material\/Paper'/);
  assert.match(authCardSource, /borderColor:\s*'divider'/);
  assert.match(authCardSource, /theme\.shadows\[8\]/);
});

test('login y registro comparten logo apilado, tagline y enlaces Café/Oliva', () => {
  for (const source of [loginSource, registerSource]) {
    assert.match(source, /<BrandLogo variant="stacked"/);
    assert.match(source, /colorScheme === 'dark' \? 'blanco' : 'color'/);
    assert.match(source, /BRAND\.tagline/);
    assert.match(source, /color:\s*'secondary\.main'/);
    assert.match(source, /'&:hover':\s*\{\s*color:\s*'primary\.main'/);
    assert.doesNotMatch(source, /<Avatar/);
    assert.doesNotMatch(source, /initials/);
  }
});
