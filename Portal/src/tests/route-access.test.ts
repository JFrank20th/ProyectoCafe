import assert from 'node:assert/strict';
import test from 'node:test';

import {
  canAccessRoute,
  getRouteAccess,
  hasRoutePermission,
  PERMISSION_ROUTES,
} from '@/lib/auth/route-access';
import { createPermissionSet } from '@/lib/auth/permissions';
import {
  COMPRAS_CAFE_ROUTE,
  COSTOS_LOTE_ROUTE,
  COSTOS_ROUTE,
  INVENTARIO_CAFE_ROUTE,
  WEB_AJUSTES_ROUTE,
  WEB_HISTORIAS_ROUTE,
  WEB_PEDIDOS_ROUTE,
  WEB_PRODUCTOS_ROUTE,
} from '@/lib/routes';

test('public routes do not require a session', () => {
  assert.deepEqual(getRouteAccess('/login'), { access: 'public' });
  assert.deepEqual(getRouteAccess('/register/'), { access: 'public' });
});

test('protected routes require a session by default', () => {
  assert.deepEqual(getRouteAccess('/dashboard'), { access: 'protected' });
  assert.deepEqual(getRouteAccess('/'), { access: 'protected' });
  assert.deepEqual(getRouteAccess('/modulo/nuevo'), { access: 'protected' });
});

test('administration routes require their read permission', () => {
  const usuarios = getRouteAccess('/administracion/usuarios');
  const roles = getRouteAccess('/administracion/roles');

  assert.equal(usuarios.access, 'protected');
  assert.equal(usuarios.access === 'protected' ? usuarios.permission : null, 'perm:Administracion.Usuarios:Ver');

  assert.equal(roles.access, 'protected');
  assert.equal(roles.access === 'protected' ? roles.permission : null, 'perm:Administracion.Roles:Ver');

  assert.deepEqual(getRouteAccess('/administracion/usuarios/123'), usuarios);
  assert.deepEqual(getRouteAccess('/administracion/usuarios/revision'), usuarios);
  assert.deepEqual(getRouteAccess('/administracion/usuariosx'), { access: 'protected' });

  assert.equal(
    canAccessRoute(['perm:Administracion.Usuarios:Ver'], '/administracion/usuarios/revision'),
    true,
  );
  assert.equal(
    canAccessRoute(['perm:Administracion.Roles:Ver'], '/administracion/usuarios/revision'),
    false,
  );
});

test('permission routes stay in sync with the declared route map', () => {
  for (const route of PERMISSION_ROUTES) {
    const access = getRouteAccess(route.path);
    assert.equal(access.access, 'protected');
    assert.equal(access.access === 'protected' ? access.permission : null, route.permission);
  }
});

test('inventory route allows any inventory catalog read permission', () => {
  const access = getRouteAccess(INVENTARIO_CAFE_ROUTE);

  assert.equal(access.access, 'protected');
  assert.equal(
    access.access === 'protected' ? access.permission : null,
    'perm:Inventario.Lotes:Ver',
  );
  assert.deepEqual(
    access.access === 'protected' ? access.permissions : null,
    [
      'perm:Inventario.Lotes:Ver',
      'perm:Inventario.Presentaciones:Ver',
      'perm:Inventario.TiposCafe:Ver',
    ],
  );

  assert.deepEqual(getRouteAccess('/inventario/CafeTostado/lotes/1'), access);
  assert.deepEqual(getRouteAccess('/inventario/CafeTostadox'), { access: 'protected' });
  assert.equal(canAccessRoute(['perm:Inventario.Lotes:Ver'], INVENTARIO_CAFE_ROUTE), true);
  assert.equal(
    canAccessRoute(['PERM:INVENTARIO.PRESENTACIONES:VER'], INVENTARIO_CAFE_ROUTE),
    true,
  );
  assert.equal(
    canAccessRoute(['perm:Inventario.TiposCafe:Ver'], INVENTARIO_CAFE_ROUTE),
    true,
  );
  // Variedades y tipos viven en Compras y no dan acceso a Café tostado.
  assert.equal(
    canAccessRoute(['perm:Compras.Variedades:Ver'], INVENTARIO_CAFE_ROUTE),
    false,
  );
  assert.equal(
    canAccessRoute(['perm:Compras.Tipos:Ver'], INVENTARIO_CAFE_ROUTE),
    false,
  );
  assert.equal(canAccessRoute(['perm:Inventario.Existencias:Ver'], INVENTARIO_CAFE_ROUTE), false);
});

