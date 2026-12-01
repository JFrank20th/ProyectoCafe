'use client';

import type { ReactNode } from 'react';

import Link from 'next/link';

import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';

import {
  IconAlertCircle,
  IconAlertTriangle,
  IconBell,
  IconCircleCheck,
  IconInfoCircle,
} from '@tabler/icons-react';

import { useTranslations } from '@/hooks/useTranslations';
import type {
  DashboardAlert,
  DashboardAlertSeverity,
} from '@/lib/dashboard/alerts';

import { SectionCard } from './section-card';

export type DashboardAlertsProps = {
  alerts: readonly DashboardAlert[];
};

type SeverityMeta = {
  color: string;
  icon: ReactNode;
};

function severityMeta(severity: DashboardAlertSeverity): SeverityMeta {
  switch (severity) {
    case 'error':
      return { color: 'error.main', icon: <IconAlertCircle size={20} /> };
    case 'warning':
      return { color: 'warning.main', icon: <IconAlertTriangle size={20} /> };
    case 'info':
      return { color: 'info.main', icon: <IconInfoCircle size={20} /> };
    default:
      return { color: 'success.main', icon: <IconCircleCheck size={20} /> };
  }
}

export function DashboardAlerts({ alerts }: DashboardAlertsProps) {
  const t = useTranslations('dashboard');

  if (alerts.length === 0) return null;

  return (
    <SectionCard
      title={t('alertsTitle')}
      subtitle={t('alertsSubtitle')}
      icon={<IconBell size={20} />}
      iconColor="warning.main"
      tooltip={t('alertsTooltip')}
      tooltipLabel={t('formulaLabel')}
      minHeight={160}
    >
      <Stack
        component="ul"
        role="list"
        spacing={1}
        aria-label={t('alertsAria')}
        sx={{ listStyle: 'none', m: 0, p: 0, minWidth: 0 }}
      >
        {alerts.map((alert) => {
          const meta = severityMeta(alert.severity);
          const message = t(alert.messageKey, alert.params);

          return (
            <Box
              component="li"
              key={alert.id}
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

              <Typography
                variant="body2"
                sx={{ flex: 1, minWidth: 0, overflowWrap: 'anywhere', alignSelf: 'center' }}
              >
                {message}
              </Typography>

              {alert.href ? (
                <Link href={alert.href} style={{ textDecoration: 'none', flex: '0 0 auto' }}>
                  <Button
                    size="small"
                    variant="text"
                    aria-label={`${t('alertsView')}: ${message}`}
                  >
                    {t('alertsView')}
                  </Button>
                </Link>
              ) : null}
            </Box>
          );
        })}
      </Stack>
    </SectionCard>
  );
}
