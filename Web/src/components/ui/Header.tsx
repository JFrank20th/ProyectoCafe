'use client';

import Link from 'next/link';
import { usePathname } from 'next/navigation';
import { useEffect, useRef, useState } from 'react';
import { AnimatePresence, motion, useReducedMotion } from 'motion/react';

import { useCart } from '@/components/cart/CartProvider';
import { cn } from '@/lib/cn';
import { Container } from './Container';
import { Logo } from './Logo';

const NAV_ITEMS = [
  { href: '/origen', label: 'Origen' },
  { href: '/historias', label: 'Historias' },
  { href: '/tienda', label: 'Tienda' },
] as const;

function CartIcon({ className }: { className?: string }) {
  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.6"
      className={cn('h-5 w-5', className)}
      strokeLinecap="round"
      strokeLinejoin="round"
    >
      <path d="M6 8h12l-1 12H7L6 8Z" />
      <path d="M9 8V6.5a3 3 0 0 1 6 0V8" />
    </svg>
  );
}

function MenuIcon({ open }: { open: boolean }) {
  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.6"
      className="h-6 w-6"
      strokeLinecap="round"
    >
      {open ? (
        <>
          <path d="M6 6l12 12" />
          <path d="M18 6 6 18" />
        </>
      ) : (
        <>
          <path d="M4 7h16" />
          <path d="M4 12h16" />
          <path d="M4 17h16" />
        </>
      )}
    </svg>
  );
}