test('coffee purchases route allows any purchases catalog read permission', () => {
  const access = getRouteAccess(COMPRAS_CAFE_ROUTE);

  assert.equal(access.access, 'protected');
  assert.equal(
    access.access === 'protected' ? access.permission : null,
    'perm:Compras.Compras:Ver',
  );
  assert.deepEqual(
    access.access === 'protected' ? access.permissions : null,
    [
      'perm:Compras.Compras:Ver',
      'perm:Compras.Inventario:Ver',
      'perm:Compras.Caficultores:Ver',
      'perm:Compras.Tipos:Ver',
      'perm:Compras.Variedades:Ver',
    ],
  );

  assert.deepEqual(getRouteAccess('/compras/cafe/123'), access);
  assert.deepEqual(getRouteAccess('/compras/cafex'), { access: 'protected' });
  assert.equal(canAccessRoute(['perm:Compras.Compras:Ver'], COMPRAS_CAFE_ROUTE), true);
  assert.equal(
    canAccessRoute(['perm:Compras.Inventario:Ver'], COMPRAS_CAFE_ROUTE),
    true,
  );
  assert.equal(
    canAccessRoute(['PERM:COMPRAS.CAFICULTORES:VER'], COMPRAS_CAFE_ROUTE),
    true,
  );
  assert.equal(
    canAccessRoute(['perm:Compras.Tipos:Ver'], COMPRAS_CAFE_ROUTE),
    true,
  );
  assert.equal(
    canAccessRoute(['perm:Compras.Variedades:Ver'], COMPRAS_CAFE_ROUTE),
    true,
  );
  assert.equal(
    canAccessRoute(['perm:Compras.Secado:Crear'], COMPRAS_CAFE_ROUTE),
    false,
  );
});

test('costs route allows profitability, sellers or commissions read permission', () => {
  const access = getRouteAccess(COSTOS_ROUTE);

  assert.equal(access.access, 'protected');
  assert.equal(
    access.access === 'protected' ? access.permission : null,
    'perm:Costos.Rentabilidad:Ver',
  );
  assert.deepEqual(
    access.access === 'protected' ? access.permissions : null,
    [
      'perm:Costos.Rentabilidad:Ver',
      'perm:Ventas.Vendedores:Ver',
      'perm:Ventas.Comisiones:Ver',
    ],
  );

  assert.equal(canAccessRoute(['PERM:COSTOS.RENTABILIDAD:VER'], COSTOS_ROUTE), true);
  assert.equal(canAccessRoute(['perm:Ventas.Vendedores:Ver'], COSTOS_ROUTE), true);
  assert.equal(canAccessRoute(['perm:Ventas.Comisiones:Ver'], COSTOS_ROUTE), true);
  assert.equal(canAccessRoute(['perm:Costos.Lotes:Ver'], COSTOS_ROUTE), false);
  assert.equal(canAccessRoute(['perm:Costos.Conceptos:Ver'], COSTOS_ROUTE), false);
});

test('cost lot detail allows lot or profitability read permission', () => {
  const detailPath = `${COSTOS_LOTE_ROUTE}/42`;
  const access = getRouteAccess(detailPath);

  assert.equal(access.access, 'protected');
  assert.deepEqual(
    access.access === 'protected' ? access.permissions : null,
    ['perm:Costos.Lotes:Ver', 'perm:Costos.Rentabilidad:Ver'],
  );

  assert.deepEqual(getRouteAccess(COSTOS_LOTE_ROUTE), access);
  assert.equal(canAccessRoute(['perm:Costos.Lotes:Ver'], detailPath), true);
  assert.equal(canAccessRoute(['perm:Costos.Rentabilidad:Ver'], detailPath), true);
  assert.equal(canAccessRoute(['perm:Ventas.Comisiones:Ver'], detailPath), false);
});

