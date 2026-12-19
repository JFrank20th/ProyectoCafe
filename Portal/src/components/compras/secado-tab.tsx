'use client';

import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import Chip from '@mui/material/Chip';
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Typography from '@mui/material/Typography';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import {
  formatFecha,
  formatKg,
  formatPorcentaje,
  type SecadoCompraCafe,
} from '@/lib/compras/cafe';

export type SecadoTabProps = {
  secados: SecadoCompraCafe[];
  requiereSecado: boolean;
  pesoPendienteSecadoKg: number;
  canRegisterSecado: boolean;
  onOpenSecado: () => void;
};

export function SecadoTab({
  secados,
  requiereSecado,
  pesoPendienteSecadoKg,
  canRegisterSecado,
  onOpenSecado,
}: SecadoTabProps) {
  const tco = useTranslations('compras');
  const locale = useLocale();

  const secadoActual = secados[0] ?? null;
  const secadoCompleto = secadoActual?.completo ?? false;

  function usuarioLabel(usuarioId?: number | null): string {
    return usuarioId ? tco('detailUserReference', { id: usuarioId }) : '—';
  }

  return (
    <Stack spacing={2.5}>
      <Card variant="outlined">
        <CardContent>
          <Typography variant="subtitle1" sx={{ fontWeight: 600 }} gutterBottom>
            {tco('detailDryingTitle')}
          </Typography>

          {secados.length > 0 ? (
            <Stack spacing={2}>
              <TableContainer>
                <Table size="small" sx={{ minWidth: 760 }}>
                  <TableHead>
                    <TableRow>
                      <TableCell>{tco('fechaRecoleccion')}</TableCell>
                      <TableCell>{tco('fechaPesajeFinal')}</TableCell>
                      <TableCell align="right">{tco('dryingKgDried')}</TableCell>
                      <TableCell align="right">
                        {tco('dryingReductionKg')}
                      </TableCell>
                      <TableCell align="right">
                        {tco('dryingReductionPercentage')}
                      </TableCell>
                      <TableCell>{tco('dryingStatus')}</TableCell>
                      <TableCell>{tco('detailDryingRegisteredBy')}</TableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {secados.map((secado) => (
                      <TableRow key={secado.secadoCompraCafeId} hover>
                        <TableCell>
                          {formatFecha(locale, secado.fechaRecoleccion)}
                        </TableCell>
                        <TableCell>
                          {formatFecha(locale, secado.fechaPesajeFinal)}
                        </TableCell>
                        <TableCell align="right">
                          {formatKg(locale, secado.pesoFinalKg)}
                        </TableCell>
                        <TableCell align="right">
                          {formatKg(locale, secado.reduccionKg)}
                        </TableCell>
                        <TableCell align="right">
                          {formatPorcentaje(locale, secado.reduccionPorcentaje)}
                        </TableCell>
                        <TableCell>
                          <Chip
                            size="small"
                            color={secado.completo ? 'success' : 'info'}
                            label={tco(
                              secado.completo
                                ? 'dryingCompleted'
                                : 'dryingInProgress',
                            )}
                          />
                        </TableCell>
                        <TableCell>
                          {usuarioLabel(secado.registradoPorUsuarioId)}
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </TableContainer>

              {!secadoCompleto ? (
                <Stack spacing={1} alignItems="flex-start">
                  {pesoPendienteSecadoKg > 0.001 ? (
                    <Alert severity="info">
                      {tco('detailDryingPendingKg', {
                        kg: formatKg(locale, pesoPendienteSecadoKg),
                      })}
                    </Alert>
                  ) : null}
                  {canRegisterSecado ? (
                    <Button variant="contained" onClick={onOpenSecado}>
                      {tco('editDrying')}
                    </Button>
                  ) : (
                    <Typography variant="caption" color="text.secondary">
                      {tco('dryingUnavailableNoPermission')}
                    </Typography>
                  )}
                </Stack>
              ) : (
                <Typography variant="caption" color="text.secondary">
                  {tco('dryingLocked')}
                </Typography>
              )}

              <Typography variant="caption" color="text.secondary">
                {tco('paymentFrozenNote')}
              </Typography>
            </Stack>
          ) : !requiereSecado ? (
            <Alert severity="info">{tco('detailNoDryingRequired')}</Alert>
          ) : (
            <Stack spacing={1.5} alignItems="flex-start">
              <Alert severity="warning">{tco('detailDryingPending')}</Alert>
              {canRegisterSecado ? (
                <Button variant="contained" onClick={onOpenSecado}>
                  {tco('registerDrying')}
                </Button>
              ) : (
                <Typography variant="caption" color="text.secondary">
                  {tco('dryingUnavailableNoPermission')}
                </Typography>
              )}
            </Stack>
          )}
        </CardContent>
      </Card>
    </Stack>
  );
}
