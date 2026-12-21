'use client';

import { useEffect, useId, useState } from 'react';

import PaymentIcon from '@mui/icons-material/Payment';
import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import FormControl from '@mui/material/FormControl';
import InputLabel from '@mui/material/InputLabel';
import MenuItem from '@mui/material/MenuItem';
import Select, { type SelectChangeEvent } from '@mui/material/Select';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';

import { useTranslations } from '@/hooks/useTranslations';
import {
  METODOS_PAGO_VENTA,
  validatePagoVentaInput,
  type CreatePagoVentaPayload,
} from '@/lib/ventas/ventas';

export type VentaPagoDraft = {
  monto: string;
  fecha: string;
  metodo: string;
  referencia: string;
};

export const VENTA_PAGO_DRAFT_VACIO: VentaPagoDraft = {
  monto: '',
  fecha: '',
  metodo: 'Efectivo',
  referencia: '',
};

export type VentaPagoFormProps = {
  saldoPendiente: number;
  onRegister: (pago: CreatePagoVentaPayload) => Promise<void> | void;
  disabled?: boolean;
  submitLabel?: string;
  successMessage?: string;
  noBalanceMessage?: string;
  resetKey?: string | number;
  onDraftChange?: (draft: VentaPagoDraft) => void;
};

export function VentaPagoForm({
  saldoPendiente,
  onRegister,
  disabled = false,
  submitLabel,
  successMessage,
  noBalanceMessage,
  resetKey,
  onDraftChange,
}: VentaPagoFormProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const ts = useTranslations('sales');

  const [monto, setMonto] = useState('');
  const [fecha, setFecha] = useState('');
  const [metodo, setMetodo] = useState('Efectivo');
  const [referencia, setReferencia] = useState('');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const metodoPagoLabelId = useId();

  useEffect(() => {
    setMonto('');
    setFecha('');
    setMetodo('Efectivo');
    setReferencia('');
    setSaving(false);
    setError(null);
    setSuccess(null);
  }, [resetKey]);

  useEffect(() => {
    onDraftChange?.({ monto, fecha, metodo, referencia });
  }, [monto, fecha, metodo, referencia, onDraftChange]);

  const paymentDisabled = disabled || saving || saldoPendiente <= 0;

  async function submitPayment() {
    if (saving || disabled || saldoPendiente <= 0) return;
    setError(null);
    setSuccess(null);

    const validation = validatePagoVentaInput(monto, saldoPendiente, fecha);
    if (validation === 'invalid') {
      setError(ts('paymentAmountInvalid'));
      return;
    }
    if (validation === 'exceeds') {
      setError(ts('paymentExceedsBalance'));
      return;
    }
    if (validation === 'dateRequired') {
      setError(ts('paymentDateRequired'));
      return;
    }
    if (validation === 'dateInvalid') {
      setError(ts('paymentDateFuture'));
      return;
    }

    setSaving(true);
    try {
      await onRegister({
        monto: Number(monto.trim()),
        fechaPago: new Date(fecha).toISOString(),
        metodoPago: metodo,
        referencia: referencia.trim() || null,
      });
      setSuccess(successMessage ?? ts('paymentRegisteredSuccess'));
      setMonto('');
      setReferencia('');
    } catch (requestError) {
      setError(
        requestError instanceof Error ? requestError.message : ts('ventaRegisterError'),
      );
    } finally {
      setSaving(false);
    }
  }

  return (
    <>
      {error ? <Alert severity="error" sx={{ mb: 1 }}>{error}</Alert> : null}
      {success ? <Alert severity="success" sx={{ mb: 1 }}>{success}</Alert> : null}
      {saldoPendiente <= 0 ? (
        <Alert severity="info">{noBalanceMessage ?? ts('paymentAlreadyPaid')}</Alert>
      ) : (
        <Stack
          direction={{ xs: 'column', sm: 'row' }}
          spacing={2}
          useFlexGap
          flexWrap="wrap"
          alignItems="center"
        >
          <TextField
            size="small"
            type="number"
            label={ts('amountLabel')}
            value={monto}
            onChange={(event) => setMonto(event.target.value)}
            disabled={paymentDisabled}
            sx={{ minWidth: 140 }}
          />
          <TextField
            required
            size="small"
            type="date"
            label={tf('date')}
            value={fecha}
            onChange={(event) => setFecha(event.target.value)}
            slotProps={{ inputLabel: { shrink: true } }}
            disabled={paymentDisabled}
            sx={{ minWidth: 160 }}
          />
          <FormControl size="small" sx={{ minWidth: 180 }} disabled={paymentDisabled}>
            <InputLabel id={metodoPagoLabelId}>{ts('paymentMethodLabel')}</InputLabel>
            <Select
              labelId={metodoPagoLabelId}
              label={ts('paymentMethodLabel')}
              value={metodo}
              onChange={(event: SelectChangeEvent) => setMetodo(event.target.value)}
            >
              {METODOS_PAGO_VENTA.map((metodoPago) => (
                <MenuItem key={metodoPago} value={metodoPago}>
                  {metodoPago}
                </MenuItem>
              ))}
            </Select>
          </FormControl>
          <TextField
            size="small"
            label={tf('reference')}
            value={referencia}
            onChange={(event) => setReferencia(event.target.value)}
            disabled={paymentDisabled}
            sx={{ minWidth: 180 }}
          />
          <Button
            variant="contained"
            startIcon={<PaymentIcon />}
            onClick={() => void submitPayment()}
            disabled={paymentDisabled}
          >
            {saving ? tc('saving') : submitLabel ?? ts('registerPayment')}
          </Button>
        </Stack>
      )}
    </>
  );
}
