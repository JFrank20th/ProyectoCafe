import type { ReactNode } from 'react';

import { requireServerPermission } from '@/lib/auth/server-auth';
import { WEB_PRODUCTOS_ROUTE } from '@/lib/routes';

export default async function WebProductosLayout({ children }: { children: ReactNode }) {
  await requireServerPermission('Web.Productos', 'Ver', {
    returnUrl: WEB_PRODUCTOS_ROUTE,
  });

  return children;
}
