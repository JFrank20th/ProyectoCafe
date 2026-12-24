'use client';

import { useEffect, useMemo, useState } from 'react';

import Link from 'next/link';

import { ResponsiveTable } from '@/components/ui/responsive-table';
import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { useAuth } from '@/lib/auth/AuthProvider';
import { apiFetch, invalidateApiCache } from '@/lib/api/client';
import {
  emptyAccessReview,
  formatReviewActor,
  groupNewPermissionsByModule,
  normalizeAccessReview,
  type AccessReviewResponse,
} from '@/lib/admin/access-review';
import {
  getPermissionActionLabelKey,
  getPermissionModuleLabelKey,
} from '@/lib/admin/roles';
import {
  estadoColor,
  formatDateTime,
  type UsuarioEstado,
} from '@/lib/admin/users';

import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Chip from '@mui/material/Chip';
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Typography from '@mui/material/Typography';

type UserStateLabels = Record<UsuarioEstado, string>;

export default function RevisionAccesosPage() {
  const nav = useTranslations('navigation');
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const tp = useTranslations('pages');
  const ta = useTranslations('admin');
  const locale = useLocale();

  const { has } = useAuth();
  const canViewReview = has('Administracion.Usuarios', 'Ver');
  const canReviewCatalog = has('Administracion.Permisos', 'Editar');

  const [review, setReview] = useState<AccessReviewResponse>(emptyAccessReview);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const [reviewing, setReviewing] = useState(false);

  const estadoLabelByValue = useMemo<UserStateLabels>(
    () => ({
      0: ta('userStatePendingActivation'),
      1: ta('userStatePendingActivation'),
      2: ta('userStateActive'),
      3: ta('userStateInactive'),
      4: ta('userStateDeleted'),
    }),
    [ta],
  );

  const sortedNewPermissions = useMemo(
    () =>
      groupNewPermissionsByModule(review.permisosNuevos).flatMap((group) => group.permisos),
    [review.permisosNuevos],
  );

  const { sortedRows: sortedPermissionRows, sortProps: permissionSortProps } =
    useTableSort(sortedNewPermissions, {
      modulo: (permission) => permission.modulo,
      accion: (permission) => permission.accion,
      detectadoEn: (permission) => permission.detectadoEn,
    });

  const { sortedRows: sortedUsersWithoutRole, sortProps: userWithoutRoleSortProps } =
    useTableSort(review.usuariosSinRol, {
      email: (user) => user.email,
      name: (user) => user.name,
      estado: (user) => user.estado,
    });

  const { sortedRows: sortedRolesWithoutUsers, sortProps: roleWithoutUsersSortProps } =
    useTableSort(review.rolesSinUsuarios, {
      nombre: (role) => role.nombre,
      esPredefinido: (role) => role.esPredefinido,
    });

  const { sortedRows: sortedChanges, sortProps: changeSortProps } = useTableSort(
    review.cambiosRecientes,
    {
      fecha: (change) => change.creadoEn,
      actor: (change) => formatReviewActor(change),
      accion: (change) => change.accion,
      entidad: (change) =>
        change.entidadId ? `${change.entidad} #${change.entidadId}` : change.entidad,
      resumen: (change) => change.resumen,
    },
  );

  async function loadReview(forceReload = false) {
    if (!canViewReview) return;

    setLoading(true);
    setError(null);
    try {
      const data = await apiFetch<AccessReviewResponse>('/api/v1/admin/access/review', {
        cache: forceReload ? 'reload' : undefined,
      });
      setReview(normalizeAccessReview(data));
    } catch (e) {
      setError(e instanceof Error ? e.message : tp('errorLoadingAccessReview'));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadReview();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [canViewReview]);

  async function onMarkReviewed() {
    if (!canReviewCatalog || reviewing) return;

    setReviewing(true);
    setActionError(null);
    setSuccessMessage(null);
    try {
      const result = await apiFetch<{ actualizados: number }>(
        '/api/v1/admin/permissions/catalog/review',
        { method: 'POST' },
      );
      setSuccessMessage(ta('reviewMarkedReviewed', { count: result.actualizados }));
      invalidateApiCache();
      await loadReview(true);
    } catch (e) {
      setActionError(e instanceof Error ? e.message : tp('errorReviewingCatalog'));
    } finally {
      setReviewing(false);
    }
  }

  if (!canViewReview) {
    return (
      <Stack spacing={1}>
        <Typography variant="h4">{nav('revisionAccesos')}</Typography>
        <Typography variant="body2" color="text.secondary">
          {tp('noPermission')}
        </Typography>
      </Stack>
    );
  }

  const summaryCards = [
    { label: ta('reviewActiveUsers'), value: review.resumen.usuariosActivos },
    { label: ta('reviewActiveRoles'), value: review.resumen.rolesActivos },
    { label: ta('reviewUsersWithoutRole'), value: review.resumen.usuariosSinRolActivo },
    { label: ta('reviewRolesWithoutUsers'), value: review.resumen.rolesSinUsuariosActivos },
    { label: ta('reviewUsersWithAdjustments'), value: review.resumen.usuariosConAjustes },
    { label: ta('reviewPredefinedRoles'), value: review.resumen.rolesPredefinidos },
  ];

  return (
    <Stack spacing={2}>
      <Stack direction="row" alignItems="center" justifyContent="space-between" spacing={2}>
        <Typography variant="h4">{nav('revisionAccesos')}</Typography>
        <Stack direction="row" spacing={1} flexWrap="wrap" useFlexGap>
          <Button component={Link} href="/administracion/usuarios" variant="outlined">
            {nav('usuarios')}
          </Button>
          <Button
            variant="outlined"
            onClick={() => {
              invalidateApiCache();
              void loadReview(true);
            }}
            disabled={loading}
          >
            {tc('refresh')}
          </Button>
        </Stack>
      </Stack>

      {error ? <Alert severity="error">{error}</Alert> : null}
      {actionError ? <Alert severity="error">{actionError}</Alert> : null}
      {successMessage ? <Alert severity="success">{successMessage}</Alert> : null}

      {loading ? (
        <Typography variant="body2" color="text.secondary">
          {tc('loading')}
        </Typography>
      ) : (
        <>
          <Card variant="outlined">
            <CardHeader title={ta('reviewSummaryTitle')} />
            <CardContent sx={{ pt: 0 }}>
              <Box
                sx={{
                  display: 'grid',
                  gridTemplateColumns: {
                    xs: 'repeat(2, minmax(0, 1fr))',
                    md: 'repeat(3, minmax(0, 1fr))',
                    lg: 'repeat(6, minmax(0, 1fr))',
                  },
                  gap: 1.5,
                }}
              >
                {summaryCards.map((card) => (
                  <Box
                    key={card.label}
                    sx={{
                      border: 1,
                      borderColor: 'divider',
                      borderRadius: 1,
                      p: 1.5,
                    }}
                  >
                    <Typography variant="h5" sx={{ fontWeight: 700 }}>
                      {card.value}
                    </Typography>
                    <Typography variant="body2" color="text.secondary">
                      {card.label}
                    </Typography>
                  </Box>
                ))}
              </Box>
            </CardContent>
          </Card>

          <Card variant="outlined">
            <CardHeader title={ta('reviewNewPermissionsTitle')} />
            <CardContent sx={{ pt: 0 }}>
              {sortedNewPermissions.length === 0 ? (
                <Typography variant="body2" color="text.secondary">
                  {ta('reviewNewPermissionsEmpty')}
                </Typography>
              ) : (
                <Stack spacing={1.5}>
                  <Alert
                    severity="warning"
                    action={
                      canReviewCatalog ? (
                        <Button
                          color="inherit"
                          size="small"
                          variant="outlined"
                          onClick={() => void onMarkReviewed()}
                          disabled={reviewing}
                        >
                          {ta('reviewMarkReviewed')}
                        </Button>
                      ) : undefined
                    }
                  >
                    {ta('reviewNewPermissionsAlert', {
                      count: sortedNewPermissions.length,
                    })}
                  </Alert>
                  <ResponsiveTable summaryColumns={[0, 1]}>
                    <Table size="small">
                      <TableHead>
                        <TableRow>
                          <SortableTableCell {...permissionSortProps('modulo')}>{ta('moduleColumn')}</SortableTableCell>
                          <SortableTableCell {...permissionSortProps('accion')}>{ta('reviewPermissionColumn')}</SortableTableCell>
                          <SortableTableCell {...permissionSortProps('detectadoEn')}>{ta('reviewDetectedAtColumn')}</SortableTableCell>
                        </TableRow>
                      </TableHead>
                      <TableBody>
                        {sortedPermissionRows.map((permission) => (
                          <TableRow
                            key={`${permission.modulo}:${permission.accion}`}
                            hover
                          >
                            <TableCell>
                              {formatPermissionLabel(
                                ta,
                                getPermissionModuleLabelKey(permission.modulo),
                                permission.modulo,
                              )}
                            </TableCell>
                            <TableCell>
                              {formatPermissionLabel(
                                ta,
                                getPermissionActionLabelKey(permission.accion),
                                permission.accion,
                              )}
                            </TableCell>
                            <TableCell>
                              {formatDateTime(locale, permission.detectadoEn)}
                            </TableCell>
                          </TableRow>
                        ))}
                      </TableBody>
                    </Table>
                  </ResponsiveTable>
                </Stack>
              )}
            </CardContent>
          </Card>

          <Box
            sx={{
              display: 'grid',
              gridTemplateColumns: { xs: '1fr', lg: 'repeat(2, minmax(0, 1fr))' },
              gap: 2,
            }}
          >
            <Card variant="outlined">
              <CardHeader title={ta('reviewUsersWithoutRoleTitle')} />
              <CardContent sx={{ pt: 0 }}>
                {review.usuariosSinRol.length === 0 ? (
                  <Typography variant="body2" color="text.secondary">
                    {ta('reviewUsersWithoutRoleEmpty')}
                  </Typography>
                ) : (
                  <ResponsiveTable summaryColumns={[0, 2]}>
                    <Table size="small">
                      <TableHead>
                        <TableRow>
                          <SortableTableCell {...userWithoutRoleSortProps('email')}>{tf('email')}</SortableTableCell>
                          <SortableTableCell {...userWithoutRoleSortProps('name')}>{tf('name')}</SortableTableCell>
                          <SortableTableCell {...userWithoutRoleSortProps('estado')}>{tf('status')}</SortableTableCell>
                        </TableRow>
                      </TableHead>
                      <TableBody>
                        {sortedUsersWithoutRole.map((user) => (
                          <TableRow key={user.usuarioId} hover>
                            <TableCell>{user.email}</TableCell>
                            <TableCell>{user.name}</TableCell>
                            <TableCell>
                              <Chip
                                size="small"
                                color={estadoColor(user.estado)}
                                label={
                                  estadoLabelByValue[user.estado] ?? String(user.estado)
                                }
                              />
                            </TableCell>
                          </TableRow>
                        ))}
                      </TableBody>
                    </Table>
                  </ResponsiveTable>
                )}
              </CardContent>
            </Card>

            <Card variant="outlined">
              <CardHeader title={ta('reviewRolesWithoutUsersTitle')} />
              <CardContent sx={{ pt: 0 }}>
                {review.rolesSinUsuarios.length === 0 ? (
                  <Typography variant="body2" color="text.secondary">
                    {ta('reviewRolesWithoutUsersEmpty')}
                  </Typography>
                ) : (
                  <ResponsiveTable summaryColumns={[0]}>
                    <Table size="small">
                      <TableHead>
                        <TableRow>
                          <SortableTableCell {...roleWithoutUsersSortProps('nombre')}>{tf('name')}</SortableTableCell>
                          <SortableTableCell {...roleWithoutUsersSortProps('esPredefinido')}>{ta('reviewPredefinedColumn')}</SortableTableCell>
                        </TableRow>
                      </TableHead>
                      <TableBody>
                        {sortedRolesWithoutUsers.map((role) => (
                          <TableRow key={role.rolId} hover>
                            <TableCell>{role.nombre}</TableCell>
                            <TableCell>
                              {role.esPredefinido ? (
                                <Chip
                                  size="small"
                                  variant="outlined"
                                  label={ta('roleBaseChip')}
                                />
                              ) : (
                                <Typography variant="body2" color="text.secondary">
                                  —
                                </Typography>
                              )}
                            </TableCell>
                          </TableRow>
                        ))}
                      </TableBody>
                    </Table>
                  </ResponsiveTable>
                )}
              </CardContent>
            </Card>
          </Box>

          <Card variant="outlined">
            <CardHeader title={ta('reviewRecentChangesTitle')} />
            <CardContent sx={{ pt: 0 }}>
              {review.cambiosRecientes.length === 0 ? (
                <Typography variant="body2" color="text.secondary">
                  {ta('reviewRecentChangesEmpty')}
                </Typography>
              ) : (
                <ResponsiveTable summaryColumns={[0, 2]}>
                  <Table size="small">
                    <TableHead>
                      <TableRow>
                        <SortableTableCell {...changeSortProps('fecha')}>{ta('reviewDateColumn')}</SortableTableCell>
                        <SortableTableCell {...changeSortProps('actor')}>{ta('reviewActorColumn')}</SortableTableCell>
                        <SortableTableCell {...changeSortProps('accion')}>{ta('reviewActionColumn')}</SortableTableCell>
                        <SortableTableCell {...changeSortProps('entidad')}>{ta('reviewEntityColumn')}</SortableTableCell>
                        <SortableTableCell {...changeSortProps('resumen')}>{ta('reviewSummaryColumn')}</SortableTableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {sortedChanges.map((change, index) => (
                        <TableRow key={`${change.creadoEn}-${index}`} hover>
                          <TableCell>{formatDateTime(locale, change.creadoEn)}</TableCell>
                          <TableCell>
                            {formatReviewActor(change) ?? ta('reviewActorSystem')}
                          </TableCell>
                          <TableCell>
                            <Chip size="small" variant="outlined" label={change.accion} />
                          </TableCell>
                          <TableCell>
                            {change.entidadId
                              ? `${change.entidad} #${change.entidadId}`
                              : change.entidad}
                          </TableCell>
                          <TableCell>{change.resumen}</TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </ResponsiveTable>
              )}
            </CardContent>
          </Card>
        </>
      )}
    </Stack>
  );
}

function formatPermissionLabel(
  translate: (key: string) => string,
  labelKey: string | undefined,
  fallback: string,
): string {
  if (!labelKey) return fallback;
  const translated = translate(labelKey);
  return translated && translated !== labelKey ? translated : fallback;
}
