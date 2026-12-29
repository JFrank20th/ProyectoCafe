'use client';

import { useTranslations } from '@/hooks/useTranslations';

import Autocomplete from '@mui/material/Autocomplete';
import Box from '@mui/material/Box';
import Checkbox from '@mui/material/Checkbox';
import FormControl from '@mui/material/FormControl';
import InputLabel from '@mui/material/InputLabel';
import ListItemText from '@mui/material/ListItemText';
import MenuItem from '@mui/material/MenuItem';
import Select, { type SelectChangeEvent } from '@mui/material/Select';
import TextField from '@mui/material/TextField';
import type { SxProps, Theme } from '@mui/material/styles';

export type FilterOption = {
  value: string;
  label: string;
};

type BaseMultipleFilterProps = {
  id: string;
  label: string;
  options: readonly FilterOption[];
  value: readonly string[];
  onChange: (next: string[]) => void;
  disabled?: boolean;
  sx?: SxProps<Theme>;
};

type MultiSelectFilterProps = BaseMultipleFilterProps & {
  emptyLabel: string;
};

const ALL_OPTION_VALUE = '__all__';

const summarySx = {
  display: 'block',
  minWidth: 0,
  overflow: 'hidden',
  textOverflow: 'ellipsis',
  whiteSpace: 'nowrap',
} as const;

function normalizeSearchText(value: string) {
  return value
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .toLocaleLowerCase()
    .trim();
}

/**
 * Select múltiple con checkboxes para filtros categóricos, con el mismo
 * patrón visual y de interacción que los filtros de Inventario disponible.
 * La lista vacía representa "Todos" y se muestra el resumen de los valores
 * seleccionados.
 */
export function MultiSelectFilter({
  id,
  label,
  options,
  value,
  onChange,
  emptyLabel,
  disabled = false,
  sx,
}: MultiSelectFilterProps) {
  const ts = useTranslations('sales');
  const labelId = `${id}-label`;
  const labelsByValue = new Map(options.map((option) => [option.value, option.label]));
  const selectedLabels = value.map((selected) => labelsByValue.get(selected) ?? selected);

  function renderSummary() {
    if (selectedLabels.length === 0) {
      return <Box component="span" sx={summarySx}>{emptyLabel}</Box>;
    }

    if (selectedLabels.length === 1) {
      return <Box component="span" sx={summarySx}>{selectedLabels[0]}</Box>;
    }

    const extra = selectedLabels.length - 1;
    return (
      <Box component="span" sx={summarySx}>
        {`${selectedLabels[0]} ${ts('filterMoreSelected', { count: extra })}`}
      </Box>
    );
  }

  function handleChange(event: SelectChangeEvent<string[]>) {
    const rawValues = event.target.value;
    const values = Array.isArray(rawValues) ? rawValues : [rawValues];
    if (values.some((selected) => String(selected) === ALL_OPTION_VALUE)) {
      onChange([]);
      return;
    }
    onChange(values.map((selected) => String(selected)));
  }

  return (
    <FormControl fullWidth size="small" disabled={disabled} sx={sx}>
      <InputLabel id={labelId}>{label}</InputLabel>
      <Select<string[]>
        id={id}
        labelId={labelId}
        label={label}
        multiple
        value={[...value]}
        renderValue={renderSummary}
        onChange={handleChange}
        MenuProps={{ PaperProps: { sx: { maxHeight: 320 } } }}
        sx={{ '& .MuiSelect-select': { overflow: 'hidden' } }}
      >
        <MenuItem value={ALL_OPTION_VALUE}>
          <Checkbox
            size="small"
            checked={value.length === 0}
            sx={{ mr: 1, p: 0.5 }}
          />
          {emptyLabel}
        </MenuItem>
        {options.map((option) => (
          <MenuItem key={option.value} value={option.value}>
            <Checkbox
              checked={value.includes(option.value)}
              size="small"
              inputProps={{ 'aria-label': option.label }}
              sx={{ mr: 1, p: 0.5 }}
            />
            {option.label}
          </MenuItem>
        ))}
      </Select>
    </FormControl>
  );
}

/**
 * Autocomplete múltiple con búsqueda y checkboxes. Mantiene la misma estética
 * de campo y el resumen compacto de opciones seleccionadas que los selects de
 * Inventario disponible.
 */
export function MultiAutocompleteFilter({
  id,
  label,
  options,
  value,
  onChange,
  disabled = false,
  sx,
}: BaseMultipleFilterProps) {
  const ts = useTranslations('sales');
  const selectedOptions = value.map(
    (selected) =>
      options.find((option) => option.value === selected) ?? {
        value: selected,
        label: selected,
      },
  );

  return (
    <Autocomplete
      id={id}
      multiple
      fullWidth
      disableCloseOnSelect
      disabled={disabled}
      options={[...options]}
      value={selectedOptions}
      onChange={(_, selected) => onChange(selected.map((option) => option.value))}
      getOptionLabel={(option) => option.label}
      isOptionEqualToValue={(option, selected) => option.value === selected.value}
      filterOptions={(available, state) => {
        const query = normalizeSearchText(state.inputValue);
        if (!query) return available;
        return available.filter((option) =>
          normalizeSearchText(option.label).includes(query),
        );
      }}
      noOptionsText={ts('filterNoOptions')}
      getOptionKey={(option) => option.value}
      renderTags={(selected) => {
        if (selected.length === 0) return null;

        const firstLabel = selected[0].label;
        const extra = selected.length - 1;
        const text =
          extra > 0 ? `${firstLabel} ${ts('filterMoreSelected', { count: extra })}` : firstLabel;

        return (
          <Box component="span" sx={summarySx}>
            {text}
          </Box>
        );
      }}
      renderOption={(props, option, { selected }) => {
        const { key, ...optionProps } = props as typeof props & { key?: string };
        return (
          <li key={key ?? option.value} {...optionProps}>
            <Checkbox
              checked={selected}
              size="small"
              disableRipple
              inputProps={{ 'aria-label': option.label }}
              sx={{ mr: 1, p: 0.5 }}
            />
            <ListItemText primary={option.label} />
          </li>
        );
      }}
      renderInput={(params) => (
        <TextField
          {...params}
          size="small"
          label={label}
          placeholder={value.length === 0 ? ts('filterSearchPlaceholder') : undefined}
          inputProps={{
            ...params.inputProps,
            'aria-label': `${label}: ${ts('filterSearchPlaceholder')}`,
          }}
        />
      )}
      sx={[
        {
          '& .MuiAutocomplete-inputRoot': {
            flexWrap: 'nowrap',
            minWidth: 0,
          },
        },
        ...(Array.isArray(sx) ? sx : [sx]),
      ]}
    />
  );
}
