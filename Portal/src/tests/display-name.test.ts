import assert from 'node:assert/strict';
import test from 'node:test';

import { getUserFirstName } from '@/lib/auth/display-name';

test('muestra solo el primer nombre cuando el nombre es completo', () => {
  assert.equal(getUserFirstName('María Fernanda López', 'maria@example.com'), 'María');
  assert.equal(getUserFirstName('Admin (dev)', 'admin@local'), 'Admin');
});

test('no muestra el correo cuando el nombre almacenado es un correo', () => {
  assert.equal(getUserFirstName('joya1028@gmail.com', 'joya1028@gmail.com'), 'Joya');
  assert.equal(getUserFirstName('', 'joya1028@gmail.com'), 'Joya');
  assert.equal(getUserFirstName('   ', 'ana.gomez@example.com'), 'Ana');
});

test('devuelve cadena vacía si no hay datos utilizables', () => {
  assert.equal(getUserFirstName('', ''), '');
  assert.equal(getUserFirstName(undefined, undefined), '');
});
