import AxeBuilder from '@axe-core/playwright';
import { expect, test } from '@playwright/test';

const PAGES = [
  { path: '/', label: 'home' },
  { path: '/origen', label: 'origen' },
  { path: '/historias', label: 'historias' },
  { path: '/historias/donde-nace-el-cafe', label: 'historia' },
  { path: '/tienda', label: 'tienda' },
  { path: '/tienda/huila-demo', label: 'producto' },
  { path: '/legal/privacidad', label: 'legal' },
];

test.describe('axe (WCAG 2.2 AA)', () => {
  for (const item of PAGES) {
    test(`sin violaciones en ${item.label}`, async ({ page }) => {
      await page.goto(item.path);
      await expect(page.getByRole('main')).toBeVisible();
      // Esperar a que terminen transiciones de entrada para analizar el layout final.
      await page.waitForTimeout(700);
      const results = await new AxeBuilder({ page })
        .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'])
        .analyze();
      const details = results.violations.map((violation) => ({
        id: violation.id,
        impact: violation.impact,
        help: violation.help,
        nodes: violation.nodes.slice(0, 4).map((node) => node.target.join(' ')),
      }));
      expect(details, JSON.stringify(details, null, 2)).toEqual([]);
    });
  }

  test('sin violaciones en checkout con producto y en estados vacíos', async ({ page }) => {
    await page.goto('/tienda/huila-demo');
    await page.getByRole('button', { name: 'Agregar al carrito' }).click();
    const dialog = page.getByRole('dialog', { name: 'Tu selección' });
    await expect(dialog).toBeVisible();
    await page.waitForTimeout(400);
    const dialogResults = await new AxeBuilder({ page })
      .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'])
      .analyze();
    expect(
      dialogResults.violations.map((violation) => ({
        id: violation.id,
        impact: violation.impact,
        nodes: violation.nodes.slice(0, 3).map((node) => node.target.join(' ')),
      })),
    ).toEqual([]);

    await page.keyboard.press('Escape');
    await page.goto('/checkout');
    await page.waitForTimeout(300);
    const emptyCheckout = await new AxeBuilder({ page })
      .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'])
      .analyze();
    expect(emptyCheckout.violations).toEqual([]);
  });
});
