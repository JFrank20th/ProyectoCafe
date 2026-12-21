'use client';

import type { ReactNode } from 'react';
import { useEffect, useState } from 'react';

import AppBar from '@mui/material/AppBar';
import Box from '@mui/material/Box';
import Toolbar from '@mui/material/Toolbar';
import useMediaQuery from '@mui/material/useMediaQuery';
import { useTheme } from '@mui/material/styles';

import { AppSidebar } from '@/components/layout/app-sidebar';
import { AppBreadcrumbs } from '@/components/layout/breadcrumbs';
import { Customization } from '@/components/layout/customization/Customization';
import { Header } from '@/components/layout/header';
import { Footer } from '@/components/layout/footer';
import MainContentStyled from '@/components/layout/main-content-styled';
import { useUiConfig } from '@/hooks/useUiConfig';
import { withAlpha } from '@/theme/berry/color-utils';
import { berryHeaderCompactHeight, berryHeaderHeight } from '@/theme/berry/constants';

export type MainLayoutProps = {
  children: ReactNode;
  user?: {
    name: string;
    email: string;
  };
  onLogout?: () => void;
};

export function MainLayout({ children, user, onLogout }: MainLayoutProps) {
  const theme = useTheme();
  const downMD = useMediaQuery(theme.breakpoints.down('md'));

  const {
    state: { borderRadius },
  } = useUiConfig();

  const [drawerOpen, setDrawerOpen] = useState(true);
  const [compactHeader, setCompactHeader] = useState(false);

  useEffect(() => {
    if (downMD) {
      setDrawerOpen(false);
    } else {
      setDrawerOpen(true);
    }
  }, [downMD]);

  useEffect(() => {
    let frame = 0;

    const update = () => {
      frame = 0;
      setCompactHeader(window.scrollY > 24);
    };

    const onScroll = () => {
      if (frame) return;
      frame = window.requestAnimationFrame(update);
    };

    update();
    window.addEventListener('scroll', onScroll, { passive: true });

    return () => {
      window.removeEventListener('scroll', onScroll);
      if (frame) window.cancelAnimationFrame(frame);
    };
  }, []);

  function toggleDrawer() {
    setDrawerOpen((prev) => !prev);
  }

  const paperColor = theme.vars?.palette.background.paper ?? theme.palette.background.paper;

  return (
    <Box sx={{ display: 'flex' }}>
      <AppBar
        enableColorOnDark
        position="fixed"
        color="inherit"
        elevation={0}
        sx={{
          bgcolor: compactHeader ? withAlpha(paperColor, 0.9) : 'background.paper',
          backdropFilter: compactHeader ? 'blur(10px)' : 'none',
          WebkitBackdropFilter: compactHeader ? 'blur(10px)' : 'none',
          borderBottom: '1px solid',
          borderColor: compactHeader ? 'divider' : 'transparent',
          boxShadow: compactHeader ? theme.shadows[2] : 'none',
          transition: theme.transitions.create(
            ['background-color', 'border-color', 'box-shadow', 'backdrop-filter'],
            { duration: theme.transitions.duration.shorter },
          ),
          zIndex: (t) => t.zIndex.drawer + 1,
        }}
      >
        <Toolbar
          sx={{
            height: compactHeader ? berryHeaderCompactHeight : berryHeaderHeight,
            minHeight: '0 !important',
            px: 2,
            py: 0,
            overflow: 'hidden',
            transition: theme.transitions.create('height', {
              duration: theme.transitions.duration.shorter,
              easing: theme.transitions.easing.easeOut,
            }),
          }}
        >
          <Header user={user} onLogout={onLogout} onToggleDrawer={toggleDrawer} compact={compactHeader} />
        </Toolbar>
      </AppBar>

      <AppSidebar
        open={drawerOpen}
        onClose={() => setDrawerOpen(false)}
        headerCompact={compactHeader}
      />

      <MainContentStyled open={drawerOpen} borderRadius={borderRadius}>
        <Box
          sx={{
            px: { xs: 0 },
            minHeight: 'calc(100vh - 128px)',
            display: 'flex',
            flexDirection: 'column',
          }}
        >
          <Box sx={{ display: { xs: 'block', md: 'none' } }}>
            <AppBreadcrumbs />
          </Box>
          <Box sx={{ flex: 1, width: '100%' }}>{children}</Box>
          <Footer />
        </Box>
      </MainContentStyled>

      <Customization headerCompact={compactHeader} />
    </Box>
  );
}
