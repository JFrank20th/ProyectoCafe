'use client';

import { useEffect, useMemo, useState } from 'react';

import { IconSearch } from '@tabler/icons-react';

import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Chip from '@mui/material/Chip';
import FormControl from '@mui/material/FormControl';
import InputAdornment from '@mui/material/InputAdornment';
import InputLabel from '@mui/material/InputLabel';
import MenuItem from '@mui/material/MenuItem';
import Select, { type SelectChangeEvent } from '@mui/material/Select';
import Stack from '@mui/material/Stack';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import { type Caficultor, estadoCatalogoCompraKey } from '@/lib/compras/cafe';
import { CAFICULTORES_PATH } from '@/lib/compras/catalogos';
import { estadoCatalogoColor } from '@/lib/inventario/cafe';
import { resolveInventoryError } from '@/lib/inventario/operations';

import { CaficultorDialog, type CaficultorSaved } from './caficultor-dialog';
import { CompraCatalogoDeleteDialog } from './compra-catalogo-delete-dialog';
import { CompraTable } from './compra-table';

export type CaficultoresPanelProps = {
  canView: boolean;
  canCreate: boolean;
  canEdit: boolean;
  canDelete: boolean;
  refreshToken?: number;
};

export function CaficultoresPanel({
  canView,
  canCreate,
  canEdit,
  canDelete,
  refreshToken = 0,
}: CaficultoresPanelProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const tco = useTranslations('compras');

  const [items, setItems] = useState<Caficultor[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [query, setQuery] = useState('');
  const [estadoFiltro, setEstadoFiltro] = useState('all');
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editingItem, setEditingItem] = useState<Caficultor | null>(null);
  const [deleteOpen, setDeleteOpen] = useState(false);
  const [deleteItem, setDeleteItem] = useState<Caficultor | null>(null);

  async function loadItems() {
    if (!canView) {
      setItems([]);
      setLoading(false);
      return;
    }

    setLoading(true);
    setError(null);

    try {
      const list = await apiFetch<Caficultor[]>(CAFICULTORES_PATH);
      setItems(list);
    } catch (requestError) {
      setError(
        resolveInventoryError(requestError, tco('errorLoadingCaficultores'), {
          conflict: tco('conflictError'),
          forbidden: tco('forbiddenError'),
          notFound: tco('notFoundError'),
        }),
      );
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadItems();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [canView, refreshToken]);

  const filteredItems = useMemo(() => {
    const normalizedQuery = query.trim().toLowerCase();

    return items.filter((item) => {
      if (estadoFiltro !== 'all' && String(item.estado) !== estadoFiltro) {
        return false;
      }

      if (!normalizedQuery) return true;

      return (
        item.nombre.toLowerCase().includes(normalizedQuery) ||
        `${item.tipoIdentificacion}: ${item.numeroIdentificacion}`
          .toLowerCase()
          .includes(normalizedQuery) ||
        (item.telefono ?? '').toLowerCase().includes(normalizedQuery) ||
        (item.vereda ?? '').toLowerCase().includes(normalizedQuery) ||
        (item.finca ?? '').toLowerCase().includes(normalizedQuery)
      );
    });
  }, [items, query, estadoFiltro]);

  const { sortedRows: sortedItems, sortProps: caficultorSortProps } = useTableSort<
    Caficultor,
    | 'identificacion'
    | 'nombre'
    | 'telefono'
    | 'vereda'
    | 'finca'
    | 'estado'
  >(
    filteredItems,
    {
      identificacion: (item) =>
        `${item.tipoIdentificacion}: ${item.numeroIdentificacion}`,
      nombre: (item) => item.nombre,
      telefono: (item) => item.telefono,
      vereda: (item) => item.vereda,
      finca: (item) => item.finca,
      estado: (item) => item.estado,
    },
    { key: 'nombre', direction: 'asc' },
  );

  function openCreate() {
    if (!canCreate) return;

    setSuccess(null);
    setEditingItem(null);
    setDialogOpen(true);
  }

  function openEdit(item: Caficultor) {
    if (!canEdit) return;

    setSuccess(null);
    setEditingItem(item);
    setDialogOpen(true);
  }

  function openDelete(item: Caficultor) {
    if (!canDelete) return;

    setSuccess(null);
    setDeleteItem(item);
    setDeleteOpen(true);
  }

  function onSaved(result: CaficultorSaved) {
    setSuccess(
      tco(result.created ? 'caficultorCreated' : 'caficultorUpdated', {
        name: result.nombre,
      }),
    );
    void loadItems();
  }

  function onDeleted(item: Caficultor) {
    setSuccess(tco('caficultorDeleted', { name: item.nombre }));
    void loadItems();
  }

  if (!canView) {
    return <Alert severity="info">{tco('noPermissionCatalog')}</Alert>;
  }

  return (
    <Card variant="outlined">
      <CardHeader
        title={tco('caficultoresTitle')}
        subheader={tco('caficultoresCount', { count: filteredItems.length })}
        action={
          <Button variant="contained" size="small" onClick={openCreate} disabled={!canCreate}>
            {tco('newCaficultor')}
          </Button>
        }
      />
      <CardContent sx={{ pt: 0 }}>
        <Stack spacing={2}>
          {success ? (
            <Alert severity="success" onClose={() => setSuccess(null)}>
              {success}
            </Alert>
          ) : null}
          {error ? <Alert severity="error">{error}</Alert> : null}

          <Stack
            direction={{ xs: 'column', md: 'row' }}
            spacing={2}
            alignItems={{ xs: 'stretch', md: 'center' }}
            useFlexGap
            flexWrap="wrap"
          >
            <TextField
              size="small"
              label={tco('searchCaficultor')}
              value={query}
              onChange={(event) => setQuery(event.target.value)}
              sx={{ flex: 1, minWidth: { xs: '100%', md: 260 } }}
              slotProps={{
                input: {
                  startAdornment: (
                    <InputAdornment position="start">
                      <IconSearch size={18} stroke={1.5} />
                    </InputAdornment>
                  ),
                },
              }}
            />

            <FormControl size="small" sx={{ minWidth: { xs: '100%', md: 180 } }}>
              <InputLabel id="caficultores-estado-filter-label">
                {tf('status')}
              </InputLabel>
              <Select
                labelId="caficultores-estado-filter-label"
                label={tf('status')}
                value={estadoFiltro}
                onChange={(event: SelectChangeEvent) => setEstadoFiltro(event.target.value)}
              >
                <MenuItem value="all">{tco('allStatuses')}</MenuItem>
                <MenuItem value="1">{tco('catalogStateActive')}</MenuItem>
                <MenuItem value="2">{tco('catalogStateInactive')}</MenuItem>
                <MenuItem value="3">{tco('catalogStateDeleted')}</MenuItem>
              </Select>
            </FormControl>
          </Stack>

          {loading ? (
            <Typography variant="body2" color="text.secondary">
              {tc('loading')}
            </Typography>
          ) : filteredItems.length === 0 ? (
            <Alert severity="info">
              {items.length === 0 ? tco('noCaficultores') : tco('noFilteredCaficultores')}
            </Alert>
          ) : (
            <CompraTable minWidth={980}>
              <TableHead>
                  <TableRow>
                    <SortableTableCell {...caficultorSortProps('identificacion')}>{tco('identification')}</SortableTableCell>
                    <SortableTableCell {...caficultorSortProps('nombre')}>{tf('name')}</SortableTableCell>
                    <SortableTableCell {...caficultorSortProps('telefono')}>{tco('phone')}</SortableTableCell>
                    <SortableTableCell {...caficultorSortProps('vereda')}>{tco('vereda')}</SortableTableCell>
                    <SortableTableCell {...caficultorSortProps('finca')}>{tco('finca')}</SortableTableCell>
                    <SortableTableCell {...caficultorSortProps('estado')}>{tf('status')}</SortableTableCell>
                    {canEdit || canDelete ? (
                      <TableCell align="right">{tf('actions')}</TableCell>
                    ) : null}
                  </TableRow>
                </TableHead>
                <TableBody>
                  {sortedItems.map((item) => (
                    <TableRow key={item.caficultorId} hover>
                      <TableCell>
                        <Typography variant="body2" sx={{ fontWeight: 600 }}>
                          {`${item.tipoIdentificacion}: ${item.numeroIdentificacion}`}
                        </Typography>
                      </TableCell>
                      <TableCell>
                        <Typography variant="body2" sx={{ fontWeight: 600 }}>
                          {item.nombre}
                        </Typography>
                      </TableCell>
                      <TableCell>
                        <Typography variant="body2">
                          {item.telefono || '—'}
                        </Typography>
                      </TableCell>
                      <TableCell>
                        <Typography variant="body2">
                          {item.vereda || '—'}
                        </Typography>
                      </TableCell>
                      <TableCell>
                        <Typography variant="body2">
                          {item.finca || '—'}
                        </Typography>
                      </TableCell>
                      <TableCell>
                        <Chip
                          size="small"
                          color={estadoCatalogoColor(item.estado)}
                          label={tco(estadoCatalogoCompraKey(item.estado))}
                        />
                      </TableCell>
                      {canEdit || canDelete ? (
                        <TableCell align="right">
                          <Stack
                            direction="row"
                            spacing={1}
                            justifyContent="flex-end"
                            useFlexGap
                            flexWrap="wrap"
                          >
                            {canEdit ? (
                              <Button
                                size="small"
                                variant="outlined"
                                onClick={() => openEdit(item)}
                              >
                                {tc('edit')}
                              </Button>
                            ) : null}
                            {canDelete ? (
                              <Button
                                size="small"
                                color="error"
                                variant="outlined"
                                onClick={() => openDelete(item)}
                              >
                                {tc('delete')}
                              </Button>
                            ) : null}
                          </Stack>
                        </TableCell>
                      ) : null}
                    </TableRow>
                  ))}
                </TableBody>
            </CompraTable>
          )}
        </Stack>
      </CardContent>

      <CaficultorDialog
        open={dialogOpen}
        item={editingItem}
        onClose={() => {
          setDialogOpen(false);
          setEditingItem(null);
        }}
        onSaved={onSaved}
      />

      <CompraCatalogoDeleteDialog
        kind="caficultor"
        open={deleteOpen}
        item={
          deleteItem
            ? {
                id: deleteItem.caficultorId,
                label: `${deleteItem.nombre} (${deleteItem.numeroIdentificacion})`,
              }
            : null
        }
        onClose={() => {
          setDeleteOpen(false);
          setDeleteItem(null);
        }}
        onDeleted={() => {
          if (deleteItem) onDeleted(deleteItem);
        }}
      />
    </Card>
  );
}
