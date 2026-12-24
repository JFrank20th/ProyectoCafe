import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import test from 'node:test';

import { NAV, filterVisibleNavItems } from '@/lib/navigation';
import { DASHBOARD_ROUTE, HOME_ROUTE } from '@/lib/routes';

function readPortalSource(path: string) {
  return readFileSync(join(process.cwd(), path), 'utf8');
}

function readDirectorySources(path: string) {
  return readdirSync(join(process.cwd(), path))
    .filter((entry) => entry.endsWith('.ts') || entry.endsWith('.tsx'))
    .map((entry) => ({
      path: `${path}/${entry}`,
      source: readPortalSource(`${path}/${entry}`),
    }));
}

const dashboardPageSource = readPortalSource('src/app/dashboard/page.tsx');
const dashboardLayoutSource = readPortalSource('src/app/dashboard/layout.tsx');
const dashboardSources = [
  { path: 'src/app/dashboard/page.tsx', source: dashboardPageSource },
  ...readDirectorySources('src/components/dashboard'),
  ...readDirectorySources('src/lib/dashboard'),
];

test('dashboard page renders the implemented dashboard view instead of a placeholder', () => {
  assert.doesNotMatch(dashboardPageSource, /return\s+null/);
  assert.match(dashboardPageSource, /DashboardView/);
  assert.match(dashboardPageSource, /@\/components\/dashboard\/dashboard-view/);
});

test('dashboard stays inside the authenticated shell', () => {
  assert.match(dashboardLayoutSource, /requireServerSession/);
  assert.match(dashboardLayoutSource, /DASHBOARD_ROUTE/);
});

test('dashboard does not use demo data, mocks, random values or TODO placeholders', () => {
  for (const { path, source } of dashboardSources) {
    assert.doesNotMatch(source, /\bmock\b/i, `${path} contiene mock`);
    assert.doesNotMatch(source, /\bdummy\b/i, `${path} contiene dummy`);
    assert.doesNotMatch(source, /\bfaker\b/i, `${path} contiene faker`);
    assert.doesNotMatch(source, /Math\.random\s*\(/, `${path} genera valores aleatorios`);
    assert.doesNotMatch(source, /\bTODO\b/, `${path} contiene TODO`);
    assert.doesNotMatch(source, /\bFIXME\b/, `${path} contiene FIXME`);
  }
});

test('dashboard is the authenticated landing route', () => {
  assert.equal(HOME_ROUTE, DASHBOARD_ROUTE);

  const main = NAV.find((section) => section.labelKey === 'main');
  assert.ok(main);

  const visible = filterVisibleNavItems([], [], main.items);
  assert.deepEqual(visible, [{ labelKey: 'dashboard', href: DASHBOARD_ROUTE }]);
});

test('dashboard does not require administration permissions', () => {
  const allItems = NAV.flatMap((section) => filterVisibleNavItems([], [], section.items));
  const dashboardItems = allItems.filter((item) => item.href === DASHBOARD_ROUTE);

  assert.equal(dashboardItems.length, 1);
});

test('los cuatro idiomas incluyen el namespace dashboard con las mismas claves', () => {
  const languages = ['es', 'en', 'pt', 'fr'] as const;

  const keysByLanguage = languages.map((language) => {
    const raw = readPortalSource(`messages/${language}.json`);
    const messages = JSON.parse(raw) as { dashboard?: Record<string, string> };
    assert.ok(messages.dashboard, `Falta el namespace dashboard en ${language}.json`);
    return Object.keys(messages.dashboard).sort();
  });

  const [baseKeys, ...otherKeys] = keysByLanguage;
  for (const keys of otherKeys) {
    assert.deepEqual(keys, baseKeys);
  }

  for (const required of [
    'title',
    'subtitle',
    'period7d',
    'period30d',
    'period90d',
    'periodMonth',
    'periodCustom',
    'periodAll',
    'dateFrom',
    'dateTo',
    'refresh',
    'lastUpdated',
    'noComparison',
    'retry',
    'forbidden',
    'viewModule',
  ]) {
    assert.ok(baseKeys.includes(required), `Falta la clave dashboard.${required}`);
  }
});
