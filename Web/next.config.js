/** @type {import('next').NextConfig} */
const nextConfig = {
  reactStrictMode: true,
  poweredByHeader: false,

  // Next 15 puede transmitir metadatos en streaming dentro del body en rutas
  // dinamicas; algunos rastreadores/auditores solo leen <head>. Forzamos que
  // los metadatos se resuelvan en el <head> del HTML inicial para todas las UA.
  htmlLimitedBots: /.*/,

  experimental: {
    // Work around a known Next 15 dev-only RSC manifest issue on Windows.
    devtoolSegmentExplorer: false,
  },

  // ============================================================================
  // CORS
  // ============================================================================
  // pc-web no emite cabeceras CORS. El navegador solo habla con su propio
  // origen: las lecturas se hacen en Server Components/ISR y las llamadas de
  // cliente pasan por route handlers BFF de Next (mismo origen). pc-api
  // conserva su allowlist CORS solo para pc-portal y nunca se agrega pc-web.
  // ============================================================================

  // ============================================================================
  // RUNTIME CONFIGURATION
  // ============================================================================
  // PC_WEB_API_URL, PC_WEB_PUBLIC_ORIGIN y APP_NAME no se hornean en build
  // time. Se inyectan en runtime desde app/layout.tsx -> window.__RUNTIME_ENV__
  // para reutilizar la misma imagen Docker en local, QA y producción.
  // No usar variables públicas horneadas en build para valores por entorno.
  // ============================================================================

  async headers() {
    const isProduction = process.env.NODE_ENV === 'production';
    const contentSecurityPolicy = [
      "default-src 'self'",
      `script-src 'self' 'unsafe-inline'${isProduction ? '' : " 'unsafe-eval'"}`,
      "style-src 'self' 'unsafe-inline'",
      "img-src 'self' data: blob: https://*.blob.core.windows.net",
      "font-src 'self' data:",
      "connect-src 'self'",
      "media-src 'self'",
      "object-src 'none'",
      "base-uri 'self'",
      "form-action 'self'",
      "frame-ancestors 'none'",
      "manifest-src 'self'",
      ...(isProduction ? ['upgrade-insecure-requests'] : []),
    ].join('; ');

    // Cabeceras de seguridad globales (HTML, API y assets del mismo origen).
    // La CSP conserva 'unsafe-inline' en script/style por los scripts inline
    // de hidratacion de Next y los estilos de Framer Motion; no permite eval
    // en produccion, conexiones externas ni frames de terceros.
    const securityHeaders = [
      { key: 'Content-Security-Policy', value: contentSecurityPolicy },
      { key: 'Referrer-Policy', value: 'no-referrer' },
      { key: 'X-Content-Type-Options', value: 'nosniff' },
      { key: 'X-Frame-Options', value: 'DENY' },
      { key: 'Permissions-Policy', value: 'camera=(), microphone=(), geolocation=(), payment=()' },
      { key: 'Cross-Origin-Opener-Policy', value: 'same-origin' },
      { key: 'Cross-Origin-Resource-Policy', value: 'same-origin' },
      ...(isProduction
        ? [{ key: 'Strict-Transport-Security', value: 'max-age=31536000; includeSubDomains' }]
        : []),
    ];

    const noStoreHeaders = [
      { key: 'Cache-Control', value: 'no-store' },
      { key: 'Pragma', value: 'no-cache' },
    ];

    return [
      {
        source: '/:path*',
        headers: securityHeaders,
      },
      {
        source: '/pedido/:path*',
        headers: [...noStoreHeaders, { key: 'X-Robots-Tag', value: 'noindex, nofollow' }],
      },
      {
        source: '/checkout',
        headers: noStoreHeaders,
      },
      {
        source: '/api/public/:path*',
        headers: noStoreHeaders,
      },
    ];
  },

  images: {
    formats: ['image/avif', 'image/webp'],
    remotePatterns: [
      {
        protocol: 'https',
        hostname: '*.blob.core.windows.net',
        pathname: '/web-media/**',
      },
    ],
  },

  // Requerido para el Dockerfile multi-etapa (standalone bundle).
  output: 'standalone',

  // Fijar el root de tracing al directorio de Web para evitar el warning de
  // múltiples lockfiles cuando hay un package-lock.json en directorios padre.
  outputFileTracingRoot: require('path').join(__dirname),

  // ID de build único para evitar colisiones de caché entre deploys.
  generateBuildId: async () => `${Date.now()}-${Math.random().toString(36).substring(7)}`,
}

module.exports = nextConfig
