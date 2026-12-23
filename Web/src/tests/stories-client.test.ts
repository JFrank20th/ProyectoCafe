import assert from 'node:assert/strict';
import test from 'node:test';

import {
  emptyStoriesPage,
  getStories,
  getStoryBySlug,
  getStorySlugs,
} from '../lib/api/client';

const originalFetch = globalThis.fetch;

test.afterEach(() => {
  globalThis.fetch = originalFetch;
  delete process.env.PC_WEB_API_URL;
});

function jsonResponse(body: unknown): Response {
  return {
    ok: true,
    json: async () => body,
  } as Response;
}

test('getStories envía página, tamaño y categoría a la API pública', async () => {
  process.env.PC_WEB_API_URL = 'http://api.local:5000';
  let requestedUrl = '';
  globalThis.fetch = (async (input: RequestInfo | URL) => {
    requestedUrl = String(input);
    return jsonResponse({
      items: [],
      page: 2,
      pageSize: 7,
      total: 8,
      totalPages: 2,
    });
  }) as typeof fetch;

  const result = await getStories({ page: 2, pageSize: 7, categoria: 'Origen' });
  assert.equal(
    requestedUrl,
    'http://api.local:5000/api/public/v1/stories?page=2&pageSize=7&categoria=Origen',
  );
  assert.equal(result.totalPages, 2);
});

test('getStories devuelve página vacía coherente si la API falla', async () => {
  process.env.PC_WEB_API_URL = 'http://api.local:5000';
  globalThis.fetch = (async () => {
    throw new Error('connection refused');
  }) as typeof fetch;

  const result = await getStories({ page: 1, pageSize: 7 });
  assert.deepEqual(result, emptyStoriesPage(1, 7));
});

test('getStoryBySlug consulta el detalle y devuelve null si no existe', async () => {
  process.env.PC_WEB_API_URL = 'http://api.local:5000';
  let requestedUrl = '';
  globalThis.fetch = (async (input: RequestInfo | URL) => {
    requestedUrl = String(input);
    return {
      ok: false,
      json: async () => ({}),
    } as Response;
  }) as typeof fetch;

  const missing = await getStoryBySlug('No-Existe');
  assert.equal(requestedUrl, 'http://api.local:5000/api/public/v1/stories/no-existe');
  assert.equal(missing, null);
});

test('getStorySlugs pagina hasta completar el límite solicitado', async () => {
  process.env.PC_WEB_API_URL = 'http://api.local:5000';
  globalThis.fetch = (async (input: RequestInfo | URL) => {
    const url = new URL(String(input));
    const page = Number(url.searchParams.get('page'));
    const items =
      page === 1
        ? [{ slug: 'uno' }, { slug: 'dos' }]
        : page === 2
          ? [{ slug: 'dos' }, { slug: 'tres' }]
          : [];
    return jsonResponse({ items, page, pageSize: 2, total: 3, totalPages: 2 });
  }) as typeof fetch;

  const slugs = await getStorySlugs(3);
  assert.deepEqual(slugs, ['uno', 'dos', 'tres']);
});
