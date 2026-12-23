import type { ReactNode } from 'react';

import { requireServerPermission } from '@/lib/auth/server-auth';
import { WEB_HISTORIAS_ROUTE } from '@/lib/routes';

export default async function WebHistoriasLayout({ children }: { children: ReactNode }) {
  await requireServerPermission('Web.Historias', 'Ver', {
    returnUrl: WEB_HISTORIAS_ROUTE,
  });

  return children;
}
