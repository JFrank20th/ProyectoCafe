import type { Metadata } from 'next';
import Image from 'next/image';

import { CtaBand } from '@/components/editorial/CtaBand';
import { PageHero } from '@/components/editorial/PageHero';
import { SplitFeature } from '@/components/editorial/SplitFeature';
import { Reveal } from '@/components/motion/Reveal';
import { JsonLd } from '@/components/ui/JsonLd';
import { Container } from '@/components/ui/Container';
import { Card } from '@/components/ui/Card';
import { SectionHeading } from '@/components/ui/SectionHeading';
import { Heading, Overline } from '@/components/ui/typography';
import { getSite } from '@/lib/api/client';
import { breadcrumbJsonLd } from '@/lib/jsonld';
import { buildPageMetadata, getSiteOrigin } from '@/lib/seo';

export const revalidate = 120;

export const metadata: Metadata = buildPageMetadata({
  title: 'Origen',
  description:
    'Territorio, finca, cosecha, procesos lavado, honey y natural, y tueste: el recorrido del café de Grieta Café desde la montaña hasta la taza.',
  path: '/origen',
});

const HARVEST_STEPS = [
  {
    index: '01',
    title: 'Selección manual',
    text: 'Recogemos únicamente cerezas en su punto de maduración. Lo que no está listo vuelve a la rama o se separa para otro lote.',
  },
  {
    index: '02',
    title: 'Registro de la cosecha',
    text: 'Cada lote se identifica con su finca, altura, variedad y fecha de recolección para mantener la trazabilidad completa.',
  },
  {
    index: '03',
    title: 'Secado controlado',
    text: 'El secado se sigue día a día según el proceso elegido hasta alcanzar la humedad adecuada para guardar el grano.',
  },
] as const;

