'use client';

import Alert from '@mui/material/Alert';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Typography from '@mui/material/Typography';

import { useTranslations } from '@/hooks/useTranslations';

export type FasePosteriorPanelProps = {
  title: string;
  descriptionKey: string;
};

export function FasePosteriorPanel({ title, descriptionKey }: FasePosteriorPanelProps) {
  const t = useTranslations('costos');

  return (
    <Card variant="outlined">
      <CardHeader title={title} />
      <CardContent sx={{ pt: 0 }}>
        <Alert severity="info">
          <Typography variant="subtitle2">{t('phaseLaterTitle')}</Typography>
          <Typography variant="body2">{t(descriptionKey)}</Typography>
        </Alert>
      </CardContent>
    </Card>
  );
}
