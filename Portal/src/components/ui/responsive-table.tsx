'use client';

import React, {
  Children,
  Fragment,
  isValidElement,
  useId,
  type ReactElement,
  type ReactNode,
} from 'react';

import Accordion from '@mui/material/Accordion';
import AccordionDetails from '@mui/material/AccordionDetails';
import AccordionSummary from '@mui/material/AccordionSummary';
import Box from '@mui/material/Box';
import Checkbox from '@mui/material/Checkbox';
import FormControl from '@mui/material/FormControl';
import IconButton from '@mui/material/IconButton';
import InputLabel from '@mui/material/InputLabel';
import MenuItem from '@mui/material/MenuItem';
import Select from '@mui/material/Select';
import Stack from '@mui/material/Stack';
import TableBody from '@mui/material/TableBody';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Typography from '@mui/material/Typography';

import { IconArrowDown, IconArrowUp, IconChevronDown } from '@tabler/icons-react';

import { useTranslations } from '@/hooks/useTranslations';
import type { SortDirection } from '@/lib/table-sort';

type AnyElement = ReactElement<Record<string, unknown>>;

export type ResponsiveTableProps = {
  children?: ReactNode;
  /** Column indices shown in the collapsed accordion card header on small screens. */
  summaryColumns?: readonly number[];
  /** Optional accessible label for the mobile list region. */
  mobileAriaLabel?: string;
  /** Optional custom collapsed summary per rendered row (for rows with form controls). */
  renderSummary?: (rowIndex: number) => ReactNode;
};

type HeaderInfo = {
  label: ReactNode;
  hasLabel: boolean;
  sort?: {
    columnKey: string | number;
    activeKey: string | number | null;
    direction: SortDirection;
    onSort: (key: string | number) => void;
  };
};

function flattenChildren(node: ReactNode): ReactNode[] {
  const result: ReactNode[] = [];

  Children.forEach(node, (child) => {
    if (Array.isArray(child)) {
      result.push(...flattenChildren(child));
    } else if (isValidElement(child) && child.type === Fragment) {
      result.push(...flattenChildren((child.props as { children?: ReactNode }).children));
    } else if (child !== null && child !== undefined && typeof child !== 'boolean') {
      result.push(child);
    }
  });

  return result;
}

function isCheckboxNode(node: ReactNode): boolean {
  return isValidElement(node) && node.type === Checkbox;
}

function asElement(node: ReactNode): AnyElement | null {
  return isValidElement(node) ? (node as AnyElement) : null;
}

function extractHeaderInfo(cellNode: ReactNode): HeaderInfo | null {
  const cell = asElement(cellNode);
  if (!cell) return null;

  const props = cell.props;
  let label = props.children as ReactNode;

  // SortableTableCell keeps the visible label in its own children.
  if (typeof props.onSort === 'function' && 'columnKey' in props) {
    const sort = {
      columnKey: props.columnKey as string | number,
      activeKey: (props.activeKey ?? null) as string | number | null,
      direction: (props.direction ?? 'asc') as SortDirection,
      onSort: props.onSort as (key: string | number) => void,
    };
    return {
      label,
      hasLabel: label !== null && label !== undefined && label !== '' && !isCheckboxNode(label),
      sort,
    };
  }

  // In case a label is wrapped in a single child element holding children.
  if (isCheckboxNode(label)) {
    label = null;
  }

  return {
    label,
    hasLabel: label !== null && label !== undefined && label !== '' && !isCheckboxNode(label),
  };
}

function getCellContent(cellNode: ReactNode): ReactNode {
  const cell = asElement(cellNode);
  if (!cell) return null;
  return cell.props.children as ReactNode;
}

function getCellColSpan(cellNode: ReactNode): number {
  const cell = asElement(cellNode);
  if (!cell) return 1;
  const colSpan = cell.props.colSpan;
  return typeof colSpan === 'number' ? colSpan : 1;
}

function getCellKey(cellNode: ReactNode, fallback: number): string | number {
  const cell = asElement(cellNode);
  if (cell && cell.key !== null && cell.key !== undefined) return cell.key;
  return fallback;
}

type GridSlot = {
  cell: AnyElement;
};

