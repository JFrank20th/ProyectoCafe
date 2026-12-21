import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';

import {
  activeRoleNames,
  estadoColor,
  formatDateTime,
  invitationEstadoColor,
  invitationEstadoKind,
  invitationEstadoLabelKey,
  isUserPendingActivation,
  type RolListItem,
  type UsuarioEstado,
} from '@/lib/admin/users';
import { toPermissionMap } from '@/lib/admin/roles';
import {
  buildAccessPayload,
  buildInheritedPermissions,
  buildInvitationPayload,
  clearAccessAdjustments,
  computeEffectivePermissions,
  derivePermissionCellStates,
  derivePermissionExceptions,
  normalizeAccessOptions,
  normalizePermissionExceptions,
  type UserAccessRoleOption,
} from '@/lib/admin/user-access';

test('estadoColor maps every user state to a stable chip color', () => {
  const expected: Record<UsuarioEstado, string> = {
    0: 'info',
    1: 'info',
    2: 'success',
    3: 'error',
    4: 'default',
  };

  for (const [estado, color] of Object.entries(expected)) {
    assert.equal(estadoColor(Number(estado) as UsuarioEstado), color);
  }
});

test('formatDateTime handles missing and invalid values', () => {
  assert.equal(formatDateTime('es-ES', null), '—');
  assert.equal(formatDateTime('es-ES', undefined), '—');
  assert.equal(formatDateTime('es-ES', ''), '—');
  assert.equal(formatDateTime('es-ES', 'not-a-date'), 'not-a-date');
});

test('formatDateTime formats valid ISO timestamps with the requested locale', () => {
  const formatted = formatDateTime('en-US', '2026-01-15T10:30:00Z');

  assert.notEqual(formatted, '—');
  assert.notEqual(formatted, '2026-01-15T10:30:00Z');
  assert.match(formatted, /2026|26/);
});

test('activeRoleNames keeps only active roles, sorted alphabetically', () => {
  const roles: RolListItem[] = [
    { rolId: 1, nombre: 'Zeta', estado: 0 },
    { rolId: 2, nombre: 'Inactivo', estado: 1 },
    { rolId: 3, nombre: 'Alfa', estado: 0 },
    { rolId: 4, nombre: 'Eliminado', estado: 2 },
  ];

  assert.deepEqual(activeRoleNames(roles), ['Alfa', 'Zeta']);
});

test('activeRoleNames supports custom role names and removes duplicates', () => {
  const roles: RolListItem[] = [
    { rolId: 1, nombre: 'Soporte administrativo', estado: 0 },
    { rolId: 2, nombre: '  soporte ADMINISTRATIVO  ', estado: 0 },
    { rolId: 3, nombre: 'Auditoría', estado: 0 },
    { rolId: 4, nombre: 'Consulta', estado: 1 },
    { rolId: 5, nombre: '   ', estado: 0 },
  ];

  assert.deepEqual(activeRoleNames(roles), ['Auditoría', 'Soporte administrativo']);
});

test('isUserPendingActivation only matches pending states', () => {
  assert.equal(isUserPendingActivation(0), true);
  assert.equal(isUserPendingActivation(1), true);
  assert.equal(isUserPendingActivation(2), false);
  assert.equal(isUserPendingActivation(3), false);
  assert.equal(isUserPendingActivation(4), false);
});

test('invitation status helpers map backend states to UI kinds and labels', () => {
  assert.equal(invitationEstadoKind('Pendiente'), 'pending');
  assert.equal(invitationEstadoKind('Expirada'), 'expired');
  assert.equal(invitationEstadoKind('Aceptada'), 'accepted');
  assert.equal(invitationEstadoKind('Cancelada'), 'cancelled');
  assert.equal(invitationEstadoKind('otro'), 'unknown');

  assert.equal(invitationEstadoColor('pending'), 'info');
  assert.equal(invitationEstadoColor('expired'), 'warning');
  assert.equal(invitationEstadoColor('accepted'), 'success');
  assert.equal(invitationEstadoColor('cancelled'), 'error');
  assert.equal(invitationEstadoColor('unknown'), 'default');

  assert.equal(invitationEstadoLabelKey('pending'), 'invitationStatusPending');
  assert.equal(invitationEstadoLabelKey('expired'), 'invitationStatusExpired');
  assert.equal(invitationEstadoLabelKey('accepted'), 'invitationStatusAccepted');
  assert.equal(invitationEstadoLabelKey('cancelled'), 'invitationStatusCancelled');
  assert.equal(invitationEstadoLabelKey('unknown'), undefined);
});

