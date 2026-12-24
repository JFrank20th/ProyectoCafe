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
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Typography from '@mui/material/Typography';

import { ResponsiveTable } from '@/components/ui/responsive-table';
import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import {
  deleteVendedor,
  getReglasComision,
  getVendedores,
} from '@/lib/costos/api';
import { formatCop, formatPorcentaje } from '@/lib/costos/format';
import {
  esModalidadPorcentual,
  estadoCatalogoColor,
  estadoCatalogoKey,
} from '@/lib/costos/operations';
import {
  reglaComisionResumenKey,
  type ReglaComision,
  type Vendedor,
} from '@/lib/ventas/comisiones';

import {
  VendedorDialog,
  type VendedorSavedResult,
} from './vendedor-dialog';

export type VendedoresPanelProps = {
  canView: boolean;
  canCreate: boolean;
  canEdit: boolean;
  canDelete: boolean;
  canLoadReglas: boolean;
  canManageReglas: boolean;
};

export function VendedoresPanel({
  canView,
  canCreate,
  canEdit,
  canDelete,
  canLoadReglas,
  canManageReglas,
}: VendedoresPanelProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const t = useTranslations('costos');
  const locale = useLocale();

  const [items, setItems] = useState<Vendedor[]>([]);
  const [reglas, setReglas] = useState<ReglaComision[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editingItem, setEditingItem] = useState<Vendedor | null>(null);
  const [busyId, setBusyId] = useState<number | null>(null);

  async function loadVendedores() {
    if (!canView) return;

    setLoading(true);
    setError(null);
    try {
      setItems(await getVendedores());
    } catch (requestError) {
      setError(
        requestError instanceof Error ? requestError.message : t('errorLoadingVendedores'),
      );
    } finally {
      setLoading(false);
    }
  }

  async function loadReglas() {
    if (!canLoadReglas) return;
    try {
      setReglas(await getReglasComision());
    } catch {
      // La tabla usa el nombre de regla que ya viene en el vendedor.
    }
  }

  useEffect(() => {
    void loadVendedores();
    void loadReglas();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [canView, canLoadReglas]);

  function openCreate() {
    setEditingItem(null);
    setDialogOpen(true);
  }

  function openEdit(item: Vendedor) {
    setEditingItem(item);
    setDialogOpen(true);
  }

  function onSaved(result: VendedorSavedResult) {
    setSuccess(
      t(result.created ? 'vendedorCreated' : 'vendedorUpdated', { name: result.nombre }),
    );
    void loadVendedores();
  }

  function onRuleCreated() {
    void loadReglas();
  }

  async function remove(item: Vendedor) {
    if (!canDelete) return;
    if (!window.confirm(t('deleteVendedorMessage', { name: item.nombre }))) return;

    setBusyId(item.vendedorId);
    setError(null);
    try {
      await deleteVendedor(item.vendedorId);
      setSuccess(t('vendedorDeleted', { name: item.nombre }));
      await loadVendedores();
    } catch (requestError) {
      setError(
        requestError instanceof Error ? requestError.message : t('errorDeletingVendedor'),
      );
    } finally {
      setBusyId(null);
    }
  }

  function resumenRegla(item: Vendedor): string {
    const regla = item.reglaComisionId
      ? reglas.find((candidate) => candidate.reglaComisionId === item.reglaComisionId)
      : undefined;

    if (!regla) {
      return (
        item.reglaComisionNombre ??
        (item.reglaComisionId ? String(item.reglaComisionId) : t('noRuleAssigned'))
      );
    }

    const valor = esModalidadPorcentual(regla.modalidad)
      ? formatPorcentaje(locale, regla.valor)
      : formatCop(locale, regla.valor, 2);
    return t(reglaComisionResumenKey(regla.modalidad), { value: valor });
  }

  const { sortedRows: sortedItems, sortProps: vendedorSortProps } = useTableSort(
    items,
    {
      nombre: (item) => item.nombre,
      regla: (item) => resumenRegla(item),
      estado: (item) => item.estado,
    },
  );

  if (!canView) {
    return <Alert severity="info">{t('noVendedoresPermission')}</Alert>;
  }

  const hasActions = canEdit || canDelete;

  return (
    <Card variant="outlined">
      <CardHeader
        title={t('vendedoresTitle')}
        subheader={t('vendedoresSubtitle')}
        action={
          <Button
            variant="contained"
            size="small"
            onClick={openCreate}
            disabled={!canCreate}
          >
            {t('newVendedor')}
          </Button>
        }
      />
      <CardContent sx={{ pt: 0 }}>
        <Stack spacing={2}>
          <Typography variant="body2" color="text.secondary">
            {t('vendedoresCount', { count: items.length })}
          </Typography>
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
            <Alert severity="info">{t('noVendedores')}</Alert>
          ) : (
            <ResponsiveTable summaryColumns={[0, 2]}>
              <Table size="small" sx={{ minWidth: 640 }}>
                <TableHead>
                  <TableRow>
                    <SortableTableCell {...vendedorSortProps('nombre')}>{t('sellerName')}</SortableTableCell>
                    <SortableTableCell {...vendedorSortProps('regla')}>{t('sellerRule')}</SortableTableCell>
                    <SortableTableCell {...vendedorSortProps('estado')}>{tf('status')}</SortableTableCell>
                    {hasActions ? <TableCell align="right">{tf('actions')}</TableCell> : null}
                  </TableRow>
                </TableHead>
                <TableBody>
                  {sortedItems.map((item) => (
                    <TableRow key={item.vendedorId} hover>
                      <TableCell>
                        <Typography variant="body2" sx={{ fontWeight: 600 }}>
                          {item.nombre}
                        </Typography>
                      </TableCell>
                      <TableCell>{resumenRegla(item)}</TableCell>
                      <TableCell>
                        <Chip
                          size="small"
                          color={estadoCatalogoColor(item.estado)}
                          label={t(estadoCatalogoKey(item.estado))}
                        />
                      </TableCell>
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
                                onClick={() => void remove(item)}
                                disabled={busyId === item.vendedorId}
                              >
                                {busyId === item.vendedorId ? t('deleting') : tc('delete')}
                              </Button>
                            ) : null}
                          </Stack>
                        </TableCell>
                      ) : null}
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </ResponsiveTable>
          )}
        </Stack>
      </CardContent>

      <VendedorDialog
        open={dialogOpen}
        item={editingItem}
        reglas={reglas}
        canManageReglas={canManageReglas}
        onClose={() => setDialogOpen(false)}
        onSaved={onSaved}
        onRuleCreated={onRuleCreated}
      />
    </Card>
  );
}
