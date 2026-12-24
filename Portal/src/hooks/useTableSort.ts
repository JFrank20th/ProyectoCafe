'use client';

import { useCallback, useMemo, useRef, useState } from 'react';

import { useLocale } from '@/hooks/useTranslations';
import { sortRows, type SortAccessor, type SortDirection } from '@/lib/table-sort';

export type TableSortInitial<K extends string> = {
  key: K;
  direction?: SortDirection;
} | null;

export type UseTableSortResult<T, K extends string> = {
  sortedRows: T[];
  sortKey: K | null;
  sortDirection: SortDirection;
  requestSort: (key: K) => void;
  sortProps: (key: K) => {
    columnKey: K;
    activeKey: K | null;
    direction: SortDirection;
    onSort: (key: K) => void;
  };
};

export function useTableSort<T, K extends string>(
  rows: readonly T[],
  accessors: Record<K, SortAccessor<T>>,
  initial: TableSortInitial<K> = null,
  locale?: string,
): UseTableSortResult<T, K> {
  const currentLocale = useLocale();
  const activeLocale = locale ?? currentLocale;
  const [sortKey, setSortKey] = useState<K | null>(initial?.key ?? null);
  const [sortDirection, setSortDirection] = useState<SortDirection>(
    initial?.direction ?? 'asc',
  );

  const accessorsRef = useRef(accessors);
  accessorsRef.current = accessors;

  const sortedRows = useMemo(() => {
    if (sortKey === null) return [...rows];
    const accessor = accessorsRef.current[sortKey];
    if (!accessor) return [...rows];
    return sortRows(rows, accessor, sortDirection, activeLocale);
  }, [activeLocale, rows, sortDirection, sortKey]);

  const requestSort = useCallback((key: K) => {
    setSortKey((currentKey) => {
      if (currentKey === key) {
        setSortDirection((currentDirection) =>
          currentDirection === 'asc' ? 'desc' : 'asc',
        );
        return currentKey;
      }
      setSortDirection('asc');
      return key;
    });
  }, []);

  const sortProps = useCallback(
    (key: K) => ({
      columnKey: key,
      activeKey: sortKey,
      direction: sortDirection,
      onSort: requestSort,
    }),
    [requestSort, sortDirection, sortKey],
  );

  return {
    sortedRows,
    sortKey,
    sortDirection,
    requestSort,
    sortProps,
  };
}
