import type { PublicProduct, PublicStorySummary } from './api/types';
import { absoluteUrl, getSiteOrigin } from './seo';

export type JsonLdObject = Record<string, unknown>;

/** Evita cierres prematuros de `<script>` al incrustar JSON-LD. */
export function serializeJsonLd(data: JsonLdObject | JsonLdObject[]): string {
  return JSON.stringify(data)
    .replace(/</g, '\\u003c')
    .replace(/>/g, '\\u003e')
    .replace(/&/g, '\\u0026');
}

export function organizationJsonLd(appName: string): JsonLdObject {
  return {
    '@context': 'https://schema.org',
    '@type': 'Organization',
    name: appName,
    url: getSiteOrigin(),
    logo: absoluteUrl('/brand/exports/favicon/icon-512.png'),
    sameAs: [],
  };
}

export function websiteJsonLd(appName: string, origin: string): JsonLdObject {
  return {
    '@context': 'https://schema.org',
    '@type': 'WebSite',
    name: appName,
    url: origin,
    inLanguage: 'es-CO',
    potentialAction: {
      '@type': 'SearchAction',
      target: `${origin}/tienda?busqueda={search_term_string}`,
      'query-input': 'required name=search_term_string',
    },
  };
}

export function productJsonLd(product: PublicProduct, origin: string): JsonLdObject {
  const url = `${origin}/tienda/${product.slug}`;
  const offers = product.variantes
    .filter((variant) => variant.activo)
    .map((variant) => ({
      '@type': 'Offer',
      url,
      priceCurrency: 'COP',
      price: variant.precio,
      availability:
        variant.stockPublico > 0
          ? 'https://schema.org/InStock'
          : 'https://schema.org/OutOfStock',
      sku: variant.sku,
      itemCondition: 'https://schema.org/NewCondition',
    }));

  return {
    '@context': 'https://schema.org',
    '@type': 'Product',
    name: product.nombre,
    description: product.resumen ?? product.seoDescription ?? undefined,
    url,
    category: 'Café de especialidad',
    brand: { '@type': 'Brand', name: 'Grieta Café' },
    countryOfOrigin: 'CO',
    ...(product.notasCata ? { keywords: product.notasCata } : {}),
    ...(offers.length > 0 ? { offers } : {}),
  };
}

export function articleJsonLd(
  story: PublicStorySummary,
  origin: string,
): JsonLdObject {
  const url = `${origin}/historias/${story.slug}`;
  return {
    '@context': 'https://schema.org',
    '@type': 'Article',
    headline: story.titulo,
    description: story.extracto ?? story.seoDescription ?? undefined,
    url,
    mainEntityOfPage: url,
    datePublished: story.publicadoEn ?? undefined,
    author: story.autor
      ? { '@type': 'Person', name: story.autor }
      : { '@type': 'Organization', name: 'Grieta Café' },
    publisher: {
      '@type': 'Organization',
      name: 'Grieta Café',
      logo: {
        '@type': 'ImageObject',
        url: absoluteUrl('/brand/exports/favicon/icon-512.png'),
      },
    },
    articleSection: story.categoria ?? undefined,
    keywords: story.tags.length > 0 ? story.tags.join(', ') : undefined,
    inLanguage: 'es-CO',
  };
}

export function breadcrumbJsonLd(
  items: Array<{ name: string; path: string }>,
  origin: string,
): JsonLdObject {
  return {
    '@context': 'https://schema.org',
    '@type': 'BreadcrumbList',
    itemListElement: items.map((item, index) => ({
      '@type': 'ListItem',
      position: index + 1,
      name: item.name,
      item: item.path.startsWith('http') ? item.path : `${origin}${item.path}`,
    })),
  };
}
