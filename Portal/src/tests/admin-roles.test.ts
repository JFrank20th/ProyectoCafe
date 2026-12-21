import assert from 'node:assert/strict';
import test from 'node:test';

import {
  applyPermissionPreset,
  availablePermissionPresets,
  buildDuplicateRolePayload,
  buildRolePayload,
  countSelectedByArea,
  countSelectedPermissions,
  filterCatalogBySearch,
  getPermissionArea,
  getPermissionModuleLabelKey,
  getPermissionPreset,
  groupPermissionsByArea,
  hasRoleValidationErrors,
  hasUnsavedPermissionChanges,
  isPredefinedRole,
  isRoleVisible,
  normalizePermissionKey,
  orderPermissionActions,
  permissionActionGroup,
  permissionsEqual,
  ROLE_DESCRIPTION_MAX_LENGTH,
  ROLE_NAME_MAX_LENGTH,
  roleEstadoColor,
  roleEstadoKind,
  setPermissionsForModules,
  toPermissionMap,
  toPermissionPayload,
  togglePermission,
  toggleSelectedPermission,
  validateRoleInput,
  type PermissionCatalogItem,
  type PermissionDto,
} from '@/lib/admin/roles';

test('normalizePermissionKey trims and lowercases both segments', () => {
  assert.equal(
    normalizePermissionKey(' Administracion.Roles ', ' EDITAR '),
    'administracion.roles:editar',
  );
});

test('toPermissionMap ignores empty entries and deduplicates keys', () => {
  const map = toPermissionMap([
    { modulo: 'Administracion.Roles', accion: 'Ver' },
    { modulo: ' administracion.roles ', accion: 'ver' },
    { modulo: '', accion: 'Ver' },
    { modulo: 'Administracion.Usuarios', accion: '   ' },
  ]);

  assert.deepEqual(map, {
    'administracion.roles:ver': { modulo: 'Administracion.Roles', accion: 'Ver' },
  });
});

test('toggleSelectedPermission adds and removes permissions', () => {
  const selected = toggleSelectedPermission({}, 'Administracion.Roles', 'Ver');
  assert.deepEqual(selected, {
    'administracion.roles:ver': { modulo: 'Administracion.Roles', accion: 'Ver' },
  });

  const removed = toggleSelectedPermission(selected, 'administracion.roles', 'VER');
  assert.deepEqual(removed, {});
});

test('toPermissionPayload returns the selected values', () => {
  const selected = toPermissionMap([
    { modulo: 'Administracion.Roles', accion: 'Ver' },
    { modulo: 'Administracion.Permisos', accion: 'Editar' },
  ]);

  assert.deepEqual(toPermissionPayload(selected), [
    { modulo: 'Administracion.Roles', accion: 'Ver' },
    { modulo: 'Administracion.Permisos', accion: 'Editar' },
  ]);
});

test('role status helpers cover active, inactive and deleted states', () => {
  assert.equal(roleEstadoColor(0), 'success');
  assert.equal(roleEstadoColor(1), 'warning');
  assert.equal(roleEstadoColor(2), 'error');

  assert.equal(roleEstadoKind(0), 'active');
  assert.equal(roleEstadoKind(1), 'inactive');
  assert.equal(roleEstadoKind(2), 'deleted');

  assert.equal(isRoleVisible({ rolId: 1, nombre: 'Activo', estado: 0 }), true);
  assert.equal(isRoleVisible({ rolId: 2, nombre: 'Eliminado', estado: 2 }), false);
});

test('buildRolePayload trims values and converts empty descriptions to null', () => {
  assert.deepEqual(
    buildRolePayload({ nombre: '  Operador  ', descripcion: '  Turno noche  ', estado: 0 }),
    { nombre: 'Operador', descripcion: 'Turno noche', estado: 0 },
  );

  assert.deepEqual(
    buildRolePayload({ nombre: 'Operador', descripcion: '   ', estado: 1 }),
    { nombre: 'Operador', descripcion: null, estado: 1 },
  );
});

