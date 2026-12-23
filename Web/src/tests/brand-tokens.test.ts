import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import test from 'node:test';

import * as webTokens from '../brand/tokens';
import * as portalTokens from '../../../Portal/src/brand/tokens';

const TOKEN_EXPORTS = [
  'BRAND',
  'BRAND_COLORS',
  'BRAND_SUPPORT_COLORS',
  'BRAND_FONTS',
  'BRAND_SEMANTIC',
  'BRAND_ASSETS',
] as const;

function normalizeLineEndings(source: string) {
  return source.replace(/\r\n/g, '\n');
}

test('Web/src/brand/tokens.ts es espejo exacto de Portal/src/brand/tokens.ts', () => {
  const webSource = normalizeLineEndings(
    readFileSync(join(process.cwd(), 'src/brand/tokens.ts'), 'utf8'),
  );
  const portalSource = normalizeLineEndings(
    readFileSync(join(process.cwd(), '..', 'Portal/src/brand/tokens.ts'), 'utf8'),
  );

  assert.equal(webSource, portalSource);
});

for (const exportName of TOKEN_EXPORTS) {
  test(`el token ${exportName} coincide con Portal/src/brand/tokens.ts`, () => {
    assert.deepStrictEqual(webTokens[exportName], portalTokens[exportName]);
  });
}
