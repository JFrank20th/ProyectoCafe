'use client';

import { useEffect, useMemo, useState } from 'react';

import Link from 'next/link';

import { ResponsiveTable } from '@/components/ui/responsive-table';
import { UserAccessWizard, type UserAccessWizardMode } from '@/components/admin/user-access-wizard';
import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { ADMIN_USUARIOS_REVISION_ROUTE } from '@/lib/routes';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { useAuth } from '@/lib/auth/AuthProvider';
import { apiFetch, invalidateApiCache } from '@/lib/api/client';
import {
  normalizeAccessOptions,
  type UserAccessOptions,
} from '@/lib/admin/user-access';
import {
  estadoColor,
  formatDateTime,
  invitationEstadoColor,
  invitationEstadoKind,
  invitationEstadoLabelKey,
  isUserPendingActivation,
  type UserInvitation,
  type UsuarioListItem,
} from '@/lib/admin/users';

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
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Typography from '@mui/material/Typography';

type UserDto = UsuarioListItem;

type WizardState = {
  mode: UserAccessWizardMode;
  user: UserDto | null;
};

export default function UsuariosPage() {
  const nav = useTranslations('navigation');
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const tp = useTranslations('pages');
  const ta = useTranslations('admin');
  const locale = useLocale();

  const { has } = useAuth();
  const canViewUsers = has('Administracion.Usuarios', 'Ver');
  const canCreateUsers = has('Administracion.Usuarios', 'Crear');
  const canEditUsers = has('Administracion.Usuarios', 'Editar');
  const canDeleteUsers = has('Administracion.Usuarios', 'Eliminar');

  const [items, setItems] = useState<UserDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [invitations, setInvitations] = useState<UserInvitation[]>([]);
  const [invitationsLoading, setInvitationsLoading] = useState(true);
  const [invitationsError, setInvitationsError] = useState<string | null>(null);

  const [busyId, setBusyId] = useState<number | null>(null);

  const [wizard, setWizard] = useState<WizardState | null>(null);
  const [accessOptions, setAccessOptions] = useState<UserAccessOptions | null>(null);
  const [accessOptionsLoading, setAccessOptionsLoading] = useState(false);
  const [accessOptionsError, setAccessOptionsError] = useState<string | null>(null);

  const [cancelInvitationOpen, setCancelInvitationOpen] = useState(false);
  const [cancelInvitationTarget, setCancelInvitationTarget] = useState<UserInvitation | null>(null);
  const [cancelInvitationError, setCancelInvitationError] = useState<string | null>(null);
  const [cancellingInvitation, setCancellingInvitation] = useState(false);

  const [deleteOpen, setDeleteOpen] = useState(false);
  const [deleteError, setDeleteError] = useState<string | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<UserDto | null>(null);

  const estadoLabelByValue = useMemo(() => {
    return {
      0: ta('userStatePendingActivation'),
      1: ta('userStatePendingActivation'),
      2: ta('userStateActive'),
      3: ta('userStateInactive'),
      4: ta('userStateDeleted'),
    } as const;
  }, [ta]);

  const { sortedRows: sortedInvitations, sortProps: invitationSortProps } =
    useTableSort(invitations, {
      email: (invitation) => invitation.email,
      roles: (invitation) => (invitation.roles ?? []).join(', '),
      expiraEn: (invitation) => invitation.expiraEn,
      estado: (invitation) => invitation.estado,
    });

  const { sortedRows: sortedUsers, sortProps: userSortProps } = useTableSort(items, {
    email: (user) => user.email,
    name: (user) => user.name,
    estado: (user) => user.estado,
    creadoEn: (user) => user.creadoEn,
    ultimoLoginEn: (user) => user.ultimoLoginEn,
    acceso: (user) => `${(user.roles ?? []).join(', ')} ${user.ajustesCount ?? 0}`,
  });

  async function loadUsers() {
    if (!canViewUsers) return;

    setLoading(true);
    setError(null);
    try {
      const list = await apiFetch<UserDto[]>('/api/v1/admin/users');
      setItems(list);
    } catch (e) {
      setError(e instanceof Error ? e.message : tp('errorLoadingUsers'));
    } finally {
      setLoading(false);
    }
  }

  async function loadInvitations() {
    if (!canViewUsers) return;

    setInvitationsLoading(true);
    setInvitationsError(null);
    try {
      const list = await apiFetch<UserInvitation[]>('/api/v1/admin/users/invitations');
      setInvitations(list);
    } catch (e) {
      setInvitationsError(
        e instanceof Error ? e.message : tp('errorLoadingInvitations'),
      );
    } finally {
      setInvitationsLoading(false);
    }
  }

  useEffect(() => {
    void loadUsers();
    void loadInvitations();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [canViewUsers]);

  async function onActivate(user: UserDto) {
    if (!canEditUsers) return;
    setBusyId(user.usuarioId);
    setError(null);
    try {
      await apiFetch<void>(`/api/v1/admin/users/${user.usuarioId}/activate`, {
        method: 'POST',
      });
      await loadUsers();
    } catch (e) {
      setError(e instanceof Error ? e.message : tp('errorUpdatingUser'));
    } finally {
      setBusyId(null);
    }
  }

  async function onDeactivate(user: UserDto) {
    if (!canEditUsers) return;
    setBusyId(user.usuarioId);
    setError(null);
    try {
      await apiFetch<void>(`/api/v1/admin/users/${user.usuarioId}/deactivate`, {
        method: 'POST',
      });
      await loadUsers();
    } catch (e) {
      setError(e instanceof Error ? e.message : tp('errorUpdatingUser'));
    } finally {
      setBusyId(null);
    }
  }

  async function openWizard(mode: UserAccessWizardMode, user: UserDto | null = null) {
    if (mode === 'invite' && !canCreateUsers) return;
    if (mode !== 'invite' && (!canEditUsers || !user)) return;

    setWizard({ mode, user });
    setAccessOptions(null);
    setAccessOptionsError(null);
    setAccessOptionsLoading(true);

    try {
      const options = await apiFetch<UserAccessOptions>(
        '/api/v1/admin/users/access-options',
        { cache: 'reload' },
      );
      setAccessOptions(normalizeAccessOptions(options));
    } catch (e) {
      setAccessOptionsError(e instanceof Error ? e.message : tp('errorLoadingRoles'));
    } finally {
      setAccessOptionsLoading(false);
    }
  }

  async function handleWizardSaved() {
    await Promise.all([loadUsers(), loadInvitations()]);
  }

  function openCancelInvitation(invitation: UserInvitation) {
    if (!canEditUsers) return;
    setCancelInvitationTarget(invitation);
    setCancelInvitationError(null);
    setCancelInvitationOpen(true);
  }

  function closeCancelInvitation() {
    if (cancellingInvitation) return;
    setCancelInvitationOpen(false);
    setCancelInvitationTarget(null);
    setCancelInvitationError(null);
  }

  async function confirmCancelInvitation() {
    if (!canEditUsers) return;
    if (!cancelInvitationTarget) return;

    setCancellingInvitation(true);
    setCancelInvitationError(null);
    try {
      await apiFetch<void>(
        `/api/v1/admin/users/invitations/${cancelInvitationTarget.invitacionId}`,
        { method: 'DELETE' },
      );
      setCancelInvitationOpen(false);
      setCancelInvitationTarget(null);
      await loadInvitations();
    } catch (e) {
      setCancelInvitationError(
        e instanceof Error ? e.message : tp('errorCancellingInvitation'),
      );
    } finally {
      setCancellingInvitation(false);
    }
  }

  function openDeleteDialog(user: UserDto) {
    if (!canDeleteUsers) return;
    setDeleteTarget(user);
    setDeleteError(null);
    setDeleteOpen(true);
  }

  function closeDeleteDialog() {
    if (busyId) return;
    setDeleteOpen(false);
    setDeleteTarget(null);
    setDeleteError(null);
  }

  async function onConfirmDelete() {
    if (!canDeleteUsers) return;
    if (!deleteTarget) return;
    setBusyId(deleteTarget.usuarioId);
    setDeleteError(null);
    try {
      await apiFetch<void>(`/api/v1/admin/users/${deleteTarget.usuarioId}`, {
        method: 'DELETE',
      });
      setDeleteOpen(false);
      setDeleteTarget(null);
      await loadUsers();
    } catch (e) {
      setDeleteError(e instanceof Error ? e.message : tp('errorDeletingUser'));
    } finally {
      setBusyId(null);
    }
  }

  if (!canViewUsers) {
    return (
      <Stack spacing={1}>
        <Typography variant="h4">{nav('usuarios')}</Typography>
        <Typography variant="body2" color="text.secondary">
          {tp('noPermission')}
        </Typography>
      </Stack>
    );
  }

  return (
    <Stack spacing={2}>
      <Stack direction="row" alignItems="center" justifyContent="space-between" spacing={2}>
        <Typography variant="h4">{nav('usuarios')}</Typography>
        <Stack direction="row" spacing={1} flexWrap="wrap" useFlexGap>
          <Button
            component={Link}
            href={ADMIN_USUARIOS_REVISION_ROUTE}
            variant="outlined"
          >
            {nav('revisionAccesos')}
          </Button>
          <Button
            variant="outlined"
            onClick={() => {
              invalidateApiCache();
              void loadUsers();
              void loadInvitations();
            }}
            disabled={loading || invitationsLoading}
          >
            {tc('refresh')}
          </Button>
          <Button
            variant="contained"
            onClick={() => void openWizard('invite')}
            disabled={!canCreateUsers}
          >
            {ta('newUser')}
          </Button>
        </Stack>
      </Stack>

      {error ? <Alert severity="error">{error}</Alert> : null}

      <Card variant="outlined">
        <CardHeader title={ta('invitationsTitle')} />
        <CardContent sx={{ pt: 0 }}>
          {invitationsError ? (
            <Alert severity="error" sx={{ mb: 1 }}>
              {invitationsError}
            </Alert>
          ) : null}

          {invitationsLoading ? (
            <Typography variant="body2" color="text.secondary">
              {tc('loading')}
            </Typography>
          ) : invitations.length === 0 ? (
            <Typography variant="body2" color="text.secondary">
              {ta('invitationsEmpty')}
            </Typography>
          ) : (
            <ResponsiveTable summaryColumns={[0, 3]}>
              <Table size="small">
                <TableHead>
                  <TableRow>
                    <SortableTableCell {...invitationSortProps('email')}>{tf('email')}</SortableTableCell>
                    <SortableTableCell {...invitationSortProps('roles')}>{tf('roles')}</SortableTableCell>
                    <SortableTableCell {...invitationSortProps('expiraEn')}>{ta('invitationExpiresColumn')}</SortableTableCell>
                    <SortableTableCell {...invitationSortProps('estado')}>{tf('status')}</SortableTableCell>
                    <TableCell align="right">{tf('actions')}</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {sortedInvitations.map((invitation) => {
                    const kind = invitationEstadoKind(invitation.estado);
                    const labelKey = invitationEstadoLabelKey(kind);

                    return (
                      <TableRow key={invitation.invitacionId} hover>
                        <TableCell>{invitation.email}</TableCell>
                        <TableCell>
                          <Stack direction="row" spacing={0.5} useFlexGap flexWrap="wrap">
                            {(invitation.roles ?? []).length > 0 ? (
                              invitation.roles.map((role) => (
                                <Chip key={role} label={role} size="small" variant="outlined" />
                              ))
                            ) : (
                              <Typography variant="body2" color="text.secondary">
                                —
                              </Typography>
                            )}
                          </Stack>
                        </TableCell>
                        <TableCell>{formatDateTime(locale, invitation.expiraEn)}</TableCell>
                        <TableCell>
                          <Chip
                            size="small"
                            color={invitationEstadoColor(kind)}
                            label={labelKey ? ta(labelKey) : invitation.estado}
                          />
                        </TableCell>
                        <TableCell align="right">
                          <Button
                            size="small"
                            color="error"
                            variant="outlined"
                            onClick={() => openCancelInvitation(invitation)}
                            disabled={!canEditUsers || kind !== 'pending'}
                          >
                            {ta('cancelInvitation')}
                          </Button>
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
                    <SortableTableCell {...userSortProps('email')}>{tf('email')}</SortableTableCell>
                    <SortableTableCell {...userSortProps('name')}>{tf('name')}</SortableTableCell>
                    <SortableTableCell {...userSortProps('estado')}>{tf('status')}</SortableTableCell>
                    <SortableTableCell {...userSortProps('creadoEn')}>{tf('createdAt')}</SortableTableCell>
                    <SortableTableCell {...userSortProps('ultimoLoginEn')}>{tf('lastLogin')}</SortableTableCell>
                    <SortableTableCell {...userSortProps('acceso')}>{ta('accessColumn')}</SortableTableCell>
                    <TableCell align="right">{tf('actions')}</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {sortedUsers.map((u) => {
                    const isBusy = busyId === u.usuarioId;
                    const pending = isUserPendingActivation(u.estado);
                    const isDeleted = u.estado === 4;
                    const adjustmentsCount = u.ajustesCount ?? 0;

                    return (
                      <TableRow key={u.usuarioId} hover>
                        <TableCell>{u.email}</TableCell>
                        <TableCell>{u.name}</TableCell>
                        <TableCell>
                          <Chip
                            size="small"
                            color={estadoColor(u.estado)}
                            label={estadoLabelByValue[u.estado] ?? String(u.estado)}
                          />
                        </TableCell>
                        <TableCell>{formatDateTime(locale, u.creadoEn)}</TableCell>
                        <TableCell>{formatDateTime(locale, u.ultimoLoginEn)}</TableCell>
                        <TableCell>
                          <Stack direction="row" spacing={0.5} useFlexGap flexWrap="wrap" alignItems="center">
                            {(u.roles ?? []).length > 0 ? (
                              u.roles.map((r) => (
                                <Chip key={r} label={r} size="small" variant="outlined" />
                              ))
                            ) : (
                              <Typography variant="body2" color="text.secondary">
                                —
                              </Typography>
                            )}
                            {adjustmentsCount > 0 ? (
                              <Chip
                                size="small"
                                color="warning"
                                label={ta('adjustmentsBadge', { count: adjustmentsCount })}
                              />
                            ) : null}
                          </Stack>
                        </TableCell>
                        <TableCell align="right">
                          <Stack
                            direction="row"
                            spacing={1}
                            justifyContent="flex-end"
                            flexWrap="wrap"
                            useFlexGap
                          >
                            {pending ? (
                              <Button
                                size="small"
                                variant="outlined"
                                onClick={() => void openWizard('activate', u)}
                                disabled={isBusy || !canEditUsers}
                              >
                                {ta('activateWithAccess')}
                              </Button>
                            ) : (
                              <Button
                                size="small"
                                variant="outlined"
                                onClick={() => void openWizard('edit', u)}
                                disabled={isBusy || isDeleted || !canEditUsers}
                              >
                                {ta('editAccess')}
                              </Button>
                            )}

                            {u.estado === 2 ? (
                              <Button
                                size="small"
                                color="warning"
                                variant="contained"
                                onClick={() => void onDeactivate(u)}
                                disabled={isBusy || !canEditUsers}
                              >
                                {ta('deactivate')}
                              </Button>
                            ) : !pending ? (
                              <Button
                                size="small"
                                color="success"
                                variant="contained"
                                onClick={() => void onActivate(u)}
                                disabled={isBusy || isDeleted || !canEditUsers}
                              >
                                {ta('activate')}
                              </Button>
                            ) : null}

                            <Button
                              size="small"
                              color="error"
                              variant="outlined"
                              onClick={() => openDeleteDialog(u)}
                              disabled={isBusy || !canDeleteUsers}
                            >
                              {tc('delete')}
                            </Button>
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

      <Dialog
        open={cancelInvitationOpen}
        onClose={closeCancelInvitation}
        fullWidth
        maxWidth="xs"
      >
        <DialogTitle>{ta('confirmCancelInvitationTitle')}</DialogTitle>
        <DialogContent dividers>
          <Stack spacing={2} sx={{ pt: 1 }}>
            {cancelInvitationError ? (
              <Alert severity="error">{cancelInvitationError}</Alert>
            ) : null}
            <Typography variant="body2">
              {cancelInvitationTarget
                ? ta('confirmCancelInvitationBody', {
                    email: cancelInvitationTarget.email,
                  })
                : null}
            </Typography>
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={closeCancelInvitation} disabled={cancellingInvitation}>
            {tc('cancel')}
          </Button>
          <Button
            onClick={() => void confirmCancelInvitation()}
            variant="contained"
            color="error"
            disabled={
              cancellingInvitation || !cancelInvitationTarget || !canEditUsers
            }
          >
            {ta('cancelInvitation')}
          </Button>
        </DialogActions>
      </Dialog>

      <Dialog open={deleteOpen} onClose={closeDeleteDialog} fullWidth maxWidth="xs">
        <DialogTitle>{ta('confirmDeleteUserTitle')}</DialogTitle>
        <DialogContent dividers>
          <Stack spacing={2} sx={{ pt: 1 }}>
            {deleteError ? <Alert severity="error">{deleteError}</Alert> : null}
            <Typography variant="body2">
              {deleteTarget
                ? ta('confirmDeleteUserBody', { email: deleteTarget.email })
                : null}
            </Typography>
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={closeDeleteDialog} disabled={busyId !== null}>
            {tc('cancel')}
          </Button>
          <Button
            onClick={() => void onConfirmDelete()}
            variant="contained"
            color="error"
            disabled={busyId !== null || !deleteTarget || !canDeleteUsers}
          >
            {tc('delete')}
          </Button>
        </DialogActions>
      </Dialog>

      <UserAccessWizard
        open={wizard !== null}
        mode={wizard?.mode ?? 'edit'}
        user={wizard?.user ?? null}
        options={accessOptions}
        optionsLoading={accessOptionsLoading}
        optionsError={accessOptionsError}
        onClose={() => setWizard(null)}
        onSaved={handleWizardSaved}
      />
    </Stack>
  );
}
