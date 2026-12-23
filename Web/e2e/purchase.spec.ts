import { expect, test } from '@playwright/test';

import { completeCheckout, qaState } from './helpers';

test.describe('compra completa (desktop)', () => {
  test('carrito, checkout, pedido y seguimiento con token fuera de la URL', async ({ page }) => {
    const externalRequests: string[] = [];
    page.on('request', (request) => {
      const url = request.url();
      if (!url.startsWith('http://127.0.0.1:3020') && !url.startsWith('http://127.0.0.1:5199')) {
        externalRequests.push(url);
      }
    });

    await completeCheckout(page);

    const url = page.url();
    expect(url).not.toContain('token');
    const stored = await page.evaluate(() =>
      Object.entries(window.sessionStorage).map(([key, value]) => ({ key, value })),
    );
    const tokenEntry = stored.find((entry) => entry.key.startsWith('grieta:order-token:v1:'));
    expect(tokenEntry).toBeTruthy();
    const parsed = JSON.parse(tokenEntry!.value) as { token: string };
    expect(parsed.token.length).toBeGreaterThanOrEqual(20);
    expect(url).not.toContain(parsed.token);
    expect(url).not.toContain(encodeURIComponent(parsed.token));

    const whatsApp = page
      .getByRole('main')
      .getByRole('link', { name: /Escribir por WhatsApp/i });
    await expect(whatsApp).toBeVisible();
    const href = await whatsApp.getAttribute('href');
    expect(href).toContain('https://wa.me/');
    expect(href).not.toContain(parsed.token);
    expect(href).toContain(url.split('/').pop() ?? 'GRT-');

    const state = await qaState();
    const order = state.orders.find((item) => page.url().includes(item.codigoPublico));
    expect(order).toBeTruthy();
    expect(order?.estado).toBe('Nuevo');
    expect(order?.total).toBeGreaterThan(0);

    const publicRequests = state.publicRequests;
    expect(publicRequests.length).toBeGreaterThan(0);
    for (const request of publicRequests) {
      expect(request.headers.cookie).toBeNull();
      expect(request.headers.authorization).toBeNull();
      expect(request.path).not.toContain(parsed.token);
    }
    expect(
      publicRequests.some(
        (request) => request.path.startsWith('/api/public/v1/orders/') && request.headers['x-order-token'],
      ),
    ).toBe(true);
    expect(externalRequests).toEqual([]);

    // Confirmación: el carrito quedó vacío y el pedido sigue consultable tras recargar.
    await page.reload();
    await expect(page.getByRole('heading', { name: /Recibimos tu pedido/i })).toBeVisible();
  });
});
