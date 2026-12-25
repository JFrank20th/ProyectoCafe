import assert from 'node:assert/strict';
import test from 'node:test';

import {
  NAV,
  canSeeItem,
  filterVisibleNavItems,
  findBreadcrumbMatch,
  type NavItem,
} from '@/lib/navigation';
import {
  ADMIN_USUARIOS_REVISION_ROUTE,
  COMPRAS_CAFE_ROUTE,
  COSTOS_ROUTE,
  DASHBOARD_ROUTE,
  HOME_ROUTE,
  INVENTARIO_CAFE_ROUTE,
  WEB_AJUSTES_ROUTE,
  WEB_HISTORIAS_ROUTE,
  WEB_PEDIDOS_ROUTE,
  WEB_PRODUCTOS_ROUTE,
} from '@/lib/routes';

test('dashboard is visible for authenticated users without permissions', () => {
  const main = NAV.find((section) => section.labelKey === 'main');
  assert.ok(main);

  const visible = filterVisibleNavItems([], [], main.items);

  assert.deepEqual(visible, [{ labelKey: 'dashboard', href: DASHBOARD_ROUTE }]);
});

test('administration section is hidden when the user has no administration permissions', () => {
  const administration = NAV.find((section) => section.labelKey === 'administration');
  assert.ok(administration);

  const visible = filterVisibleNavItems([], [], administration.items);

  assert.deepEqual(visible, []);
});

test('users and roles are shown independently according to permissions', () => {
  const administration = NAV.find((section) => section.labelKey === 'administration');
  assert.ok(administration);

  const onlyUsers = filterVisibleNavItems(
    [],
    ['perm:Administracion.Usuarios:Ver'],
    administration.items,
  );

  assert.equal(onlyUsers.length, 1);
  assert.deepEqual(onlyUsers[0].items?.map((item) => item.labelKey), [
    'usuarios',
    'revisionAccesos',
  ]);
  assert.equal(onlyUsers[0].items?.[1]?.href, ADMIN_USUARIOS_REVISION_ROUTE);

  const onlyRoles = filterVisibleNavItems(
    [],
    ['PERM:ADMINISTRACION.ROLES:VER'],
    administration.items,
  );

  assert.deepEqual(onlyRoles[0].items?.map((item) => item.labelKey), ['roles']);
});

test('finished coffee inventory is shown with any inventory catalog read permission', () => {
  const inventory = NAV.find((section) => section.labelKey === 'inventario');
  assert.ok(inventory);

  assert.deepEqual(filterVisibleNavItems([], [], inventory.items), []);

  for (const permission of [
    'PERM:INVENTARIO.LOTES:VER',
    'perm:Inventario.Presentaciones:Ver',
    'perm:Inventario.TiposCafe:Ver',
  ]) {
    const visible = filterVisibleNavItems([], [permission], inventory.items);

    assert.equal(visible.length, 1);
    assert.equal(visible[0].labelKey, 'inventarioCafe');
    assert.equal(visible[0].href, INVENTARIO_CAFE_ROUTE);
  }

  assert.deepEqual(
    filterVisibleNavItems([], ['perm:Inventario.Existencias:Ver'], inventory.items),
    [],
  );

  // Variedades y tipos de proceso se administran en Compras: no abren Café tostado.
  assert.deepEqual(
    filterVisibleNavItems([], ['perm:Compras.Variedades:Ver'], inventory.items),
    [],
  );
  assert.deepEqual(
    filterVisibleNavItems([], ['perm:Compras.Tipos:Ver'], inventory.items),
    [],
  );
});

test('coffee purchases are shown with any purchases read permission', () => {
  const compras = NAV.find((section) => section.labelKey === 'compras');
  assert.ok(compras);

  assert.deepEqual(filterVisibleNavItems([], [], compras.items), []);

  for (const permission of [
    'PERM:COMPRAS.COMPRAS:VER',
    'perm:Compras.Caficultores:Ver',
    'perm:Compras.Tipos:Ver',
    'perm:Compras.Variedades:Ver',
  ]) {
    const visible = filterVisibleNavItems([], [permission], compras.items);

    assert.equal(visible.length, 1);
    assert.equal(visible[0].labelKey, 'comprasCafe');
    assert.equal(visible[0].href, COMPRAS_CAFE_ROUTE);
  }

  assert.deepEqual(
    filterVisibleNavItems([], ['perm:Compras.Secado:Crear'], compras.items),
    [],
  );
  assert.deepEqual(
    filterVisibleNavItems([], ['perm:Compras.Inventario:Crear'], compras.items),
    [],
  );
});

