import { normalizeRoleName, normalizeRoleNames } from '@/lib/auth/roles';
import {
  normalizePermissionKey,
  toPermissionMap,
  type PermissionCatalogItem,
  type PermissionCellState,
  type PermissionDto,
  type PermissionSelection,
} from '@/lib/admin/roles';

export const USER_EMAIL_MAX_LENGTH = 100;
export const USER_NAME_MAX_LENGTH = 150;

export type UserAccessRoleOption = {
  rolId: number;
  nombre: string;
  descripcion?: string | null;
  esPredefinido: boolean;
  permisos?: PermissionDto[] | null;
};

export type UserAccessOptions = {
  roles: UserAccessRoleOption[];
  catalogo: PermissionCatalogItem[];
};

export type UserPermissionException = {
  modulo: string;
  accion: string;
  permitido: boolean;
};

export type UserAccessDto = {
  usuarioId: number;
  roles: string[];
  excepciones: UserPermissionException[];
  permisosHeredados?: PermissionDto[];
  permisosConcedidos?: PermissionDto[];
  permisosRevocados?: PermissionDto[];
  permisosEfectivos?: PermissionDto[];
};

export type CreateUserInvitationResponse = {
  invitacionId: number;
  email: string;
  expiraEn: string;
  token: string;
};

export type UpdateUserAccessPayload = {
  roles: string[];
  excepciones: UserPermissionException[];
};

export type CreateUserInvitationPayload = UpdateUserAccessPayload & {
  email: string;
  name: string;
};

function normalizedPermissionList(permisos: readonly PermissionDto[] | null | undefined): PermissionDto[] {
  return Object.values(toPermissionMap(permisos ?? []));
}

export function normalizeAccessOptions(
  options: UserAccessOptions | null | undefined,
): UserAccessOptions {
  const seenRoles = new Set<string>();
  const roles: UserAccessRoleOption[] = [];

  for (const role of options?.roles ?? []) {
    const nombre = (role?.nombre ?? '').trim();
    if (!nombre) continue;

    const key = normalizeRoleName(nombre);
    if (seenRoles.has(key)) continue;
    seenRoles.add(key);

    const descripcion = (role.descripcion ?? '').trim();
    roles.push({
      rolId: role.rolId,
      nombre,
      descripcion: descripcion ? descripcion : null,
      esPredefinido: Boolean(role.esPredefinido),
      permisos: normalizedPermissionList(role.permisos),
    });
  }

  const seenModules = new Set<string>();
  const catalogo: PermissionCatalogItem[] = [];

  for (const item of options?.catalogo ?? []) {
    const modulo = (item?.modulo ?? '').trim();
    if (!modulo) continue;

    const key = modulo.toLowerCase();
    if (seenModules.has(key)) continue;
    seenModules.add(key);

    const acciones: string[] = [];
    const seenActions = new Set<string>();
    for (const rawAction of item.acciones ?? []) {
      const accion = (rawAction ?? '').trim();
      if (!accion) continue;
      const actionKey = accion.toLowerCase();
      if (seenActions.has(actionKey)) continue;
      seenActions.add(actionKey);
      acciones.push(accion);
    }

    if (acciones.length > 0) {
      catalogo.push({ modulo, acciones });
    }
  }

  return { roles, catalogo };
}

export function buildInheritedPermissions(
  roles: readonly UserAccessRoleOption[] | null | undefined,
  selectedRoleNames: readonly string[] | null | undefined,
): PermissionSelection {
  const selectedKeys = new Set(
    normalizeRoleNames(selectedRoleNames).map((name) => normalizeRoleName(name)),
  );
  if (selectedKeys.size === 0) return {};

  const inherited: PermissionSelection = {};
  const seenRoleKeys = new Set<string>();

  for (const role of roles ?? []) {
    const name = (role?.nombre ?? '').trim();
    if (!name) continue;

    const roleKey = normalizeRoleName(name);
    if (!selectedKeys.has(roleKey) || seenRoleKeys.has(roleKey)) continue;
    seenRoleKeys.add(roleKey);

    for (const [key, permission] of Object.entries(toPermissionMap(role.permisos ?? []))) {
      if (!inherited[key]) {
        inherited[key] = permission;
      }
    }
  }

  return inherited;
}

export function normalizePermissionExceptions(
  exceptions: readonly UserPermissionException[] | null | undefined,
): UserPermissionException[] {
  const seen = new Set<string>();
  const cleaned: UserPermissionException[] = [];

  for (const exception of exceptions ?? []) {
    const modulo = (exception?.modulo ?? '').trim();
    const accion = (exception?.accion ?? '').trim();
    if (!modulo || !accion) continue;

    const key = normalizePermissionKey(modulo, accion);
    if (seen.has(key)) continue;
    seen.add(key);

    cleaned.push({
      modulo,
      accion,
      permitido: Boolean(exception.permitido),
    });
  }

  return cleaned.sort(
    (left, right) =>
      left.modulo.localeCompare(right.modulo) || left.accion.localeCompare(right.accion),
  );
}

