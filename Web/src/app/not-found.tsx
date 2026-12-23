import { ButtonLink } from '@/components/ui/Button';
import { Container } from '@/components/ui/Container';
import { Heading, Lead, Overline } from '@/components/ui/typography';

export default function RootNotFound() {
  return (
    <main id="contenido" className="min-h-[70vh] bg-hueso pb-20 pt-32 sm:pb-28">
      <Container className="max-w-2xl">
        <Overline>Error 404</Overline>
        <Heading size="xl" className="mt-4">
          Esta página se perdió entre las montañas
        </Heading>
        <Lead className="mt-5">
          La dirección que buscas no existe o todavía no está publicada. Vuelve al inicio para
          seguir explorando.
        </Lead>
        <div className="mt-8 flex flex-wrap gap-3">
          <ButtonLink href="/">Volver al inicio</ButtonLink>
          <ButtonLink href="/origen" variant="outline">
            Conocer el origen
          </ButtonLink>
        </div>
      </Container>
    </main>
  );
}
