'use client';

import { useEffect, useMemo, useState } from 'react';

import Link from 'next/link';

import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Chip from '@mui/material/Chip';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import MenuItem from '@mui/material/MenuItem';
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { invalidateApiCache } from '@/lib/api/client';
import { useAuth } from '@/lib/auth/AuthProvider';
import { WEB_HISTORIAS_NUEVO_ROUTE, webHistoriaPath } from '@/lib/routes';
import {
  changeAdminStoryState,
  deleteAdminStory,
  listAdminStories,
  listWebMedia,
  resolveWebError,
} from '@/lib/web/api';
import {
  ESTADOS_CONTENIDO,
  estadoContenidoColor,
  estadoContenidoKey,
  filterAdminStories,
  formatWebDate,
  normalizeStoryBlocks,
} from '@/lib/web/content';
import { findMediaUrlById } from '@/lib/web/media';
import type {
  AdminStoryDto,
  EstadoContenidoPublico,
  MediaVariantDto,
} from '@/lib/web/types';

import { ResponsiveTable } from '@/components/ui/responsive-table';
import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import {
  StoryPreviewDialog,
  type StoryPreviewData,
} from '@/components/web/story-preview-dialog';

type PreviewState = {
  story: AdminStoryDto;
  data: StoryPreviewData;
  coverUrl: string | null;
};

