import type { ReactNode } from 'react';

import { requireServerPermission } from '@/lib/auth/server-auth';
import { WEB_AJUSTES_ROUTE } from '@/lib/routes';

export default async function WebAjustesLayout({ children }: { children: ReactNode }) {
  await requireServerPermission('Web.Ajustes', 'Ver', {
    returnUrl: WEB_AJUSTES_ROUTE,
  });

  return children;
}
