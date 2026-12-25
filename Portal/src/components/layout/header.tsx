'use client';

import { type ReactNode, useRef, useState } from 'react';

import Box from '@mui/material/Box';
import Avatar from '@mui/material/Avatar';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import Chip from '@mui/material/Chip';
import ClickAwayListener from '@mui/material/ClickAwayListener';
import Divider from '@mui/material/Divider';
import Grow from '@mui/material/Grow';
import IconButton from '@mui/material/IconButton';
import List from '@mui/material/List';
import ListItemButton from '@mui/material/ListItemButton';
import ListItemIcon from '@mui/material/ListItemIcon';
import ListItemText from '@mui/material/ListItemText';
import Paper from '@mui/material/Paper';
import Popper from '@mui/material/Popper';
import Stack from '@mui/material/Stack';
import Tooltip from '@mui/material/Tooltip';
import Typography from '@mui/material/Typography';
import useMediaQuery from '@mui/material/useMediaQuery';
import { useColorScheme, useTheme, type SxProps, type Theme } from '@mui/material/styles';

import {
  IconBell,
  IconLogout,
  IconMenu2,
  IconMoon,
  IconSettings,
  IconSun,
  IconUser,
} from '@tabler/icons-react';

import { BrandLogo } from '@/components/brand/brand-logo';
import { HeaderBreadcrumbs } from '@/components/layout/breadcrumbs';
import { LanguageSelector } from '@/components/layout/language-selector';
import { getUserFirstName } from '@/lib/auth/display-name';
import { useTranslations } from '@/hooks/useTranslations';
import { getRuntimeConfig } from '@/lib/runtime-config';
import { softAccentSx } from '@/theme/berry/soft-accent';

export type HeaderProps = {
  user?: {
    name: string;
    email: string;
  };
  onLogout?: () => void;
  onToggleDrawer: () => void;
  compact?: boolean;
};

export function Header({ user, onLogout, onToggleDrawer, compact = false }: HeaderProps) {
  const t = useTranslations('common');
  const theme = useTheme();
  const downMD = useMediaQuery(theme.breakpoints.down('md'));
  const downSM = useMediaQuery(theme.breakpoints.down('sm'));
  const { APP_NAME } = getRuntimeConfig();

  const { mode, systemMode, setMode } = useColorScheme();
  const resolvedMode = mode === 'system' ? systemMode : mode;
  const logoTone = resolvedMode === 'dark' ? 'blanco' : 'color';

  function toggleTheme() {
    const next = resolvedMode === 'dark' ? 'light' : 'dark';
    setMode(next);
  }

  return (
    <Box
      sx={{
        display: 'flex',
        width: '100%',
        alignItems: 'center',
        gap: { xs: 0.25, sm: 1, md: compact ? 1.5 : 2 },
      }}
    >
      {/* logo & toggler */}
      <Box sx={{ width: downMD ? 'auto' : 228, display: 'flex', alignItems: 'center', minWidth: 0 }}>
        <IconButton
          sx={{
            ...theme.typography.commonAvatar,
            ...theme.typography.mediumAvatar,
            p: 0,
            overflow: 'hidden',
            flexShrink: 0,
            borderRadius: '8px',
            transition: 'all .2s ease-in-out',
            ...softAccentSx(theme, 'primary'),
          }}
          onClick={onToggleDrawer}
          aria-label={t('toggleSidebar')}
        >
          <IconMenu2 stroke={1.5} size={20} />
        </IconButton>
        {downMD ? (
          <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.75, ml: 0.75, minWidth: 0 }}>
            <BrandLogo
              variant="isotipo"
              tone={logoTone}
              size={compact ? 22 : 24}
              decorative={!downSM}
              priority
            />
            <Typography
              variant="h4"
              component="span"
              sx={{
                display: { xs: 'none', sm: 'block' },
                fontSize: '1.125rem',
                lineHeight: 1,
                letterSpacing: '-0.01em',
                whiteSpace: 'nowrap',
              }}
            >
              {APP_NAME}
            </Typography>
          </Box>
        ) : (
          <Box sx={{ ml: 1.5, minWidth: 0 }}>
            <BrandLogo
              variant="horizontal"
              tone={logoTone}
              size={compact ? 136 : 160}
              priority
            />
          </Box>
        )}
      </Box>

      <Box
        sx={{
          display: { xs: 'none', md: 'flex' },
          flex: '1 1 auto',
          minWidth: 0,
          ml: 1,
          mr: 2,
        }}
      >
        <HeaderBreadcrumbs compact={compact} />
      </Box>
      <Box sx={{ flexGrow: { xs: 1, md: 0 } }} />

      <NotificationSection />

      <Tooltip title={t('toggleTheme')}>
        <IconButton onClick={toggleTheme} size="small" aria-label={t('toggleTheme')}>
          {resolvedMode === 'dark' ? <IconSun stroke={1.5} size={20} /> : <IconMoon stroke={1.5} size={20} />}
        </IconButton>
      </Tooltip>

      <LanguageSelector />

      {user ? (
        <ProfileSection
          name={user.name}
          email={user.email}
          onLogout={onLogout}
          compact={compact}
        />
      ) : null}
    </Box>
  );
}

