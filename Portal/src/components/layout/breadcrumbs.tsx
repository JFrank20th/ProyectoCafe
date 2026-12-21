'use client';

import { Fragment, useMemo, type ElementType } from 'react';
import Link from 'next/link';
import { usePathname } from 'next/navigation';

import Box from '@mui/material/Box';
import Card from '@mui/material/Card';
import Typography from '@mui/material/Typography';
import MuiBreadcrumbs from '@mui/material/Breadcrumbs';

import { IconChevronRight, IconHome2 } from '@tabler/icons-react';

import { findBreadcrumbMatch, type BreadcrumbMatch } from '@/lib/navigation';
import { DASHBOARD_ROUTE } from '@/lib/routes';
import { useTranslations } from '@/hooks/useTranslations';

function useBreadcrumbMatch(): BreadcrumbMatch | null {
  const pathname = usePathname();
  return useMemo(() => findBreadcrumbMatch(pathname), [pathname]);
}

function useBreadcrumbLabels(match: BreadcrumbMatch) {
  const t = useTranslations('navigation');
  const pageTitle = t(match.itemLabelKey);
  const sectionLabel =
    match.sectionLabelKey && match.sectionLabelKey !== 'main' ? t(match.sectionLabelKey) : null;

  const ancestors = [
    ...(sectionLabel && sectionLabel !== pageTitle ? [sectionLabel] : []),
    ...match.trailLabelKeys.map((key) => t(key)),
  ];

  return { pageTitle, ancestors };
}

function HomeLink({ iconSize }: { iconSize: number }) {
  const t = useTranslations('navigation');

  return (
    <Box
      component={Link}
      href={DASHBOARD_ROUTE}
      aria-label={t('dashboard')}
      sx={{
        display: 'inline-flex',
        alignItems: 'center',
        color: 'text.secondary',
        textDecoration: 'none',
        flexShrink: 0,
        '&:hover': { color: 'primary.main' },
      }}
    >
      <IconHome2 stroke={1.5} size={iconSize} />
    </Box>
  );
}

export function HeaderBreadcrumbs({ compact = false }: { compact?: boolean }) {
  const match = useBreadcrumbMatch();

  if (!match) return null;

  return <HeaderBreadcrumbsContent match={match} compact={compact} />;
}

function HeaderBreadcrumbsContent({
  match,
  compact,
}: {
  match: BreadcrumbMatch;
  compact: boolean;
}) {
  const { pageTitle, ancestors } = useBreadcrumbLabels(match);

  if (compact) {
    return (
      <Box
        component="nav"
        aria-label="breadcrumb"
        sx={{ display: 'flex', alignItems: 'center', gap: 0.75, minWidth: 0 }}
      >
        <HomeLink iconSize={15} />
        {ancestors.map((label, index) => (
          <Fragment key={`${label}-${index}`}>
            <IconChevronRight stroke={1.5} size={13} style={{ flexShrink: 0, opacity: 0.7 }} />
            <Typography variant="caption" noWrap sx={{ color: 'text.secondary' }}>
              {label}
            </Typography>
          </Fragment>
        ))}
        <IconChevronRight stroke={1.5} size={13} style={{ flexShrink: 0, opacity: 0.7 }} />
        <Typography
          component="span"
          variant="subtitle2"
          noWrap
          sx={{ fontWeight: 600, color: 'text.primary', minWidth: 0 }}
        >
          {pageTitle}
        </Typography>
      </Box>
    );
  }

  return (
    <Box
      component="nav"
      aria-label="breadcrumb"
      sx={{
        display: 'flex',
        flexDirection: 'column',
        justifyContent: 'center',
        gap: 0.25,
        minWidth: 0,
      }}
    >
      {ancestors.length > 0 ? (
        <MuiBreadcrumbs
          aria-label="breadcrumb"
          maxItems={4}
          separator={<IconChevronRight stroke={1.5} size="13px" />}
          sx={{
            '& .MuiBreadcrumbs-separator': { mx: 0.5 },
            '& .MuiBreadcrumbs-ol': { flexWrap: 'nowrap' },
          }}
        >
          <HomeLink iconSize={13} />
          {ancestors.map((label, index) => (
            <Typography key={`${label}-${index}`} component="span" variant="caption" noWrap sx={{ color: 'text.secondary' }}>
              {label}
            </Typography>
          ))}
        </MuiBreadcrumbs>
      ) : null}

      <Typography
        component="span"
        variant="subtitle1"
        noWrap
        sx={{ fontWeight: 700, lineHeight: 1.25, color: 'text.primary' }}
      >
        {pageTitle}
      </Typography>
    </Box>
  );
}

/** Tarjeta de título/breadcrumb para pantallas pequeñas, donde el header no tiene espacio. */
export function AppBreadcrumbs() {
  const match = useBreadcrumbMatch();
  const t = useTranslations('navigation');

  if (!match) return null;

  const pageTitle = t(match.itemLabelKey);
  const sectionLabel =
    match.sectionLabelKey && match.sectionLabelKey !== 'main' ? t(match.sectionLabelKey) : null;
  const ancestors = [
    ...(sectionLabel && sectionLabel !== pageTitle ? [sectionLabel] : []),
    ...match.trailLabelKeys.map((key) => t(key)),
  ];

  return (
    <Card sx={{ mb: 3, bgcolor: 'background.paper' }}>
      <Box sx={{ p: 1.25, px: 2 }}>
        <Box sx={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', gap: 1 }}>
          <Typography variant="h4" sx={{ fontWeight: 500 }}>
            {pageTitle}
          </Typography>

          <MuiBreadcrumbs
            aria-label="breadcrumb"
            maxItems={8}
            separator={<IconChevronRight stroke={1.5} size="16px" />}
            sx={{ '& .MuiBreadcrumbs-separator': { width: 16, mx: 0.75 } }}
          >
            <Typography
              component={Link as unknown as ElementType}
              href={DASHBOARD_ROUTE}
              variant="caption"
              sx={{
                display: 'flex',
                alignContent: 'center',
                alignItems: 'center',
                textDecoration: 'none',
                color: 'text.secondary',
              }}
            >
              <Box component="span" sx={{ mr: 0.75, display: 'inline-flex' }}>
                <IconHome2 stroke={1.5} size={16} />
              </Box>
              {t('dashboard')}
            </Typography>

            {ancestors.map((label, index) => (
              <Typography key={`${label}-${index}`} component="span" variant="caption" sx={{ color: 'text.secondary' }}>
                {label}
              </Typography>
            ))}

            <Typography component="span" variant="caption" sx={{ color: 'text.secondary' }}>
              {pageTitle}
            </Typography>
          </MuiBreadcrumbs>
        </Box>
      </Box>
    </Card>
  );
}
