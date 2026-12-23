'use client';

import { Button, ButtonLink } from '@/components/ui/Button';
import { Container } from '@/components/ui/Container';
import { EmptyState } from '@/components/ui/EmptyState';

export default function HistoriasError({ reset }: { error: Error; reset: () => void }) {
  return (
    <main id="contenido" className="min-h-[70vh] bg-hueso pb-20 pt-32 sm:pb-28 sm:pt-36">
      <Container className="max-w-3xl">
        <EmptyState
          title="No pudimos abrir el cuaderno"
          description="Algo interrumpió la lectura de las historias. Puedes intentar de nuevo o volver al archivo editorial."
          action={
            <div className="flex flex-wrap gap-3">
              <Button onClick={() => reset()}>Reintentar</Button>
              <ButtonLink href="/historias" variant="outline">
                Volver a historias
              </ButtonLink>
            </div>
          }
        />
      </Container>
    </main>
  );
}
