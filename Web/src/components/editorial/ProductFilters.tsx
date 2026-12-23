import Link from 'next/link';

import { cn } from '@/lib/cn';
import {
  buildShopHref,
  normalizeText,
  type ProductFilterOptions,
  type ProductFilters,
} from '@/lib/shop';

type ProductFiltersProps = {
  filters: ProductFilters;
  options: ProductFilterOptions;
  total: number;
  filteredTotal: number;
};

const pillClasses =
  'inline-flex min-h-11 items-center rounded-full border px-4 py-2 font-label text-[0.68rem] font-semibold uppercase tracking-[0.15em] transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva focus-visible:ring-offset-2 focus-visible:ring-offset-hueso';

function FilterGroup({
  label,
  options,
  activeValue,
  onSelect,
}: {
  label: string;
  options: string[];
  activeValue: string | null;
  onSelect: (value: string | null) => string;
}) {
  if (options.length === 0) {
    return null;
  }

  const items: Array<{ label: string; value: string | null }> = [
    { label: 'Todos', value: null },
    ...options.map((option) => ({ label: option, value: option })),
  ];

  return (
    <div>
      <h3 className="font-label text-[0.66rem] font-semibold uppercase tracking-[0.2em] text-oliva">
        {label}
      </h3>
      <ul className="mt-2 flex flex-wrap items-center gap-2">
        {items.map((item) => {
          const isActive = item.value
            ? normalizeText(activeValue) === normalizeText(item.value)
            : !activeValue;
          return (
            <li key={item.label}>
              <Link
                href={onSelect(item.value)}
                aria-current={isActive ? 'true' : undefined}
                className={cn(
                  pillClasses,
                  isActive
                    ? 'border-oliva bg-oliva text-paper'
                    : 'border-arena bg-paper/70 text-tinta hover:border-oliva hover:text-oliva',
                )}
              >
                {item.label}
              </Link>
            </li>
          );
        })}
      </ul>
    </div>
  );
}

export function ProductFilters({ filters, options, total, filteredTotal }: ProductFiltersProps) {
  const hasActiveFilters = Boolean(
    filters.proceso || filters.tueste || filters.nota || filters.busqueda,
  );

  const procesos = options.procesos;
  const notas =
    filters.nota && !options.notas.some((nota) => normalizeText(nota) === normalizeText(filters.nota))
      ? [filters.nota, ...options.notas]
      : options.notas;
  const tuestesConActivo =
    filters.tueste &&
    !options.tuestes.some((tueste) => normalizeText(tueste) === normalizeText(filters.tueste))
      ? [filters.tueste, ...options.tuestes]
      : options.tuestes;

  return (
    <section
      aria-label="Filtros del catálogo"
      className="mt-8 border-y border-arena/80 py-7 sm:mt-10"
    >
      <div className="flex flex-col gap-5 lg:flex-row lg:items-start lg:justify-between">
        <div className="space-y-5">
          <FilterGroup
            label="Proceso"
            options={procesos}
            activeValue={filters.proceso}
            onSelect={(value) =>
              buildShopHref({ ...filters, proceso: value })
            }
          />
          <FilterGroup
            label="Tueste"
            options={tuestesConActivo}
            activeValue={filters.tueste}
            onSelect={(value) => buildShopHref({ ...filters, tueste: value })}
          />
          <FilterGroup
            label="Notas"
            options={notas}
            activeValue={filters.nota}
            onSelect={(value) => buildShopHref({ ...filters, nota: value })}
          />
        </div>

        <div className="flex w-full flex-col gap-3 lg:w-64 lg:shrink-0">
          <form action="/tienda" method="get" role="search" className="flex flex-col gap-2">
            {filters.proceso ? <input type="hidden" name="proceso" value={filters.proceso} /> : null}
            {filters.tueste ? <input type="hidden" name="tueste" value={filters.tueste} /> : null}
            {filters.nota ? <input type="hidden" name="nota" value={filters.nota} /> : null}
            <label
              htmlFor="tienda-busqueda"
              className="font-label text-[0.66rem] font-semibold uppercase tracking-[0.2em] text-oliva"
            >
              Buscar en la tienda
            </label>
            <div className="flex gap-2">
              <input
                key={filters.busqueda ?? ''}
                id="tienda-busqueda"
                name="busqueda"
                type="search"
                defaultValue={filters.busqueda ?? ''}
                placeholder="Finca, nota, región…"
                className="min-h-11 w-full min-w-0 rounded-sm border border-arena bg-paper px-3 font-body text-sm text-tinta placeholder:text-[#6A5B4F] focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva focus-visible:ring-offset-2 focus-visible:ring-offset-hueso"
              />
              <button
                type="submit"
                className="inline-flex min-h-11 shrink-0 items-center justify-center rounded-sm border border-tinta/45 bg-transparent px-4 font-label text-[0.68rem] font-semibold uppercase tracking-[0.14em] text-tinta transition-colors hover:border-tinta hover:bg-tinta hover:text-hueso focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva focus-visible:ring-offset-2 focus-visible:ring-offset-hueso"
              >
                Buscar
              </button>
            </div>
          </form>

          <div className="flex flex-wrap items-center justify-between gap-3">
            <p
              aria-live="polite"
              className="font-label text-[0.66rem] uppercase tracking-[0.16em] text-[#6A5B4F]"
            >
              {filteredTotal} de {total} {total === 1 ? 'microlote' : 'microlotes'}
            </p>
            {hasActiveFilters ? (
              <Link
                href="/tienda"
                className="inline-flex min-h-11 items-center font-body text-xs font-semibold text-oliva underline decoration-arena decoration-2 underline-offset-4 transition-colors hover:text-tinta focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva focus-visible:ring-offset-2 focus-visible:ring-offset-hueso"
              >
                Limpiar filtros
              </Link>
            ) : null}
          </div>
        </div>
      </div>
    </section>
  );
}
