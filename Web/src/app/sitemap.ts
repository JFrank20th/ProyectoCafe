import type { MetadataRoute } from 'next';

import { LEGAL_SLUGS } from '@/content/legal';
import { getProductSlugs, getStorySlugs } from '@/lib/api/client';
import { absoluteUrl } from '@/lib/seo';

export const revalidate = 3600;

export default async function sitemap(): Promise<MetadataRoute.Sitemap> {
  const now = new Date();
  const [storySlugs, productSlugs] = await Promise.all([
    getStorySlugs(200),
    getProductSlugs(200),
  ]);

  return [
    {
      url: absoluteUrl('/'),
      lastModified: now,
      changeFrequency: 'weekly',
      priority: 1,
    },
    {
      url: absoluteUrl('/origen'),
      lastModified: now,
      changeFrequency: 'monthly',
      priority: 0.8,
    },
    {
      url: absoluteUrl('/historias'),
      lastModified: now,
      changeFrequency: 'weekly',
      priority: 0.8,
    },
    ...storySlugs.map((slug) => ({
      url: absoluteUrl(`/historias/${slug}`),
      lastModified: now,
      changeFrequency: 'monthly' as const,
      priority: 0.7,
    })),
    {
      url: absoluteUrl('/tienda'),
      lastModified: now,
      changeFrequency: 'weekly',
      priority: 0.9,
    },
    ...productSlugs.map((slug) => ({
      url: absoluteUrl(`/tienda/${slug}`),
      lastModified: now,
      changeFrequency: 'weekly' as const,
      priority: 0.8,
    })),
    ...LEGAL_SLUGS.map((slug) => ({
      url: absoluteUrl(`/legal/${slug}`),
      lastModified: now,
      changeFrequency: 'yearly' as const,
      priority: 0.3,
    })),
  ];
}
