'use client';

import { useEffect, useState } from 'react';

import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogContentText from '@mui/material/DialogContentText';
import DialogTitle from '@mui/material/DialogTitle';

import { useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import {
  catalogoCompraCafePath,
  type CatalogoCompraCafeKind,
} from '@/lib/compras/catalogos';
import { resolveInventoryError } from '@/lib/inventario/operations';

export type CompraCatalogoDeleteItem = {
  id: number;
  label: string;
};

export type CompraCatalogoDeleteDialogProps = {
  kind: CatalogoCompraCafeKind;
  open: boolean;
  item: CompraCatalogoDeleteItem | null;
  onClose: () => void;
  onDeleted: (item: CompraCatalogoDeleteItem) => void;
};

export function CompraCatalogoDeleteDialog({
  kind,
  open,
  item,
  onClose,
  onDeleted,
}: CompraCatalogoDeleteDialogProps) {
  const tc = useTranslations('common');
  const tco = useTranslations('compras');

  const [deleting, setDeleting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!open) return;

    setDeleting(false);
    setError(null);
  }, [item, kind, open]);

  function closeDialog() {
    if (deleting) return;
    onClose();
  }

  async function confirmDelete() {
    if (!item || deleting) return;

    setDeleting(true);
    setError(null);

    try {
      await apiFetch<void>(`${catalogoCompraCafePath(kind)}/${item.id}`, {
        method: 'DELETE',
      });
      onDeleted(item);
      onClose();
    } catch (requestError) {
      setError(
        resolveInventoryError(requestError, tco('errorDeletingCatalog'), {
          conflict: tco('conflictError'),
          forbidden: tco('forbiddenError'),
          notFound: tco('notFoundError'),
        }),
      );
    } finally {
      setDeleting(false);
    }
  }

  const title =
    kind === 'caficultor'
      ? tco('deleteCaficultorTitle')
      : kind === 'tipoCompra'
        ? tco('deleteTipoCompraTitle')
        : kind === 'variedad'
          ? tco('deleteVariedadTitle')
          : tco('deleteIncentivoTitle');

  return (
    <Dialog open={open} onClose={closeDialog} fullWidth maxWidth="xs">
      <DialogTitle>{title}</DialogTitle>
      <DialogContent>
        <Alert severity="warning" sx={{ mb: 2 }}>
          {tco('deleteCatalogRestriction')}
        </Alert>
        <DialogContentText>
          {tco('deleteCatalogBody', { name: item?.label ?? '' })}
        </DialogContentText>
        {error ? (
          <Alert severity="error" sx={{ mt: 2 }}>
            {error}
          </Alert>
        ) : null}
      </DialogContent>
      <DialogActions>
        <Button onClick={closeDialog} disabled={deleting}>
          {tc('cancel')}
        </Button>
        <Button
          color="error"
          variant="contained"
          onClick={() => void confirmDelete()}
          disabled={deleting || !item}
        >
          {tc('delete')}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
