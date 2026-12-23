import type { ReactNode } from 'react';

import { cn } from '@/lib/cn';

type ContainerProps = {
  children: ReactNode;
  className?: string;
  size?: 'wide' | 'default' | 'narrow';
};

const sizeClasses = {
  wide: 'max-w-[1440px]',
  default: 'max-w-[1240px]',
  narrow: 'max-w-3xl',
} as const;

export function Container({ children, className, size = 'default' }: ContainerProps) {
  return (
    <div
      className={cn(
        'mx-auto w-full px-5 sm:px-8 lg:px-10 xl:px-12',
        sizeClasses[size],
        className,
      )}
    >
      {children}
    </div>
  );
}
