'use client';

import { useMemo, useState } from 'react';

import { useCart } from '@/components/cart/CartProvider';
import { Badge } from '@/components/ui/Badge';
import type { MoliendaPublica, PublicProduct } from '@/lib/api/types';
import { cn } from '@/lib/cn';
import { formatCop } from '@/lib/format';
import {
  GRIND_OPTIONS,
  findVariant,
  getActiveVariants,
  getMethodGuide,
  getProductPrice,
  getProductStoryParagraphs,
  getSizeOptions,
  hasGrind,
  hasSize,
  resolveDefaultSelection,
  resolveGrindForSize,
} from '@/lib/shop';

type ProductPurchasePanelProps = {
  product: PublicProduct;
};

const optionClasses =
  'inline-flex min-h-11 items-center justify-center rounded-sm border px-4 py-2 font-label text-[0.7rem] font-semibold uppercase tracking-[0.12em] transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva focus-visible:ring-offset-2 focus-visible:ring-offset-hueso';

export function ProductPurchasePanel({ product }: ProductPurchasePanelProps) {
  const { addItem } = useCart();
  const variants = useMemo(() => getActiveVariants(product), [product]);
  const initial = useMemo(() => resolveDefaultSelection(product), [product]);
  const [size, setSize] = useState<number | null>(initial?.presentacionGramos ?? null);
  const [grind, setGrind] = useState<MoliendaPublica | null>(initial?.molienda ?? null);
  const [feedback, setFeedback] = useState('');

  const sizes = useMemo(() => getSizeOptions(variants), [variants]);
  const selectedVariant = size !== null && grind ? findVariant(variants, size, grind) : undefined;
  const displayPrice = selectedVariant?.precio ?? getProductPrice(product);
  const inStock = Boolean(selectedVariant && selectedVariant.stockPublico > 0);
  const noVariants = variants.length === 0;
  const storyParagraphs = useMemo(() => getProductStoryParagraphs(product), [product]);
  const methodGuide = getMethodGuide(grind);

  const handleSizeChange = (nextSize: number) => {
    if (!hasSize(variants, nextSize)) {
      return;
    }
    setSize(nextSize);
    setGrind((current) => resolveGrindForSize(variants, nextSize, current));
    setFeedback('');
  };

  const handleGrindChange = (nextGrind: MoliendaPublica) => {
    if (size === null || !hasGrind(variants, size, nextGrind)) {
      return;
    }
    setGrind(nextGrind);
    setFeedback('');
  };

  const handleAddToCart = () => {
    if (!selectedVariant || selectedVariant.stockPublico <= 0) {
      return;
    }

    const result = addItem({
      productoPublicoId: product.productoPublicoId,
      slug: product.slug,
      nombre: product.nombre,
      productoPublicoVarianteId: selectedVariant.productoPublicoVarianteId,
      presentacionGramos: selectedVariant.presentacionGramos,
      molienda: selectedVariant.molienda,
      precio: selectedVariant.precio,
      stockPublico: selectedVariant.stockPublico,
      cantidad: 1,
      proceso: product.proceso,
    });

    setFeedback(result.message);
  };

  return (
    <div className="mt-8 border-t border-arena/80 pt-7">
      {noVariants ? (
        <div
          role="status"
          className="border border-dashed border-arena bg-paper/70 p-5"
        >
          <Badge tone="outline">Sin stock</Badge>
          <p className="mt-3 font-display text-xl text-tinta">Este microlote está agotado por ahora</p>
          <p className="mt-2 font-body text-sm leading-relaxed text-tinta/80">
            Estamos tostando la siguiente cosecha. Puedes explorar otros microlotes disponibles en
            la tienda.
          </p>
        </div>
      ) : (
        <>
          <div className="space-y-5">
            <fieldset>
              <legend className="font-label text-[0.68rem] font-semibold uppercase tracking-[0.2em] text-oliva">
                Gramaje
              </legend>
              <div className="mt-3 flex flex-wrap gap-2">
                {sizes.map((option) => {
                  const available = hasSize(variants, option);
                  const isSelected = size === option;
                  return (
                    <button
                      key={option}
                      type="button"
                      onClick={() => handleSizeChange(option)}
                      disabled={!available}
                      aria-pressed={isSelected}
                      aria-label={`${option} g${available ? '' : ' (no disponible)'}`}
                      className={cn(
                        optionClasses,
                        isSelected
                          ? 'border-oliva bg-oliva text-paper'
                          : available
                            ? 'border-arena bg-paper/70 text-tinta hover:border-oliva hover:text-oliva'
                            : 'cursor-not-allowed border-arena/50 bg-transparent text-tinta/40',
                      )}
                    >
                      {option} g
                    </button>
                  );
                })}
              </div>
            </fieldset>

            <fieldset>
              <legend className="font-label text-[0.68rem] font-semibold uppercase tracking-[0.2em] text-oliva">
                Molienda
              </legend>
              <div className="mt-3 flex flex-wrap gap-2">
                {GRIND_OPTIONS.map((option) => {
                  const available = size !== null && hasGrind(variants, size, option.value);
                  const isSelected = grind === option.value;
                  return (
                    <button
                      key={option.value}
                      type="button"
                      onClick={() => handleGrindChange(option.value)}
                      disabled={!available}
                      aria-pressed={isSelected}
                      aria-label={`${option.label}${available ? '' : ' (no disponible)'}`}
                      className={cn(
                        optionClasses,
                        isSelected
                          ? 'border-oliva bg-oliva text-paper'
                          : available
                            ? 'border-arena bg-paper/70 text-tinta hover:border-oliva hover:text-oliva'
                            : 'cursor-not-allowed border-arena/50 bg-transparent text-tinta/40',
                      )}
                    >
                      {option.label}
                    </button>
                  );
                })}
              </div>
              <p className="mt-2 font-body text-xs leading-relaxed text-[#6A5B4F]">
                Las moliendas no disponibles para este gramaje aparecen deshabilitadas.
              </p>
            </fieldset>
          </div>

          <div className="mt-7 flex flex-wrap items-end justify-between gap-4 border-y border-arena/80 py-5">
            <div aria-live="polite">
              <p className="font-label text-[0.64rem] uppercase tracking-[0.18em] text-[#6A5B4F]">
                {selectedVariant ? 'Precio de tu selección' : 'Desde'}
              </p>
              <p className="mt-1 font-display text-3xl font-semibold text-tinta">
                {formatCop(displayPrice)}
              </p>
            </div>
            <div aria-live="polite" className="text-right">
              {selectedVariant && selectedVariant.stockPublico > 0 ? (
                <Badge tone="default">
                  {selectedVariant.stockPublico <= 5
                    ? `Últimas ${selectedVariant.stockPublico} unidades`
                    : 'Disponible'}
                </Badge>
              ) : (
                <Badge tone="outline">Agotado</Badge>
              )}
            </div>
          </div>

          <div className="mt-6">
            <button
              type="button"
              onClick={handleAddToCart}
              disabled={!inStock}
              className="inline-flex min-h-12 w-full items-center justify-center gap-2 rounded-sm bg-ambar px-6 py-3 font-body text-[0.84rem] font-semibold uppercase tracking-[0.12em] text-tinta transition-colors duration-200 hover:bg-ocre hover:text-paper focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva focus-visible:ring-offset-2 focus-visible:ring-offset-hueso disabled:cursor-not-allowed disabled:bg-arena/60 disabled:text-tinta/55 disabled:hover:bg-arena/60 disabled:hover:text-tinta/55"
            >
              {inStock ? 'Agregar al carrito' : 'Sin stock por ahora'}
            </button>
            <p aria-live="polite" className="mt-3 min-h-5 font-body text-xs leading-relaxed text-oliva">
              {feedback}
            </p>
            {!inStock && selectedVariant ? (
              <p className="mt-1 font-body text-xs leading-relaxed text-[#6A5B4F]">
                Esta combinación de gramaje y molienda no tiene unidades disponibles. Prueba con otra
                opción.
              </p>
            ) : null}
          </div>

          <div className="mt-8 border-t border-arena/80">
            <details className="group border-b border-arena/80 py-5">
              <summary className="flex cursor-pointer list-none items-center justify-between gap-4 font-display text-xl text-tinta focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva focus-visible:ring-offset-2 focus-visible:ring-offset-hueso [&::-webkit-details-marker]:hidden">
                <span>Historia del lote</span>
                <span
                  aria-hidden="true"
                  className="font-label text-lg text-oliva transition-transform group-open:rotate-45"
                >
                  +
                </span>
              </summary>
              <div className="mt-4 space-y-3">
                {storyParagraphs.map((paragraph, index) => (
                  <p
                    key={index}
                    className="font-body text-sm leading-[1.8] text-tinta/85 sm:text-[0.95rem]"
                  >
                    {paragraph}
                  </p>
                ))}
              </div>
            </details>

            <details className="group border-b border-arena/80 py-5">
              <summary className="flex cursor-pointer list-none items-center justify-between gap-4 font-display text-xl text-tinta focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva focus-visible:ring-offset-2 focus-visible:ring-offset-hueso [&::-webkit-details-marker]:hidden">
                <span>Método sugerido</span>
                <span
                  aria-hidden="true"
                  className="font-label text-lg text-oliva transition-transform group-open:rotate-45"
                >
                  +
                </span>
              </summary>
              <div className="mt-4">
                <p className="font-label text-[0.68rem] uppercase tracking-[0.18em] text-oliva">
                  {methodGuide.title}
                </p>
                <p className="mt-2 font-body text-sm leading-[1.8] text-tinta/85">
                  {methodGuide.description}
                </p>
                <p className="mt-3 inline-block border border-arena bg-paper/70 px-3 py-2 font-label text-[0.68rem] uppercase tracking-[0.12em] text-cafe">
                  {methodGuide.recipe}
                </p>
              </div>
            </details>
          </div>
        </>
      )}
    </div>
  );
}
