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
  deleteReglaComision,
  getReglasComision,
} from '@/lib/costos/api';
import {
  formatCop,
  formatFecha,
  formatPorcentaje,
} from '@/lib/costos/format';
import {
  esModalidadPorcentual,
  estadoCatalogoColor,
  estadoCatalogoKey,
  modalidadComisionKey,
} from '@/lib/costos/operations';
import type { ReglaComision } from '@/lib/ventas/comisiones';

import {
  ReglaComisionDialog,
  type ReglaSavedResult,
} from './regla-comision-dialog';

export type ReglasComisionPanelProps = {
  canView: boolean;
  canManage: boolean;
};

export function ReglasComisionPanel({
  canView,
  canManage,
}: ReglasComisionPanelProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const t = useTranslations('costos');
  const locale = useLocale();

  const [items, setItems] = useState<ReglaComision[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editingItem, setEditingItem] = useState<ReglaComision | null>(null);
  const [busyId, setBusyId] = useState<number | null>(null);

  async function loadReglas() {
    if (!canView) return;

    setLoading(true);
    setError(null);
    try {
      setItems(await getReglasComision());
    } catch (requestError) {
      setError(
        requestError instanceof Error ? requestError.message : t('errorLoadingReglas'),
      );
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadReglas();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [canView]);

  const { sortedRows: sortedItems, sortProps: reglaSortProps } = useTableSort(
    items,
    {
      nombre: (item) => item.nombre,
      modalidad: (item) => item.modalidad,
      valor: (item) => item.valor,
      vigenteDesde: (item) => item.vigenteDesde,
      vigenteHasta: (item) => item.vigenteHasta,
      estado: (item) => item.estado,
    },
  );

  function openCreate() {
    setEditingItem(null);
    setDialogOpen(true);
  }

  function openEdit(item: ReglaComision) {
    setEditingItem(item);
    setDialogOpen(true);
  }

  function onSaved(result: ReglaSavedResult) {
    setSuccess(
      t(result.created ? 'reglaCreated' : 'reglaUpdated', { name: result.nombre }),
    );
    void loadReglas();
  }

  async function remove(item: ReglaComision) {
    if (!canManage) return;
    if (!window.confirm(t('deleteReglaMessage', { name: item.nombre }))) return;

    setBusyId(item.reglaComisionId);
    setError(null);
    try {
      await deleteReglaComision(item.reglaComisionId);
      setSuccess(t('reglaDeleted', { name: item.nombre }));
      await loadReglas();
    } catch (requestError) {
      setError(
        requestError instanceof Error ? requestError.message : t('errorDeletingRegla'),
      );
    } finally {
      setBusyId(null);
    }
  }

  if (!canView) {
    return <Alert severity="info">{t('noReglasPermission')}</Alert>;
  }

  return (
    <Card variant="outlined">
      <CardHeader
        title={t('reglasTitle')}
        subheader={t('reglasSubtitle')}
        action={
          <Button
            variant="contained"
            size="small"
            onClick={openCreate}
            disabled={!canManage}
          >
            {t('newRegla')}
          </Button>
        }
      />
      <CardContent sx={{ pt: 0 }}>
        <Stack spacing={2}>
          <Typography variant="body2" color="text.secondary">
            {t('reglasCount', { count: items.length })}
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
            <Alert severity="info">{t('noReglas')}</Alert>
          ) : (
            <ResponsiveTable summaryColumns={[0, 5]}>
              <Table size="small" sx={{ minWidth: 900 }}>
                <TableHead>
                  <TableRow>
                    <SortableTableCell {...reglaSortProps('nombre')}>{t('ruleName')}</SortableTableCell>
                    <SortableTableCell {...reglaSortProps('modalidad')}>{t('ruleModality')}</SortableTableCell>
                    <SortableTableCell align="right" {...reglaSortProps('valor')}>{t('ruleValue')}</SortableTableCell>
                    <SortableTableCell {...reglaSortProps('vigenteDesde')}>{t('ruleFrom')}</SortableTableCell>
                    <SortableTableCell {...reglaSortProps('vigenteHasta')}>{t('ruleTo')}</SortableTableCell>
                    <SortableTableCell {...reglaSortProps('estado')}>{tf('status')}</SortableTableCell>
                    {canManage ? (
                      <TableCell align="right">{tf('actions')}</TableCell>
                    ) : null}
                  </TableRow>
                </TableHead>
                <TableBody>
                  {sortedItems.map((item) => (
                    <TableRow key={item.reglaComisionId} hover>
                      <TableCell>
                        <Stack spacing={0.25}>
                          <Typography variant="body2" sx={{ fontWeight: 600 }}>
                            {item.nombre}
                          </Typography>
                          {item.observacion ? (
                            <Typography variant="caption" color="text.secondary">
                              {item.observacion}
                            </Typography>
                          ) : null}
                        </Stack>
                      </TableCell>
                      <TableCell>{t(modalidadComisionKey(item.modalidad))}</TableCell>
                      <TableCell align="right">
                        {esModalidadPorcentual(item.modalidad)
                          ? formatPorcentaje(locale, item.valor)
                          : formatCop(locale, item.valor, 2)}
                      </TableCell>
                      <TableCell>{formatFecha(locale, item.vigenteDesde)}</TableCell>
                      <TableCell>{formatFecha(locale, item.vigenteHasta)}</TableCell>
                      <TableCell>
                        <Chip
                          size="small"
                          color={estadoCatalogoColor(item.estado)}
                          label={t(estadoCatalogoKey(item.estado))}
                        />
                      </TableCell>
                      {canManage ? (
                        <TableCell align="right">
                          <Stack
                            direction="row"
                            spacing={1}
                            justifyContent="flex-end"
                            useFlexGap
                            flexWrap="wrap"
                          >
                            <Button
                              size="small"
                              variant="outlined"
                              onClick={() => openEdit(item)}
                            >
                              {tc('edit')}
                            </Button>
                            <Button
                              size="small"
                              color="error"
                              variant="outlined"
                              onClick={() => void remove(item)}
                              disabled={busyId === item.reglaComisionId}
                            >
                              {busyId === item.reglaComisionId ? t('deleting') : tc('delete')}
                            </Button>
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

      <ReglaComisionDialog
        open={dialogOpen}
        item={editingItem}
        onClose={() => setDialogOpen(false)}
        onSaved={onSaved}
      />
    </Card>
  );
}