export default async function OrigenPage() {
  const site = await getSite();
  const origin = getSiteOrigin();

  return (
    <main id="contenido">
      <JsonLd
        data={breadcrumbJsonLd(
          [
            { name: 'Inicio', path: '/' },
            { name: 'Origen', path: '/origen' },
          ],
          origin,
        )}
      />
      <PageHero
        overline="Origen · Territorio"
        title="Donde nace el café"
        lead="Antes de la taza hay una montaña, una finca y una familia que decide cómo cultivar y secar su café. Este es el relato que buscamos en cada microlote."
        imageSrc="/brand/editorial/hero-montana.svg"
        imageAlt="Montañas cafeteras al amanecer con un sol cálido sobre la cordillera"
      />

      <SplitFeature
        id="territorio"
        overline="El territorio"
        title="Una geografía que se bebe"
        imageSrc="/brand/editorial/territorio.svg"
        imageAlt="Mapa editorial del relieve y las quebradas del territorio cafetero"
        caption="Altura, sombra y agua: el paisaje define el perfil del grano."
        credit="Ilustración editorial · Grieta"
        imageAspect="aspect-[7/5]"
      >
        <p>
          El café de especialidad colombiano crece en laderas de montaña, entre niebla y
          temporadas de lluvia. La altura enfría la noche y alarga la maduración de la cereza; esa
          paciencia se traduce en azúcares, acidez y aromas más complejos.
        </p>
        <p>
          Trabajamos con fincas pequeñas que entienden su suelo y su microclima. No buscamos un
          sabor uniforme, sino lotes que puedan contarnos exactamente dónde y cómo nacieron.
        </p>
        <dl className="mt-8 grid grid-cols-2 gap-5 border-t border-arena/80 pt-6 sm:grid-cols-3">
          <div>
            <dt className="font-label text-[0.66rem] uppercase tracking-[0.18em] text-oliva">
              Altitud
            </dt>
            <dd className="mt-1 font-display text-2xl text-tinta sm:text-3xl">1500–2100</dd>
            <dd className="font-body text-xs text-tinta/65">msnm</dd>
          </div>
          <div>
            <dt className="font-label text-[0.66rem] uppercase tracking-[0.18em] text-oliva">
              Origen
            </dt>
            <dd className="mt-1 font-display text-2xl text-tinta sm:text-3xl">Colombia</dd>
            <dd className="font-body text-xs text-tinta/65">cordilleras cafeteras</dd>
          </div>
          <div>
            <dt className="font-label text-[0.66rem] uppercase tracking-[0.18em] text-oliva">
              Escala
            </dt>
            <dd className="mt-1 font-display text-2xl text-tinta sm:text-3xl">Microlote</dd>
            <dd className="font-body text-xs text-tinta/65">trazabilidad por finca</dd>
          </div>
        </dl>
      </SplitFeature>

      <SplitFeature
        id="finca"
        overline="La finca y el productor"
        title="Personas con nombre, finca y oficio"
        imageSrc="/brand/editorial/finca.svg"
        imageAlt="Finca cafetera entre montañas con su casa de campo"
        caption="La finca es el primer lugar donde se decide la calidad."
        credit="Ilustración editorial · Grieta"
        reverse
        tone="paper"
        imageAspect="aspect-[6/5]"
      >
        <p>
          Detrás de cada lote hay una familia que madruga, recorre los surcos y conoce cada planta.
          Preferimos relaciones estables, con conversaciones honestas sobre precios, tiempos y
          calidad.
        </p>
        <p>
          En las fichas de nuestros microlotes publicamos el nombre público de la finca, su región
          y su productor cuando la finca nos autoriza a compartirlo. El resto del detalle técnico
          queda en nuestro registro de tueste.
        </p>
        <div className="mt-6 border-l-2 border-ambar pl-4">
          <p className="font-display text-lg italic text-cafe">
            «Un buen café empieza mucho antes de la tostadora. Empieza cuando alguien decide
            cosechar solo lo que está maduro.»
          </p>
        </div>
      </SplitFeature>

      <section aria-labelledby="cosecha-titulo" className="bg-hueso py-16 sm:py-24">
        <Container>
          <SectionHeading
            id="cosecha-titulo"
            overline="Cosecha y selección"
            title="El tiempo se cuida grano a grano"
            headingSize="lg"
            intro="La cosecha no se apura. Cada decisión en finca define lo que después podremos encontrar en la taza."
          />
          <div className="mt-10 grid gap-6 md:grid-cols-3">
            {HARVEST_STEPS.map((step, index) => (
              <Reveal key={step.index} delay={index * 0.06} className="h-full">
                <Card className="h-full p-6 sm:p-7">
                  <Overline>{step.index}</Overline>
                  <Heading as="h3" size="sm" className="mt-4">
                    {step.title}
                  </Heading>
                  <p className="mt-3 font-body text-sm leading-[1.75] text-tinta/75">{step.text}</p>
                </Card>
              </Reveal>
            ))}
          </div>
        </Container>
      </section>

      <section aria-labelledby="procesos-origen-titulo" className="bg-paper py-16 sm:py-24">
        <Container>
          <SectionHeading
            id="procesos-origen-titulo"
            overline="Procesos"
            title="Lavado, honey y natural"
            headingSize="xl"
            intro="Tres caminos para transformar la cereza en café verde. Cada uno deja una huella distinta en el cuerpo, la acidez y el aroma."
          />
        </Container>
      </section>

      <SplitFeature
        id="proceso-lavado"
        overline="Proceso · Lavado"
        title="Limpieza y claridad"
        imageSrc="/brand/editorial/galeria-territorio.svg"
        imageAlt="Amanecer sobre las montañas donde se seca el café lavado"
        caption="Taza limpia, acidez brillante y final limpio."
        reverse
        imageAspect="aspect-[3/2]"
      >
        <p>
          Después de despulpar la cereza, el mucílago se fermenta con agua y se lava con cuidado.
          El secado posterior es más rápido y predecible, lo que ayuda a preservar los aromas
          florales y cítricos del grano.
        </p>
        <p>
          Es el proceso clásico de muchas fincas colombianas y suele ser el mejor punto de partida
          para cafés de taza delicada y acidez viva.
        </p>
      </SplitFeature>

      <SplitFeature
        id="proceso-honey"
        overline="Proceso · Honey"
        title="Dulzor que envuelve"
        imageSrc="/brand/editorial/cosecha.svg"
        imageAlt="Cerezas de café en rama durante la cosecha para proceso honey"
        caption="El mucílago permanece durante el secado y aporta dulzor."
        tone="paper"
        imageAspect="aspect-[3/2]"
      >
        <p>
          En el proceso honey el fruto se despulpa, pero el grano se seca con parte del mucílago
          adherido, como una capa de miel. La fermentación es más lenta y el secado exige atención
          constante para evitar defectos.
        </p>
        <p>
          En taza aparece un dulzor más amplio, cuerpo sedoso y notas de fruta madura que funcionan
          muy bien en métodos de extracción suave.
        </p>
      </SplitFeature>

      <SplitFeature
        id="proceso-natural"
        overline="Proceso · Natural"
        title="Fruta al sol"
        imageSrc="/brand/editorial/galeria-grano.svg"
        imageAlt="Granos de café tostado y fruto seco en primer plano"
        caption="Secado del fruto entero: intensidad aromática y cuerpo."
        reverse
        imageAspect="aspect-[3/2]"
      >
        <p>
          El proceso natural seca la cereza entera al sol o en camas elevadas. El grano permanece
          dentro del fruto durante semanas y absorbe sus azúcares y compuestos aromáticos.
        </p>
        <p>
          El resultado suele ser un café de cuerpo exuberante, con notas de fruta confitada,
          fermentos y un dulzor profundo. Se necesita una cosecha muy seleccionada para que el
          proceso brille.
        </p>
      </SplitFeature>

      <section aria-labelledby="tueste-titulo" className="bg-cafe py-16 text-paper sm:py-24">
        <Container>
          <div className="grid items-center gap-10 lg:grid-cols-[0.95fr_1.05fr] lg:gap-16">
            <div className="overflow-hidden border border-arena/25">
              <Image
                src="/brand/editorial/tueste.svg"
                alt="Tambor de tostión con granos de café y calor ámbar"
                width={1600}
                height={900}
                unoptimized
                sizes="(min-width: 1024px) 46vw, 100vw"
                className="h-auto w-full object-cover"
              />
            </div>
            <div>
              <SectionHeading
                id="tueste-titulo"
                overline="Tueste y perfil"
                title="Tostar para acompañar, no para tapar"
                tone="light"
                headingSize="lg"
              />
              <div className="mt-6 space-y-4 font-body text-[0.98rem] leading-[1.75] text-crema/85 sm:text-base">
                <p>
                  Cada microlote llega a la tostadora con una ficha de origen y una curva de tueste
                  pensada para su proceso. Buscamos un desarrollo que equilibre dulzor, acidez y
                  cuerpo sin esconder el territorio.
                </p>
                <p>
                  Tostamos por lotes pequeños y registramos fecha y perfil. Recomendamos dejar
                  reposar el café unos días antes de molerlo y consumirlo dentro de las primeras
                  semanas para disfrutar sus notas más vivas.
                </p>
              </div>
              <dl className="mt-8 grid grid-cols-2 gap-5 border-t border-arena/25 pt-6 sm:grid-cols-3">
                <div>
                  <dt className="font-label text-[0.66rem] uppercase tracking-[0.18em] text-arena">
                    Tueste
                  </dt>
                  <dd className="mt-1 font-display text-xl text-paper">Medio</dd>
                </div>
                <div>
                  <dt className="font-label text-[0.66rem] uppercase tracking-[0.18em] text-arena">
                    Lote
                  </dt>
                  <dd className="mt-1 font-display text-xl text-paper">Pequeño</dd>
                </div>
                <div>
                  <dt className="font-label text-[0.66rem] uppercase tracking-[0.18em] text-arena">
                    Reposo
                  </dt>
                  <dd className="mt-1 font-display text-xl text-paper">5–10 días</dd>
                </div>
              </dl>
            </div>
          </div>
        </Container>
      </section>

      <CtaBand site={site} />
    </main>
  );
}
