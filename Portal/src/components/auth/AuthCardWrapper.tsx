'use client';

import type { ReactNode } from 'react';

import Box from '@mui/material/Box';
import Paper from '@mui/material/Paper';

export function AuthCardWrapper({ children }: { children: ReactNode }) {
  return (
    <Paper
      elevation={0}
      sx={{
        width: '100%',
        maxWidth: { xs: 400, lg: 475 },
        margin: { xs: 2.5, md: 3 },
        border: 1,
        borderColor: 'divider',
        backgroundColor: 'background.paper',
        boxShadow: (theme) => theme.shadows[8],
        '& > *': {
          flexGrow: 1,
          flexBasis: '50%',
        },
      }}
    >
      <Box sx={{ p: { xs: 2, sm: 3, xl: 5 } }}>{children}</Box>
    </Paper>
  );
}
