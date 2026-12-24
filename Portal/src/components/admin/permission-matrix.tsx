'use client';

import { useMemo, useState, type ReactNode } from 'react';

import { ResponsiveTable } from '@/components/ui/responsive-table';
import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useTranslations } from '@/hooks/useTranslations';
import {
  applyPermissionPreset,
  availablePermissionPresets,
  countSelectedByArea,
  countSelectedPermissions,
  filterCatalogBySearch,
  getPermissionActionLabelKey,
  getPermissionModuleLabelKey,
  getPermissionPreset,
  groupPermissionsByArea,
  normalizePermissionKey,
  orderPermissionActions,
  PERMISSION_AREA_LABEL_KEYS,
  PERMISSION_PRESET_LABEL_KEYS,
  PERMISSION_PRESET_ORDER,
  setPermissionsForModules,
  togglePermission,
  type PermissionCatalogItem,
  type PermissionCellState,
  type PermissionPreset,
  type PermissionSelection,
} from '@/lib/admin/roles';

import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Checkbox from '@mui/material/Checkbox';
import Chip from '@mui/material/Chip';
import FormControlLabel from '@mui/material/FormControlLabel';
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

const BASE_ACTIONS = ['Ver', 'Crear', 'Editar', 'Eliminar'] as const;

const CELL_STATE_LABEL_KEYS: Record<PermissionCellState, string> = {
  inherited: 'cellInherited',
  granted: 'cellGranted',
  revoked: 'cellRevoked',
};

const CELL_STATE_COLORS: Record<PermissionCellState, 'default' | 'success' | 'error'> = {
  inherited: 'default',
  granted: 'success',
  revoked: 'error',
};

export type PermissionMatrixProps = {
  catalog: readonly PermissionCatalogItem[];
  selected: PermissionSelection;
  onChange: (next: PermissionSelection) => void;
  readOnly?: boolean;
  /** Optional per-cell state used by individual permission adjustments. */
  cellStates?: Partial<Record<string, PermissionCellState>>;
  getCellState?: (modulo: string, accion: string) => PermissionCellState | undefined;
};

