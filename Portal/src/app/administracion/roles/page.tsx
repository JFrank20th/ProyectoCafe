'use client';

import { useEffect, useState } from 'react';

import { ResponsiveTable } from '@/components/ui/responsive-table';
import { PermissionMatrix } from '@/components/admin/permission-matrix';
import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useTranslations } from '@/hooks/useTranslations';
import { useAuth } from '@/lib/auth/AuthProvider';
import { apiFetch, invalidateApiCache } from '@/lib/api/client';
import {
  buildDuplicateRolePayload,
  buildRolePayload,
  hasRoleValidationErrors,
  hasUnsavedPermissionChanges,
  isPredefinedRole,
  ROLE_DESCRIPTION_MAX_LENGTH,
  ROLE_NAME_MAX_LENGTH,
  roleEstadoColor,
  roleEstadoKind,
  toPermissionMap,
  toPermissionPayload,
  validateRoleInput,
  type PermissionCatalogItem,
  type PermissionDto,
  type PermissionSelection,
  type RoleDto,
  type RoleValidationErrors,
} from '@/lib/admin/roles';
import type { RolEstado } from '@/lib/admin/users';

import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Chip from '@mui/material/Chip';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import FormControl from '@mui/material/FormControl';
import InputLabel from '@mui/material/InputLabel';
import MenuItem from '@mui/material/MenuItem';
import Select, { type SelectChangeEvent } from '@mui/material/Select';
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

function roleEstadoLabel(estado: RolEstado, ta: (key: string) => string) {
  switch (roleEstadoKind(estado)) {
    case 'active':
      return ta('roleStateActive');
    case 'inactive':
      return ta('roleStateInactive');
    default:
      return ta('roleStateDeleted');
  }
}