test('costs are shown with profitability, sellers or commissions read permission', () => {
  const costos = NAV.find((section) => section.labelKey === 'costos');
  assert.ok(costos);

  assert.deepEqual(filterVisibleNavItems([], [], costos.items), []);

  for (const permission of [
    'PERM:COSTOS.RENTABILIDAD:VER',
    'perm:Ventas.Vendedores:Ver',
    'perm:Ventas.Comisiones:Ver',
  ]) {
    const visible = filterVisibleNavItems([], [permission], costos.items);

    assert.equal(visible.length, 1);
    assert.equal(visible[0].labelKey, 'costos');
    assert.equal(visible[0].href, COSTOS_ROUTE);
  }

  assert.deepEqual(
    filterVisibleNavItems([], ['perm:Costos.Lotes:Ver'], costos.items),
    [],
  );
});

test('navigation filters by role when an item declares one', () => {
  const item: NavItem = { labelKey: 'adminOnly', href: '/admin', roles: ['Admin'] };
  const permissionSet = new Set<string>();

  assert.equal(canSeeItem(['Admin'], permissionSet, item), true);
  assert.equal(canSeeItem(['User'], permissionSet, item), false);
});

test('navigation role filters accept custom roles and ignore casing', () => {
  const item: NavItem = {
    labelKey: 'support',
    href: '/soporte',
    roles: ['Soporte administrativo'],
  };
  const permissionSet = new Set<string>();

  assert.equal(canSeeItem([' soporte ADMINISTRATIVO '], permissionSet, item), true);
  assert.equal(canSeeItem(['Consulta'], permissionSet, item), false);
});

test('role matches never bypass backend permission requirements', () => {
  const item: NavItem = {
    labelKey: 'roles',
    href: '/administracion/roles',
    roles: ['Soporte administrativo'],
    permissions: ['perm:Administracion.Roles:Ver'],
  };

  assert.equal(canSeeItem(['Soporte administrativo'], new Set<string>(), item), false);
  assert.equal(
    canSeeItem(
      ['Soporte administrativo'],
      new Set(['perm:administracion.roles:ver']),
      item,
    ),
    true,
  );
});

test('home route points to the dashboard', () => {
  assert.equal(HOME_ROUTE, '/dashboard');
  assert.equal(DASHBOARD_ROUTE, HOME_ROUTE);
});

test('navigation sections keep the expected order with ventas right after dashboard', () => {
  assert.deepEqual(
    NAV.map((section) => section.labelKey),
    ['main', 'ventas', 'inventario', 'compras', 'costos', 'web', 'administration'],
  );

  const sectionLabelKeys = NAV.flatMap((section) =>
    section.items.map((item) => item.labelKey),
  );

  assert.equal(sectionLabelKeys[0], 'dashboard');
  assert.equal(sectionLabelKeys[1], 'ventasCafe');

  assert.ok(
    sectionLabelKeys.indexOf('ventasCafe') < sectionLabelKeys.indexOf('inventarioCafe'),
  );
  assert.ok(
    sectionLabelKeys.indexOf('ventasCafe') < sectionLabelKeys.indexOf('comprasCafe'),
  );
});

