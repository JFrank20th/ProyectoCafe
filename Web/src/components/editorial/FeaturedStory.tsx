import Image from 'next/image';

import { Reveal } from '@/components/motion/Reveal';
import { TextLink } from '@/components/ui/Button';
import { Container } from '@/components/ui/Container';
import { EditorialImage } from '@/components/ui/EditorialImage';
import { SectionHeading } from '@/components/ui/SectionHeading';
import { Caption } from '@/components/ui/typography';
import type { PublicStorySummary } from '@/lib/api/types';
import { formatDate } from '@/lib/format';

export function FeaturedStory({ story }: { story: PublicStorySummary | null }) {
  const published = formatDate(story?.publicadoEn);
  const href = story ? `/historias/${story.slug}` : '/historias';

  return (
    <section aria-labelledby="historia-destacada-titulo" className="bg-paper py-20 sm:py-28">
      <Container>
        <Reveal className="grid overflow-hidden border border-arena/80 bg-hueso/60 lg:grid-cols-[3fr_2fr]">
          <div className="relative min-h-[280px] sm:min-h-[380px] lg:min-h-[520px]">
            <EditorialImage
              src="/brand/editorial/cosecha.svg"
              alt="Cerezas de café maduras en la rama durante la cosecha"
              fill
              parallax
              aspectClassName="h-full"
              sizes="(min-width: 1024px) 60vw, 100vw"
              className="h-full"
              imageClassName="h-full"
            />
            <div className="absolute left-5 top-5">
              <Caption className="bg-paper/90 px-3 py-1.5 text-cafe">
                {story?.categoria || 'Cuaderno de origen'}
              </Caption>
            </div>
          </div>

          <div className="flex flex-col justify-between gap-8 p-6 sm:p-10 lg:p-12">
            <div>
              <SectionHeading
                id="historia-destacada-titulo"
                overline="Historia destacada"
                title={
                  story ? (
                    story.titulo
                  ) : (
                    <span className="italic">Historias que empiezan en una finca</span>
                  )
                }
                headingSize="md"
                intro={
                  story?.extracto ??
                  'Artículos sobre territorio, procesos, cultura cafetera y recetas para leer con calma. Pronto publicaremos nuestro primer cuaderno.'
                }
              />
            </div>

            <div>
              <div className="flex flex-wrap items-center gap-x-3 gap-y-1 font-label text-[0.68rem] uppercase tracking-[0.16em] text-[#6A5B4F]">
                {story?.autor ? <span>{story.autor}</span> : null}
                {story?.autor && published ? <span aria-hidden="true">·</span> : null}
                {published ? <span>{published}</span> : null}
                {!story ? <span>Cuaderno editorial</span> : null}
              </div>
              <div className="mt-6">
                <TextLink href={href}>{story ? 'Leer la historia' : 'Explorar historias'}</TextLink>
              </div>
            </div>
          </div>
        </Reveal>
      </Container>
      <Image
        src="/brand/patterns/ramas-linea.svg"
        alt=""
        aria-hidden="true"
        width={300}
        height={300}
        unoptimized
        className="pointer-events-none mx-auto mt-10 h-16 w-auto opacity-25"
      />
    </section>
  );
}
