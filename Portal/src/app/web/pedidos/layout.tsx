import type { ReactNode } from 'react';

import { requireServerPermission } from '@/lib/auth/server-auth';
import { WEB_PEDIDOS_ROUTE } from '@/lib/routes';

export default async function WebPedidosLayout({ children }: { children: ReactNode }) {
  await requireServerPermission('Web.Pedidos', 'Ver', {
    returnUrl: WEB_PEDIDOS_ROUTE,
  });

  return children;
}
