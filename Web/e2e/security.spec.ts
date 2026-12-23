import { expect, test } from '@playwright/test';

test.describe('cabeceras de seguridad', () => {
  test('HTML global con CSP, Referrer-Policy, HSTS, anti-framing y sin CORS', async ({ request }) => {
    const response = await request.get('/');
    expect(response.status()).toBe(200);
    const headers = response.headers();
    expect(headers['content-security-policy']).toContain("default-src 'self'");
    expect(headers['content-security-policy']).toContain("frame-ancestors 'none'");
    expect(headers['content-security-policy']).toContain("object-src 'none'");
    expect(headers['content-security-policy']).toContain("base-uri 'self'");
    expect(headers['content-security-policy']).toContain("form-action 'self'");
    expect(headers['referrer-policy']).toBe('no-referrer');
    expect(headers['x-content-type-options']).toBe('nosniff');
    expect(headers['x-frame-options']).toBe('DENY');
    expect(headers['permissions-policy']).toContain('camera=()');
    expect(headers['access-control-allow-origin']).toBeUndefined();
    expect(headers['x-powered-by']).toBeUndefined();
    if (process.env.QA_EXPECT_HSTS === '1') {
      expect(headers['strict-transport-security']).toContain('max-age=31536000');
    }
  });

  test('rutas sensibles sin caché y sin indexar', async ({ request }) => {
    const checkout = await request.get('/checkout');
    expect(checkout.status()).toBe(200);
    expect(checkout.headers()['referrer-policy']).toBe('no-referrer');
    expect(checkout.headers()['cache-control']).toContain('no-store');

    const order = await request.get('/pedido/GRT-ABC123');
    expect(order.status()).toBe(200);
    expect(order.headers()['referrer-policy']).toBe('no-referrer');
    expect(order.headers()['cache-control']).toContain('no-store');
    expect(order.headers()['x-robots-tag']).toContain('noindex');
  });

  test('BFF público no emite CORS ni propaga cookies admin al backend', async ({
    page,
    context,
  }) => {
    await context.addCookies([
      { name: 'pc_at', value: 'admin-cookie-secreto', domain: '127.0.0.1', path: '/' },
      { name: 'pc_csrf', value: 'csrf-secreto', domain: '127.0.0.1', path: '/' },
    ]);

    const response = await page.request.get('/api/public/products?page=1&pageSize=5');
    expect(response.status()).toBe(200);
    const headers = response.headers();
    expect(headers['access-control-allow-origin']).toBeUndefined();
    expect(headers['referrer-policy']).toBe('no-referrer');
    expect(headers['cache-control']).toContain('no-store');
    expect(headers['set-cookie']).toBeUndefined();

    const state = await (
      await page.request.get('http://127.0.0.1:5199/__qa/state')
    ).json();
    const productRequests = (state.publicRequests as Array<{
      path: string;
      headers: { cookie: string | null; authorization: string | null };
    }>).filter((entry) => entry.path.startsWith('/api/public/v1/products'));
    expect(productRequests.length).toBeGreaterThan(0);
    const last = productRequests[productRequests.length - 1];
    expect(last.headers.cookie).toBeNull();
    expect(last.headers.authorization).toBeNull();
  });
});
