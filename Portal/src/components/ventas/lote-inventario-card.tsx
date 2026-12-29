'use client';

import { useId } from 'react';

import {
  IconCalendarEvent,
  IconFlame,
  IconPackage,
} from '@tabler/icons-react';

import Box from '@mui/material/Box';
import Card from '@mui/material/Card';
import Divider from '@mui/material/Divider';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { formatDate } from '@/lib/dashboard/format';
import { formatGrams, formatNumber } from '@/lib/inventario/cafe';
import {
  contarPaquetesLote,
  type LoteDisponible,
} from '@/lib/ventas/inventario-disponible';
import { softAccentSx } from '@/theme/berry/soft-accent';

export type LoteInventarioCardProps = {
  lote: LoteDisponible;
};

export function LoteInventarioCard({ lote }: LoteInventarioCardProps) {
  const ts = useTranslations('sales');
  const locale = useLocale();
  const headingIdBase = useId();

  const formattedRoastDate = formatDate(locale, lote.fechaProduccion);
  const hasRoastDate = formattedRoastDate.length > 0;
  const roastDateLabel = hasRoastDate
    ? formattedRoastDate
    : ts('inventoryRoastDateMissing');
  const hasRoastType = lote.tipoTuesteCafeNombre !== null;
  const roastTypeLabel = lote.tipoTuesteCafeNombre ?? ts('inventoryRoastTypeMissing');
  const totalPackages = contarPaquetesLote(lote);
  const totalPackagesUnit =
    totalPackages === 1
      ? ts('inventoryPackagesUnitOne')
      : ts('inventoryPackagesUnitOther');
  const isSingleEntry =
    lote.gramajes.length === 1 && lote.gramajes[0]?.presentaciones.length === 1;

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
        borderLeft: 4,
        borderLeftColor: 'secondary.main',
        boxShadow: (theme) =>
          theme.customShadows?.z1 ?? '0 1px 2px 0 rgba(46, 49, 17, 0.12)',
        transition: 'border-color 150ms ease, box-shadow 150ms ease',
        '&:hover': {
          borderColor: 'secondary.main',
          boxShadow: (theme) =>
            theme.customShadows?.z8 ?? '0 8px 16px 0 rgba(46, 49, 17, 0.16)',
        },
      }}
    >
      <Stack
        direction="row"
        spacing={1.25}
        alignItems="flex-start"
        justifyContent="space-between"
        sx={{ px: 2, pt: 1.75, pb: 1.25, minWidth: 0 }}
      >
        <Stack direction="row" spacing={1.25} alignItems="center" sx={{ minWidth: 0 }}>
          <Box
            aria-hidden="true"
            sx={(theme) => ({
              width: 32,
              height: 32,
              borderRadius: '50%',
              display: 'grid',
              placeItems: 'center',
              flex: '0 0 auto',
              ...softAccentSx(theme, 'secondary', false),
            })}
          >
            <IconPackage size={18} />
          </Box>

          <Box sx={{ minWidth: 0 }}>
            <Typography
              variant="subtitle1"
              component="h3"
              aria-label={`${ts('inventoryLotLabel')}: ${lote.loteCodigo}`}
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
              columnGap={1.25}
              rowGap={0.25}
              sx={{ mt: 0.4, minWidth: 0 }}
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
                  sx={{ display: 'inline-flex', flex: '0 0 auto', color: 'secondary.main' }}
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
                  sx={{ display: 'inline-flex', flex: '0 0 auto', color: 'accent.main' }}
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

        <Box sx={{ flex: '0 0 auto', textAlign: 'right', minWidth: 0 }}>
          <Typography
            component="p"
            sx={{
              fontFamily: 'var(--font-brand-display)',
              fontSize: { xs: '1.25rem', sm: '1.4rem' },
              fontWeight: 700,
              lineHeight: 1,
              color: 'primary.main',
              fontVariantNumeric: 'tabular-nums',
              whiteSpace: 'nowrap',
            }}
          >
            {formatNumber(locale, totalPackages)}
            <Box
              component="span"
              sx={{
                fontFamily: 'var(--font-brand-body)',
                fontSize: '0.72rem',
                fontWeight: 600,
                color: 'text.secondary',
                ml: 0.5,
              }}
            >
              {totalPackagesUnit}
            </Box>
          </Typography>
        </Box>
      </Stack>

      <Divider sx={{ mx: 2 }} />

      <Stack spacing={1} sx={{ px: 2, py: 1.5, flex: 1, minWidth: 0 }}>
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
              <Typography
                id={headingId}
                component="h4"
                variant="caption"
                sx={{
                  display: 'block',
                  color: 'secondary.main',
                  fontWeight: 700,
                  letterSpacing: '0.04em',
                  lineHeight: 1.3,
                  mb: 0.25,
                  minWidth: 0,
                  overflowWrap: 'anywhere',
                }}
              >
                {gramajeTitle}
              </Typography>

              <Stack sx={{ minWidth: 0 }}>
                {gramaje.presentaciones.map((presentacion, index) => {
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
                        py: 0.5,
                        borderTop: index === 0 ? 0 : 1,
                        borderColor: 'divider',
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

                      {!isSingleEntry ? (
                        <Typography
                          component="span"
                          sx={{
                            flex: '0 0 auto',
                            whiteSpace: 'nowrap',
                            fontVariantNumeric: 'tabular-nums',
                          }}
                        >
                          <Box
                            component="span"
                            sx={{
                              fontFamily: 'var(--font-brand-display)',
                              fontSize: '1.05rem',
                              fontWeight: 700,
                              color: 'primary.main',
                            }}
                          >
                            {formatNumber(locale, presentacion.cantidadPaquetes)}
                          </Box>{' '}
                          <Box
                            component="span"
                            sx={{
                              fontSize: '0.72rem',
                              fontWeight: 600,
                              color: 'text.secondary',
                            }}
                          >
                            {packagesUnit}
                          </Box>
                        </Typography>
                      ) : null}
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
