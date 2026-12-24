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
import { WEB_PRODUCTOS_NUEVO_ROUTE, webProductoPath } from '@/lib/routes';
import {
  changeAdminProductState,
  deleteAdminProduct,
  listAdminProducts,
  resolveWebError,
} from '@/lib/web/api';
import {
  ESTADOS_CONTENIDO,
  estadoContenidoColor,
  estadoContenidoKey,
  filterAdminProducts,
  formatCop,
  productMinPrice,
  productTotalStock,
} from '@/lib/web/content';
import type {
  AdminProductDto,
  EstadoContenidoPublico,
} from '@/lib/web/types';

import { ResponsiveTable } from '@/components/ui/responsive-table';
import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { ProductPreviewDialog } from '@/components/web/product-preview-dialog';

export default function WebProductosPage() {
  const tw = useTranslations('web');
  const tc = useTranslations('common');
  const nav = useTranslations('navigation');
  const locale = useLocale();
  const { has } = useAuth();

  const canView = has('Web.Productos', 'Ver');
  const canCreate = has('Web.Productos', 'Crear');
  const canEdit = has('Web.Productos', 'Editar');
  const canDelete = has('Web.Productos', 'Eliminar');

  const [products, setProducts] = useState<AdminProductDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [query, setQuery] = useState('');
  const [estado, setEstado] = useState<'all' | EstadoContenidoPublico>('all');
  const [refreshToken, setRefreshToken] = useState(0);
  const [busyId, setBusyId] = useState<number | null>(null);
  const [previewProduct, setPreviewProduct] = useState<AdminProductDto | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<AdminProductDto | null>(null);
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
      setProducts([]);
      setLoading(false);
      return;
    }

    let cancelled = false;
    setLoading(true);
    setError(null);

    void (async () => {
      try {
        const list = await listAdminProducts();
        if (!cancelled) setProducts(list);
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

  const filtered = useMemo(
    () => filterAdminProducts(products, query, estado),
    [estado, products, query],
  );

  const { sortedRows: sortedProducts, sortProps: productSortProps } = useTableSort(
    filtered,
    {
      producto: (product) => product.nombre,
      estado: (product) => product.estado,
      destacado: (product) => product.destacado,
      variantes: (product) =>
        (product.variantes ?? []).filter((variant) => variant.activo).length,
      precio: (product) => productMinPrice(product),
      stock: (product) => productTotalStock(product),
    },
  );

  async function changeState(product: AdminProductDto, nextEstado: EstadoContenidoPublico) {
    if (!canEdit || busyId != null) return;
    setSuccess(null);
    setActionError(null);
    setBusyId(product.productoPublicoId);
    try {
      await changeAdminProductState(product.productoPublicoId, nextEstado);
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
      await deleteAdminProduct(deleteTarget.productoPublicoId);
      setDeleteTarget(null);
      setSuccess(tw('deletedSuccess'));
      setRefreshToken((value) => value + 1);
    } catch (deleteFailure) {
      setDeleteError(resolveWebError(deleteFailure, tw('deleteError'), errorMessages));
    } finally {
      setDeleting(false);
    }
  }

  function refresh() {
    invalidateApiCache();
    setRefreshToken((value) => value + 1);
  }

  if (!canView) {
    return (
      <Stack spacing={1}>
        <Typography variant="h4">{nav('productosWeb')}</Typography>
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
          <Typography variant="h4">{nav('productosWeb')}</Typography>
          <Typography variant="body2" color="text.secondary">
            {tw('subtitleProducts')}
          </Typography>
        </Box>
        <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap">
          <Button variant="outlined" onClick={refresh} disabled={loading}>
            {tw('refresh')}
          </Button>
          {canCreate ? (
            <Button
              component={Link}
              href={WEB_PRODUCTOS_NUEVO_ROUTE}
              variant="contained"
            >
              {tw('newProduct')}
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
          title={nav('productosWeb')}
          subheader={tw('resultsCount', { count: filtered.length })}
        />
        <CardContent sx={{ pt: 0 }}>
          {loading ? (
            <Typography variant="body2" color="text.secondary">
              {tw('loading')}
            </Typography>
          ) : filtered.length === 0 ? (
            <Alert severity="info">
              {products.length === 0 ? tw('noProducts') : tw('noFilteredProducts')}
            </Alert>
          ) : (
            <ResponsiveTable summaryColumns={[0, 1]}>
              <Table size="small" sx={{ minWidth: 980 }}>
                <TableHead>
                  <TableRow>
                    <SortableTableCell {...productSortProps('producto')}>{tw('productColumn')}</SortableTableCell>
                    <SortableTableCell {...productSortProps('estado')}>{tw('statusColumn')}</SortableTableCell>
                    <SortableTableCell {...productSortProps('destacado')}>{tw('featuredColumn')}</SortableTableCell>
                    <SortableTableCell align="right" {...productSortProps('variantes')}>{tw('variantsColumn')}</SortableTableCell>
                    <SortableTableCell align="right" {...productSortProps('precio')}>{tw('priceColumn')}</SortableTableCell>
                    <SortableTableCell align="right" {...productSortProps('stock')}>{tw('stockColumn')}</SortableTableCell>
                    <TableCell align="right">{tw('actionsColumn')}</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {sortedProducts.map((product) => {
                    const minPrice = productMinPrice(product);
                    const activeVariants = (product.variantes ?? []).filter((v) => v.activo).length;
                    const busy = busyId === product.productoPublicoId;
                    return (
                      <TableRow key={product.productoPublicoId} hover>
                        <TableCell>
                          <Typography variant="body2" sx={{ fontWeight: 600 }}>
                            {product.nombre}
                          </Typography>
                          <Typography variant="caption" color="text.secondary">
                            /{product.slug}
                          </Typography>
                        </TableCell>
                        <TableCell>
                          <Chip
                            size="small"
                            color={estadoContenidoColor(product.estado)}
                            label={tw(estadoContenidoKey(product.estado))}
                          />
                        </TableCell>
                        <TableCell>
                          {product.destacado ? (
                            <Chip size="small" color="primary" variant="outlined" label={tw('featured')} />
                          ) : (
                            <Typography variant="caption" color="text.secondary">
                              {tw('notFeatured')}
                            </Typography>
                          )}
                        </TableCell>
                        <TableCell align="right">
                          {activeVariants}/{product.variantes?.length ?? 0}
                        </TableCell>
                        <TableCell align="right">
                          {minPrice != null ? formatCop(locale, minPrice) : '—'}
                        </TableCell>
                        <TableCell align="right">{productTotalStock(product)}</TableCell>
                        <TableCell align="right">
                          <Stack direction="row" spacing={0.75} justifyContent="flex-end" useFlexGap flexWrap="wrap">
                            <Button
                              component={Link}
                              href={webProductoPath(product.productoPublicoId)}
                              size="small"
                              variant="outlined"
                            >
                              {tc('edit')}
                            </Button>
                            <Button
                              size="small"
                              variant="outlined"
                              onClick={() => setPreviewProduct(product)}
                            >
                              {tw('preview')}
                            </Button>
                            {canEdit && product.estado !== 'Publicado' ? (
                              <Button
                                size="small"
                                variant="contained"
                                disabled={busy}
                                onClick={() => void changeState(product, 'Publicado')}
                              >
                                {tw('publish')}
                              </Button>
                            ) : null}
                            {canEdit && product.estado === 'Publicado' ? (
                              <>
                                <Button
                                  size="small"
                                  variant="outlined"
                                  disabled={busy}
                                  onClick={() => void changeState(product, 'Borrador')}
                                >
                                  {tw('unpublish')}
                                </Button>
                                <Button
                                  size="small"
                                  variant="outlined"
                                  color="warning"
                                  disabled={busy}
                                  onClick={() => void changeState(product, 'Archivado')}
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
                                  setDeleteTarget(product);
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

      <ProductPreviewDialog
        open={Boolean(previewProduct)}
        product={previewProduct}
        onClose={() => setPreviewProduct(null)}
      />

      <Dialog
        open={Boolean(deleteTarget)}
        onClose={() => (deleting ? undefined : setDeleteTarget(null))}
        fullWidth
        maxWidth="xs"
      >
        <DialogTitle>{tw('confirmDeleteProductTitle')}</DialogTitle>
        <DialogContent>
          <Stack spacing={1.5} sx={{ pt: 1 }}>
            {deleteError ? <Alert severity="error">{deleteError}</Alert> : null}
            <Typography variant="body2">
              {tw('confirmDeleteProductBody', {
                name: deleteTarget?.nombre ?? deleteTarget?.slug ?? '',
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
