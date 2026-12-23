import type { Metadata } from 'next';

import { CheckoutForm } from '@/components/checkout/CheckoutForm';
import { getSite } from '@/lib/api/client';
import { buildPageMetadata } from '@/lib/seo';

export const dynamic = 'force-dynamic';

export const metadata: Metadata = {
  ...buildPageMetadata({
    title: 'Checkout',
    description:
      'Confirma tu pedido de café de origen Grieta: datos de contacto, entrega, método de pago y resumen en pesos colombianos.',
    path: '/checkout',
  }),
  robots: {
    index: false,
    follow: false,
  },
  referrer: 'no-referrer',
};

export default async function CheckoutPage() {
  const site = await getSite();
  return <CheckoutForm site={site} />;
}
