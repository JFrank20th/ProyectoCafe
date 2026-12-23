import type { RolEstado, RolListItem as BaseRoleListItem } from '@/lib/admin/users';

export type PermissionDto = {
  modulo: string;
  accion: string;
};

export type PermissionCatalogItem = {
  modulo: string;
  acciones: string[];
};

export type PermissionSelection = Record<string, PermissionDto>;

/**
 * Role list item returned by the admin roles endpoint. The predefined flag and
 * active-user count were added to the backend contract, so they are optional
 * here to keep older responses/tests compatible while still being type-safe.
 */
export type RoleListItem = BaseRoleListItem & {
  esPredefinido?: boolean;
  usuariosActivosCount?: number;
  permisosCount?: number;
};

export type RoleDto = RoleListItem;

export function isPredefinedRole(role: Pick<RoleListItem, 'esPredefinido'>): boolean {
  return role.esPredefinido === true;
}

/**
 * Backend limits for role fields. Keep the UI validations aligned with
 * `AdminEndpoints` so custom role names fail locally with a clear message
 * instead of reaching the API and returning a generic validation error.
 */
export const ROLE_NAME_MAX_LENGTH = 50;
export const ROLE_DESCRIPTION_MAX_LENGTH = 250;

export type RoleValidationError = 'required' | 'maxLength';

export type RoleValidationErrors = {
  nombre?: RoleValidationError;
  descripcion?: RoleValidationError;
};

export function validateRoleInput(input: {
  nombre: string;
  descripcion: string;
}): RoleValidationErrors {
  const errors: RoleValidationErrors = {};

  const nombre = (input.nombre ?? '').trim();
  if (!nombre) {
    errors.nombre = 'required';
  } else if (nombre.length > ROLE_NAME_MAX_LENGTH) {
    errors.nombre = 'maxLength';
  }

  const descripcion = (input.descripcion ?? '').trim();
  if (descripcion.length > ROLE_DESCRIPTION_MAX_LENGTH) {
    errors.descripcion = 'maxLength';
  }

  return errors;
}

export function hasRoleValidationErrors(errors: RoleValidationErrors): boolean {
  return Boolean(errors.nombre || errors.descripcion);
}

export function normalizePermissionKey(modulo: string, accion: string): string {
  return `${modulo.trim()}:${accion.trim()}`.toLowerCase();
}

export function toPermissionMap(permissions: readonly PermissionDto[] | null | undefined): Record<string, PermissionDto> {
  const selected: Record<string, PermissionDto> = {};

  for (const permission of permissions ?? []) {
    const modulo = (permission.modulo ?? '').trim();
    const accion = (permission.accion ?? '').trim();
    if (!modulo || !accion) continue;

    const key = normalizePermissionKey(modulo, accion);
    if (!selected[key]) {
      selected[key] = { modulo, accion };
    }
  }

  return selected;
}

export function toPermissionPayload(selected: Record<string, PermissionDto>): PermissionDto[] {
  return Object.values(selected);
}

export function toggleSelectedPermission(
  selected: Record<string, PermissionDto>,
  modulo: string,
  accion: string,
  acciones?: readonly string[],
): Record<string, PermissionDto> {
  return togglePermission(selected, modulo, accion, acciones);
}

export function roleEstadoColor(estado: RolEstado): 'default' | 'success' | 'warning' | 'error' {
  switch (estado) {
    case 0:
      return 'success';
    case 1:
      return 'warning';
    default:
      return 'error';
  }
}

export function roleEstadoKind(estado: RolEstado): 'active' | 'inactive' | 'deleted' {
  switch (estado) {
    case 0:
      return 'active';
    case 1:
      return 'inactive';
    default:
      return 'deleted';
  }
}

export function buildRolePayload(input: {
  nombre: string;
  descripcion: string;
  estado: RolEstado;
}): { nombre: string; descripcion: string | null; estado: RolEstado } {
  const descripcion = input.descripcion.trim();
  return {
    nombre: input.nombre.trim(),
    descripcion: descripcion ? descripcion : null,
    estado: input.estado,
  };
}

