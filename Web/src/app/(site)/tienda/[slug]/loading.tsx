import { Container } from '@/components/ui/Container';

export default function ProductLoading() {
  return (
    <div role="status" aria-busy="true" className="min-h-screen bg-hueso">
      <span className="sr-only">Cargando ficha del microlote.</span>

      <div className="pb-16 pt-[6.5rem] sm:pb-24 sm:pt-[8rem]">
        <Container>
          <div className="h-3 w-48 rounded-sm bg-arena/50 motion-safe:animate-pulse" />
          <div className="mt-7 grid gap-10 lg:grid-cols-[minmax(0,1.05fr)_minmax(0,0.95fr)] lg:gap-14">
            <div>
              <div className="aspect-[4/5] w-full border border-arena/70 bg-arena/35 motion-safe:animate-pulse" />
              <div className="mt-4 grid grid-cols-3 gap-3">
                {Array.from({ length: 3 }).map((_, index) => (
                  <div
                    key={index}
                    className="aspect-[4/3] bg-arena/30 motion-safe:animate-pulse"
                  />
                ))}
              </div>
            </div>
            <div className="space-y-4">
              <div className="h-3 w-24 rounded-sm bg-arena/50 motion-safe:animate-pulse" />
              <div className="h-12 w-4/5 rounded-sm bg-arena/40 motion-safe:animate-pulse" />
              <div className="h-6 w-3/5 rounded-sm bg-arena/30 motion-safe:animate-pulse" />
              <div className="mt-6 h-20 w-full rounded-sm bg-arena/25 motion-safe:animate-pulse" />
              <div className="mt-6 grid grid-cols-2 gap-4">
                {Array.from({ length: 6 }).map((_, index) => (
                  <div
                    key={index}
                    className="h-12 rounded-sm bg-arena/25 motion-safe:animate-pulse"
                  />
                ))}
              </div>
              <div className="mt-8 h-24 w-full rounded-sm bg-arena/30 motion-safe:animate-pulse" />
              <div className="h-12 w-full rounded-sm bg-arena/40 motion-safe:animate-pulse" />
            </div>
          </div>
        </Container>
      </div>
    </div>
  );
}
