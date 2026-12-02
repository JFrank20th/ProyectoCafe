'use client';

import type { ReactNode } from 'react';

import Link from 'next/link';

import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Chip from '@mui/material/Chip';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';

import {
  IconAlertCircle,
  IconAlertTriangle,
  IconBell,
  IconCircleCheck,
  IconInfoCircle,
} from '@tabler/icons-react';

import { SectionCard } from '@/components/dashboard/section-card';
import { useTranslations } from '@/hooks/useTranslations';
import {
  buildAlertasRentabilidad,
  resolverRutaAlerta,
  severidadAlertaLabelKey,
  tipoAlertaLabelKey,
  type AlertaCosto,
  type SeveridadAlertaCosto,
} from '@/lib/costos/rentabilidad';

export type AlertasRentabilidadProps = {
  alertas: readonly AlertaCosto[];
};

type SeverityMeta = {
  color: string;
  chipColor: 'error' | 'warning' | 'info' | 'default';
  icon: ReactNode;
};

function severityMeta(severidad: SeveridadAlertaCosto): SeverityMeta {
  switch (severidad) {
    case 4:
      return {
        color: 'error.main',
        chipColor: 'error',
        icon: <IconAlertCircle size={20} />,
      };
    case 3:
      return {
        color: 'warning.main',
        chipColor: 'warning',
        icon: <IconAlertTriangle size={20} />,
      };
    case 2:
      return {
        color: 'info.main',
        chipColor: 'info',
        icon: <IconInfoCircle size={20} />,
      };
    default:
      return {
        color: 'text.secondary',
        chipColor: 'default',
        icon: <IconInfoCircle size={20} />,
      };
  }
}

export function AlertasRentabilidad({ alertas }: AlertasRentabilidadProps) {
  const t = useTranslations('costos');
  const ordered = buildAlertasRentabilidad(alertas);

  return (
    <SectionCard
      title={t('alertsTitle')}
      subtitle={t('alertsSubtitle')}
      icon={<IconBell size={20} />}
      iconColor="warning.main"
      minHeight={160}
    >
      {ordered.length === 0 ? (
        <Stack
          direction="row"
          spacing={1.25}
          alignItems="center"
          sx={{ color: 'success.main', py: 1 }}
        >
          <IconCircleCheck size={22} />
          <Typography variant="body2" color="text.secondary">
            {t('noAlerts')}
          </Typography>
        </Stack>
      ) : (
        <Stack
          component="ul"
          role="list"
          spacing={1}
          aria-label={t('alertsTitle')}
          sx={{ listStyle: 'none', m: 0, p: 0, minWidth: 0 }}
        >
          {ordered.map((alerta) => {
            const meta = severityMeta(alerta.severidad);
            const title = t(tipoAlertaLabelKey(alerta.tipo));
            const href = resolverRutaAlerta(alerta);

            return (
              <Box
                component="li"
                key={`${alerta.tipo}-${alerta.entidad}-${alerta.entidadId ?? 'na'}-${alerta.mensaje}`}
                sx={{
                  display: 'flex',
                  alignItems: 'flex-start',
                  gap: 1.25,
                  border: 1,
                  borderColor: 'divider',
                  borderRadius: 1,
                  px: 1.25,
                  py: 1,
                  minWidth: 0,
                  flexWrap: { xs: 'wrap', sm: 'nowrap' },
                }}
              >
                <Box
                  aria-hidden="true"
                  sx={{
                    width: 32,
                    height: 32,
                    borderRadius: '50%',
                    display: 'grid',
                    placeItems: 'center',
                    bgcolor: 'action.hover',
                    color: meta.color,
                    flex: '0 0 auto',
                  }}
                >
                  {meta.icon}
                </Box>

                <Stack spacing={0.5} sx={{ flex: 1, minWidth: 0 }}>
                  <Stack
                    direction="row"
                    spacing={0.75}
                    alignItems="center"
                    useFlexGap
                    flexWrap="wrap"
                  >
                    <Typography variant="body2" sx={{ fontWeight: 600 }}>
                      {title}
                    </Typography>
                    <Chip
                      size="small"
                      color={meta.chipColor}
                      label={t(severidadAlertaLabelKey(alerta.severidad))}
                    />
                    {alerta.entidad ? (
                      <Typography variant="caption" color="text.secondary">
                        {alerta.entidad}
                        {alerta.entidadId != null ? ` #${alerta.entidadId}` : ''}
                      </Typography>
                    ) : null}
                  </Stack>
                  <Typography
                    variant="body2"
                    color="text.secondary"
                    sx={{ overflowWrap: 'anywhere' }}
                  >
                    {alerta.mensaje}
                  </Typography>
                </Stack>

                {href ? (
                  <Link
                    href={href}
                    style={{ textDecoration: 'none', flex: '0 0 auto' }}
                  >
                    <Button
                      size="small"
                      variant="text"
                      aria-label={`${t('viewEntity')}: ${title}`}
                    >
                      {t('viewEntity')}
                    </Button>
                  </Link>
                ) : null}
              </Box>
            );
          })}
        </Stack>
      )}
    </SectionCard>
  );
}