export function isRoleVisible(role: RoleListItem): boolean {
  return role.estado !== 2;
}

export function buildDuplicateRolePayload(input: {
  nombre: string;
  descripcion: string;
}): { nombre: string; descripcion: string | null } {
  const descripcion = (input.descripcion ?? '').trim();
  return {
    nombre: (input.nombre ?? '').trim(),
    descripcion: descripcion ? descripcion : null,
  };
}

export type PermissionArea =
  | 'Administracion'
  | 'Compras'
  | 'Inventario'
  | 'Ventas'
  | 'Otros';

export const PERMISSION_AREA_ORDER: readonly PermissionArea[] = [
  'Administracion',
  'Compras',
  'Inventario',
  'Ventas',
  'Otros',
];

export const PERMISSION_AREA_LABEL_KEYS: Record<PermissionArea, string> = {
  Administracion: 'areaAdministracion',
  Compras: 'areaCompras',
  Inventario: 'areaInventario',
  Ventas: 'areaVentas',
  Otros: 'areaOtros',
};

/**
 * Groups modules into the four business areas. Costos is presented together
 * with Inventario (matching the predefined "Inventario y costos" template) and
 * any unknown/future module prefix falls back to "Otros" instead of being lost.
 */
export function getPermissionArea(modulo: string): PermissionArea {
  const prefix = (modulo ?? '').trim().split('.')[0]?.toLowerCase() ?? '';

  switch (prefix) {
    case 'administracion':
      return 'Administracion';
    case 'compras':
      return 'Compras';
    case 'inventario':
    case 'costos':
      return 'Inventario';
    case 'ventas':
      return 'Ventas';
    default:
      return 'Otros';
  }
}

export type PermissionActionGroup = 'Ver' | 'Crear' | 'Editar' | 'Eliminar' | 'Otras';

const KNOWN_ACTION_ORDER = ['ver', 'crear', 'editar', 'eliminar', 'cancelar', 'anular'] as const;

export function permissionActionGroup(accion: string): PermissionActionGroup {
  switch ((accion ?? '').trim().toLowerCase()) {
    case 'ver':
      return 'Ver';
    case 'crear':
      return 'Crear';
    case 'editar':
      return 'Editar';
    case 'eliminar':
      return 'Eliminar';
    default:
      return 'Otras';
  }
}

export function orderPermissionActions(acciones: readonly string[]): string[] {
  const unique = new Map<string, string>();

  for (const raw of acciones ?? []) {
    const accion = (raw ?? '').trim();
    if (!accion) continue;

    const key = accion.toLowerCase();
    if (!unique.has(key)) {
      unique.set(key, accion);
    }
  }

  return Array.from(unique.values()).sort((a, b) => {
    const rankA = KNOWN_ACTION_ORDER.indexOf(a.toLowerCase() as (typeof KNOWN_ACTION_ORDER)[number]);
    const rankB = KNOWN_ACTION_ORDER.indexOf(b.toLowerCase() as (typeof KNOWN_ACTION_ORDER)[number]);
    const normalizedRankA = rankA === -1 ? KNOWN_ACTION_ORDER.length : rankA;
    const normalizedRankB = rankB === -1 ? KNOWN_ACTION_ORDER.length : rankB;

    if (normalizedRankA !== normalizedRankB) {
      return normalizedRankA - normalizedRankB;
    }

    return a.localeCompare(b, undefined, { sensitivity: 'base' });
  });
}

export const PERMISSION_ACTION_LABEL_KEYS: Readonly<Record<string, string>> = {
  ver: 'actionVer',
  crear: 'actionCrear',
  editar: 'actionEditar',
  eliminar: 'actionEliminar',
  cancelar: 'actionCancelar',
  anular: 'actionAnular',
};

