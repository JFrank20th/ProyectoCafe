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
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Tabs from '@mui/material/Tabs';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { ResponsiveTable } from '@/components/ui/responsive-table';
import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import { useAuth } from '@/lib/auth/AuthProvider';
import type { LoteCafeResumen } from '@/lib/inventario/cafe';
import { WEB_PRODUCTOS_ROUTE, webProductoPath } from '@/lib/routes';
import {
  changeAdminProductState,
  createAdminProduct,
  deleteAdminProduct,
  getAdminProduct,
  listWebMedia,
  resolveWebError,
  updateAdminProduct,
} from '@/lib/web/api';
import {
  ESTADOS_CONTENIDO,
  PROCESOS,
  buildProductPayload,
  createEmptyVariant,
  emptyProductFormValues,
  estadoContenidoKey,
  moliendaKey,
  procesoKey,
  productToFormValues,
  validateProductForm,
  type ProductFormValues,
  type ProductVariantFormValues,
} from '@/lib/web/content';
import { MOLIENDAS, PRESENTACIONES_PERMITIDAS, type MediaVariantDto } from '@/lib/web/types';

import { MediaManager } from '@/components/web/media-manager';
import {
  ProductPreviewDialog,
  type ProductPreviewData,
} from '@/components/web/product-preview-dialog';

type ProductFormProps = {
  productId: number | null;
};

type ProductTab = 'comercial' | 'editorial' | 'imagenes' | 'publicacion';

