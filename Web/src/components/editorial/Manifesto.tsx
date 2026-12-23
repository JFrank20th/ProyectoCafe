import Image from 'next/image';

import { Reveal } from '@/components/motion/Reveal';
import { Container } from '@/components/ui/Container';
import { Overline } from '@/components/ui/typography';

export function Manifesto() {
  return (
    <section aria-labelledby="manifiesto-titulo" className="bg-hueso py-20 sm:py-28">
      <Container>
        <Reveal className="grid gap-10 border-y border-arena/80 py-12 sm:py-16 lg:grid-cols-12 lg:gap-8">
          <div className="lg:col-span-3">
            <Overline>Manifiesto</Overline>
            <Image
              src="/brand/icons/grano-olivo.svg"
              alt=""
              aria-hidden="true"
              width={36}
              height={36}
              unoptimized
              className="mt-6 h-9 w-9 opacity-80"
            />
          </div>

          <div className="lg:col-span-9">
            <h2
              id="manifiesto-titulo"
              className="max-w-[30ch] font-display text-[1.75rem] font-medium leading-[1.22] tracking-[-0.01em] text-tinta sm:text-4xl lg:text-[2.75rem]"
            >
              No vendemos café genérico. Traducimos una finca, una cosecha y un oficio en una taza
              que se puede leer, entender y disfrutar.
            </h2>
            <div className="mt-10 flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
              <p className="max-w-prose font-body text-[0.98rem] leading-[1.75] text-tinta/80 sm:text-base">
                Trabajamos con productores que cuidan el grano y con perfiles de tueste que respetan
                su origen. Cada lote lleva el nombre de su territorio, su proceso y su temporada. Lo
                demás lo pone la mesa.
              </p>
              <div className="shrink-0 border-l-2 border-ambar pl-4">
                <p className="font-display text-lg italic text-cafe">La tostadora</p>
                <p className="mt-1 font-label text-[0.68rem] uppercase tracking-[0.2em] text-oliva">
                  Grieta Café · Micro-tostaduría
                </p>
              </div>
            </div>
          </div>
        </Reveal>
      </Container>
    </section>
  );
}
