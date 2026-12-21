'use client';

import Alert from '@mui/material/Alert';
import AlertTitle from '@mui/material/AlertTitle';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';

import { useTranslations } from '@/hooks/useTranslations';

export type AlertasLoteProps = {
  advertencias: readonly string[];
  lineasVenta: number;
  lineasConCosto: number;
};

const compactAlertSx = {
  py: 0.5,
  '& .MuiAlert-message': { py: 0 },
  '& .MuiAlert-title': { mb: 0.25 },
} as const;

export function AlertasLote({
  advertencias,
  lineasVenta,
  lineasConCosto,
}: AlertasLoteProps) {
  const t = useTranslations('costos');
  const ventasSinCosto = lineasVenta > 0 && lineasConCosto < lineasVenta;
  const avisos = [...new Set(advertencias.map((texto) => texto.trim()).filter(Boolean))].filter(
    (texto) => !(ventasSinCosto && /sin costo trazable/i.test(texto)),
  );

  if (!ventasSinCosto && avisos.length === 0) return null;

  return (
    <Stack spacing={1}>
      {ventasSinCosto ? (
        <Alert severity="warning" sx={compactAlertSx}>
          {t('salesWithoutCost', {
            pending: lineasVenta - lineasConCosto,
            total: lineasVenta,
          })}
        </Alert>
      ) : null}

      {avisos.length > 0 ? (
        <Alert severity="info" sx={compactAlertSx}>
          <AlertTitle>{t('lotWarningsTitle')}</AlertTitle>
          <Stack component="ul" spacing={0.25} sx={{ pl: 2, my: 0 }}>
            {avisos.map((advertencia) => (
              <Typography component="li" variant="body2" key={advertencia}>
                {advertencia}
              </Typography>
            ))}
          </Stack>
        </Alert>
      ) : null}
    </Stack>
  );
}
