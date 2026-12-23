import Link from 'next/link';
import type { ButtonHTMLAttributes, ReactNode } from 'react';

import { cn } from '@/lib/cn';

type Variant = 'primary' | 'outline' | 'light' | 'ghost';
type Size = 'md' | 'sm';

const baseClasses =
  'inline-flex min-h-11 items-center justify-center gap-2 rounded-sm font-body text-[0.82rem] font-semibold uppercase tracking-[0.12em] transition-colors duration-200 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva focus-visible:ring-offset-2 focus-visible:ring-offset-hueso disabled:cursor-not-allowed disabled:opacity-60';

const variantClasses: Record<Variant, string> = {
  primary: 'bg-ambar text-tinta hover:bg-ocre hover:text-paper',
  outline: 'border border-tinta/45 bg-transparent text-tinta hover:border-tinta hover:bg-tinta hover:text-hueso',
  light:
    'border border-paper/55 bg-transparent text-paper hover:border-paper hover:bg-paper hover:text-cafe focus-visible:ring-arena focus-visible:ring-offset-cafe',
  ghost: 'bg-transparent text-tinta underline decoration-arena underline-offset-4 hover:decoration-tinta',
};

const sizeClasses: Record<Size, string> = {
  md: 'px-6 py-3',
  sm: 'px-4 py-2 text-[0.74rem]',
};

function ArrowIcon({ className }: { className?: string }) {
  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 20 20"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.6"
      className={cn('h-4 w-4', className)}
    >
      <path d="M4 10h11M11 5l5 5-5 5" strokeLinecap="round" strokeLinejoin="round" />
    </svg>
  );
}

type ButtonLinkProps = {
  href: string;
  children: ReactNode;
  variant?: Variant;
  size?: Size;
  className?: string;
  withArrow?: boolean;
  ariaLabel?: string;
  external?: boolean;
};

export function ButtonLink({
  href,
  children,
  variant = 'primary',
  size = 'md',
  className,
  withArrow = true,
  ariaLabel,
  external = false,
}: ButtonLinkProps) {
  const classes = cn(baseClasses, variantClasses[variant], sizeClasses[size], className);

  if (external) {
    return (
      <a
        href={href}
        className={classes}
        aria-label={ariaLabel}
        target="_blank"
        rel="noopener noreferrer"
      >
        {children}
        {withArrow ? <ArrowIcon /> : null}
      </a>
    );
  }

  return (
    <Link href={href} className={classes} aria-label={ariaLabel}>
      {children}
      {withArrow ? <ArrowIcon /> : null}
    </Link>
  );
}

type ButtonProps = ButtonHTMLAttributes<HTMLButtonElement> & {
  variant?: Variant;
  size?: Size;
  withArrow?: boolean;
};

export function Button({
  children,
  variant = 'primary',
  size = 'md',
  className,
  type = 'button',
  withArrow = false,
  ...props
}: ButtonProps) {
  return (
    <button
      type={type}
      className={cn(baseClasses, variantClasses[variant], sizeClasses[size], className)}
      {...props}
    >
      {children}
      {withArrow ? <ArrowIcon /> : null}
    </button>
  );
}

export function TextLink({
  href,
  children,
  className,
  external = false,
}: {
  href: string;
  children: ReactNode;
  className?: string;
  external?: boolean;
}) {
  const classes = cn(
    'inline-flex items-center gap-2 font-body text-sm font-semibold text-oliva underline decoration-arena decoration-2 underline-offset-4 transition-colors hover:text-tinta hover:decoration-tinta focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva focus-visible:ring-offset-2 focus-visible:ring-offset-hueso',
    className,
  );

  if (external) {
    return (
      <a href={href} className={classes} target="_blank" rel="noopener noreferrer">
        {children}
        <ArrowIcon className="h-3.5 w-3.5" />
      </a>
    );
  }

  return (
    <Link href={href} className={classes}>
      {children}
      <ArrowIcon className="h-3.5 w-3.5" />
    </Link>
  );
}