function combineLabels(labels: ReactNode[]): ReactNode {
  const meaningful = labels.filter(
    (label) => label !== null && label !== undefined && label !== '' && !isCheckboxNode(label),
  );
  if (meaningful.length === 0) return null;
  if (meaningful.length === 1) return meaningful[0];
  if (meaningful.every((label) => typeof label === 'string' || typeof label === 'number')) {
    return meaningful.join(' · ');
  }
  return (
    <>
      {meaningful.map((label, index) => (
        <Fragment key={index}>
          {index > 0 ? ' · ' : null}
          {label}
        </Fragment>
      ))}
    </>
  );
}

function parseHeaders(headElement: AnyElement): HeaderInfo[] {
  const headRows = flattenChildren(headElement.props.children as ReactNode)
    .map(asElement)
    .filter((element): element is AnyElement => element?.type === TableRow);

  if (headRows.length === 0) return [];

  const grid: (GridSlot | undefined)[][] = [];
  let columnCount = 0;

  headRows.forEach((row, rowIndex) => {
    if (!grid[rowIndex]) grid[rowIndex] = [];
    const cells = flattenChildren(row.props.children as ReactNode)
      .map(asElement)
      .filter((element): element is AnyElement => element !== null);
    let columnIndex = 0;

    for (const cell of cells) {
      while (grid[rowIndex][columnIndex] !== undefined) columnIndex += 1;

      const rowSpan = Math.max(1, Number(cell.props.rowSpan ?? 1) || 1);
      const colSpan = Math.max(1, Number(cell.props.colSpan ?? 1) || 1);

      for (let r = rowIndex; r < rowIndex + rowSpan; r += 1) {
        if (!grid[r]) grid[r] = [];
        for (let c = columnIndex; c < columnIndex + colSpan; c += 1) {
          grid[r][c] = { cell };
        }
      }

      columnCount = Math.max(columnCount, columnIndex + colSpan);
      columnIndex += colSpan;
    }
  });

  const headers: HeaderInfo[] = [];
  for (let columnIndex = 0; columnIndex < columnCount; columnIndex += 1) {
    const uniqueCells: AnyElement[] = [];
    for (let rowIndex = 0; rowIndex < grid.length; rowIndex += 1) {
      const slot = grid[rowIndex]?.[columnIndex];
      if (slot && !uniqueCells.includes(slot.cell)) uniqueCells.push(slot.cell);
    }
    if (uniqueCells.length === 0) {
      headers.push({ label: null, hasLabel: false });
      continue;
    }

    let sort: HeaderInfo['sort'];
    for (const cell of uniqueCells) {
      const info = extractHeaderInfo(cell);
      if (info?.sort) {
        sort = info.sort;
        break;
      }
    }

    const labels = uniqueCells.map((cell) => cell.props.children as ReactNode);
    const label = combineLabels(labels);
    headers.push({
      label,
      hasLabel: label !== null && label !== undefined && label !== '',
      sort,
    });
  }

  return headers;
}

