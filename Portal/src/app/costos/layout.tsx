import type { ReactNode } from 'react';
import { redirect } from 'next/navigation';

import { createPermissionSet } from '@/lib/auth/permissions';
import { getRouteAccess, hasRoutePermission } from '@/lib/auth/route-access';
import { requireServerSession } from '@/lib/auth/server-auth';
import { COSTOS_LOTE_ROUTE, COSTOS_ROUTE, FORBIDDEN_ROUTE } from '@/lib/routes';

export default async function CostosLayout({ children }: { children: ReactNode }) {
  const session = await requireServerSession(COSTOS_ROUTE);
  const permissionSet = createPermissionSet(session.user.permissions);

  const canAccessModule = [COSTOS_ROUTE, COSTOS_LOTE_ROUTE].some((route) =>
    hasRoutePermission(permissionSet, getRouteAccess(route)),
  );

  if (!canAccessModule) {
    redirect(FORBIDDEN_ROUTE);
  }

  return children;
}
