/**
 * Contratos del Dashboard.
 *
 * Los nombres y la forma reflejan exactamente los DTOs de
 * `ProyectoCafe.Application/DTOs/Dashboard/DashboardDtos.cs`.
 * El frontend solo formatea y presenta estos valores; no recalcula métricas
 * de negocio.
 */

export type DashboardPeriod = '7d' | '30d' | '90d' | 'mes';

/**
 * Filtro seleccionado en el Panel de Control.
 * - `preset`: atajos de período resueltos por la API.
 * - `custom`: rango inclusivo con fechas `YYYY-MM-DD`.
 * - `all`: todo el historial, sin restricciones de fecha.
 */
export type DashboardFilter =
  | { mode: 'preset'; period: DashboardPeriod }
  | { mode: 'custom'; desde: string; hasta: string }
  | { mode: 'all' };

export type DashboardPeriodo = {
  codigo: string;
  /** Fecha inclusiva en formato `YYYY-MM-DD`. */
  desde: string;
  /** Fecha inclusiva en formato `YYYY-MM-DD`. */
  hasta: string;
  /** Fecha inclusiva en formato `YYYY-MM-DD`. */
  comparativoDesde: string;
  /** Fecha inclusiva en formato `YYYY-MM-DD`. */
  comparativoHasta: string;
};

export type MetricaComparada = {
  actual: number;
  anterior: number;
  /** Porcentaje ya calculado por la API; `null` cuando no hay base comparable. */
  variacionPorcentaje: number | null;
};

export type CarteraDashboard = {
  monto: number;
  ventasConSaldo: number;
  montoMayor30Dias: number;
  ventasMayor30Dias: number;
};

export type VentaEstadoPagoDashboard = {
  estado: number;
  cantidad: number;
  monto: number;
};

export type EntregaEstadoDashboard = {
  estado: number;
  cantidad: number;
};

export type EntregasDashboard = {
  abiertas: number;
  porEstado: EntregaEstadoDashboard[];
};

export type SerieVentasDashboard = {
  fecha: string;
  monto: number;
  cantidad: number;
};

export type TopClienteDashboard = {
  clienteId: number | null;
  nombre: string;
  ventas: number;
  total: number;
};

export type TopProductoDashboard = {
  presentacion: string;
  tipoCafe: string;
  paquetes: number;
  total: number;
  unidadesObsequiadas?: number;
  valorListaObsequiado?: number;
};

export type VentaRecienteDashboard = {
  ventaId: number;
  numero: number;
  fecha: string;
  cliente: string | null;
  total: number;
  estadoPago: number;
  estadoEntrega: number;
  contieneObsequios?: boolean;
};

export type VentasDashboard = {
  periodo: DashboardPeriodo;
  montoVendido: MetricaComparada;
  cantidadVentas: MetricaComparada;
  ticketPromedio: MetricaComparada;
  cobrosPeriodo: number;
  cobradoAcumuladoPeriodo: number;
  porcentajeCobradoPeriodo: number;
  cartera: CarteraDashboard;
  ventasPorEstadoPago: VentaEstadoPagoDashboard[];
  entregas: EntregasDashboard;
  serie: SerieVentasDashboard[];
  topClientes: TopClienteDashboard[];
  topProductos: TopProductoDashboard[];
  ventasRecientes: VentaRecienteDashboard[];
  unidadesObsequiadas?: number;
  valorListaObsequiado?: number;
  clientesConVentas: number;
};

export type CompraTipoDashboard = {
  tipo: string;
  compras: number;
  kg: number;
  total: number;
};

export type ProcesoKgDashboard = {
  proceso: string;
  kg: number;
};

export type TopCaficultorDashboard = {
  caficultorId: number;
  nombre: string;
  compras: number;
  kg: number;
  total: number;
};

export type SecadoCompraDashboard = {
  compraId: number;
  numero: number;
  fecha: string;
  caficultor: string;
  kg: number;
  estado: number;
};

export type SecadoDashboard = {
  pendientes: number;
  kgPendientes: number;
  completadas: number;
  porcentajeCompletado: number;
  items: SecadoCompraDashboard[];
};

export type SerieComprasDashboard = {
  fecha: string;
  total: number;
  kg: number;
  compras: number;
};

