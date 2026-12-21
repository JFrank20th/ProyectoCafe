'use client';

import Link from 'next/link';

import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Typography from '@mui/material/Typography';

import { IconUsers } from '@tabler/icons-react';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { formatInteger } from '@/lib/dashboard/format';
import type { ClientesDashboard } from '@/lib/dashboard/types';
import { VENTAS_ROUTE } from '@/lib/routes';

import { SectionCard } from './section-card';

export type ClientsSummaryCardProps = {
  data: ClientesDashboard;
};

export function ClientsSummaryCard({ data }: ClientsSummaryCardProps) {
  const t = useTranslations('dashboard');
  const locale = useLocale();

  return (
    <SectionCard
      title={t('clientesSummaryTitle')}
      subtitle={t('clientsSummarySubtitle')}
      icon={<IconUsers size={20} />}
      iconColor="info.main"
      tooltip={t('formulaClientes')}
      tooltipLabel={t('formulaLabel')}
      action={
        <Link href={VENTAS_ROUTE} style={{ textDecoration: 'none' }}>
          <Button size="small" variant="outlined" aria-label={t('clientsViewAllAria')}>
            {t('clientsViewAll')}
          </Button>
        </Link>
      }
      minHeight={190}
    >
      <Box
        sx={{
          display: 'grid',
          gap: 1.25,
          gridTemplateColumns: {
            xs: 'minmax(0, 1fr)',
            sm: 'repeat(2, minmax(0, 1fr))',
          },
        }}
      >
        <Box
          sx={{
            minWidth: 0,
            border: 1,
            borderColor: 'divider',
            borderRadius: 1,
            px: 1.5,
            py: 1.25,
            bgcolor: 'background.default',
          }}
        >
          <Typography variant="caption" color="text.secondary" sx={{ display: 'block' }}>
            {t('activeClients')}
          </Typography>
          <Typography
            component="p"
            aria-label={`${t('activeClients')}: ${formatInteger(locale, data.activos)}`}
            sx={{
              fontFamily: 'var(--font-brand-display)',
              fontSize: '1.6rem',
              fontWeight: 600,
              lineHeight: 1.2,
              mt: 0.25,
            }}
          >
            {formatInteger(locale, data.activos)}
          </Typography>
        </Box>

        <Box
          sx={{
            minWidth: 0,
            border: 1,
            borderColor: 'divider',
            borderRadius: 1,
            px: 1.5,
            py: 1.25,
            bgcolor: 'background.default',
          }}
        >
          <Typography variant="caption" color="text.secondary" sx={{ display: 'block' }}>
            {t('newClients')}
          </Typography>
          <Typography
            component="p"
            aria-label={`${t('newClients')}: ${formatInteger(locale, data.nuevosPeriodo)}`}
            sx={{
              fontFamily: 'var(--font-brand-display)',
              fontSize: '1.6rem',
              fontWeight: 600,
              lineHeight: 1.2,
              mt: 0.25,
            }}
          >
            {formatInteger(locale, data.nuevosPeriodo)}
          </Typography>
        </Box>
      </Box>

      <Typography
        variant="caption"
        color="text.secondary"
        sx={{ display: 'block', mt: 1.25, overflowWrap: 'anywhere' }}
      >
        {t('clientsNoAmountsNote')}
      </Typography>
    </SectionCard>
  );
}
