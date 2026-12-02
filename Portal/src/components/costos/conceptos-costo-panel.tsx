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

import { useTranslations } from '@/hooks/useTranslations';
import {
  createPlantillaConceptos,
  deleteConcepto,
  getConceptos,
} from '@/lib/costos/api';
import {
  baseCalculoKey,
  categoriaKey,
  estadoCatalogoColor,
  estadoCatalogoKey,
  etapaKey,
  metodoDistribucionKey,
} from '@/lib/costos/operations';
import type { ConceptoCosto } from '@/lib/costos/types';

import {
  ConceptoCostoDialog,
  type ConceptoSavedResult,
} from './concepto-costo-dialog';

export type ConceptosCostoPanelProps = {
  canView: boolean;
  canCreate: boolean;
  canEdit: boolean;
  canDelete: boolean;
};

export function ConceptosCostoPanel({
  canView,
  canCreate,
  canEdit,
  canDelete,
}: ConceptosCostoPanelProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const t = useTranslations('costos');

  const [items, setItems] = useState<ConceptoCosto[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editingItem, setEditingItem] = useState<ConceptoCosto | null>(null);
  const [busyId, setBusyId] = useState<number | null>(null);
  const [creatingPlantilla, setCreatingPlantilla] = useState(false);

  async function loadConceptos() {
    if (!canView) return;
    setLoading(true);
    setError(null);
    try {
      setItems(await getConceptos());
    } catch (requestError) {
      setError(
        requestError instanceof Error ? requestError.message : t('errorLoadingConceptos'),
      );
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadConceptos();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [canView]);

  function openCreate() {
    setEditingItem(null);
    setDialogOpen(true);
  }

  function openEdit(item: ConceptoCosto) {
    if (item.esSistema) return;
    setEditingItem(item);
    setDialogOpen(true);
  }

  function onSaved(result: ConceptoSavedResult) {
    setSuccess(
      t(result.created ? 'conceptoCreated' : 'conceptoUpdated', { name: result.nombre }),
    );
    void loadConceptos();
  }

  async function remove(item: ConceptoCosto) {
    if (!canDelete || item.esSistema) return;
    if (!window.confirm(t('deleteConceptoMessage', { name: item.nombre }))) return;

    setBusyId(item.conceptoCostoId);
    setError(null);
    try {
      await deleteConcepto(item.conceptoCostoId);
      setSuccess(t('conceptoDeleted', { name: item.nombre }));
      await loadConceptos();
    } catch (requestError) {
      setError(
        requestError instanceof Error ? requestError.message : t('errorDeletingConcepto'),
      );
    } finally {
      setBusyId(null);
    }
  }

  async function createPlantilla() {
    if (!canCreate || creatingPlantilla) return;

    setCreatingPlantilla(true);
    setError(null);
    try {
      const result = await createPlantillaConceptos();
      setSuccess(
        result.creados > 0
          ? t('plantillaCreated', {
              created: result.creados,
              existing: result.existentes,
            })
          : t('plantillaNoNew'),
      );
      await loadConceptos();
    } catch (requestError) {
      setError(
        requestError instanceof Error ? requestError.message : t('errorCreatingPlantilla'),
      );
    } finally {
      setCreatingPlantilla(false);
    }
  }

  if (!canView) {
    return <Alert severity="info">{t('noPermission')}</Alert>;
  }

  const hasActions = canEdit || canDelete;

  return (
    <Card variant="outlined">
      <CardHeader
        title={t('conceptosTitle')}
        subheader={t('conceptosSubtitle')}
        action={
          <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap">
            <Button
              variant="outlined"
              size="small"
              onClick={() => void createPlantilla()}
              disabled={!canCreate || creatingPlantilla}
            >
              {creatingPlantilla ? t('saving') : t('createPlantilla')}
            </Button>
            <Button
              variant="contained"
              size="small"
              onClick={openCreate}
              disabled={!canCreate}
            >
              {t('newConcepto')}
            </Button>
          </Stack>
        }
      />
      <CardContent sx={{ pt: 0 }}>
        <Stack spacing={2}>
          <Typography variant="body2" color="text.secondary">
            {t('conceptosCount', { count: items.length })}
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
            <Alert severity="info">{t('noConceptos')}</Alert>
          ) : (
            <TableContainer>
              <Table size="small" sx={{ minWidth: 1100 }}>
                <TableHead>
                  <TableRow>
                    <TableCell>{t('conceptCode')}</TableCell>
                    <TableCell>{t('conceptName')}</TableCell>
                    <TableCell>{t('stage')}</TableCell>
                    <TableCell>{t('category')}</TableCell>
                    <TableCell>{t('baseCalculation')}</TableCell>
                    <TableCell>{t('distributionMethod')}</TableCell>
                    <TableCell align="right">{t('order')}</TableCell>
                    <TableCell>{tf('status')}</TableCell>
                    {hasActions ? <TableCell align="right">{tf('actions')}</TableCell> : null}
                  </TableRow>
                </TableHead>
                <TableBody>
                  {items.map((item) => (
                    <TableRow key={item.conceptoCostoId} hover>
                      <TableCell>
                        <Typography variant="body2" sx={{ fontWeight: 600 }}>
                          {item.codigo}
                        </Typography>
                        {item.esSistema ? (
                          <Chip size="small" label={t('systemConcept')} sx={{ mt: 0.5 }} />
                        ) : null}
                      </TableCell>
                      <TableCell>
                        <Stack spacing={0.25}>
                          <Typography variant="body2">{item.nombre}</Typography>
                          {item.descripcion ? (
                            <Typography variant="caption" color="text.secondary">
                              {item.descripcion}
                            </Typography>
                          ) : null}
                        </Stack>
                      </TableCell>
                      <TableCell>{t(etapaKey(item.etapa))}</TableCell>
                      <TableCell>{t(categoriaKey(item.categoria))}</TableCell>
                      <TableCell>{t(baseCalculoKey(item.baseCalculo))}</TableCell>
                      <TableCell>{t(metodoDistribucionKey(item.metodoDistribucion))}</TableCell>
                      <TableCell align="right">{item.orden}</TableCell>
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
                            {canEdit && !item.esSistema ? (
                              <Button
                                size="small"
                                variant="outlined"
                                onClick={() => openEdit(item)}
                              >
                                {tc('edit')}
                              </Button>
                            ) : null}
                            {canDelete && !item.esSistema ? (
                              <Button
                                size="small"
                                color="error"
                                variant="outlined"
                                onClick={() => void remove(item)}
                                disabled={busyId === item.conceptoCostoId}
                              >
                                {busyId === item.conceptoCostoId ? t('deleting') : tc('delete')}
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

      <ConceptoCostoDialog
        open={dialogOpen}
        item={editingItem}
        onClose={() => setDialogOpen(false)}
        onSaved={onSaved}
      />
    </Card>
  );
}
