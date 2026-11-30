import type { Metadata, Viewport } from 'next';
import localFont from 'next/font/local';
import './globals.css';

import InitColorSchemeScript from '@mui/material/InitColorSchemeScript';
import { AppRouterCacheProvider } from '@mui/material-nextjs/v15-appRouter';
import { AppProviders } from './providers';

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

export const dynamic = 'force-dynamic';
export const revalidate = 0;

/**
 * Nombre visible de la marca. `APP_NAME` se inyecta en runtime (Docker, QA,
 * PROD); `ProyectoCafe` permanece solo como nombre interno del repositorio y
 * de los identificadores técnicos (JWT, cookies, contenedores, rutas).
 */
const APP_NAME = process.env['APP_NAME'] || process.env['NEXT_PUBLIC_APP_NAME'] || 'Grieta';

const APP_DESCRIPTION =
  'Portal de gestión cafetalera de Grieta: café, encuentro y origen. Administra inventario de café tostado, compras de materia prima, ventas, precios y usuarios en un solo lugar.';

/** Origen público del Portal para resolver URLs absolutas de Open Graph. */
function resolveSiteUrl(): URL {
  const candidate =
    process.env['PORTAL_PUBLIC_ORIGIN'] ||
    process.env['NEXT_PUBLIC_APP_URL'] ||
    'http://localhost:3010';

  try {
    return new URL(candidate);
  } catch {
    // Una variable mal formada no debe impedir el arranque del Portal.
    return new URL('http://localhost:3010');
  }
}

const SITE_URL = resolveSiteUrl();

const OG_IMAGE = {
  url: '/brand/exports/og/og-default.png',
  width: 1200,
  height: 630,
  alt: `${APP_NAME} — gestión cafetalera`,
};

const APP_TITLE = `${APP_NAME} — Gestión cafetalera`;

export const metadata: Metadata = {
  metadataBase: SITE_URL,
  title: {
    default: APP_TITLE,
    template: `%s — ${APP_NAME}`,
  },
  description: APP_DESCRIPTION,
  applicationName: APP_NAME,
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
    siteName: APP_NAME,
    title: APP_TITLE,
    description: APP_DESCRIPTION,
    locale: 'es_CO',
    images: [OG_IMAGE],
  },
  twitter: {
    card: 'summary_large_image',
    title: APP_TITLE,
    description: APP_DESCRIPTION,
    images: [OG_IMAGE],
  },
};

export const viewport: Viewport = {
  colorScheme: 'light dark',
  themeColor: [
    { media: '(prefers-color-scheme: light)', color: '#E9E6DC' },
    { media: '(prefers-color-scheme: dark)', color: '#241E1A' },
  ],
};

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  const runtimeConfig = {
    API_URL:
      process.env['PROYECTOCAFE_API_URL'] ||
      process.env['NEXT_PUBLIC_PROYECTOCAFE_API_URL'] ||
      'http://localhost:5000',
    APP_NAME: process.env['APP_NAME'] || process.env['NEXT_PUBLIC_APP_NAME'] || 'Grieta',
    APP_VERSION:
      process.env['NEXT_PUBLIC_APP_VERSION'] || process.env['APP_VERSION'] || '0.1.0',
  };

  return (
    <html
      lang="es"
      suppressHydrationWarning
      className={`${brandDisplay.variable} ${brandBody.variable} ${brandLabel.variable}`}
    >
      <head>
        <script
          dangerouslySetInnerHTML={{
            __html: `window.__RUNTIME_ENV__ = ${JSON.stringify(runtimeConfig)}`,
          }}
        />
      </head>
      <body>
        {/* Aplica el esquema de color antes de hidratar para evitar el destello claro/oscuro. */}
        <InitColorSchemeScript attribute="class" modeStorageKey="theme-mode" />
        <AppRouterCacheProvider options={{ key: 'mui' }}>
          <AppProviders>{children}</AppProviders>
        </AppRouterCacheProvider>
      </body>
    </html>
  );
}
