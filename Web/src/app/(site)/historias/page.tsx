import type { Metadata } from 'next';

import { PageHero } from '@/components/editorial/PageHero';
import { StoryCard } from '@/components/editorial/StoryCard';
import { StoryFeatured } from '@/components/editorial/StoryFeatured';
import { StoryFilters } from '@/components/editorial/StoryFilters';
import { StoryPagination } from '@/components/editorial/StoryPagination';
import { Reveal } from '@/components/motion/Reveal';
import { ButtonLink } from '@/components/ui/Button';
import { Container } from '@/components/ui/Container';
import { EmptyState } from '@/components/ui/EmptyState';
import { JsonLd } from '@/components/ui/JsonLd';
import { SectionHeading } from '@/components/ui/SectionHeading';
import { getStories } from '@/lib/api/client';
import { breadcrumbJsonLd } from '@/lib/jsonld';
import { buildPageMetadata, getSiteOrigin } from '@/lib/seo';
import { parseStoryListParams, buildStoriesHref } from '@/lib/stories';

export const revalidate = 120;

export const metadata: Metadata = buildPageMetadata({
  title: 'Historias',
  description:
    'Cuaderno editorial de Grieta Café: historias de origen, procesos, cultura cafetera y recetas para leer con calma.',
  path: '/historias',
});

const PAGE_SIZE = 7;

type HistoriasPageProps = {
  searchParams: Promise<Record<string, string | string[] | undefined>>;
};

export default async function HistoriasPage({ searchParams }: HistoriasPageProps) {
  const rawSearchParams = await searchParams;
  const { page, categoria } = parseStoryListParams(rawSearchParams);
  const result = await getStories({
    page,
    pageSize: PAGE_SIZE,
    categoria: categoria ?? undefined,
  });

  const origin = getSiteOrigin();
  const featured =
    !categoria && page === 1 && result.items.length > 0
      ? (result.items.find((story) => story.destacado) ?? result.items[0])
      : null;
  const gridStories = featured
    ? result.items.filter((story) => story.slug !== featured.slug)
    : result.items;
  const totalPages = result.total > 0 ? Math.max(1, result.totalPages) : 0;
  const outOfRange = result.total > 0 && gridStories.length === 0 && !featured;

  const headingTitle = categoria ? `Historias de ${categoria}` : 'Cuaderno abierto';
  const headingIntro = categoria
    ? `Relatos y notas del cuaderno editorial reunidos en la categoría ${categoria}.`
    : 'Territorio, procesos, oficios y tazas: las historias que acompañan cada microlote de Grieta Café.';

  return (
    <main id="contenido">
      <JsonLd
        data={breadcrumbJsonLd(
          [
            { name: 'Inicio', path: '/' },
            { name: 'Historias', path: '/historias' },
          ],
          origin,
        )}
      />
      <PageHero
        overline="Cuaderno editorial"
        title="Historias de origen, oficio y taza"
        lead="Leemos el café despacio: quién lo cultiva, cómo se transforma y qué se cuenta alrededor de una taza. Este es nuestro archivo de historias."
        imageSrc="/brand/editorial/territorio.svg"
        imageAlt="Mapa editorial del relieve y las quebradas del territorio cafetero"
      />

      {featured ? <StoryFeatured story={featured} /> : null}

      <section aria-labelledby="cuaderno-titulo" className="bg-hueso py-14 sm:py-20">
        <Container>
          <div className="flex flex-col gap-7 border-b border-arena/80 pb-8 lg:flex-row lg:items-end lg:justify-between lg:gap-10">
            <SectionHeading
              id="cuaderno-titulo"
              overline="Archivo editorial"
              title={headingTitle}
              intro={headingIntro}
              headingSize="lg"
            />
            <StoryFilters active={categoria} />
          </div>

          {gridStories.length > 0 ? (
            <div className="mt-10 grid gap-7 sm:grid-cols-2 sm:gap-8 lg:gap-10">
              {gridStories.map((story, index) => (
                <Reveal key={story.articuloHistoriaId} delay={index * 0.05} className="h-full">
                  <StoryCard
                    story={story}
                    headingLevel="h3"
                    priority={!featured && index === 0}
                  />
                </Reveal>
              ))}
            </div>
          ) : (
            <EmptyState
              className="mt-10"
              title={
                outOfRange
                  ? 'No hay más historias en esta página'
                  : categoria
                    ? `Todavía no hay historias de ${categoria}`
                    : 'El cuaderno se está llenando'
              }
              description={
                outOfRange
                  ? 'La página solicitada está fuera del archivo disponible. Vuelve al inicio del listado para seguir leyendo.'
                  : categoria
                    ? 'Estamos preparando nuevas historias para esta categoría. Mientras tanto, puedes explorar el resto del cuaderno.'
                    : 'Pronto publicaremos relatos de finca, procesos, cultura cafetera y recetas. Mientras tanto, puedes conocer nuestro origen.'
              }
              action={
                outOfRange ? (
                  <ButtonLink
                    href={buildStoriesHref({ categoria })}
                    variant="outline"
                  >
                    Ir a la primera página
                  </ButtonLink>
                ) : categoria ? (
                  <ButtonLink href="/historias" variant="outline">
                    Ver todas las historias
                  </ButtonLink>
                ) : (
                  <ButtonLink href="/origen" variant="outline">
                    Conocer el origen
                  </ButtonLink>
                )
              }
            />
          )}

          {!outOfRange ? (
            <StoryPagination page={page} totalPages={totalPages} categoria={categoria} />
          ) : null}
        </Container>
      </section>
    </main>
  );
}
