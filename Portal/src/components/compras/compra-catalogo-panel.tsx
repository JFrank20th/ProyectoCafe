'use client';

import { useEffect, useState } from 'react';

import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Chip from '@mui/material/Chip';
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Typography from '@mui/material/Typography';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import {
  estadoCatalogoCompraKey,
  formatCop,
  formatFechaHora,
  formatPorcentaje,
  modalidadIncentivoKey,
  type IncentivoCompraCafe,
  type TipoCompraCafe,
  type VariedadCafe,
} from '@/lib/compras/cafe';
import {
  catalogoCompraCafePath,
  toIncentivoCompraCafeRow,
  toTipoCompraCafeRow,
  toVariedadCafeRow,
  type CatalogoCompraCafeKind,
  type CatalogoCompraCafeRow,
} from '@/lib/compras/catalogos';
import { estadoCatalogoColor } from '@/lib/inventario/cafe';
import { resolveInventoryError } from '@/lib/inventario/operations';

import { CompraCatalogoDeleteDialog } from './compra-catalogo-delete-dialog';
import {
  CompraCatalogoDialog,
  type CompraCatalogoSaved,
} from './compra-catalogo-dialog';

export type CompraCatalogoPanelProps = {
  kind: Exclude<CatalogoCompraCafeKind, 'caficultor'>;
  canView: boolean;
  canCreate: boolean;
  canEdit: boolean;
  canDelete: boolean;
  refreshToken?: number;
};

