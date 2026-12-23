import Image from 'next/image';
import Link from 'next/link';

import { cn } from '@/lib/cn';

type LogoProps = {
  variant?: 'color' | 'blanco' | 'negro';
  className?: string;
  imageClassName?: string;
  withTagline?: boolean;
  priority?: boolean;
};

const LOGO_SOURCES = {
  color: {
    withTagline: '/brand/logos/grieta-logo-horizontal-tagline-color.svg',
    plain: '/brand/logos/grieta-logo-horizontal-color.svg',
  },
  blanco: {
    withTagline: '/brand/logos/grieta-logo-horizontal-tagline-blanco.svg',
    plain: '/brand/logos/grieta-logo-horizontal-blanco.svg',
  },
  negro: {
    withTagline: '/brand/logos/grieta-logo-horizontal-tagline-negro.svg',
    plain: '/brand/logos/grieta-logo-horizontal-negro.svg',
  },
} as const;

export function Logo({
  variant = 'color',
  className,
  imageClassName,
  withTagline = false,
  priority = false,
}: LogoProps) {
  const src = withTagline
    ? LOGO_SOURCES[variant].withTagline
    : LOGO_SOURCES[variant].plain;

  return (
    <Link
      href="/"
      aria-label="Grieta Café — ir al inicio"
      className={cn(
        'inline-flex items-center rounded-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ambar focus-visible:ring-offset-2 focus-visible:ring-offset-transparent',
        className,
      )}
    >
      <Image
        src={src}
        alt="Grieta Café"
        width={540}
        height={180}
        priority={priority}
        unoptimized
        className={cn('h-auto w-[148px] sm:w-[172px]', imageClassName)}
      />
    </Link>
  );
}