export function ResponsiveTable({
  children,
  summaryColumns = [0],
  mobileAriaLabel,
  renderSummary,
}: ResponsiveTableProps) {
  const tc = useTranslations('common');
  const sortSelectId = useId();

  const topLevel = flattenChildren(children);
  const tableElement = topLevel.map(asElement).find((element) => element !== null) ?? null;

  if (!tableElement) {
    return <>{children}</>;
  }

  const tableProps = tableElement.props;
  const tableAriaLabel =
    (typeof tableProps['aria-label'] === 'string' ? tableProps['aria-label'] : undefined) ??
    mobileAriaLabel;

  const tableChildren = flattenChildren(tableProps.children as ReactNode);
  const headElement =
    tableChildren.map(asElement).find((element) => element?.type === TableHead) ?? null;
  const bodyElement =
    tableChildren.map(asElement).find((element) => element?.type === TableBody) ?? null;

  const headers = headElement ? parseHeaders(headElement) : [];

  const rowNodes = bodyElement
    ? flattenChildren(bodyElement.props.children as ReactNode).filter(
        (node) => asElement(node)?.type === TableRow,
      )
    : [];

  const sortableHeaders = headers.filter((header) => header.sort);
  const activeSort = sortableHeaders[0]?.sort ?? null;
  const activeSortKey = activeSort?.activeKey ?? null;
  const sortDirection = activeSort?.direction ?? 'asc';
  const onSort = activeSort?.onSort;

  const summaryIndices = summaryColumns.filter(
    (index) => index >= 0 && index < headers.length,
  );

  return (
    <>
      <TableContainer
        role={tableAriaLabel ? 'region' : undefined}
        aria-label={tableAriaLabel}
        tabIndex={tableAriaLabel ? 0 : undefined}
        sx={{ display: { xs: 'none', md: 'block' }, overflowX: 'auto', minWidth: 0 }}
      >
        {children}
      </TableContainer>

      <Box
        role={tableAriaLabel ? 'region' : undefined}
        aria-label={tableAriaLabel}
        sx={{ display: { xs: 'block', md: 'none' }, minWidth: 0 }}
      >
        {sortableHeaders.length > 0 && onSort && activeSort ? (
          <Stack
            direction="row"
            spacing={1}
            alignItems="center"
            sx={{ mb: 1.5, minWidth: 0 }}
          >
            <FormControl size="small" sx={{ flex: 1, minWidth: 0 }}>
              <InputLabel id={sortSelectId} shrink>
                {tc('sortBy')}
              </InputLabel>
              <Select
                labelId={sortSelectId}
                label={tc('sortBy')}
                value={activeSortKey ?? ''}
                onChange={(event) => onSort(event.target.value)}
                notched
              >
                <MenuItem value="" disabled>
                  {tc('sortBy')}
                </MenuItem>
                {sortableHeaders.map((header, index) => {
                  const sort = header.sort;
                  if (!sort) return null;
                  return (
                    <MenuItem
                      key={`${String(sort.columnKey)}-${index}`}
                      value={String(sort.columnKey)}
                    >
                      {header.label}
                    </MenuItem>
                  );
                })}
              </Select>
            </FormControl>
            <IconButton
              size="small"
              aria-label={
                sortDirection === 'asc' ? tc('sortAscending') : tc('sortDescending')
              }
              disabled={activeSortKey === null || activeSortKey === undefined}
              onClick={() => {
                if (activeSortKey !== null && activeSortKey !== undefined) {
                  onSort(activeSortKey);
                }
              }}
              sx={{
                border: '1px solid',
                borderColor: 'divider',
                borderRadius: 1.5,
                flexShrink: 0,
              }}
            >
              {sortDirection === 'asc' ? (
                <IconArrowUp size={18} />
              ) : (
                <IconArrowDown size={18} />
              )}
            </IconButton>
          </Stack>
        ) : null}

        <Stack spacing={1.25} sx={{ minWidth: 0 }}>
          {rowNodes.map((rowNode, rowIndex) => {
            const rowElement = asElement(rowNode);
            if (!rowElement) return null;
            const cells = flattenChildren(rowElement.props.children as ReactNode);
            const rowKey =
              rowElement.key !== null && rowElement.key !== undefined
                ? String(rowElement.key)
                : rowIndex;

            // Rows that are actually a single full-width message (e.g. empty states).
            if (
              cells.length === 1 &&
              headers.length > 1 &&
              getCellColSpan(cells[0]) > 1
            ) {
              return (
                <Box
                  key={rowKey}
                  sx={{
                    border: '1px solid',
                    borderColor: 'divider',
                    borderRadius: 2,
                    p: 1.5,
                    typography: 'body2',
                    overflowWrap: 'anywhere',
                    minWidth: 0,
                  }}
                >
                  {getCellContent(cells[0])}
                </Box>
              );
            }

            const summaryContent: {
              index: number;
              content: ReactNode;
              key: string | number;
            }[] = [];

            if (renderSummary) {
              const custom = renderSummary(rowIndex);
              if (custom !== null && custom !== undefined) {
                summaryContent.push({ index: 0, content: custom, key: 'summary' });
              }
            } else {
              for (const columnIndex of summaryIndices) {
                const cell = cells[columnIndex];
                if (cell === undefined || cell === null) continue;
                const content = getCellContent(cell);
                if (content === null || content === undefined) continue;
                summaryContent.push({
                  index: summaryContent.length,
                  content,
                  key: getCellKey(cell, columnIndex),
                });
              }

              if (summaryContent.length === 0) {
                const firstIndex = cells.findIndex((cell) => getCellContent(cell) !== null);
                if (firstIndex >= 0) {
                  const first = cells[firstIndex];
                  summaryContent.push({
                    index: 0,
                    content: getCellContent(first),
                    key: getCellKey(first, firstIndex),
                  });
                }
              }
            }

            return (
              <Accordion
                key={rowKey}
                disableGutters
                variant="outlined"
                sx={{
                  borderRadius: 2,
                  minWidth: 0,
                  '&:before': { display: 'none' },
                  '&.Mui-expanded': { margin: '0' },
                }}
              >
                <AccordionSummary
                  expandIcon={<IconChevronDown size={18} />}
                  sx={{
                    minHeight: 52,
                    px: 1.5,
                    minWidth: 0,
                    '& .MuiAccordionSummary-content': {
                      my: 1,
                      minWidth: 0,
                      overflow: 'hidden',
                    },
                    '& .MuiAccordionSummary-content.Mui-expanded': {
                      my: 1,
                    },
                    '& .MuiAccordionSummary-expandIconWrapper': {
                      flexShrink: 0,
                    },
                  }}
                >
                  <Box
                    component="span"
                    sx={{
                      display: 'flex',
                      flexDirection: 'column',
                      gap: 0.5,
                      minWidth: 0,
                      width: '100%',
                    }}
                  >
                    {summaryContent.map((item, itemIndex) => (
                      <Box
                        component="span"
                        key={item.key}
                        sx={{
                          display: 'flex',
                          flexWrap: 'wrap',
                          alignItems: 'center',
                          gap: 0.75,
                          minWidth: 0,
                          typography: itemIndex === 0 ? 'subtitle2' : 'body2',
                          fontWeight: itemIndex === 0 ? 600 : 400,
                          color: itemIndex === 0 ? 'text.primary' : 'text.secondary',
                          overflowWrap: 'anywhere',
                          '& > *': { maxWidth: '100%' },
                          '& .MuiChip-root': { height: 'auto', maxWidth: '100%' },
                          '& .MuiChip-label': {
                            whiteSpace: 'normal',
                            overflowWrap: 'anywhere',
                          },
                        }}
                      >
                        {item.content}
                      </Box>
                    ))}
                  </Box>
                </AccordionSummary>

                <AccordionDetails
                  sx={{
                    px: 1.5,
                    pt: 1.5,
                    pb: 1.5,
                    borderTop: '1px solid',
                    borderColor: 'divider',
                    minWidth: 0,
                    overflowWrap: 'anywhere',
                    '& .MuiTypography-root': {
                      whiteSpace: 'normal',
                      overflowWrap: 'anywhere',
                    },
                    '& .MuiChip-root': { height: 'auto', maxWidth: '100%' },
                    '& .MuiChip-label': {
                      whiteSpace: 'normal',
                      overflowWrap: 'anywhere',
                    },
                    '& .MuiStack-root': { flexWrap: 'wrap' },
                    '& .MuiFormControl-root': {
                      maxWidth: '100%',
                      minWidth: '0 !important',
                    },
                    '& .MuiTextField-root': {
                      maxWidth: '100%',
                      minWidth: '0 !important',
                    },
                    '& .MuiInputBase-root': { maxWidth: '100%' },
                  }}
                >
                  <Stack spacing={1.5} sx={{ minWidth: 0 }}>
                    {cells.map((cell, cellIndex) => {
                      const header = headers[cellIndex];
                      const content = getCellContent(cell);
                      const startsSpan = getCellColSpan(cell) > 1;
                      if (startsSpan && cellIndex > 0 && !headers[cellIndex]) {
                        return null;
                      }
                      return (
                        <Box
                          key={getCellKey(cell, cellIndex)}
                          sx={{ minWidth: 0 }}
                        >
                          {header?.hasLabel ? (
                            <Typography
                              variant="caption"
                              color="text.secondary"
                              sx={{ display: 'block', mb: 0.25, fontWeight: 500 }}
                            >
                              {header.label}
                            </Typography>
                          ) : null}
                          <Box
                            sx={{
                              typography: 'body2',
                              minWidth: 0,
                              overflowWrap: 'anywhere',
                              wordBreak: 'break-word',
                            }}
                          >
                            {content}
                          </Box>
                        </Box>
                      );
                    })}
                  </Stack>
                </AccordionDetails>
              </Accordion>
            );
          })}
        </Stack>
      </Box>
    </>
  );
}
