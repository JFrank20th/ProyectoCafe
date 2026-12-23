import Image from 'next/image';

import { cn } from '@/lib/cn';
import { getStoryArt } from '@/lib/stories';

type StoryCoverProps = {
  category?: string | null;
  alt?: string;
  priority?: boolean;
  sizes?: string;
  className?: string;
  imageClassName?: string;
  aspectClassName?: string;
};

/**
 * Portada editorial de una historia. Mientras la API pública solo expone
 * `ImagenPortadaId`, se usa la ilustración de marca acorde a la categoría.
 */
export function StoryCover({
  category,
  alt,
  priority = false,
  sizes = '(min-width: 1024px) 50vw, 100vw',
  className,
  imageClassName,
  aspectClassName = 'aspect-[3/2]',
}: StoryCoverProps) {
  const art = getStoryArt(category);

  return (
    <div
      className={cn(
        'relative overflow-hidden border border-arena/70 bg-crema/40',
        aspectClassName,
        className,
      )}
    >
      <Image
        src={art.src}
        alt={alt?.trim() || art.alt}
        fill
        priority={priority}
        unoptimized
        sizes={sizes}
        className={cn('object-cover', imageClassName)}
      />
    </div>
  );
}
