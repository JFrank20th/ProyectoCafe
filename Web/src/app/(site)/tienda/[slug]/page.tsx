import type { Metadata } from 'next';
import Link from 'next/link';
import { notFound } from 'next/navigation';

import { ProductGallery } from '@/components/editorial/ProductGallery';
import { ProductPurchasePanel } from '@/components/editorial/ProductPurchasePanel';
import { Badge } from '@/components/ui/Badge';
import { Container } from '@/components/ui/Container';
import { JsonLd } from '@/components/ui/JsonLd';
import { Overline } from '@/components/ui/typography';
import { getProductBySlug, getProductSlugs } from '@/lib/api/client';
import { breadcrumbJsonLd, productJsonLd } from '@/lib/jsonld';
import { buildPageMetadata, getSiteOrigin } from '@/lib/seo';
import { getActiveVariants, getProductFacts, getProductGallery } from '@/lib/shop';

export const revalidate = 120;

type ProductPageProps = {
  params: Promise<{ slug: string }>;
};

export async function generateStaticParams() {
  const slugs = await getProductSlugs(48);
  return slugs.map((slug) => ({ slug }));
}

export async function generateMetadata({ params }: ProductPageProps): Promise<Metadata> {
  const { slug } = await params;
  const product = await getProductBySlug(slug);
  if (!product) {
    return {};
  }

  const seoTitle = product.seoTitle?.trim();
  const description =
    product.seoDescription?.trim() ||
    product.resumen?.trim() ||
    product.notasCata?.trim() ||
    undefined;

  return buildPageMetadata({
    title: seoTitle || product.nombre,
    description,
    path: `/tienda/${product.slug}`,
    absoluteTitle: Boolean(seoTitle),
    type: 'website',
  });
}

export default async function ProductPage({ params }: ProductPageProps) {
  const { slug } = await params;
  const product = await getProductBySlug(slug);

  if (!product) {
    notFound();
  }

  const origin = getSiteOrigin();
  const gallery = getProductGallery(product);
  const facts = getProductFacts(product);
  const hasStock = getActiveVariants(product).some((variant) => variant.stockPublico > 0);
  const notes = product.notasCata?.trim();

  return (
    <main id="contenido" className="bg-hueso">
      <JsonLd
        data={[
          productJsonLd(product, origin),
          breadcrumbJsonLd(
            [
              { name: 'Inicio', path: '/' },
              { name: 'Tienda', path: '/tienda' },
              { name: product.nombre, path: `/tienda/${product.slug}` },
            ],
            origin,
          ),
        ]}
      />

      <div className="pb-16 pt-[6.5rem] sm:pb-24 sm:pt-[8rem]">
        <Container>
          <nav aria-label="Ruta de navegación">
            <ol className="flex flex-wrap items-center gap-x-2 gap-y-1 font-label text-[0.68rem] uppercase tracking-[0.16em] text-[#6A5B4F]">
              <li>
                <Link
                  href="/"
                  className="rounded-sm underline decoration-arena underline-offset-4 transition-colors hover:text-oliva focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva"
                >
                  Inicio
                </Link>
              </li>
              <li aria-hidden="true">/</li>
              <li>
                <Link
                  href="/tienda"
                  className="rounded-sm underline decoration-arena underline-offset-4 transition-colors hover:text-oliva focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva"
                >
                  Tienda
                </Link>
              </li>
              <li aria-hidden="true">/</li>
              <li aria-current="page" className="text-oliva">
                {product.nombre}
              </li>
            </ol>
          </nav>

          <div className="mt-7 grid gap-10 lg:grid-cols-[minmax(0,1.05fr)_minmax(0,0.95fr)] lg:gap-14">
            <div className="lg:sticky lg:top-[6.5rem] lg:self-start">
              <ProductGallery key={product.slug} images={gallery} productName={product.nombre} />
            </div>

            <div>
              <div className="flex flex-wrap items-center gap-2">
                <Overline>{product.proceso}</Overline>
                {!hasStock ? <Badge tone="outline">Agotado por ahora</Badge> : null}
              </div>
              <h1 className="mt-3 font-display text-[2.35rem] font-semibold leading-[1.05] tracking-[-0.015em] text-tinta sm:text-5xl">
                {product.nombre}
              </h1>
              {product.tituloEditorial?.trim() ? (
                <p className="mt-2 font-display text-xl italic leading-snug text-cafe/90">
                  {product.tituloEditorial.trim()}
                </p>
              ) : null}

              {notes || product.resumen?.trim() ? (
                <div className="mt-6 border-l-2 border-ambar pl-4 sm:pl-5">
                  {notes ? (
                    <>
                      <p className="font-label text-[0.66rem] font-semibold uppercase tracking-[0.2em] text-oliva">
                        Notas de cata
                      </p>
                      <p className="mt-2 font-display text-xl leading-snug text-tinta sm:text-2xl">
                        {notes}
                      </p>
                    </>
                  ) : null}
                  {product.resumen?.trim() ? (
                    <p className="mt-3 font-body text-sm leading-[1.75] text-tinta/80 sm:text-base">
                      {product.resumen.trim()}
                    </p>
                  ) : null}
                </div>
              ) : null}

              {facts.length > 0 ? (
                <dl className="mt-7 grid grid-cols-2 gap-x-6 gap-y-4 border-y border-arena/80 py-6">
                  {facts.map((fact) => (
                    <div key={fact.label}>
                      <dt className="font-label text-[0.64rem] uppercase tracking-[0.18em] text-[#6A5B4F]">
                        {fact.label}
                      </dt>
                      <dd className="mt-1 font-body text-sm font-medium leading-snug text-tinta">
                        {fact.value}
                      </dd>
                    </div>
                  ))}
                </dl>
              ) : null}

              <ProductPurchasePanel key={product.slug} product={product} />

              <div className="mt-8">
                <Link
                  href="/tienda"
                  className="inline-flex min-h-11 items-center gap-2 font-body text-sm font-semibold text-oliva underline decoration-arena decoration-2 underline-offset-4 transition-colors hover:text-tinta focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva focus-visible:ring-offset-2 focus-visible:ring-offset-hueso"
                >
                  <span aria-hidden="true">←</span>
                  Volver al catálogo
                </Link>
              </div>
            </div>
          </div>
        </Container>
      </div>
    </main>
  );
}