test('buildRolePayload keeps custom role names intact', () => {
  assert.deepEqual(
    buildRolePayload({
      nombre: '  Soporte administrativo  ',
      descripcion: '  Consulta y reportería  ',
      estado: 0,
    }),
    {
      nombre: 'Soporte administrativo',
      descripcion: 'Consulta y reportería',
      estado: 0,
    },
  );
});

test('validateRoleInput accepts arbitrary custom role names', () => {
  assert.deepEqual(
    validateRoleInput({ nombre: 'Soporte administrativo', descripcion: 'Consulta y reportería' }),
    {},
  );
  assert.deepEqual(validateRoleInput({ nombre: '  Auditoría  ', descripcion: '' }), {});
});

test('validateRoleInput mirrors backend required and length rules', () => {
  const required = validateRoleInput({ nombre: '   ', descripcion: '' });
  assert.deepEqual(required, { nombre: 'required' });
  assert.equal(hasRoleValidationErrors(required), true);

  const tooLongName = validateRoleInput({
    nombre: 'A'.repeat(ROLE_NAME_MAX_LENGTH + 1),
    descripcion: '',
  });
  assert.deepEqual(tooLongName, { nombre: 'maxLength' });

  const tooLongDescription = validateRoleInput({
    nombre: 'Operador',
    descripcion: 'B'.repeat(ROLE_DESCRIPTION_MAX_LENGTH + 1),
  });
  assert.deepEqual(tooLongDescription, { descripcion: 'maxLength' });

  assert.equal(hasRoleValidationErrors({}), false);
});

test('getPermissionArea groups known prefixes and falls back to Otros', () => {
  assert.equal(getPermissionArea('Administracion.Roles'), 'Administracion');
  assert.equal(getPermissionArea('Compras.Secado'), 'Compras');
  assert.equal(getPermissionArea('Inventario.Lotes'), 'Inventario');
  assert.equal(getPermissionArea('Costos.Rentabilidad'), 'Inventario');
  assert.equal(getPermissionArea('Ventas.Ventas'), 'Ventas');
  assert.equal(getPermissionArea('Finanzas.Reportes'), 'Otros');
  assert.equal(getPermissionArea(''), 'Otros');
});

test('groupPermissionsByArea orders areas and actions and keeps future modules', () => {
  const catalog: PermissionCatalogItem[] = [
    { modulo: 'Ventas.Ventas', acciones: ['Cancelar', 'Ver', 'Anular', 'Crear'] },
    { modulo: 'Costos.Lotes', acciones: ['Editar', 'Ver'] },
    { modulo: 'Administracion.Roles', acciones: ['Crear', 'Ver'] },
    { modulo: 'Compras.Secado', acciones: ['Crear'] },
    { modulo: 'Finanzas.Reportes', acciones: ['Ver'] },
  ];

  const groups = groupPermissionsByArea(catalog);

  assert.deepEqual(
    groups.map((group) => group.area),
    ['Administracion', 'Compras', 'Inventario', 'Ventas', 'Otros'],
  );
  assert.deepEqual(
    groups.find((group) => group.area === 'Inventario')?.modules.map((item) => item.modulo),
    ['Costos.Lotes'],
  );
  assert.deepEqual(
    groups.find((group) => group.area === 'Ventas')?.modules[0]?.acciones,
    ['Ver', 'Crear', 'Cancelar', 'Anular'],
  );
  assert.deepEqual(
    groups.find((group) => group.area === 'Otros')?.modules.map((item) => item.modulo),
    ['Finanzas.Reportes'],
  );
});

