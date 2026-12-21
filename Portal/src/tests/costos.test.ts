import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import test from 'node:test';

import { buildRentabilidadResumenQuery, RENTABILIDAD_RESUMEN_PATH } from '@/lib/costos/api';
import { formatCop, formatKg, formatPercent } from '@/lib/costos/format';
import {
  buildCostosUrl,
  getAvailableConfigSubsections,
  getAvailableCostosSections,
  parseConfigSubsection,
  parseCostosSection,
  resolveConfigSubsection,
  resolveCostosSection,
  type CostosPermissions,
} from '@/lib/costos/navegacion';
import { parseDecimalInput, toDateInputValue } from '@/lib/costos/operations';
import { etapaCostoKey } from '@/lib/costos/types';

function readMessages(locale: string): Record<string, Record<string, string>> {
  return JSON.parse(
    readFileSync(join(process.cwd(), 'messages', `${locale}.json`), 'utf8'),
  ) as Record<string, Record<string, string>>;
}

test('parseDecimalInput accepts comma decimals and rejects empty or invalid values', () => {
  assert.equal(parseDecimalInput(' 12,5 '), 12.5);
  assert.equal(parseDecimalInput('0'), 0);
  assert.equal(parseDecimalInput(''), null);
  assert.equal(parseDecimalInput('abc'), null);
});

test('toDateInputValue keeps the ISO business date without time', () => {
  assert.equal(toDateInputValue('2026-12-02T00:00:00'), '2026-12-02');
  assert.equal(toDateInputValue(null), '');
  assert.equal(toDateInputValue('sin-fecha'), '');
});

test('cost formatting uses COP, kilograms and percentages', () => {
  const cop = formatCop('es', 1234.5);
  assert.match(cop, /1\.?234,50/);
  assert.match(cop, /COP|\$/);

  assert.equal(formatKg('es', 67.984), '67,984 kg');
  assert.equal(formatPercent('es', 84.98), '84,98 %');
});

test('stage key helper covers the stage enum', () => {
  assert.equal(etapaCostoKey(1), 'etapaProduccion');
  assert.equal(etapaCostoKey(2), 'etapaComercializacion');
});

test('costos translations exist in the four languages with the same keys', () => {
  const reference = readMessages('es').costos;
  const referenceKeys = Object.keys(reference).sort();

  for (const locale of ['en', 'pt', 'fr']) {
    const messages = readMessages(locale);
    assert.deepEqual(
      Object.keys(messages.costos).sort(),
      referenceKeys,
      `costos keys differ in ${locale}.json`,
    );
    assert.ok(messages.navigation.costos, `navigation.costos missing in ${locale}.json`);
  }

  for (const key of [
    'tabConfiguracion',
    'subTabVendedores',
    'subTabComisiones',
    'simuladorAccordionTitle',
    'firstStepConfigTitle',
    'rawMaterialAutomatic',
    'additionalExpenses',
    'costTotalLot',
  ]) {
    assert.ok(reference[key], `missing costos.${key} in es.json`);
  }

  for (const removedKey of [
    'conceptosTitle',
    'tarifasTitle',
    'parametrosTitle',
    'subTabCostos',
    'plantillaButton',
    'prepararCatalogoRecomendado',
    'comoSeCalcula',
    'tarifaVigente',
    'definirTarifa',
    'reglasAlertasTitle',
    'umbralVariacionHelp',
    'calculoBasePorKgProducido',
  ]) {
    assert.equal(reference[removedKey], undefined, `costos.${removedKey} should be removed`);
  }
});

const noPermissions: CostosPermissions = {
  canViewRentabilidad: false,
  canViewVendedores: false,
  canViewComisiones: false,
};

test('las secciones y subsecciones de costos visibles dependen de los permisos', () => {
  assert.deepEqual(getAvailableCostosSections(noPermissions), []);
  assert.deepEqual(getAvailableConfigSubsections(noPermissions), []);

  assert.deepEqual(
    getAvailableCostosSections({ ...noPermissions, canViewRentabilidad: true }),
    ['resumen', 'lotes'],
  );
  assert.deepEqual(
    getAvailableCostosSections({ ...noPermissions, canViewVendedores: true }),
    ['configuracion'],
  );
  assert.deepEqual(
    getAvailableConfigSubsections({ ...noPermissions, canViewComisiones: true }),
    ['comisiones'],
  );
  assert.deepEqual(
    getAvailableConfigSubsections({
      ...noPermissions,
      canViewVendedores: true,
    }),
    ['comisiones'],
  );
});

