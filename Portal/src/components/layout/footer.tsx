'use client';

import Box from '@mui/material/Box';
import Divider from '@mui/material/Divider';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import { useTheme } from '@mui/material/styles';

import { BRAND } from '@/brand/tokens';
import { useTranslations } from '@/hooks/useTranslations';
import { todayBusinessDate } from '@/lib/fechas';
import { getRuntimeConfig } from '@/lib/runtime-config';

export function Footer() {
  const t = useTranslations('footer');
  const theme = useTheme();
  const { APP_VERSION } = getRuntimeConfig();
  const year = todayBusinessDate().slice(0, 4);

  return (
    <Box component="footer" sx={{ mt: 'auto', pt: 2 }}>
      <Divider sx={{ mb: 2 }} />
      <Stack
        direction={{ xs: 'column', md: 'row' }}
        spacing={1.5}
        alignItems="center"
        justifyContent="space-between"
      >
        <Stack
          spacing={0.25}
          sx={{ alignItems: { xs: 'center', md: 'flex-start' }, textAlign: { xs: 'center', md: 'left' } }}
        >
          <Typography variant="caption" sx={{ color: 'text.secondary' }}>
            {t('copyright', { year })}
          </Typography>
          <Typography
            variant="caption"
            sx={{
              fontFamily: theme.typography.h6.fontFamily,
              letterSpacing: '0.02em',
              color: 'text.secondary',
            }}
          >
            {BRAND.tagline}
          </Typography>
        </Stack>
        <Typography variant="caption" sx={{ color: 'text.secondary', fontSize: '0.6875rem' }}>
          {t('version', { version: APP_VERSION })}
        </Typography>
      </Stack>
    </Box>
  );
}
