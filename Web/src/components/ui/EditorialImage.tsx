import Image from 'next/image';

import { cn } from '@/lib/cn';
import { Parallax } from '@/components/motion/Parallax';
import { Caption } from './typography';

type EditorialImageProps = {
  src: string;
  alt: string;
  width?: number;
  height?: number;
  fill?: boolean;
  priority?: boolean;
  sizes?: string;
  className?: string;
  imageClassName?: string;
  caption?: string;
  credit?: string;
  aspectClassName?: string;
  tone?: 'default' | 'light';
  /** Activa un parallax leve solo en desktop con movimiento permitido. */
  parallax?: boolean;
};

function isSvg(source: string): boolean {
  return /\.svg($|\?)/i.test(source);
}

export function EditorialImage({
  src,
  alt,
  width = 1200,
  height = 900,
  fill = false,
  priority = false,
  sizes,
  className,
  imageClassName,
  caption,
  credit,
  aspectClassName = 'aspect-[4/5]',
  tone = 'default',
  parallax = false,
}: EditorialImageProps) {
  const remoteSvg = isSvg(src);
  const image = fill ? (
    <Image
      src={src}
      alt={alt}
      fill
      priority={priority}
      sizes={sizes ?? '(min-width: 1024px) 50vw, 100vw'}
      unoptimized={remoteSvg}
      className={cn('object-cover', imageClassName)}
    />
  ) : (
    <Image
      src={src}
      alt={alt}
      width={width}
      height={height}
      priority={priority}
      sizes={sizes}
      unoptimized={remoteSvg}
      className={cn('h-auto w-full object-cover', imageClassName)}
    />
  );

  return (
    <figure className={cn('group', className)}>
      <div
        className={cn(
          'relative overflow-hidden border border-arena/70 bg-crema/40',
          fill && aspectClassName,
        )}
      >
        {parallax ? (
          <Parallax className="absolute inset-0" strength={3}>
            {image}
          </Parallax>
        ) : (
          image
        )}
      </div>
      {caption ? (
        <figcaption className="mt-3 flex flex-wrap items-baseline justify-between gap-x-4 gap-y-1">
          <Caption tone={tone === 'light' ? 'light' : 'default'} className="normal-case tracking-[0.04em] text-[0.78rem]">
            {caption}
          </Caption>
          {credit ? (
            <Caption tone={tone === 'light' ? 'light' : 'default'} className="normal-case tracking-[0.04em] text-[0.7rem]">
              {credit}
            </Caption>
          ) : null}
        </figcaption>
      ) : null}
    </figure>
  );
}
