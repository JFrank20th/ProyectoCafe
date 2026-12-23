import type { ReactNode } from 'react';

import { cn } from '@/lib/cn';
import { Heading } from './typography';

type EmptyStateProps = {
  title: string;
  description: string;
  action?: ReactNode;
  className?: string;
  tone?: 'default' | 'light';
};

export function EmptyState({
  title,
  description,
  action,
  className,
  tone = 'default',
}: EmptyStateProps) {
  return (
    <div
      className={cn(
        'flex flex-col items-start gap-4 border border-dashed p-8 sm:p-10',
        tone === 'light'
          ? 'border-arena/40 bg-paper/5 text-crema'
          : 'border-arena bg-paper/70 text-tinta',
        className,
      )}
    >
      <span
        aria-hidden="true"
        className={cn(
          'block h-[2px] w-10',
          tone === 'light' ? 'bg-ambar' : 'bg-ambar',
        )}
      />
      <Heading as="h3" size="sm" tone={tone === 'light' ? 'light' : 'default'}>
        {title}
      </Heading>
      <p
        className={cn(
          'max-w-xl font-body text-sm leading-relaxed sm:text-base',
          tone === 'light' ? 'text-crema/90' : 'text-tinta/80',
        )}
      >
        {description}
      </p>
      {action ? <div className="pt-1">{action}</div> : null}
    </div>
  );
}
