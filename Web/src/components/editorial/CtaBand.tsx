import Image from 'next/image';

import { Reveal } from '@/components/motion/Reveal';
import { ButtonLink } from '@/components/ui/Button';
import { Container } from '@/components/ui/Container';
import type { PublicSite } from '@/lib/api/types';
import { Heading, Overline } from '@/components/ui/typography';

function whatsAppHref(whatsApp: string | null): string | null {
  if (!whatsApp) {
    return null;
  }
  const digits = whatsApp.replace(/\D/g, '');
  if (digits.length < 7) {
    return null;
  }
  return `https://wa.me/${digits.startsWith('57') ? digits : `57${digits}`}`;
}

export function CtaBand({ site }: { site: PublicSite }) {
  const waHref = whatsAppHref(site.whatsApp);
  const emailHref = site.contactoEmail ? `mailto:${site.contactoEmail}` : null;

  return (
    <section aria-labelledby="cta-titulo" className="relative overflow-hidden bg-hueso pb-20 sm:pb-28">
      <Container>
        <div className="relative overflow-hidden bg-cafe px-6 py-12 text-paper sm:px-10 sm:py-16 lg:px-16">
          <Image
            src="/brand/patterns/ramas-linea.svg"
            alt=""
            aria-hidden="true"
            fill
            unoptimized
            sizes="100vw"
            className="pointer-events-none object-cover object-right opacity-[0.12]"
          />
          <Reveal className="relative grid gap-10 lg:grid-cols-[1.2fr_0.8fr] lg:items-end">
            <div>
              <Overline tone="light">Visita la tostaduría</Overline>
              <Heading id="cta-titulo" size="xl" tone="light" className="mt-4 max-w-[18ch]">
                Ven a probar la cosecha o pide tu microlote
              </Heading>
              <p className="mt-5 max-w-xl font-body text-sm leading-[1.75] text-crema/85 sm:text-base">
                Tostamos por lotes pequeños. Escríbenos para coordinar una visita, resolver dudas
                sobre tu molienda o elegir el café perfecto para tu método.
              </p>
            </div>
            <div className="flex flex-wrap gap-3 lg:justify-end">
              <ButtonLink href="/tienda" variant="primary">
                Ver microlotes
              </ButtonLink>
              {waHref ? (
                <ButtonLink href={waHref} variant="light" external>
                  WhatsApp
                </ButtonLink>
              ) : emailHref ? (
                <ButtonLink href={emailHref} variant="light" external>
                  Escríbenos
                </ButtonLink>
              ) : (
                <ButtonLink href="/origen" variant="light">
                  Conocer el origen
                </ButtonLink>
              )}
            </div>
          </Reveal>
        </div>
      </Container>
    </section>
  );
}
