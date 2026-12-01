'use client';

import ErrorOutlineIcon from '@mui/icons-material/ErrorOutline';

import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import type { SxProps, Theme } from '@mui/material/styles';

export type SectionErrorProps = {
  title: string;
  message: string;
  retryLabel: string;
  onRetry: () => void;
  sx?: SxProps<Theme>;
};

export function SectionError({
  title,
  message,
  retryLabel,
  onRetry,
  sx,
}: SectionErrorProps) {
  return (
    <Card
      variant="outlined"
      sx={[
        { height: '100%', minHeight: 190, display: 'flex', flexDirection: 'column' },
        ...(Array.isArray(sx) ? sx : sx ? [sx] : []),
      ]}
    >
      <CardContent
        sx={{
          flex: 1,
          display: 'flex',
          flexDirection: 'column',
          justifyContent: 'center',
          gap: 1.25,
        }}
      >
        <Stack direction="row" spacing={1} alignItems="center">
          <Box aria-hidden="true" sx={{ color: 'error.main', display: 'flex' }}>
            <ErrorOutlineIcon fontSize="small" />
          </Box>
          <Typography variant="subtitle2" component="h2" sx={{ fontWeight: 600 }}>
            {title}
          </Typography>
        </Stack>
        <Typography variant="body2" color="text.secondary">
          {message}
        </Typography>
        <Button
          size="small"
          variant="outlined"
          onClick={onRetry}
          sx={{ alignSelf: 'flex-start' }}
        >
          {retryLabel}
        </Button>
      </CardContent>
    </Card>
  );
}
