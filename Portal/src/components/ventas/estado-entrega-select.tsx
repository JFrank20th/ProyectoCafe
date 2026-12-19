'use client';

import FormControl from '@mui/material/FormControl';
import InputLabel from '@mui/material/InputLabel';
import MenuItem from '@mui/material/MenuItem';
import Select, { type SelectChangeEvent } from '@mui/material/Select';
import type { SxProps, Theme } from '@mui/material/styles';

import { useTranslations } from '@/hooks/useTranslations';
import {
  ESTADOS_ENTREGA_VENTA,
  estadoEntregaTranslationKey,
} from '@/lib/ventas/ventas';

export type EstadoEntregaSelectProps = {
  id: string;
  label?: string;
  value: number;
  onChange: (value: number) => void;
  disabled?: boolean;
  size?: 'small' | 'medium';
  fullWidth?: boolean;
  sx?: SxProps<Theme>;
};

export function EstadoEntregaSelect({
  id,
  label,
  value,
  onChange,
  disabled = false,
  size = 'small',
  fullWidth = false,
  sx,
}: EstadoEntregaSelectProps) {
  const ts = useTranslations('sales');
  const labelText = label ?? ts('deliveryStatusLabel');
  const labelId = `${id}-label`;

  return (
    <FormControl size={size} fullWidth={fullWidth} disabled={disabled} sx={sx}>
      <InputLabel id={labelId}>{labelText}</InputLabel>
      <Select
        labelId={labelId}
        label={labelText}
        value={String(value)}
        onChange={(event: SelectChangeEvent) => onChange(Number(event.target.value))}
      >
        {ESTADOS_ENTREGA_VENTA.map((estado) => (
          <MenuItem key={estado} value={String(estado)}>
            {ts(estadoEntregaTranslationKey(estado))}
          </MenuItem>
        ))}
      </Select>
    </FormControl>
  );
}