export function PermissionMatrix({
  catalog,
  selected,
  onChange,
  readOnly = false,
  cellStates,
  getCellState,
}: PermissionMatrixProps) {
  const ta = useTranslations('admin');
  const [search, setSearch] = useState('');

  const moduleLabel = (modulo: string) => {
    const key = getPermissionModuleLabelKey(modulo);
    if (!key) return modulo;
    const translated = ta(key);
    return translated === `admin.${key}` ? modulo : translated;
  };

  const actionLabel = (accion: string) => {
    const key = getPermissionActionLabelKey(accion);
    if (!key) return accion;
    const translated = ta(key);
    return translated === `admin.${key}` ? accion : translated;
  };

  const areaLabel = (area: keyof typeof PERMISSION_AREA_LABEL_KEYS) => {
    const key = PERMISSION_AREA_LABEL_KEYS[area];
    const translated = ta(key);
    return translated === `admin.${key}` ? area : translated;
  };

  const filteredCatalog = useMemo(
    () => filterCatalogBySearch(catalog, search, moduleLabel),
    // eslint-disable-next-line react-hooks/exhaustive-deps
    [catalog, search, ta],
  );

  const groups = useMemo(() => groupPermissionsByArea(filteredCatalog), [filteredCatalog]);

  const areaCounts = useMemo(
    () => countSelectedByArea(catalog, selected),
    [catalog, selected],
  );

  const totalCount = useMemo(
    () => countSelectedPermissions(catalog, selected),
    [catalog, selected],
  );

  const visibleModules = useMemo(
    () => groups.flatMap((group) => group.modules),
    [groups],
  );

  const countByArea = useMemo(
    () => new Map(areaCounts.map((item) => [item.area, item])),
    [areaCounts],
  );

  function handlePresetChange(item: PermissionCatalogItem, event: SelectChangeEvent) {
    if (readOnly) return;
    const preset = event.target.value as PermissionPreset;
    onChange(applyPermissionPreset(selected, item.modulo, item.acciones, preset));
  }

  function handleToggle(item: PermissionCatalogItem, accion: string) {
    if (readOnly) return;
    onChange(togglePermission(selected, item.modulo, accion, item.acciones));
  }

  function handleSelectVisible(enabled: boolean) {
    if (readOnly) return;
    onChange(setPermissionsForModules(selected, visibleModules, enabled));
  }

  function renderCellState(key: string, modulo: string, accion: string) {
    const state = cellStates?.[key] ?? getCellState?.(modulo, accion);
    if (!state) return null;

    return (
      <Chip
        size="small"
        variant="outlined"
        color={CELL_STATE_COLORS[state]}
        label={ta(CELL_STATE_LABEL_KEYS[state])}
      />
    );
  }

  function renderActionControl(item: PermissionCatalogItem, accion: string, withLabel: boolean) {
    const key = normalizePermissionKey(item.modulo, accion);
    const checked = Boolean(selected[key]);
    const label = actionLabel(accion);
    const stateChip = renderCellState(key, item.modulo, accion);

    const checkbox = (
      <Checkbox
        size="small"
        checked={checked}
        disabled={readOnly}
        onChange={() => handleToggle(item, accion)}
        inputProps={{ 'aria-label': `${moduleLabel(item.modulo)}: ${label}` }}
      />
    );

    if (!withLabel) {
      return (
        <Stack direction="column" spacing={0.5} alignItems="center">
          {checkbox}
          {stateChip}
        </Stack>
      );
    }

    return (
      <FormControlLabel
        sx={{ m: 0, mr: 1 }}
        control={checkbox}
        label={
          <Stack direction="row" spacing={0.5} alignItems="center">
            <span>{label}</span>
            {stateChip}
          </Stack>
        }
      />
    );
  }

  return (
    <Stack spacing={2}>
      <Stack
        direction={{ xs: 'column', md: 'row' }}
        spacing={1}
        alignItems={{ xs: 'stretch', md: 'center' }}
        justifyContent="space-between"
      >
        <TextField
          size="small"
          label={ta('searchModules')}
          value={search}
          onChange={(event) => setSearch(event.target.value)}
          sx={{ minWidth: 240, flex: 1 }}
        />
        <Stack direction="row" spacing={1} flexWrap="wrap" useFlexGap>
          <Button
            size="small"
            variant="outlined"
            onClick={() => handleSelectVisible(true)}
            disabled={readOnly || visibleModules.length === 0}
          >
            {ta('selectAllVisible')}
          </Button>
          <Button
            size="small"
            variant="outlined"
            onClick={() => handleSelectVisible(false)}
            disabled={readOnly || visibleModules.length === 0}
          >
            {ta('clearAllVisible')}
          </Button>
        </Stack>
      </Stack>

      <Stack direction="row" spacing={1} flexWrap="wrap" useFlexGap alignItems="center">
        <Typography variant="body2" color="text.secondary">
          {ta('permissionsMatrixTotal', {
            selected: totalCount.selected,
            total: totalCount.total,
          })}
        </Typography>
        {areaCounts.map((item) => (
          <Chip
            key={item.area}
            size="small"
            variant="outlined"
            label={`${areaLabel(item.area)}: ${ta('areaPermissionsCount', {
              selected: item.selected,
              total: item.total,
            })}`}
          />
        ))}
      </Stack>

      {groups.length === 0 ? (
        <Alert severity="info">{ta('noModulesFound')}</Alert>
      ) : (
        <Stack spacing={2}>
          {groups.map((group) => (
            <PermissionAreaTable
              key={group.area}
              group={group}
              areaLabel={areaLabel(group.area)}
              areaCount={countByArea.get(group.area)}
              ta={ta}
              moduleLabel={moduleLabel}
              actionLabel={actionLabel}
              selected={selected}
              readOnly={readOnly}
              onPresetChange={handlePresetChange}
              renderActionControl={renderActionControl}
            />
          ))}
        </Stack>
      )}
    </Stack>
  );
}

const BASE_ACTION_SORT_KEYS = ['ver', 'crear', 'editar', 'eliminar'] as const;

type PermissionAreaTableProps = {
  group: ReturnType<typeof groupPermissionsByArea>[number];
  areaLabel: string;
  areaCount?: { selected: number; total: number };
  ta: (key: string, params?: Record<string, string | number>) => string;
  moduleLabel: (modulo: string) => string;
  actionLabel: (accion: string) => string;
  selected: PermissionSelection;
  readOnly: boolean;
  onPresetChange: (item: PermissionCatalogItem, event: SelectChangeEvent) => void;
  renderActionControl: (item: PermissionCatalogItem, accion: string, withLabel: boolean) => ReactNode;
};