test('orderPermissionActions sorts CRUD, then Cancelar/Anular and unknown actions', () => {
  assert.deepEqual(
    orderPermissionActions(['Anular', 'Editar', 'Ver', 'Cancelar', 'Crear', 'Eliminar', 'Extra', 'ver', '']),
    ['Ver', 'Crear', 'Editar', 'Eliminar', 'Cancelar', 'Anular', 'Extra'],
  );

  assert.equal(permissionActionGroup('Ver'), 'Ver');
  assert.equal(permissionActionGroup('Crear'), 'Crear');
  assert.equal(permissionActionGroup('Editar'), 'Editar');
  assert.equal(permissionActionGroup('Eliminar'), 'Eliminar');
  assert.equal(permissionActionGroup('Cancelar'), 'Otras');
  assert.equal(permissionActionGroup('Anular'), 'Otras');
  assert.equal(permissionActionGroup('Exportar'), 'Otras');
});

test('applyPermissionPreset applies row presets without touching other modules', () => {
  const catalog: PermissionCatalogItem[] = [
    { modulo: 'Administracion.Roles', acciones: ['Ver', 'Crear', 'Editar', 'Eliminar'] },
    { modulo: 'Compras.Secado', acciones: ['Crear'] },
  ];
  const base = toPermissionMap([
    { modulo: 'Ventas.Clientes', accion: 'Ver' },
    { modulo: 'Administracion.Roles', accion: 'Eliminar' },
  ]);

  const read = applyPermissionPreset(
    base,
    'Administracion.Roles',
    catalog[0].acciones,
    'read',
  );
  assert.deepEqual(
    Object.keys(read).sort(),
    ['administracion.roles:ver', 'ventas.clientes:ver'],
  );

  const operate = applyPermissionPreset(
    base,
    'Administracion.Roles',
    catalog[0].acciones,
    'operate',
  );
  assert.deepEqual(
    Object.keys(operate).sort(),
    [
      'administracion.roles:crear',
      'administracion.roles:editar',
      'administracion.roles:ver',
      'ventas.clientes:ver',
    ],
  );

  const all = applyPermissionPreset(
    operate,
    'Administracion.Roles',
    catalog[0].acciones,
    'all',
  );
  assert.deepEqual(
    Object.keys(all).sort(),
    [
      'administracion.roles:crear',
      'administracion.roles:editar',
      'administracion.roles:eliminar',
      'administracion.roles:ver',
      'ventas.clientes:ver',
    ],
  );

  const none = applyPermissionPreset(all, 'Administracion.Roles', catalog[0].acciones, 'none');
  assert.deepEqual(none, {
    'ventas.clientes:ver': { modulo: 'Ventas.Clientes', accion: 'Ver' },
  });

  const secadoOperate = applyPermissionPreset({}, 'Compras.Secado', ['Crear'], 'operate');
  assert.deepEqual(secadoOperate, {
    'compras.secado:crear': { modulo: 'Compras.Secado', accion: 'Crear' },
  });

  const secadoRead = applyPermissionPreset(secadoOperate, 'Compras.Secado', ['Crear'], 'read');
  assert.deepEqual(secadoRead, {});
});

test('availablePermissionPresets respects module actions', () => {
  assert.deepEqual(availablePermissionPresets(['Ver', 'Crear', 'Editar', 'Eliminar']), [
    'none',
    'read',
    'operate',
    'all',
  ]);
  assert.deepEqual(availablePermissionPresets(['Crear']), ['none', 'operate', 'all']);
  assert.deepEqual(availablePermissionPresets([]), ['none']);
});

test('getPermissionPreset recognizes presets and returns null for custom combinations', () => {
  const acciones = ['Ver', 'Crear', 'Editar', 'Eliminar'];

  assert.equal(getPermissionPreset({}, 'Administracion.Roles', acciones), 'none');
  assert.equal(
    getPermissionPreset(
      toPermissionMap([{ modulo: 'Administracion.Roles', accion: 'Ver' }]),
      'Administracion.Roles',
      acciones,
    ),
    'read',
  );
  assert.equal(
    getPermissionPreset(
      toPermissionMap([
        { modulo: 'Administracion.Roles', accion: 'Ver' },
        { modulo: 'Administracion.Roles', accion: 'Editar' },
      ]),
      'Administracion.Roles',
      acciones,
    ),
    null,
  );
  assert.equal(
    getPermissionPreset(
      toPermissionMap(acciones.map((accion) => ({ modulo: 'Administracion.Roles', accion }))),
      'Administracion.Roles',
      acciones,
    ),
    'all',
  );
});

