import { expect, test } from '@playwright/test';

test.describe('metadatos finales', () => {
  test('home con idioma, canonical, Open Graph y descripción', async ({ page }) => {
    await page.goto('/');
    await expect(page.locator('html')).toHaveAttribute('lang', 'es-CO');
    await expect(page).toHaveTitle(/Grieta Café/);
    await expect(page.locator('meta[name="description"]')).toHaveAttribute('content', /Grieta Café/);
    await expect(page.locator('meta[name="referrer"]')).toHaveAttribute('content', 'no-referrer');
    await expect(page.locator('link[rel="canonical"]')).toHaveAttribute('href', /127\.0\.0\.1:3020\/?$/);
    await expect(page.locator('meta[property="og:image"]')).toHaveAttribute('content', /opengraph-image/);
  });

  test('checkout y pedido no se indexan', async ({ page }) => {
    await page.goto('/checkout');
    await expect(page.locator('meta[name="robots"]')).toHaveAttribute('content', /noindex/);
    await page.goto('/pedido/GRT-ABC123');
    await expect(page.locator('meta[name="robots"]')).toHaveAttribute('content', /noindex/);
  });
});