export const PERMISSION_MODULE_LABEL_KEYS: Readonly<Record<string, string>> = {
  'administracion.usuarios': 'moduleAdministracionUsuarios',
  'administracion.roles': 'moduleAdministracionRoles',
  'administracion.permisos': 'moduleAdministracionPermisos',
  'compras.caficultores': 'moduleComprasCaficultores',
  'compras.compras': 'moduleComprasCompras',
  'compras.inventario': 'moduleComprasInventario',
  'compras.secado': 'moduleComprasSecado',
  'compras.tipos': 'moduleComprasTipos',
  'compras.variedades': 'moduleComprasVariedades',
  'costos.lotes': 'moduleCostosLotes',
  'costos.rentabilidad': 'moduleCostosRentabilidad',
  'inventario.lotes': 'moduleInventarioLotes',
  'inventario.existencias': 'moduleInventarioExistencias',
  'inventario.movimientos': 'moduleInventarioMovimientos',
  'inventario.presentaciones': 'moduleInventarioPresentaciones',
  'inventario.tiposcafe': 'moduleInventarioTiposCafe',
  'inventario.tipostueste': 'moduleInventarioTiposTueste',
  'ventas.ventas': 'moduleVentasVentas',
  'ventas.precios': 'moduleVentasPrecios',
  'ventas.clientes': 'moduleVentasClientes',
  'ventas.vendedores': 'moduleVentasVendedores',
  'ventas.comisiones': 'moduleVentasComisiones',
  'web.productos': 'moduleWebProductos',
  'web.historias': 'moduleWebHistorias',
  'web.pedidos': 'moduleWebPedidos',
  'web.medios': 'moduleWebMedios',
  'web.ajustes': 'moduleWebAjustes',
};

export function getPermissionModuleLabelKey(modulo: string): string | undefined {
  return PERMISSION_MODULE_LABEL_KEYS[(modulo ?? '').trim().toLowerCase()];
}

export function getPermissionActionLabelKey(accion: string): string | undefined {
  return PERMISSION_ACTION_LABEL_KEYS[(accion ?? '').trim().toLowerCase()];
}

export type PermissionPreset = 'none' | 'read' | 'operate' | 'all';

export const PERMISSION_PRESET_ORDER: readonly PermissionPreset[] = [
  'none',
  'read',
  'operate',
  'all',
];

export const PERMISSION_PRESET_LABEL_KEYS: Record<PermissionPreset, string> = {
  none: 'presetNone',
  read: 'presetRead',
  operate: 'presetOperate',
  all: 'presetAll',
};

const PRESET_ACTION_NAMES: Record<'read' | 'operate', readonly string[]> = {
  read: ['ver'],
  operate: ['ver', 'crear', 'editar'],
};

function normalizeModulo(modulo: string): string {
  return (modulo ?? '').trim().toLowerCase();
}

function desiredActionsForPreset(
  acciones: readonly string[],
  preset: PermissionPreset,
): string[] {
  const ordered = orderPermissionActions(acciones);

  switch (preset) {
    case 'none':
      return [];
    case 'read':
      return ordered.filter((accion) => accion.toLowerCase() === 'ver');
    case 'operate': {
      const allowed = new Set(PRESET_ACTION_NAMES.operate);
      return ordered.filter((accion) => allowed.has(accion.toLowerCase()));
    }
    case 'all':
      return ordered;
  }
}

export function availablePermissionPresets(acciones: readonly string[]): PermissionPreset[] {
  const normalized = new Set(
    (acciones ?? []).map((accion) => (accion ?? '').trim().toLowerCase()).filter(Boolean),
  );
  const presets: PermissionPreset[] = ['none'];

  if (normalized.has('ver')) {
    presets.push('read');
  }

  if (normalized.has('ver') || normalized.has('crear') || normalized.has('editar')) {
    presets.push('operate');
  }

  if (normalized.size > 0) {
    presets.push('all');
  }

  return presets;
}

