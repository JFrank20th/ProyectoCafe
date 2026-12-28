'use client';

import { useId } from 'react';

import { IconCalendarEvent, IconFlame, IconPackage } from '@tabler/icons-react';

import Box from '@mui/material/Box';
import Card from '@mui/material/Card';
import Divider from '@mui/material/Divider';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { formatDate } from '@/lib/dashboard/format';
import { formatGrams, formatNumber } from '@/lib/inventario/cafe';
import type { LoteDisponible } from '@/lib/ventas/inventario-disponible';
import { softAccentSx } from '@/theme/berry/soft-accent';

export type LoteInventarioCardProps = {
  lote: LoteDisponible;
};

export function LoteInventarioCard({ lote }: LoteInventarioCardProps) {
  const ts = useTranslations('sales');
  const locale = useLocale();
  const headingIdBase = useId();

  const weightsCount = lote.gramajes.length;
  const weightsLabel =
    weightsCount === 1
      ? ts('inventoryWeightCountOne', { count: weightsCount })
      : ts('inventoryWeightCountOther', { count: weightsCount });
  const formattedRoastDate = formatDate(locale, lote.fechaProduccion);
  const hasRoastDate = formattedRoastDate.length > 0;
  const roastDateLabel = hasRoastDate
    ? formattedRoastDate
    : ts('inventoryRoastDateMissing');
  const hasRoastType = lote.tipoTuesteCafeNombre !== null;
  const roastTypeLabel = lote.tipoTuesteCafeNombre ?? ts('inventoryRoastTypeMissing');

  return (
    <Card
      variant="outlined"
      role="listitem"
      sx={{
        height: '100%',
        minWidth: 0,
        display: 'flex',
        flexDirection: 'column',
        borderRadius: 2,
        transition: 'border-color 150ms ease, box-shadow 150ms ease',
        '&:hover': {
          borderColor: 'secondary.main',
          boxShadow: 1,
        },
      }}
    >
      <Stack
        direction="row"
        spacing={1.25}
        alignItems="flex-start"
        justifyContent="space-between"
        sx={{ p: 2, pb: 1.5, minWidth: 0 }}
      >
        <Stack direction="row" spacing={1.25} alignItems="center" sx={{ minWidth: 0 }}>
          <Box
            aria-hidden="true"
            sx={(theme) => ({
              width: 36,
              height: 36,
              borderRadius: '50%',
              display: 'grid',
              placeItems: 'center',
              flex: '0 0 auto',
              ...softAccentSx(theme, 'secondary', false),
            })}
          >
            <IconPackage size={20} />
          </Box>
          <Box sx={{ minWidth: 0 }}>
            <Typography
              variant="caption"
              color="text.secondary"
              component="span"
              sx={{
                display: 'block',
                fontWeight: 600,
                letterSpacing: '0.06em',
                lineHeight: 1.2,
                textTransform: 'uppercase',
              }}
            >
              {ts('inventoryLotLabel')}
            </Typography>
            <Typography
              variant="subtitle1"
              component="h3"
              sx={{
                fontWeight: 700,
                lineHeight: 1.25,
                minWidth: 0,
                overflowWrap: 'anywhere',
              }}
            >
              {lote.loteCodigo}
            </Typography>
            <Stack
              direction="row"
              useFlexGap
              flexWrap="wrap"
              columnGap={1.5}
              rowGap={0.25}
              sx={{ mt: 0.75, minWidth: 0 }}
            >
              <Typography
                variant="caption"
                component="span"
                sx={{
                  display: 'inline-flex',
                  alignItems: 'center',
                  gap: 0.5,
                  minWidth: 0,
                  color: 'text.secondary',
                  lineHeight: 1.3,
                }}
              >
                <Box
                  component="span"
                  aria-hidden="true"
                  sx={{ display: 'inline-flex', flex: '0 0 auto' }}
                >
                  <IconCalendarEvent size={14} />
                </Box>
                <Box component="span" sx={{ minWidth: 0, overflowWrap: 'anywhere' }}>
                  {ts('inventoryRoastDateLabel')}:{' '}
                  <Box
                    component="span"
                    sx={{
                      color: hasRoastDate ? 'text.primary' : 'text.secondary',
                      fontWeight: hasRoastDate ? 600 : 500,
                    }}
                  >
                    {roastDateLabel}
                  </Box>
                </Box>
              </Typography>

              <Typography
                variant="caption"
                component="span"
                aria-label={`${ts('inventoryRoastTypeLabel')}: ${roastTypeLabel}`}
                sx={{
                  display: 'inline-flex',
                  alignItems: 'center',
                  gap: 0.5,
                  minWidth: 0,
                  color: 'text.secondary',
                  lineHeight: 1.3,
                }}
              >
                <Box
                  component="span"
                  aria-hidden="true"
                  sx={{ display: 'inline-flex', flex: '0 0 auto' }}
                >
                  <IconFlame size={14} />
                </Box>
                <Box component="span" sx={{ minWidth: 0, overflowWrap: 'anywhere' }}>
                  <Box
                    component="span"
                    sx={{
                      color: hasRoastType ? 'text.primary' : 'text.secondary',
                      fontWeight: hasRoastType ? 600 : 500,
                    }}
                  >
                    {roastTypeLabel}
                  </Box>
                </Box>
              </Typography>
            </Stack>
          </Box>
        </Stack>

        <Box
          component="span"
          sx={{
            flex: '0 0 auto',
            whiteSpace: 'nowrap',
            border: 1,
            borderColor: 'divider',
            borderRadius: 99,
            bgcolor: 'background.default',
            px: 1,
            py: 0.25,
            color: 'text.secondary',
            fontSize: '0.75rem',
            fontWeight: 600,
            lineHeight: 1.5,
          }}
        >
          {weightsLabel}
        </Box>
      </Stack>

      <Divider />

      <Stack spacing={1.5} sx={{ p: 2, pt: 1.5, flex: 1, minWidth: 0 }}>
        {lote.gramajes.map((gramaje) => {
          const headingId = `${headingIdBase}-gramaje-${gramaje.presentacionCafeId}`;
          const gramajeTitle =
            gramaje.presentacionNombre.trim() ||
            formatGrams(locale, gramaje.pesoUnitarioGramos);

          return (
            <Box
              key={gramaje.presentacionCafeId}
              component="section"
              aria-labelledby={headingId}
              sx={{ minWidth: 0 }}
            >
              <Stack
                direction="row"
                spacing={1}
                alignItems="center"
                sx={{ mb: 0.75, minWidth: 0 }}
              >
                <Typography
                  id={headingId}
                  variant="subtitle2"
                  component="h4"
                  sx={{ fontWeight: 700, minWidth: 0, overflowWrap: 'anywhere' }}
                >
                  {gramajeTitle}
                </Typography>
                <Box
                  aria-hidden="true"
                  sx={{ flex: 1, minWidth: 16, height: '1px', bgcolor: 'divider' }}
                />
              </Stack>

              <Stack spacing={0.75} sx={{ minWidth: 0 }}>
                {gramaje.presentaciones.map((presentacion) => {
                  const packagesUnit =
                    presentacion.cantidadPaquetes === 1
                      ? ts('inventoryPackagesUnitOne')
                      : ts('inventoryPackagesUnitOther');

                  return (
                    <Stack
                      key={presentacion.tipoCafeId}
                      direction="row"
                      spacing={1.5}
                      alignItems="center"
                      justifyContent="space-between"
                      sx={{
                        minWidth: 0,
                        border: 1,
                        borderColor: 'divider',
                        borderRadius: 1.5,
                        bgcolor: 'background.default',
                        px: 1.25,
                        py: 1,
                      }}
                    >
                      <Typography
                        variant="body2"
                        sx={{
                          minWidth: 0,
                          fontWeight: 500,
                          overflowWrap: 'anywhere',
                        }}
                      >
                        {presentacion.tipoCafeNombre}
                      </Typography>

                      <Box
                        sx={(theme) => ({
                          flex: '0 0 auto',
                          display: 'flex',
                          alignItems: 'baseline',
                          gap: 0.5,
                          borderRadius: 1.5,
                          px: 1.25,
                          py: 0.5,
                          ...softAccentSx(theme, 'primary', false),
                        })}
                      >
                        <Typography
                          component="span"
                          sx={{
                            fontFamily: 'var(--font-brand-display)',
                            fontSize: { xs: '1.35rem', sm: '1.5rem' },
                            fontWeight: 700,
                            lineHeight: 1,
                            fontVariantNumeric: 'tabular-nums',
                          }}
                        >
                          {formatNumber(locale, presentacion.cantidadPaquetes)}
                        </Typography>
                        <Typography
                          component="span"
                          variant="caption"
                          sx={{ fontWeight: 600 }}
                        >
                          {packagesUnit}
                        </Typography>
                      </Box>
                    </Stack>
                  );
                })}
              </Stack>
            </Box>
          );
        })}
      </Stack>
    </Card>
  );
}
