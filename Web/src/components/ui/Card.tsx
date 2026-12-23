import type { HTMLAttributes } from 'react';

import { cn } from '@/lib/cn';

type CardProps = HTMLAttributes<HTMLDivElement> & {
  tone?: 'paper' | 'hueso' | 'cafe';
  interactive?: boolean;
};

export function Card({
  children,
  className,
  tone = 'paper',
  interactive = false,
  ...props
}: CardProps) {
  return (
    <div
      className={cn(
        'border border-arena/70',
        tone === 'paper' && 'bg-paper text-tinta',
        tone === 'hueso' && 'bg-crema/45 text-tinta',
        tone === 'cafe' && 'border-arena/25 bg-cafe text-paper',
        interactive &&
          'transition-transform duration-300 focus-within:ring-2 focus-within:ring-oliva focus-within:ring-offset-2 focus-within:ring-offset-hueso',
        className,
      )}
      {...props}
    >
      {children}
    </div>
  );
}
