import Image from 'next/image';
import Link from 'next/link';

import { Reveal } from '@/components/motion/Reveal';
import { Container } from '@/components/ui/Container';
import { SectionHeading } from '@/components/ui/SectionHeading';
import { Heading } from '@/components/ui/typography';

const PROCESS_ITEMS = [
  {
    name: 'Lavado',
    icon: '/brand/icons/hoja-olivo.svg',
    description:
      'Taza limpia y acidez brillante. El mucílago se fermenta y se lava con agua para revelar las notas florales y cítricas del grano.',
    index: '01',
  },
  {
    name: 'Honey',
    icon: '/brand/icons/flor-olivo.svg',
    description:
      'Dulzor envolvente y cuerpo sedoso. El grano se seca con parte del mucílago adherido, como una miel que envuelve la fruta madura.',
    index: '02',
  },
  {
    name: 'Natural',
    icon: '/brand/icons/finca-olivo.svg',
    description:
      'Fruta intensa y fermentos generosos. El fruto entero se seca al sol, concentrando aromas complejos y una textura exuberante.',
    index: '03',
  },
] as const;

export function Processes() {
  return (
    <section aria-labelledby="procesos-titulo" className="bg-cafe py-20 text-paper sm:py-28">
      <Container>
        <Reveal className="grid gap-8 lg:grid-cols-[1fr_0.9fr] lg:items-end">
          <SectionHeading
            id="procesos-titulo"
            overline="Procesos"
            title="Tres maneras de escuchar al grano"
            tone="light"
            headingSize="xl"
          />
          <p className="max-w-lg font-body text-sm leading-[1.75] text-crema/85 sm:text-base lg:justify-self-end">
            El proceso define el carácter de la taza. En cada finca acompañamos la fermentación y el
            secado para que el origen hable con claridad.
          </p>
        </Reveal>

        <div className="mt-12 grid gap-px overflow-hidden border border-arena/25 bg-arena/25 md:grid-cols-3">
          {PROCESS_ITEMS.map((item, index) => (
            <Reveal key={item.name} delay={index * 0.07} className="h-full">
              <Link
                href={`/origen#proceso-${item.name.toLowerCase()}`}
                className="group flex h-full flex-col bg-cafe p-7 transition-colors hover:bg-[#463227] focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ambar focus-visible:ring-inset sm:p-8"
              >
                <div className="flex items-start justify-between gap-4">
                  <Image
                    src={item.icon}
                    alt=""
                    aria-hidden="true"
                    width={44}
                    height={44}
                    unoptimized
                    className="h-11 w-11"
                  />
                  <span className="font-label text-[0.68rem] uppercase tracking-[0.2em] text-arena">
                    {item.index}
                  </span>
                </div>
                <Heading as="h3" size="md" tone="light" className="mt-8">
                  {item.name}
                </Heading>
                <p className="mt-3 flex-1 font-body text-sm leading-[1.75] text-crema/85">
                  {item.description}
                </p>
                <span className="mt-6 inline-flex items-center gap-2 font-label text-[0.68rem] font-semibold uppercase tracking-[0.18em] text-ambar">
                  Conocer el proceso
                  <span
                    aria-hidden="true"
                    className="transition-transform group-hover:translate-x-1 motion-reduce:transition-none"
                  >
                    →
                  </span>
                </span>
              </Link>
            </Reveal>
          ))}
        </div>
      </Container>
    </section>
  );
}
