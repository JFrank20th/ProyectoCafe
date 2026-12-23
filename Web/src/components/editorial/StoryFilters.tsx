import Link from 'next/link';

import { cn } from '@/lib/cn';
import { STORY_CATEGORIES, buildStoriesHref } from '@/lib/stories';

type StoryFiltersProps = {
  active: string | null;
};

export function StoryFilters({ active }: StoryFiltersProps) {
  const items = [
    { label: 'Todas', value: null },
    ...STORY_CATEGORIES.map((category) => ({ label: category, value: category })),
  ];

  return (
    <nav aria-label="Filtrar historias por categoría">
      <ul className="flex flex-wrap items-center gap-2">
        {items.map((item) => {
          const isActive = active === item.value;
          return (
            <li key={item.label}>
              <Link
                href={buildStoriesHref({ categoria: item.value })}
                aria-current={isActive ? 'page' : undefined}
                className={cn(
                  'inline-flex min-h-11 items-center rounded-full border px-4 py-2 font-label text-[0.7rem] font-semibold uppercase tracking-[0.16em] transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva focus-visible:ring-offset-2 focus-visible:ring-offset-hueso',
                  isActive
                    ? 'border-oliva bg-oliva text-paper'
                    : 'border-arena bg-paper/70 text-tinta hover:border-oliva hover:text-oliva',
                )}
              >
                {item.label}
              </Link>
            </li>
          );
        })}
      </ul>
    </nav>
  );
}
