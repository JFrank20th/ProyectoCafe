'use client';

import { useEffect, useMemo, useState } from 'react';

import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';

import { useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import { extractDateOnly, todayBusinessDate } from '@/lib/fechas';
import {
  loteTieneVentasActivas,
  type LoteCafeDetalle,
} from '@/lib/inventario/cafe';
import {
  LOTE_CODE_MAX_LENGTH,
  buildEditarLotePayload,
  calcularFechaVencimiento,
  resolveEditarLoteError,
  validateEditarLoteInput,
  type EditarLoteFieldErrors,
} from '@/lib/inventario/operations';

export type EditarLoteDialogProps = {
  open: boolean;
  onClose: () => void;
  lote: LoteCafeDetalle | null;
  onUpdated: (lote: LoteCafeDetalle) => void;
};

function normalizarFecha(value: string | null | undefined): string {
  return extractDateOnly(value);
}

export function EditarLoteDialog({
  open,
  onClose,
  lote,
  onUpdated,
}: EditarLoteDialogProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const ti = useTranslations('inventory');

  const [codigoLote, setCodigoLote] = useState('');
  const [fechaProduccion, setFechaProduccion] = useState('');
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [dialogError, setDialogError] = useState<string | null>(null);

  const todayIso = todayBusinessDate();

  useEffect(() => {
    if (!open) return;

    setCodigoLote(lote?.codigoLote ?? '');
    setFechaProduccion(normalizarFecha(lote?.fechaProduccion));
    setSubmitted(false);
    setSaving(false);
    setDialogError(null);
    // Solo se recargan los valores al abrir o cambiar de lote.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open, lote?.loteCafeId]);

  const validation = useMemo(
    () => validateEditarLoteInput({ codigoLote, fechaProduccion }, todayIso),
    [codigoLote, fechaProduccion, todayIso],
  );
  const fechaVencimiento = useMemo(
    () => calcularFechaVencimiento(fechaProduccion.trim()),
    [fechaProduccion],
  );

  function closeDialog() {
    if (saving) return;
    onClose();
  }

  function codigoHelperText(error?: EditarLoteFieldErrors['codigoLote']): string | undefined {
    if (!error) return undefined;

    return error === 'required'
      ? ti('lotCodeRequired')
      : ti('lotCodeTooLong', { max: LOTE_CODE_MAX_LENGTH });
  }

  function fechaHelperText(error?: EditarLoteFieldErrors['fechaProduccion']): string | undefined {
    if (!error) return undefined;

    switch (error) {
      case 'required':
        return ti('productionDateRequired');
      case 'futureDate':
        return ti('productionDateFuture');
      default:
        return ti('invalidDate');
    }
  }

  async function submit() {
    if (!lote || saving) return;

    setSubmitted(true);
    setDialogError(null);

    const currentValidation = validateEditarLoteInput(
      { codigoLote, fechaProduccion },
      todayIso,
    );
    if (Object.keys(currentValidation).length > 0) {
      setDialogError(ti('editLoteValidationSummary'));
      return;
    }

    setSaving(true);

    try {
      const updated = await apiFetch<LoteCafeDetalle>(
        `/api/v1/inventario/lotes/${lote.loteCafeId}`,
        {
          method: 'PUT',
          body: JSON.stringify(
            buildEditarLotePayload({ codigoLote, fechaProduccion }),
          ),
        },
      );

      onUpdated(updated);
      onClose();
    } catch (requestError) {
      setDialogError(
        resolveEditarLoteError(requestError, ti('editLoteError'), {
          conflict: ti('conflictError'),
          forbidden: ti('forbiddenError'),
          notFound: ti('notFoundError'),
          validation: ti('editLoteValidationSummary'),
        }),
      );
    } finally {
      setSaving(false);
    }
  }

  const fieldErrors = submitted ? validation : {};
  const canSubmit = !saving && Boolean(lote);
  const tieneVentasActivas = lote ? loteTieneVentasActivas(lote) : false;

  return (
    <Dialog open={open} onClose={closeDialog} fullWidth maxWidth="sm">
      <DialogTitle>
        {ti('editLoteTitle', { code: lote?.codigoLote ?? '' })}
      </DialogTitle>
      <DialogContent dividers>
        <Stack spacing={2} sx={{ pt: 1 }}>
          {tieneVentasActivas ? (
            <Alert severity="warning">
              {ti('editLoteActiveSalesWarning')}
            </Alert>
          ) : null}

          {dialogError ? <Alert severity="error">{dialogError}</Alert> : null}

          <TextField
            required
            label={tf('lotCode')}
            value={codigoLote}
            onChange={(event) => setCodigoLote(event.target.value)}
            error={Boolean(fieldErrors.codigoLote)}
            helperText={codigoHelperText(fieldErrors.codigoLote)}
            disabled={saving}
            fullWidth
            autoFocus
            slotProps={{ htmlInput: { maxLength: LOTE_CODE_MAX_LENGTH } }}
          />

          <TextField
            required
            label={tf('productionDate')}
            type="date"
            value={fechaProduccion}
            onChange={(event) => setFechaProduccion(event.target.value)}
            error={Boolean(fieldErrors.fechaProduccion)}
            helperText={fechaHelperText(fieldErrors.fechaProduccion)}
            disabled={saving}
            fullWidth
            slotProps={{
              inputLabel: { shrink: true },
              htmlInput: { max: todayIso },
            }}
          />

          <TextField
            label={tf('expirationDate')}
            type="date"
            value={fechaVencimiento}
            helperText={ti('editLoteExpirationHelp')}
            fullWidth
            slotProps={{
              inputLabel: { shrink: true },
              htmlInput: { readOnly: true },
            }}
          />
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={closeDialog} disabled={saving}>
          {tc('cancel')}
        </Button>
        <Button
          variant="contained"
          onClick={() => void submit()}
          disabled={!canSubmit}
        >
          {saving ? ti('editLoteSaving') : ti('editLoteSubmit')}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
