import { buildPermission, createPermissionSet, hasPermission } from '@/lib/auth/permissions';
import {
  COMPRAS_CAFE_ROUTE,
  COSTOS_LOTE_ROUTE,
  COSTOS_ROUTE,
  INVENTARIO_CAFE_ROUTE,
  isPublicRoute,
  normalizePathname,
  VENTAS_ROUTE,
  WEB_AJUSTES_ROUTE,
  WEB_HISTORIAS_ROUTE,
  WEB_PEDIDOS_ROUTE,
  WEB_PRODUCTOS_ROUTE,
} from '@/lib/routes';

export type RouteAccess =
  | { access: 'public' }
  | { access: 'protected'; permission?: string; permissions?: string[] };

type PermissionRoute = {
  path: string;
  permission: string;
  permissions?: string[];
};

/**
 * Rutas de página que además de requerir sesión exigen un permiso concreto.
 * El backend vuelve a validar el permiso en cada operación: esto solo evita
 * renderizar pantallas que el usuario no puede usar.
 */
export const PERMISSION_ROUTES: readonly PermissionRoute[] = [
  {
    path: '/administracion/usuarios',
    permission: buildPermission('Administracion.Usuarios', 'Ver'),
  },
  {
    path: '/administracion/roles',
    permission: buildPermission('Administracion.Roles', 'Ver'),
  },
  {
    path: INVENTARIO_CAFE_ROUTE,
    permission: buildPermission('Inventario.Lotes', 'Ver'),
    permissions: [
      buildPermission('Inventario.Lotes', 'Ver'),
      buildPermission('Inventario.Presentaciones', 'Ver'),
      buildPermission('Inventario.TiposCafe', 'Ver'),
    ],
  },
  {
    path: COMPRAS_CAFE_ROUTE,
    permission: buildPermission('Compras.Compras', 'Ver'),
    permissions: [
      buildPermission('Compras.Compras', 'Ver'),
      buildPermission('Compras.Inventario', 'Ver'),
      buildPermission('Compras.Caficultores', 'Ver'),
      buildPermission('Compras.Tipos', 'Ver'),
      buildPermission('Compras.Variedades', 'Ver'),
    ],
  },
  {
    path: COSTOS_LOTE_ROUTE,
    permission: buildPermission('Costos.Lotes', 'Ver'),
    permissions: [
      buildPermission('Costos.Lotes', 'Ver'),
      buildPermission('Costos.Rentabilidad', 'Ver'),
    ],
  },
  {
    path: COSTOS_ROUTE,
    permission: buildPermission('Costos.Rentabilidad', 'Ver'),
    permissions: [
      buildPermission('Costos.Rentabilidad', 'Ver'),
      buildPermission('Ventas.Vendedores', 'Ver'),
      buildPermission('Ventas.Comisiones', 'Ver'),
    ],
  },
  {
    path: VENTAS_ROUTE,
    permission: buildPermission('Ventas.Ventas', 'Ver'),
    permissions: [
      buildPermission('Ventas.Ventas', 'Ver'),
      buildPermission('Ventas.Precios', 'Ver'),
      buildPermission('Ventas.Clientes', 'Ver'),
    ],
  },
  {
    path: WEB_PRODUCTOS_ROUTE,
    permission: buildPermission('Web.Productos', 'Ver'),
  },
  {
    path: WEB_HISTORIAS_ROUTE,
    permission: buildPermission('Web.Historias', 'Ver'),
  },
  {
    path: WEB_PEDIDOS_ROUTE,
    permission: buildPermission('Web.Pedidos', 'Ver'),
  },
  {
    path: WEB_AJUSTES_ROUTE,
    permission: buildPermission('Web.Ajustes', 'Ver'),
  },
];

function matchesRoute(pathname: string, route: string): boolean {
  return pathname === route || pathname.startsWith(`${route}/`);
}

/**
 * Política de acceso del servidor (deny-by-default):
 * - login y registro son públicos
 * - el resto de páginas requiere sesión
 * - las pantallas de administración requieren además el permiso de lectura
 */
export function getRouteAccess(pathname: string | null | undefined): RouteAccess {
  const normalized = normalizePathname(pathname);

  if (isPublicRoute(normalized)) {
    return { access: 'public' };
  }

  const permissionRoute = PERMISSION_ROUTES.find((route) => matchesRoute(normalized, route.path));
  if (permissionRoute) {
    return permissionRoute.permissions
      ? {
          access: 'protected',
          permission: permissionRoute.permission,
          permissions: permissionRoute.permissions,
        }
      : { access: 'protected', permission: permissionRoute.permission };
  }

  return { access: 'protected' };
}

export function hasRoutePermission(
  permissionSet: ReadonlySet<string>,
  access: RouteAccess,
): boolean {
  if (access.access === 'public') return true;
  if (access.permissions && access.permissions.length > 0) {
    return access.permissions.some((permission) => hasPermission(permissionSet, permission));
  }
  if (!access.permission) return true;

  return hasPermission(permissionSet, access.permission);
}

export function canAccessRoute(
  permissions: readonly string[] | null | undefined,
  pathname: string,
): boolean {
  return hasRoutePermission(createPermissionSet(permissions), getRouteAccess(pathname));
}
