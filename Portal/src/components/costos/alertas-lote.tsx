'use client';

import Link from 'next/link';

import Alert from '@mui/material/Alert';
import AlertTitle from '@mui/material/AlertTitle';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';

import { useTranslations } from '@/hooks/useTranslations';
import { formatPercent } from '@/lib/costos/format';
import type { EstadoCosteoLote } from '@/lib/costos/lote';
import type { ConceptoCosto } from '@/lib/costos/types';
import { COSTOS_ROUTE } from '@/lib/routes';

export type AlertasLoteProps = {
  esLoteHistorico: boolean;
  estadoCosteo: EstadoCosteoLote;
  advertencias: readonly string[];
  conceptosSinTarifa: readonly ConceptoCosto[];
  loteTieneVentas: boolean;
  lineasVenta: number;
  lineasConCosto: number;
  margenNeto?: number | null;
  margenObjetivo?: number | null;
  locale: string;
};

export function AlertasLote({
  esLoteHistorico,
  estadoCosteo,
  advertencias,
  conceptosSinTarifa,
  loteTieneVentas,
  lineasVenta,
  lineasConCosto,
  margenNeto,
  margenObjetivo,
  locale,
}: AlertasLoteProps) {
  const t = useTranslations('costos');

  const margenBajoObjetivo =
    margenNeto != null &&
    margenObjetivo != null &&
    margenNeto < margenObjetivo;

  return (
    <Stack spacing={1.5}>
      {esLoteHistorico ? (
        <Alert severity="warning">
          <AlertTitle>{t('historicalLoteTitle')}</AlertTitle>
          {t('historicalLoteMessage')}
        </Alert>
      ) : null}

      {!esLoteHistorico && estadoCosteo === 1 ? (
        <Alert severity="info">
          <AlertTitle>{t('costingStateSinCosteo')}</AlertTitle>
          {t('noCostsHint')}
        </Alert>
      ) : null}

      {conceptosSinTarifa.length > 0 ? (
        <Alert severity="warning">
          <AlertTitle>{t('missingTariffTitle')}</AlertTitle>
          <Typography variant="body2">
            {t('missingTariffMessage')} {conceptosSinTarifa.map((item) => item.codigo).join(', ')}
          </Typography>
          <Typography variant="body2" sx={{ mt: 0.5 }}>
            <Link href={COSTOS_ROUTE}>{t('missingTariffAction')}</Link>
          </Typography>
        </Alert>
      ) : null}

      {loteTieneVentas ? (
        <Alert severity="info">{t('firstSaleAdjustmentInfo')}</Alert>
      ) : (
        <Alert severity="info">{t('noFirstSaleEditInfo')}</Alert>
      )}

      {lineasVenta > 0 && lineasConCosto < lineasVenta ? (
        <Alert severity="warning">
          {t('salesWithoutCost', {
            pending: lineasVenta - lineasConCosto,
            total: lineasVenta,
          })}
        </Alert>
      ) : null}

      {margenBajoObjetivo ? (
        <Alert severity="warning">
          {t('marginBelowTarget', {
            margin: formatPercent(locale, margenNeto),
            target: formatPercent(locale, margenObjetivo),
          })}
        </Alert>
      ) : null}

      {advertencias.length > 0 ? (
        <Alert severity="info">
          <AlertTitle>{t('lotWarningsTitle')}</AlertTitle>
          <Stack component="ul" spacing={0.25} sx={{ pl: 2, my: 0 }}>
            {advertencias.map((advertencia, index) => (
              <Typography component="li" variant="body2" key={`${advertencia}-${index}`}>
                {advertencia}
              </Typography>
            ))}
          </Stack>
        </Alert>
      ) : null}
    </Stack>
  );
}
