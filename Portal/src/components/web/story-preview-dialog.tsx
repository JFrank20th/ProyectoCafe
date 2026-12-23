'use client';

import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Chip from '@mui/material/Chip';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import {
  estadoContenidoColor,
  estadoContenidoKey,
  formatWebDate,
  type StoryBlock,
} from '@/lib/web/content';
import type { EstadoContenidoPublico } from '@/lib/web/types';

export type StoryPreviewData = {
  titulo: string;
  slug: string;
  extracto?: string | null;
  categoria?: string | null;
  autor?: string | null;
  tags: string[];
  estado: EstadoContenidoPublico;
  destacado: boolean;
  publicadoEn?: string | null;
  seoTitle?: string | null;
  seoDescription?: string | null;
  contenido: StoryBlock[];
};

type StoryPreviewDialogProps = {
  open: boolean;
  story: StoryPreviewData | null;
  coverUrl?: string | null;
  onClose: () => void;
};

function StoryBlockPreview({ block }: { block: StoryBlock }) {
  const tw = useTranslations('web');

  switch (block.tipo) {
    case 'parrafo':
      return (
        <Typography variant="body1" sx={{ whiteSpace: 'pre-wrap' }}>
          {block.texto}
        </Typography>
      );
    case 'imagen':
      return (
        <Box component="figure" sx={{ m: 0 }}>
          <Box
            component="img"
            src={block.url}
            alt={block.alt || ''}
            sx={{ width: '100%', borderRadius: 1, display: 'block' }}
          />
          {block.credito ? (
            <Typography component="figcaption" variant="caption" color="text.secondary">
              {block.credito}
            </Typography>
          ) : null}
        </Box>
      );
    case 'cita':
      return (
        <Box
          component="blockquote"
          sx={{
            m: 0,
            pl: 2,
            borderLeft: '3px solid',
            borderColor: 'primary.main',
          }}
        >
          <Typography variant="h6" component="p" sx={{ fontStyle: 'italic' }}>
            {block.texto}
          </Typography>
          {block.autor ? (
            <Typography variant="caption" color="text.secondary">
              — {block.autor}
            </Typography>
          ) : null}
        </Box>
      );
    case 'galeria':
      return (
        <Box
          sx={{
            display: 'grid',
            gap: 1.5,
            gridTemplateColumns: { xs: '1fr', sm: 'repeat(2, minmax(0, 1fr))' },
          }}
        >
          {block.imagenes.map((image, index) => (
            <Box key={`${image.url}-${index}`} component="figure" sx={{ m: 0 }}>
              <Box
                component="img"
                src={image.url}
                alt={image.alt || ''}
                sx={{ width: '100%', borderRadius: 1, display: 'block' }}
              />
              {image.credito ? (
                <Typography component="figcaption" variant="caption" color="text.secondary">
                  {image.credito}
                </Typography>
              ) : null}
            </Box>
          ))}
        </Box>
      );
    case 'datos':
      return (
        <Box
          sx={{
            border: '1px solid',
            borderColor: 'divider',
            borderRadius: 1,
            p: 1.5,
          }}
        >
          {block.titulo ? (
            <Typography variant="subtitle2" sx={{ mb: 1 }}>
              {block.titulo}
            </Typography>
          ) : (
            <Typography variant="subtitle2" sx={{ mb: 1 }}>
              {tw('blockDatos')}
            </Typography>
          )}
          <Stack spacing={0.75}>
            {block.items.map((item, index) => (
              <Stack key={index} direction="row" justifyContent="space-between" spacing={2}>
                <Typography variant="body2" color="text.secondary">
                  {item.etiqueta}
                </Typography>
                <Typography variant="body2" sx={{ fontWeight: 600, textAlign: 'right' }}>
                  {item.valor}
                </Typography>
              </Stack>
            ))}
          </Stack>
        </Box>
      );
  }
}

export function StoryPreviewDialog({
  open,
  story,
  coverUrl,
  onClose,
}: StoryPreviewDialogProps) {
  const tw = useTranslations('web');
  const tc = useTranslations('common');
  const locale = useLocale();

  return (
    <Dialog open={open} onClose={onClose} fullWidth maxWidth="md">
      <DialogTitle>{tw('previewStoryTitle')}</DialogTitle>
      <DialogContent dividers>
        {!story ? (
          <Alert severity="info">{tw('previewNoContent')}</Alert>
        ) : (
          <Stack spacing={2}>
            {coverUrl ? (
              <Box
                component="img"
                src={coverUrl}
                alt={story.titulo}
                sx={{ width: '100%', maxHeight: 280, objectFit: 'cover', borderRadius: 1 }}
              />
            ) : null}

            <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap" alignItems="center">
              <Chip
                size="small"
                color={estadoContenidoColor(story.estado)}
                label={tw(estadoContenidoKey(story.estado))}
              />
              {story.destacado ? (
                <Chip size="small" color="primary" variant="outlined" label={tw('featured')} />
              ) : null}
              {story.categoria ? <Chip size="small" variant="outlined" label={story.categoria} /> : null}
              <Typography variant="caption" color="text.secondary">
                /{story.slug}
              </Typography>
            </Stack>

            <Box>
              <Typography variant="h5" component="h2">
                {story.titulo || '—'}
              </Typography>
              <Typography variant="caption" color="text.secondary">
                {[story.autor, formatWebDate(locale, story.publicadoEn)].filter(Boolean).join(' · ')}
              </Typography>
            </Box>

            {story.extracto ? (
              <Typography variant="body1" color="text.secondary">
                {story.extracto}
              </Typography>
            ) : null}

            {story.tags.length > 0 ? (
              <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap">
                {story.tags.map((tag) => (
                  <Chip key={tag} size="small" label={tag} variant="outlined" />
                ))}
              </Stack>
            ) : null}

            {story.contenido.length === 0 ? (
              <Alert severity="info">{tw('previewNoContent')}</Alert>
            ) : (
              <Stack spacing={2}>
                {story.contenido.map((block, index) => (
                  <StoryBlockPreview key={`${block.tipo}-${index}`} block={block} />
                ))}
              </Stack>
            )}

            {story.seoTitle || story.seoDescription ? (
              <Box>
                <Typography variant="subtitle2" sx={{ mb: 1 }}>
                  {tw('previewSeoTitle')}
                </Typography>
                <Box
                  sx={{
                    border: '1px solid',
                    borderColor: 'divider',
                    borderRadius: 1,
                    p: 1.5,
                  }}
                >
                  <Typography variant="body2" color="primary">
                    {story.seoTitle || story.titulo}
                  </Typography>
                  <Typography variant="caption" color="text.secondary">
                    {story.seoDescription || story.extracto || ''}
                  </Typography>
                </Box>
              </Box>
            ) : null}
          </Stack>
        )}
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>{tc('close')}</Button>
      </DialogActions>
    </Dialog>
  );
}
