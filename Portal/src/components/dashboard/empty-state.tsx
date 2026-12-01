'use client';

import type { ReactNode } from 'react';

import Link from 'next/link';

import InboxOutlinedIcon from '@mui/icons-material/InboxOutlined';

import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import Typography from '@mui/material/Typography';
import type { SxProps, Theme } from '@mui/material/styles';

export type EmptyStateProps = {
  title: string;
  description?: string;
  actionLabel?: string;
  actionHref?: string;
  icon?: ReactNode;
  compact?: boolean;
  sx?: SxProps<Theme>;
};

export function EmptyState({
  title,
  description,
  actionLabel,
  actionHref,
  icon,
  compact = true,
  sx,
}: EmptyStateProps) {
  return (
    <Card
      variant="outlined"
      sx={[
        {
          height: '100%',
          minHeight: compact ? 190 : 260,
          display: 'flex',
          flexDirection: 'column',
        },
        ...(Array.isArray(sx) ? sx : sx ? [sx] : []),
      ]}
    >
      <CardContent
        sx={{
          flex: 1,
          display: 'flex',
          flexDirection: 'column',
          alignItems: 'center',
          justifyContent: 'center',
          textAlign: 'center',
          gap: 1,
          py: compact ? 3 : 5,
        }}
      >
        <Box aria-hidden="true" sx={{ color: 'text.secondary', display: 'flex' }}>
          {icon ?? <InboxOutlinedIcon fontSize="large" />}
        </Box>
        <Typography variant="subtitle2" component="h2" sx={{ fontWeight: 600 }}>
          {title}
        </Typography>
        {description ? (
          <Typography variant="body2" color="text.secondary" sx={{ maxWidth: 420 }}>
            {description}
          </Typography>
        ) : null}
        {actionLabel && actionHref ? (
          <Link href={actionHref} style={{ textDecoration: 'none' }}>
            <Button size="small" variant="outlined" sx={{ mt: 0.5 }}>
              {actionLabel}
            </Button>
          </Link>
        ) : null}
      </CardContent>
    </Card>
  );
}
