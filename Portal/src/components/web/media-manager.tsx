'use client';

import { useEffect, useMemo, useState, type ChangeEvent } from 'react';

import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Checkbox from '@mui/material/Checkbox';
import Chip from '@mui/material/Chip';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import FormControlLabel from '@mui/material/FormControlLabel';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { useTranslations } from '@/hooks/useTranslations';
import { deleteWebMedia, resolveWebError, uploadWebMedia } from '@/lib/web/api';
import { isValidWebSlug } from '@/lib/web/content';
import {
  applyMediaMetaOverrides,
  filterMediaForContext,
  findMediaGroupByResourceId,
  groupMediaByImage,
  mediaGroupKeyFromBlobName,
  sortMediaGroups,
  type MediaImageGroup,
  type MediaMetaOverride,
} from '@/lib/web/media';
import type { MediaVariantDto } from '@/lib/web/types';

type MediaManagerProps = {
  context: 'products' | 'stories';
  slug: string;
  media: MediaVariantDto[];
  loading: boolean;
  error: string | null;
  onRefresh: () => Promise<void> | void;
  canUpload: boolean;
  canDelete: boolean;
  coverId?: number | null;
  onCoverChange?: (recursoId: number | null) => void;
};

type StoredMeta = Record<string, MediaMetaOverride>;

function readStorageJson<T>(key: string, fallback: T): T {
  if (typeof window === 'undefined') return fallback;
  try {
    const raw = window.localStorage.getItem(key);
    if (!raw) return fallback;
    return JSON.parse(raw) as T;
  } catch {
    return fallback;
  }
}

function writeStorageJson(key: string, value: unknown): void {
  if (typeof window === 'undefined') return;
  try {
    window.localStorage.setItem(key, JSON.stringify(value));
  } catch {
    // localStorage no disponible: los cambios quedan solo en memoria.
  }
}