test('web section exposes products, stories, orders and settings according to their permissions', () => {
  const web = NAV.find((section) => section.labelKey === 'web');
  assert.ok(web);

  assert.deepEqual(filterVisibleNavItems([], [], web.items), []);

  const onlyProducts = filterVisibleNavItems([], ['perm:Web.Productos:Ver'], web.items);
  assert.deepEqual(
    onlyProducts.map((item) => ({ labelKey: item.labelKey, href: item.href })),
    [{ labelKey: 'productosWeb', href: WEB_PRODUCTOS_ROUTE }],
  );

  const onlyStories = filterVisibleNavItems([], ['PERM:WEB.HISTORIAS:VER'], web.items);
  assert.deepEqual(
    onlyStories.map((item) => ({ labelKey: item.labelKey, href: item.href })),
    [{ labelKey: 'historiasWeb', href: WEB_HISTORIAS_ROUTE }],
  );

  const onlyOrders = filterVisibleNavItems([], ['perm:Web.Pedidos:Ver'], web.items);
  assert.deepEqual(
    onlyOrders.map((item) => ({ labelKey: item.labelKey, href: item.href })),
    [{ labelKey: 'pedidosWeb', href: WEB_PEDIDOS_ROUTE }],
  );

  const onlySettings = filterVisibleNavItems([], ['perm:Web.Ajustes:Ver'], web.items);
  assert.deepEqual(
    onlySettings.map((item) => ({ labelKey: item.labelKey, href: item.href })),
    [{ labelKey: 'ajustesWeb', href: WEB_AJUSTES_ROUTE }],
  );

  assert.deepEqual(
    filterVisibleNavItems([], ['perm:Web.Medios:Ver'], web.items),
    [],
  );

  assert.deepEqual(
    filterVisibleNavItems([], ['perm:Web.Pedidos:Editar', 'perm:Web.Ajustes:Editar'], web.items),
    [],
  );
});

test('findBreadcrumbMatch resuelve rutas web y sus subrutas', () => {
  assert.deepEqual(findBreadcrumbMatch('/web/productos'), {
    sectionLabelKey: 'web',
    itemLabelKey: 'productosWeb',
    trailLabelKeys: [],
  });

  assert.deepEqual(findBreadcrumbMatch('/web/productos/12'), {
    sectionLabelKey: 'web',
    itemLabelKey: 'productosWeb',
    trailLabelKeys: [],
  });

  assert.deepEqual(findBreadcrumbMatch('/web/historias/nuevo'), {
    sectionLabelKey: 'web',
    itemLabelKey: 'historiasWeb',
    trailLabelKeys: [],
  });

  assert.deepEqual(findBreadcrumbMatch('/web/pedidos'), {
    sectionLabelKey: 'web',
    itemLabelKey: 'pedidosWeb',
    trailLabelKeys: [],
  });

  assert.deepEqual(findBreadcrumbMatch('/web/pedidos/42'), {
    sectionLabelKey: 'web',
    itemLabelKey: 'pedidosWeb',
    trailLabelKeys: [],
  });

  assert.deepEqual(findBreadcrumbMatch('/web/ajustes'), {
    sectionLabelKey: 'web',
    itemLabelKey: 'ajustesWeb',
    trailLabelKeys: [],
  });
});

test('findBreadcrumbMatch resuelve rutas, subrutas y rutas anidadas', () => {
  assert.deepEqual(findBreadcrumbMatch('/dashboard'), {
    sectionLabelKey: 'main',
    itemLabelKey: 'dashboard',
    trailLabelKeys: [],
  });

  assert.deepEqual(findBreadcrumbMatch('/dashboard/ventas'), {
    sectionLabelKey: 'ventas',
    itemLabelKey: 'ventasCafe',
    trailLabelKeys: [],
  });

  assert.deepEqual(findBreadcrumbMatch('/costos/lotes/12'), {
    sectionLabelKey: 'costos',
    itemLabelKey: 'costos',
    trailLabelKeys: [],
  });

  assert.deepEqual(findBreadcrumbMatch('/administracion/usuarios'), {
    sectionLabelKey: 'administration',
    itemLabelKey: 'usuarios',
    trailLabelKeys: ['seguridad'],
  });

  assert.deepEqual(findBreadcrumbMatch('/administracion/usuarios/revision'), {
    sectionLabelKey: 'administration',
    itemLabelKey: 'revisionAccesos',
    trailLabelKeys: ['seguridad'],
  });

  assert.equal(findBreadcrumbMatch('/ruta-desconocida'), null);
});