function PermissionAreaTable({
  group,
  areaLabel,
  areaCount,
  ta,
  moduleLabel,
  actionLabel,
  selected,
  readOnly,
  onPresetChange,
  renderActionControl,
}: PermissionAreaTableProps) {
  const { sortedRows: sortedModules, sortProps } = useTableSort(group.modules, {
    module: (item) => moduleLabel(item.modulo),
    preset: (item) =>
      getPermissionPreset(selected, item.modulo, orderPermissionActions(item.acciones)) ??
      '',
    ver: (item) => Boolean(selected[normalizePermissionKey(item.modulo, 'Ver')]),
    crear: (item) => Boolean(selected[normalizePermissionKey(item.modulo, 'Crear')]),
    editar: (item) => Boolean(selected[normalizePermissionKey(item.modulo, 'Editar')]),
    eliminar: (item) => Boolean(selected[normalizePermissionKey(item.modulo, 'Eliminar')]),
    otras: (item) =>
      orderPermissionActions(item.acciones).filter(
        (accion) =>
          !BASE_ACTIONS.some((base) => base.toLowerCase() === accion.toLowerCase()) &&
          Boolean(selected[normalizePermissionKey(item.modulo, accion)]),
      ).length,
  });

  return (
    <Card variant="outlined">
      <CardHeader
        title={
          <Stack direction="row" spacing={1} alignItems="center">
            <Typography variant="subtitle1" component="span">
              {areaLabel}
            </Typography>
            {areaCount ? (
              <Chip
                size="small"
                label={ta('areaPermissionsCount', {
                  selected: areaCount.selected,
                  total: areaCount.total,
                })}
              />
            ) : null}
          </Stack>
        }
        sx={{ pb: 0 }}
      />
      <CardContent sx={{ pt: 1 }}>
        <ResponsiveTable summaryColumns={[0]}>
          <Table size="small">
            <TableHead>
              <TableRow>
                <SortableTableCell {...sortProps('module')}>{ta('moduleColumn')}</SortableTableCell>
                <SortableTableCell {...sortProps('preset')}>{ta('presetLabel')}</SortableTableCell>
                {BASE_ACTIONS.map((action, index) => (
                  <SortableTableCell key={action} align="center" {...sortProps(BASE_ACTION_SORT_KEYS[index])}>
                    {actionLabel(action)}
                  </SortableTableCell>
                ))}
                <SortableTableCell align="center" {...sortProps('otras')}>{ta('actionOtras')}</SortableTableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {sortedModules.map((item) => {
                const orderedActions = orderPermissionActions(item.acciones);
                const currentPreset = getPermissionPreset(
                  selected,
                  item.modulo,
                  orderedActions,
                );
                const availablePresets = availablePermissionPresets(orderedActions);
                const otherActions = orderedActions.filter(
                  (accion) =>
                    !BASE_ACTIONS.some(
                      (base) => base.toLowerCase() === accion.toLowerCase(),
                    ),
                );
                const friendlyLabel = moduleLabel(item.modulo);

                return (
                  <TableRow key={item.modulo} hover>
                    <TableCell>
                      <Typography variant="body2" fontWeight={500}>
                        {friendlyLabel}
                      </Typography>
                      {friendlyLabel !== item.modulo ? (
                        <Typography variant="caption" color="text.secondary">
                          {item.modulo}
                        </Typography>
                      ) : null}
                    </TableCell>
                    <TableCell>
                      <Select
                        size="small"
                        value={currentPreset ?? 'custom'}
                        onChange={(event) => onPresetChange(item, event)}
                        disabled={readOnly}
                        sx={{ minWidth: 132 }}
                        inputProps={{
                          'aria-label': `${ta('presetLabel')} ${friendlyLabel}`,
                        }}
                      >
                        {currentPreset === null ? (
                          <MenuItem value="custom" disabled>
                            {ta('presetCustom')}
                          </MenuItem>
                        ) : null}
                        {PERMISSION_PRESET_ORDER.map((preset) => (
                          <MenuItem
                            key={preset}
                            value={preset}
                            disabled={!availablePresets.includes(preset)}
                          >
                            {ta(PERMISSION_PRESET_LABEL_KEYS[preset])}
                          </MenuItem>
                        ))}
                      </Select>
                    </TableCell>
                    {BASE_ACTIONS.map((baseAction) => {
                      const action = orderedActions.find(
                        (accion) => accion.toLowerCase() === baseAction.toLowerCase(),
                      );

                      return (
                        <TableCell key={baseAction} align="center">
                          {action ? (
                            renderActionControl(item, action, false)
                          ) : (
                            <Typography variant="body2" color="text.disabled">
                              -
                            </Typography>
                          )}
                        </TableCell>
                      );
                    })}
                    <TableCell align="center">
                      {otherActions.length === 0 ? (
                        <Typography variant="body2" color="text.disabled">
                          -
                        </Typography>
                      ) : (
                        <Box
                          sx={{
                            display: 'flex',
                            flexWrap: 'wrap',
                            justifyContent: 'center',
                            gap: 0.5,
                          }}
                        >
                          {otherActions.map((action) =>
                            renderActionControl(item, action, true),
                          )}
                        </Box>
                      )}
                    </TableCell>
                  </TableRow>
                );
              })}
            </TableBody>
          </Table>
        </ResponsiveTable>
      </CardContent>
    </Card>
  );
}

export default PermissionMatrix;
