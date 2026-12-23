import { ButtonLink } from '@/components/ui/Button';
import { Container } from '@/components/ui/Container';
import { Heading, Lead, Overline } from '@/components/ui/typography';

export default function ProductNotFound() {
  return (
    <main id="contenido" className="min-h-[70vh] bg-hueso pb-20 pt-32 sm:pb-28">
      <Container className="max-w-2xl">
        <Overline>Microlote no encontrado</Overline>
        <Heading size="xl" className="mt-4">
          Esta ficha no está en el catálogo
        </Heading>
        <Lead className="mt-5">
          El microlote que buscas no existe, cambió de nombre o todavía no está publicado. Vuelve a
          la tienda para descubrir los cafés de temporada.
        </Lead>
        <div className="mt-8 flex flex-wrap gap-3">
          <ButtonLink href="/tienda">Volver a la tienda</ButtonLink>
          <ButtonLink href="/origen" variant="outline">
            Conocer el origen
          </ButtonLink>
        </div>
      </Container>
    </main>
  );
}
