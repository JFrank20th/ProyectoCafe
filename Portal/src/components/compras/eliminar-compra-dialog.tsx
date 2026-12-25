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
import {
  COMPRAS_CAFE_PATH,
  motivoBloqueoEliminacionKey,
  type CompraCafeDetalle,
} from '@/lib/compras/cafe';
import { resolveInventoryError } from '@/lib/inventario/operations';

export type EliminarCompraDialogProps = {
  open: boolean;
  compra: CompraCafeDetalle | null;
  onClose: () => void;
  onDeleted: (compra: CompraCafeDetalle) => void;
};

export function EliminarCompraDialog({
  open,
  compra,
  onClose,
  onDeleted,
}: EliminarCompraDialogProps) {
  const tc = useTranslations('common');
  const tco = useTranslations('compras');

  const [deleting, setDeleting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!open) return;
    setDeleting(false);
    setError(null);
  }, [compra?.compraCafeId, open]);

  function closeDialog() {
    if (deleting) return;
    onClose();
  }

  async function confirmDelete() {
    if (!compra || deleting || !compra.puedeEliminarse) return;

    setDeleting(true);
    setError(null);

    try {
      await apiFetch<void>(`${COMPRAS_CAFE_PATH}/${compra.compraCafeId}`, {
        method: 'DELETE',
      });
      onDeleted(compra);
      onClose();
    } catch (requestError) {
      setError(
        resolveInventoryError(requestError, tco('errorDeletingCompra'), {
          conflict: tco('deleteCompraConflict'),
          forbidden: tco('forbiddenError'),
          notFound: tco('notFoundError'),
        }),
      );
    } finally {
      setDeleting(false);
    }
  }

  return (
    <Dialog open={open} onClose={closeDialog} fullWidth maxWidth="sm">
      <DialogTitle>
        {tco('deleteCompraTitle', {
          numero: compra?.numeroCompra ?? '',
        })}
      </DialogTitle>
      <DialogContent dividers>
        <Stack spacing={2}>
          <Typography variant="body2">
            {tco('deleteCompraBody', {
              numero: compra?.numeroCompra ?? '',
            })}
          </Typography>
          <Alert severity="warning">{tco('deleteCompraWarning')}</Alert>
          {compra && !compra.puedeEliminarse ? (
            <Alert severity="error">
              {tco(
                motivoBloqueoEliminacionKey(compra.motivoBloqueoEliminacion),
              )}
            </Alert>
          ) : compra ? (
            <Typography variant="body2" color="text.secondary">
              {tco('deleteCompraAvailableHint')}
            </Typography>
          ) : null}
          {error ? <Alert severity="error">{error}</Alert> : null}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={closeDialog} disabled={deleting}>
          {tc('cancel')}
        </Button>
        <Button
          color="error"
          variant="contained"
          onClick={() => void confirmDelete()}
          disabled={deleting || !compra || !compra.puedeEliminarse}
        >
          {deleting ? tco('deletingCompra') : tco('deleteCompraConfirm')}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
