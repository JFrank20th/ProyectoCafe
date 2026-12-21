import assert from 'node:assert/strict';
import test from 'node:test';

import {
  emptyAccessReview,
  formatReviewActor,
  groupNewPermissionsByModule,
  normalizeAccessReview,
} from '@/lib/admin/access-review';

test('normalizeAccessReview fills missing summary and arrays safely', () => {
  const normalized = normalizeAccessReview({
    resumen: {
      usuariosActivos: 5,
      rolesActivos: -2,
    } as never,
    usuariosSinRol: undefined,
    permisosNuevos: [],
  });

  assert.deepEqual(normalized.resumen, {
    usuariosActivos: 5,
    rolesActivos: 0,
    usuariosSinRolActivo: 0,
    rolesSinUsuariosActivos: 0,
    usuariosConAjustes: 0,
    rolesPredefinidos: 0,
  });
  assert.deepEqual(normalized.usuariosSinRol, []);
  assert.deepEqual(normalized.permisosNuevos, []);
  assert.deepEqual(normalized.cambiosRecientes, []);
  assert.deepEqual(normalizeAccessReview(null), emptyAccessReview());
});

test('formatReviewActor combines available name and email without duplicating them', () => {
  assert.equal(
    formatReviewActor({ actorNombre: 'Ana Pérez', actorEmail: 'ana@test.local' }),
    'Ana Pérez (ana@test.local)',
  );
  assert.equal(
    formatReviewActor({ actorNombre: 'Ana@test.local', actorEmail: 'ana@test.local' }),
    'Ana@test.local',
  );
  assert.equal(formatReviewActor({ actorNombre: '  ', actorEmail: 'ana@test.local' }), 'ana@test.local');
  assert.equal(formatReviewActor({ actorNombre: 'Ana', actorEmail: null }), 'Ana');
  assert.equal(formatReviewActor({ actorNombre: null, actorEmail: null }), null);
});

test('groupNewPermissionsByModule groups, deduplicates and sorts permissions', () => {
  const grouped = groupNewPermissionsByModule([
    {
      modulo: 'Ventas.Ventas',
      accion: 'Ver',
      detectadoEn: '2026-01-02T00:00:00Z',
    },
    {
      modulo: 'Compras.Compras',
      accion: 'Crear',
      detectadoEn: '2026-01-03T00:00:00Z',
    },
    {
      modulo: 'ventas.ventas',
      accion: 'ver',
      detectadoEn: '2026-01-04T00:00:00Z',
    },
    {
      modulo: 'Ventas.Ventas',
      accion: 'Crear',
      detectadoEn: '2026-01-02T00:00:00Z',
    },
    {
      modulo: ' ',
      accion: 'Ver',
      detectadoEn: '2026-01-02T00:00:00Z',
    },
  ]);

  assert.deepEqual(
    grouped.map((group) => ({
      modulo: group.modulo,
      acciones: group.permisos.map((permission) => permission.accion),
    })),
    [
      { modulo: 'Compras.Compras', acciones: ['Crear'] },
      { modulo: 'Ventas.Ventas', acciones: ['Crear', 'Ver'] },
    ],
  );
});
