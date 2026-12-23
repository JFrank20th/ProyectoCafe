'use client';

import Image from 'next/image';
import { motion, useReducedMotion } from 'motion/react';
import { useCallback, useEffect, useRef, useState } from 'react';

import { Container } from '@/components/ui/Container';
import { SectionHeading } from '@/components/ui/SectionHeading';

const GALLERY_ITEMS = [
  {
    src: '/brand/editorial/galeria-territorio.svg',
    alt: 'Amanecer sobre las montañas cafeteras',
    title: 'Territorio',
    caption: 'La cordillera marca la altura, la luz y el ritmo de la cosecha.',
  },
  {
    src: '/brand/editorial/galeria-manos.svg',
    alt: 'Manos recogiendo cerezas de café maduras',
    title: 'Manos',
    caption: 'Cada cereza se elige a mano, en su punto exacto de maduración.',
  },
  {
    src: '/brand/editorial/galeria-grano.svg',
    alt: 'Granos de café tostado en primer plano',
    title: 'Grano',
    caption: 'El tueste acompaña el perfil del lote sin tapar su origen.',
  },
  {
    src: '/brand/editorial/galeria-taza.svg',
    alt: 'Taza de café recién colado con vapor',
    title: 'Taza',
    caption: 'Al final, una taza clara que cuenta todo lo anterior.',
  },
] as const;

function ArrowIcon({ direction }: { direction: 'prev' | 'next' }) {
  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 20 20"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.6"
      className="h-4 w-4"
    >
      <path
        d={direction === 'prev' ? 'M12 4 6 10l6 6' : 'M8 4l6 6-6 6'}
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}

