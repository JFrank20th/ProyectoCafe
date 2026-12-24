export type SortDirection = 'asc' | 'desc';

export type SortValue = string | number | boolean | Date | null | undefined;

export type SortAccessor<T> = (row: T) => SortValue;

function isEmptySortValue(value: SortValue): boolean {
  if (value === null || value === undefined) return true;
  if (typeof value === 'string') return value.trim() === '';
  if (typeof value === 'number') return Number.isNaN(value);
  if (value instanceof Date) return Number.isNaN(value.getTime());
  return false;
}

/**
 * Compara dos valores de forma uniforme según su tipo:
 * números (incluyendo montos), fechas, booleanos y texto con orden natural.
 */
export function compareSortValues(a: SortValue, b: SortValue, locale = 'es'): number {
  if (typeof a === 'number' && typeof b === 'number') {
    return a - b;
  }
  if (a instanceof Date && b instanceof Date) {
    return a.getTime() - b.getTime();
  }
  if (typeof a === 'boolean' && typeof b === 'boolean') {
    return Number(a) - Number(b);
  }
  return String(a).localeCompare(String(b), locale, { numeric: true, sensitivity: 'base' });
}

/**
 * Compara dos filas usando un accesor. Los valores vacíos/nulos se ubican
 * siempre al final, sin importar la dirección de ordenamiento.
 */
export function compareSortRows<T>(
  a: T,
  b: T,
  accessor: SortAccessor<T>,
  direction: SortDirection,
  locale = 'es',
): number {
  const valueA = accessor(a);
  const valueB = accessor(b);
  const emptyA = isEmptySortValue(valueA);
  const emptyB = isEmptySortValue(valueB);

  if (emptyA && emptyB) return 0;
  if (emptyA) return 1;
  if (emptyB) return -1;

  const result = compareSortValues(valueA, valueB, locale);
  return direction === 'asc' ? result : -result;
}

/**
 * Retorna una copia ordenada de las filas sin mutar la colección original.
 * El ordenamiento es estable: los empates conservan el orden de entrada.
 */
export function sortRows<T>(
  rows: readonly T[],
  accessor: SortAccessor<T>,
  direction: SortDirection,
  locale = 'es',
): T[] {
  return rows
    .map((row, index) => ({ row, index }))
    .sort((left, right) => {
      const result = compareSortRows(left.row, right.row, accessor, direction, locale);
      return result !== 0 ? result : left.index - right.index;
    })
    .map((entry) => entry.row);
}