function removeModulePermissions(
  selected: PermissionSelection,
  modulo: string,
): PermissionSelection {
  const prefix = `${normalizeModulo(modulo)}:`;
  const next: PermissionSelection = {};

  for (const [key, permission] of Object.entries(selected)) {
    if (key.startsWith(prefix)) continue;
    if (normalizeModulo(permission.modulo) === normalizeModulo(modulo)) continue;
    next[key] = permission;
  }

  return next;
}

export function applyPermissionPreset(
  selected: PermissionSelection,
  modulo: string,
  acciones: readonly string[],
  preset: PermissionPreset,
): PermissionSelection {
  const trimmedModulo = (modulo ?? '').trim();
  if (!trimmedModulo) return selected;

  const next = removeModulePermissions(selected, trimmedModulo);
  const desired = desiredActionsForPreset(acciones, preset);

  for (const accion of desired) {
    const key = normalizePermissionKey(trimmedModulo, accion);
    next[key] = { modulo: trimmedModulo, accion };
  }

  return next;
}

export function getPermissionPreset(
  selected: PermissionSelection,
  modulo: string,
  acciones: readonly string[],
): PermissionPreset | null {
  const normalizedModulo = normalizeModulo(modulo);
  if (!normalizedModulo) return null;

  const prefix = `${normalizedModulo}:`;
  const selectedActions = new Set(
    Object.entries(selected)
      .filter(([key, permission]) => key.startsWith(prefix) || normalizeModulo(permission.modulo) === normalizedModulo)
      .map(([, permission]) => (permission.accion ?? '').trim().toLowerCase())
      .filter(Boolean),
  );

  if (selectedActions.size === 0) return 'none';

  const candidates: PermissionPreset[] = ['read', 'operate', 'all'];

  for (const preset of candidates) {
    const desired = desiredActionsForPreset(acciones, preset).map((accion) => accion.toLowerCase());
    if (desired.length === 0 || desired.length !== selectedActions.size) continue;
    if (desired.every((accion) => selectedActions.has(accion))) {
      return preset;
    }
  }

  return null;
}

export function togglePermission(
  selected: PermissionSelection,
  modulo: string,
  accion: string,
  acciones?: readonly string[],
): PermissionSelection {
  const trimmedModulo = (modulo ?? '').trim();
  const trimmedAccion = (accion ?? '').trim();
  if (!trimmedModulo || !trimmedAccion) return selected;

  const key = normalizePermissionKey(trimmedModulo, trimmedAccion);
  const actionList = acciones ? orderPermissionActions(acciones) : [];
  const verAction = actionList.find((item) => item.toLowerCase() === 'ver');
  const moduleHasVer = Boolean(verAction);

  if (selected[key]) {
    const next = { ...selected };
    delete next[key];

    if (moduleHasVer && trimmedAccion.toLowerCase() === 'ver') {
      return removeModulePermissions(next, trimmedModulo);
    }

    return next;
  }

  const next: PermissionSelection = {
    ...selected,
    [key]: { modulo: trimmedModulo, accion: trimmedAccion },
  };

  if (moduleHasVer && trimmedAccion.toLowerCase() !== 'ver') {
    const ver = verAction ?? 'Ver';
    next[normalizePermissionKey(trimmedModulo, ver)] = {
      modulo: trimmedModulo,
      accion: ver,
    };
  }

  return next;
}

export const togglePermissionWithCoherence = togglePermission;

export function setPermissionsForModules(
  selected: PermissionSelection,
  modules: readonly PermissionCatalogItem[],
  enabled: boolean,
): PermissionSelection {
  let next = selected;

  for (const item of modules) {
    next = enabled
      ? applyPermissionPreset(next, item.modulo, item.acciones, 'all')
      : removeModulePermissions(next, item.modulo);
  }

  return next;
}