function HeaderAvatar({
  children,
  onClick,
  sx,
  ariaLabel,
  ariaControls,
  ariaHasPopup,
}: {
  children: ReactNode;
  onClick?: () => void;
  sx?: SxProps<Theme>;
  ariaLabel?: string;
  ariaControls?: string;
  ariaHasPopup?: boolean;
}) {
  const theme = useTheme();

  const sharedSx = {
    ...theme.typography.commonAvatar,
    ...theme.typography.mediumAvatar,
    ...softAccentSx(theme, 'primary'),
    ...sx,
  };

  // Los controles del header son botones reales para que reciban foco y se
  // activen con teclado; cuando el avatar es solo un adorno, se oculta a AT.
  if (onClick) {
    return (
      <IconButton
        onClick={onClick}
        aria-label={ariaLabel}
        aria-controls={ariaControls}
        aria-haspopup={ariaHasPopup}
        sx={{ ...sharedSx, p: 0 }}
      >
        {children}
      </IconButton>
    );
  }

  return (
    <Avatar variant="rounded" aria-hidden="true" sx={sharedSx}>
      {children}
    </Avatar>
  );
}

function NotificationSection() {
  const theme = useTheme();
  const t = useTranslations('common');
  const downMD = useMediaQuery(theme.breakpoints.down('md'));

  const anchorRef = useRef<HTMLDivElement | null>(null);
  const [open, setOpen] = useState(false);

  const accent = theme.vars?.palette.accent ?? theme.palette.accent;

  const handleToggle = () => setOpen((prev) => !prev);
  const handleClose = (event: MouseEvent | TouchEvent) => {
    if (anchorRef.current && anchorRef.current.contains(event.target as Node)) return;
    setOpen(false);
  };

  return (
    <>
      <Box ref={anchorRef} sx={{ ml: { xs: 0.25, sm: 1, md: 2 } }}>
        <HeaderAvatar
          ariaLabel={t('notifications')}
          ariaControls={open ? 'notification-menu' : undefined}
          ariaHasPopup
          onClick={handleToggle}
          sx={{
            transition: 'all .2s ease-in-out',
            ...softAccentSx(theme, 'accent', false),
            '&:hover, &[aria-controls="notification-menu"]': {
              color: accent.light,
              backgroundColor: accent.dark,
              ...theme.applyStyles('dark', {
                color: accent.contrastText,
                backgroundColor: accent.main,
              }),
            },
          }}
        >
          <IconBell stroke={1.5} size={20} />
        </HeaderAvatar>
      </Box>

      <Popper
        placement="bottom-end"
        open={open}
        anchorEl={anchorRef.current}
        transition
        sx={{ zIndex: theme.zIndex.modal }}
        modifiers={[
          { name: 'offset', options: { offset: [0, downMD ? 12 : 16] } },
          { name: 'preventOverflow', options: { padding: 8, altAxis: true } },
          {
            name: 'flip',
            options: { fallbackPlacements: ['bottom-start', 'top-end', 'top-start'] },
          },
        ]}
      >
        {({ TransitionProps }) => (
          <ClickAwayListener onClickAway={handleClose}>
            <Grow {...TransitionProps}>
              <Paper id="notification-menu" sx={{ maxWidth: 'min(330px, calc(100vw - 16px))' }}>
                <Card
                  variant="outlined"
                  sx={{
                    maxWidth: '100%',
                    border: 0,
                    boxShadow: theme.shadows[16],
                  }}
                >
                  <Stack sx={{ gap: 1.5, p: 2 }}>
                    <Stack
                      direction="row"
                      sx={{
                        alignItems: 'center',
                        justifyContent: 'space-between',
                        flexWrap: 'wrap',
                        gap: 1,
                      }}
                    >
                      <Stack direction="row" sx={{ gap: 1.25, alignItems: 'center' }}>
                        <Typography variant="subtitle1">{t('notifications')}</Typography>
                        <Chip
                          size="small"
                          label="0"
                          color="accent"
                          variant="filled"
                          sx={{ color: 'accent.contrastText', bgcolor: 'accent.main' }}
                        />
                      </Stack>
                      <Button size="small" disableElevation disabled>
                        {t('viewAll')}
                      </Button>
                    </Stack>
                    <Divider />
                    <Typography variant="body2" sx={{ color: 'text.secondary' }}>
                      {t('noNotifications')}
                    </Typography>
                  </Stack>
                </Card>
              </Paper>
            </Grow>
          </ClickAwayListener>
        )}
      </Popper>
    </>
  );
}

