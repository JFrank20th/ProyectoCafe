import type { UsuarioEstado } from '@/lib/admin/users';

export type AccessReviewSummary = {
  usuariosActivos: number;
  rolesActivos: number;
  usuariosSinRolActivo: number;
  rolesSinUsuariosActivos: number;
  usuariosConAjustes: number;
  rolesPredefinidos: number;
};

export type AccessReviewUser = {
  usuarioId: number;
  email: string;
  name: string;
  estado: UsuarioEstado;
};

export type AccessReviewRole = {
  rolId: number;
  nombre: string;
  esPredefinido: boolean;
};

export type AccessReviewNewPermission = {
  modulo: string;
  accion: string;
  detectadoEn: string;
};

export type AccessReviewChange = {
  actorEmail?: string | null;
  actorNombre?: string | null;
  accion: string;
  entidad: string;
  entidadId?: string | null;
  resumen: string;
  creadoEn: string;
};

export type AccessReviewResponse = {
  resumen: AccessReviewSummary;
  usuariosSinRol: AccessReviewUser[];
  rolesSinUsuarios: AccessReviewRole[];
  permisosNuevos: AccessReviewNewPermission[];
  cambiosRecientes: AccessReviewChange[];
};

export type NewPermissionsGroup = {
  modulo: string;
  permisos: AccessReviewNewPermission[];
};

const EMPTY_SUMMARY: AccessReviewSummary = {
  usuariosActivos: 0,
  rolesActivos: 0,
  usuariosSinRolActivo: 0,
  rolesSinUsuariosActivos: 0,
  usuariosConAjustes: 0,
  rolesPredefinidos: 0,
};

function toCount(value: unknown): number {
  const count = Number(value);
  return Number.isFinite(count) && count > 0 ? Math.trunc(count) : 0;
}

function asArray<T>(value: T[] | null | undefined): T[] {
  return Array.isArray(value) ? value : [];
}

/**
 * Normaliza la respuesta de revisión para que la pantalla tolere campos
 * opcionales o listas ausentes sin romper el renderizado.
 */
export function normalizeAccessReview(
  input: Partial<AccessReviewResponse> | null | undefined,
): AccessReviewResponse {
  const summary = input?.resumen;

  return {
    resumen: {
      usuariosActivos: toCount(summary?.usuariosActivos),
      rolesActivos: toCount(summary?.rolesActivos),
      usuariosSinRolActivo: toCount(summary?.usuariosSinRolActivo),
      rolesSinUsuariosActivos: toCount(summary?.rolesSinUsuariosActivos),
      usuariosConAjustes: toCount(summary?.usuariosConAjustes),
      rolesPredefinidos: toCount(summary?.rolesPredefinidos),
    },
    usuariosSinRol: asArray(input?.usuariosSinRol).filter(Boolean),
    rolesSinUsuarios: asArray(input?.rolesSinUsuarios).filter(Boolean),
    permisosNuevos: asArray(input?.permisosNuevos).filter(Boolean),
    cambiosRecientes: asArray(input?.cambiosRecientes).filter(Boolean),
  };
}

export function emptyAccessReview(): AccessReviewResponse {
  return {
    resumen: { ...EMPTY_SUMMARY },
    usuariosSinRol: [],
    rolesSinUsuarios: [],
    permisosNuevos: [],
    cambiosRecientes: [],
  };
}

export function formatReviewActor(
  change: Pick<AccessReviewChange, 'actorNombre' | 'actorEmail'>,
): string | null {
  const nombre = (change.actorNombre ?? '').trim();
  const email = (change.actorEmail ?? '').trim();

  if (nombre && email) {
    return nombre.toLowerCase() === email.toLowerCase() ? nombre : `${nombre} (${email})`;
  }
  if (nombre) return nombre;
  if (email) return email;
  return null;
}

export function groupNewPermissionsByModule(
  permissions: readonly AccessReviewNewPermission[] | null | undefined,
): NewPermissionsGroup[] {
  const groups = new Map<string, { modulo: string; permisos: AccessReviewNewPermission[] }>();

  for (const permission of permissions ?? []) {
    const modulo = (permission?.modulo ?? '').trim();
    const accion = (permission?.accion ?? '').trim();
    if (!modulo || !accion) continue;

    const key = modulo.toLowerCase();
    const group = groups.get(key) ?? { modulo, permisos: [] };
    if (!group.permisos.some((item) => item.accion.toLowerCase() === accion.toLowerCase())) {
      group.permisos.push({ ...permission, modulo, accion });
    }
    groups.set(key, group);
  }

  return Array.from(groups.values())
    .sort((left, right) => left.modulo.localeCompare(right.modulo))
    .map((group) => ({
      ...group,
      permisos: [...group.permisos].sort((left, right) =>
        left.accion.localeCompare(right.accion),
      ),
    }));
}
