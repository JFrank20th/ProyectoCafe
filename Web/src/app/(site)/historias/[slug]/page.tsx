import type { Metadata } from 'next';
import Image from 'next/image';
import Link from 'next/link';
import { notFound } from 'next/navigation';

import { ReadingProgress } from '@/components/editorial/ReadingProgress';
import { StoryBlocks } from '@/components/editorial/StoryBlocks';
import { StoryCard } from '@/components/editorial/StoryCard';
import { Reveal } from '@/components/motion/Reveal';
import { Badge } from '@/components/ui/Badge';
import { ButtonLink } from '@/components/ui/Button';
import { Container } from '@/components/ui/Container';
import { EmptyState } from '@/components/ui/EmptyState';
import { JsonLd } from '@/components/ui/JsonLd';
import { SectionHeading } from '@/components/ui/SectionHeading';
import { Overline } from '@/components/ui/typography';
import { getStories, getStoryBySlug, getStorySlugs } from '@/lib/api/client';
import { formatDate } from '@/lib/format';
import { articleJsonLd, breadcrumbJsonLd } from '@/lib/jsonld';
import { buildPageMetadata, getSiteOrigin } from '@/lib/seo';
import { getRelatedStories, getStoryArt, normalizeStoryBlocks } from '@/lib/stories';

export const revalidate = 120;

type StoryPageProps = {
  params: Promise<{ slug: string }>;
};

export async function generateStaticParams() {
  const slugs = await getStorySlugs(48);
  return slugs.map((slug) => ({ slug }));
}

export async function generateMetadata({ params }: StoryPageProps): Promise<Metadata> {
  const { slug } = await params;
  const story = await getStoryBySlug(slug);
  if (!story) {
    return {};
  }

  const seoTitle = story.seoTitle?.trim();
  const description = story.seoDescription?.trim() || story.extracto?.trim() || undefined;

  return buildPageMetadata({
    title: seoTitle || story.titulo,
    description,
    path: `/historias/${story.slug}`,
    absoluteTitle: Boolean(seoTitle),
    type: 'article',
    article: {
      publishedTime: story.publicadoEn ?? undefined,
      authors: story.autor ? [story.autor] : undefined,
      section: story.categoria ?? undefined,
      tags: story.tags.length > 0 ? story.tags : undefined,
    },
  });
}

export default async function StoryPage({ params }: StoryPageProps) {
  const { slug } = await params;
  const story = await getStoryBySlug(slug);

  if (!story) {
    notFound();
  }

  const [sameCategory, recent] = await Promise.all([
    story.categoria
      ? getStories({ page: 1, pageSize: 9, categoria: story.categoria })
      : Promise.resolve(null),
    getStories({ page: 1, pageSize: 12 }),
  ]);

  const related = getRelatedStories(story, [
    ...(sameCategory?.items ?? []),
    ...recent.items,
  ]);

  const origin = getSiteOrigin();
  const blocks = normalizeStoryBlocks(story.contenido);
  const art = getStoryArt(story.categoria);
  const published = formatDate(story.publicadoEn);
  const categoryLabel = story.categoria?.trim() || 'Cuaderno editorial';
  const metaLine = [categoryLabel, published, story.autor?.trim() || null]
    .filter(Boolean)
    .join(' · ');

  return (
    <main id="contenido">
      <ReadingProgress />
      <JsonLd
        data={[
          articleJsonLd(story, origin),
          breadcrumbJsonLd(
            [
              { name: 'Inicio', path: '/' },
              { name: 'Historias', path: '/historias' },
              { name: story.titulo, path: `/historias/${story.slug}` },
            ],
            origin,
          ),
        ]}
      />

      <article>
        <header className="relative isolate overflow-hidden bg-tinta pb-14 pt-[7.5rem] text-paper sm:pb-20 sm:pt-[9.5rem]">
          <Image
            src={art.src}
            alt={art.alt}
            fill
            priority
            unoptimized
            sizes="100vw"
            className="-z-20 object-cover"
          />
          <div
            aria-hidden="true"
            className="absolute inset-0 -z-10 bg-gradient-to-r from-tinta/95 via-tinta/75 to-tinta/35"
          />

          <Container>
            <nav aria-label="Ruta de navegación" className="mb-7">
              <ol className="flex flex-wrap items-center gap-x-2 gap-y-1 font-label text-[0.68rem] uppercase tracking-[0.16em] text-arena">
                <li>
                  <Link
                    href="/"
                    className="rounded-sm underline decoration-arena/40 underline-offset-4 transition-colors hover:text-paper focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-arena"
                  >
                    Inicio
                  </Link>
                </li>
                <li aria-hidden="true">/</li>
                <li>
                  <Link
                    href="/historias"
                    className="rounded-sm underline decoration-arena/40 underline-offset-4 transition-colors hover:text-paper focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-arena"
                  >
                    Historias
                  </Link>
                </li>
              </ol>
            </nav>

            <Overline tone="light">{metaLine}</Overline>
            <h1 className="mt-4 max-w-4xl font-display text-[2.35rem] font-semibold leading-[1.05] tracking-[-0.015em] text-paper sm:text-5xl lg:text-6xl">
              {story.titulo}
            </h1>
            {story.extracto?.trim() ? (
              <p className="mt-5 max-w-[62ch] font-body text-base leading-[1.75] text-crema sm:text-lg">
                {story.extracto.trim()}
              </p>
            ) : null}
          </Container>
        </header>

        <div className="bg-hueso py-14 sm:py-20">
          <Container>
            <StoryBlocks blocks={blocks} title={story.titulo} />

            {story.tags.length > 0 ? (
              <div className="mx-auto mt-12 max-w-[68ch] border-t border-arena/80 pt-6">
                <p className="font-label text-[0.68rem] uppercase tracking-[0.18em] text-oliva">
                  Etiquetas
                </p>
                <ul className="mt-3 flex flex-wrap gap-2">
                  {story.tags.map((tag) => (
                    <li key={tag}>
                      <Badge tone="outline">{tag}</Badge>
                    </li>
                  ))}
                </ul>
              </div>
            ) : null}
          </Container>
        </div>
      </article>

      <section
        aria-labelledby="sigue-leyendo-titulo"
        className="border-t border-arena/70 bg-paper py-16 sm:py-24"
      >
        <Container>
          <SectionHeading
            id="sigue-leyendo-titulo"
            overline="Cuaderno editorial"
            title="Sigue leyendo"
            headingSize="lg"
          />

          {related.length > 0 ? (
            <div className="mt-10 grid gap-7 sm:grid-cols-2 lg:grid-cols-3 lg:gap-8">
              {related.map((item, index) => (
                <Reveal key={item.articuloHistoriaId} delay={index * 0.05} className="h-full">
                  <StoryCard story={item} headingLevel="h3" />
                </Reveal>
              ))}
            </div>
          ) : (
            <EmptyState
              className="mt-10"
              title="Pronto habrá más historias"
              description="Estamos escribiendo el siguiente cuaderno. Puedes explorar el archivo completo mientras tanto."
              action={
                <ButtonLink href="/historias" variant="outline">
                  Ver todas las historias
                </ButtonLink>
              }
            />
          )}
        </Container>
      </section>
    </main>
  );
}
