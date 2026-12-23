import { Container } from '@/components/ui/Container';

export default function TiendaLoading() {
  return (
    <div role="status" aria-busy="true" className="min-h-screen bg-hueso">
      <span className="sr-only">Cargando catálogo de microlotes.</span>

      <div className="bg-tinta pb-16 pt-[7.5rem] sm:pb-20 sm:pt-[9.5rem]">
        <Container>
          <div className="h-3 w-40 rounded-sm bg-arena/30 motion-safe:animate-pulse" />
          <div className="mt-6 h-12 w-full max-w-2xl rounded-sm bg-arena/25 motion-safe:animate-pulse sm:h-16" />
          <div className="mt-5 h-4 w-full max-w-xl rounded-sm bg-arena/20 motion-safe:animate-pulse" />
          <div className="mt-2 h-4 w-2/3 max-w-lg rounded-sm bg-arena/20 motion-safe:animate-pulse" />
        </Container>
      </div>

      <Container className="py-14 sm:py-20">
        <div className="h-4 w-32 rounded-sm bg-arena/50 motion-safe:animate-pulse" />
        <div className="mt-4 h-9 w-full max-w-md rounded-sm bg-arena/40 motion-safe:animate-pulse" />
        <div className="mt-8 flex flex-wrap gap-2 border-y border-arena/80 py-7">
          {Array.from({ length: 6 }).map((_, index) => (
            <div
              key={index}
              className="h-11 w-24 rounded-full bg-arena/35 motion-safe:animate-pulse"
            />
          ))}
        </div>

        <div className="mt-10 grid gap-7 sm:grid-cols-2 lg:grid-cols-3 lg:gap-8">
          {Array.from({ length: 6 }).map((_, index) => (
            <div key={index} className="overflow-hidden border border-arena/70 bg-paper">
              <div className="aspect-[4/5] w-full bg-arena/35 motion-safe:animate-pulse" />
              <div className="space-y-3 p-6">
                <div className="h-4 w-24 rounded-sm bg-arena/30 motion-safe:animate-pulse" />
                <div className="h-7 w-4/5 rounded-sm bg-arena/40 motion-safe:animate-pulse" />
                <div className="h-4 w-full rounded-sm bg-arena/25 motion-safe:animate-pulse" />
                <div className="h-4 w-3/4 rounded-sm bg-arena/25 motion-safe:animate-pulse" />
                <div className="h-5 w-24 rounded-sm bg-arena/35 motion-safe:animate-pulse" />
              </div>
            </div>
          ))}
        </div>
      </Container>
    </div>
  );
}
