import Image from 'next/image';
import Link from 'next/link';

import type { PublicSite } from '@/lib/api/types';
import { getBusinessYear } from '@/lib/format';
import { Container } from './Container';
import { Logo } from './Logo';

const EXPLORE_LINKS = [
  { href: '/', label: 'Inicio' },
  { href: '/origen', label: 'Origen' },
  { href: '/historias', label: 'Historias' },
  { href: '/tienda', label: 'Tienda' },
] as const;

const LEGAL_LINKS = [
  { href: '/legal/privacidad', label: 'Habeas Data y privacidad' },
  { href: '/legal/terminos', label: 'Términos y condiciones' },
  { href: '/legal/envios', label: 'Política de envíos' },
] as const;

function whatsAppHref(whatsApp: string | null): string | null {
  if (!whatsApp) {
    return null;
  }
  const digits = whatsApp.replace(/\D/g, '');
  if (digits.length < 7) {
    return null;
  }
  const withCountry = digits.startsWith('57') ? digits : `57${digits}`;
  return `https://wa.me/${withCountry}`;
}

export function Footer({ site, appName }: { site: PublicSite; appName: string }) {
  const year = getBusinessYear() ?? new Date().getFullYear();
  const waHref = whatsAppHref(site.whatsApp);
  const socialLinks = [
    site.instagramUrl ? { href: site.instagramUrl, label: 'Instagram' } : null,
    site.facebookUrl ? { href: site.facebookUrl, label: 'Facebook' } : null,
    site.tikTokUrl ? { href: site.tikTokUrl, label: 'TikTok' } : null,
  ].filter((item): item is { href: string; label: string } => item !== null);

  return (
    <footer className="relative overflow-hidden bg-cafe text-paper">
      <Image
        src="/brand/patterns/grieta.svg"
        alt=""
        aria-hidden="true"
        fill
        unoptimized
        sizes="100vw"
        className="pointer-events-none object-cover opacity-[0.07]"
      />
      <Container size="wide" className="relative py-16 sm:py-20">
        <div className="grid gap-12 border-b border-arena/25 pb-12 md:grid-cols-[1.4fr_0.8fr_0.9fr_1fr]">
          <div>
            <Logo variant="blanco" />
            <p className="mt-5 max-w-xs font-body text-sm leading-relaxed text-crema/85">
              Café de origen colombiano seleccionado, tostado y contado como se debe: despacio, con
              nombre propio y trazabilidad.
            </p>
            <p className="mt-6 font-label text-[0.7rem] uppercase tracking-[0.24em] text-arena">
              Café · Encuentro · Origen
            </p>
          </div>

          <nav aria-label="Explorar">
            <h2 className="font-label text-[0.72rem] font-semibold uppercase tracking-[0.22em] text-arena">
              Explorar
            </h2>
            <ul className="mt-5 space-y-3">
              {EXPLORE_LINKS.map((item) => (
                <li key={item.href}>
                  <Link
                    href={item.href}
                    className="rounded-sm font-body text-sm text-paper/90 transition-colors hover:text-ambar focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ambar focus-visible:ring-offset-2 focus-visible:ring-offset-cafe"
                  >
                    {item.label}
                  </Link>
                </li>
              ))}
            </ul>
          </nav>

          <nav aria-label="Legal">
            <h2 className="font-label text-[0.72rem] font-semibold uppercase tracking-[0.22em] text-arena">
              Legal
            </h2>
            <ul className="mt-5 space-y-3">
              {LEGAL_LINKS.map((item) => (
                <li key={item.href}>
                  <Link
                    href={item.href}
                    className="rounded-sm font-body text-sm text-paper/90 transition-colors hover:text-ambar focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ambar focus-visible:ring-offset-2 focus-visible:ring-offset-cafe"
                  >
                    {item.label}
                  </Link>
                </li>
              ))}
            </ul>
          </nav>

          <div>
            <h2 className="font-label text-[0.72rem] font-semibold uppercase tracking-[0.22em] text-arena">
              Hablemos
            </h2>
            <ul className="mt-5 space-y-3 font-body text-sm text-paper/90">
              {site.contactoEmail ? (
                <li>
                  <a
                    href={`mailto:${site.contactoEmail}`}
                    className="rounded-sm underline decoration-arena/60 underline-offset-4 transition-colors hover:text-ambar focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ambar focus-visible:ring-offset-2 focus-visible:ring-offset-cafe"
                  >
                    {site.contactoEmail}
                  </a>
                </li>
              ) : null}
              {site.telefono ? <li>{site.telefono}</li> : null}
              {waHref ? (
                <li>
                  <a
                    href={waHref}
                    target="_blank"
                    rel="noopener noreferrer"
                    className="rounded-sm underline decoration-arena/60 underline-offset-4 transition-colors hover:text-ambar focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ambar focus-visible:ring-offset-2 focus-visible:ring-offset-cafe"
                  >
                    Escribir por WhatsApp
                  </a>
                </li>
              ) : null}
            </ul>

            {socialLinks.length > 0 ? (
              <ul className="mt-6 flex flex-wrap gap-x-5 gap-y-2">
                {socialLinks.map((item) => (
                  <li key={item.label}>
                    <a
                      href={item.href}
                      target="_blank"
                      rel="noopener noreferrer"
                      className="rounded-sm font-label text-[0.7rem] uppercase tracking-[0.18em] text-arena transition-colors hover:text-paper focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ambar focus-visible:ring-offset-2 focus-visible:ring-offset-cafe"
                    >
                      {item.label}
                    </a>
                  </li>
                ))}
              </ul>
            ) : null}
          </div>
        </div>

        <div className="flex flex-col gap-3 pt-7 font-body text-xs text-crema/70 sm:flex-row sm:items-center sm:justify-between">
          <p>
            © {year} {appName}. Hecho con café colombiano.
          </p>
          <p>Colombia · Precios en COP</p>
        </div>
      </Container>
    </footer>
  );
}
