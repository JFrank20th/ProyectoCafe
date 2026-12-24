import assert from 'node:assert/strict';
import test from 'node:test';

import { compareSortRows, sortRows } from '../lib/table-sort';

type Row = {
  name: string | null;
  amount: number | null;
  date: string | null;
  active: boolean;
  code: string;
};

const rows: Row[] = [
  { name: 'Beta', amount: 20, date: '2025-02-01', active: true, code: 'L-10' },
  { name: 'alfa', amount: 100, date: '2024-12-31', active: false, code: 'L-2' },
  { name: 'Árbol', amount: null, date: null, active: true, code: 'L-1' },
];

test('sorts numbers ascending and descending', () => {
  assert.deepEqual(
    sortRows(rows, (row) => row.amount, 'asc').map((row) => row.amount),
    [20, 100, null],
  );
  assert.deepEqual(
    sortRows(rows, (row) => row.amount, 'desc').map((row) => row.amount),
    [100, 20, null],
  );
});

test('sorts dates as chronological values', () => {
  assert.deepEqual(
    sortRows(rows, (row) => row.date, 'asc').map((row) => row.date),
    ['2024-12-31', '2025-02-01', null],
  );
  assert.deepEqual(
    sortRows(rows, (row) => row.date, 'desc').map((row) => row.date),
    ['2025-02-01', '2024-12-31', null],
  );
});

test('sorts text with natural numeric collation and case insensitivity', () => {
  assert.deepEqual(
    sortRows(rows, (row) => row.code, 'asc').map((row) => row.code),
    ['L-1', 'L-2', 'L-10'],
  );
  assert.deepEqual(
    sortRows(rows, (row) => row.name, 'asc').map((row) => row.name),
    ['alfa', 'Árbol', 'Beta'],
  );
});

test('sorts booleans and keeps nulls last in both directions', () => {
  assert.deepEqual(
    sortRows(rows, (row) => row.active, 'asc').map((row) => row.active),
    [false, true, true],
  );
  assert.deepEqual(
    sortRows(rows, (row) => row.active, 'desc').map((row) => row.active),
    [true, true, false],
  );
  assert.equal(compareSortRows(rows[2], rows[0], (row) => row.date, 'desc') > 0, true);
});

test('keeps original order for ties and does not mutate input', () => {
  const original = [...rows];
  const sorted = sortRows(rows, (row) => row.active, 'asc');
  assert.deepEqual(rows, original);
  assert.deepEqual(
    sorted.map((row) => row.code),
    ['L-2', 'L-10', 'L-1'],
  );
});