export default function WebHistoriasPage() {
  const tw = useTranslations('web');
  const tc = useTranslations('common');
  const nav = useTranslations('navigation');
  const locale = useLocale();
  const { has } = useAuth();

  const canView = has('Web.Historias', 'Ver');
  const canCreate = has('Web.Historias', 'Crear');
  const canEdit = has('Web.Historias', 'Editar');
  const canDelete = has('Web.Historias', 'Eliminar');
  const canViewMedia = has('Web.Medios', 'Ver');

  const [stories, setStories] = useState<AdminStoryDto[]>([]);
  const [media, setMedia] = useState<MediaVariantDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [query, setQuery] = useState('');
  const [estado, setEstado] = useState<'all' | EstadoContenidoPublico>('all');
  const [refreshToken, setRefreshToken] = useState(0);
  const [busyId, setBusyId] = useState<number | null>(null);
  const [preview, setPreview] = useState<PreviewState | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<AdminStoryDto | null>(null);
  const [deleting, setDeleting] = useState(false);
  const [deleteError, setDeleteError] = useState<string | null>(null);

  const errorMessages = useMemo(
    () => ({
      conflict: tw('conflictError'),
      forbidden: tw('forbiddenError'),
      notFound: tw('notFoundError'),
    }),
    [tw],
  );

  useEffect(() => {
    if (!canView) {
      setStories([]);
      setLoading(false);
      return;
    }

    let cancelled = false;
    setLoading(true);
    setError(null);

    void (async () => {
      try {
        const list = await listAdminStories();
        if (!cancelled) setStories(list);
      } catch (loadFailure) {
        if (!cancelled) setError(resolveWebError(loadFailure, tw('loadError'), errorMessages));
      } finally {
        if (!cancelled) setLoading(false);
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [canView, errorMessages, refreshToken, tw]);

  useEffect(() => {
    if (!canViewMedia) {
      setMedia([]);
      return;
    }

    let cancelled = false;
    void (async () => {
      try {
        const list = await listWebMedia();
        if (!cancelled) setMedia(list);
      } catch {
        if (!cancelled) setMedia([]);
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [canViewMedia, refreshToken]);

  const filtered = useMemo(
    () => filterAdminStories(stories, query, estado),
    [estado, query, stories],
  );

  const { sortedRows: sortedStories, sortProps: storySortProps } = useTableSort(
    filtered,
    {
      historia: (story) => story.titulo,
      categoria: (story) => story.categoria,
      autor: (story) => story.autor,
      estado: (story) => story.estado,
      destacado: (story) => story.destacado,
      fecha: (story) => story.publicadoEn,
    },
  );

  async function changeState(story: AdminStoryDto, nextEstado: EstadoContenidoPublico) {
    if (!canEdit || busyId != null) return;
    setSuccess(null);
    setActionError(null);
    setBusyId(story.articuloHistoriaId);
    try {
      await changeAdminStoryState(story.articuloHistoriaId, nextEstado);
      setSuccess(
        tw(
          nextEstado === 'Publicado'
            ? 'publishedSuccess'
            : nextEstado === 'Archivado'
              ? 'archivedSuccess'
              : 'unpublishedSuccess',
        ),
      );
      setRefreshToken((value) => value + 1);
    } catch (actionFailure) {
      setActionError(resolveWebError(actionFailure, tw('actionError'), errorMessages));
    } finally {
      setBusyId(null);
    }
  }

  async function confirmDelete() {
    if (!deleteTarget || deleting) return;
    setDeleting(true);
    setDeleteError(null);
    try {
      await deleteAdminStory(deleteTarget.articuloHistoriaId);
      setDeleteTarget(null);
      setSuccess(tw('deletedSuccess'));
      setRefreshToken((value) => value + 1);
    } catch (deleteFailure) {
      setDeleteError(resolveWebError(deleteFailure, tw('deleteError'), errorMessages));
    } finally {
      setDeleting(false);
    }
  }

  function openPreview(story: AdminStoryDto) {
    setPreview({
      story,
      coverUrl: findMediaUrlById(media, story.imagenPortadaId),
      data: {
        titulo: story.titulo,
        slug: story.slug,
        extracto: story.extracto,
        categoria: story.categoria,
        autor: story.autor,
        tags: story.tags ?? [],
        estado: story.estado,
        destacado: story.destacado,
        publicadoEn: story.publicadoEn,
        seoTitle: story.seoTitle,
        seoDescription: story.seoDescription,
        contenido: normalizeStoryBlocks(story.contenido),
      },
    });
  }

  function refresh() {
    invalidateApiCache();
    setRefreshToken((value) => value + 1);
  }

  if (!canView) {
    return (
      <Stack spacing={1}>
        <Typography variant="h4">{nav('historiasWeb')}</Typography>
        <Typography variant="body2" color="text.secondary">
          {tw('noPermission')}
        </Typography>
      </Stack>
    );
  }

  return (
    <Stack spacing={2}>
      <Stack
        direction={{ xs: 'column', sm: 'row' }}
        alignItems={{ xs: 'flex-start', sm: 'center' }}
        justifyContent="space-between"
        spacing={2}
      >
        <Box>
          <Typography variant="h4">{nav('historiasWeb')}</Typography>
          <Typography variant="body2" color="text.secondary">
            {tw('subtitleStories')}
          </Typography>
        </Box>
        <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap">
          <Button variant="outlined" onClick={refresh} disabled={loading}>
            {tw('refresh')}
          </Button>
          {canCreate ? (
            <Button
              component={Link}
              href={WEB_HISTORIAS_NUEVO_ROUTE}
              variant="contained"
            >
              {tw('newStory')}
            </Button>
          ) : null}
        </Stack>
      </Stack>

      {success ? (
        <Alert severity="success" onClose={() => setSuccess(null)}>
          {success}
        </Alert>
      ) : null}
      {actionError ? (
        <Alert severity="error" onClose={() => setActionError(null)}>
          {actionError}
        </Alert>
      ) : null}
      {error ? <Alert severity="error">{error}</Alert> : null}

      <Card variant="outlined">
        <CardContent>
          <Stack direction={{ xs: 'column', md: 'row' }} spacing={2} alignItems={{ md: 'center' }}>
            <TextField
              size="small"
              label={tw('searchPlaceholder')}
              value={query}
              onChange={(event) => setQuery(event.target.value)}
              sx={{ flex: 1, minWidth: { xs: '100%', md: 260 } }}
            />
            <TextField
              select
              size="small"
              label={tw('filterStatus')}
              value={estado}
              onChange={(event) => setEstado(event.target.value as 'all' | EstadoContenidoPublico)}
              sx={{ minWidth: { xs: '100%', md: 220 } }}
            >
              <MenuItem value="all">{tw('allStatuses')}</MenuItem>
              {ESTADOS_CONTENIDO.map((item) => (
                <MenuItem key={item} value={item}>
                  {tw(estadoContenidoKey(item))}
                </MenuItem>
              ))}
            </TextField>
            <Button
              variant="text"
              onClick={() => {
                setQuery('');
                setEstado('all');
              }}
              disabled={!query.trim() && estado === 'all'}
            >
              {tw('clearFilters')}
            </Button>
          </Stack>
        </CardContent>
      </Card>

      <Card variant="outlined">
        <CardHeader
          title={nav('historiasWeb')}
          subheader={tw('resultsCount', { count: filtered.length })}
        />
        <CardContent sx={{ pt: 0 }}>
          {loading ? (
            <Typography variant="body2" color="text.secondary">
              {tw('loading')}
            </Typography>
          ) : filtered.length === 0 ? (
            <Alert severity="info">
              {stories.length === 0 ? tw('noStories') : tw('noFilteredStories')}
            </Alert>
          ) : (
            <ResponsiveTable summaryColumns={[0, 3]}>
              <Table size="small" sx={{ minWidth: 980 }}>
                <TableHead>
                  <TableRow>
                    <SortableTableCell {...storySortProps('historia')}>{tw('storyColumn')}</SortableTableCell>
                    <SortableTableCell {...storySortProps('categoria')}>{tw('categoryColumn')}</SortableTableCell>
                    <SortableTableCell {...storySortProps('autor')}>{tw('authorColumn')}</SortableTableCell>
                    <SortableTableCell {...storySortProps('estado')}>{tw('statusColumn')}</SortableTableCell>
                    <SortableTableCell {...storySortProps('destacado')}>{tw('featuredColumn')}</SortableTableCell>
                    <SortableTableCell {...storySortProps('fecha')}>{tw('dateColumn')}</SortableTableCell>
                    <TableCell align="right">{tw('actionsColumn')}</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {sortedStories.map((story) => {
                    const busy = busyId === story.articuloHistoriaId;
                    return (
                      <TableRow key={story.articuloHistoriaId} hover>
                        <TableCell>
                          <Typography variant="body2" sx={{ fontWeight: 600 }}>
                            {story.titulo}
                          </Typography>
                          <Typography variant="caption" color="text.secondary">
                            /{story.slug}
                          </Typography>
                        </TableCell>
                        <TableCell>{story.categoria || '—'}</TableCell>
                        <TableCell>{story.autor || '—'}</TableCell>
                        <TableCell>
                          <Chip
                            size="small"
                            color={estadoContenidoColor(story.estado)}
                            label={tw(estadoContenidoKey(story.estado))}
                          />
                        </TableCell>
                        <TableCell>
                          {story.destacado ? (
                            <Chip size="small" color="primary" variant="outlined" label={tw('featured')} />
                          ) : (
                            <Typography variant="caption" color="text.secondary">
                              {tw('notFeatured')}
                            </Typography>
                          )}
                        </TableCell>
                        <TableCell>{formatWebDate(locale, story.publicadoEn)}</TableCell>
                        <TableCell align="right">
                          <Stack direction="row" spacing={0.75} justifyContent="flex-end" useFlexGap flexWrap="wrap">
                            <Button
                              component={Link}
                              href={webHistoriaPath(story.articuloHistoriaId)}
                              size="small"
                              variant="outlined"
                            >
                              {tc('edit')}
                            </Button>
                            <Button
                              size="small"
                              variant="outlined"
                              onClick={() => openPreview(story)}
                            >
                              {tw('preview')}
                            </Button>
                            {canEdit && story.estado !== 'Publicado' ? (
                              <Button
                                size="small"
                                variant="contained"
                                disabled={busy}
                                onClick={() => void changeState(story, 'Publicado')}
                              >
                                {tw('publish')}
                              </Button>
                            ) : null}
                            {canEdit && story.estado === 'Publicado' ? (
                              <>
                                <Button
                                  size="small"
                                  variant="outlined"
                                  disabled={busy}
                                  onClick={() => void changeState(story, 'Borrador')}
                                >
                                  {tw('unpublish')}
                                </Button>
                                <Button
                                  size="small"
                                  variant="outlined"
                                  color="warning"
                                  disabled={busy}
                                  onClick={() => void changeState(story, 'Archivado')}
                                >
                                  {tw('archive')}
                                </Button>
                              </>
                            ) : null}
                            {canDelete ? (
                              <Button
                                size="small"
                                variant="outlined"
                                color="error"
                                onClick={() => {
                                  setDeleteError(null);
                                  setDeleteTarget(story);
                                }}
                              >
                                {tw('delete')}
                              </Button>
                            ) : null}
                          </Stack>
                        </TableCell>
                      </TableRow>
                    );
                  })}
                </TableBody>
              </Table>
            </ResponsiveTable>
          )}
        </CardContent>
      </Card>

      <StoryPreviewDialog
        open={Boolean(preview)}
        story={preview?.data ?? null}
        coverUrl={preview?.coverUrl ?? null}
        onClose={() => setPreview(null)}
      />

      <Dialog
        open={Boolean(deleteTarget)}
        onClose={() => (deleting ? undefined : setDeleteTarget(null))}
        fullWidth
        maxWidth="xs"
      >
        <DialogTitle>{tw('confirmDeleteStoryTitle')}</DialogTitle>
        <DialogContent>
          <Stack spacing={1.5} sx={{ pt: 1 }}>
            {deleteError ? <Alert severity="error">{deleteError}</Alert> : null}
            <Typography variant="body2">
              {tw('confirmDeleteStoryBody', {
                name: deleteTarget?.titulo ?? deleteTarget?.slug ?? '',
              })}
            </Typography>
            <Alert severity="warning">{tw('deleteMediaWarning')}</Alert>
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setDeleteTarget(null)} disabled={deleting}>
            {tc('cancel')}
          </Button>
          <Button
            color="error"
            variant="contained"
            onClick={() => void confirmDelete()}
            disabled={deleting}
          >
            {tw('delete')}
          </Button>
        </DialogActions>
      </Dialog>
    </Stack>
  );
}