export type PermissionAreaGroup = {
  area: PermissionArea;
  modules: PermissionCatalogItem[];
};

export function groupPermissionsByArea(
  catalog: readonly PermissionCatalogItem[],
): PermissionAreaGroup[] {
  const grouped = new Map<PermissionArea, PermissionCatalogItem[]>();

  for (const item of catalog ?? []) {
    const area = getPermissionArea(item.modulo);
    const modules = grouped.get(area) ?? [];
    modules.push({
      modulo: item.modulo,
      acciones: orderPermissionActions(item.acciones),
    });
    grouped.set(area, modules);
  }

  return PERMISSION_AREA_ORDER.filter((area) => grouped.has(area)).map((area) => ({
    area,
    modules: grouped.get(area) ?? [],
  }));
}

export type PermissionAreaCount = {
  area: PermissionArea;
  selected: number;
  total: number;
};

export function countSelectedByArea(
  catalog: readonly PermissionCatalogItem[],
  selected: PermissionSelection,
): PermissionAreaCount[] {
  const counts = new Map<PermissionArea, { selected: number; total: number }>();

  for (const item of catalog ?? []) {
    const area = getPermissionArea(item.modulo);
    const current = counts.get(area) ?? { selected: 0, total: 0 };

    for (const accion of orderPermissionActions(item.acciones)) {
      current.total += 1;
      if (selected[normalizePermissionKey(item.modulo, accion)]) {
        current.selected += 1;
      }
    }

    counts.set(area, current);
  }

  return PERMISSION_AREA_ORDER.filter((area) => counts.has(area)).map((area) => ({
    area,
    ...(counts.get(area) ?? { selected: 0, total: 0 }),
  }));
}

export function countSelectedPermissions(
  catalog: readonly PermissionCatalogItem[],
  selected: PermissionSelection,
): { selected: number; total: number } {
  return countSelectedByArea(catalog, selected).reduce(
    (accumulator, area) => ({
      selected: accumulator.selected + area.selected,
      total: accumulator.total + area.total,
    }),
    { selected: 0, total: 0 },
  );
}

function normalizedPermissionKeySet(selected: PermissionSelection): Set<string> {
  const keys = new Set<string>();

  for (const permission of Object.values(selected ?? {})) {
    const modulo = (permission?.modulo ?? '').trim();
    const accion = (permission?.accion ?? '').trim();
    if (!modulo || !accion) continue;
    keys.add(normalizePermissionKey(modulo, accion));
  }

  return keys;
}

export function permissionsEqual(
  left: PermissionSelection,
  right: PermissionSelection,
): boolean {
  const leftKeys = normalizedPermissionKeySet(left);
  const rightKeys = normalizedPermissionKeySet(right);

  if (leftKeys.size !== rightKeys.size) return false;

  for (const key of leftKeys) {
    if (!rightKeys.has(key)) return false;
  }

  return true;
}

export function hasUnsavedPermissionChanges(
  selected: PermissionSelection,
  baseline: PermissionSelection,
): boolean {
  return !permissionsEqual(selected, baseline);
}

function normalizeSearchText(value: string): string {
  return (value ?? '')
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .trim()
    .toLowerCase();
}

export function matchesModuleSearch(
  modulo: string,
  query: string,
  friendlyName?: string,
): boolean {
  const needle = normalizeSearchText(query);
  if (!needle) return true;

  if (normalizeSearchText(modulo).includes(needle)) return true;
  return friendlyName ? normalizeSearchText(friendlyName).includes(needle) : false;
}

export function filterCatalogBySearch(
  catalog: readonly PermissionCatalogItem[],
  query: string,
  getFriendlyName?: (modulo: string) => string | undefined,
): PermissionCatalogItem[] {
  return (catalog ?? []).filter((item) =>
    matchesModuleSearch(item.modulo, query, getFriendlyName?.(item.modulo)),
  );
}

export type PermissionCellState = 'inherited' | 'granted' | 'revoked';
