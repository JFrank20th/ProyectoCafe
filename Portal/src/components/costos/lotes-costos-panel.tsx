'use client';

import { useEffect, useMemo, useState } from 'react';

import Link from 'next/link';

import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Chip from '@mui/material/Chip';
import InputAdornment from '@mui/material/InputAdornment';
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { IconSearch } from '@tabler/icons-react';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import {
  estadoLoteColor,
  estadoLoteKey,
  filterLotes,
  formatDate,
  formatKg,
  formatNumber,
  type LoteCafeResumen,
} from '@/lib/inventario/cafe';
import { costosLotePath } from '@/lib/routes';

export type LotesCostosPanelProps = {
  canLoadLotes: boolean;
  canOpenCostSheet: boolean;
};

export function LotesCostosPanel({
  canLoadLotes,
  canOpenCostSheet,
}: LotesCostosPanelProps) {
  const t = useTranslations('costos');
  const tf = useTranslations('fields');
  const ti = useTranslations('inventory');
  const tc = useTranslations('common');
  const locale = useLocale();

  const [items, setItems] = useState<LoteCafeResumen[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [query, setQuery] = useState('');

  useEffect(() => {
    if (!canLoadLotes) return;
    let cancelled = false;

    async function load() {
      setLoading(true);
      setError(null);
      try {
        const list = await apiFetch<LoteCafeResumen[]>('/api/v1/inventario/lotes');
        if (!cancelled) setItems(list);
      } catch (requestError) {
        if (!cancelled) {
          setError(
            requestError instanceof Error ? requestError.message : t('errorLoadingLotes'),
          );
        }
      } finally {
        if (!cancelled) setLoading(false);
      }
    }

    void load();
    return () => {
      cancelled = true;
    };
  }, [canLoadLotes, t]);

  const filtered = useMemo(() => filterLotes(items, { query }), [items, query]);

  return (
    <Card variant="outlined">
      <CardHeader
        title={t('lotesCostosTitle')}
        subheader={t('lotesCostosSubtitle')}
      />
      <CardContent sx={{ pt: 0 }}>
        <Stack spacing={2}>
          {!canLoadLotes ? (
            <Alert severity="info">{t('needInventoryPermission')}</Alert>
          ) : (
            <>
              <TextField
                size="small"
                label={ti('searchByCode')}
                value={query}
                onChange={(event) => setQuery(event.target.value)}
                sx={{ maxWidth: 360 }}
                slotProps={{
                  input: {
                    startAdornment: (
                      <InputAdornment position="start">
                        <IconSearch size={18} stroke={1.5} />
                      </InputAdornment>
                    ),
                  },
                }}
              />
              <Typography variant="body2" color="text.secondary">
                {t('lotesCount', { count: filtered.length })}
              </Typography>
              {error ? <Alert severity="error">{error}</Alert> : null}
              {loading ? (
                <Typography variant="body2" color="text.secondary">
                  {tc('loading')}
                </Typography>
              ) : filtered.length === 0 ? (
                <Alert severity="info">{t('noLotesCostos')}</Alert>
              ) : (
                <TableContainer>
                  <Table size="small" sx={{ minWidth: 880 }}>
                    <TableHead>
                      <TableRow>
                        <TableCell>{tf('lotCode')}</TableCell>
                        <TableCell>{tf('productionDate')}</TableCell>
                        <TableCell>{tf('status')}</TableCell>
                        <TableCell>{t('coffeeAttributes')}</TableCell>
                        <TableCell align="right">{tf('packages')}</TableCell>
                        <TableCell align="right">{tf('netWeight')}</TableCell>
                        <TableCell align="right">{tf('actions')}</TableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {filtered.map((lote) => (
                        <TableRow key={lote.loteCafeId} hover>
                          <TableCell>
                            <Typography variant="body2" sx={{ fontWeight: 600 }}>
                              {lote.codigoLote}
                            </Typography>
                          </TableCell>
                          <TableCell>{formatDate(locale, lote.fechaProduccion)}</TableCell>
                          <TableCell>
                            <Chip
                              size="small"
                              color={estadoLoteColor(lote.estado)}
                              label={ti(estadoLoteKey(lote.estado))}
                            />
                          </TableCell>
                          <TableCell>
                            {[
                              (lote.variedades ?? [])
                                .map((variedad) => variedad.nombre)
                                .filter(Boolean)
                                .join(', ') || lote.variedadCafeNombre,
                              lote.tipoTuesteCafeNombre,
                            ]
                              .filter(Boolean)
                              .join(' / ') || '-'}
                          </TableCell>
                          <TableCell align="right">
                            {formatNumber(locale, lote.totalPaquetes)}
                          </TableCell>
                          <TableCell align="right">
                            {formatKg(locale, lote.totalPesoNetoKg)}
                          </TableCell>
                          <TableCell align="right">
                            {canOpenCostSheet ? (
                              <Button
                                component={Link}
                                href={costosLotePath(lote.loteCafeId)}
                                size="small"
                                variant="outlined"
                              >
                                {t('openCostSheet')}
                              </Button>
                            ) : (
                              '-'
                            )}
                          </TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </TableContainer>
              )}
            </>
          )}
        </Stack>
      </CardContent>
    </Card>
  );
}
