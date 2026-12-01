/**
 * Alertas operativas del Dashboard.
 *
 * Se construyen solo con hechos que la API ya devuelve: vencimientos con stock,
 * lotes bloqueados con stock, secado pendiente, cartera con más de 30 días,
 * entregas abiertas y ventas con abono parcial. No se usan umbrales de "stock
 * bajo" ni datos estimados.
 */

import {
  COMPRAS_CAFE_ROUTE,
  INVENTARIO_CAFE_ROUTE,
  VENTAS_ROUTE,
} from '@/lib/routes';

import { formatCop, formatInteger, formatKg } from './format';
import type {
  ComprasDashboard,
  InventarioDashboard,
  VentasDashboard,
} from './types';

export type DashboardAlertSeverity = 'error' | 'warning' | 'info' | 'success';

export type DashboardAlert = {
  /** Identificador estable para las pruebas y las claves de React. */
  id: string;
  severity: DashboardAlertSeverity;
  /** Clave i18n del namespace `dashboard`. */
  messageKey: string;
  /** Parámetros ya formateados para la clave i18n. */
  params: Record<string, string>;
  /** Módulo existente al que lleva la alerta; `null` para "sin alertas". */
  href: string | null;
};

export type DashboardAlertsInput = {
  locale: string;
  /** `null` cuando la sección no está permitida o no se pudo cargar. */
  ventas: Pick<VentasDashboard, 'cartera' | 'entregas' | 'ventasPorEstadoPago'> | null;
  compras:
    | Pick<
        ComprasDashboard,
        'secado' | 'comprasPendientesSecado' | 'kgPendientesSecado'
      >
    | null;
  inventario: Pick<
    InventarioDashboard,
    'lotesVencidos' | 'lotesPorVencer' | 'lotesBloqueadosConStock'
  > | null;
};

const SEVERITY_ORDER: Record<DashboardAlertSeverity, number> = {
  error: 0,
  warning: 1,
  info: 2,
  success: 3,
};

/** Estado de pago "abono parcial" en el contrato de la API. */
const ESTADO_PAGO_ABONO_PARCIAL = 2;

function safeCount(value: number): number {
  return Number.isFinite(value) ? Math.max(0, Math.trunc(value)) : 0;
}

function safeAmount(value: number): number {
  return Number.isFinite(value) ? value : 0;
}

/**
 * Compone las alertas en el orden error → warning → info → success.
 *
 * - Si una sección llega en `null`, no se generan alertas de esa sección.
 * - Si hay al menos una sección disponible y ninguna condición se cumple, se
 *   devuelve la alerta `success` de "sin alertas".
 * - Si no hay ninguna sección disponible, se devuelve una lista vacía.
 */
export function buildDashboardAlerts({
  locale,
  ventas,
  compras,
  inventario,
}: DashboardAlertsInput): DashboardAlert[] {
  const alerts: DashboardAlert[] = [];

  if (inventario) {
    const vencidos = inventario.lotesVencidos.length;
    const porVencer = inventario.lotesPorVencer.length;
    const bloqueados = safeCount(inventario.lotesBloqueadosConStock);

    if (vencidos > 0) {
      alerts.push({
        id: 'inventario-vencidos',
        severity: 'error',
        messageKey: 'alertExpiredLots',
        params: { count: formatInteger(locale, vencidos) },
        href: INVENTARIO_CAFE_ROUTE,
      });
    }

    if (porVencer > 0) {
      alerts.push({
        id: 'inventario-por-vencer',
        severity: 'warning',
        messageKey: 'alertExpiringLots',
        params: { count: formatInteger(locale, porVencer) },
        href: INVENTARIO_CAFE_ROUTE,
      });
    }

    if (bloqueados > 0) {
      alerts.push({
        id: 'inventario-bloqueados',
        severity: 'warning',
        messageKey: 'alertBlockedLots',
        params: { count: formatInteger(locale, bloqueados) },
        href: INVENTARIO_CAFE_ROUTE,
      });
    }
  }

  if (compras) {
    // La alerta usa el peso pendiente real que calcula la API
    // (PesoInicialKg - suma de entradas de secado), no el estado de la compra.
    const pendientes = safeCount(
      compras.comprasPendientesSecado ?? compras.secado.pendientes,
    );

    if (pendientes > 0) {
      alerts.push({
        id: 'compras-secado-pendiente',
        severity: 'warning',
        messageKey: 'alertPendingDrying',
        params: {
          count: formatInteger(locale, pendientes),
          kg: formatKg(
            locale,
            safeAmount(compras.kgPendientesSecado ?? compras.secado.kgPendientes),
          ),
        },
        href: COMPRAS_CAFE_ROUTE,
      });
    }
  }

  if (ventas) {
    const carteraMayor30 = safeCount(ventas.cartera.ventasMayor30Dias);

    if (carteraMayor30 > 0) {
      alerts.push({
        id: 'ventas-cartera-30',
        severity: 'warning',
        messageKey: 'alertOverdueReceivables',
        params: {
          count: formatInteger(locale, carteraMayor30),
          amount: formatCop(locale, safeAmount(ventas.cartera.montoMayor30Dias)),
        },
        href: VENTAS_ROUTE,
      });
    }

    const entregasAbiertas = safeCount(ventas.entregas.abiertas);

    if (entregasAbiertas > 0) {
      alerts.push({
        id: 'ventas-entregas-abiertas',
        severity: 'info',
        messageKey: 'alertOpenDeliveries',
        params: { count: formatInteger(locale, entregasAbiertas) },
        href: VENTAS_ROUTE,
      });
    }

    const abonosParciales = (ventas.ventasPorEstadoPago ?? [])
      .filter((row) => row.estado === ESTADO_PAGO_ABONO_PARCIAL)
      .reduce((total, row) => total + safeCount(row.cantidad), 0);

    if (abonosParciales > 0) {
      alerts.push({
        id: 'ventas-abono-parcial',
        severity: 'info',
        messageKey: 'alertPartialPayments',
        params: { count: formatInteger(locale, abonosParciales) },
        href: VENTAS_ROUTE,
      });
    }
  }

  if (alerts.length === 0 && (ventas !== null || compras !== null || inventario !== null)) {
    alerts.push({
      id: 'sin-alertas',
      severity: 'success',
      messageKey: 'alertNoAlerts',
      params: {},
      href: null,
    });
  }

  return alerts
    .map((alert, index) => ({ alert, index }))
    .sort((a, b) => {
      const severityDiff = SEVERITY_ORDER[a.alert.severity] - SEVERITY_ORDER[b.alert.severity];
      return severityDiff !== 0 ? severityDiff : a.index - b.index;
    })
    .map(({ alert }) => alert);
}
