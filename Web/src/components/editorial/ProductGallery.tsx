'use client';

import Image from 'next/image';
import { motion, useReducedMotion } from 'motion/react';
import { useState } from 'react';

import { cn } from '@/lib/cn';
import type { ProductImage } from '@/lib/shop';
import { isSvgImageSrc } from '@/lib/stories';

type ProductGalleryProps = {
  images: ProductImage[];
  productName: string;
};

export function ProductGallery({ images, productName }: ProductGalleryProps) {
  const reduceMotion = useReducedMotion();
  const [selectedIndex, setSelectedIndex] = useState(0);
  const safeImages = images.length > 0 ? images : [];
  const activeIndex = Math.min(selectedIndex, Math.max(0, safeImages.length - 1));
  const active = safeImages[activeIndex];

  if (!active) {
    return null;
  }

  return (
    <div className="space-y-4">
      <figure className="m-0">
        <div className="relative aspect-[4/5] w-full overflow-hidden border border-arena/70 bg-crema/40">
          <motion.div
            key={active.src}
            className="absolute inset-0"
            initial={reduceMotion ? false : { opacity: 0.45, scale: 1.015 }}
            animate={{ opacity: 1, scale: 1 }}
            transition={{ duration: reduceMotion ? 0 : 0.35, ease: [0.22, 1, 0.36, 1] }}
          >
            <Image
              src={active.src}
              alt={active.alt}
              fill
              priority={activeIndex === 0}
              unoptimized={isSvgImageSrc(active.src)}
              sizes="(min-width: 1024px) 54vw, 100vw"
              className="object-cover"
            />
          </motion.div>
        </div>
        <figcaption className="mt-3 flex flex-wrap items-baseline justify-between gap-x-4 gap-y-1 font-label text-[0.68rem] uppercase tracking-[0.14em] text-[#6A5B4F]">
          <span>{active.caption}</span>
          {active.credit ? <span className="normal-case tracking-[0.02em]">{active.credit}</span> : null}
        </figcaption>
      </figure>

      {safeImages.length > 1 ? (
        <ul
          aria-label={`Mini galería de ${productName}`}
          className="grid grid-cols-3 gap-3"
        >
          {safeImages.map((image, index) => {
            const isActive = index === activeIndex;
            return (
              <li key={`${image.src}-${index}`}>
                <button
                  type="button"
                  onClick={() => setSelectedIndex(index)}
                  aria-label={`Ver imagen ${index + 1} de ${safeImages.length}: ${image.caption}`}
                  aria-pressed={isActive}
                  className={cn(
                    'group relative block aspect-[4/3] w-full overflow-hidden border bg-crema/40 transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva focus-visible:ring-offset-2 focus-visible:ring-offset-hueso',
                    isActive
                      ? 'border-oliva ring-2 ring-oliva ring-offset-2 ring-offset-hueso'
                      : 'border-arena/70 hover:border-oliva',
                  )}
                >
                  <Image
                    src={image.src}
                    alt=""
                    fill
                    unoptimized={isSvgImageSrc(image.src)}
                    sizes="160px"
                    className="object-cover transition-transform duration-300 group-hover:scale-[1.04]"
                  />
                </button>
              </li>
            );
          })}
        </ul>
      ) : null}
    </div>
  );
}
