'use client';

import { useCallback, useEffect, useMemo, useState } from 'react';

import Link from 'next/link';
import { useRouter } from 'next/navigation';

import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import Checkbox from '@mui/material/Checkbox';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import FormControlLabel from '@mui/material/FormControlLabel';
import MenuItem from '@mui/material/MenuItem';
import Stack from '@mui/material/Stack';
import Tab from '@mui/material/Tab';
import Tabs from '@mui/material/Tabs';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { useTranslations } from '@/hooks/useTranslations';
import { useAuth } from '@/lib/auth/AuthProvider';
import { WEB_HISTORIAS_ROUTE, webHistoriaPath } from '@/lib/routes';
import {
  changeAdminStoryState,
  createAdminStory,
  deleteAdminStory,
  getAdminStory,
  listWebMedia,
  resolveWebError,
  updateAdminStory,
} from '@/lib/web/api';
import {
  ESTADOS_CONTENIDO,
  buildStoryPayload,
  emptyStoryFormValues,
  estadoContenidoKey,
  fromDateTimeLocalValue,
  storyToFormValues,
  validateStoryForm,
  type StoryFormValues,
} from '@/lib/web/content';
import {
  filterMediaForContext,
  findMediaUrlById,
  groupMediaByImage,
} from '@/lib/web/media';
import type { MediaVariantDto } from '@/lib/web/types';

import { MediaManager } from '@/components/web/media-manager';
import { StoryBlocksEditor } from '@/components/web/story-blocks-editor';
import {
  StoryPreviewDialog,
  type StoryPreviewData,
} from '@/components/web/story-preview-dialog';

type StoryFormProps = {
  storyId: number | null;
};

type StoryTab = 'contenido' | 'portada' | 'publicacion';

