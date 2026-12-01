'use client';

import Box from '@mui/material/Box';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import Skeleton from '@mui/material/Skeleton';
import Stack from '@mui/material/Stack';

export function DashboardKpiSkeleton() {
  return (
    <Card variant="outlined" sx={{ height: '100%', minHeight: 190 }}>
      <CardContent sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
        <Stack direction="row" spacing={1} alignItems="center">
          <Skeleton variant="circular" width={36} height={36} />
          <Skeleton variant="text" width="55%" />
        </Stack>
        <Skeleton variant="text" width="70%" height={48} />
        <Skeleton variant="text" width="85%" />
        <Skeleton variant="text" width="65%" />
        <Box sx={{ mt: 'auto', pt: 1 }}>
          <Skeleton variant="rounded" width={110} height={24} />
        </Box>
      </CardContent>
    </Card>
  );
}

export function DashboardSectionSkeleton({
  height = 300,
  rows = 3,
}: {
  height?: number;
  rows?: number;
}) {
  return (
    <Card variant="outlined" sx={{ height: '100%', minHeight: height }}>
      <CardContent sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
        <Stack direction="row" spacing={1} alignItems="center">
          <Skeleton variant="circular" width={36} height={36} />
          <Skeleton variant="text" width="45%" />
        </Stack>
        {rows > 0 ? (
          <Stack spacing={1}>
            {Array.from({ length: rows }, (_, index) => (
              <Skeleton key={index} variant="text" width={`${90 - index * 8}%`} />
            ))}
          </Stack>
        ) : null}
        <Skeleton variant="rounded" sx={{ flex: 1, minHeight: height - 130 }} />
      </CardContent>
    </Card>
  );
}

export function DashboardKpiSkeletonGrid({ count = 4 }: { count?: number }) {
  return (
    <Box
      sx={{
        display: 'grid',
        gap: 2,
        gridTemplateColumns: {
          xs: 'minmax(0, 1fr)',
          sm: 'repeat(2, minmax(0, 1fr))',
          lg: 'repeat(4, minmax(0, 1fr))',
        },
      }}
    >
      {Array.from({ length: count }, (_, index) => (
        <DashboardKpiSkeleton key={index} />
      ))}
    </Box>
  );
}
