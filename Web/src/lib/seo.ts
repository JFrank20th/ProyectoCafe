import type { Metadata } from 'next';

import { getRuntimeConfig } from './runtime-config';

export const DEFAULT_SITE_DESCRIPTION =
  'Grieta Café — revista de una micro-tostaduría de autor: café de origen, historias de finca y microlotes colombianos.';

export const OG_IMAGE_PATH = '/opengraph-image';

export function getSiteUrl(): URL {
  try {
    return new URL(getRuntimeConfig().PUBLIC_ORIGIN);
  } catch {
    return new URL('http://localhost:3020');
  }
}

export function getSiteOrigin(): string {
  return getSiteUrl().toString().replace(/\/+$/, '');
}

export function absoluteUrl(path: string): string {
  if (/^https?:\/\//i.test(path)) {
    return path;
  }
  const normalized = path.startsWith('/') ? path : `/${path}`;
  return `${getSiteOrigin()}${normalized}`;
}

type ArticleMetadataOptions = {
  publishedTime?: string;
  modifiedTime?: string;
  authors?: string[];
  section?: string;
  tags?: string[];
};

type PageMetadataOptions = {
  title: string;
  description?: string;
  path: string;
  /** Cuando se quiere evitar la plantilla `%s — Grieta Café` del layout. */
  absoluteTitle?: boolean;
  type?: 'website' | 'article';
  image?: {
    url: string;
    width?: number;
    height?: number;
    alt: string;
  };
  article?: ArticleMetadataOptions;
};

export function buildPageMetadata({
  title,
  description = DEFAULT_SITE_DESCRIPTION,
  path,
  absoluteTitle = false,
  type = 'website',
  image,
  article,
}: PageMetadataOptions): Metadata {
  const appName = getRuntimeConfig().APP_NAME;
  const imageUrl = image?.url ?? OG_IMAGE_PATH;
  const ogImage = {
    url: imageUrl,
    width: image?.width ?? 1200,
    height: image?.height ?? 630,
    alt: image?.alt ?? `${appName} — Café de origen`,
  };
  const openGraph =
    type === 'article'
      ? {
          type: 'article' as const,
          siteName: appName,
          locale: 'es_CO',
          title,
          description,
          url: path,
          images: [ogImage],
          ...(article?.publishedTime ? { publishedTime: article.publishedTime } : {}),
          ...(article?.modifiedTime ? { modifiedTime: article.modifiedTime } : {}),
          ...(article?.authors && article.authors.length > 0 ? { authors: article.authors } : {}),
          ...(article?.section ? { section: article.section } : {}),
          ...(article?.tags && article.tags.length > 0 ? { tags: article.tags } : {}),
        }
      : {
          type: 'website' as const,
          siteName: appName,
          locale: 'es_CO',
          title,
          description,
          url: path,
          images: [ogImage],
        };

  return {
    title: absoluteTitle ? { absolute: title } : title,
    description,
    alternates: {
      canonical: path,
    },
    openGraph,
    twitter: {
      card: 'summary_large_image',
      title,
      description,
      images: [ogImage],
    },
  };
}
