import type { ReactNode } from 'react';

import { cn } from '@/lib/cn';
import { Heading, Lead, Overline } from './typography';

type SectionHeadingProps = {
  overline: string;
  title: ReactNode;
  intro?: ReactNode;
  align?: 'left' | 'center';
  tone?: 'default' | 'light';
  className?: string;
  headingSize?: 'xl' | 'lg' | 'md';
  id?: string;
};

export function SectionHeading({
  overline,
  title,
  intro,
  align = 'left',
  tone = 'default',
  className,
  headingSize = 'lg',
  id,
}: SectionHeadingProps) {
  return (
    <div
      className={cn(
        'max-w-3xl',
        align === 'center' && 'mx-auto text-center',
        className,
      )}
    >
      <Overline tone={tone === 'light' ? 'light' : 'default'}>{overline}</Overline>
      <Heading
        id={id}
        as="h2"
        size={headingSize}
        tone={tone === 'light' ? 'light' : 'default'}
        className="mt-4"
      >
        {title}
      </Heading>
      {intro ? (
        <Lead
          tone={tone === 'light' ? 'light' : 'default'}
          className={cn('mt-5', align === 'center' && 'mx-auto')}
        >
          {intro}
        </Lead>
      ) : null}
    </div>
  );
}
