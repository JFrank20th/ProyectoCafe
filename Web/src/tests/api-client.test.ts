import assert from 'node:assert/strict';
import test from 'node:test';

import {
  DEFAULT_SITE,
  fetchPublicApi,
  getAllProducts,
  getFeaturedProducts,
  getProductBySlug,
  getProductSlugs,
  getProducts,
  getSite,
  getLatestStories,
} from '../lib/api/client';

const originalFetch = globalThis.fetch;

test.afterEach(() => {
  globalThis.fetch = originalFetch;
  delete process.env.PC_WEB_API_URL;
});

test('fetchPublicApi usa PC_WEB_API_URL y los parámetros de consulta', async () => {
  process.env.PC_WEB_API_URL = 'http://api.local:5000/';
  let requestedUrl = '';
  globalThis.fetch = (async (input: RequestInfo | URL) => {
    requestedUrl = String(input);
    return {
      ok: true,
      json: async () => ({ items: [], page: 1, pageSize: 3, total: 0, totalPages: 0 }),
    } as Response;
  }) as typeof fetch;

  const result = await fetchPublicApi('/products', {
    tags: ['products'],
    searchParams: { page: 1, pageSize: 3, destacado: true },
  });

  assert.ok(result);
  assert.equal(
    requestedUrl,
    'http://api.local:5000/api/public/v1/products?page=1&pageSize=3&destacado=true',
  );
});

test('getSite devuelve defaults de marca si la API falla', async () => {
  process.env.PC_WEB_API_URL = 'http://api.local:5000';
  globalThis.fetch = (async () => {
    throw new Error('connection refused');
  }) as typeof fetch;

  const site = await getSite();
  assert.deepEqual(site, DEFAULT_SITE);
});

test('productos e historias devuelven arreglos vacíos ante error o respuesta inválida', async () => {
  process.env.PC_WEB_API_URL = 'http://api.local:5000';
  globalThis.fetch = (async () =>
    ({ ok: false, json: async () => ({}) }) as Response) as typeof fetch;

  assert.deepEqual(await getFeaturedProducts(3), []);
  assert.deepEqual(await getLatestStories(3), []);
});

test('getFeaturedProducts soporta respuesta paginada con items', async () => {
  process.env.PC_WEB_API_URL = 'http://api.local:5000';
  globalThis.fetch = (async () =>
    ({
      ok: true,
      json: async () => ({
        items: [
          {
            productoPublicoId: 1,
            slug: 'demo',
            nombre: 'Demo',
            tituloEditorial: null,
            resumen: null,
            historia: null,
            notasCata: null,
            alturaMsnm: null,
            variedadTexto: null,
            proceso: 'Lavado',
            cosecha: null,
            tueste: null,
            finca: null,
            region: null,
            productorPublico: null,
            destacado: true,
            orden: 1,
            seoTitle: null,
            seoDescription: null,
            precioDesde: 42000,
            variantes: [],
          },
        ],
        page: 1,
        pageSize: 3,
        total: 1,
        totalPages: 1,
      }),
    }) as Response) as typeof fetch;

  const products = await getFeaturedProducts(3);
  assert.equal(products.length, 1);
  assert.equal(products[0].slug, 'demo');
});

function makeProduct(slug: string) {
  return {
    productoPublicoId: 1,
    slug,
    nombre: `Producto ${slug}`,
    tituloEditorial: null,
    resumen: null,
    historia: null,
    notasCata: null,
    alturaMsnm: null,
    variedadTexto: null,
    proceso: 'Lavado',
    cosecha: null,
    tueste: null,
    finca: null,
    region: null,
    productorPublico: null,
    destacado: false,
    orden: 1,
    seoTitle: null,
    seoDescription: null,
    precioDesde: 42000,
    variantes: [],
  };
}

test('getProducts envía filtros, página y pageSize a la API pública', async () => {
  process.env.PC_WEB_API_URL = 'http://api.local:5000';
  let requestedUrl = '';
  globalThis.fetch = (async (input: RequestInfo | URL) => {
    requestedUrl = String(input);
    return {
      ok: true,
      json: async () => ({
        items: [makeProduct('huila')],
        page: 2,
        pageSize: 12,
        total: 13,
        totalPages: 2,
      }),
    } as Response;
  }) as typeof fetch;

  const result = await getProducts({
    page: 2,
    pageSize: 12,
    proceso: ' Lavado ',
    busqueda: ' huila ',
    destacado: true,
  });

  assert.equal(
    requestedUrl,
    'http://api.local:5000/api/public/v1/products?page=2&pageSize=12&proceso=Lavado&busqueda=huila&destacado=true',
  );
  assert.equal(result.items.length, 1);
  assert.equal(result.totalPages, 2);
});

test('getProducts devuelve página vacía ante error de la API', async () => {
  process.env.PC_WEB_API_URL = 'http://api.local:5000';
  globalThis.fetch = (async () => {
    throw new Error('timeout');
  }) as typeof fetch;

  const result = await getProducts({ page: 1, pageSize: 12 });
  assert.deepEqual(result, {
    items: [],
    page: 1,
    pageSize: 12,
    total: 0,
    totalPages: 0,
  });
});

test('getAllProducts pagina el catálogo y deduplica por slug', async () => {
  process.env.PC_WEB_API_URL = 'http://api.local:5000';
  const requestedPages: string[] = [];
  globalThis.fetch = (async (input: RequestInfo | URL) => {
    const url = String(input);
    requestedPages.push(url);
    const page = Number(new URL(url).searchParams.get('page'));
    const items =
      page === 1 ? [makeProduct('uno'), makeProduct('dos')] : [makeProduct('dos'), makeProduct('tres')];
    return {
      ok: true,
      json: async () => ({
        items,
        page,
        pageSize: 48,
        total: 3,
        totalPages: 2,
      }),
    } as Response;
  }) as typeof fetch;

  const products = await getAllProducts(200);
  assert.deepEqual(
    products.map((product) => product.slug),
    ['uno', 'dos', 'tres'],
  );
  assert.equal(requestedPages.length, 2);
});

test('getProductBySlug normaliza el slug y getProductSlugs devuelve los publicados', async () => {
  process.env.PC_WEB_API_URL = 'http://api.local:5000';
  const requestedUrls: string[] = [];
  globalThis.fetch = (async (input: RequestInfo | URL) => {
    const url = String(input);
    requestedUrls.push(url);
    if (url.includes('/products/')) {
      return {
        ok: true,
        json: async () => makeProduct('huila-demo'),
      } as Response;
    }
    return {
      ok: true,
      json: async () => ({
        items: [makeProduct('huila-demo'), makeProduct('honey-demo')],
        page: 1,
        pageSize: 48,
        total: 2,
        totalPages: 1,
      }),
    } as Response;
  }) as typeof fetch;

  const product = await getProductBySlug('  HUILA-DEMO ');
  assert.equal(product?.slug, 'huila-demo');
  assert.ok(requestedUrls[0].endsWith('/api/public/v1/products/huila-demo'));

  assert.equal(await getProductBySlug('   '), null);
  assert.deepEqual(await getProductSlugs(48), ['huila-demo', 'honey-demo']);
});
