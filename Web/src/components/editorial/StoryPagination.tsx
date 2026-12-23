import Link from 'next/link';

import { cn } from '@/lib/cn';
import { buildStoriesHref, getPaginationItems } from '@/lib/stories';

type StoryPaginationProps = {
  page: number;
  totalPages: number;
  categoria: string | null;
};

const linkClasses =
  'inline-flex min-h-11 min-w-11 items-center justify-center rounded-sm border px-3 font-label text-[0.7rem] font-semibold uppercase tracking-[0.16em] transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva focus-visible:ring-offset-2 focus-visible:ring-offset-hueso';

export function StoryPagination({ page, totalPages, categoria }: StoryPaginationProps) {
  if (totalPages <= 1) {
    return null;
  }

  const items = getPaginationItems(page, totalPages);
  const hasPrev = page > 1;
  const hasNext = page < totalPages;

  return (
    <nav
      aria-label="Paginación de historias"
      className="mt-12 flex flex-col items-center gap-4 border-t border-arena/80 pt-8 sm:flex-row sm:justify-between"
    >
      <p className="font-label text-[0.68rem] uppercase tracking-[0.16em] text-[#6A5B4F]">
        Página {page} de {totalPages}
      </p>

      <div className="flex flex-wrap items-center justify-center gap-2">
        {hasPrev ? (
          <Link
            href={buildStoriesHref({ categoria, page: page - 1 })}
            rel="prev"
            className={cn(linkClasses, 'border-arena bg-paper/70 text-tinta hover:border-oliva')}
          >
            Anterior
          </Link>
        ) : (
          <span
            aria-disabled="true"
            className={cn(linkClasses, 'cursor-not-allowed border-arena/50 text-tinta/40')}
          >
            Anterior
          </span>
        )}

        <ul className="flex items-center gap-1.5">
          {items.map((item, index) =>
            item === 'ellipsis' ? (
              <li
                key={`ellipsis-${index}`}
                aria-hidden="true"
                className="px-1 font-body text-sm text-tinta/60"
              >
                …
              </li>
            ) : (
              <li key={item}>
                <Link
                  href={buildStoriesHref({ categoria, page: item })}
                  aria-current={item === page ? 'page' : undefined}
                  aria-label={`Página ${item}`}
                  className={cn(
                    linkClasses,
                    item === page
                      ? 'border-oliva bg-oliva text-paper'
                      : 'border-arena bg-paper/70 text-tinta hover:border-oliva',
                  )}
                >
                  {item}
                </Link>
              </li>
            ),
          )}
        </ul>

        {hasNext ? (
          <Link
            href={buildStoriesHref({ categoria, page: page + 1 })}
            rel="next"
            className={cn(linkClasses, 'border-arena bg-paper/70 text-tinta hover:border-oliva')}
          >
            Siguiente
          </Link>
        ) : (
          <span
            aria-disabled="true"
            className={cn(linkClasses, 'cursor-not-allowed border-arena/50 text-tinta/40')}
          >
            Siguiente
          </span>
        )}
      </div>
    </nav>
  );
}