test('web routes require their read permission including nested forms', () => {
  const productos = getRouteAccess(WEB_PRODUCTOS_ROUTE);
  const historias = getRouteAccess(WEB_HISTORIAS_ROUTE);
  const pedidos = getRouteAccess(WEB_PEDIDOS_ROUTE);
  const ajustes = getRouteAccess(WEB_AJUSTES_ROUTE);

  assert.equal(productos.access, 'protected');
  assert.equal(
    productos.access === 'protected' ? productos.permission : null,
    'perm:Web.Productos:Ver',
  );
  assert.equal(historias.access, 'protected');
  assert.equal(
    historias.access === 'protected' ? historias.permission : null,
    'perm:Web.Historias:Ver',
  );
  assert.equal(pedidos.access, 'protected');
  assert.equal(
    pedidos.access === 'protected' ? pedidos.permission : null,
    'perm:Web.Pedidos:Ver',
  );
  assert.equal(ajustes.access, 'protected');
  assert.equal(
    ajustes.access === 'protected' ? ajustes.permission : null,
    'perm:Web.Ajustes:Ver',
  );

  assert.deepEqual(getRouteAccess('/web/productos/nuevo'), productos);
  assert.deepEqual(getRouteAccess('/web/productos/42'), productos);
  assert.deepEqual(getRouteAccess('/web/historias/nuevo'), historias);
  assert.deepEqual(getRouteAccess('/web/historias/7'), historias);
  assert.deepEqual(getRouteAccess('/web/pedidos/12'), pedidos);
  assert.deepEqual(getRouteAccess('/web/pedidos/12/'), pedidos);
  assert.deepEqual(getRouteAccess('/web/ajustes/'), ajustes);
  assert.deepEqual(getRouteAccess('/web/productosx'), { access: 'protected' });
  assert.deepEqual(getRouteAccess('/web/pedidosx'), { access: 'protected' });

  assert.equal(canAccessRoute(['perm:Web.Productos:Ver'], '/web/productos/nuevo'), true);
  assert.equal(canAccessRoute(['PERM:WEB.HISTORIAS:VER'], '/web/historias/7'), true);
  assert.equal(canAccessRoute(['perm:Web.Pedidos:Ver'], '/web/pedidos/12'), true);
  assert.equal(canAccessRoute(['PERM:WEB.AJUSTES:VER'], '/web/ajustes'), true);
  assert.equal(canAccessRoute(['perm:Web.Historias:Ver'], '/web/productos'), false);
  assert.equal(canAccessRoute(['perm:Web.Productos:Ver'], '/web/historias'), false);
  assert.equal(canAccessRoute(['perm:Web.Productos:Ver'], '/web/pedidos'), false);
  assert.equal(canAccessRoute(['perm:Web.Pedidos:Ver'], '/web/ajustes'), false);
  assert.equal(canAccessRoute(['perm:Web.Ajustes:Ver'], '/web/pedidos/12'), false);
  assert.equal(canAccessRoute(['perm:Web.Pedidos:Editar'], '/web/pedidos'), false);
  assert.equal(canAccessRoute(['perm:Web.Ajustes:Editar'], '/web/ajustes'), false);
  assert.equal(canAccessRoute(['perm:Web.Medios:Ver'], '/web/productos'), false);
});

test('hasRoutePermission is case-insensitive and denies missing permissions', () => {
  const access = getRouteAccess('/administracion/usuarios');

  assert.equal(hasRoutePermission(createPermissionSet(['PERM:ADMINISTRACION.USUARIOS:VER']), access), true);
  assert.equal(hasRoutePermission(createPermissionSet(['perm:Administracion.Roles:Ver']), access), false);
  assert.equal(hasRoutePermission(createPermissionSet([]), access), false);
});

test('canAccessRoute combines session permissions with route policy', () => {
  assert.equal(canAccessRoute(['perm:Administracion.Roles:Ver'], '/administracion/roles'), true);
  assert.equal(canAccessRoute(['perm:Administracion.Roles:Ver'], '/administracion/usuarios'), false);
  assert.equal(canAccessRoute([], '/dashboard'), true);
  assert.equal(canAccessRoute([], '/login'), true);
});
