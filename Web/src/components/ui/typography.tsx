import type { ElementType, ReactNode } from 'react';

import { cn } from '@/lib/cn';

type OverlineProps = {
  children: ReactNode;
  className?: string;
  tone?: 'default' | 'light';
};

export function Overline({ children, className, tone = 'default' }: OverlineProps) {
  return (
    <p
      className={cn(
        'font-label text-[0.72rem] font-semibold uppercase tracking-[0.24em] sm:text-[0.78rem]',
        tone === 'light' ? 'text-arena' : 'text-oliva',
        className,
      )}
    >
      {children}
    </p>
  );
}

type HeadingProps = {
  as?: ElementType;
  children: ReactNode;
  className?: string;
  size?: 'display' | 'xl' | 'lg' | 'md' | 'sm';
  tone?: 'default' | 'light';
  id?: string;
};

const headingSizes = {
  display:
    'text-[2.35rem] leading-[1.04] sm:text-5xl md:text-6xl lg:text-[4.5rem] xl:text-[5.25rem]',
  xl: 'text-3xl leading-[1.08] sm:text-4xl md:text-5xl lg:text-[3.5rem]',
  lg: 'text-[1.9rem] leading-[1.12] sm:text-3xl md:text-4xl',
  md: 'text-2xl leading-[1.18] sm:text-[1.75rem]',
  sm: 'text-xl leading-snug sm:text-2xl',
} as const;

export function Heading({
  as: Component = 'h2',
  children,
  className,
  size = 'lg',
  tone = 'default',
  id,
}: HeadingProps) {
  return (
    <Component
      id={id}
      className={cn(
        'font-display font-semibold tracking-[-0.015em]',
        tone === 'light' ? 'text-paper' : 'text-tinta',
        headingSizes[size],
        className,
      )}
    >
      {children}
    </Component>
  );
}

type BodyProps = {
  as?: ElementType;
  children: ReactNode;
  className?: string;
  size?: 'lg' | 'md' | 'sm';
  tone?: 'default' | 'muted' | 'light';
};

const bodySizes = {
  lg: 'text-[1.06rem] leading-[1.75] sm:text-lg',
  md: 'text-[0.98rem] leading-[1.7] sm:text-base',
  sm: 'text-sm leading-relaxed',
} as const;

export function Body({
  as: Component = 'p',
  children,
  className,
  size = 'md',
  tone = 'default',
}: BodyProps) {
  return (
    <Component
      className={cn(
        'font-body',
        bodySizes[size],
        tone === 'light'
          ? 'text-crema'
          : tone === 'muted'
            ? 'text-[#6A5B4F]'
            : 'text-tinta',
        className,
      )}
    >
      {children}
    </Component>
  );
}

export function Lead({
  children,
  className,
  tone = 'default',
}: {
  children: ReactNode;
  className?: string;
  tone?: 'default' | 'light';
}) {
  return (
    <p
      className={cn(
        'max-w-[58ch] font-body text-lg leading-[1.7] sm:text-xl',
        tone === 'light' ? 'text-crema' : 'text-tinta/85',
        className,
      )}
    >
      {children}
    </p>
  );
}

export function Caption({
  children,
  className,
  tone = 'default',
}: {
  children: ReactNode;
  className?: string;
  tone?: 'default' | 'light';
}) {
  return (
    <p
      className={cn(
        'font-label text-[0.7rem] uppercase tracking-[0.16em]',
        tone === 'light' ? 'text-arena' : 'text-[#6A5B4F]',
        className,
      )}
    >
      {children}
    </p>
  );
}

export function Rule({
  className,
  tone = 'default',
}: {
  className?: string;
  tone?: 'default' | 'light';
}) {
  return (
    <hr
      className={cn(
        'border-0 border-t',
        tone === 'light' ? 'border-arena/35' : 'border-arena/80',
        className,
      )}
    />
  );
}