function ProfileSection({
  name,
  email,
  onLogout,
  compact = false,
}: {
  name: string;
  email: string;
  onLogout?: () => void;
  compact?: boolean;
}) {
  const theme = useTheme();
  const t = useTranslations('common');
  const borderRadius = theme.shape.borderRadius;
  const firstName = getUserFirstName(name, email);

  const anchorRef = useRef<HTMLDivElement | null>(null);
  const [open, setOpen] = useState(false);

  const handleToggle = () => setOpen((prev) => !prev);
  const handleClose = (event: MouseEvent | TouchEvent) => {
    if (anchorRef.current && anchorRef.current.contains(event.target as Node)) return;
    setOpen(false);
  };

  return (
    <>
      <Box ref={anchorRef}>
        <Chip
          slotProps={{ label: { sx: { lineHeight: 0 } } }}
          sx={{
            ml: { xs: 0.25, sm: 1, md: compact ? 1 : 2 },
            height: compact ? '38px' : '48px',
            alignItems: 'center',
            borderRadius: compact ? '22px' : '27px',
            transition: 'height .2s ease, border-radius .2s ease',
          }}
          icon={
            <Avatar
              variant="rounded"
              aria-hidden="true"
              sx={{
                typography: 'body2',
                fontWeight: 600,
                width: 'auto',
                minWidth: 36,
                height: compact ? 28 : 32,
                px: 1.25,
                borderRadius: '10px',
                margin: compact ? '4px 0 4px 6px !important' : '8px 0 8px 6px !important',
                transition: 'height .2s ease, margin .2s ease',
              }}
            >
              <Typography
                component="span"
                variant="body2"
                sx={{
                  fontWeight: 600,
                  lineHeight: 1.2,
                  whiteSpace: 'nowrap',
                  overflow: 'hidden',
                  textOverflow: 'ellipsis',
                  maxWidth: { xs: 120, sm: 180, md: 220 },
                }}
              >
                {firstName || <IconUser stroke={1.5} size={18} />}
              </Typography>
            </Avatar>
          }
          label={<IconSettings stroke={1.5} size={24} />}
          aria-label={`${t('userMenu')}: ${firstName || name}`}
          aria-controls={open ? 'profile-menu' : undefined}
          aria-haspopup="true"
          onClick={handleToggle}
          color="primary"
        />
      </Box>

      <Popper
        placement="bottom-end"
        open={open}
        anchorEl={anchorRef.current}
        transition
        sx={{ zIndex: theme.zIndex.modal }}
        modifiers={[
          { name: 'offset', options: { offset: [0, 14] } },
          { name: 'preventOverflow', options: { padding: 8, altAxis: true } },
          {
            name: 'flip',
            options: { fallbackPlacements: ['bottom-start', 'top-end', 'top-start'] },
          },
        ]}
      >
        {({ TransitionProps }) => (
          <ClickAwayListener onClickAway={handleClose}>
            <Grow {...TransitionProps}>
              <Paper id="profile-menu" sx={{ maxWidth: 'calc(100vw - 16px)' }}>
                <Card
                  variant="outlined"
                  sx={{
                    width: { xs: 'min(312px, calc(100vw - 16px))', sm: 'auto' },
                    maxWidth: '100%',
                    border: 0,
                    boxShadow: theme.shadows[16],
                  }}
                >
                  <Box sx={{ px: 2, pt: 2, pb: 1.5 }}>
                    <Typography variant="subtitle1" sx={{ fontWeight: 600, overflowWrap: 'anywhere' }}>
                      {name}
                    </Typography>
                    <Typography
                      variant="caption"
                      sx={{ color: 'text.secondary', overflowWrap: 'anywhere' }}
                    >
                      {email}
                    </Typography>
                  </Box>
                  <Divider />
                  <Box sx={{ p: 2, pt: 1.5 }}>
                    <List
                      component="nav"
                      sx={{
                        width: '100%',
                        maxWidth: 350,
                        minWidth: { xs: 0, sm: 280 },
                        borderRadius: `${borderRadius}px`,
                        '& .MuiListItemButton-root': { mt: 0.5 },
                      }}
                    >
                      <ListItemButton
                        sx={{ borderRadius: `${borderRadius}px` }}
                        onClick={() => {
                          setOpen(false);
                          onLogout?.();
                        }}
                      >
                        <ListItemIcon>
                          <IconLogout stroke={1.5} size={20} />
                        </ListItemIcon>
                        <ListItemText primary={<Typography variant="body2">{t('logout')}</Typography>} />
                      </ListItemButton>
                    </List>
                  </Box>
                </Card>
              </Paper>
            </Grow>
          </ClickAwayListener>
        )}
      </Popper>
    </>
  );
}