export function CompraCatalogoPanel({
  kind,
  canView,
  canCreate,
  canEdit,
  canDelete,
  refreshToken = 0,
}: CompraCatalogoPanelProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const tco = useTranslations('compras');
  const locale = useLocale();

  const [items, setItems] = useState<CatalogoCompraCafeRow[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editingItem, setEditingItem] = useState<CatalogoCompraCafeRow | null>(null);
  const [deleteOpen, setDeleteOpen] = useState(false);
  const [deleteItem, setDeleteItem] = useState<CatalogoCompraCafeRow | null>(null);

  async function loadItems() {
    if (!canView) {
      setItems([]);
      setLoading(false);
      return;
    }

    setLoading(true);
    setError(null);

    try {
      const path = catalogoCompraCafePath(kind);

      if (kind === 'tipoCompra') {
        const list = await apiFetch<TipoCompraCafe[]>(path);
        setItems(list.map(toTipoCompraCafeRow));
      } else if (kind === 'variedad') {
        const list = await apiFetch<VariedadCafe[]>(path);
        setItems(list.map(toVariedadCafeRow));
      } else {
        const list = await apiFetch<IncentivoCompraCafe[]>(path);
        setItems(list.map(toIncentivoCompraCafeRow));
      }
    } catch (requestError) {
      setError(
        resolveInventoryError(
          requestError,
          tco(
            kind === 'tipoCompra'
              ? 'errorLoadingTipos'
              : kind === 'variedad'
                ? 'errorLoadingVariedades'
                : 'errorLoadingIncentivos',
          ),
          {
            conflict: tco('conflictError'),
            forbidden: tco('forbiddenError'),
            notFound: tco('notFoundError'),
          },
        ),
      );
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadItems();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [canView, kind, refreshToken]);

  const isTipo = kind === 'tipoCompra';
  const isVariedad = kind === 'variedad';
  const isIncentivo = kind === 'incentivo';

  const title = isTipo
    ? tco('tiposTitle')
    : isVariedad
      ? tco('variedadesTitle')
      : tco('incentivosTitle');
  const countLabel = isTipo
    ? tco('tiposCount', { count: items.length })
    : isVariedad
      ? tco('variedadesCount', { count: items.length })
      : tco('incentivosCount', { count: items.length });
  const createLabel = isTipo
    ? tco('newTipoCompra')
    : isVariedad
      ? tco('newVariedad')
      : tco('newIncentivo');
  const emptyMessage = isTipo
    ? tco('noTiposCompra')
    : isVariedad
      ? tco('noVariedades')
      : tco('noIncentivos');
  const hasActions = canEdit || canDelete;

  function openCreate() {
    if (!canCreate) return;

    setSuccess(null);
    setEditingItem(null);
    setDialogOpen(true);
  }

  function openEdit(item: CatalogoCompraCafeRow) {
    if (!canEdit) return;

    setSuccess(null);
    setEditingItem(item);
    setDialogOpen(true);
  }

  function openDelete(item: CatalogoCompraCafeRow) {
    if (!canDelete) return;

    setSuccess(null);
    setDeleteItem(item);
    setDeleteOpen(true);
  }

  function onSaved(result: CompraCatalogoSaved) {
    setSuccess(
      tco(
        isTipo
          ? result.created
            ? 'tipoCompraCreated'
            : 'tipoCompraUpdated'
          : isVariedad
            ? result.created
              ? 'variedadCreated'
              : 'variedadUpdated'
            : result.created
              ? 'incentivoCreated'
              : 'incentivoUpdated',
        { name: result.nombre },
      ),
    );
    void loadItems();
  }

  function onDeleted(item: CatalogoCompraCafeRow) {
    setSuccess(
      tco(
        isTipo
          ? 'tipoCompraDeleted'
          : isVariedad
            ? 'variedadDeleted'
            : 'incentivoDeleted',
        { name: deleteLabel(item) },
      ),
    );
    void loadItems();
  }

  function deleteLabel(item: CatalogoCompraCafeRow): string {
    return item.nombre;
  }

  function incentiveValue(item: CatalogoCompraCafeRow): string {
    if (item.valor == null) return '—';

    return item.modalidad === 2
      ? formatPorcentaje(locale, item.valor)
      : formatCop(locale, item.valor);
  }

  if (!canView) {
    return <Alert severity="info">{tco('noPermissionCatalog')}</Alert>;
  }

  return (
    <Card variant="outlined">
      <CardHeader
        title={title}
        subheader={countLabel}
        action={
          <Button variant="contained" size="small" onClick={openCreate} disabled={!canCreate}>
            {createLabel}
          </Button>
        }
      />
      <CardContent sx={{ pt: 0 }}>
        <Stack spacing={2}>
          {success ? (
            <Alert severity="success" onClose={() => setSuccess(null)}>
              {success}
            </Alert>
          ) : null}
          {error ? <Alert severity="error">{error}</Alert> : null}

          {loading ? (
            <Typography variant="body2" color="text.secondary">
              {tc('loading')}
            </Typography>
          ) : items.length === 0 ? (
            <Alert severity="info">{emptyMessage}</Alert>
          ) : (
            <TableContainer>
              <Table size="small" sx={{ minWidth: isTipo ? 1100 : 860 }}>
                <TableHead>
                  <TableRow>
                    <TableCell>{tf('code')}</TableCell>
                    <TableCell>{tf('name')}</TableCell>
                    {isTipo ? <TableCell>{tco('requiresDrying')}</TableCell> : null}
                    {isTipo ? (
                      <TableCell align="right">
                        {tco('porcentajePrecioCarga')}
                      </TableCell>
                    ) : null}
                    {isTipo ? (
                      <TableCell align="right">
                        {tco('valorAdicionalPorKg')}
                      </TableCell>
                    ) : null}
                    {isIncentivo ? <TableCell>{tco('modalidad')}</TableCell> : null}
                    {isIncentivo ? (
                      <TableCell align="right">{tco('valor')}</TableCell>
                    ) : null}
                    <TableCell>{tf('status')}</TableCell>
                    <TableCell>{tf('updatedAt')}</TableCell>
                    {hasActions ? (
                      <TableCell align="right">{tf('actions')}</TableCell>
                    ) : null}
                  </TableRow>
                </TableHead>
                <TableBody>
                  {items.map((item) => (
                    <TableRow key={item.id} hover>
                      <TableCell>
                        <Typography variant="body2" sx={{ fontWeight: 600 }}>
                          {item.codigo}
                        </Typography>
                      </TableCell>
                      <TableCell>{item.nombre}</TableCell>
                      {isTipo ? (
                        <TableCell>
                          {item.requiereSecado
                            ? tco('requiresDryingYes')
                            : tco('requiresDryingNo')}
                        </TableCell>
                      ) : null}
                      {isTipo ? (
                        <TableCell align="right">
                          {item.porcentajePrecioCarga != null
                            ? formatPorcentaje(
                                locale,
                                item.porcentajePrecioCarga,
                              )
                            : '—'}
                        </TableCell>
                      ) : null}
                      {isTipo ? (
                        <TableCell align="right">
                          {item.valorAdicionalPorKg != null
                            ? formatCop(locale, item.valorAdicionalPorKg)
                            : '—'}
                        </TableCell>
                      ) : null}
                      {isIncentivo ? (
                        <TableCell>
                          {item.modalidad != null
                            ? tco(modalidadIncentivoKey(item.modalidad))
                            : '—'}
                        </TableCell>
                      ) : null}
                      {isIncentivo ? (
                        <TableCell align="right">{incentiveValue(item)}</TableCell>
                      ) : null}
                      <TableCell>
                        <Chip
                          size="small"
                          color={estadoCatalogoColor(item.estado)}
                          label={tco(estadoCatalogoCompraKey(item.estado))}
                        />
                      </TableCell>
                      <TableCell>{formatFechaHora(locale, item.actualizadoEn)}</TableCell>
                      {hasActions ? (
                        <TableCell align="right">
                          <Stack
                            direction="row"
                            spacing={1}
                            justifyContent="flex-end"
                            useFlexGap
                            flexWrap="wrap"
                          >
                            {canEdit ? (
                              <Button
                                size="small"
                                variant="outlined"
                                onClick={() => openEdit(item)}
                              >
                                {tc('edit')}
                              </Button>
                            ) : null}
                            {canDelete ? (
                              <Button
                                size="small"
                                color="error"
                                variant="outlined"
                                onClick={() => openDelete(item)}
                              >
                                {tc('delete')}
                              </Button>
                            ) : null}
                          </Stack>
                        </TableCell>
                      ) : null}
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>
          )}
        </Stack>
      </CardContent>

      <CompraCatalogoDialog
        kind={kind}
        open={dialogOpen}
        item={editingItem}
        onClose={() => {
          setDialogOpen(false);
          setEditingItem(null);
        }}
        onSaved={onSaved}
      />

      <CompraCatalogoDeleteDialog
        kind={kind}
        open={deleteOpen}
        item={
          deleteItem
            ? { id: deleteItem.id, label: deleteLabel(deleteItem) }
            : null
        }
        onClose={() => {
          setDeleteOpen(false);
          setDeleteItem(null);
        }}
        onDeleted={() => {
          if (deleteItem) onDeleted(deleteItem);
        }}
      />
    </Card>
  );
}
