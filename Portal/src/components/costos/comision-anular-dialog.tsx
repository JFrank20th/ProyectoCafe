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
import Typography from '@mui/material/Typography';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { anularComision } from '@/lib/costos/api';
import { formatCop } from '@/lib/costos/format';
import type { ComisionVenta } from '@/lib/ventas/comisiones';

export type ComisionAnularDialogProps = {
  open: boolean;
  comision: ComisionVenta | null;
  onClose: () => void;
  onAnnulled: () => void;
};

export function ComisionAnularDialog({
  open,
  comision,
  onClose,
  onAnnulled,
}: ComisionAnularDialogProps) {
  const tc = useTranslations('common');
  const t = useTranslations('costos');
  const locale = useLocale();

  const [motivo, setMotivo] = useState('');
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [dialogError, setDialogError] = useState<string | null>(null);

  useEffect(() => {
    if (!open) return;
    setMotivo('');
    setSubmitted(false);
    setSaving(false);
    setDialogError(null);
  }, [open, comision?.comisionVentaId]);

  const motivoError = submitted
    ? !motivo.trim()
      ? t('annulReasonRequired')
      : motivo.trim().length > 250
        ? t('annulReasonMax')
        : undefined
    : undefined;

  function closeDialog() {
    if (saving) return;
    onClose();
  }

  async function submit() {
    if (!comision || saving) return;

    setSubmitted(true);
    setDialogError(null);

    const normalized = motivo.trim();
    if (!normalized || normalized.length > 250) return;

    setSaving(true);
    try {
      await anularComision(comision.comisionVentaId, normalized);
      onAnnulled();
      onClose();
    } catch (requestError) {
      setDialogError(
        requestError instanceof Error ? requestError.message : t('errorAnnullingComision'),
      );
    } finally {
      setSaving(false);
    }
  }

  return (
    <Dialog open={open} onClose={closeDialog} fullWidth maxWidth="sm">
      <DialogTitle>{t('annulComisionTitle')}</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          {dialogError ? <Alert severity="error">{dialogError}</Alert> : null}
          {comision ? (
            <Alert severity="warning">
              <Stack spacing={0.25}>
                <Typography variant="body2" sx={{ fontWeight: 600 }}>
                  #{comision.numeroVenta ?? comision.ventaId} ·{' '}
                  {comision.vendedorNombreAplicado}
                </Typography>
                <Typography variant="body2">
                  {t('commissionAmount')}: {formatCop(locale, comision.monto, 2)}
                </Typography>
              </Stack>
            </Alert>
          ) : null}

          <TextField
            autoFocus
            required
            label={t('annulReason')}
            value={motivo}
            onChange={(event) => setMotivo(event.target.value)}
            error={Boolean(motivoError)}
            helperText={motivoError}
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
        <Button color="error" variant="contained" onClick={() => void submit()} disabled={saving}>
          {saving ? t('saving') : t('confirmAnnul')}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
