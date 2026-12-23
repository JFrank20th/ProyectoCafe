'use client';

import { useId } from 'react';

import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import FormControl from '@mui/material/FormControl';
import InputLabel from '@mui/material/InputLabel';
import MenuItem from '@mui/material/MenuItem';
import Select, { type SelectChangeEvent } from '@mui/material/Select';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { useTranslations } from '@/hooks/useTranslations';
import type {
  StoryBlock,
  StoryGalleryBlock,
  StoryImageRef,
} from '@/lib/web/content';
import type { MediaImageGroup } from '@/lib/web/media';

type StoryBlocksEditorProps = {
  blocks: StoryBlock[];
  onChange: (blocks: StoryBlock[]) => void;
  mediaGroups: MediaImageGroup[];
};

type MediaSelectProps = {
  mediaGroups: MediaImageGroup[];
  onSelect: (image: StoryImageRef) => void;
};

function MediaSelect({ mediaGroups, onSelect }: MediaSelectProps) {
  const tw = useTranslations('web');
  const labelId = useId();

  if (mediaGroups.length === 0) return null;

  function handleChange(event: SelectChangeEvent) {
    const group = mediaGroups.find((item) => item.key === event.target.value);
    if (!group) return;
    onSelect({
      url: group.primary.url,
      alt: group.alt,
      credito: group.credito,
      recursoId: group.primary.recursoMultimediaId,
    });
  }

  return (
    <FormControl size="small" sx={{ minWidth: 220 }}>
      <InputLabel id={labelId}>{tw('selectFromMedia')}</InputLabel>
      <Select
        labelId={labelId}
        label={tw('selectFromMedia')}
        value=""
        displayEmpty
        onChange={handleChange}
      >
        <MenuItem value="" disabled>
          {tw('selectFromMedia')}
        </MenuItem>
        {mediaGroups.map((group) => (
          <MenuItem key={group.key} value={group.key}>
            {group.hash} · {group.ancho}×{group.alto}
          </MenuItem>
        ))}
      </Select>
    </FormControl>
  );
}

function blockTitleKey(tipo: StoryBlock['tipo']): string {
  switch (tipo) {
    case 'parrafo':
      return 'blockParrafo';
    case 'imagen':
      return 'blockImagen';
    case 'cita':
      return 'blockCita';
    case 'galeria':
      return 'blockGaleria';
    default:
      return 'blockDatos';
  }
}

