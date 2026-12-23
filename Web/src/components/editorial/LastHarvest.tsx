import { Reveal } from '@/components/motion/Reveal';
import { ButtonLink } from '@/components/ui/Button';
import { Container } from '@/components/ui/Container';
import { EmptyState } from '@/components/ui/EmptyState';
import { SectionHeading } from '@/components/ui/SectionHeading';
import { TextLink } from '@/components/ui/Button';
import type { PublicProduct } from '@/lib/api/types';
import { ProductCard } from './ProductCard';

export function LastHarvest({ products }: { products: PublicProduct[] }) {
  return (
    <section aria-labelledby="ultima-cosecha-titulo" className="bg-hueso pb-20 pt-4 sm:pb-28">
      <Container>
        <Reveal className="flex flex-col gap-6 sm:flex-row sm:items-end sm:justify-between">
          <SectionHeading
            id="ultima-cosecha-titulo"
            overline="Última cosecha"
            title="Microlotes de temporada"
            headingSize="xl"
          />
          <div className="hidden sm:block">
            <TextLink href="/tienda">Ver todo el catálogo</TextLink>
          </div>
        </Reveal>

        {products.length > 0 ? (
          <div className="mt-12 grid gap-6 sm:grid-cols-2 lg:grid-cols-3 lg:gap-8">
            {products.map((product, index) => (
              <Reveal
                key={product.productoPublicoId}
                delay={index * 0.06}
                className="h-full"
              >
                <ProductCard product={product} />
              </Reveal>
            ))}
          </div>
        ) : (
          <Reveal>
            <EmptyState
              className="mt-12"
              title="La próxima cosecha está en camino"
              description="Estamos catando y seleccionando los microlotes de esta temporada. Mientras tanto, puedes conocer el origen y los procesos que hay detrás de cada taza."
              action={<ButtonLink href="/origen">Conocer el origen</ButtonLink>}
            />
          </Reveal>
        )}

        <div className="mt-10 sm:hidden">
          <ButtonLink href="/tienda" variant="outline">
            Ver todo el catálogo
          </ButtonLink>
        </div>
      </Container>
    </section>
  );
}