test('togglePermission enforces Ver coherence when the module has Ver', () => {
  const acciones = ['Ver', 'Crear', 'Editar', 'Eliminar'];

  const withCrear = togglePermission({}, 'Administracion.Roles', 'Crear', acciones);
  assert.deepEqual(Object.keys(withCrear).sort(), [
    'administracion.roles:crear',
    'administracion.roles:ver',
  ]);

  const withEditar = togglePermission(withCrear, 'Administracion.Roles', 'Editar', acciones);
  assert.equal(Boolean(withEditar['administracion.roles:editar']), true);
  assert.equal(Boolean(withEditar['administracion.roles:ver']), true);

  const withoutVer = togglePermission(withEditar, 'Administracion.Roles', 'Ver', acciones);
  assert.deepEqual(withoutVer, {});
});

test('togglePermission does not force Ver on modules without Ver', () => {
  const selected = togglePermission({}, 'Compras.Secado', 'Crear', ['Crear']);
  assert.deepEqual(selected, {
    'compras.secado:crear': { modulo: 'Compras.Secado', accion: 'Crear' },
  });

  const removed = togglePermission(selected, 'Compras.Secado', 'Crear', ['Crear']);
  assert.deepEqual(removed, {});
});

test('togglePermission keeps permissions from other modules when removing Ver', () => {
  const selected = toPermissionMap([
    { modulo: 'Administracion.Roles', accion: 'Ver' },
    { modulo: 'Administracion.Roles', accion: 'Editar' },
    { modulo: 'Ventas.Clientes', accion: 'Ver' },
  ]);

  const next = togglePermission(
    selected,
    'Administracion.Roles',
    'Ver',
    ['Ver', 'Editar'],
  );

  assert.deepEqual(next, {
    'ventas.clientes:ver': { modulo: 'Ventas.Clientes', accion: 'Ver' },
  });
});

test('setPermissionsForModules selects or clears only the given modules', () => {
  const modules: PermissionCatalogItem[] = [
    { modulo: 'Administracion.Roles', acciones: ['Ver', 'Crear'] },
    { modulo: 'Compras.Secado', acciones: ['Crear'] },
  ];
  const base = toPermissionMap([{ modulo: 'Ventas.Clientes', accion: 'Ver' }]);

  const all = setPermissionsForModules(base, modules, true);
  assert.deepEqual(Object.keys(all).sort(), [
    'administracion.roles:crear',
    'administracion.roles:ver',
    'compras.secado:crear',
    'ventas.clientes:ver',
  ]);

  const cleared = setPermissionsForModules(all, modules, false);
  assert.deepEqual(cleared, {
    'ventas.clientes:ver': { modulo: 'Ventas.Clientes', accion: 'Ver' },
  });
});

test('countSelectedByArea and countSelectedPermissions summarize selected permissions', () => {
  const catalog: PermissionCatalogItem[] = [
    { modulo: 'Administracion.Roles', acciones: ['Ver', 'Crear'] },
    { modulo: 'Compras.Secado', acciones: ['Crear'] },
    { modulo: 'Costos.Lotes', acciones: ['Ver', 'Editar'] },
    { modulo: 'Ventas.Ventas', acciones: ['Ver', 'Crear'] },
  ];
  const selected = toPermissionMap([
    { modulo: 'Administracion.Roles', accion: 'Ver' },
    { modulo: 'Compras.Secado', accion: 'Crear' },
    { modulo: 'Costos.Lotes', accion: 'Ver' },
    { modulo: 'Costos.Lotes', accion: 'Editar' },
    { modulo: 'Desconocido.Modulo', accion: 'Ver' },
  ]);

  assert.deepEqual(countSelectedByArea(catalog, selected), [
    { area: 'Administracion', selected: 1, total: 2 },
    { area: 'Compras', selected: 1, total: 1 },
    { area: 'Inventario', selected: 2, total: 2 },
    { area: 'Ventas', selected: 0, total: 2 },
  ]);
  assert.deepEqual(countSelectedPermissions(catalog, selected), { selected: 4, total: 7 });
});

