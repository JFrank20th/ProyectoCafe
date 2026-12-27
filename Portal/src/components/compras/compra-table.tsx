'use client';

import type { ReactNode } from 'react';

import Table from '@mui/material/Table';
import TableContainer from '@mui/material/TableContainer';

export type CompraTableProps = {
  minWidth: number;
  children: ReactNode;
};

/**
 * Estructura visual compartida para las tablas del módulo Compras de café:
 * scroll vertical acotado, encabezado fijo, densidad compacta y espaciado
 * uniforme de celdas.
 */
export function CompraTable({ minWidth, children }: CompraTableProps) {
  return (
    <TableContainer sx={{ maxHeight: '70vh' }}>
      <Table
        stickyHeader
        size="small"
        sx={{
          minWidth,
          '& .MuiTableCell-root': {
            px: 1.25,
            py: 0.75,
          },
        }}
      >
        {children}
      </Table>
    </TableContainer>
  );
}
