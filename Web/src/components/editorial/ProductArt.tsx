import { cn } from '@/lib/cn';
import { getProcessDetails } from '@/lib/format';

const TONES: Record<string, string> = {
  Lavado: 'from-[#333C24] via-[#3F4A2D] to-[#1F2515]',
  Honey: 'from-[#CC8B3F] via-[#A56A31] to-[#533C2F]',
  Natural: 'from-[#6B3A2A] via-[#533C2F] to-[#2E1F18]',
};

type ProductArtProps = {
  proceso: string;
  name: string;
  className?: string;
  compact?: boolean;
};

export function ProductArt({ proceso, name, className, compact = false }: ProductArtProps) {
  const details = getProcessDetails(proceso);
  const gradient = TONES[proceso] ?? 'from-[#533C2F] via-[#3D2D24] to-[#241811]';

  return (
    <div
      className={cn(
        'relative flex h-full w-full items-end overflow-hidden bg-gradient-to-br',
        gradient,
        className,
      )}
      role="img"
      aria-label={`Ilustración editorial del microlote ${name}, proceso ${details.label}`}
    >
      {/* Patrón de marca como textura de fondo */}
      <div
        aria-hidden="true"
        className="absolute inset-0 opacity-[0.16] mix-blend-luminosity"
        style={{
          backgroundImage: `url(${details.pattern})`,
          backgroundSize: 'cover',
          backgroundPosition: 'center',
        }}
      />
      <div
        aria-hidden="true"
        className="absolute -right-10 -top-10 h-48 w-48 rounded-full border border-paper/15"
      />
      <div
        aria-hidden="true"
        className="absolute -right-4 -top-4 h-48 w-48 rounded-full border border-paper/10"
      />

      {!compact ? (
        <div className="relative z-10 flex w-full items-end justify-between gap-4 p-5 sm:p-6">
          <div>
            <p className="font-label text-[0.66rem] uppercase tracking-[0.22em] text-arena">
              {details.label}
            </p>
            <p className="mt-1 max-w-[18ch] font-display text-2xl leading-[1.08] text-paper sm:text-[1.7rem]">
              {name}
            </p>
          </div>
          <span
            aria-hidden="true"
            className="font-display text-5xl italic leading-none text-paper/25 sm:text-6xl"
          >
            G
          </span>
        </div>
      ) : null}
    </div>
  );
}
