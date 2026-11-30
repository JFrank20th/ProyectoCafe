import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import test from 'node:test';

import { config as middlewareConfig } from '@/middleware';

function readPortalSource(path: string) {
  return readFileSync(join(process.cwd(), path), 'utf8');
}

const layoutSource = readPortalSource('src/app/layout.tsx');
const runtimeConfigSource = readPortalSource('src/lib/runtime-config.ts');
const languages = ['es', 'en', 'fr', 'pt'] as const;

test('el nombre visible cae en Grieta y no en ProyectoCafe', () => {
  assert.match(layoutSource, /['"]Grieta['"]/);
  assert.match(runtimeConfigSource, /['"]Grieta['"]/);
  assert.doesNotMatch(layoutSource, /['"]ProyectoCafe['"]/);
  assert.doesNotMatch(runtimeConfigSource, /['"]ProyectoCafe['"]/);
});

test('los cuatro idiomas usan Grieta en el título de acceso y el copyright', () => {
  for (const language of languages) {
    const messages = JSON.parse(
      readPortalSource(`messages/${language}.json`),
    ) as { auth: { title: string }; footer: { copyright: string } };

    assert.equal(messages.auth.title, 'Grieta');
    assert.equal(messages.footer.copyright, '© {year} Grieta.');
  }
});

test('los metadatos declaran título, descripción, iconos, Open Graph y Twitter', () => {
  assert.match(layoutSource, /Gestión cafetalera/);
  assert.match(layoutSource, /applicationName:\s*APP_NAME/);
  assert.match(layoutSource, /openGraph:\s*\{/);
  assert.match(layoutSource, /twitter:\s*\{/);
  assert.match(layoutSource, /og-default\.png/);
  assert.match(layoutSource, /icon-32\.png/);
  assert.match(layoutSource, /apple-touch-icon-180\.png/);
  assert.match(layoutSource, /export const viewport:\s*Viewport/);
  assert.match(layoutSource, /themeColor:/);
});

test('el favicon de la pestaña y el icono de iOS existen como archivos de la app', () => {
  assert.equal(existsSync(join(process.cwd(), 'src/app/icon.png')), true);
  assert.equal(existsSync(join(process.cwd(), 'src/app/apple-icon.png')), true);
});

test('el manifest es público y no pasa por la validación de sesión', () => {
  assert.equal(existsSync(join(process.cwd(), 'src/app/manifest.ts')), true);

  const matcher = middlewareConfig.matcher.join(' ');
  assert.match(matcher, /manifest\.webmanifest/);
});