export function Gallery() {
  const reduceMotion = useReducedMotion();
  const scrollerRef = useRef<HTMLDivElement>(null);
  const [activeIndex, setActiveIndex] = useState(0);
  const [progress, setProgress] = useState(0);
  const [canPrev, setCanPrev] = useState(false);
  const [canNext, setCanNext] = useState(true);

  const updateScrollState = useCallback(() => {
    const scroller = scrollerRef.current;
    if (!scroller) {
      return;
    }
    const maxScroll = scroller.scrollWidth - scroller.clientWidth;
    const ratio = maxScroll > 0 ? Math.min(1, Math.max(0, scroller.scrollLeft / maxScroll)) : 0;
    setProgress(ratio);
    setCanPrev(scroller.scrollLeft > 4);
    setCanNext(maxScroll > 0 && scroller.scrollLeft < maxScroll - 4);

    const items = Array.from(
      scroller.querySelectorAll<HTMLElement>('[data-gallery-item]'),
    );
    if (items.length > 0) {
      const center = scroller.scrollLeft + scroller.clientWidth / 2;
      let closest = 0;
      let closestDistance = Number.POSITIVE_INFINITY;
      items.forEach((item, index) => {
        const itemCenter = item.offsetLeft + item.offsetWidth / 2;
        const distance = Math.abs(itemCenter - center);
        if (distance < closestDistance) {
          closestDistance = distance;
          closest = index;
        }
      });
      setActiveIndex(closest);
    }
  }, []);

  useEffect(() => {
    const scroller = scrollerRef.current;
    if (!scroller) {
      return;
    }
    updateScrollState();
    scroller.addEventListener('scroll', updateScrollState, { passive: true });
    window.addEventListener('resize', updateScrollState);
    return () => {
      scroller.removeEventListener('scroll', updateScrollState);
      window.removeEventListener('resize', updateScrollState);
    };
  }, [updateScrollState]);

  const scrollToIndex = (index: number) => {
    const scroller = scrollerRef.current;
    if (!scroller) {
      return;
    }
    const clamped = Math.min(GALLERY_ITEMS.length - 1, Math.max(0, index));
    const items = scroller.querySelectorAll<HTMLElement>('[data-gallery-item]');
    const target = items[clamped];
    if (!target) {
      return;
    }
    scroller.scrollTo({
      left: Math.max(0, target.offsetLeft - scroller.offsetLeft),
      behavior: reduceMotion ? 'auto' : 'smooth',
    });
  };

  return (
    <section aria-labelledby="galeria-titulo" className="bg-hueso py-20 sm:py-28">
      <Container className="mb-10 flex flex-col gap-6 sm:flex-row sm:items-end sm:justify-between">
        <SectionHeading
          id="galeria-titulo"
          overline="Cuaderno visual"
          title="Del territorio a la taza"
          headingSize="xl"
        />
        <div className="flex max-w-sm flex-col gap-4 sm:items-end">
          <p id="galeria-ayuda" className="font-body text-sm leading-relaxed text-tinta/70 sm:text-right">
            Recorre la galería en horizontal. También puedes usar las flechas del teclado o los
            botones para avanzar.
          </p>
          <div className="flex items-center gap-3">
            <button
              type="button"
              onClick={() => scrollToIndex(activeIndex - 1)}
              disabled={!canPrev}
              aria-label="Ver imagen anterior de la galería"
              className="inline-flex h-11 w-11 items-center justify-center rounded-full border border-arena bg-paper text-tinta transition-colors hover:border-oliva hover:text-oliva focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva focus-visible:ring-offset-2 focus-visible:ring-offset-hueso disabled:cursor-not-allowed disabled:opacity-40"
            >
              <ArrowIcon direction="prev" />
            </button>
            <p
              aria-live="polite"
              className="min-w-[4.5rem] text-center font-label text-[0.68rem] font-semibold uppercase tracking-[0.18em] text-[#6A5B4F]"
            >
              0{activeIndex + 1} / 0{GALLERY_ITEMS.length}
            </p>
            <button
              type="button"
              onClick={() => scrollToIndex(activeIndex + 1)}
              disabled={!canNext}
              aria-label="Ver siguiente imagen de la galería"
              className="inline-flex h-11 w-11 items-center justify-center rounded-full border border-arena bg-paper text-tinta transition-colors hover:border-oliva hover:text-oliva focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva focus-visible:ring-offset-2 focus-visible:ring-offset-hueso disabled:cursor-not-allowed disabled:opacity-40"
            >
              <ArrowIcon direction="next" />
            </button>
          </div>
        </div>
      </Container>

      <div
        ref={scrollerRef}
        role="region"
        aria-label="Galería horizontal de territorio, manos, grano y taza"
        aria-describedby="galeria-ayuda"
        tabIndex={0}
        data-lenis-prevent-horizontal
        className="scrollbar-none relative flex snap-x snap-mandatory gap-5 overflow-x-auto px-5 pb-4 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva focus-visible:ring-inset sm:gap-7 sm:px-8 lg:px-10 xl:px-12"
      >
        {GALLERY_ITEMS.map((item, index) => (
          <motion.figure
            key={item.title}
            data-gallery-item=""
            initial={reduceMotion ? false : { opacity: 0, y: 22 }}
            whileInView={{ opacity: 1, y: 0 }}
            viewport={{ once: true, amount: 0.15 }}
            transition={{
              duration: 0.55,
              delay: reduceMotion ? 0 : index * 0.06,
              ease: [0.22, 1, 0.36, 1],
            }}
            className="w-[78vw] min-w-[78vw] snap-start sm:w-[52vw] sm:min-w-[52vw] lg:w-[38vw] lg:min-w-[38vw]"
          >
            <div className="relative aspect-[4/5] overflow-hidden border border-arena/70 bg-crema/40">
              <Image
                src={item.src}
                alt={item.alt}
                fill
                unoptimized
                sizes="(min-width: 1024px) 38vw, (min-width: 640px) 52vw, 78vw"
                className="object-cover transition-transform duration-700 ease-out hover:scale-[1.03] motion-reduce:transition-none"
              />
            </div>
            <figcaption className="mt-4 flex items-baseline gap-3">
              <span className="font-label text-[0.68rem] font-semibold uppercase tracking-[0.2em] text-oliva">
                0{index + 1} · {item.title}
              </span>
              <span className="font-body text-xs leading-relaxed text-tinta/70 sm:text-sm">
                {item.caption}
              </span>
            </figcaption>
          </motion.figure>
        ))}
      </div>

      <Container className="mt-6">
        <div
          aria-hidden="true"
          className="h-px w-full overflow-hidden bg-arena/70"
        >
          <div
            className="h-full w-full origin-left bg-oliva"
            style={{ transform: `scaleX(${Math.max(0.04, progress)})` }}
          />
        </div>
      </Container>
    </section>
  );
}