export function StoryBlocksEditor({ blocks, onChange, mediaGroups }: StoryBlocksEditorProps) {
  const tw = useTranslations('web');

  function addBlock(tipo: StoryBlock['tipo']) {
    let next: StoryBlock;
    switch (tipo) {
      case 'parrafo':
        next = { tipo: 'parrafo', texto: '' };
        break;
      case 'imagen':
        next = { tipo: 'imagen', url: '' };
        break;
      case 'cita':
        next = { tipo: 'cita', texto: '' };
        break;
      case 'galeria':
        next = { tipo: 'galeria', imagenes: [{ url: '' }] };
        break;
      default:
        next = { tipo: 'datos', items: [{ etiqueta: '', valor: '' }] };
        break;
    }
    onChange([...blocks, next]);
  }

  function replaceBlock(index: number, next: StoryBlock) {
    const copy = [...blocks];
    copy[index] = next;
    onChange(copy);
  }

  function removeBlock(index: number) {
    onChange(blocks.filter((_, current) => current !== index));
  }

  function moveBlock(index: number, direction: -1 | 1) {
    const target = index + direction;
    if (target < 0 || target >= blocks.length) return;
    const copy = [...blocks];
    const [moved] = copy.splice(index, 1);
    copy.splice(target, 0, moved);
    onChange(copy);
  }

  return (
    <Stack spacing={2}>
      <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap" alignItems="center">
        <Typography variant="body2" color="text.secondary">
          {tw('addBlock')}:
        </Typography>
        <Button size="small" variant="outlined" onClick={() => addBlock('parrafo')}>
          {tw('blockParrafo')}
        </Button>
        <Button size="small" variant="outlined" onClick={() => addBlock('imagen')}>
          {tw('blockImagen')}
        </Button>
        <Button size="small" variant="outlined" onClick={() => addBlock('cita')}>
          {tw('blockCita')}
        </Button>
        <Button size="small" variant="outlined" onClick={() => addBlock('galeria')}>
          {tw('blockGaleria')}
        </Button>
        <Button size="small" variant="outlined" onClick={() => addBlock('datos')}>
          {tw('blockDatos')}
        </Button>
      </Stack>

      {blocks.length === 0 ? (
        <Box
          sx={{
            border: '1px dashed',
            borderColor: 'divider',
            borderRadius: 1,
            p: 2,
          }}
        >
          <Typography variant="body2" color="text.secondary">
            {tw('editorEmpty')}
          </Typography>
        </Box>
      ) : null}

      {blocks.map((block, index) => (
        <Card key={`${block.tipo}-${index}`} variant="outlined">
          <CardContent sx={{ p: 1.5 }}>
            <Stack spacing={1.5}>
              <Stack direction="row" justifyContent="space-between" alignItems="center" spacing={1}>
                <Typography variant="subtitle2">{tw(blockTitleKey(block.tipo))}</Typography>
                <Stack direction="row" spacing={0.5} useFlexGap flexWrap="wrap">
                  <Button
                    size="small"
                    variant="text"
                    onClick={() => moveBlock(index, -1)}
                    disabled={index === 0}
                  >
                    {tw('moveBlockUp')}
                  </Button>
                  <Button
                    size="small"
                    variant="text"
                    onClick={() => moveBlock(index, 1)}
                    disabled={index === blocks.length - 1}
                  >
                    {tw('moveBlockDown')}
                  </Button>
                  <Button
                    size="small"
                    variant="text"
                    color="error"
                    onClick={() => removeBlock(index)}
                  >
                    {tw('removeBlock')}
                  </Button>
                </Stack>
              </Stack>

              {block.tipo === 'parrafo' ? (
                <TextField
                  label={tw('blockText')}
                  value={block.texto}
                  onChange={(event) => replaceBlock(index, { ...block, texto: event.target.value })}
                  multiline
                  minRows={3}
                  fullWidth
                />
              ) : null}

              {block.tipo === 'imagen' ? (
                <Stack spacing={1.5}>
                  <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5} alignItems={{ sm: 'center' }}>
                    <MediaSelect
                      mediaGroups={mediaGroups}
                      onSelect={(image) =>
                        replaceBlock(index, {
                          ...block,
                          url: image.url,
                          alt: image.alt ?? '',
                          credito: image.credito ?? '',
                          recursoId: image.recursoId,
                        })
                      }
                    />
                    <TextField
                      label={tw('blockUrl')}
                      value={block.url}
                      onChange={(event) =>
                        replaceBlock(index, { ...block, url: event.target.value })
                      }
                      fullWidth
                    />
                  </Stack>
                  <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5}>
                    <TextField
                      label={tw('blockAlt')}
                      value={block.alt ?? ''}
                      onChange={(event) =>
                        replaceBlock(index, { ...block, alt: event.target.value })
                      }
                      fullWidth
                    />
                    <TextField
                      label={tw('blockCredito')}
                      value={block.credito ?? ''}
                      onChange={(event) =>
                        replaceBlock(index, { ...block, credito: event.target.value })
                      }
                      fullWidth
                    />
                  </Stack>
                </Stack>
              ) : null}

              {block.tipo === 'cita' ? (
                <Stack spacing={1.5}>
                  <TextField
                    label={tw('blockText')}
                    value={block.texto}
                    onChange={(event) => replaceBlock(index, { ...block, texto: event.target.value })}
                    multiline
                    minRows={2}
                    fullWidth
                  />
                  <TextField
                    label={tw('blockAuthor')}
                    value={block.autor ?? ''}
                    onChange={(event) => replaceBlock(index, { ...block, autor: event.target.value })}
                    fullWidth
                  />
                </Stack>
              ) : null}

              {block.tipo === 'galeria' ? (
                <Stack spacing={1.5}>
                  {block.imagenes.map((image, imageIndex) => (
                    <Box
                      key={imageIndex}
                      sx={{
                        border: '1px solid',
                        borderColor: 'divider',
                        borderRadius: 1,
                        p: 1.5,
                      }}
                    >
                      <Stack spacing={1.5}>
                        <Stack direction="row" justifyContent="space-between" alignItems="center">
                          <Typography variant="caption" color="text.secondary">
                            {tw('blockImagen')} {imageIndex + 1}
                          </Typography>
                          <Button
                            size="small"
                            color="error"
                            onClick={() => {
                              const nextImages = block.imagenes.filter((_, current) => current !== imageIndex);
                              replaceBlock(index, { ...block, imagenes: nextImages } as StoryGalleryBlock);
                            }}
                          >
                            {tw('removeItem')}
                          </Button>
                        </Stack>
                        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5} alignItems={{ sm: 'center' }}>
                          <MediaSelect
                            mediaGroups={mediaGroups}
                            onSelect={(selected) => {
                              const nextImages = block.imagenes.map((current, currentIndex) =>
                                currentIndex === imageIndex
                                  ? {
                                      url: selected.url,
                                      alt: selected.alt ?? '',
                                      credito: selected.credito ?? '',
                                      recursoId: selected.recursoId,
                                    }
                                  : current,
                              );
                              replaceBlock(index, { ...block, imagenes: nextImages });
                            }}
                          />
                          <TextField
                            label={tw('blockUrl')}
                            value={image.url}
                            onChange={(event) => {
                              const nextImages = block.imagenes.map((current, currentIndex) =>
                                currentIndex === imageIndex
                                  ? { ...current, url: event.target.value }
                                  : current,
                              );
                              replaceBlock(index, { ...block, imagenes: nextImages });
                            }}
                            fullWidth
                          />
                        </Stack>
                        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5}>
                          <TextField
                            label={tw('blockAlt')}
                            value={image.alt ?? ''}
                            onChange={(event) => {
                              const nextImages = block.imagenes.map((current, currentIndex) =>
                                currentIndex === imageIndex
                                  ? { ...current, alt: event.target.value }
                                  : current,
                              );
                              replaceBlock(index, { ...block, imagenes: nextImages });
                            }}
                            fullWidth
                          />
                          <TextField
                            label={tw('blockCredito')}
                            value={image.credito ?? ''}
                            onChange={(event) => {
                              const nextImages = block.imagenes.map((current, currentIndex) =>
                                currentIndex === imageIndex
                                  ? { ...current, credito: event.target.value }
                                  : current,
                              );
                              replaceBlock(index, { ...block, imagenes: nextImages });
                            }}
                            fullWidth
                          />
                        </Stack>
                      </Stack>
                    </Box>
                  ))}
                  <Box>
                    <Button
                      size="small"
                      variant="outlined"
                      onClick={() =>
                        replaceBlock(index, {
                          ...block,
                          imagenes: [...block.imagenes, { url: '' }],
                        })
                      }
                    >
                      {tw('addGalleryImage')}
                    </Button>
                  </Box>
                </Stack>
              ) : null}

              {block.tipo === 'datos' ? (
                <Stack spacing={1.5}>
                  <TextField
                    label={tw('datosTitulo')}
                    value={block.titulo ?? ''}
                    onChange={(event) => replaceBlock(index, { ...block, titulo: event.target.value })}
                    fullWidth
                  />
                  {block.items.map((item, itemIndex) => (
                    <Stack
                      key={itemIndex}
                      direction={{ xs: 'column', sm: 'row' }}
                      spacing={1.5}
                      alignItems={{ sm: 'center' }}
                    >
                      <TextField
                        label={tw('etiqueta')}
                        value={item.etiqueta}
                        onChange={(event) => {
                          const nextItems = block.items.map((current, currentIndex) =>
                            currentIndex === itemIndex
                              ? { ...current, etiqueta: event.target.value }
                              : current,
                          );
                          replaceBlock(index, { ...block, items: nextItems });
                        }}
                        fullWidth
                      />
                      <TextField
                        label={tw('valor')}
                        value={item.valor}
                        onChange={(event) => {
                          const nextItems = block.items.map((current, currentIndex) =>
                            currentIndex === itemIndex
                              ? { ...current, valor: event.target.value }
                              : current,
                          );
                          replaceBlock(index, { ...block, items: nextItems });
                        }}
                        fullWidth
                      />
                      <Button
                        size="small"
                        color="error"
                        onClick={() =>
                          replaceBlock(index, {
                            ...block,
                            items: block.items.filter((_, current) => current !== itemIndex),
                          })
                        }
                      >
                        {tw('removeItem')}
                      </Button>
                    </Stack>
                  ))}
                  <Box>
                    <Button
                      size="small"
                      variant="outlined"
                      onClick={() =>
                        replaceBlock(index, {
                          ...block,
                          items: [...block.items, { etiqueta: '', valor: '' }],
                        })
                      }
                    >
                      {tw('addItem')}
                    </Button>
                  </Box>
                </Stack>
              ) : null}
            </Stack>
          </CardContent>
        </Card>
      ))}
    </Stack>
  );
}
