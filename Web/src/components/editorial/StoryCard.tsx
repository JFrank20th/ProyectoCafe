import Link from 'next/link';

import { Badge } from '@/components/ui/Badge';
import { Heading } from '@/components/ui/typography';
import type { PublicStorySummary } from '@/lib/api/types';
import { formatDate } from '@/lib/format';
import { StoryCover } from './StoryCover';

type StoryCardProps = {
  story: PublicStorySummary;
  headingLevel?: 'h2' | 'h3';
  priority?: boolean;
};

export function StoryCard({ story, headingLevel = 'h3', priority = false }: StoryCardProps) {
  const published = formatDate(story.publicadoEn);
  const excerpt = story.extracto?.trim();

  return (
    <article className="group relative flex h-full flex-col overflow-hidden border border-arena/75 bg-paper text-tinta transition-colors duration-200 focus-within:ring-2 focus-within:ring-oliva focus-within:ring-offset-2 focus-within:ring-offset-hueso">
      <StoryCover
        category={story.categoria}
        priority={priority}
        sizes="(min-width: 1024px) 33vw, (min-width: 640px) 50vw, 100vw"
        aspectClassName="aspect-[3/2]"
        className="border-0 border-b border-arena/70"
      />

      <div className="flex flex-1 flex-col p-5 sm:p-6">
        <Badge tone="outline" className="self-start">
          {story.categoria?.trim() || 'Cuaderno editorial'}
        </Badge>

        <Heading
          as={headingLevel}
          size="sm"
          className="mt-4 font-display text-[1.4rem] leading-[1.2] sm:text-[1.55rem]"
        >
          <Link
            href={`/historias/${story.slug}`}
            className="rounded-sm after:absolute after:inset-0 focus-visible:outline-none"
            aria-label={`Leer historia: ${story.titulo}`}
          >
            {story.titulo}
          </Link>
        </Heading>

        {excerpt ? (
          <p className="mt-3 line-clamp-3 font-body text-sm leading-[1.7] text-tinta/80">
            {excerpt}
          </p>
        ) : null}

        <div className="mt-auto flex flex-wrap items-center gap-x-2 gap-y-1 pt-5 font-label text-[0.66rem] uppercase tracking-[0.16em] text-[#6A5B4F]">
          {story.autor ? <span>{story.autor}</span> : null}
          {story.autor && published ? <span aria-hidden="true">·</span> : null}
          {published ? <span>{published}</span> : null}
          {!story.autor && !published ? <span>Cuaderno editorial</span> : null}
        </div>
      </div>
    </article>
  );
}
