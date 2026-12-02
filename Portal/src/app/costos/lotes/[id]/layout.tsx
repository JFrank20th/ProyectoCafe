import type { ReactNode } from 'react';
import { redirect } from 'next/navigation';

import { createPermissionSet } from '@/lib/auth/permissions';
import { getRouteAccess, hasRoutePermission } from '@/lib/auth/route-access';
import { requireServerSession } from '@/lib/auth/server-auth';
import { COSTOS_LOTE_ROUTE, FORBIDDEN_ROUTE } from '@/lib/routes';

export default async function CostosLoteLayout({ children }: { children: ReactNode }) {
  const session = await requireServerSession(COSTOS_LOTE_ROUTE);
  const permissionSet = createPermissionSet(session.user.permissions);

  if (!hasRoutePermission(permissionSet, getRouteAccess(COSTOS_LOTE_ROUTE))) {
    redirect(FORBIDDEN_ROUTE);
  }

  return children;
}
