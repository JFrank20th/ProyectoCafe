import { getRuntimeConfig } from '../runtime-config';
import type {
  PagedResult,
  PublicProduct,
  PublicSite,
  PublicStoryDetail,
  PublicStorySummary,
} from './types';

/**
 * Cliente de lectura de `pc-api` para Server Components / ISR.
 *
 * - Usa `PC_WEB_API_URL` en el servidor; nunca se importa desde componentes
 *   cliente ni se expone la URL interna en el navegador.
 * - La caché ISR de Next es efímera y local a la réplica: se reconstruye tras
 *   escalar desde cero. Se combina TTL corto + tags para invalidación opcional.
 * - Si la API no responde, las páginas caen a estados vacíos de marca en lugar
 *   de fallar el render o el build.
 */

export const API_REVALIDATE_SECONDS = 120;

export const API_TAGS = {
  site: 'site',
  products: 'products',
  stories: 'stories',
} as const;

export const DEFAULT_SITE: PublicSite = {
  tarifaEnvio: 12000,
  umbralEnvioGratis: 150000,
  habilitarRecogida: true,
  contactoEmail: null,
  whatsApp: null,
  telefono: null,
  instagramUrl: null,
  facebookUrl: null,
  tikTokUrl: null,
  textoLegalPrivacidad: null,
  textoLegalTerminos: null,
  textoLegalEnvios: null,
  seoTituloGlobal: null,
  seoDescripcionGlobal: null,
};

type FetchOptions = {
  tags: string[];
  revalidate?: number;
  searchParams?: Record<string, string | number | boolean | undefined>;
};

function buildApiUrl(path: string, searchParams?: FetchOptions['searchParams']): string {
  const baseUrl = getRuntimeConfig().API_URL.replace(/\/+$/, '');
  const normalizedPath = path.startsWith('/') ? path : `/${path}`;
  const url = new URL(`${baseUrl}/api/public/v1${normalizedPath}`);

  if (searchParams) {
    for (const [key, value] of Object.entries(searchParams)) {
      if (value !== undefined) {
        url.searchParams.set(key, String(value));
      }
    }
  }

  return url.toString();
}

export async function fetchPublicApi<T>(
  path: string,
  options: FetchOptions,
): Promise<T | null> {
  const { tags, revalidate = API_REVALIDATE_SECONDS, searchParams } = options;

  try {
    const response = await fetch(buildApiUrl(path, searchParams), {
      headers: { Accept: 'application/json' },
      next: { revalidate, tags },
      signal: AbortSignal.timeout(4000),
      cache: 'force-cache',
    });

    if (!response.ok) {
      return null;
    }

    return (await response.json()) as T;
  } catch {
    // API caída, timeout o JSON inválido: la página resuelve con fallback.
    return null;
  }
}

export async function getSite(): Promise<PublicSite> {
  const site = await fetchPublicApi<PublicSite>('/site', {
    tags: [API_TAGS.site],
  });

  return site ? { ...DEFAULT_SITE, ...site } : DEFAULT_SITE;
}

export async function getFeaturedProducts(limit = 3): Promise<PublicProduct[]> {
  const result = await fetchPublicApi<PagedResult<PublicProduct>>('/products', {
    tags: [API_TAGS.products],
    searchParams: { page: 1, pageSize: limit, destacado: true },
  });

  if (result && Array.isArray(result.items) && result.items.length > 0) {
    return result.items.slice(0, limit);
  }

  // Si no hay destacados, se muestran los primeros publicados.
  if (result) {
    const fallback = await fetchPublicApi<PagedResult<PublicProduct>>('/products', {
      tags: [API_TAGS.products],
      searchParams: { page: 1, pageSize: limit },
    });
    return fallback && Array.isArray(fallback.items) ? fallback.items.slice(0, limit) : [];
  }

  return [];
}

export async function getLatestStories(limit = 3): Promise<PublicStorySummary[]> {
  const result = await fetchPublicApi<PagedResult<PublicStorySummary>>('/stories', {
    tags: [API_TAGS.stories],
    searchParams: { page: 1, pageSize: limit },
  });

  return result && Array.isArray(result.items) ? result.items.slice(0, limit) : [];
}

export type StoryListQuery = {
  page?: number;
  pageSize?: number;
  categoria?: string;
  tag?: string;
};

export function emptyStoriesPage(page = 1, pageSize = 7): PagedResult<PublicStorySummary> {
  return {
    items: [],
    page,
    pageSize,
    total: 0,
    totalPages: 0,
  };
}

export async function getStories({
  page = 1,
  pageSize = 7,
  categoria,
  tag,
}: StoryListQuery = {}): Promise<PagedResult<PublicStorySummary>> {
  const safePage = Number.isFinite(page) && page > 0 ? Math.floor(page) : 1;
  const safePageSize = Number.isFinite(pageSize) && pageSize > 0 ? Math.min(Math.floor(pageSize), 48) : 7;

  const result = await fetchPublicApi<PagedResult<PublicStorySummary>>('/stories', {
    tags: [API_TAGS.stories],
    searchParams: {
      page: safePage,
      pageSize: safePageSize,
      categoria: categoria?.trim() || undefined,
      tag: tag?.trim() || undefined,
    },
  });

  if (!result || !Array.isArray(result.items)) {
    return emptyStoriesPage(safePage, safePageSize);
  }

  const total = typeof result.total === 'number' ? result.total : result.items.length;
  const resolvedPageSize =
    typeof result.pageSize === 'number' && result.pageSize > 0 ? result.pageSize : safePageSize;
  const totalPages =
    typeof result.totalPages === 'number'
      ? result.totalPages
      : total > 0
        ? Math.ceil(total / resolvedPageSize)
        : 0;

  return {
    items: result.items,
    page: typeof result.page === 'number' && result.page > 0 ? result.page : safePage,
    pageSize: resolvedPageSize,
    total,
    totalPages,
  };
}

