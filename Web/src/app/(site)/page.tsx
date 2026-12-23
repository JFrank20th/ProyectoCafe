import type { Metadata } from 'next';

import { CtaBand } from '@/components/editorial/CtaBand';
import { FeaturedStory } from '@/components/editorial/FeaturedStory';
import { Gallery } from '@/components/editorial/Gallery';
import { Hero } from '@/components/editorial/Hero';
import { LastHarvest } from '@/components/editorial/LastHarvest';
import { Manifesto } from '@/components/editorial/Manifesto';
import { Processes } from '@/components/editorial/Processes';
import { JsonLd } from '@/components/ui/JsonLd';
import { getFeaturedProducts, getLatestStories, getSite } from '@/lib/api/client';
import { organizationJsonLd, websiteJsonLd } from '@/lib/jsonld';
import { buildPageMetadata, getSiteOrigin } from '@/lib/seo';
import { getRuntimeConfig } from '@/lib/runtime-config';

export const revalidate = 120;

const APP_DESCRIPTION =
  'Grieta Café — revista de una micro-tostaduría de autor: café de origen, historias de finca y microlotes colombianos.';

export function generateMetadata(): Metadata {
  const { APP_NAME } = getRuntimeConfig();
  return buildPageMetadata({
    title: `${APP_NAME} — Café de origen`,
    description: APP_DESCRIPTION,
    path: '/',
    absoluteTitle: true,
  });
}

export default async function HomePage() {
  const [site, products, stories] = await Promise.all([
    getSite(),
    getFeaturedProducts(3),
    getLatestStories(3),
  ]);
  const { APP_NAME } = getRuntimeConfig();
  const origin = getSiteOrigin();
  const featuredStory = stories.find((story) => story.destacado) ?? stories[0] ?? null;

  return (
    <main id="contenido">
      <JsonLd data={[organizationJsonLd(APP_NAME), websiteJsonLd(APP_NAME, origin)]} />
      <Hero />
      <Manifesto />
      <LastHarvest products={products} />
      <FeaturedStory story={featuredStory} />
      <Processes />
      <Gallery />
      <CtaBand site={site} />
    </main>
  );
}
