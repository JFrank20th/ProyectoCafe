import { Container } from '@/components/ui/Container';

export default function StoryLoading() {
  return (
    <div role="status" aria-busy="true" className="min-h-screen bg-hueso">
      <span className="sr-only">Cargando historia…</span>

      <div className="bg-tinta pb-16 pt-[7.5rem] sm:pb-20 sm:pt-[9.5rem]">
        <Container>
          <div className="h-3 w-48 rounded-sm bg-arena/30 motion-safe:animate-pulse" />
          <div className="mt-6 h-12 w-full max-w-3xl rounded-sm bg-arena/25 motion-safe:animate-pulse sm:h-16" />
          <div className="mt-4 h-12 w-4/5 max-w-2xl rounded-sm bg-arena/25 motion-safe:animate-pulse sm:h-16" />
          <div className="mt-6 h-4 w-full max-w-xl rounded-sm bg-arena/20 motion-safe:animate-pulse" />
          <div className="mt-2 h-4 w-2/3 max-w-md rounded-sm bg-arena/20 motion-safe:animate-pulse" />
        </Container>
      </div>

      <Container className="max-w-[760px] space-y-5 py-14 sm:py-20">
        {Array.from({ length: 7 }).map((_, index) => (
          <div
            key={index}
            className="h-4 w-full rounded-sm bg-arena/35 motion-safe:animate-pulse"
            style={{ width: index % 3 === 2 ? '72%' : '100%' }}
          />
        ))}
      </Container>
    </div>
  );
}