export function MediaManager({
  context,
  slug,
  media,
  loading,
  error,
  onRefresh,
  canUpload,
  canDelete,
  coverId,
  onCoverChange,
}: MediaManagerProps) {
  const tw = useTranslations('web');
  const tc = useTranslations('common');

  const normalizedSlug = (slug ?? '').trim().toLowerCase();
  const slugValid = isValidWebSlug(normalizedSlug);

  const orderStorageKey = `pc-web-media-order:${context}:${normalizedSlug}`;
  const metaStorageKey = `pc-web-media-meta:${context}:${normalizedSlug}`;
  const coverStorageKey = `pc-web-media-cover:${context}:${normalizedSlug}`;

  const [order, setOrder] = useState<string[]>([]);
  const [meta, setMeta] = useState<StoredMeta>({});
  const [localCoverKey, setLocalCoverKey] = useState<string | null>(null);

  const [file, setFile] = useState<File | null>(null);
  const [alt, setAlt] = useState('');
  const [credito, setCredito] = useState('');
  const [useAsCover, setUseAsCover] = useState(false);
  const [uploading, setUploading] = useState(false);
  const [uploadMessage, setUploadMessage] = useState<string | null>(null);
  const [uploadError, setUploadError] = useState<string | null>(null);

  const [deleteTarget, setDeleteTarget] = useState<MediaImageGroup | null>(null);
  const [deleting, setDeleting] = useState(false);
  const [deleteError, setDeleteError] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  useEffect(() => {
    setOrder(readStorageJson<string[]>(orderStorageKey, []));
    setMeta(readStorageJson<StoredMeta>(metaStorageKey, {}));
    setLocalCoverKey(readStorageJson<string | null>(coverStorageKey, null));
    setFile(null);
    setAlt('');
    setCredito('');
    setUseAsCover(false);
    setUploadMessage(null);
    setUploadError(null);
    setDeleteError(null);
    setSuccessMessage(null);
  }, [coverStorageKey, metaStorageKey, orderStorageKey]);

  const groups = useMemo(() => {
    const filtered = filterMediaForContext(media, context, normalizedSlug);
    return groupMediaByImage(filtered);
  }, [context, media, normalizedSlug]);

  const orderedGroups = useMemo(() => {
    const withMeta = applyMediaMetaOverrides(groups, meta);
    return sortMediaGroups(withMeta, order);
  }, [groups, meta, order]);

  const coverGroup = useMemo(() => {
    if (coverId != null) {
      return findMediaGroupByResourceId(groups, coverId);
    }
    return groups.find((group) => group.key === localCoverKey) ?? null;
  }, [coverId, groups, localCoverKey]);

  const effectiveCoverKey = coverGroup?.key ?? null;

  function persistOrder(next: string[]) {
    setOrder(next);
    writeStorageJson(orderStorageKey, next);
  }

  function persistMeta(next: StoredMeta) {
    setMeta(next);
    writeStorageJson(metaStorageKey, next);
  }

  function persistLocalCover(key: string | null) {
    setLocalCoverKey(key);
    writeStorageJson(coverStorageKey, key);
  }

  function updateMeta(groupKey: string, field: keyof MediaMetaOverride, value: string) {
    const current = meta[groupKey] ?? {};
    persistMeta({ ...meta, [groupKey]: { ...current, [field]: value } });
  }

  function moveGroup(groupKey: string, direction: -1 | 1) {
    const keys = orderedGroups.map((group) => group.key);
    const index = keys.indexOf(groupKey);
    const targetIndex = index + direction;
    if (index < 0 || targetIndex < 0 || targetIndex >= keys.length) return;
    const next = [...keys];
    const [moved] = next.splice(index, 1);
    next.splice(targetIndex, 0, moved);
    persistOrder(next);
  }

  function setCover(group: MediaImageGroup) {
    persistLocalCover(group.key);
    onCoverChange?.(group.primary.recursoMultimediaId);
    setSuccessMessage(tw('coverSelected'));
  }

  function onFileChange(event: ChangeEvent<HTMLInputElement>) {
    const selected = event.target.files?.[0] ?? null;
    setFile(selected);
    setUploadError(null);
    setUploadMessage(null);
  }

  async function submitUpload() {
    if (uploading) return;
    setUploadError(null);
    setUploadMessage(null);

    if (!slugValid) {
      setUploadError(tw('slugRequiredForMedia'));
      return;
    }
    if (!file) {
      setUploadError(tw('uploadError'));
      return;
    }

    setUploading(true);
    try {
      const result = await uploadWebMedia(file, {
        contexto: context,
        slug: normalizedSlug,
        alt: alt.trim() || undefined,
        credito: credito.trim() || undefined,
        generarOg: useAsCover,
      });

      const groupKey = result.variantes[0]
        ? mediaGroupKeyFromBlobName(result.variantes[0].blobName)
        : result.og
          ? mediaGroupKeyFromBlobName(result.og.blobName)
          : null;

      if (groupKey && (alt.trim() || credito.trim())) {
        persistMeta({
          ...meta,
          [groupKey]: {
            ...(meta[groupKey] ?? {}),
            ...(alt.trim() ? { alt: alt.trim() } : {}),
            ...(credito.trim() ? { credito: credito.trim() } : {}),
          },
        });
      }

      if (useAsCover) {
        const uploadedGroup = groupMediaByImage(result.variantes)[0] ?? null;
        if (uploadedGroup) {
          persistLocalCover(uploadedGroup.key);
          onCoverChange?.(uploadedGroup.primary.recursoMultimediaId);
        } else if (result.og) {
          onCoverChange?.(result.og.recursoMultimediaId);
        }
      }

      setFile(null);
      setAlt('');
      setCredito('');
      setUseAsCover(false);
      setUploadMessage(tw('uploadSuccess'));
      await onRefresh();
    } catch (uploadFailure) {
      setUploadError(
        resolveWebError(uploadFailure, tw('uploadError'), {
          conflict: tw('conflictError'),
          forbidden: tw('forbiddenError'),
          notFound: tw('notFoundError'),
        }),
      );
    } finally {
      setUploading(false);
    }
  }

  async function confirmDeleteImage() {
    if (!deleteTarget || deleting) return;
    setDeleting(true);
    setDeleteError(null);

    try {
      await Promise.all(
        deleteTarget.variants.map((variant) => deleteWebMedia(variant.recursoMultimediaId)),
      );

      if (coverId != null && deleteTarget.variants.some((variant) => variant.recursoMultimediaId === coverId)) {
        onCoverChange?.(null);
      }
      if (localCoverKey === deleteTarget.key) {
        persistLocalCover(null);
      }
      if (meta[deleteTarget.key]) {
        const nextMeta = { ...meta };
        delete nextMeta[deleteTarget.key];
        persistMeta(nextMeta);
      }
      const nextOrder = order.filter((key) => key !== deleteTarget.key);
      if (nextOrder.length !== order.length) persistOrder(nextOrder);

      setDeleteTarget(null);
      setSuccessMessage(tw('deletedSuccess'));
      await onRefresh();
    } catch (deleteFailure) {
      setDeleteError(
        resolveWebError(deleteFailure, tw('deleteError'), {
          conflict: tw('conflictError'),
          forbidden: tw('forbiddenError'),
          notFound: tw('notFoundError'),
        }),
      );
    } finally {
      setDeleting(false);
    }
  }

  return (
    <Stack spacing={2}>
      {successMessage ? (
        <Alert severity="success" onClose={() => setSuccessMessage(null)}>
          {successMessage}
        </Alert>
      ) : null}
      {error ? <Alert severity="error">{error}</Alert> : null}

      {canUpload ? (
        <Card variant="outlined">
          <CardHeader title={tw('uploadTitle')} subheader={tw('imagesHelp')} />
          <CardContent sx={{ pt: 0 }}>
            <Stack spacing={2}>
              {!slugValid ? <Alert severity="info">{tw('slugRequiredForMedia')}</Alert> : null}
              {uploadError ? <Alert severity="error">{uploadError}</Alert> : null}
              {uploadMessage ? <Alert severity="success">{uploadMessage}</Alert> : null}

              <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} alignItems={{ sm: 'center' }}>
                <Button variant="outlined" component="label" disabled={uploading}>
                  {file ? file.name : tw('fileLabel')}
                  <input
                    type="file"
                    hidden
                    accept="image/jpeg,image/png,image/webp,image/avif"
                    onChange={onFileChange}
                  />
                </Button>
                <Typography variant="caption" color="text.secondary">
                  {tw('fileHelp')}
                </Typography>
              </Stack>

              <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
                <TextField
                  label={tw('altLabel')}
                  value={alt}
                  onChange={(event) => setAlt(event.target.value)}
                  helperText={tw('altHelp')}
                  disabled={uploading}
                  fullWidth
                  inputProps={{ maxLength: 300 }}
                />
                <TextField
                  label={tw('creditoLabel')}
                  value={credito}
                  onChange={(event) => setCredito(event.target.value)}
                  helperText={tw('creditoHelp')}
                  disabled={uploading}
                  fullWidth
                  inputProps={{ maxLength: 200 }}
                />
              </Stack>

              <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} alignItems={{ sm: 'center' }}>
                <FormControlLabel
                  control={
                    <Checkbox
                      checked={useAsCover}
                      onChange={(event) => setUseAsCover(event.target.checked)}
                      disabled={uploading}
                    />
                  }
                  label={tw('portadaLabel')}
                />
                <Typography variant="caption" color="text.secondary">
                  {tw('portadaHelp')}
                </Typography>
              </Stack>

              <Box>
                <Button
                  variant="contained"
                  onClick={() => void submitUpload()}
                  disabled={uploading || !slugValid || !file}
                >
                  {uploading ? tw('uploading') : tw('uploadAction')}
                </Button>
              </Box>
            </Stack>
          </CardContent>
        </Card>
      ) : null}

      <Card variant="outlined">
        <CardHeader title={tw('imagesTitle')} subheader={tw('imagesHelp')} />
        <CardContent sx={{ pt: 0 }}>
          {loading ? (
            <Typography variant="body2" color="text.secondary">
              {tw('loading')}
            </Typography>
          ) : orderedGroups.length === 0 ? (
            <Alert severity="info">{tw('noImages')}</Alert>
          ) : (
            <Box
              sx={{
                display: 'grid',
                gap: 2,
                gridTemplateColumns: {
                  xs: '1fr',
                  sm: 'repeat(2, minmax(0, 1fr))',
                  lg: 'repeat(3, minmax(0, 1fr))',
                },
              }}
            >
              {orderedGroups.map((group, index) => {
                const isCover = group.key === effectiveCoverKey;
                return (
                  <Card key={group.key} variant="outlined">
                    <CardContent sx={{ p: 1.5 }}>
                      <Stack spacing={1.25}>
                        <Box
                          component="img"
                          src={group.primary.url}
                          alt={group.alt || group.hash}
                          sx={{
                            width: '100%',
                            height: 170,
                            objectFit: 'cover',
                            borderRadius: 1,
                            bgcolor: 'action.hover',
                            display: 'block',
                          }}
                        />
                        <Stack direction="row" spacing={1} alignItems="center" flexWrap="wrap" useFlexGap>
                          {isCover ? <Chip size="small" color="primary" label={tw('coverBadge')} /> : null}
                          <Typography variant="caption" color="text.secondary">
                            {group.ancho} × {group.alto}
                          </Typography>
                        </Stack>
                        <TextField
                          size="small"
                          label={tw('altLabel')}
                          value={group.alt}
                          onChange={(event) => updateMeta(group.key, 'alt', event.target.value)}
                          fullWidth
                          inputProps={{ maxLength: 300 }}
                        />
                        <TextField
                          size="small"
                          label={tw('creditoLabel')}
                          value={group.credito}
                          onChange={(event) => updateMeta(group.key, 'credito', event.target.value)}
                          fullWidth
                          inputProps={{ maxLength: 200 }}
                        />
                        <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap">
                          <Button
                            size="small"
                            variant="outlined"
                            onClick={() => moveGroup(group.key, -1)}
                            disabled={index === 0}
                          >
                            {tw('moveUp')}
                          </Button>
                          <Button
                            size="small"
                            variant="outlined"
                            onClick={() => moveGroup(group.key, 1)}
                            disabled={index === orderedGroups.length - 1}
                          >
                            {tw('moveDown')}
                          </Button>
                          {!isCover ? (
                            <Button size="small" variant="outlined" onClick={() => setCover(group)}>
                              {tw('setCover')}
                            </Button>
                          ) : null}
                          {canDelete ? (
                            <Button
                              size="small"
                              variant="outlined"
                              color="error"
                              onClick={() => {
                                setDeleteError(null);
                                setDeleteTarget(group);
                              }}
                            >
                              {tw('deleteImage')}
                            </Button>
                          ) : null}
                        </Stack>
                      </Stack>
                    </CardContent>
                  </Card>
                );
              })}
            </Box>
          )}
        </CardContent>
      </Card>

      <Dialog open={Boolean(deleteTarget)} onClose={() => (deleting ? undefined : setDeleteTarget(null))} fullWidth maxWidth="xs">
        <DialogTitle>{tw('confirmDeleteImageTitle')}</DialogTitle>
        <DialogContent>
          <Stack spacing={1.5} sx={{ pt: 1 }}>
            {deleteError ? <Alert severity="error">{deleteError}</Alert> : null}
            <Typography variant="body2">{tw('confirmDeleteImageBody')}</Typography>
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setDeleteTarget(null)} disabled={deleting}>
            {tc('cancel')}
          </Button>
          <Button
            color="error"
            variant="contained"
            onClick={() => void confirmDeleteImage()}
            disabled={deleting}
          >
            {tw('delete')}
          </Button>
        </DialogActions>
      </Dialog>
    </Stack>
  );
}
