import { expect, test } from '@playwright/test';

test.describe('movimiento y scroll', () => {
  test('Lenis activo en desktop sin reduced-motion y reveals al hacer scroll', async ({ page }) => {
    await page.goto('/');
    await page.waitForFunction(
      () => document.documentElement.classList.contains('lenis'),
      undefined,
      { timeout: 10_000 },
    );
    expect(await page.evaluate(() => window.matchMedia('(prefers-reduced-motion: reduce)').matches)).toBe(false);

    const reveal = page.locator('[data-reveal]').first();
    await reveal.scrollIntoViewIfNeeded();
    await expect
      .poll(async () => reveal.evaluate((node) => Number(getComputedStyle(node).opacity)), {
        timeout: 5_000,
      })
      .toBeGreaterThan(0.9);

    const gallery = page.getByRole('region', {
      name: 'Galería horizontal de territorio, manos, grano y taza',
    });
    await gallery.scrollIntoViewIfNeeded();
    const prevButton = page.getByRole('button', { name: 'Ver imagen anterior de la galería' });
    const nextButton = page.getByRole('button', { name: 'Ver siguiente imagen de la galería' });
    await expect(nextButton).toBeEnabled();
    await nextButton.click();
    await expect
      .poll(async () => gallery.evaluate((node) => node.scrollLeft), { timeout: 5_000 })
      .toBeGreaterThan(50);
    await expect(prevButton).toBeEnabled();
  });

  test.describe('prefers-reduced-motion', () => {
    test.use({ reducedMotion: 'reduce' });

    test('contenido visible sin animación y sin Lenis', async ({ page }) => {
      await page.goto('/');
      await page.waitForTimeout(600);
      expect(await page.evaluate(() => document.documentElement.classList.contains('lenis'))).toBe(false);
      expect(await page.locator('[data-reveal]').count()).toBe(0);

      const heading = page.getByRole('heading', { name: 'Microlotes de temporada' });
      await heading.scrollIntoViewIfNeeded();
      await expect(heading).toBeVisible();
      const opacity = await heading.evaluate((node) => {
        let current: HTMLElement | null = node as HTMLElement;
        while (current) {
          if (getComputedStyle(current).opacity === '0') return 0;
          current = current.parentElement;
        }
        return 1;
      });
      expect(opacity).toBe(1);
    });
  });

  test.describe('táctil / móvil', () => {
    test.use({ viewport: { width: 390, height: 844 }, hasTouch: true, isMobile: true });

    test('Lenis desactivado en táctil', async ({ page }) => {
      await page.goto('/');
      await page.waitForTimeout(600);
      expect(await page.evaluate(() => document.documentElement.classList.contains('lenis'))).toBe(false);
      expect(await page.evaluate(() => navigator.maxTouchPoints > 0)).toBe(true);
    });
  });
});
