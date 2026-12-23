import assert from 'node:assert/strict';
import { readdirSync, readFileSync, statSync } from 'node:fs';
import { join, relative } from 'node:path';
import test from 'node:test';

const WEB_ROOT = process.cwd();
const SRC_ROOT = join(WEB_ROOT, 'src');

function collectFiles(directory: string, extensions: string[]): string[] {
  const files: string[] = [];
  for (const entry of readdirSync(directory)) {
    const fullPath = join(directory, entry);
    const stats = statSync(fullPath);
    if (stats.isDirectory()) {
      files.push(...collectFiles(fullPath, extensions));
    } else if (extensions.some((extension) => entry.endsWith(extension))) {
      files.push(fullPath);
    }
  }
  return files;
}

test('los componentes cliente de pc-web no llaman directo a pc-api ni conocen PC_WEB_API_URL', () => {
  const clientFiles = collectFiles(SRC_ROOT, ['.ts', '.tsx']).filter((file) => {
    const content = readFileSync(file, 'utf8');
    return /^['"]use client['"];/.test(content.trimStart());
  });
  assert.ok(clientFiles.length > 0);

  for (const file of clientFiles) {
    const content = readFileSync(file, 'utf8');
    const relativePath = relative(WEB_ROOT, file);
    assert.ok(!content.includes('PC_WEB_API_URL'), `${relativePath} no debe usar PC_WEB_API_URL`);
    assert.ok(!content.includes('getRuntimeConfig'), `${relativePath} no debe leer runtime-config del servidor`);
    assert.ok(
      !content.includes('/api/public/v1/'),
      `${relativePath} no debe llamar a la ruta directa de pc-api`,
    );
    assert.ok(
      !content.includes("from '@/lib/api/client'") && !content.includes('from "../lib/api/client"'),
      `${relativePath} no debe importar el cliente servidor de pc-api`,
    );
    assert.ok(
      !content.includes("from '@/lib/server/bff'") && !content.includes("from '../lib/server/bff'"),
      `${relativePath} no debe importar utilidades de servidor`,
    );
  }
});

test('checkout y seguimiento usan el BFF del mismo origen con credentials omit', () => {
  const checkout = readFileSync(
    join(SRC_ROOT, 'components', 'checkout', 'CheckoutForm.tsx'),
    'utf8',
  );
  const tracker = readFileSync(
    join(SRC_ROOT, 'components', 'orders', 'OrderTracker.tsx'),
    'utf8',
  );

  assert.ok(checkout.includes("from '@/lib/orders'"));
  assert.ok(checkout.includes('credentials: \'omit\''));
  assert.ok(checkout.includes("'Idempotency-Key'"));
  assert.ok(tracker.includes('credentials: \'omit\''));
  assert.ok(tracker.includes("'X-Order-Token'"));
  assert.ok(tracker.includes("orderStatusBffPath"));
});

test('el BFF público no define CORS y reenvía solo a endpoints públicos', () => {
  const nextConfig = readFileSync(join(WEB_ROOT, 'next.config.js'), 'utf8');
  assert.ok(!nextConfig.includes('Access-Control-Allow-Origin'));
  assert.ok(nextConfig.includes("source: '/api/public/:path*'"));
  assert.ok(nextConfig.includes("key: 'Referrer-Policy', value: 'no-referrer'"));

  const routes = [
    join(SRC_ROOT, 'app', 'api', 'public', 'orders', 'route.ts'),
    join(SRC_ROOT, 'app', 'api', 'public', 'orders', '[code]', 'route.ts'),
    join(SRC_ROOT, 'app', 'api', 'public', 'products', 'route.ts'),
  ];
  for (const route of routes) {
    const content = readFileSync(route, 'utf8');
    assert.ok(!content.includes('/api/v1/web'), `${relative(WEB_ROOT, route)} no debe llamar a rutas admin`);
    assert.ok(!content.includes('PC_WEB_API_URL'), `${relative(WEB_ROOT, route)} delega en bff.ts`);
  }

  const bff = readFileSync(join(SRC_ROOT, 'lib', 'server', 'bff.ts'), 'utf8');
  assert.ok(bff.includes("'Cookie'".toLowerCase()) || bff.includes('cookie'));
  assert.ok(bff.includes('FORBIDDEN_UPSTREAM_HEADERS'));
  assert.ok(!bff.includes("'Access-Control-Allow-Origin'"));
  assert.ok(!bff.includes('console.log'));
});
