import type { Metadata } from 'next';

import { PageHero } from '@/components/editorial/PageHero';
import { ProductCard } from '@/components/editorial/ProductCard';
import { ProductFilters } from '@/components/editorial/ProductFilters';
import { Reveal } from '@/components/motion/Reveal';
import { ButtonLink } from '@/components/ui/Button';
import { Container } from '@/components/ui/Container';
import { EmptyState } from '@/components/ui/EmptyState';
import { JsonLd } from '@/components/ui/JsonLd';
import { SectionHeading } from '@/components/ui/SectionHeading';
import { getAllProducts } from '@/lib/api/client';
import { breadcrumbJsonLd } from '@/lib/jsonld';
import { buildPageMetadata, getSiteOrigin } from '@/lib/seo';
import { filterProducts, getFilterOptions, parseProductListParams } from '@/lib/shop';

export const revalidate = 120;

export const metadata: Metadata = buildPageMetadata({
  title: 'Tienda',
  description:
    'Catálogo curado de microlotes de Grieta Café: café de origen colombiano con notas de cata, altura, proceso y tueste para elegir tu próxima taza.',
  path: '/tienda',
});

type TiendaPageProps = {
  searchParams: Promise<Record<string, string | string[] | undefined>>;
};

export default async function TiendaPage({ searchParams }: TiendaPageProps) {
  const rawSearchParams = await searchParams;
  const filters = parseProductListParams(rawSearchParams);
  const allProducts = await getAllProducts(200);
  const options = getFilterOptions(allProducts);
  const products = filterProducts(allProducts, filters);
  const hasActiveFilters = Boolean(
    filters.proceso || filters.tueste || filters.nota || filters.busqueda,
  );
  const origin = getSiteOrigin();

  return (
    <main id="contenido">
      <JsonLd
        data={breadcrumbJsonLd(
          [
            { name: 'Inicio', path: '/' },
            { name: 'Tienda', path: '/tienda' },
          ],
          origin,
        )}
      />
      <PageHero
        overline="Tienda de origen"
        title="Microlotes de temporada"
        lead="Una selección corta y cuidada de cafés de origen colombiano. Cada bolsa cuenta una finca, una altura y un proceso; elige por lo que te gusta beber y nosotros ponemos la trazabilidad."
        imageSrc="/brand/editorial/cosecha.svg"
        imageAlt="Cerezas de café maduras en la rama durante la cosecha"
      />

      <section aria-labelledby="catalogo-titulo" className="bg-hueso py-14 sm:py-20">
        <Container>
          <div className="grid gap-8 border-b border-arena/80 pb-8 lg:grid-cols-[1.05fr_0.95fr] lg:items-end lg:gap-14">
            <SectionHeading
              id="catalogo-titulo"
              overline="Catálogo curado"
              title="Elige por proceso, tueste y notas"
              intro="Tostamos en lotes pequeños y publicamos solo lo que estamos bebiendo. Filtra con calma o abre cada ficha para leer su historia completa."
              headingSize="lg"
            />
            <p className="max-w-lg font-body text-sm leading-[1.8] text-tinta/80 sm:text-base lg:justify-self-end">
              Los precios y la disponibilidad se actualizan con cada tueste. Si una combinación de
              gramaje y molienda aparece agotada, es porque el lote ya está saliendo de la
              tostaduría.
            </p>
          </div>

          {allProducts.length > 0 ? (
            <ProductFilters
              filters={filters}
              options={options}
              total={allProducts.length}
              filteredTotal={products.length}
            />
          ) : null}

          {allProducts.length === 0 ? (
            <EmptyState
              className="mt-10"
              title="El catálogo está en preparación"
              description="Estamos catando y seleccionando los microlotes de esta temporada. Mientras tanto, puedes conocer el territorio y los procesos que hay detrás de cada taza."
              action={<ButtonLink href="/origen">Conocer el origen</ButtonLink>}
            />
          ) : products.length > 0 ? (
            <div className="mt-10 grid gap-7 sm:grid-cols-2 lg:grid-cols-3 lg:gap-8">
              {products.map((product, index) => (
                <Reveal
                  key={product.productoPublicoId}
                  delay={index * 0.05}
                  className="h-full"
                >
                  <ProductCard product={product} />
                </Reveal>
              ))}
            </div>
          ) : (
            <EmptyState
              className="mt-10"
              title="No encontramos microlotes con esos filtros"
              description="Prueba con otro proceso, tueste o nota de cata, o limpia los filtros para volver a ver todo el catálogo de temporada."
              action={
                hasActiveFilters ? (
                  <ButtonLink href="/tienda" variant="outline">
                    Ver todo el catálogo
                  </ButtonLink>
                ) : (
                  <ButtonLink href="/origen" variant="outline">
                    Conocer el origen
                  </ButtonLink>
                )
              }
            />
          )}
        </Container>
      </section>
    </main>
  );
}
