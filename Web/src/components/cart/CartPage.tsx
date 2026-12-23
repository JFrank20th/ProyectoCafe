'use client';

import Link from 'next/link';

import { Card } from '@/components/ui/Card';
import { Container } from '@/components/ui/Container';
import { EmptyState } from '@/components/ui/EmptyState';
import { ButtonLink } from '@/components/ui/Button';
import { Body, Heading, Overline } from '@/components/ui/typography';

import { CartLineList } from './CartLineList';
import { useCart } from './CartProvider';
import { CartSummary } from './CartSummary';

export function CartPage() {
  const { lines, hydrated, count } = useCart();

  return (
    <main id="contenido" className="bg-hueso pb-16 pt-[6.5rem] sm:pb-24 sm:pt-[8rem]">
      <Container>
        <nav aria-label="Ruta de navegación">
          <ol className="flex flex-wrap items-center gap-x-2 gap-y-1 font-label text-[0.68rem] uppercase tracking-[0.16em] text-[#6A5B4F]">
            <li>
              <Link
                href="/"
                className="rounded-sm underline decoration-arena underline-offset-4 transition-colors hover:text-oliva focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva"
              >
                Inicio
              </Link>
            </li>
            <li aria-hidden="true">/</li>
            <li>
              <Link
                href="/tienda"
                className="rounded-sm underline decoration-arena underline-offset-4 transition-colors hover:text-oliva focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva"
              >
                Tienda
              </Link>
            </li>
            <li aria-hidden="true">/</li>
            <li aria-current="page" className="text-oliva">
              Carrito
            </li>
          </ol>
        </nav>

        <div className="mt-7">
          <Overline>Carrito</Overline>
          <Heading as="h1" size="lg" className="mt-2">
            Tu selección
          </Heading>
          <Body tone="muted" className="mt-3 max-w-xl">
            Revisa tus microlotes, ajusta cantidades y continúa cuando todo esté como lo quieres.
          </Body>
        </div>

        {!hydrated ? (
          <p
            role="status"
            className="mt-10 border border-dashed border-arena bg-paper/70 p-8 font-body text-sm text-tinta/75"
          >
            Cargando tu selección…
          </p>
        ) : lines.length === 0 ? (
          <EmptyState
            className="mt-10"
            title="Tu selección está vacía"
            description="Explora el catálogo de microlotes y agrega tu próxima taza para verla aquí."
            action={
              <ButtonLink href="/tienda" variant="primary">
                Seguir explorando
              </ButtonLink>
            }
          />
        ) : (
          <div className="mt-9 grid gap-8 lg:grid-cols-[minmax(0,1fr)_360px] lg:items-start lg:gap-12">
            <section
              aria-labelledby="cart-items-title"
              className="border border-arena/70 bg-paper px-5 py-6 sm:px-6"
            >
              <div className="flex items-baseline justify-between gap-4 border-b border-arena/70 pb-4">
                <h2
                  id="cart-items-title"
                  className="font-display text-2xl font-semibold text-tinta"
                >
                  Productos
                </h2>
                <p className="font-label text-[0.64rem] uppercase tracking-[0.16em] text-[#6A5B4F]">
                  {count} {count === 1 ? 'unidad disponible' : 'unidades disponibles'}
                </p>
              </div>
              <CartLineList className="mt-1" />
            </section>

            <aside aria-labelledby="cart-summary-title" className="lg:sticky lg:top-[6.5rem]">
              <Card className="p-5 sm:p-6">
                <h2
                  id="cart-summary-title"
                  className="font-display text-xl font-semibold text-tinta"
                >
                  Resumen
                </h2>
                <div className="mt-4">
                  <CartSummary mode="page" />
                </div>
              </Card>
            </aside>
          </div>
        )}
      </Container>
    </main>
  );
}
