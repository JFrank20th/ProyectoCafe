import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import test from 'node:test';

import { BFF_SECURITY_HEADERS } from '../lib/server/bff';

test('next.config define CSP, Referrer-Policy, HSTS, anti-framing y headers globales sin CORS', () => {
  const config = readFileSync(join(process.cwd(), 'next.config.js'), 'utf8');

  assert.ok(config.includes("source: '/:path*'"));
  assert.ok(config.includes("key: 'Content-Security-Policy'"));
  assert.ok(config.includes("default-src 'self'"));
  assert.ok(config.includes("\"frame-ancestors 'none'\""));
  assert.ok(config.includes("\"object-src 'none'\""));
  assert.ok(config.includes("\"base-uri 'self'\""));
  assert.ok(config.includes("\"form-action 'self'\""));
  assert.ok(config.includes("key: 'Referrer-Policy', value: 'no-referrer'"));
  assert.ok(config.includes("key: 'Strict-Transport-Security'"));
  assert.ok(config.includes('max-age=31536000'));
  assert.ok(config.includes('poweredByHeader: false'));
  assert.ok(config.includes('htmlLimitedBots: /.*/'));
  assert.ok(!config.includes('Access-Control-Allow-Origin'));
});

test('BFF endurece respuestas JSON sin CORS ni cookies', () => {
  assert.equal(BFF_SECURITY_HEADERS['Cache-Control'], 'no-store');
  assert.equal(BFF_SECURITY_HEADERS['Referrer-Policy'], 'no-referrer');
  assert.equal(BFF_SECURITY_HEADERS['X-Content-Type-Options'], 'nosniff');
  assert.equal(BFF_SECURITY_HEADERS['X-Frame-Options'], 'DENY');
  assert.ok(BFF_SECURITY_HEADERS['Content-Security-Policy'].includes("default-src 'none'"));
  assert.ok(BFF_SECURITY_HEADERS['Strict-Transport-Security'].includes('max-age=31536000'));
  assert.equal(
    Object.keys(BFF_SECURITY_HEADERS).some(
      (header) => header.toLowerCase() === 'access-control-allow-origin',
    ),
    false,
  );
});

test('priority queda reservado a la imagen LCP y no al logo del header', () => {
  const hero = readFileSync(join(process.cwd(), 'src/components/editorial/Hero.tsx'), 'utf8');
  const pageHero = readFileSync(join(process.cwd(), 'src/components/editorial/PageHero.tsx'), 'utf8');
  const header = readFileSync(join(process.cwd(), 'src/components/ui/Header.tsx'), 'utf8');
  const productGallery = readFileSync(
    join(process.cwd(), 'src/components/editorial/ProductGallery.tsx'),
    'utf8',
  );
  const productCard = readFileSync(
    join(process.cwd(), 'src/components/editorial/ProductCard.tsx'),
    'utf8',
  );

  assert.ok(hero.includes('priority'));
  assert.ok(pageHero.includes('priority'));
  assert.ok(productGallery.includes('priority={activeIndex === 0}'));
  assert.ok(productCard.includes('priority={priority}'));
  assert.ok(!/Logo[^>]*priority/.test(header));
});
