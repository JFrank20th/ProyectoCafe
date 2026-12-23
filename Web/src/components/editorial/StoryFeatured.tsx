import Link from 'next/link';

import { Badge } from '@/components/ui/Badge';
import { TextLink } from '@/components/ui/Button';
import { Container } from '@/components/ui/Container';
import { Heading, Lead, Overline } from '@/components/ui/typography';
import type { PublicStorySummary } from '@/lib/api/types';
import { formatDate } from '@/lib/format';
import { StoryCover } from './StoryCover';

export function StoryFeatured({ story }: { story: PublicStorySummary }) {
  const published = formatDate(story.publicadoEn);

  return (
    <section
      aria-labelledby="historia-destacada-titulo"
      className="border-b border-arena/70 bg-paper py-14 sm:py-20"
    >
      <Container>
        <div className="grid overflow-hidden border border-arena/80 bg-hueso/60 lg:grid-cols-[3fr_2fr]">
          <div className="relative min-h-[280px] sm:min-h-[380px] lg:min-h-[520px]">
            <StoryCover
              category={story.categoria}
              priority
              sizes="(min-width: 1024px) 60vw, 100vw"
              aspectClassName="h-full min-h-[280px] sm:min-h-[380px] lg:min-h-[520px]"
              className="border-0"
            />
            <div className="absolute left-5 top-5 z-10">
              <Badge tone="light">{story.categoria?.trim() || 'Cuaderno editorial'}</Badge>
            </div>
          </div>

          <div className="flex flex-col justify-between gap-8 p-6 sm:p-10 lg:p-12">
            <div>
              <Overline>Historia destacada</Overline>
              <Heading
                id="historia-destacada-titulo"
                as="h2"
                size="lg"
                className="mt-4"
              >
                <Link
                  href={`/historias/${story.slug}`}
                  className="rounded-sm transition-colors hover:text-cafe focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva focus-visible:ring-offset-2 focus-visible:ring-offset-paper"
                >
                  {story.titulo}
                </Link>
              </Heading>
              {story.extracto?.trim() ? (
                <Lead className="mt-4">{story.extracto.trim()}</Lead>
              ) : null}
            </div>

            <div>
              <div className="flex flex-wrap items-center gap-x-3 gap-y-1 font-label text-[0.68rem] uppercase tracking-[0.16em] text-[#6A5B4F]">
                {story.autor ? <span>{story.autor}</span> : null}
                {story.autor && published ? <span aria-hidden="true">·</span> : null}
                {published ? <span>{published}</span> : null}
              </div>
              <div className="mt-6">
                <TextLink href={`/historias/${story.slug}`}>Leer la historia</TextLink>
              </div>
            </div>
          </div>
        </div>
      </Container>
    </section>
  );
}
