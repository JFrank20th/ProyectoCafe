import type { MetadataRoute } from 'next';

/**
 * Manifest de aplicación (PWA mínima).
 *
 * Next.js lo publica como `/manifest.webmanifest`; ese archivo es público, por
 * eso `src/middleware.ts` lo excluye del matcher de sesión.
 *
 * `force-dynamic` evita que `APP_NAME` quede fijado en build time: el nombre se
 * resuelve con las variables de entorno del contenedor (QA/PROD).
 */
export const dynamic = 'force-dynamic';

export default function manifest(): MetadataRoute.Manifest {
  const appName = process.env['APP_NAME'] || process.env['NEXT_PUBLIC_APP_NAME'] || 'Grieta';

  return {
    name: `${appName} — Gestión cafetalera`,
    short_name: appName,
    description:
      'Portal de gestión cafetalera de Grieta: café, encuentro y origen. Inventario, compras, ventas y administración.',
    start_url: '/',
    display: 'standalone',
    background_color: '#E9E6DC',
    theme_color: '#68633E',
    icons: [
      {
        src: '/brand/exports/favicon/icon-192.png',
        sizes: '192x192',
        type: 'image/png',
        purpose: 'any',
      },
      {
        src: '/brand/exports/favicon/icon-512.png',
        sizes: '512x512',
        type: 'image/png',
        purpose: 'any',
      },
      {
        src: '/brand/exports/favicon/icon-512.png',
        sizes: '512x512',
        type: 'image/png',
        purpose: 'maskable',
      },
    ],
  };
}