test('la sección y subsección pedidas caen a la primera disponible', () => {
  const rentabilidadYComisiones = {
    ...noPermissions,
    canViewRentabilidad: true,
    canViewComisiones: true,
  };

  assert.equal(parseCostosSection('lotes'), 'lotes');
  assert.equal(parseCostosSection('otra'), null);
  assert.equal(parseConfigSubsection('comisiones'), 'comisiones');
  assert.equal(parseConfigSubsection('costos'), null);
  assert.equal(parseConfigSubsection('otra'), null);

  assert.equal(
    resolveCostosSection(
      'configuracion',
      getAvailableCostosSections(rentabilidadYComisiones),
    ),
    'configuracion',
  );
  assert.equal(
    resolveCostosSection(
      'lotes',
      getAvailableCostosSections({ ...noPermissions, canViewComisiones: true }),
    ),
    'configuracion',
  );
  assert.equal(resolveCostosSection('resumen', []), null);

  assert.equal(
    resolveConfigSubsection(
      'comisiones',
      getAvailableConfigSubsections({ ...noPermissions, canViewComisiones: true }),
    ),
    'comisiones',
  );
  assert.equal(resolveConfigSubsection('comisiones', []), null);
});

test('la URL de costos sincroniza sección y subsección conservando otros parámetros', () => {
  assert.equal(
    buildCostosUrl('/costos', '', 'resumen', null),
    '/costos?seccion=resumen',
  );
  assert.equal(
    buildCostosUrl(
      '/costos',
      'seccion=resumen&config=costos&origen=alerta',
      'configuracion',
      'comisiones',
    ),
    '/costos?seccion=configuracion&config=comisiones&origen=alerta',
  );
  assert.equal(
    buildCostosUrl('/costos', 'seccion=configuracion&config=comisiones', 'lotes', 'comisiones'),
    '/costos?seccion=lotes',
  );
});

test('la página de costos agrupa Resumen, Lotes y Configuración de comisiones y monta el simulador al expandir', () => {
  const pageSource = readFileSync(
    join(process.cwd(), 'src', 'app', 'costos', 'page.tsx'),
    'utf8',
  );

  assert.match(pageSource, /ResumenRentabilidadPanel/);
  assert.match(pageSource, /LotesRentabilidadPanel/);
  assert.match(pageSource, /VendedoresPanel/);
  assert.match(pageSource, /ReglasComisionPanel/);
  assert.match(pageSource, /ComisionesPanel/);
  assert.doesNotMatch(pageSource, /ConceptosCostoPanel/);
  assert.doesNotMatch(pageSource, /ParametrosCosteoPanel/);
  assert.doesNotMatch(pageSource, /TarifasCostoPanel/);
  assert.doesNotMatch(pageSource, /Costos\.Conceptos/);
  assert.doesNotMatch(pageSource, /config=costos/);
  assert.match(pageSource, /<Accordion/);
  assert.match(pageSource, /expanded=\{simuladorOpen\}/);
  assert.match(pageSource, /simuladorOpen \? \(/);
  assert.match(pageSource, /<\/Accordion>/);
  assert.doesNotMatch(pageSource, /value="conceptos"/);
  assert.doesNotMatch(pageSource, /value="simulador"/);
  assert.match(pageSource, /searchParams\.get\('seccion'\)/);
  assert.match(pageSource, /searchParams\.get\('config'\)/);
  assert.match(pageSource, /history\.replaceState/);
  assert.match(pageSource, /router\.replace/);
});

test('no quedan componentes ni helpers de conceptos, tarifas, parámetros o estimados', () => {
  for (const path of [
    ['src', 'components', 'costos', 'conceptos-costo-panel.tsx'],
    ['src', 'components', 'costos', 'concepto-costo-dialog.tsx'],
    ['src', 'components', 'costos', 'tarifas-costo-panel.tsx'],
    ['src', 'components', 'costos', 'tarifa-costo-dialog.tsx'],
    ['src', 'components', 'costos', 'parametros-costeo-panel.tsx'],
    ['src', 'components', 'costos', 'panel-estimado-real.tsx'],
    ['src', 'lib', 'costos', 'catalogo.ts'],
  ]) {
    assert.equal(existsSync(join(process.cwd(), ...path)), false, path.join('/'));
  }
});

test('la sección Lotes solicita lotes sin ventas y arma la query del resumen', () => {
  assert.equal(buildRentabilidadResumenQuery(), RENTABILIDAD_RESUMEN_PATH);
  assert.equal(
    buildRentabilidadResumenQuery('2026-11'),
    `${RENTABILIDAD_RESUMEN_PATH}?periodo=2026-11`,
  );
  assert.equal(
    buildRentabilidadResumenQuery('2026-11', true),
    `${RENTABILIDAD_RESUMEN_PATH}?periodo=2026-11&incluirSinVentas=true`,
  );
  assert.equal(
    buildRentabilidadResumenQuery(null, true),
    `${RENTABILIDAD_RESUMEN_PATH}?incluirSinVentas=true`,
  );

  const panelSource = readFileSync(
    join(process.cwd(), 'src', 'components', 'costos', 'lotes-rentabilidad-panel.tsx'),
    'utf8',
  );
  assert.match(panelSource, /incluirSinVentas:\s*true/);
});