test('invitation status translation keys exist in es/en/fr/pt', () => {
  for (const locale of ['es', 'en', 'fr', 'pt']) {
    const messages = readFileSync(new URL(`../../messages/${locale}.json`, import.meta.url), 'utf8');
    for (const key of [
      'invitationStatusPending',
      'invitationStatusExpired',
      'invitationStatusAccepted',
      'invitationStatusCancelled',
    ]) {
      assert.ok(messages.includes(`"${key}"`), `${locale} missing ${key}`);
    }
  }
});

test('normalizeAccessOptions trims roles, deduplicates permissions and cleans catalog', () => {
  const normalized = normalizeAccessOptions({
    roles: [
      {
        rolId: 1,
        nombre: ' Ventas ',
        descripcion: ' Equipo comercial ',
        esPredefinido: false,
        permisos: [
          { modulo: 'Ventas.Ventas', accion: 'Ver' },
          { modulo: ' ventas.ventas ', accion: 'ver' },
        ],
      },
      {
        rolId: 2,
        nombre: 'ventas',
        esPredefinido: true,
        permisos: [{ modulo: 'Ventas.Clientes', accion: 'Ver' }],
      },
      {
        rolId: 3,
        nombre: '   ',
        esPredefinido: false,
        permisos: [],
      },
    ],
    catalogo: [
      { modulo: ' Ventas.Ventas ', acciones: ['Ver', 'ver', ''] },
      { modulo: '', acciones: ['Ver'] },
    ],
  });

  assert.deepEqual(normalized.roles, [
    {
      rolId: 1,
      nombre: 'Ventas',
      descripcion: 'Equipo comercial',
      esPredefinido: false,
      permisos: [{ modulo: 'Ventas.Ventas', accion: 'Ver' }],
    },
  ]);
  assert.deepEqual(normalized.catalogo, [
    { modulo: 'Ventas.Ventas', acciones: ['Ver'] },
  ]);
});

test('buildInheritedPermissions merges active role permissions case-insensitively', () => {
  const roles: UserAccessRoleOption[] = [
    {
      rolId: 1,
      nombre: 'Ventas',
      esPredefinido: false,
      permisos: [
        { modulo: 'Ventas.Ventas', accion: 'Ver' },
        { modulo: 'Ventas.Clientes', accion: 'Ver' },
      ],
    },
    {
      rolId: 2,
      nombre: 'Consulta',
      esPredefinido: true,
      permisos: [
        { modulo: 'Ventas.Ventas', accion: 'Crear' },
        { modulo: 'Inventario.Lotes', accion: 'Ver' },
      ],
    },
  ];

  const inherited = buildInheritedPermissions(roles, [
    ' ventas ',
    'CONSULTA',
    'consulta',
    'Desconocido',
  ]);

  assert.deepEqual(Object.keys(inherited).sort(), [
    'inventario.lotes:ver',
    'ventas.clientes:ver',
    'ventas.ventas:crear',
    'ventas.ventas:ver',
  ]);
  assert.deepEqual(inherited['ventas.ventas:ver'], {
    modulo: 'Ventas.Ventas',
    accion: 'Ver',
  });
});

test('computeEffectivePermissions applies union then revocation precedence', () => {
  const inherited = toPermissionMap([
    { modulo: 'Ventas.Ventas', accion: 'Ver' },
    { modulo: 'Ventas.Clientes', accion: 'Editar' },
  ]);

  const effective = computeEffectivePermissions(inherited, [
    { modulo: 'Ventas.Ventas', accion: 'Ver', permitido: false },
    { modulo: 'ventas.ventas', accion: 'ver', permitido: true },
    { modulo: 'Ventas.Ventas', accion: 'Crear', permitido: true },
    { modulo: 'Ventas.Clientes', accion: 'Editar', permitido: false },
  ]);

  assert.deepEqual(Object.keys(effective).sort(), ['ventas.ventas:crear']);
  assert.deepEqual(effective['ventas.ventas:crear'], {
    modulo: 'Ventas.Ventas',
    accion: 'Crear',
  });
});

