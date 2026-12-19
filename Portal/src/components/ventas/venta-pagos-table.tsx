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

import { useLocale, useTranslations } from '@/hooks/useTranslations';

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

  if (pagos.length === 0) {
    return <Alert severity="info">{ts('noPaymentsRegistered')}</Alert>;
  }

  return (
    <TableContainer>
      <Table size="small" sx={{ minWidth: onRemove ? 680 : 640 }}>
        <TableHead>
          <TableRow>
            <TableCell>{tf('date')}</TableCell>
            <TableCell>{ts('paymentMethodLabel')}</TableCell>
            <TableCell>{tf('reference')}</TableCell>
            <TableCell align="right">{ts('amountLabel')}</TableCell>
            {onRemove ? <TableCell align="right">{tf('actions')}</TableCell> : null}
          </TableRow>
        </TableHead>
        <TableBody>
          {pagos.map((pago) => (
            <TableRow key={pago.id} hover>
              <TableCell>{new Date(pago.fechaPago).toLocaleString(locale)}</TableCell>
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