export function ProductForm({ productId }: ProductFormProps) {
  const router = useRouter();
  const tw = useTranslations('web');
  const tc = useTranslations('common');
  const tf = useTranslations('fields');

  const { has } = useAuth();
  const canView = has('Web.Productos', 'Ver');
  const canCreate = has('Web.Productos', 'Crear');
  const canEdit = has('Web.Productos', 'Editar');
  const canDelete = has('Web.Productos', 'Eliminar');
  const canViewMedia = has('Web.Medios', 'Ver');
  const canUploadMedia = has('Web.Medios', 'Crear');
  const canDeleteMedia = has('Web.Medios', 'Eliminar');
  const canViewLotes = has('Inventario.Lotes', 'Ver');

  const [values, setValues] = useState<ProductFormValues>(() => emptyProductFormValues());
  const [originalEstado, setOriginalEstado] = useState<ProductFormValues['estado']>('Borrador');
  const [loading, setLoading] = useState(productId != null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [saveError, setSaveError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [activeTab, setActiveTab] = useState<ProductTab>('comercial');

  const [media, setMedia] = useState<MediaVariantDto[]>([]);
  const [mediaLoading, setMediaLoading] = useState(false);
  const [mediaError, setMediaError] = useState<string | null>(null);
  const [lotes, setLotes] = useState<LoteCafeResumen[]>([]);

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
      if (productId == null) {
        setValues(emptyProductFormValues());
        setOriginalEstado('Borrador');
        setLoading(false);
        return;
      }

      if (!Number.isInteger(productId) || productId <= 0) {
        setLoadError(tw('notFoundError'));
        setLoading(false);
        return;
      }

      setLoading(true);
      setLoadError(null);
      try {
        const product = await getAdminProduct(productId);
        if (cancelled) return;
        setValues(productToFormValues(product));
        setOriginalEstado(product.estado);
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
  }, [errorMessages, productId, tw]);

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

  useEffect(() => {
    if (!canViewLotes) return;
    let cancelled = false;
    void (async () => {
      try {
        const list = await apiFetch<LoteCafeResumen[]>('/api/v1/inventario/lotes', {
          cache: 'no-store',
        });
        if (!cancelled) setLotes(list);
      } catch {
        if (!cancelled) setLotes([]);
      }
    })();
    return () => {
      cancelled = true;
    };
  }, [canViewLotes]);

  function updateField<K extends keyof ProductFormValues>(
    field: K,
    value: ProductFormValues[K],
  ) {
    setValues((current) => ({ ...current, [field]: value }));
  }

  function updateVariant(index: number, patch: Partial<ProductVariantFormValues>) {
    setValues((current) => ({
      ...current,
      variantes: current.variantes.map((variant, currentIndex) =>
        currentIndex === index ? { ...variant, ...patch } : variant,
      ),
    }));
  }

  function removeVariant(index: number) {
    setValues((current) => ({
      ...current,
      variantes: current.variantes.filter((_, currentIndex) => currentIndex !== index),
    }));
  }

  function addVariant() {
    setValues((current) => ({
      ...current,
      variantes: [...current.variantes, createEmptyVariant(340)],
    }));
  }

  const previewProduct = useMemo<ProductPreviewData>(() => {
    const altura = values.alturaMsnm.trim();
    return {
      nombre: values.nombre,
      slug: values.slug,
      tituloEditorial: values.tituloEditorial,
      resumen: values.resumen,
      historia: values.historia,
      notasCata: values.notasCata,
      alturaMsnm: altura ? Number(altura) : null,
      variedadTexto: values.variedadTexto,
      proceso: values.proceso,
      cosecha: values.cosecha,
      tueste: values.tueste,
      finca: values.finca,
      region: values.region,
      productorPublico: values.productorPublico,
      estado: values.estado,
      destacado: values.destacado,
      seoTitle: values.seoTitle,
      seoDescription: values.seoDescription,
      variantes: values.variantes.map((variant) => ({
        presentacionGramos: variant.presentacionGramos,
        molienda: variant.molienda,
        precio: Number(variant.precio.replace(',', '.')) || 0,
        sku: variant.sku,
        activo: variant.activo,
        stockPublico: Number(variant.stockPublico) || 0,
      })),
    };
  }, [values]);

  const variantRows = useMemo(
    () => values.variantes.map((variant, index) => ({ variant, index })),
    [values.variantes],
  );

  const { sortedRows: sortedVariantRows, sortProps: variantSortProps } = useTableSort(
    variantRows,
    {
      gramaje: (row) => row.variant.presentacionGramos,
      molienda: (row) => row.variant.molienda,
      precio: (row) => Number(String(row.variant.precio).replace(',', '.')),
      sku: (row) => row.variant.sku,
      stock: (row) => Number(row.variant.stockPublico),
      activo: (row) => row.variant.activo,
    },
  );

  async function save() {
    if (saving) return;
    setSaveError(null);
    setSuccess(null);

    const validationErrors = validateProductForm(values);
    if (validationErrors.length > 0) {
      setSaveError(
        `${tw('validationErrorsTitle')} ${validationErrors.map((key) => tw(key)).join(' ')}`,
      );
      return;
    }

    if (productId == null && !canCreate) {
      setSaveError(tw('forbiddenError'));
      return;
    }
    if (productId != null && !canEdit) {
      setSaveError(tw('forbiddenError'));
      return;
    }

    setSaving(true);
    try {
      const payload = buildProductPayload(values);

      if (productId == null) {
        const createdId = await createAdminProduct(payload);
        router.replace(webProductoPath(createdId));
        return;
      }

      const wasPublished = originalEstado === 'Publicado';
      const nextEstado = values.estado;

      if (wasPublished && nextEstado !== 'Publicado') {
        await updateAdminProduct(productId, { ...payload, estado: 'Publicado' });
        await changeAdminProductState(productId, nextEstado);
        setSuccess(tw(nextEstado === 'Archivado' ? 'archivedSuccess' : 'unpublishedSuccess'));
      } else {
        await updateAdminProduct(productId, payload);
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
    if (productId == null || deleting) return;
    setDeleting(true);
    setDeleteError(null);
    try {
      await deleteAdminProduct(productId);
      router.push(WEB_PRODUCTOS_ROUTE);
    } catch (error) {
      setDeleteError(resolveWebError(error, tw('deleteError'), errorMessages));
    } finally {
      setDeleting(false);
    }
  }

  if (!canView) {
    return (
      <Stack spacing={1}>
        <Typography variant="h4">{tw('editProductTitle')}</Typography>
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
            {productId == null ? tw('newProduct') : tw('editProductTitle')}
          </Typography>
          <Typography variant="body2" color="text.secondary">
            {tw('subtitleProducts')}
          </Typography>
        </Box>

        <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap">
          <Button component={Link} href={WEB_PRODUCTOS_ROUTE} variant="outlined">
            {tw('back')}
          </Button>
          <Button variant="outlined" onClick={() => setPreviewOpen(true)}>
            {tw('preview')}
          </Button>
          <Button
            variant="contained"
            onClick={() => void save()}
            disabled={saving || (productId == null ? !canCreate : !canEdit)}
          >
            {saving ? tw('saving') : tw('save')}
          </Button>
          {productId != null && canDelete ? (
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
          onChange={(_event, value: ProductTab) => setActiveTab(value)}
          variant="scrollable"
          allowScrollButtonsMobile
        >
          <Tab value="comercial" label={tw('tabComercial')} />
          <Tab value="editorial" label={tw('tabEditorial')} />
          <Tab value="imagenes" label={tw('tabImagenes')} />
          <Tab value="publicacion" label={tw('tabPublicacion')} />
        </Tabs>
      </Box>

      {activeTab === 'comercial' ? (
        <Stack spacing={2}>
          <Card variant="outlined">
            <CardContent>
              <Stack spacing={2}>
                <TextField
                  required
                  label={tw('productName')}
                  value={values.nombre}
                  onChange={(event) => updateField('nombre', event.target.value)}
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
                {canViewLotes ? (
                  <TextField
                    select
                    label={tw('loteVinculo')}
                    value={values.loteCafeId}
                    onChange={(event) => updateField('loteCafeId', event.target.value)}
                    helperText={tw('loteHelp')}
                    fullWidth
                  >
                    <MenuItem value="">{tw('loteNone')}</MenuItem>
                    {lotes.map((lote) => (
                      <MenuItem key={lote.loteCafeId} value={String(lote.loteCafeId)}>
                        {lote.codigoLote}
                      </MenuItem>
                    ))}
                  </TextField>
                ) : (
                  <TextField
                    type="number"
                    label={tw('loteId')}
                    value={values.loteCafeId}
                    onChange={(event) => updateField('loteCafeId', event.target.value)}
                    helperText={tw('loteHelp')}
                    fullWidth
                    slotProps={{ htmlInput: { min: 1 } }}
                  />
                )}
              </Stack>
            </CardContent>
          </Card>

          <Card variant="outlined">
            <CardContent>
              <Stack spacing={2}>
                <Box>
                  <Typography variant="h6">{tw('variantsTitle')}</Typography>
                  <Typography variant="body2" color="text.secondary">
                    {tw('variantsHelp')}
                  </Typography>
                </Box>

                <ResponsiveTable
                  renderSummary={(rowIndex) => {
                    const entry = sortedVariantRows[rowIndex];
                    if (!entry) return null;
                    const { variant } = entry;
                    return `${variant.presentacionGramos} g · ${tw(moliendaKey(variant.molienda))}`;
                  }}
                >
                  <Table size="small" sx={{ minWidth: 860 }}>
                    <TableHead>
                      <TableRow>
                        <SortableTableCell {...variantSortProps('gramaje')}>{tw('gramaje')}</SortableTableCell>
                        <SortableTableCell {...variantSortProps('molienda')}>{tw('molienda')}</SortableTableCell>
                        <SortableTableCell {...variantSortProps('precio')}>{tw('precio')}</SortableTableCell>
                        <SortableTableCell {...variantSortProps('sku')}>{tw('sku')}</SortableTableCell>
                        <SortableTableCell {...variantSortProps('stock')}>{tw('stock')}</SortableTableCell>
                        <SortableTableCell {...variantSortProps('activo')}>{tw('activo')}</SortableTableCell>
                        <TableCell align="right">{tf('actions')}</TableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {sortedVariantRows.map(({ variant, index }) => (
                        <TableRow key={variant.key}>
                          <TableCell>
                            <TextField
                              select
                              size="small"
                              value={String(variant.presentacionGramos)}
                              onChange={(event) =>
                                updateVariant(index, {
                                  presentacionGramos: Number(event.target.value),
                                })
                              }
                              sx={{ minWidth: 100 }}
                            >
                              {PRESENTACIONES_PERMITIDAS.map((grams) => (
                                <MenuItem key={grams} value={String(grams)}>
                                  {grams} g
                                </MenuItem>
                              ))}
                            </TextField>
                          </TableCell>
                          <TableCell>
                            <TextField
                              select
                              size="small"
                              value={variant.molienda}
                              onChange={(event) =>
                                updateVariant(index, {
                                  molienda: event.target.value as ProductVariantFormValues['molienda'],
                                })
                              }
                              sx={{ minWidth: 150 }}
                            >
                              {MOLIENDAS.map((molienda) => (
                                <MenuItem key={molienda} value={molienda}>
                                  {tw(moliendaKey(molienda))}
                                </MenuItem>
                              ))}
                            </TextField>
                          </TableCell>
                          <TableCell>
                            <TextField
                              size="small"
                              type="number"
                              value={variant.precio}
                              onChange={(event) =>
                                updateVariant(index, { precio: event.target.value })
                              }
                              slotProps={{ htmlInput: { min: 0, step: '0.01' } }}
                              sx={{ minWidth: 120 }}
                            />
                          </TableCell>
                          <TableCell>
                            <TextField
                              size="small"
                              value={variant.sku}
                              onChange={(event) =>
                                updateVariant(index, { sku: event.target.value })
                              }
                              slotProps={{ htmlInput: { maxLength: 60 } }}
                              sx={{ minWidth: 130 }}
                            />
                          </TableCell>
                          <TableCell>
                            <TextField
                              size="small"
                              type="number"
                              value={variant.stockPublico}
                              onChange={(event) =>
                                updateVariant(index, { stockPublico: event.target.value })
                              }
                              slotProps={{ htmlInput: { min: 0, step: 1 } }}
                              sx={{ minWidth: 100 }}
                            />
                          </TableCell>
                          <TableCell>
                            <Checkbox
                              checked={variant.activo}
                              onChange={(event) =>
                                updateVariant(index, { activo: event.target.checked })
                              }
                              inputProps={{ 'aria-label': tw('activo') }}
                            />
                          </TableCell>
                          <TableCell align="right">
                            <Button
                              size="small"
                              color="error"
                              onClick={() => removeVariant(index)}
                            >
                              {tw('removeVariant')}
                            </Button>
                          </TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </ResponsiveTable>

                <Box>
                  <Button variant="outlined" onClick={addVariant}>
                    {tw('addVariant')}
                  </Button>
                </Box>
              </Stack>
            </CardContent>
          </Card>
        </Stack>
      ) : null}

      {activeTab === 'editorial' ? (
        <Card variant="outlined">
          <CardContent>
            <Stack spacing={2}>
              <TextField
                label={tw('tituloEditorial')}
                value={values.tituloEditorial}
                onChange={(event) => updateField('tituloEditorial', event.target.value)}
                fullWidth
              />
              <TextField
                label={tw('resumen')}
                value={values.resumen}
                onChange={(event) => updateField('resumen', event.target.value)}
                multiline
                minRows={2}
                fullWidth
              />
              <TextField
                label={tw('historia')}
                value={values.historia}
                onChange={(event) => updateField('historia', event.target.value)}
                multiline
                minRows={5}
                fullWidth
              />
              <TextField
                label={tw('notasCata')}
                value={values.notasCata}
                onChange={(event) => updateField('notasCata', event.target.value)}
                multiline
                minRows={2}
                fullWidth
              />
              <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
                <TextField
                  type="number"
                  label={tw('altura')}
                  value={values.alturaMsnm}
                  onChange={(event) => updateField('alturaMsnm', event.target.value)}
                  slotProps={{ htmlInput: { min: 0, max: 9000, step: 1 } }}
                  fullWidth
                />
                <TextField
                  label={tw('variedad')}
                  value={values.variedadTexto}
                  onChange={(event) => updateField('variedadTexto', event.target.value)}
                  fullWidth
                />
                <TextField
                  select
                  label={tw('proceso')}
                  value={values.proceso}
                  onChange={(event) =>
                    updateField('proceso', event.target.value as ProductFormValues['proceso'])
                  }
                  fullWidth
                >
                  {PROCESOS.map((proceso) => (
                    <MenuItem key={proceso} value={proceso}>
                      {tw(procesoKey(proceso))}
                    </MenuItem>
                  ))}
                </TextField>
              </Stack>
              <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
                <TextField
                  label={tw('cosecha')}
                  value={values.cosecha}
                  onChange={(event) => updateField('cosecha', event.target.value)}
                  fullWidth
                />
                <TextField
                  label={tw('tueste')}
                  value={values.tueste}
                  onChange={(event) => updateField('tueste', event.target.value)}
                  fullWidth
                />
              </Stack>
              <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
                <TextField
                  label={tw('finca')}
                  value={values.finca}
                  onChange={(event) => updateField('finca', event.target.value)}
                  fullWidth
                />
                <TextField
                  label={tw('region')}
                  value={values.region}
                  onChange={(event) => updateField('region', event.target.value)}
                  fullWidth
                />
                <TextField
                  label={tw('productor')}
                  value={values.productorPublico}
                  onChange={(event) => updateField('productorPublico', event.target.value)}
                  fullWidth
                />
              </Stack>
            </Stack>
          </CardContent>
        </Card>
      ) : null}

      {activeTab === 'imagenes' ? (
        canViewMedia ? (
          <MediaManager
            context="products"
            slug={values.slug}
            media={media}
            loading={mediaLoading}
            error={mediaError}
            onRefresh={loadMedia}
            canUpload={canUploadMedia && canEdit}
            canDelete={canDeleteMedia && canEdit}
          />
        ) : (
          <Alert severity="info">{tw('mediaPermissionMissing')}</Alert>
        )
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
                  updateField('estado', event.target.value as ProductFormValues['estado'])
                }
                helperText={tw('estadoHelp')}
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
                type="number"
                label={tw('orden')}
                value={values.orden}
                onChange={(event) => updateField('orden', event.target.value)}
                helperText={tw('ordenHelp')}
                slotProps={{ htmlInput: { min: 0, step: 1 } }}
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

      <ProductPreviewDialog
        open={previewOpen}
        product={previewProduct}
        onClose={() => setPreviewOpen(false)}
      />

      <Dialog
        open={deleteOpen}
        onClose={() => (deleting ? undefined : setDeleteOpen(false))}
        fullWidth
        maxWidth="xs"
      >
        <DialogTitle>{tw('confirmDeleteProductTitle')}</DialogTitle>
        <DialogContent>
          <Stack spacing={1.5} sx={{ pt: 1 }}>
            {deleteError ? <Alert severity="error">{deleteError}</Alert> : null}
            <Typography variant="body2">
              {tw('confirmDeleteProductBody', { name: values.nombre || values.slug })}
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