function collectExceptions(exceptions: readonly UserPermissionException[] | null | undefined) {
  const granted = new Map<string, UserPermissionException>();
  const revoked = new Set<string>();

  for (const exception of exceptions ?? []) {
    const modulo = (exception?.modulo ?? '').trim();
    const accion = (exception?.accion ?? '').trim();
    if (!modulo || !accion) continue;

    const key = normalizePermissionKey(modulo, accion);
    if (exception.permitido) {
      if (!granted.has(key)) {
        granted.set(key, { modulo, accion, permitido: true });
      }
    } else {
      revoked.add(key);
    }
  }

  return { granted, revoked };
}

/**
 * Aplica la regla de negocio: efectivos = (heredados ∪ concedidos) − revocados.
 * Una revocación explícita prevalece aunque exista también una concesión.
 */
export function computeEffectivePermissions(
  inherited: PermissionSelection,
  exceptions: readonly UserPermissionException[] | null | undefined,
): PermissionSelection {
  const base = toPermissionMap(Object.values(inherited ?? {}));
  const { granted, revoked } = collectExceptions(exceptions);

  const effective: PermissionSelection = {};
  for (const [key, permission] of Object.entries(base)) {
    if (!revoked.has(key)) {
      effective[key] = permission;
    }
  }

  for (const [key, permission] of granted) {
    if (revoked.has(key)) continue;
    if (!effective[key]) {
      effective[key] = { modulo: permission.modulo, accion: permission.accion };
    }
  }

  return effective;
}

/**
 * Deriva las excepciones mínimas necesarias para que los permisos efectivos
 * deseados coincidan con el estado heredado. Si ambos coinciden en una clave,
 * no se genera excepción para esa clave.
 */
export function derivePermissionExceptions(
  inherited: PermissionSelection,
  desiredEffective: PermissionSelection,
): UserPermissionException[] {
  const base = toPermissionMap(Object.values(inherited ?? {}));
  const desired = toPermissionMap(Object.values(desiredEffective ?? {}));
  const keys = new Set([...Object.keys(base), ...Object.keys(desired)]);
  const exceptions: UserPermissionException[] = [];

  for (const key of keys) {
    const inheritedPermission = base[key];
    const desiredPermission = desired[key];

    if (inheritedPermission && !desiredPermission) {
      exceptions.push({
        modulo: inheritedPermission.modulo,
        accion: inheritedPermission.accion,
        permitido: false,
      });
    } else if (!inheritedPermission && desiredPermission) {
      exceptions.push({
        modulo: desiredPermission.modulo,
        accion: desiredPermission.accion,
        permitido: true,
      });
    }
  }

  return exceptions.sort(
    (left, right) =>
      left.modulo.localeCompare(right.modulo) || left.accion.localeCompare(right.accion),
  );
}

export function derivePermissionCellStates(
  inherited: PermissionSelection,
  desiredEffective: PermissionSelection,
): Record<string, PermissionCellState> {
  const base = toPermissionMap(Object.values(inherited ?? {}));
  const desired = toPermissionMap(Object.values(desiredEffective ?? {}));
  const keys = new Set([...Object.keys(base), ...Object.keys(desired)]);
  const states: Record<string, PermissionCellState> = {};

  for (const key of keys) {
    const isInherited = Boolean(base[key]);
    const isDesired = Boolean(desired[key]);

    if (isInherited && isDesired) {
      states[key] = 'inherited';
    } else if (isInherited && !isDesired) {
      states[key] = 'revoked';
    } else if (!isInherited && isDesired) {
      states[key] = 'granted';
    }
  }

  return states;
}

export function clearAccessAdjustments(inherited: PermissionSelection): PermissionSelection {
  return toPermissionMap(Object.values(inherited ?? {}));
}

export function buildAccessPayload(
  roles: readonly string[] | null | undefined,
  inherited: PermissionSelection,
  desiredEffective: PermissionSelection,
): UpdateUserAccessPayload {
  return {
    roles: normalizeRoleNames(roles),
    excepciones: derivePermissionExceptions(inherited, desiredEffective),
  };
}

export function buildInvitationPayload(input: {
  email: string;
  name: string;
  roles: readonly string[] | null | undefined;
  inherited: PermissionSelection;
  desiredEffective: PermissionSelection;
}): CreateUserInvitationPayload {
  return {
    email: (input.email ?? '').trim().toLowerCase(),
    name: (input.name ?? '').trim(),
    roles: normalizeRoleNames(input.roles),
    excepciones: derivePermissionExceptions(input.inherited, input.desiredEffective),
  };
}
