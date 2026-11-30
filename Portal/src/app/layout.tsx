import type { Metadata } from 'next';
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

export const metadata: Metadata = {
  title: process.env.NEXT_PUBLIC_APP_NAME ?? 'ProyectoCafe',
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
    APP_NAME: process.env['APP_NAME'] || process.env['NEXT_PUBLIC_APP_NAME'] || 'ProyectoCafe',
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