test('derivePermissionExceptions only emits differences from inherited state', () => {
  const inherited = toPermissionMap([
    { modulo: 'Ventas.Ventas', accion: 'Ver' },
    { modulo: 'Ventas.Clientes', accion: 'Ver' },
  ]);
  const desired = toPermissionMap([
    { modulo: 'ventas.ventas', accion: 'ver' },
    { modulo: 'Inventario.Lotes', accion: 'Ver' },
  ]);

  assert.deepEqual(derivePermissionExceptions(inherited, desired), [
    { modulo: 'Inventario.Lotes', accion: 'Ver', permitido: true },
    { modulo: 'Ventas.Clientes', accion: 'Ver', permitido: false },
  ]);

  assert.deepEqual(derivePermissionExceptions(inherited, inherited), []);
});

test('derivePermissionCellStates labels inherited, granted and revoked cells', () => {
  const inherited = toPermissionMap([
    { modulo: 'Ventas.Ventas', accion: 'Ver' },
    { modulo: 'Ventas.Clientes', accion: 'Ver' },
  ]);
  const desired = toPermissionMap([
    { modulo: 'Ventas.Ventas', accion: 'Ver' },
    { modulo: 'Inventario.Lotes', accion: 'Ver' },
  ]);

  assert.deepEqual(derivePermissionCellStates(inherited, desired), {
    'ventas.ventas:ver': 'inherited',
    'inventario.lotes:ver': 'granted',
    'ventas.clientes:ver': 'revoked',
  });
});

test('clearAccessAdjustments returns a copy of inherited permissions without exceptions', () => {
  const inherited = toPermissionMap([
    { modulo: 'Ventas.Ventas', accion: 'Ver' },
  ]);

  const cleared = clearAccessAdjustments(inherited);

  assert.deepEqual(cleared, inherited);
  assert.notEqual(cleared, inherited);
  assert.deepEqual(derivePermissionExceptions(inherited, cleared), []);
});

test('normalizePermissionExceptions trims, drops blanks and removes duplicates', () => {
  assert.deepEqual(
    normalizePermissionExceptions([
      { modulo: ' Ventas.Ventas ', accion: ' Ver ', permitido: true },
      { modulo: '', accion: 'Ver', permitido: true },
      { modulo: 'Ventas.Clientes', accion: 'Editar', permitido: false },
      { modulo: 'ventas.ventas', accion: 'ver', permitido: false },
      { modulo: 'Ventas.Ventas', accion: '   ', permitido: true },
    ]),
    [
      { modulo: 'Ventas.Clientes', accion: 'Editar', permitido: false },
      { modulo: 'Ventas.Ventas', accion: 'Ver', permitido: true },
    ],
  );
});

test('buildAccessPayload normalizes roles and derives clean exceptions', () => {
  const inherited = toPermissionMap([
    { modulo: 'Ventas.Ventas', accion: 'Ver' },
  ]);
  const desired = toPermissionMap([
    { modulo: 'Ventas.Ventas', accion: 'Ver' },
    { modulo: 'Ventas.Ventas', accion: 'Crear' },
  ]);

  assert.deepEqual(buildAccessPayload([' Ventas ', 'ventas', ''], inherited, desired), {
    roles: ['Ventas'],
    excepciones: [
      { modulo: 'Ventas.Ventas', accion: 'Crear', permitido: true },
    ],
  });
});

test('buildInvitationPayload trims account data and includes derived exceptions', () => {
  const inherited = toPermissionMap([
    { modulo: 'Ventas.Ventas', accion: 'Ver' },
  ]);
  const desired = toPermissionMap([
    { modulo: 'Ventas.Ventas', accion: 'Ver' },
    { modulo: 'Ventas.Clientes', accion: 'Ver' },
  ]);

  assert.deepEqual(
    buildInvitationPayload({
      email: '  Persona@Example.COM ',
      name: '  Ana Pérez  ',
      roles: [' Ventas ', 'CONSULTA', 'ventas'],
      inherited,
      desiredEffective: desired,
    }),
    {
      email: 'persona@example.com',
      name: 'Ana Pérez',
      roles: ['Ventas', 'CONSULTA'],
      excepciones: [
        { modulo: 'Ventas.Clientes', accion: 'Ver', permitido: true },
      ],
    },
  );
});
