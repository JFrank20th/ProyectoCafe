import type { Metadata } from 'next';
import Link from 'next/link';
import { notFound } from 'next/navigation';

import { PageHero } from '@/components/editorial/PageHero';
import { Container } from '@/components/ui/Container';
import { JsonLd } from '@/components/ui/JsonLd';
import { Heading, Lead, Overline } from '@/components/ui/typography';
import { getLegalDocument, isLegalSlug, LEGAL_SLUGS } from '@/content/legal';
import { getSite } from '@/lib/api/client';
import { breadcrumbJsonLd } from '@/lib/jsonld';
import { buildPageMetadata, getSiteOrigin } from '@/lib/seo';
import { cn } from '@/lib/cn';

export const revalidate = 600;
export const dynamicParams = false;

type LegalPageProps = {
  params: Promise<{ slug: string }>;
};

export function generateStaticParams() {
  return LEGAL_SLUGS.map((slug) => ({ slug }));
}

export async function generateMetadata({ params }: LegalPageProps): Promise<Metadata> {
  const { slug } = await params;
  if (!isLegalSlug(slug)) {
    return {};
  }
  const site = await getSite();
  const document = getLegalDocument(slug, site);
  return buildPageMetadata({
    title: document.title,
    description: document.description,
    path: `/legal/${document.slug}`,
  });
}

const DOCUMENT_LINKS = [
  { slug: 'privacidad', label: 'Habeas Data y privacidad' },
  { slug: 'terminos', label: 'Términos y condiciones' },
  { slug: 'envios', label: 'Política de envíos' },
] as const;

export default async function LegalPage({ params }: LegalPageProps) {
  const { slug } = await params;
  if (!isLegalSlug(slug)) {
    notFound();
  }

  const site = await getSite();
  const document = getLegalDocument(slug, site);
  const origin = getSiteOrigin();

  return (
    <main id="contenido">
      <JsonLd
        data={breadcrumbJsonLd(
          [
            { name: 'Inicio', path: '/' },
            { name: document.title, path: `/legal/${document.slug}` },
          ],
          origin,
        )}
      />
      <PageHero overline={document.overline} title={document.title} lead={document.description} />

      <section className="bg-hueso py-14 sm:py-20">
        <Container>
          <div className="grid gap-12 lg:grid-cols-[240px_1fr] lg:gap-16">
            <aside aria-label="Documentos legales" className="lg:sticky lg:top-28 lg:self-start">
              <Overline>Documentos</Overline>
              <nav aria-label="Documentos legales" className="mt-4">
                <ul className="flex flex-col gap-1 border-l border-arena/80">
                  {DOCUMENT_LINKS.map((item) => {
                    const active = item.slug === document.slug;
                    return (
                      <li key={item.slug}>
                        <Link
                          href={`/legal/${item.slug}`}
                          aria-current={active ? 'page' : undefined}
                          className={cn(
                            '-ml-px block border-l-2 px-4 py-2.5 font-body text-sm transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva',
                            active
                              ? 'border-ambar font-semibold text-tinta'
                              : 'border-transparent text-tinta/65 hover:border-arena hover:text-tinta',
                          )}
                        >
                          {item.label}
                        </Link>
                      </li>
                    );
                  })}
                </ul>
              </nav>
              <p className="mt-6 font-label text-[0.66rem] uppercase tracking-[0.16em] text-[#6A5B4F]">
                {document.updatedLabel}
              </p>
            </aside>

            <article className="max-w-[68ch]">
              <Lead className="text-tinta/85">{document.intro}</Lead>
              <div className="mt-10 space-y-10 border-t border-arena/80 pt-10">
                {document.sections.map((section) => (
                  <section key={section.heading} aria-labelledby={section.heading}>
                    <Heading
                      as="h2"
                      size="sm"
                      id={section.heading}
                      className="font-display text-2xl"
                    >
                      {section.heading}
                    </Heading>
                    <div className="mt-3 space-y-4 font-body text-[0.97rem] leading-[1.8] text-tinta/80">
                      {section.paragraphs.map((paragraph) => (
                        <p key={paragraph}>{paragraph}</p>
                      ))}
                    </div>
                  </section>
                ))}
              </div>

              <div className="mt-12 border-t border-arena/80 pt-6">
                <p className="font-body text-sm text-tinta/65">
                  ¿Tienes preguntas sobre este documento?{' '}
                  {site.contactoEmail ? (
                    <a
                      href={`mailto:${site.contactoEmail}`}
                      className="font-semibold text-oliva underline decoration-arena decoration-2 underline-offset-4 hover:text-tinta focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva"
                    >
                      Escríbenos a {site.contactoEmail}
                    </a>
                  ) : (
                    'Escríbenos a través de nuestros canales de contacto.'
                  )}
                </p>
              </div>
            </article>
          </div>
        </Container>
      </section>
    </main>
  );
}
