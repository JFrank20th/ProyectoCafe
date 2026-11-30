import type { MetadataRoute } from 'next';

/**
 * El Portal es una aplicación privada de gestión: no debe indexarse.
 * Next lo publica como `/robots.txt`, excluido del matcher de sesión en
 * `src/middleware.ts`.
 */
export const dynamic = 'force-dynamic';

export default function robots(): MetadataRoute.Robots {
  return {
    rules: {
      userAgent: '*',
      disallow: '/',
    },
  };
}