export function StoryForm({ storyId }: StoryFormProps) {
  const router = useRouter();
  const tw = useTranslations('web');
  const tc = useTranslations('common');

  const { has } = useAuth();
  const canView = has('Web.Historias', 'Ver');
  const canCreate = has('Web.Historias', 'Crear');
  const canEdit = has('Web.Historias', 'Editar');
  const canDelete = has('Web.Historias', 'Eliminar');
  const canViewMedia = has('Web.Medios', 'Ver');
  const canUploadMedia = has('Web.Medios', 'Crear');
  const canDeleteMedia = has('Web.Medios', 'Eliminar');

  const [values, setValues] = useState<StoryFormValues>(() => emptyStoryFormValues());
  const [originalEstado, setOriginalEstado] = useState<StoryFormValues['estado']>('Borrador');
  const [loading, setLoading] = useState(storyId != null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [saveError, setSaveError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [activeTab, setActiveTab] = useState<StoryTab>('contenido');

  const [media, setMedia] = useState<MediaVariantDto[]>([]);
  const [mediaLoading, setMediaLoading] = useState(false);
  const [mediaError, setMediaError] = useState<string | null>(null);

  const [previewOpen, setPreviewOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);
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
    let cancelled = false;

    async function load() {
      if (storyId == null) {
        setValues(emptyStoryFormValues());
        setOriginalEstado('Borrador');
        setLoading(false);
        return;
      }

      if (!Number.isInteger(storyId) || storyId <= 0) {
        setLoadError(tw('notFoundError'));
        setLoading(false);
        return;
      }

      setLoading(true);
      setLoadError(null);
      try {
        const story = await getAdminStory(storyId);
        if (cancelled) return;
        setValues(storyToFormValues(story));
        setOriginalEstado(story.estado);
      } catch (error) {
        if (!cancelled) setLoadError(resolveWebError(error, tw('loadError'), errorMessages));
      } finally {
        if (!cancelled) setLoading(false);
      }
    }

    void load();
    return () => {
      cancelled = true;
    };
  }, [errorMessages, storyId, tw]);

  const loadMedia = useCallback(async () => {
    if (!canViewMedia) {
      setMedia([]);
      setMediaLoading(false);
      setMediaError(null);
      return;
    }

    setMediaLoading(true);
    setMediaError(null);
    try {
      setMedia(await listWebMedia());
    } catch (error) {
      setMediaError(resolveWebError(error, tw('mediaLoadError'), errorMessages));
    } finally {
      setMediaLoading(false);
    }
  }, [canViewMedia, errorMessages, tw]);

  useEffect(() => {
    void loadMedia();
  }, [loadMedia]);

  const mediaGroups = useMemo(() => {
    const filtered = filterMediaForContext(media, 'stories', values.slug);
    return groupMediaByImage(filtered);
  }, [media, values.slug]);

  const coverUrl = useMemo(
    () => findMediaUrlById(media, values.imagenPortadaId),
    [media, values.imagenPortadaId],
  );

  function updateField<K extends keyof StoryFormValues>(field: K, value: StoryFormValues[K]) {
    setValues((current) => ({ ...current, [field]: value }));
  }

  const previewStory = useMemo<StoryPreviewData>(
    () => ({
      titulo: values.titulo,
      slug: values.slug,
      extracto: values.extracto,
      categoria: values.categoria,
      autor: values.autor,
      tags: values.tags
        .split(',')
        .map((tag) => tag.trim())
        .filter(Boolean),
      estado: values.estado,
      destacado: values.destacado,
      publicadoEn: fromDateTimeLocalValue(values.publicadoEn),
      seoTitle: values.seoTitle,
      seoDescription: values.seoDescription,
      contenido: values.contenido,
    }),
    [values],
  );

  async function save() {
    if (saving) return;
    setSaveError(null);
    setSuccess(null);

    const validationErrors = validateStoryForm(values);
    if (validationErrors.length > 0) {
      setSaveError(
        `${tw('validationErrorsTitle')} ${validationErrors.map((key) => tw(key)).join(' ')}`,
      );
      return;
    }

    if (storyId == null && !canCreate) {
      setSaveError(tw('forbiddenError'));
      return;
    }
    if (storyId != null && !canEdit) {
      setSaveError(tw('forbiddenError'));
      return;
    }

    setSaving(true);
    try {
      const payload = buildStoryPayload(values);

      if (storyId == null) {
        const createdId = await createAdminStory(payload);
        router.replace(webHistoriaPath(createdId));
        return;
      }

      const wasPublished = originalEstado === 'Publicado';
      const nextEstado = values.estado;

      if (wasPublished && nextEstado !== 'Publicado') {
        await updateAdminStory(storyId, { ...payload, estado: 'Publicado' });
        await changeAdminStoryState(storyId, nextEstado);
        setSuccess(tw(nextEstado === 'Archivado' ? 'archivedSuccess' : 'unpublishedSuccess'));
      } else {
        await updateAdminStory(storyId, payload);
        setSuccess(tw('savedSuccess'));
      }

      setOriginalEstado(nextEstado);
      await loadMedia();
    } catch (error) {
      setSaveError(resolveWebError(error, tw('saveError'), errorMessages));
    } finally {
      setSaving(false);
    }
  }

  async function confirmDelete() {
    if (storyId == null || deleting) return;
    setDeleting(true);
    setDeleteError(null);
    try {
      await deleteAdminStory(storyId);
      router.push(WEB_HISTORIAS_ROUTE);
    } catch (error) {
      setDeleteError(resolveWebError(error, tw('deleteError'), errorMessages));
    } finally {
      setDeleting(false);
    }
  }

  if (!canView) {
    return (
      <Stack spacing={1}>
        <Typography variant="h4">{tw('editStoryTitle')}</Typography>
        <Typography variant="body2" color="text.secondary">
          {tw('noPermission')}
        </Typography>
      </Stack>
    );
  }

  if (loading) {
    return (
      <Typography variant="body2" color="text.secondary">
        {tw('loading')}
      </Typography>
    );
  }

  if (loadError) {
    return <Alert severity="error">{loadError}</Alert>;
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
          <Typography variant="h4">
            {storyId == null ? tw('newStory') : tw('editStoryTitle')}
          </Typography>
          <Typography variant="body2" color="text.secondary">
            {tw('subtitleStories')}
          </Typography>
        </Box>

        <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap">
          <Button component={Link} href={WEB_HISTORIAS_ROUTE} variant="outlined">
            {tw('back')}
          </Button>
          <Button variant="outlined" onClick={() => setPreviewOpen(true)}>
            {tw('preview')}
          </Button>
          <Button
            variant="contained"
            onClick={() => void save()}
            disabled={saving || (storyId == null ? !canCreate : !canEdit)}
          >
            {saving ? tw('saving') : tw('save')}
          </Button>
          {storyId != null && canDelete ? (
            <Button
              variant="outlined"
              color="error"
              onClick={() => {
                setDeleteError(null);
                setDeleteOpen(true);
              }}
            >
              {tw('delete')}
            </Button>
          ) : null}
        </Stack>
      </Stack>

      {!canEdit ? <Alert severity="info">{tw('readOnlyNotice')}</Alert> : null}
      {success ? (
        <Alert severity="success" onClose={() => setSuccess(null)}>
          {success}
        </Alert>
      ) : null}
      {saveError ? <Alert severity="error">{saveError}</Alert> : null}

      <Box sx={{ borderBottom: 1, borderColor: 'divider' }}>
        <Tabs
          value={activeTab}
          onChange={(_event, value: StoryTab) => setActiveTab(value)}
          variant="scrollable"
          allowScrollButtonsMobile
        >
          <Tab value="contenido" label={tw('tabContenido')} />
          <Tab value="portada" label={tw('tabPortadaMedios')} />
          <Tab value="publicacion" label={tw('tabPublicacion')} />
        </Tabs>
      </Box>

      {activeTab === 'contenido' ? (
        <Stack spacing={2}>
          <Card variant="outlined">
            <CardContent>
              <Stack spacing={2}>
                <TextField
                  required
                  label={tw('storyTitle')}
                  value={values.titulo}
                  onChange={(event) => updateField('titulo', event.target.value)}
                  inputProps={{ maxLength: 200 }}
                  fullWidth
                />
                <TextField
                  required
                  label={tw('slug')}
                  value={values.slug}
                  onChange={(event) => updateField('slug', event.target.value)}
                  helperText={tw('slugHelp')}
                  fullWidth
                />
                <TextField
                  label={tw('extracto')}
                  value={values.extracto}
                  onChange={(event) => updateField('extracto', event.target.value)}
                  multiline
                  minRows={2}
                  inputProps={{ maxLength: 1000 }}
                  fullWidth
                />
                <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
                  <TextField
                    label={tw('categoria')}
                    value={values.categoria}
                    onChange={(event) => updateField('categoria', event.target.value)}
                    inputProps={{ maxLength: 80 }}
                    fullWidth
                  />
                  <TextField
                    label={tw('autor')}
                    value={values.autor}
                    onChange={(event) => updateField('autor', event.target.value)}
                    inputProps={{ maxLength: 120 }}
                    fullWidth
                  />
                </Stack>
                <TextField
                  label={tw('tags')}
                  value={values.tags}
                  onChange={(event) => updateField('tags', event.target.value)}
                  helperText={tw('tagsHelp')}
                  fullWidth
                />
              </Stack>
            </CardContent>
          </Card>

          <Card variant="outlined">
            <CardContent>
              <Stack spacing={2}>
                <Box>
                  <Typography variant="h6">{tw('contenidoTitle')}</Typography>
                  <Typography variant="body2" color="text.secondary">
                    {tw('contenidoHelp')}
                  </Typography>
                </Box>
                <StoryBlocksEditor
                  blocks={values.contenido}
                  onChange={(blocks) => updateField('contenido', blocks)}
                  mediaGroups={mediaGroups}
                />
              </Stack>
            </CardContent>
          </Card>
        </Stack>
      ) : null}

      {activeTab === 'portada' ? (
        <Stack spacing={2}>
          <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap" alignItems="center">
            <Alert
              severity={values.imagenPortadaId == null ? 'info' : 'success'}
              sx={{ flex: 1, minWidth: 240 }}
            >
              {values.imagenPortadaId == null ? tw('noCover') : tw('coverSelected')}
            </Alert>
            {values.imagenPortadaId != null ? (
              <Button
                variant="outlined"
                size="small"
                onClick={() => updateField('imagenPortadaId', null)}
              >
                {tw('clearCover')}
              </Button>
            ) : null}
          </Stack>
          {canViewMedia ? (
            <MediaManager
              context="stories"
              slug={values.slug}
              media={media}
              loading={mediaLoading}
              error={mediaError}
              onRefresh={loadMedia}
              canUpload={canUploadMedia && canEdit}
              canDelete={canDeleteMedia && canEdit}
              coverId={values.imagenPortadaId}
              onCoverChange={(recursoId) => updateField('imagenPortadaId', recursoId)}
            />
          ) : (
            <Alert severity="info">{tw('mediaPermissionMissing')}</Alert>
          )}
        </Stack>
      ) : null}

      {activeTab === 'publicacion' ? (
        <Card variant="outlined">
          <CardContent>
            <Stack spacing={2}>
              <TextField
                select
                label={tw('estado')}
                value={values.estado}
                onChange={(event) =>
                  updateField('estado', event.target.value as StoryFormValues['estado'])
                }
                fullWidth
              >
                {ESTADOS_CONTENIDO.map((estado) => (
                  <MenuItem key={estado} value={estado}>
                    {tw(estadoContenidoKey(estado))}
                  </MenuItem>
                ))}
              </TextField>

              <FormControlLabel
                control={
                  <Checkbox
                    checked={values.destacado}
                    onChange={(event) => updateField('destacado', event.target.checked)}
                  />
                }
                label={tw('destacado')}
              />
              <Typography variant="caption" color="text.secondary">
                {tw('destacadoHelp')}
              </Typography>

              <TextField
                type="datetime-local"
                label={tw('publicadoEn')}
                value={values.publicadoEn}
                onChange={(event) => updateField('publicadoEn', event.target.value)}
                helperText={tw('publicadoEnHelp')}
                slotProps={{ inputLabel: { shrink: true } }}
                fullWidth
              />

              <TextField
                label={tw('seoTitle')}
                value={values.seoTitle}
                onChange={(event) => updateField('seoTitle', event.target.value)}
                inputProps={{ maxLength: 200 }}
                fullWidth
              />
              <TextField
                label={tw('seoDescription')}
                value={values.seoDescription}
                onChange={(event) => updateField('seoDescription', event.target.value)}
                helperText={tw('seoHelp')}
                multiline
                minRows={2}
                inputProps={{ maxLength: 400 }}
                fullWidth
              />

              <Alert severity="info">{tw('unpublishMediaNotice')}</Alert>
            </Stack>
          </CardContent>
        </Card>
      ) : null}

      <StoryPreviewDialog
        open={previewOpen}
        story={previewStory}
        coverUrl={coverUrl}
        onClose={() => setPreviewOpen(false)}
      />

      <Dialog
        open={deleteOpen}
        onClose={() => (deleting ? undefined : setDeleteOpen(false))}
        fullWidth
        maxWidth="xs"
      >
        <DialogTitle>{tw('confirmDeleteStoryTitle')}</DialogTitle>
        <DialogContent>
          <Stack spacing={1.5} sx={{ pt: 1 }}>
            {deleteError ? <Alert severity="error">{deleteError}</Alert> : null}
            <Typography variant="body2">
              {tw('confirmDeleteStoryBody', { name: values.titulo || values.slug })}
            </Typography>
            <Alert severity="warning">{tw('deleteMediaWarning')}</Alert>
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setDeleteOpen(false)} disabled={deleting}>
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
