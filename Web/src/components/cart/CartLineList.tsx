'use client';

import Link from 'next/link';

import { Badge } from '@/components/ui/Badge';
import { MAX_CART_LINE_QUANTITY } from '@/lib/cart';
import { formatCop } from '@/lib/format';
import { getGrindLabel } from '@/lib/shop';

import { ProductArt } from '../editorial/ProductArt';
import { useCart } from './CartProvider';

const controlButtonClasses =
  'flex h-9 w-9 items-center justify-center font-body text-base font-semibold text-tinta transition-colors hover:bg-hueso focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-oliva disabled:cursor-not-allowed disabled:text-tinta/35 disabled:hover:bg-transparent';

export function CartLineList({ className }: { className?: string }) {
  const { lines, updateQuantity, removeItem } = useCart();

  return (
    <ul aria-label="Productos en tu selección" className={className}>
      {lines.map((line) => {
        const maxQuantity = line.disponible
          ? Math.min(line.stockActual, MAX_CART_LINE_QUANTITY)
          : 1;
        const itemDescription = `${line.nombre} de ${line.presentacionGramos} g (${getGrindLabel(line.molienda)})`;

        return (
          <li
            key={line.productoPublicoVarianteId}
            className="flex gap-3 border-b border-arena/70 py-4 first:pt-0 last:border-b-0 last:pb-0 sm:gap-4"
          >
            <div className="h-[5.25rem] w-16 shrink-0 overflow-hidden rounded-sm border border-arena/70 sm:h-24 sm:w-[4.5rem]">
              <ProductArt proceso={line.proceso ?? ''} name={line.nombre} compact />
            </div>

            <div className="min-w-0 flex-1">
              <div className="flex items-start justify-between gap-3">
                <div className="min-w-0">
                  <Link
                    href={`/tienda/${line.slug}`}
                    className="block rounded-sm font-display text-[1.05rem] font-semibold leading-tight text-tinta transition-colors hover:text-cafe focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva"
                  >
                    {line.nombre}
                  </Link>
                  <p className="mt-1 font-label text-[0.62rem] uppercase tracking-[0.14em] text-oliva">
                    {line.presentacionGramos} g · {getGrindLabel(line.molienda)}
                  </p>
                  {!line.disponible ? (
                    <span className="mt-2 inline-flex">
                      <Badge tone="outline">No disponible</Badge>
                    </span>
                  ) : null}
                </div>

                <div className="shrink-0 text-right">
                  {line.disponible ? (
                    <>
                      <p className="font-body text-sm font-semibold text-tinta">
                        {formatCop(line.subtotal)}
                      </p>
                      {line.cantidad > 1 ? (
                        <p className="mt-0.5 font-label text-[0.6rem] uppercase tracking-[0.12em] text-[#6A5B4F]">
                          {formatCop(line.precioUnitario)} c/u
                        </p>
                      ) : null}
                    </>
                  ) : (
                    <p className="font-body text-xs text-[#6A5B4F]">No disponible</p>
                  )}
                </div>
              </div>

              {line.motivo ? (
                <p className="mt-2 font-body text-xs leading-relaxed text-cafe">{line.motivo}</p>
              ) : null}
              {line.disponible && line.precioActualizado ? (
                <p className="mt-1 font-body text-xs leading-relaxed text-cafe">
                  El precio se actualizó a {formatCop(line.precioUnitario)}.
                </p>
              ) : null}
              {line.disponible && line.cantidadAjustada ? (
                <p className="mt-1 font-body text-xs leading-relaxed text-cafe">
                  Ajustamos la cantidad a {line.cantidad} según el stock disponible.
                </p>
              ) : null}

              <div className="mt-3 flex flex-wrap items-center justify-between gap-2">
                <div
                  role="group"
                  aria-label={`Cantidad de ${itemDescription}`}
                  className="inline-flex items-center border border-arena bg-paper"
                >
                  <button
                    type="button"
                    onClick={() =>
                      updateQuantity(line.productoPublicoVarianteId, line.cantidad - 1)
                    }
                    disabled={!line.disponible || line.cantidad <= 1}
                    aria-label={`Disminuir cantidad de ${itemDescription}`}
                    className={controlButtonClasses}
                  >
                    <span aria-hidden="true">−</span>
                  </button>
                  <span
                    aria-live="polite"
                    aria-label={`Cantidad actual: ${line.cantidad}`}
                    className="flex h-9 min-w-8 items-center justify-center px-1 font-body text-sm font-semibold text-tinta"
                  >
                    {line.cantidad}
                  </span>
                  <button
                    type="button"
                    onClick={() =>
                      updateQuantity(line.productoPublicoVarianteId, line.cantidad + 1)
                    }
                    disabled={!line.disponible || line.cantidad >= maxQuantity}
                    aria-label={`Aumentar cantidad de ${itemDescription}`}
                    className={controlButtonClasses}
                  >
                    <span aria-hidden="true">+</span>
                  </button>
                </div>

                <button
                  type="button"
                  onClick={() => removeItem(line.productoPublicoVarianteId)}
                  aria-label={`Eliminar ${itemDescription} de tu selección`}
                  className="inline-flex min-h-9 items-center rounded-sm px-1 font-body text-xs font-semibold uppercase tracking-[0.1em] text-oliva underline decoration-arena decoration-2 underline-offset-4 transition-colors hover:text-tinta hover:decoration-tinta focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva"
                >
                  Eliminar
                </button>
              </div>
            </div>
          </li>
        );
      })}
    </ul>
  );
}
