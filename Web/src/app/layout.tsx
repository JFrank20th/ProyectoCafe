import type { Metadata, Viewport } from 'next';
import localFont from 'next/font/local';
import './globals.css';

import { getSite } from '@/lib/api/client';
import { DEFAULT_SITE_DESCRIPTION, OG_IMAGE_PATH, getSiteUrl } from '@/lib/seo';
import { getRuntimeConfig } from '@/lib/runtime-config';

/**
 * Tipografías variables de marca.
 * Solo Montserrat se precarga: es la base de lectura y la usada en el primer
 * render. Fraunces y Bricolage se cargan con `swap` y `preload: false` para no
 * competir con el texto principal; su `adjustFontFallback` evita CLS.
 */
const brandDisplay = localFont({
  src: '../assets/fonts/fraunces/Fraunces-VariableFont.ttf',
  variable: '--font-brand-display',
  display: 'swap',
  weight: '100 900',
  preload: false,
  adjustFontFallback: 'Times New Roman',
  fallback: ['Georgia', 'Times New Roman', 'serif'],
});

const brandBody = localFont({
  src: '../assets/fonts/montserrat/Montserrat-VariableFont.ttf',
  variable: '--font-brand-body',
  display: 'swap',
  weight: '100 900',
  preload: true,
  adjustFontFallback: 'Arial',
  fallback: ['Helvetica Neue', 'Arial', 'sans-serif'],
});

const brandLabel = localFont({
  src: '../assets/fonts/bricolage-grotesque/BricolageGrotesque-VariableFont.ttf',
  variable: '--font-brand-label',
  display: 'swap',
  weight: '200 800',
  preload: false,
  adjustFontFallback: 'Arial',
  fallback: ['Montserrat', 'Arial', 'sans-serif'],
});

const runtimeConfig = getRuntimeConfig();
const SITE_URL = getSiteUrl();

export async function generateMetadata(): Promise<Metadata> {
  const site = await getSite();
  const appName = runtimeConfig.APP_NAME;
  const title = site.seoTituloGlobal?.trim() || `${appName} — Café de origen`;
  const description = site.seoDescripcionGlobal?.trim() || DEFAULT_SITE_DESCRIPTION;
  const ogImage = {
    url: OG_IMAGE_PATH,
    width: 1200,
    height: 630,
    alt: `${appName} — Café de origen`,
  };

  return {
    metadataBase: SITE_URL,
    title: {
      default: title,
      template: `%s — ${appName}`,
    },
    description,
    applicationName: appName,
    referrer: 'no-referrer',
    icons: {
      icon: [
        { url: '/brand/exports/favicon/favicon.ico', sizes: 'any' },
        { url: '/brand/exports/favicon/icon-32.png', type: 'image/png', sizes: '32x32' },
        { url: '/brand/exports/favicon/icon-16.png', type: 'image/png', sizes: '16x16' },
      ],
      shortcut: '/brand/exports/favicon/favicon.ico',
      apple: [
        {
          url: '/brand/exports/favicon/apple-touch-icon-180.png',
          type: 'image/png',
          sizes: '180x180',
        },
      ],
    },
    openGraph: {
      type: 'website',
      siteName: appName,
      title,
      description,
      locale: 'es_CO',
      images: [ogImage],
    },
    twitter: {
      card: 'summary_large_image',
      title,
      description,
      images: [ogImage],
    },
  };
}

export const viewport: Viewport = {
  colorScheme: 'light',
  themeColor: '#E9E6DC',
};

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  // Solo se exponen valores públicos al navegador; PC_WEB_API_URL es exclusivo
  // del servidor (Server Components / BFF).
  const publicRuntimeConfig = JSON.stringify({
    PUBLIC_ORIGIN: runtimeConfig.PUBLIC_ORIGIN,
    APP_NAME: runtimeConfig.APP_NAME,
  }).replace(/</g, '\\u003c');

  return (
    <html
      lang="es-CO"
      className={`${brandDisplay.variable} ${brandBody.variable} ${brandLabel.variable}`}
    >
      <head>
        <script
          dangerouslySetInnerHTML={{
            __html: `window.__RUNTIME_ENV__ = Object.assign(window.__RUNTIME_ENV__ || {}, ${publicRuntimeConfig});`,
          }}
        />
        <noscript>
          <style>{`[data-reveal]{opacity:1!important;transform:none!important}`}</style>
        </noscript>
      </head>
      <body className="min-h-screen bg-hueso text-tinta antialiased">{children}</body>
    </html>
  );
}
