'use client';

import type { ReactNode } from 'react';

import TableCell, { type TableCellProps } from '@mui/material/TableCell';
import TableSortLabel from '@mui/material/TableSortLabel';

import type { SortDirection } from '@/lib/table-sort';

export type SortableTableCellProps<K extends string> = Omit<
  TableCellProps,
  'children' | 'sortDirection'
> & {
  columnKey: K;
  activeKey: K | null;
  direction: SortDirection;
  onSort: (key: K) => void;
  children: ReactNode;
};

export function SortableTableCell<K extends string>({
  columnKey,
  activeKey,
  direction,
  onSort,
  children,
  sx,
  ...cellProps
}: SortableTableCellProps<K>) {
  const active = activeKey === columnKey;
  const currentDirection: SortDirection = active ? direction : 'asc';

  return (
    <TableCell
      {...cellProps}
      sortDirection={active ? currentDirection : false}
      aria-sort={
        active ? (currentDirection === 'asc' ? 'ascending' : 'descending') : 'none'
      }
      sx={[{ whiteSpace: 'nowrap' }, ...(Array.isArray(sx) ? sx : [sx])]}
    >
      <TableSortLabel
        active={active}
        direction={currentDirection}
        onClick={() => onSort(columnKey)}
      >
        {children}
      </TableSortLabel>
    </TableCell>
  );
}
