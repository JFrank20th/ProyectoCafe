import Image from 'next/image';

import { ButtonLink } from '@/components/ui/Button';
import { Container } from '@/components/ui/Container';
import { Overline } from '@/components/ui/typography';

export function Hero() {
  return (
    <section className="relative isolate flex min-h-[85vh] items-end overflow-hidden bg-tinta text-paper">
      <Image
        src="/brand/editorial/hero-montana.svg"
        alt="Montañas cafeteras al amanecer con un sol cálido sobre la cordillera"
        fill
        priority
        unoptimized
        sizes="100vw"
        className="-z-20 object-cover"
      />
      <div
        aria-hidden="true"
        className="absolute inset-0 -z-10 bg-gradient-to-t from-tinta/90 via-tinta/35 to-tinta/30"
      />
      <div
        aria-hidden="true"
        className="absolute inset-0 -z-10 bg-[radial-gradient(circle_at_20%_20%,rgba(46,49,17,0.2),transparent_55%)]"
      />

      <Container size="wide" className="pb-16 pt-36 sm:pb-20 sm:pt-44 lg:pb-24">
        <div className="max-w-4xl">
          <Overline tone="light" className="text-arena">
            Café · Encuentro · Origen
          </Overline>
          <h1 className="mt-5 font-display text-[2.65rem] font-semibold leading-[1.02] tracking-[-0.02em] text-paper sm:text-6xl md:text-7xl lg:text-[5.4rem]">
            El café nace en la{' '}
            <em className="font-light italic text-ambar">grieta</em> de la montaña
          </h1>
          <p className="mt-6 max-w-[52ch] font-body text-base leading-[1.75] text-crema sm:text-lg">
            Seleccionamos microlotes de origen colombiano, los tostamos despacio y contamos el
            territorio detrás de cada taza. Primero la finca, la cosecha y las personas; después el
            café.
          </p>
          <div className="mt-8 flex flex-wrap items-center gap-3 sm:gap-4">
            <ButtonLink href="/origen" variant="primary">
              Explorar el origen
            </ButtonLink>
            <ButtonLink href="/tienda" variant="light">
              Ver microlotes
            </ButtonLink>
          </div>
        </div>
      </Container>

      <div
        aria-hidden="true"
        className="absolute bottom-0 left-0 right-0 h-16 bg-gradient-to-t from-hueso to-transparent"
      />
    </section>
  );
}
