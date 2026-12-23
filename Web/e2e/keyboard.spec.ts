import { expect, test } from '@playwright/test';

import { addDemoProductToCart, completeCheckout } from './helpers';

test.describe('teclado y accesibilidad interactiva', () => {
  test('skip link, foco y Esc en el drawer del carrito', async ({ page }) => {
    await page.goto('/');
    await page.keyboard.press('Tab');
    const skipLink = page.getByRole('link', { name: 'Saltar al contenido' });
    await expect(skipLink).toBeFocused();
    await page.keyboard.press('Enter');
    await expect(page).toHaveURL(/#contenido$/);

    const { addButton } = await addDemoProductToCart(page);
    const dialog = page.getByRole('dialog', { name: 'Tu selección' });
    const closeButton = dialog.getByRole('button', { name: 'Cerrar carrito' });
    await expect(closeButton).toBeFocused();

    await page.keyboard.press('Shift+Tab');
    expect(
      await page.evaluate(() => Boolean(document.activeElement?.closest('[role="dialog"]'))),
    ).toBe(true);

    await page.keyboard.press('Escape');
    await expect(dialog).toBeHidden();
    await expect(addButton).toBeFocused();

    const headerCartButton = page.getByRole('button', { name: /^Carrito/ });
    await headerCartButton.click();
    await expect(dialog).toBeVisible();
    await page.keyboard.press('Escape');
    await expect(dialog).toBeHidden();
    await expect(headerCartButton).toBeFocused();
  });

  test('navegación por teclado en header y abrir/cerrar carrito desde el botón', async ({ page }) => {
    await page.goto('/');
    const nav = page.getByRole('navigation', { name: 'Navegación principal' });
    const links = nav.getByRole('link');
    await expect(links).toHaveCount(3);
    await links.nth(0).focus();
    await page.keyboard.press('Tab');
    await expect(links.nth(1)).toBeFocused();
    await page.keyboard.press('Enter');
    await expect(page).toHaveURL(/\/historias$/);
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  });
});

test.describe('móvil', () => {
  test.use({
    viewport: { width: 390, height: 844 },
    isMobile: true,
    hasTouch: true,
  });

  test('menú móvil con foco y Esc', async ({ page }) => {
    await page.goto('/');
    const toggle = page.getByRole('button', { name: 'Abrir menú' });
    await toggle.click();
    const mobileNav = page.getByRole('navigation', { name: 'Navegación móvil' });
    await expect(mobileNav).toBeVisible();
    await expect(mobileNav.getByRole('link', { name: 'Origen' })).toBeFocused();
    await page.keyboard.press('Escape');
    await expect(mobileNav).toBeHidden();
    await expect(toggle).toBeFocused();
  });

  test('drawer y compra completa en móvil', async ({ page }) => {
    const { dialog, addButton } = await addDemoProductToCart(page);
    const box = await dialog.boundingBox();
    expect(box?.width).toBeLessThanOrEqual(390.5);
    await page.keyboard.press('Escape');
    await expect(dialog).toBeHidden();
    await expect(addButton).toBeFocused();

    await page.goto('/tienda');
    await expect(page.getByRole('heading', { name: 'Microlotes de temporada' }).first()).toBeVisible();

    await completeCheckout(page);
    await expect(page.getByRole('heading', { name: /Recibimos tu pedido/i })).toBeVisible();
  });
});
