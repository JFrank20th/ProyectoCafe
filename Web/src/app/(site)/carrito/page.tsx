import type { Metadata } from 'next';

import { CartPage } from '@/components/cart/CartPage';
import { buildPageMetadata } from '@/lib/seo';

export const metadata: Metadata = buildPageMetadata({
  title: 'Tu carrito',
  description:
    'Revisa los microlotes de Grieta Café en tu selección, ajusta cantidades, consulta el subtotal y finaliza tu pedido.',
  path: '/carrito',
});

export default function CarritoPage() {
  return <CartPage />;
}
