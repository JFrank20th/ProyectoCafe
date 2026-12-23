'use client';

import { useEffect } from 'react';

export default function GlobalError({
  error,
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  useEffect(() => {
    // No registramos el error con PII ni tokens; solo el mensaje generico en consola.
    if (process.env.NODE_ENV !== 'production') {
      console.error('Error global de pc-web', error.name);
    }
  }, [error]);

  return (
    <html lang="es-CO">
      <body
        style={{
          margin: 0,
          minHeight: '100vh',
          display: 'grid',
          placeItems: 'center',
          background: '#E9E6DC',
          color: '#2E3111',
          fontFamily: 'Arial, Helvetica, sans-serif',
          padding: '2rem',
        }}
      >
        <main style={{ maxWidth: 560 }}>
          <p
            style={{
              margin: 0,
              fontSize: 12,
              letterSpacing: '0.2em',
              textTransform: 'uppercase',
              color: '#333C24',
            }}
          >
            Grieta Café
          </p>
          <h1 style={{ margin: '0.75rem 0 0', fontSize: '2rem', lineHeight: 1.1 }}>
            No pudimos abrir el sitio
          </h1>
          <p style={{ margin: '1rem 0 0', fontSize: 16, lineHeight: 1.7, color: '#4a4a3a' }}>
            Ocurrió un error inesperado al cargar la aplicación. Intenta de nuevo en unos segundos.
          </p>
          <button
            type="button"
            onClick={() => reset()}
            style={{
              marginTop: '1.5rem',
              minHeight: 44,
              padding: '0.75rem 1.5rem',
              border: 0,
              borderRadius: 4,
              background: '#D98B36',
              color: '#2E3111',
              fontWeight: 700,
              letterSpacing: '0.08em',
              textTransform: 'uppercase',
              cursor: 'pointer',
            }}
          >
            Reintentar
          </button>
        </main>
      </body>
    </html>
  );
}