test('permissionsEqual and hasUnsavedPermissionChanges compare normalized selections', () => {
  const baseline = toPermissionMap([
    { modulo: 'Administracion.Roles', accion: 'Ver' },
    { modulo: 'Ventas.Clientes', accion: 'Editar' },
  ]);
  const same = toPermissionMap([
    { modulo: ' ventas.clientes ', accion: ' EDITAR ' },
    { modulo: 'administracion.roles', accion: 'ver' },
  ]);

  assert.equal(permissionsEqual(baseline, same), true);
  assert.equal(hasUnsavedPermissionChanges(same, baseline), false);

  const changed = toPermissionMap([
    { modulo: 'Administracion.Roles', accion: 'Ver' },
  ]);
  assert.equal(permissionsEqual(changed, baseline), false);
  assert.equal(hasUnsavedPermissionChanges(changed, baseline), true);
  assert.equal(hasUnsavedPermissionChanges({}, {}), false);
});

test('filterCatalogBySearch matches raw and friendly module names', () => {
  const catalog: PermissionCatalogItem[] = [
    { modulo: 'Compras.Secado', acciones: ['Crear'] },
    { modulo: 'Inventario.TiposCafe', acciones: ['Ver'] },
    { modulo: 'Finanzas.Reportes', acciones: ['Ver'] },
  ];

  assert.deepEqual(
    filterCatalogBySearch(catalog, 'secado').map((item) => item.modulo),
    ['Compras.Secado'],
  );
  assert.deepEqual(
    filterCatalogBySearch(catalog, 'cafe', (modulo) =>
      modulo === 'Inventario.TiposCafe' ? 'Tipos de café' : undefined,
    ).map((item) => item.modulo),
    ['Inventario.TiposCafe'],
  );
  assert.deepEqual(
    filterCatalogBySearch(catalog, 'finanzas').map((item) => item.modulo),
    ['Finanzas.Reportes'],
  );
  assert.equal(filterCatalogBySearch(catalog, '   ').length, 3);
});

test('module label keys cover known modules and leave future modules unmapped', () => {
  assert.equal(getPermissionModuleLabelKey('Compras.Secado'), 'moduleComprasSecado');
  assert.equal(getPermissionModuleLabelKey(' ventas.comisiones '), 'moduleVentasComisiones');
  assert.equal(getPermissionModuleLabelKey('Finanzas.Reportes'), undefined);
});

test('buildDuplicateRolePayload trims values and converts empty descriptions to null', () => {
  assert.deepEqual(
    buildDuplicateRolePayload({ nombre: '  Copia de Ventas  ', descripcion: '  Equipo comercial  ' }),
    { nombre: 'Copia de Ventas', descripcion: 'Equipo comercial' },
  );
  assert.deepEqual(
    buildDuplicateRolePayload({ nombre: 'Copia', descripcion: '   ' }),
    { nombre: 'Copia', descripcion: null },
  );
});

test('isPredefinedRole only treats explicit true as predefined', () => {
  assert.equal(isPredefinedRole({ esPredefinido: true }), true);
  assert.equal(isPredefinedRole({ esPredefinido: false }), false);
  assert.equal(isPredefinedRole({}), false);
});

test('toPermissionPayload produces the expected permissions array shape', () => {
  const selected = toPermissionMap([
    { modulo: 'Compras.Secado', accion: 'Crear' },
    { modulo: 'Administracion.Roles', accion: 'Ver' },
  ]);
  const payload: PermissionDto[] = toPermissionPayload(selected);

  assert.deepEqual(payload, [
    { modulo: 'Compras.Secado', accion: 'Crear' },
    { modulo: 'Administracion.Roles', accion: 'Ver' },
  ]);
});
