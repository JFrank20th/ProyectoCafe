'use client';

import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Chip from '@mui/material/Chip';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import Button from '@mui/material/Button';
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Typography from '@mui/material/Typography';

import { ResponsiveTable } from '@/components/ui/responsive-table';
import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import {
  estadoContenidoColor,
  estadoContenidoKey,
  formatCop,
  moliendaKey,
  procesoKey,
} from '@/lib/web/content';
import type {
  EstadoContenidoPublico,
  MoliendaPublica,
  ProcesoPublicoCafe,
} from '@/lib/web/types';

export type ProductPreviewData = {
  nombre: string;
  slug: string;
  tituloEditorial?: string | null;
  resumen?: string | null;
  historia?: string | null;
  notasCata?: string | null;
  alturaMsnm?: number | null;
  variedadTexto?: string | null;
  proceso: ProcesoPublicoCafe;
  cosecha?: string | null;
  tueste?: string | null;
  finca?: string | null;
  region?: string | null;
  productorPublico?: string | null;
  estado: EstadoContenidoPublico;
  destacado: boolean;
  seoTitle?: string | null;
  seoDescription?: string | null;
  variantes: {
    presentacionGramos: number;
    molienda: MoliendaPublica;
    precio: number;
    sku: string;
    activo: boolean;
    stockPublico: number;
  }[];
};

type ProductPreviewDialogProps = {
  open: boolean;
  product: ProductPreviewData | null;
  onClose: () => void;
};

function PreviewField({ label, value }: { label: string; value: string }) {
  return (
    <Box>
      <Typography variant="caption" color="text.secondary">
        {label}
      </Typography>
      <Typography variant="body2">{value || '—'}</Typography>
    </Box>
  );
}

export function ProductPreviewDialog({ open, product, onClose }: ProductPreviewDialogProps) {
  const tw = useTranslations('web');
  const tc = useTranslations('common');
  const locale = useLocale();

  const { sortedRows: sortedVariantes, sortProps: varianteSortProps } = useTableSort(
    product?.variantes ?? [],
    {
      gramaje: (variant) => variant.presentacionGramos,
      molienda: (variant) => tw(moliendaKey(variant.molienda)),
      precio: (variant) => variant.precio,
      sku: (variant) => variant.sku,
      stock: (variant) => variant.stockPublico,
    },
  );

  return (
    <Dialog open={open} onClose={onClose} fullWidth maxWidth="md">
      <DialogTitle>{tw('previewProductTitle')}</DialogTitle>
      <DialogContent dividers>
        {!product ? (
          <Alert severity="info">{tw('previewNoContent')}</Alert>
        ) : (
          <Stack spacing={2}>
            <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap" alignItems="center">
              <Chip
                size="small"
                color={estadoContenidoColor(product.estado)}
                label={tw(estadoContenidoKey(product.estado))}
              />
              {product.destacado ? (
                <Chip size="small" color="primary" variant="outlined" label={tw('featured')} />
              ) : null}
              <Typography variant="caption" color="text.secondary">
                /{product.slug}
              </Typography>
            </Stack>

            <Box>
              <Typography variant="h5" component="h2">
                {product.tituloEditorial || product.nombre || '—'}
              </Typography>
              {product.tituloEditorial ? (
                <Typography variant="body2" color="text.secondary">
                  {product.nombre}
                </Typography>
              ) : null}
            </Box>

            {product.resumen ? <Typography variant="body1">{product.resumen}</Typography> : null}

            {product.notasCata ? (
              <Box>
                <Typography variant="subtitle2">{tw('notasCata')}</Typography>
                <Typography variant="body2">{product.notasCata}</Typography>
              </Box>
            ) : null}

            {product.historia ? (
              <Box>
                <Typography variant="subtitle2">{tw('historia')}</Typography>
                <Typography variant="body2" sx={{ whiteSpace: 'pre-wrap' }}>
                  {product.historia}
                </Typography>
              </Box>
            ) : null}

            <Box>
              <Typography variant="subtitle2" sx={{ mb: 1 }}>
                {tw('previewOriginTitle')}
              </Typography>
              <Box
                sx={{
                  display: 'grid',
                  gap: 1.5,
                  gridTemplateColumns: { xs: 'repeat(2, minmax(0, 1fr))', md: 'repeat(4, minmax(0, 1fr))' },
                }}
              >
                <PreviewField label={tw('proceso')} value={tw(procesoKey(product.proceso))} />
                <PreviewField
                  label={tw('altura')}
                  value={product.alturaMsnm != null ? `${product.alturaMsnm} msnm` : ''}
                />
                <PreviewField label={tw('variedad')} value={product.variedadTexto ?? ''} />
                <PreviewField label={tw('cosecha')} value={product.cosecha ?? ''} />
                <PreviewField label={tw('tueste')} value={product.tueste ?? ''} />
                <PreviewField label={tw('finca')} value={product.finca ?? ''} />
                <PreviewField label={tw('region')} value={product.region ?? ''} />
                <PreviewField label={tw('productor')} value={product.productorPublico ?? ''} />
              </Box>
            </Box>

            <Box>
              <Typography variant="subtitle2" sx={{ mb: 1 }}>
                {tw('variantsTitle')}
              </Typography>
              <ResponsiveTable summaryColumns={[0, 1]}>
                <Table size="small">
                  <TableHead>
                    <TableRow>
                      <SortableTableCell {...varianteSortProps('gramaje')}>{tw('gramaje')}</SortableTableCell>
                      <SortableTableCell {...varianteSortProps('molienda')}>{tw('molienda')}</SortableTableCell>
                      <SortableTableCell align="right" {...varianteSortProps('precio')}>{tw('precio')}</SortableTableCell>
                      <SortableTableCell {...varianteSortProps('sku')}>{tw('sku')}</SortableTableCell>
                      <SortableTableCell align="right" {...varianteSortProps('stock')}>{tw('stock')}</SortableTableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {sortedVariantes.map((variant, index) => (
                      <TableRow key={`${variant.sku}-${index}`} sx={{ opacity: variant.activo ? 1 : 0.5 }}>
                        <TableCell>{variant.presentacionGramos} g</TableCell>
                        <TableCell>{tw(moliendaKey(variant.molienda))}</TableCell>
                        <TableCell align="right">{formatCop(locale, variant.precio)}</TableCell>
                        <TableCell>{variant.sku || '—'}</TableCell>
                        <TableCell align="right">{variant.stockPublico}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </ResponsiveTable>
            </Box>

            {product.seoTitle || product.seoDescription ? (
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
                    {product.seoTitle || product.nombre}
                  </Typography>
                  <Typography variant="caption" color="text.secondary">
                    {product.seoDescription || product.resumen || ''}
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
