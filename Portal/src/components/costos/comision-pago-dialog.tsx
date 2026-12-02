'use client';

import { useEffect, useState } from 'react';

import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';

import { useTranslations } from '@/hooks/useTranslations';
import { pagarComision } from '@/lib/costos/api';
import { todayIsoDate } from '@/lib/costos/format';
import type { ComisionVenta } from '@/lib/ventas/comisiones';

export type ComisionPagoDialogProps = {
  open: boolean;
  comision: ComisionVenta | null;
  onClose: () => void;
  onPaid: () => void;
};

export function ComisionPagoDialog({
  open,
  comision,
  onClose,
  onPaid,
}: ComisionPagoDialogProps) {
  const tc = useTranslations('common');
  const t = useTranslations('costos');

  const [fechaPago, setFechaPago] = useState(todayIsoDate());
  const [referenciaPago, setReferenciaPago] = useState('');
  const [observacion, setObservacion] = useState('');
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [dialogError, setDialogError] = useState<string | null>(null);

  useEffect(() => {
    if (!open) return;
    setFechaPago(todayIsoDate());
    setReferenciaPago('');
    setObservacion('');
    setSubmitted(false);
    setSaving(false);
    setDialogError(null);
  }, [open, comision?.comisionVentaId]);

  const dateInvalid = submitted && (!fechaPago || fechaPago > todayIsoDate());

  function closeDialog() {
    if (saving) return;
    onClose();
  }

  async function submit() {
    if (!comision || saving) return;

    setSubmitted(true);
    setDialogError(null);

    if (!fechaPago || fechaPago > todayIsoDate()) {
      setDialogError(t('fieldInvalid'));
      return;
    }

    setSaving(true);
    try {
      await pagarComision(comision.comisionVentaId, {
        fechaPago,
        referenciaPago: referenciaPago.trim() || null,
        observacion: observacion.trim() || null,
      });
      onPaid();
      onClose();
    } catch (requestError) {
      setDialogError(
        requestError instanceof Error ? requestError.message : t('errorPayingComision'),
      );
    } finally {
      setSaving(false);
    }
  }

  return (
    <Dialog open={open} onClose={closeDialog} fullWidth maxWidth="sm">
      <DialogTitle>{t('payComisionTitle')}</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          {dialogError ? <Alert severity="error">{dialogError}</Alert> : null}
          {comision ? (
            <Alert severity="info">
              #{comision.numeroVenta ?? comision.ventaId} · {comision.vendedorNombreAplicado}
            </Alert>
          ) : null}

          <TextField
            required
            type="date"
            label={t('payDate')}
            value={fechaPago}
            onChange={(event) => setFechaPago(event.target.value)}
            error={dateInvalid}
            helperText={dateInvalid ? t('fieldInvalid') : undefined}
            disabled={saving}
            fullWidth
            slotProps={{ inputLabel: { shrink: true } }}
          />

          <TextField
            label={t('payReference')}
            value={referenciaPago}
            onChange={(event) => setReferenciaPago(event.target.value)}
            disabled={saving}
            fullWidth
            slotProps={{ htmlInput: { maxLength: 100 } }}
          />

          <TextField
            label={t('payObservation')}
            value={observacion}
            onChange={(event) => setObservacion(event.target.value)}
            disabled={saving}
            fullWidth
            multiline
            minRows={2}
            slotProps={{ htmlInput: { maxLength: 250 } }}
          />
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={closeDialog} disabled={saving}>
          {tc('cancel')}
        </Button>
        <Button variant="contained" onClick={() => void submit()} disabled={saving}>
          {saving ? t('saving') : t('markPaid')}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
