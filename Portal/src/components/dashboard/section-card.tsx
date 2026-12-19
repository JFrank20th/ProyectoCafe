'use client';

import type { ReactNode } from 'react';

import InfoOutlinedIcon from '@mui/icons-material/InfoOutlined';

import Box from '@mui/material/Box';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import IconButton from '@mui/material/IconButton';
import Stack from '@mui/material/Stack';
import Tooltip from '@mui/material/Tooltip';
import Typography from '@mui/material/Typography';
import type { SxProps, Theme } from '@mui/material/styles';

import { softAccentSx } from '@/theme/berry/soft-accent';

export type SectionCardProps = {
  title: string;
  subtitle?: ReactNode;
  icon?: ReactNode;
  /** Token de color del tema para el icono, por ejemplo `primary.main`. */
  iconColor?: string;
  tooltip?: string;
  tooltipLabel?: string;
  action?: ReactNode;
  children: ReactNode;
  sx?: SxProps<Theme>;
  contentSx?: SxProps<Theme>;
  minHeight?: number;
};

export function SectionCard({
  title,
  subtitle,
  icon,
  iconColor,
  tooltip,
  tooltipLabel,
  action,
  children,
  sx,
  contentSx,
  minHeight = 190,
}: SectionCardProps) {
  const headerAction =
    tooltip || action ? (
      <Stack direction="row" spacing={0.5} alignItems="center">
        {tooltip ? (
          <Tooltip title={tooltip} arrow>
            <IconButton size="small" aria-label={tooltipLabel ?? tooltip}>
              <InfoOutlinedIcon fontSize="small" />
            </IconButton>
          </Tooltip>
        ) : null}
        {action}
      </Stack>
    ) : undefined;

  return (
    <Card
      variant="outlined"
      sx={
        sx
          ? [
              {
                height: '100%',
                minHeight,
                display: 'flex',
                flexDirection: 'column',
                minWidth: 0,
              },
              ...(Array.isArray(sx) ? sx : [sx]),
            ]
          : {
              height: '100%',
              minHeight,
              display: 'flex',
              flexDirection: 'column',
              minWidth: 0,
            }
      }
    >
      <CardHeader
        sx={{ px: 2, pt: 2, pb: 0.5, alignItems: 'flex-start', minWidth: 0 }}
        avatar={
          icon ? (
            <Box
              aria-hidden="true"
              sx={(theme) => ({
                width: 36,
                height: 36,
                borderRadius: '50%',
                display: 'grid',
                placeItems: 'center',
                flex: '0 0 auto',
                ...(iconColor === 'accent.main'
                  ? softAccentSx(theme, 'accent', false)
                  : {
                      bgcolor: 'action.hover',
                      color: iconColor ?? 'text.secondary',
                    }),
              })}
            >
              {icon}
            </Box>
          ) : undefined
        }
        title={
          <Typography
            variant="subtitle2"
            component="h2"
            color="text.secondary"
            sx={{ fontWeight: 600, overflowWrap: 'anywhere' }}
          >
            {title}
          </Typography>
        }
        subheader={subtitle}
        action={headerAction}
      />
      <CardContent
        sx={
          contentSx
            ? [
                {
                  px: 2,
                  pt: 0.5,
                  pb: 2,
                  flex: 1,
                  minWidth: 0,
                  display: 'flex',
                  flexDirection: 'column',
                },
                ...(Array.isArray(contentSx) ? contentSx : [contentSx]),
              ]
            : {
                px: 2,
                pt: 0.5,
                pb: 2,
                flex: 1,
                minWidth: 0,
                display: 'flex',
                flexDirection: 'column',
              }
        }
      >
        {children}
      </CardContent>
    </Card>
  );
}
