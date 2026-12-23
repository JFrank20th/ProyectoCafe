import type { Metadata } from 'next';
import { notFound } from 'next/navigation';

import { OrderTracker } from '@/components/orders/OrderTracker';
import { getSite } from '@/lib/api/client';
import { isValidOrderCode, normalizeOrderCode } from '@/lib/orders';
import { buildPageMetadata } from '@/lib/seo';

export const dynamic = 'force-dynamic';

type OrderPageProps = {
  params: Promise<{ code: string }>;
};

export async function generateMetadata({ params }: OrderPageProps): Promise<Metadata> {
  const { code } = await params;
  const normalized = normalizeOrderCode(code);
  const base = buildPageMetadata({
    title: `Pedido ${normalized}`,
    description:
      'Consulta el estado de tu pedido en Grieta Café con tu código y token privado de seguimiento.',
    path: `/pedido/${encodeURIComponent(normalized)}`,
  });

  return {
    ...base,
    robots: { index: false, follow: false },
    referrer: 'no-referrer',
  };
}

export default async function OrderPage({ params }: OrderPageProps) {
  const { code } = await params;
  const normalized = normalizeOrderCode(code);
  if (!isValidOrderCode(normalized)) {
    notFound();
  }

  const site = await getSite();
  return <OrderTracker code={normalized} whatsApp={site.whatsApp} />;
}
