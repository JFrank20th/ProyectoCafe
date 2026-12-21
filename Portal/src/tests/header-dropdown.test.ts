import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import test from 'node:test';

function readPortalSource(path: string) {
  return readFileSync(join(process.cwd(), path), 'utf8');
}

const headerSource = readPortalSource('src/components/layout/header.tsx');

test('los menús del header se montan en un portal para no quedar recortados por la barra superior', () => {
  assert.doesNotMatch(headerSource, /disablePortal/);
  assert.match(headerSource, /<Popper[\s\S]*?sx=\{\{\s*zIndex:\s*theme\.zIndex\.modal\s*\}\}/);
});

test('los menús del header se mantienen dentro del viewport en pantallas pequeñas', () => {
  assert.match(headerSource, /id="notification-menu"[\s\S]*?maxWidth:\s*'min\(330px, calc\(100vw - 16px\)\)'/);
  assert.match(headerSource, /id="profile-menu"[\s\S]*?maxWidth:\s*'calc\(100vw - 16px\)'/);
  assert.match(headerSource, /name: 'preventOverflow'/);
});
