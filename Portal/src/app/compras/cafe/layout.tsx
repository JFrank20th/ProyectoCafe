import type { ReactNode } from 'react';

import { requireServerSession } from '@/lib/auth/server-auth';
import { COMPRAS_CAFE_ROUTE } from '@/lib/routes';

export default async function ComprasCafeLayout({ children }: { children: ReactNode }) {
  // El middleware valida que el usuario tenga al menos un permiso Ver del
  // módulo; aquí solo se exige la sesión para no bloquear catálogos parciales.
  await requireServerSession(COMPRAS_CAFE_ROUTE);

  return children;
}
