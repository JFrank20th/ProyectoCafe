'use client';

import { Button, ButtonLink } from '@/components/ui/Button';
import { formatCop } from '@/lib/format';

import { useCart } from './CartProvider';

type CartSummaryProps = {
  mode: 'drawer' | 'page';
};

export function CartSummary({ mode }: CartSummaryProps) {
  const { subtotal, hayNoDisponibles, canCheckout, closeCart } = useCart();

  return (
    <div className="space-y-4">
      <dl className="space-y-2 font-body text-sm">
        <div className="flex items-baseline justify-between gap-4">
          <dt className="text-[#6A5B4F]">Subtotal</dt>
          <dd aria-live="polite" className="font-display text-xl font-semibold text-tinta">
            {formatCop(subtotal)}
          </dd>
        </div>
        <div className="flex items-baseline justify-between gap-4">
          <dt className="text-[#6A5B4F]">Envío</dt>
          <dd className="text-tinta/80">se calcula</dd>
        </div>
      </dl>

      {hayNoDisponibles ? (
        <p
          role="status"
          className="border border-arena bg-hueso/70 p-3 font-body text-xs leading-relaxed text-cafe"
        >
          Hay artículos no disponibles en tu selección. Elimínalos para poder finalizar el pedido.
        </p>
      ) : null}

      {canCheckout ? (
        <ButtonLink href="/checkout" variant="primary" className="w-full" withArrow>
          Finalizar pedido
        </ButtonLink>
      ) : (
        <Button
          type="button"
          variant="primary"
          className="w-full"
          disabled
          aria-disabled="true"
          withArrow
        >
          Finalizar pedido
        </Button>
      )}

      {mode === 'drawer' ? (
        <Button type="button" variant="ghost" className="w-full" onClick={closeCart}>
          Seguir explorando
        </Button>
      ) : (
        <ButtonLink href="/tienda" variant="ghost" className="w-full" withArrow={false}>
          Seguir explorando
        </ButtonLink>
      )}
    </div>
  );
}
