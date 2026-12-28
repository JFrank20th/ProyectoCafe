'use client';

import DeleteOutlineIcon from '@mui/icons-material/DeleteOutline';
import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';

import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { formatBusinessDate } from '@/lib/fechas';

export type VentaPagoRow = {
  id: string | number;
  fechaPago: string;
  metodoPago: string;
  referencia?: string | null;
  monto: number;
};

export type VentaPagosTableProps = {
  pagos: readonly VentaPagoRow[];
  onRemove?: (id: string | number) => void;
};

export function VentaPagosTable({ pagos, onRemove }: VentaPagosTableProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const ts = useTranslations('sales');
  const locale = useLocale();

  const { sortedRows: sortedPagos, sortProps: pagoSortProps } = useTableSort(pagos, {
    fecha: (pago) => pago.fechaPago,
    metodo: (pago) => pago.metodoPago,
    referencia: (pago) => pago.referencia,
    monto: (pago) => pago.monto,
  });

  if (pagos.length === 0) {
    return <Alert severity="info">{ts('noPaymentsRegistered')}</Alert>;
  }

  return (
    <TableContainer>
      <Table size="small" sx={{ minWidth: onRemove ? 680 : 640 }}>
        <TableHead>
          <TableRow>
            <SortableTableCell {...pagoSortProps('fecha')}>{tf('date')}</SortableTableCell>
            <SortableTableCell {...pagoSortProps('metodo')}>{ts('paymentMethodLabel')}</SortableTableCell>
            <SortableTableCell {...pagoSortProps('referencia')}>{tf('reference')}</SortableTableCell>
            <SortableTableCell align="right" {...pagoSortProps('monto')}>{ts('amountLabel')}</SortableTableCell>
            {onRemove ? <TableCell align="right">{tf('actions')}</TableCell> : null}
          </TableRow>
        </TableHead>
        <TableBody>
          {sortedPagos.map((pago) => (
            <TableRow key={pago.id} hover>
              <TableCell>{formatBusinessDate(locale, pago.fechaPago) || '—'}</TableCell>
              <TableCell>{pago.metodoPago}</TableCell>
              <TableCell>{pago.referencia || '-'}</TableCell>
              <TableCell align="right" sx={{ fontWeight: 600 }}>
                {new Intl.NumberFormat(locale, {
                  style: 'currency',
                  currency: 'COP',
                  maximumFractionDigits: 0,
                }).format(pago.monto)}
              </TableCell>
              {onRemove ? (
                <TableCell align="right">
                  <Button
                    size="small"
                    color="error"
                    variant="outlined"
                    aria-label={tc('delete')}
                    onClick={() => onRemove(pago.id)}
                  >
                    <DeleteOutlineIcon fontSize="small" />
                  </Button>
                </TableCell>
              ) : null}
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </TableContainer>
  );
}
