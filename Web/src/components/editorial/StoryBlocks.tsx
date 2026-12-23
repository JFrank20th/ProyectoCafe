import Image from 'next/image';

import { Reveal } from '@/components/motion/Reveal';
import { EmptyState } from '@/components/ui/EmptyState';
import { Caption } from '@/components/ui/typography';
import { cn } from '@/lib/cn';
import {
  isOptimizableImageSrc,
  isSvgImageSrc,
  type StoryBlock,
  type StoryImageRef,
} from '@/lib/stories';

type StoryBlocksProps = {
  blocks: StoryBlock[];
  title: string;
};

type BlockImageProps = {
  image: StoryImageRef;
  fallbackAlt: string;
  priority?: boolean;
  sizes: string;
  aspectClassName?: string;
};

function BlockImage({
  image,
  fallbackAlt,
  priority = false,
  sizes,
  aspectClassName = 'aspect-[3/2]',
}: BlockImageProps) {
  const src = image.url.trim();
  if (!src) {
    return null;
  }

  const alt = image.alt?.trim() || fallbackAlt;
  const credit = image.credito?.trim();
  const optimizable = isOptimizableImageSrc(src);

  return (
    <figure className="group m-0">
      <div
        className={cn(
          'relative overflow-hidden border border-arena/70 bg-crema/40',
          aspectClassName,
        )}
      >
        {optimizable ? (
          <Image
            src={src}
            alt={alt}
            fill
            priority={priority}
            unoptimized={isSvgImageSrc(src)}
            sizes={sizes}
            className="object-cover"
          />
        ) : (
          // URLs externas fuera del contenedor `web-media` no pasan por el optimizador.
          // eslint-disable-next-line @next/next/no-img-element
          <img
            src={src}
            alt={alt}
            loading={priority ? 'eager' : 'lazy'}
            decoding="async"
            className="h-full w-full object-cover"
          />
        )}
      </div>
      {credit ? (
        <figcaption className="mt-3">
          <Caption className="normal-case tracking-[0.04em] text-[0.74rem]">
            Crédito · {credit}
          </Caption>
        </figcaption>
      ) : null}
    </figure>
  );
}

export function StoryBlocks({ blocks, title }: StoryBlocksProps) {
  if (blocks.length === 0) {
    return (
      <EmptyState
        title="Esta historia todavía se está escribiendo"
        description="El equipo editorial está terminando de darle forma a este cuaderno. Vuelve pronto para leerla completa."
      />
    );
  }

  let imageIndex = 0;

  return (
    <div className="space-y-10 sm:space-y-14">
      {blocks.map((block, index) => {
        const key = `${block.tipo}-${index}`;

        if (block.tipo === 'parrafo') {
          const paragraphs = block.texto
            .split(/\n{2,}/)
            .map((paragraph) => paragraph.trim())
            .filter(Boolean);

          return (
            <div key={key} className="mx-auto max-w-[68ch]">
              {paragraphs.map((paragraph, paragraphIndex) => (
                <p
                  key={paragraphIndex}
                  className={cn(
                    'whitespace-pre-line font-body text-[1.05rem] leading-[1.82] text-tinta/90 sm:text-[1.12rem]',
                    paragraphIndex > 0 && 'mt-5',
                  )}
                >
                  {paragraph}
                </p>
              ))}
            </div>
          );
        }

        if (block.tipo === 'imagen') {
          imageIndex += 1;
          return (
            <Reveal key={key} className="mx-auto max-w-[1040px]">
              <BlockImage
                image={block}
                fallbackAlt={`Imagen ${imageIndex} del artículo «${title}»`}
                sizes="(min-width: 1240px) 1040px, (min-width: 768px) 90vw, 100vw"
              />
            </Reveal>
          );
        }

        if (block.tipo === 'cita') {
          return (
            <Reveal key={key} className="mx-auto max-w-[760px]">
              <figure className="border-l-2 border-ambar pl-5 sm:pl-7">
                <blockquote className="font-display text-2xl italic leading-[1.35] text-cafe sm:text-[2rem]">
                  <p>«{block.texto}»</p>
                </blockquote>
                {block.autor ? (
                  <figcaption className="mt-4 font-label text-[0.72rem] uppercase tracking-[0.18em] text-oliva">
                    — {block.autor}
                  </figcaption>
                ) : null}
              </figure>
            </Reveal>
          );
        }

        if (block.tipo === 'galeria') {
          return (
            <Reveal key={key} className="mx-auto grid max-w-[1040px] gap-5 sm:grid-cols-2">
              {block.imagenes.map((image, galleryIndex) => (
                <BlockImage
                  key={`${image.url}-${galleryIndex}`}
                  image={image}
                  fallbackAlt={`Imagen ${galleryIndex + 1} de la galería del artículo «${title}»`}
                  sizes="(min-width: 1024px) 500px, (min-width: 640px) 50vw, 100vw"
                />
              ))}
            </Reveal>
          );
        }

        return (
          <Reveal key={key} className="mx-auto max-w-[760px]">
            <section
              aria-label={block.titulo || 'Datos del artículo'}
              className="border border-arena/80 bg-paper p-6 sm:p-8"
            >
              {block.titulo ? (
                <h2 className="font-display text-2xl leading-tight text-tinta">{block.titulo}</h2>
              ) : null}
              <dl
                className={cn(
                  'grid gap-4 sm:grid-cols-2',
                  block.titulo ? 'mt-5' : '',
                )}
              >
                {block.items.map((item, itemIndex) => (
                  <div
                    key={`${item.etiqueta}-${itemIndex}`}
                    className="border-t border-arena/70 pt-3"
                  >
                    <dt className="font-label text-[0.66rem] uppercase tracking-[0.18em] text-oliva">
                      {item.etiqueta}
                    </dt>
                    <dd className="mt-1 font-body text-base font-semibold leading-snug text-tinta">
                      {item.valor}
                    </dd>
                  </div>
                ))}
              </dl>
            </section>
          </Reveal>
        );
      })}
    </div>
  );
}
