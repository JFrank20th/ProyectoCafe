'use client';

import { Button, ButtonLink } from '@/components/ui/Button';
import { Container } from '@/components/ui/Container';
import { EmptyState } from '@/components/ui/EmptyState';

export default function TiendaError({ reset }: { error: Error; reset: () => void }) {
  return (
    <main id="contenido" className="min-h-[70vh] bg-hueso pb-20 pt-32 sm:pb-28 sm:pt-36">
      <Container className="max-w-3xl">
        <EmptyState
          title="No pudimos abrir la tienda"
          description="Algo interrumpió la lectura del catálogo. Puedes intentar de nuevo o volver al inicio para seguir explorando."
          action={
            <div className="flex flex-wrap gap-3">
              <Button onClick={() => reset()}>Reintentar</Button>
              <ButtonLink href="/" variant="outline">
                Volver al inicio
              </ButtonLink>
            </div>
          }
        />
      </Container>
    </main>
  );
}
