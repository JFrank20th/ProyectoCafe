'use client';

import { Button, ButtonLink } from '@/components/ui/Button';
import { Container } from '@/components/ui/Container';
import { EmptyState } from '@/components/ui/EmptyState';

export default function ProductError({ reset }: { error: Error; reset: () => void }) {
  return (
    <main id="contenido" className="min-h-[70vh] bg-hueso pb-20 pt-32 sm:pb-28 sm:pt-36">
      <Container className="max-w-3xl">
        <EmptyState
          title="No pudimos abrir esta ficha"
          description="Algo interrumpió la lectura del microlote. Puedes intentar de nuevo o volver al catálogo para seguir explorando."
          action={
            <div className="flex flex-wrap gap-3">
              <Button onClick={() => reset()}>Reintentar</Button>
              <ButtonLink href="/tienda" variant="outline">
                Volver a la tienda
              </ButtonLink>
            </div>
          }
        />
      </Container>
    </main>
  );
}