export type CompraRecienteDashboard = {
  compraId: number;
  numero: number;
  fecha: string;
  caficultor: string;
  kg: number;
  total: number;
  /** Estado de inventario de la compra (1..5), no un estado de compra. */
  estado: number;
};

export type ComprasDashboard = {
  periodo: DashboardPeriodo;
  totalComprado: MetricaComparada;
  cantidadCompras: MetricaComparada;
  kgComprados: MetricaComparada;
  precioPromedioKg: number;
  /** Saldo actual de materia prima disponible (kg). */
  kgMateriaPrimaDisponible: number;
  /** Materia prima consumida por lotes en el período (neto de reversas). */
  kgMateriaPrimaConsumidaPeriodo: number;
  /** Compras que requieren secado y aún tienen peso pendiente real. */
  comprasPendientesSecado: number;
  /** Peso real pendiente de secado; no depende del estado de la compra. */
  kgPendientesSecado: number;
  /** Peso que entró a secado dentro del período. */
  kgSecadosPeriodo: number;
  /** Kilogramos recibidos en el período agrupados por tipo de proceso. */
  kgRecibidosPorProceso: ProcesoKgDashboard[];
  /** Kilogramos recibidos de procesos que no requieren secado. */
  kgSecosRecibidos: number;
  /** Kilogramos finales de secados completados para compras del período. */
  kgSecadosCompletos: number;
  /** Suma consolidada de kg secos recibidos y kg de secados completos. */
  totalKgSecos: number;
  comprasPorTipo: CompraTipoDashboard[];
  topCaficultores: TopCaficultorDashboard[];
  secado: SecadoDashboard;
  serie: SerieComprasDashboard[];
  comprasRecientes: CompraRecienteDashboard[];
  caficultoresConComprasPeriodo: number;
};

export type ExistenciaPresentacionDashboard = {
  presentacion: string;
  paquetes: number;
  kg: number;
};

export type ExistenciaTipoCafeDashboard = {
  tipoCafe: string;
  paquetes: number;
  kg: number;
};

export type LoteVencimientoDashboard = {
  loteId: number;
  codigo: string;
  fechaProduccion: string;
  fechaVencimiento: string;
  dias: number;
  paquetes: number;
  kg: number;
  estado: number;
};

export type SerieLotesProducidosDashboard = {
  fecha: string;
  lotes: number;
};

export type LoteRecienteDashboard = {
  loteId: number;
  codigo: string;
  fechaProduccion: string;
  fechaVencimiento: string | null;
  estado: number;
  paquetes: number;
  kg: number;
};

export type InventarioDashboard = {
  periodo: DashboardPeriodo;
  totalPaquetes: number;
  totalPesoNetoKg: number;
  lotesActivos: number;
  lotesAgotados: number;
  lotesBloqueados: number;
  lotesBloqueadosConStock: number;
  existenciasPorPresentacion: ExistenciaPresentacionDashboard[];
  existenciasPorTipoCafe: ExistenciaTipoCafeDashboard[];
  lotesPorVencer: LoteVencimientoDashboard[];
  lotesVencidos: LoteVencimientoDashboard[];
  lotesProducidosPeriodo: number;
  serieLotesProducidos: SerieLotesProducidosDashboard[];
  lotesRecientes: LoteRecienteDashboard[];
};

export type MovimientoTipoDashboard = {
  tipo: number;
  cantidad: number;
  kg: number;
};

export type MovimientoRecienteDashboard = {
  fecha: string;
  lote: string;
  presentacion: string;
  tipoCafe: string;
  tipoMovimiento: number;
  paquetes: number;
  kg: number;
  referencia: string | null;
};

export type MovimientosDashboard = {
  periodo: DashboardPeriodo;
  ingresosKg: number;
  salidasKg: number;
  ajustesPositivosKg: number;
  ajustesNegativosKg: number;
  movimientosPorTipo: MovimientoTipoDashboard[];
  movimientosRecientes: MovimientoRecienteDashboard[];
};

export type ClientesDashboard = {
  periodo: DashboardPeriodo;
  activos: number;
  nuevosPeriodo: number;
};

export type DashboardSectionKey =
  | 'ventas'
  | 'compras'
  | 'inventario'
  | 'movimientos'
  | 'clientes';

export type DashboardSectionSelection = Record<DashboardSectionKey, boolean>;