export default function RolesPage() {
  const nav = useTranslations('navigation');
  const tc = useTranslations('common');
  const tp = useTranslations('pages');
  const tf = useTranslations('fields');
  const ta = useTranslations('admin');

  const { has } = useAuth();
  const canViewRoles = has('Administracion.Roles', 'Ver');
  const canCreateRole = has('Administracion.Roles', 'Crear');
  const canEditRole = has('Administracion.Roles', 'Editar');
  const canDeleteRole = has('Administracion.Roles', 'Eliminar');
  const canViewPermissions = has('Administracion.Permisos', 'Ver');
  const canEditPermissions = has('Administracion.Permisos', 'Editar');
  const canDuplicateRole = canCreateRole && canEditPermissions;

  const [items, setItems] = useState<RoleDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  const [busyRoleId, setBusyRoleId] = useState<number | null>(null);

  const [roleDialogOpen, setRoleDialogOpen] = useState(false);
  const [roleDialogError, setRoleDialogError] = useState<string | null>(null);
  const [roleDialogSaving, setRoleDialogSaving] = useState(false);
  const [editingRole, setEditingRole] = useState<RoleDto | null>(null);
  const [roleNombre, setRoleNombre] = useState('');
  const [roleDescripcion, setRoleDescripcion] = useState('');
  const [roleEstado, setRoleEstado] = useState<RolEstado>(0);
  const [roleFieldErrors, setRoleFieldErrors] = useState<RoleValidationErrors>({});

  const [deleteOpen, setDeleteOpen] = useState(false);
  const [deleteError, setDeleteError] = useState<string | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<RoleDto | null>(null);

  const [duplicateOpen, setDuplicateOpen] = useState(false);
  const [duplicateSource, setDuplicateSource] = useState<RoleDto | null>(null);
  const [duplicateNombre, setDuplicateNombre] = useState('');
  const [duplicateDescripcion, setDuplicateDescripcion] = useState('');
  const [duplicateFieldErrors, setDuplicateFieldErrors] = useState<RoleValidationErrors>({});
  const [duplicateError, setDuplicateError] = useState<string | null>(null);
  const [duplicateSaving, setDuplicateSaving] = useState(false);

  const [permsOpen, setPermsOpen] = useState(false);
  const [permsLoading, setPermsLoading] = useState(false);
  const [permsError, setPermsError] = useState<string | null>(null);
  const [permsSaving, setPermsSaving] = useState(false);
  const [permsTarget, setPermsTarget] = useState<RoleDto | null>(null);
  const [catalog, setCatalog] = useState<PermissionCatalogItem[]>([]);
  const [selected, setSelected] = useState<PermissionSelection>({});
  const [permsBaseline, setPermsBaseline] = useState<PermissionSelection>({});
  const [discardOpen, setDiscardOpen] = useState(false);
  const [impactOpen, setImpactOpen] = useState(false);

  const { sortedRows: sortedRoles, sortProps: roleSortProps } = useTableSort(items, {
    nombre: (r) => r.nombre,
    descripcion: (r) => r.descripcion,
    estado: (r) => r.estado,
    permisos: (r) => r.permisosCount ?? 0,
    usuariosActivos: (r) => r.usuariosActivosCount ?? 0,
  });

  const permsReadOnly =
    (permsTarget ? isPredefinedRole(permsTarget) : false) || !canEditPermissions;
  const hasPermsUnsaved = hasUnsavedPermissionChanges(selected, permsBaseline);

  async function loadRoles(): Promise<RoleDto[]> {
    if (!canViewRoles) return [];
    setLoading(true);
    setError(null);
    try {
      const list = await apiFetch<RoleDto[]>('/api/v1/admin/roles');
      setItems(list);
      return list;
    } catch (e) {
      setError(e instanceof Error ? e.message : tp('errorLoadingRoles'));
      return [];
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadRoles();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [canViewRoles]);

  function openCreateRole() {
    if (!canCreateRole) return;
    setEditingRole(null);
    setRoleNombre('');
    setRoleDescripcion('');
    setRoleEstado(0);
    setRoleFieldErrors({});
    setRoleDialogError(null);
    setRoleDialogOpen(true);
  }

  function openEditRole(role: RoleDto) {
    if (!canEditRole || isPredefinedRole(role)) return;
    setEditingRole(role);
    setRoleNombre(role.nombre ?? '');
    setRoleDescripcion(role.descripcion ?? '');
    setRoleEstado(role.estado ?? 0);
    setRoleFieldErrors({});
    setRoleDialogError(null);
    setRoleDialogOpen(true);
  }

  function closeRoleDialog() {
    if (roleDialogSaving) return;
    setRoleDialogOpen(false);
    setEditingRole(null);
    setRoleFieldErrors({});
    setRoleDialogError(null);
  }

  async function saveRole() {
    const validationErrors = validateRoleInput({
      nombre: roleNombre,
      descripcion: roleDescripcion,
    });

    if (hasRoleValidationErrors(validationErrors)) {
      setRoleFieldErrors(validationErrors);
      setRoleDialogError(null);
      return;
    }

    setRoleFieldErrors({});
    setRoleDialogSaving(true);
    setRoleDialogError(null);

    const payload = buildRolePayload({
      nombre: roleNombre,
      descripcion: roleDescripcion,
      estado: roleEstado,
    });

    try {
      let createdRoleId: number | null = null;

      if (editingRole) {
        await apiFetch<void>(`/api/v1/admin/roles/${editingRole.rolId}`, {
          method: 'PUT',
          body: JSON.stringify(payload),
        });
      } else {
        const created = await apiFetch<{ rolId: number }>('/api/v1/admin/roles', {
          method: 'POST',
          body: JSON.stringify(payload),
        });
        createdRoleId = created.rolId;
      }

      setRoleDialogOpen(false);
      setEditingRole(null);
      const list = await loadRoles();

      if (createdRoleId !== null && canViewPermissions) {
        const createdRole =
          list.find((role) => role.rolId === createdRoleId) ?? {
            rolId: createdRoleId,
            nombre: payload.nombre,
            descripcion: payload.descripcion,
            estado: 0 as RolEstado,
            esPredefinido: false,
            permisosCount: 0,
            usuariosActivosCount: 0,
          };
        openPermissions(createdRole);
      }
    } catch (e) {
      setRoleDialogError(e instanceof Error ? e.message : tp('errorSavingRole'));
    } finally {
      setRoleDialogSaving(false);
    }
  }

  function openDeleteDialog(role: RoleDto) {
    if (!canDeleteRole || isPredefinedRole(role)) return;
    setDeleteTarget(role);
    setDeleteError(null);
    setDeleteOpen(true);
  }

  function closeDeleteDialog() {
    if (busyRoleId !== null) return;
    setDeleteOpen(false);
    setDeleteTarget(null);
    setDeleteError(null);
  }

  async function confirmDeleteRole() {
    if (!canDeleteRole) return;
    if (!deleteTarget) return;
    if (isPredefinedRole(deleteTarget)) return;
    setBusyRoleId(deleteTarget.rolId);
    setDeleteError(null);
    try {
      await apiFetch<void>(`/api/v1/admin/roles/${deleteTarget.rolId}`, { method: 'DELETE' });
      setDeleteOpen(false);
      setDeleteTarget(null);
      await loadRoles();
    } catch (e) {
      setDeleteError(e instanceof Error ? e.message : tp('errorDeletingRole'));
    } finally {
      setBusyRoleId(null);
    }
  }

  function openDuplicateRole(role: RoleDto) {
    if (!canDuplicateRole) return;
    setDuplicateSource(role);
    setDuplicateNombre('');
    setDuplicateDescripcion(role.descripcion ?? '');
    setDuplicateFieldErrors({});
    setDuplicateError(null);
    setDuplicateOpen(true);
  }

  function closeDuplicateDialog() {
    if (duplicateSaving) return;
    setDuplicateOpen(false);
    setDuplicateSource(null);
    setDuplicateFieldErrors({});
    setDuplicateError(null);
  }

  async function confirmDuplicateRole() {
    if (!canDuplicateRole || !duplicateSource) return;

    const validationErrors = validateRoleInput({
      nombre: duplicateNombre,
      descripcion: duplicateDescripcion,
    });

    if (hasRoleValidationErrors(validationErrors)) {
      setDuplicateFieldErrors(validationErrors);
      setDuplicateError(null);
      return;
    }

    setDuplicateFieldErrors({});
    setDuplicateSaving(true);
    setDuplicateError(null);

    const payload = buildDuplicateRolePayload({
      nombre: duplicateNombre,
      descripcion: duplicateDescripcion,
    });

    try {
      await apiFetch<{ rolId: number }>(
        `/api/v1/admin/roles/${duplicateSource.rolId}/duplicate`,
        {
          method: 'POST',
          body: JSON.stringify(payload),
        },
      );

      setDuplicateOpen(false);
      setDuplicateSource(null);
      setSuccessMessage(ta('duplicateSuccess', { name: payload.nombre }));
      await loadRoles();
    } catch (e) {
      setDuplicateError(e instanceof Error ? e.message : tp('errorDuplicatingRole'));
    } finally {
      setDuplicateSaving(false);
    }
  }

  async function loadCatalog() {
    const data = await apiFetch<PermissionCatalogItem[]>('/api/v1/admin/permissions/catalog');
    setCatalog(data);
    return data;
  }

  function openPermissions(role: RoleDto) {
    if (!canViewPermissions) return;
    setPermsTarget(role);
    setPermsOpen(true);
    setPermsError(null);
    setSelected({});
    setPermsBaseline({});
    setDiscardOpen(false);
    setImpactOpen(false);

    void (async () => {
      setPermsLoading(true);
      try {
        // Se consulta en cada apertura para reflejar pantallas/funcionalidades nuevas o retiradas.
        await loadCatalog();
        const perms = await apiFetch<PermissionDto[]>(
          `/api/v1/admin/roles/${role.rolId}/permissions`,
        );
        const loaded = toPermissionMap(perms);
        setSelected(loaded);
        setPermsBaseline(loaded);
      } catch (e) {
        setPermsError(e instanceof Error ? e.message : tp('errorLoadingPermissions'));
      } finally {
        setPermsLoading(false);
      }
    })();
  }

  function resetPermissionsDialog() {
    setPermsOpen(false);
    setPermsTarget(null);
    setPermsError(null);
    setSelected({});
    setPermsBaseline({});
    setDiscardOpen(false);
    setImpactOpen(false);
  }

  function closePermissions() {
    if (permsSaving) return;
    resetPermissionsDialog();
  }

  function requestClosePermissions() {
    if (permsSaving) return;
    if (!permsReadOnly && hasPermsUnsaved) {
      setDiscardOpen(true);
      return;
    }
    closePermissions();
  }

  function confirmDiscardPermissions() {
    setDiscardOpen(false);
    closePermissions();
  }

  async function persistPermissions() {
    if (!canEditPermissions) return;
    if (!permsTarget || isPredefinedRole(permsTarget)) return;

    setPermsSaving(true);
    setPermsError(null);
    try {
      const payload = toPermissionPayload(selected);

      await apiFetch<void>(`/api/v1/admin/roles/${permsTarget.rolId}/permissions`, {
        method: 'PUT',
        body: JSON.stringify({ permissions: payload }),
      });

      resetPermissionsDialog();
      await loadRoles();
    } catch (e) {
      setPermsError(e instanceof Error ? e.message : tp('errorSavingPermissions'));
    } finally {
      setPermsSaving(false);
    }
  }

  function requestSavePermissions() {
    if (!canEditPermissions) return;
    if (!permsTarget || isPredefinedRole(permsTarget)) return;
    if ((permsTarget.usuariosActivosCount ?? 0) > 0) {
      setImpactOpen(true);
      return;
    }
    void persistPermissions();
  }

  if (!canViewRoles) {
    return (
      <Stack spacing={1}>
        <Typography variant="h4">{nav('roles')}</Typography>
        <Typography variant="body2" color="text.secondary">
          {tp('noPermission')}
        </Typography>
      </Stack>
    );
  }

  return (
    <Stack spacing={2}>
      <Stack direction="row" alignItems="center" justifyContent="space-between" spacing={2}>
        <Typography variant="h4">{nav('roles')}</Typography>
        <Stack direction="row" spacing={1}>
          <Button
            variant="outlined"
            onClick={() => {
              invalidateApiCache();
              void loadRoles();
            }}
            disabled={loading}
          >
            {tc('refresh')}
          </Button>
          <Button variant="contained" onClick={openCreateRole} disabled={!canCreateRole}>
            {ta('newRole')}
          </Button>
        </Stack>
      </Stack>

      {error ? <Alert severity="error">{error}</Alert> : null}
      {successMessage ? (
        <Alert severity="success" onClose={() => setSuccessMessage(null)}>
          {successMessage}
        </Alert>
      ) : null}

      <Card variant="outlined">
        <CardHeader title={tc('listTitle')} />
        <CardContent sx={{ pt: 0 }}>
          {loading ? (
            <Typography variant="body2" color="text.secondary">
              {tc('loading')}
            </Typography>
          ) : (
            <ResponsiveTable summaryColumns={[0, 2]}>
              <Table size="small">
                <TableHead>
                  <TableRow>
                    <SortableTableCell {...roleSortProps('nombre')}>{tf('name')}</SortableTableCell>
                    <SortableTableCell {...roleSortProps('descripcion')}>{tf('description')}</SortableTableCell>
                    <SortableTableCell {...roleSortProps('estado')}>{tf('status')}</SortableTableCell>
                    <SortableTableCell {...roleSortProps('permisos')}>{tf('permissions')}</SortableTableCell>
                    <SortableTableCell {...roleSortProps('usuariosActivos')}>{ta('activeUsers')}</SortableTableCell>
                    <TableCell align="right">{tf('actions')}</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {sortedRoles.map((r) => {
                    const isBusy = busyRoleId === r.rolId;
                    const predefined = isPredefinedRole(r);
                    return (
                      <TableRow key={r.rolId} hover>
                        <TableCell>
                          <Stack direction="row" spacing={1} alignItems="center" flexWrap="wrap">
                            <span>{r.nombre}</span>
                            {predefined ? (
                              <Chip
                                size="small"
                                color="info"
                                label={ta('roleBaseChip')}
                              />
                            ) : null}
                          </Stack>
                        </TableCell>
                        <TableCell>{r.descripcion || '—'}</TableCell>
                        <TableCell>
                          <Chip
                            size="small"
                            color={roleEstadoColor(r.estado)}
                            label={roleEstadoLabel(r.estado, ta)}
                          />
                        </TableCell>
                        <TableCell>{r.permisosCount ?? 0}</TableCell>
                        <TableCell>{r.usuariosActivosCount ?? 0}</TableCell>
                        <TableCell align="right">
                          <Stack
                            direction="row"
                            spacing={1}
                            justifyContent="flex-end"
                            flexWrap="wrap"
                            useFlexGap
                          >
                            {predefined ? (
                              <>
                                <Button
                                  size="small"
                                  variant="outlined"
                                  onClick={() => openPermissions(r)}
                                  disabled={isBusy || !canViewPermissions}
                                >
                                  {ta('viewPermissions')}
                                </Button>
                                <Button
                                  size="small"
                                  variant="outlined"
                                  onClick={() => openDuplicateRole(r)}
                                  disabled={isBusy || !canDuplicateRole}
                                >
                                  {ta('duplicate')}
                                </Button>
                              </>
                            ) : (
                              <>
                                <Button
                                  size="small"
                                  variant="outlined"
                                  onClick={() => openEditRole(r)}
                                  disabled={isBusy || !canEditRole}
                                >
                                  {tc('edit')}
                                </Button>
                                <Button
                                  size="small"
                                  variant="outlined"
                                  onClick={() => openPermissions(r)}
                                  disabled={isBusy || !canViewPermissions}
                                >
                                  {ta('managePermissions')}
                                </Button>
                                <Button
                                  size="small"
                                  variant="outlined"
                                  onClick={() => openDuplicateRole(r)}
                                  disabled={isBusy || !canDuplicateRole}
                                >
                                  {ta('duplicate')}
                                </Button>
                                <Button
                                  size="small"
                                  color="error"
                                  variant="outlined"
                                  onClick={() => openDeleteDialog(r)}
                                  disabled={isBusy || !canDeleteRole}
                                >
                                  {tc('delete')}
                                </Button>
                              </>
                            )}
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

      <Dialog open={roleDialogOpen} onClose={closeRoleDialog} fullWidth maxWidth="sm">
        <DialogTitle>
          {editingRole ? ta('editRoleTitle', { name: editingRole.nombre }) : ta('newRoleTitle')}
        </DialogTitle>
        <DialogContent dividers>
          <Stack spacing={2} sx={{ pt: 1 }}>
            {roleDialogError ? <Alert severity="error">{roleDialogError}</Alert> : null}

            <TextField
              label={ta('roleNameLabel')}
              value={roleNombre}
              onChange={(e) => {
                setRoleNombre(e.target.value);
                if (roleFieldErrors.nombre) {
                  setRoleFieldErrors((prev) => ({ ...prev, nombre: undefined }));
                }
              }}
              error={Boolean(roleFieldErrors.nombre)}
              helperText={
                roleFieldErrors.nombre === 'required'
                  ? ta('roleNameRequired')
                  : roleFieldErrors.nombre === 'maxLength'
                    ? ta('roleNameTooLong', { max: ROLE_NAME_MAX_LENGTH })
                    : undefined
              }
              fullWidth
              autoFocus
            />

            <TextField
              label={ta('roleDescriptionLabel')}
              value={roleDescripcion}
              onChange={(e) => {
                setRoleDescripcion(e.target.value);
                if (roleFieldErrors.descripcion) {
                  setRoleFieldErrors((prev) => ({ ...prev, descripcion: undefined }));
                }
              }}
              error={Boolean(roleFieldErrors.descripcion)}
              helperText={
                roleFieldErrors.descripcion === 'maxLength'
                  ? ta('roleDescriptionTooLong', { max: ROLE_DESCRIPTION_MAX_LENGTH })
                  : undefined
              }
              fullWidth
              multiline
              minRows={2}
            />

            <FormControl fullWidth>
              <InputLabel id="estado-role">{tf('status')}</InputLabel>
              <Select
                labelId="estado-role"
                label={tf('status')}
                value={String(roleEstado)}
                onChange={(e: SelectChangeEvent) =>
                  setRoleEstado(Number(e.target.value) as RolEstado)
                }
              >
                <MenuItem value="0">{ta('roleStateActive')}</MenuItem>
                <MenuItem value="1">{ta('roleStateInactive')}</MenuItem>
              </Select>
            </FormControl>
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={closeRoleDialog} disabled={roleDialogSaving}>
            {tc('cancel')}
          </Button>
          <Button
            onClick={() => void saveRole()}
            variant="contained"
            disabled={roleDialogSaving || (editingRole ? !canEditRole : !canCreateRole)}
          >
            {tc('save')}
          </Button>
        </DialogActions>
      </Dialog>

      <Dialog open={duplicateOpen} onClose={closeDuplicateDialog} fullWidth maxWidth="sm">
        <DialogTitle>
          {duplicateSource
            ? ta('duplicateRoleTitle', { name: duplicateSource.nombre })
            : ta('duplicate')}
        </DialogTitle>
        <DialogContent dividers>
          <Stack spacing={2} sx={{ pt: 1 }}>
            {duplicateError ? <Alert severity="error">{duplicateError}</Alert> : null}

            <TextField
              label={ta('roleNameLabel')}
              value={duplicateNombre}
              onChange={(e) => {
                setDuplicateNombre(e.target.value);
                if (duplicateFieldErrors.nombre) {
                  setDuplicateFieldErrors((prev) => ({ ...prev, nombre: undefined }));
                }
              }}
              error={Boolean(duplicateFieldErrors.nombre)}
              helperText={
                duplicateFieldErrors.nombre === 'required'
                  ? ta('roleNameRequired')
                  : duplicateFieldErrors.nombre === 'maxLength'
                    ? ta('roleNameTooLong', { max: ROLE_NAME_MAX_LENGTH })
                    : undefined
              }
              fullWidth
              autoFocus
            />

            <TextField
              label={ta('roleDescriptionLabel')}
              value={duplicateDescripcion}
              onChange={(e) => {
                setDuplicateDescripcion(e.target.value);
                if (duplicateFieldErrors.descripcion) {
                  setDuplicateFieldErrors((prev) => ({ ...prev, descripcion: undefined }));
                }
              }}
              error={Boolean(duplicateFieldErrors.descripcion)}
              helperText={
                duplicateFieldErrors.descripcion === 'maxLength'
                  ? ta('roleDescriptionTooLong', { max: ROLE_DESCRIPTION_MAX_LENGTH })
                  : undefined
              }
              fullWidth
              multiline
              minRows={2}
            />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={closeDuplicateDialog} disabled={duplicateSaving}>
            {tc('cancel')}
          </Button>
          <Button
            onClick={() => void confirmDuplicateRole()}
            variant="contained"
            disabled={duplicateSaving || !duplicateSource || !canDuplicateRole}
          >
            {ta('duplicate')}
          </Button>
        </DialogActions>
      </Dialog>

      <Dialog open={deleteOpen} onClose={closeDeleteDialog} fullWidth maxWidth="xs">
        <DialogTitle>{ta('confirmDeleteRoleTitle')}</DialogTitle>
        <DialogContent dividers>
          <Stack spacing={2} sx={{ pt: 1 }}>
            {deleteError ? <Alert severity="error">{deleteError}</Alert> : null}
            <Typography variant="body2">
              {deleteTarget ? ta('confirmDeleteRoleBody', { name: deleteTarget.nombre }) : null}
            </Typography>
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={closeDeleteDialog} disabled={busyRoleId !== null}>
            {tc('cancel')}
          </Button>
          <Button
            onClick={() => void confirmDeleteRole()}
            color="error"
            variant="contained"
            disabled={busyRoleId !== null || !deleteTarget || !canDeleteRole}
          >
            {tc('delete')}
          </Button>
        </DialogActions>
      </Dialog>

      <Dialog open={permsOpen} onClose={requestClosePermissions} fullWidth maxWidth="lg">
        <DialogTitle>
          {permsTarget
            ? ta('permissionsTitle', { name: permsTarget.nombre })
            : ta('permissionsTitleEmpty')}
        </DialogTitle>
        <DialogContent dividers>
          <Stack spacing={2} sx={{ pt: 1 }}>
            {permsError ? <Alert severity="error">{permsError}</Alert> : null}
            {permsTarget && isPredefinedRole(permsTarget) ? (
              <Alert severity="info">{ta('predefinedRoleReadOnly')}</Alert>
            ) : null}

            {permsLoading ? (
              <Typography variant="body2" color="text.secondary">
                {tc('loading')}
              </Typography>
            ) : (
              <PermissionMatrix
                catalog={catalog}
                selected={selected}
                onChange={setSelected}
                readOnly={permsReadOnly}
              />
            )}
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={requestClosePermissions} disabled={permsSaving}>
            {permsReadOnly ? tc('close') : tc('cancel')}
          </Button>
          {!permsReadOnly ? (
            <Button
              onClick={requestSavePermissions}
              variant="contained"
              disabled={
                permsSaving ||
                permsLoading ||
                !permsTarget ||
                !hasPermsUnsaved ||
                Boolean(permsError)
              }
            >
              {tc('save')}
            </Button>
          ) : null}
        </DialogActions>
      </Dialog>

      <Dialog
        open={discardOpen}
        onClose={() => {
          if (!permsSaving) setDiscardOpen(false);
        }}
        fullWidth
        maxWidth="xs"
      >
        <DialogTitle>{ta('unsavedChangesTitle')}</DialogTitle>
        <DialogContent dividers>
          <Typography variant="body2">{ta('unsavedChangesBody')}</Typography>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setDiscardOpen(false)}>{ta('keepEditing')}</Button>
          <Button onClick={confirmDiscardPermissions} color="error" variant="contained">
            {ta('discardChanges')}
          </Button>
        </DialogActions>
      </Dialog>

      <Dialog
        open={impactOpen}
        onClose={() => {
          if (!permsSaving) setImpactOpen(false);
        }}
        fullWidth
        maxWidth="xs"
      >
        <DialogTitle>{ta('impactConfirmTitle')}</DialogTitle>
        <DialogContent dividers>
          <Typography variant="body2">
            {permsTarget
              ? ta('impactConfirmBody', {
                  count: permsTarget.usuariosActivosCount ?? 0,
                })
              : null}
          </Typography>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setImpactOpen(false)} disabled={permsSaving}>
            {tc('cancel')}
          </Button>
          <Button
            onClick={() => {
              setImpactOpen(false);
              void persistPermissions();
            }}
            variant="contained"
            disabled={permsSaving}
          >
            {tc('save')}
          </Button>
        </DialogActions>
      </Dialog>
    </Stack>
  );
}
