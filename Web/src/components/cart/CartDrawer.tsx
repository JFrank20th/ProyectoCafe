'use client';

import { usePathname } from 'next/navigation';
import { useEffect, useRef } from 'react';
import { AnimatePresence, motion, useReducedMotion } from 'motion/react';

import { Button } from '@/components/ui/Button';

import { CartLineList } from './CartLineList';
import { useCart } from './CartProvider';
import { CartSummary } from './CartSummary';

const FOCUSABLE_SELECTOR = [
  'a[href]',
  'button:not([disabled])',
  'input:not([disabled])',
  'select:not([disabled])',
  'textarea:not([disabled])',
  '[tabindex]:not([tabindex="-1"])',
].join(',');

export function CartDrawer() {
  const pathname = usePathname();
  const { isOpen, closeCart, lines, notice } = useCart();
  const reduceMotion = useReducedMotion();
  const dialogRef = useRef<HTMLElement>(null);
  const closeRef = useRef<HTMLButtonElement>(null);
  const previousFocusRef = useRef<HTMLElement | null>(null);

  useEffect(() => {
    closeCart();
  }, [pathname, closeCart]);

  useEffect(() => {
    if (!isOpen) {
      return;
    }

    previousFocusRef.current =
      document.activeElement instanceof HTMLElement ? document.activeElement : null;

    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';

    const focusTimer = window.setTimeout(() => {
      closeRef.current?.focus();
    }, 0);

    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        event.preventDefault();
        closeCart();
        return;
      }

      if (event.key !== 'Tab') {
        return;
      }

      const dialog = dialogRef.current;
      if (!dialog) {
        return;
      }

      const focusable = Array.from(
        dialog.querySelectorAll<HTMLElement>(FOCUSABLE_SELECTOR),
      ).filter((element) => element.tabIndex !== -1);

      if (focusable.length === 0) {
        event.preventDefault();
        dialog.focus();
        return;
      }

      const first = focusable[0];
      const last = focusable[focusable.length - 1];
      const active = document.activeElement;

      if (!dialog.contains(active)) {
        event.preventDefault();
        (event.shiftKey ? last : first).focus();
        return;
      }

      if (event.shiftKey && active === first) {
        event.preventDefault();
        last.focus();
      } else if (!event.shiftKey && active === last) {
        event.preventDefault();
        first.focus();
      }
    };

    document.addEventListener('keydown', handleKeyDown);

    return () => {
      window.clearTimeout(focusTimer);
      document.removeEventListener('keydown', handleKeyDown);
      document.body.style.overflow = previousOverflow;
      const previous = previousFocusRef.current;
      previousFocusRef.current = null;
      if (previous && document.contains(previous)) {
        previous.focus();
      }
    };
  }, [isOpen, closeCart]);

  return (
    <AnimatePresence>
      {isOpen ? (
        <motion.div
          key="cart-drawer"
          className="fixed inset-0 z-[80] flex justify-end"
          role="presentation"
        >
          <motion.div
            aria-hidden="true"
            onClick={closeCart}
            className="absolute inset-0 bg-cafe/40"
            style={{ backgroundColor: 'rgba(83, 60, 47, 0.4)' }}
            initial={reduceMotion ? false : { opacity: 0 }}
            animate={{ opacity: 1 }}
            exit={reduceMotion ? undefined : { opacity: 0 }}
            transition={{ duration: reduceMotion ? 0 : 0.22 }}
          />

          <motion.aside
            ref={dialogRef}
            id="cart-drawer"
            role="dialog"
            aria-modal="true"
            aria-labelledby="cart-drawer-title"
            aria-describedby="cart-drawer-desc"
            tabIndex={-1}
            className="relative flex h-full w-full max-w-[420px] flex-col bg-paper text-tinta shadow-2xl outline-none"
            initial={reduceMotion ? false : { opacity: 0, x: 32 }}
            animate={{ opacity: 1, x: 0 }}
            exit={reduceMotion ? undefined : { opacity: 0, x: 32 }}
            transition={
              reduceMotion
                ? { duration: 0 }
                : { duration: 0.32, ease: [0.22, 1, 0.36, 1] }
            }
          >
        <p id="cart-drawer-desc" className="sr-only">
          Revisa los productos de tu selección, ajusta cantidades, revisa el subtotal y finaliza
          tu pedido.
        </p>

        <div className="flex items-center justify-between gap-4 border-b border-arena/80 px-5 py-4 sm:px-6">
          <div>
            <p className="font-label text-[0.64rem] uppercase tracking-[0.2em] text-oliva">
              Carrito
            </p>
            <h2
              id="cart-drawer-title"
              className="mt-1 font-display text-2xl font-semibold leading-tight text-tinta"
            >
              Tu selección
            </h2>
          </div>
          <button
            ref={closeRef}
            type="button"
            onClick={closeCart}
            aria-label="Cerrar carrito"
            className="inline-flex h-11 w-11 shrink-0 items-center justify-center rounded-sm border border-arena text-tinta transition-colors hover:border-oliva hover:bg-hueso focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva focus-visible:ring-offset-2 focus-visible:ring-offset-paper"
          >
            <svg
              aria-hidden="true"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="1.6"
              className="h-5 w-5"
              strokeLinecap="round"
            >
              <path d="M6 6l12 12M18 6 6 18" />
            </svg>
          </button>
        </div>

        {notice ? (
          <p
            role="status"
            aria-live="polite"
            className="border-b border-arena/80 bg-hueso/70 px-5 py-3 font-body text-xs leading-relaxed text-cafe sm:px-6"
          >
            {notice}
          </p>
        ) : null}

        {lines.length === 0 ? (
          <div className="flex flex-1 flex-col items-start justify-center gap-4 px-5 py-10 sm:px-6">
            <p className="font-display text-2xl font-semibold leading-tight text-tinta">
              Tu selección está vacía
            </p>
            <p className="max-w-sm font-body text-sm leading-relaxed text-tinta/75">
              Explora el catálogo de microlotes y agrega tu próxima taza para verla aquí.
            </p>
            <Button type="button" variant="outline" onClick={closeCart}>
              Seguir explorando
            </Button>
          </div>
        ) : (
          <>
            <div className="flex-1 overflow-y-auto px-5 py-5 sm:px-6">
              <CartLineList />
            </div>
            <div className="border-t border-arena/80 bg-paper px-5 py-5 sm:px-6">
              <CartSummary mode="drawer" />
            </div>
          </>
        )}
          </motion.aside>
        </motion.div>
      ) : null}
    </AnimatePresence>
  );
}
