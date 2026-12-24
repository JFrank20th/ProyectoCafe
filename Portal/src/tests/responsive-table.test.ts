import assert from 'node:assert/strict';
import { createElement, Fragment, type ReactNode } from 'react';
import { renderToStaticMarkup } from 'react-dom/server';
import test from 'node:test';

import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';

import {
  ResponsiveTable,
  type ResponsiveTableProps,
} from '@/components/ui/responsive-table';

const h = createElement;

function responsiveTable(
  props: Omit<ResponsiveTableProps, 'children'>,
  children: ReactNode,
) {
  return createElement(ResponsiveTable, props, children);
}

test('responsive table renders an accordion card per row next to the desktop table', () => {
  const html = renderToStaticMarkup(
    responsiveTable(
      { summaryColumns: [0, 2] },
      h(
        Table,
        { size: 'small' },
        h(
          TableHead,
          null,
          h(
            TableRow,
            null,
            h(TableCell, null, 'Codigo'),
            h(TableCell, null, 'Cliente'),
            h(TableCell, null, 'Estado'),
            h(TableCell, null, 'Acciones'),
          ),
        ),
        h(
          TableBody,
          null,
          h(
            TableRow,
            { key: 'row-1' },
            h(TableCell, null, 'L-001'),
            h(TableCell, null, 'Cliente Uno'),
            h(TableCell, null, 'Activo'),
            h(TableCell, null, 'Editar'),
          ),
        ),
      ),
    ),
  );

  assert.ok(html.includes('MuiTable-root'));
  assert.ok(html.includes('MuiAccordion-root'));
  assert.match(html, /aria-expanded="false"/);
  assert.ok(html.includes('L-001'));
  assert.ok(html.includes('Cliente Uno'));
  assert.ok(html.includes('Estado'));
  assert.ok(html.includes('Editar'));
});

test('responsive table combines grouped header labels and preserves row cells', () => {
  const html = renderToStaticMarkup(
    responsiveTable(
      { summaryColumns: [0] },
      h(
        Table,
        { size: 'small' },
        h(
          TableHead,
          null,
          h(
            TableRow,
            null,
            h(TableCell, { rowSpan: 2 }, 'Lote'),
            h(TableCell, { colSpan: 2 }, 'Ingresos'),
          ),
          h(
            TableRow,
            null,
            h(TableCell, null, 'Actual'),
            h(TableCell, null, 'Simulado'),
          ),
        ),
        h(
          TableBody,
          null,
          h(
            TableRow,
            { key: 'row-1' },
            h(TableCell, null, 'L-001'),
            h(TableCell, null, '$ 100'),
            h(TableCell, null, '$ 120'),
            h(Fragment, null),
          ),
        ),
      ),
    ),
  );

  assert.ok(html.includes('Ingresos · Actual'));
  assert.ok(html.includes('Ingresos · Simulado'));
  assert.ok(html.includes('$ 100'));
  assert.ok(html.includes('$ 120'));
});

test('responsive table supports custom summary rows for editable tables', () => {
  const html = renderToStaticMarkup(
    responsiveTable(
      {
        renderSummary: (rowIndex: number) =>
          rowIndex === 0 ? 'Resumen personalizado' : null,
      },
      h(
        Table,
        { size: 'small' },
        h(
          TableHead,
          null,
          h(TableRow, null, h(TableCell, null, 'Campo')),
        ),
        h(
          TableBody,
          null,
          h(
            TableRow,
            { key: 'row-1' },
            h(TableCell, null, 'Valor editable'),
          ),
        ),
      ),
    ),
  );

  assert.ok(html.includes('Resumen personalizado'));
  assert.ok(html.includes('Valor editable'));
});
