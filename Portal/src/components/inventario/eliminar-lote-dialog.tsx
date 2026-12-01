'use client';

import { useEffect, useState } from 'react';

import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';

import { useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import type { LoteCafeResumen } from '@/lib/inventario/cafe';
import { resolveInventoryError } from '@/lib/inventario/operations';

export type EliminarLoteDialogProps = {
  open: boolean;
  onClose: () => void;
  lote: LoteCafeResumen | null;
  onDeleted: (lote: LoteCafeResumen) => void;
};

export function EliminarLoteDialog({
  open,
  onClose,
  lote,
  onDeleted,
}: EliminarLoteDialogProps) {
  const tc = useTranslations('common');
  const ti = useTranslations('inventory');

  const [deleting, setDeleting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!open) return;
    setDeleting(false);
    setError(null);
  }, [open]);

  async function confirmDelete() {
    if (!lote || deleting) return;

    setDeleting(true);
    setError(null);

    try {
      await apiFetch<void>(`/api/v1/inventario/lotes/${lote.loteCafeId}`, {
        method: 'DELETE',
      });
      onDeleted(lote);
      onClose();
    } catch (requestError) {
      setError(
        resolveInventoryError(requestError, ti('deleteLoteError'), {
          conflict: ti('conflictError'),
          forbidden: ti('forbiddenError'),
          notFound: ti('notFoundError'),
        }),
      );
    } finally {
      setDeleting(false);
    }
  }

  return (
    <Dialog open={open} onClose={onClose} fullWidth maxWidth="sm">
      <DialogTitle>{ti('deleteLoteTitle')}</DialogTitle>
      <DialogContent dividers>
        <Stack spacing={2}>
          <Typography variant="body2">
            {ti('deleteLoteBody', { code: lote?.codigoLote ?? '' })}
          </Typography>
          <Alert severity="warning">{ti('deleteLoteWarning')}</Alert>
          {error ? <Alert severity="error">{error}</Alert> : null}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose} disabled={deleting}>
          {tc('cancel')}
        </Button>
        <Button
          color="error"
          variant="contained"
          onClick={() => void confirmDelete()}
          disabled={deleting}
        >
          {deleting ? ti('deletingLote') : ti('deleteLoteConfirm')}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
