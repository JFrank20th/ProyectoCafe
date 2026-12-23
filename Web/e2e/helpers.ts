import { expect, type Page } from '@playwright/test';

export const MOCK_URL = process.env.QA_MOCK_URL || 'http://127.0.0.1:5199';

export type QaState = {
  orders: Array<{
    id: number;
    codigoPublico: string;
    estado: string;
    total: number;
    items: Array<{
      nombreProducto: string;
      slugProducto: string;
      presentacionGramos: number;
      molienda: string;
      precioUnitario: number;
      cantidad: number;
      subtotal: number;
    }>;
  }>;
  publicRequests: Array<{
    method: string;
    path: string;
    headers: {
      cookie: string | null;
      authorization: string | null;
      'x-order-token': boolean;
    };
  }>;
  productStock: Array<{ slug: string; stock: number }>;
};

export async function qaState(): Promise<QaState> {
  const response = await fetch(`${MOCK_URL}/__qa/state`);
  if (!response.ok) {
    throw new Error(`No se pudo consultar el estado QA: ${response.status}`);
  }
  return (await response.json()) as QaState;
}

export async function addDemoProductToCart(page: Page, slug = 'huila-demo') {
  await page.goto(`/tienda/${slug}`);
  const addButton = page.getByRole('button', { name: 'Agregar al carrito' });
  await expect(addButton).toBeEnabled();
  await addButton.click();
  const dialog = page.getByRole('dialog', { name: 'Tu selección' });
  await expect(dialog).toBeVisible();
  return { addButton, dialog };
}

export async function completeCheckout(page: Page) {
  await page.goto('/tienda/huila-demo');
  const addButton = page.getByRole('button', { name: 'Agregar al carrito' });
  await expect(addButton).toBeEnabled();
  await addButton.click();

  const dialog = page.getByRole('dialog', { name: 'Tu selección' });
  await expect(dialog).toBeVisible();
  await dialog.getByRole('link', { name: /Finalizar pedido/i }).click();

  await expect(page).toHaveURL(/\/checkout$/);
  await page.locator('#clienteNombre').fill('María Clienta');
  await page.locator('#clienteEmail').fill('maria@example.com');
  await page.locator('#clienteTelefono').fill('3001234567');
  await page.locator('#direccionEntrega').fill('Calle 1 # 2-3');
  await page.locator('#ciudad').fill('Neiva');
  await page.locator('#departamento').fill('Huila');
  await page.locator('input[name="metodoPago"][value="Contraentrega"]').check();
  await page.locator('#aceptaHabeasData').check();

  const submit = page.getByRole('button', { name: 'Confirmar pedido' });
  await expect(submit).toBeEnabled();
  await submit.click();

  await expect(page).toHaveURL(/\/pedido\/GRT-[A-Z0-9]+/i, { timeout: 15_000 });
  await expect(page.getByRole('heading', { name: /Recibimos tu pedido/i })).toBeVisible();
}
