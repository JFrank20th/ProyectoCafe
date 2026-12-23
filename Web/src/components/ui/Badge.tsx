import type { ReactNode } from 'react';

import { cn } from '@/lib/cn';

type BadgeProps = {
  children: ReactNode;
  className?: string;
  tone?: 'default' | 'light' | 'outline';
};

export function Badge({ children, className, tone = 'default' }: BadgeProps) {
  return (
    <span
      className={cn(
        'inline-flex items-center rounded-full px-3 py-1 font-label text-[0.68rem] font-semibold uppercase tracking-[0.16em]',
        tone === 'default' && 'bg-oliva text-paper',
        tone === 'light' && 'bg-paper/90 text-cafe',
        tone === 'outline' && 'border border-arena text-oliva',
        className,
      )}
    >
      {children}
    </span>
  );
}