export async function getProductBySlug(slug: string): Promise<PublicProduct | null> {
  const normalized = (slug ?? '').trim().toLowerCase();
  if (!normalized) {
    return null;
  }

  return fetchPublicApi<PublicProduct>(`/products/${encodeURIComponent(normalized)}`, {
    tags: [API_TAGS.products],
  });
}

export type ProductListQuery = {
  page?: number;
  pageSize?: number;
  proceso?: string;
  busqueda?: string;
  destacado?: boolean;
};

export function emptyProductsPage(page = 1, pageSize = 12): PagedResult<PublicProduct> {
  return {
    items: [],
    page,
    pageSize,
    total: 0,
    totalPages: 0,
  };
}

export async function getProducts({
  page = 1,
  pageSize = 12,
  proceso,
  busqueda,
  destacado,
}: ProductListQuery = {}): Promise<PagedResult<PublicProduct>> {
  const safePage = Number.isFinite(page) && page > 0 ? Math.floor(page) : 1;
  const safePageSize =
    Number.isFinite(pageSize) && pageSize > 0 ? Math.min(Math.floor(pageSize), 48) : 12;

  const result = await fetchPublicApi<PagedResult<PublicProduct>>('/products', {
    tags: [API_TAGS.products],
    searchParams: {
      page: safePage,
      pageSize: safePageSize,
      proceso: proceso?.trim() || undefined,
      busqueda: busqueda?.trim() || undefined,
      destacado,
    },
  });

  if (!result || !Array.isArray(result.items)) {
    return emptyProductsPage(safePage, safePageSize);
  }

  const total = typeof result.total === 'number' ? result.total : result.items.length;
  const resolvedPageSize =
    typeof result.pageSize === 'number' && result.pageSize > 0 ? result.pageSize : safePageSize;
  const totalPages =
    typeof result.totalPages === 'number'
      ? result.totalPages
      : total > 0
        ? Math.ceil(total / resolvedPageSize)
        : 0;

  return {
    items: result.items,
    page: typeof result.page === 'number' && result.page > 0 ? result.page : safePage,
    pageSize: resolvedPageSize,
    total,
    totalPages,
  };
}

/**
 * Recorre el catálogo publicado para los filtros discretos de `/tienda`.
 * La API limita `pageSize` a 48, así que pagina hasta el límite pedido.
 */
export async function getAllProducts(limit = 200): Promise<PublicProduct[]> {
  const max = Math.max(1, Math.min(Math.floor(limit), 500));
  const pageSize = Math.min(max, 48);
  const first = await getProducts({ page: 1, pageSize });
  const products: PublicProduct[] = [];
  const seen = new Set<string>();

  const append = (items: PublicProduct[]) => {
    for (const item of items) {
      if (item.slug && !seen.has(item.slug)) {
        seen.add(item.slug);
        products.push(item);
      }
    }
  };

  append(first.items);
  let page = 2;
  while (products.length < max && page <= first.totalPages) {
    const next = await getProducts({ page, pageSize });
    if (next.items.length === 0) {
      break;
    }
    append(next.items);
    page += 1;
  }

  return products.slice(0, max);
}

export async function getProductSlugs(limit = 48): Promise<string[]> {
  const products = await getAllProducts(limit);
  return products.map((product) => product.slug).filter(Boolean);
}

export async function getStoryBySlug(slug: string): Promise<PublicStoryDetail | null> {
  const normalized = (slug ?? '').trim().toLowerCase();
  if (!normalized) {
    return null;
  }

  return fetchPublicApi<PublicStoryDetail>(`/stories/${encodeURIComponent(normalized)}`, {
    tags: [API_TAGS.stories],
  });
}

/**
 * Devuelve los slugs publicados para `generateStaticParams` y el sitemap.
 * La API limita `pageSize` a 48, así que recorre páginas hasta el límite pedido.
 */
export async function getStorySlugs(limit = 48): Promise<string[]> {
  const max = Math.max(1, Math.min(Math.floor(limit), 500));
  const pageSize = Math.min(max, 48);
  const first = await getStories({ page: 1, pageSize });
  const slugs: string[] = [];
  const seen = new Set<string>();

  const append = (items: PublicStorySummary[]) => {
    for (const item of items) {
      if (item.slug && !seen.has(item.slug)) {
        seen.add(item.slug);
        slugs.push(item.slug);
      }
    }
  };

  append(first.items);
  let page = 2;
  while (slugs.length < max && page <= first.totalPages) {
    const next = await getStories({ page, pageSize });
    if (next.items.length === 0) {
      break;
    }
    append(next.items);
    page += 1;
  }

  return slugs.slice(0, max);
}
