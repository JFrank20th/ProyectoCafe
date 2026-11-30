import assert from 'node:assert/strict';
import test from 'node:test';

import { sanitizeFontFamily, UI_CONFIG_DEFAULTS } from '@/lib/ui-config/defaults';
import { buildTypography } from '@/theme/berry/typography';

test('las fuentes heredadas caen en Montserrat', () => {
  const legacyValues = [
    `'Roboto', sans-serif`,
    `'Inter', sans-serif`,
    `'Poppins', sans-serif`,
    `'Montserrat', sans-serif`,
    '',
  ];

  for (const legacy of legacyValues) {
    assert.equal(sanitizeFontFamily(legacy), UI_CONFIG_DEFAULTS.fontFamily);
  }
});

test('la familia base de marca se conserva y los valores inválidos se normalizan', () => {
  assert.equal(sanitizeFontFamily(UI_CONFIG_DEFAULTS.fontFamily), UI_CONFIG_DEFAULTS.fontFamily);
  assert.equal(sanitizeFontFamily(null), UI_CONFIG_DEFAULTS.fontFamily);
  assert.equal(sanitizeFontFamily(42), UI_CONFIG_DEFAULTS.fontFamily);
});

test('la tipografía asigna Fraunces, Montserrat y Bricolage por rol', () => {
  const typography = buildTypography(UI_CONFIG_DEFAULTS.fontFamily);

  assert.match(typography.h1.fontFamily, /font-brand-display/);
  assert.match(typography.h2.fontFamily, /font-brand-display/);
  assert.match(typography.body1.fontFamily, /font-brand-body/);
  assert.match(typography.button.fontFamily, /font-brand-body/);
  assert.match(typography.h6.fontFamily, /font-brand-label/);
  assert.match(typography.overline.fontFamily, /font-brand-label/);
});