export function Header() {
  const pathname = usePathname();
  const { openCart, count, isOpen: cartOpen } = useCart();
  const reduceMotion = useReducedMotion();
  const [open, setOpen] = useState(false);
  const toggleRef = useRef<HTMLButtonElement>(null);
  const panelRef = useRef<HTMLDivElement>(null);
  const isHome = pathname === '/';

  useEffect(() => {
    setOpen(false);
  }, [pathname]);

  useEffect(() => {
    if (!open) {
      return;
    }

    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        setOpen(false);
        toggleRef.current?.focus();
        return;
      }

      if (event.key !== 'Tab') {
        return;
      }

      const panel = panelRef.current;
      const toggle = toggleRef.current;
      if (!panel || !toggle) {
        return;
      }

      const focusable = [toggle, ...Array.from(panel.querySelectorAll<HTMLElement>('a, button'))];
      if (focusable.length === 0) {
        return;
      }

      const first = focusable[0];
      const last = focusable[focusable.length - 1];

      if (event.shiftKey && document.activeElement === first) {
        event.preventDefault();
        last.focus();
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault();
        first.focus();
      }
    };

    document.addEventListener('keydown', handleKeyDown);
    const firstLink = panelRef.current?.querySelector<HTMLElement>('a');
    firstLink?.focus();

    return () => document.removeEventListener('keydown', handleKeyDown);
  }, [open]);

  const isActive = (href: string) => pathname === href || pathname.startsWith(`${href}/`);
  const linkTone = isHome
    ? 'text-paper hover:text-ambar focus-visible:ring-arena'
    : 'text-tinta hover:text-cafe focus-visible:ring-oliva';

  return (
    <header
      className={cn(
        'fixed inset-x-0 top-0 z-50 transition-colors duration-300',
        isHome
          ? 'bg-gradient-to-b from-tinta/60 via-tinta/25 to-transparent'
          : 'border-b border-arena/70 bg-hueso/95 backdrop-blur-sm',
      )}
    >
      <a
        href="#contenido"
        className="sr-only focus:not-sr-only focus:absolute focus:left-4 focus:top-3 focus:z-[60] focus:rounded-sm focus:bg-paper focus:px-4 focus:py-2 focus:font-body focus:text-sm focus:text-tinta"
      >
        Saltar al contenido
      </a>
      <Container size="wide">
        <div className="flex h-[74px] items-center justify-between gap-4">
          <Logo variant={isHome ? 'blanco' : 'color'} className="shrink-0" />

          <nav aria-label="Navegación principal" className="hidden items-center gap-8 md:flex">
            {NAV_ITEMS.map((item) => (
              <Link
                key={item.href}
                href={item.href}
                aria-current={isActive(item.href) ? 'page' : undefined}
                className={cn(
                  'relative rounded-sm py-2 font-label text-[0.78rem] font-semibold uppercase tracking-[0.2em] transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-offset-2 focus-visible:ring-offset-transparent',
                  linkTone,
                  isActive(item.href) && 'after:absolute after:inset-x-0 after:-bottom-0.5 after:h-px after:bg-current',
                )}
              >
                {item.label}
              </Link>
            ))}
          </nav>

          <div className="flex items-center gap-2 sm:gap-3">
            <button
              type="button"
              onClick={openCart}
              aria-haspopup="dialog"
              aria-expanded={cartOpen}
              aria-controls="cart-drawer"
              className={cn(
                'inline-flex min-h-11 items-center gap-2 rounded-sm border px-3 py-2 font-label text-[0.74rem] font-semibold uppercase tracking-[0.16em] transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-offset-2 focus-visible:ring-offset-transparent sm:px-4',
                isHome
                  ? 'border-paper/60 text-paper hover:border-paper hover:bg-paper hover:text-cafe focus-visible:ring-arena'
                  : 'border-tinta/35 text-tinta hover:border-tinta hover:bg-tinta hover:text-hueso focus-visible:ring-oliva',
              )}
            >
              <CartIcon />
              <span aria-hidden="true" className="hidden sm:inline">
                Carrito
              </span>
              <span className="sr-only">
                {count > 0
                  ? `Carrito, ${count > 99 ? '99+' : count} ${count === 1 ? 'unidad' : 'unidades'}`
                  : 'Carrito'}
              </span>
              {count > 0 ? (
                <motion.span
                  key={count}
                  aria-hidden="true"
                  initial={reduceMotion ? false : { opacity: 0, scale: 0.7 }}
                  animate={{ opacity: 1, scale: 1 }}
                  transition={{ duration: 0.22, ease: [0.22, 1, 0.36, 1] }}
                  className="inline-flex h-5 min-w-5 items-center justify-center rounded-full bg-ambar px-1 font-label text-[0.62rem] font-bold tracking-normal text-tinta"
                >
                  {count > 99 ? '99+' : count}
                </motion.span>
              ) : null}
            </button>

            <button
              ref={toggleRef}
              type="button"
              className={cn(
                'inline-flex h-11 w-11 items-center justify-center rounded-sm border transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-offset-2 focus-visible:ring-offset-transparent md:hidden',
                isHome
                  ? 'border-paper/60 text-paper hover:bg-paper hover:text-cafe focus-visible:ring-arena'
                  : 'border-tinta/35 text-tinta hover:bg-tinta hover:text-hueso focus-visible:ring-oliva',
              )}
              aria-expanded={open}
              aria-controls="menu-movil"
              aria-label={open ? 'Cerrar menú' : 'Abrir menú'}
              onClick={() => setOpen((value) => !value)}
            >
              <MenuIcon open={open} />
            </button>
          </div>
        </div>
      </Container>

      <AnimatePresence>
        {open ? (
          <motion.div
            ref={panelRef}
            id="menu-movil"
            initial={reduceMotion ? false : { opacity: 0, y: -8 }}
            animate={{ opacity: 1, y: 0 }}
            exit={reduceMotion ? undefined : { opacity: 0, y: -8 }}
            transition={{ duration: reduceMotion ? 0 : 0.24, ease: [0.22, 1, 0.36, 1] }}
            className="fixed inset-x-0 bottom-0 top-[74px] z-40 overflow-y-auto border-t border-arena/70 bg-paper px-5 pb-10 pt-8 md:hidden"
          >
            <nav aria-label="Navegación móvil" className="flex flex-col divide-y divide-arena/70">
              {NAV_ITEMS.map((item, index) => (
                <Link
                  key={item.href}
                  href={item.href}
                  aria-current={isActive(item.href) ? 'page' : undefined}
                  onClick={() => setOpen(false)}
                  className="flex items-baseline justify-between py-5 font-display text-3xl font-semibold text-tinta focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva"
                >
                  <span>{item.label}</span>
                  <span className="font-label text-xs tracking-[0.2em] text-oliva" aria-hidden="true">
                    0{index + 1}
                  </span>
                </Link>
              ))}
            </nav>
            <div className="mt-8 border border-arena/80 bg-hueso/60 p-5">
              <p className="font-label text-[0.7rem] uppercase tracking-[0.2em] text-oliva">
                Café · Encuentro · Origen
              </p>
              <p className="mt-2 font-body text-sm leading-relaxed text-tinta/80">
                Revista de una micro-tostaduría de autor. Conoce el territorio, los procesos y los
                microlotes de temporada.
              </p>
            </div>
          </motion.div>
        ) : null}
      </AnimatePresence>
    </header>
  );
}
