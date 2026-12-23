import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import test from 'node:test';

import { webPedidoPath } from '@/lib/routes';
import {
  EMPTY_ORDER_FILTERS,
  allowedOrderTransitions,
  buildOrderQuery,
  canConvertOrderToSale,
  estadoPagoKey,
  estadoPedidoKey,
  eventoPedidoKey,
  hasActiveOrderFilters,
  metodoEntregaKey,
  metodoPagoKey,
  parseSaleId,
  sortOrderEvents,
  sumOrdersTotal,
  validateInternalNote,
  validateOptionalNote,
} from '@/lib/web/orders';
import {
  buildSiteSettingsPayload,
  emptySiteSettingsFormValues,
  siteSettingsToFormValues,
  validateSiteSettingsForm,
} from '@/lib/web/settings';
import type { AdminOrderSummaryDto, AdminSiteSettingsDto } from '@/lib/web/types';

test('web order route helper builds detail paths', () => {
  assert.equal(webPedidoPath(7), '/web/pedidos/7');
  assert.equal(webPedidoPath('abc'), '/web/pedidos/abc');
});

test('order label helpers map domain values to translation keys', () => {
  assert.equal(estadoPedidoKey('Nuevo'), 'orderStatusNuevo');
  assert.equal(estadoPedidoKey('EnPreparacion'), 'orderStatusEnPreparacion');
  assert.equal(estadoPedidoKey('Cancelado'), 'orderStatusCancelado');
  assert.equal(estadoPagoKey('Pendiente'), 'paymentStatusPendiente');
  assert.equal(estadoPagoKey('Reembolsado'), 'paymentStatusReembolsado');
  assert.equal(metodoEntregaKey('Envio'), 'deliveryShipping');
  assert.equal(metodoEntregaKey('Recogida'), 'deliveryPickup');
  assert.equal(metodoPagoKey('Contraentrega'), 'paymentMethodCashOnDelivery');
  assert.equal(metodoPagoKey('CoordinarPorWhatsApp'), 'paymentMethodWhatsApp');
  assert.equal(eventoPedidoKey('Creacion'), 'eventCreation');
  assert.equal(eventoPedidoKey('ConversionVenta'), 'eventSaleConversion');
  assert.equal(eventoPedidoKey('NotaInterna'), 'eventInternalNote');
});

test('order transitions mirror backend rules', () => {
  assert.deepEqual(allowedOrderTransitions('Nuevo'), [
    'Confirmado',
    'EnPreparacion',
    'Enviado',
    'Entregado',
    'Cancelado',
  ]);
  assert.deepEqual(allowedOrderTransitions('Confirmado'), [
    'EnPreparacion',
    'Enviado',
    'Entregado',
    'Cancelado',
  ]);
  assert.deepEqual(allowedOrderTransitions('Enviado'), ['Entregado', 'Cancelado']);
  assert.deepEqual(allowedOrderTransitions('Entregado'), []);
  assert.deepEqual(allowedOrderTransitions('Cancelado'), []);
});

test('order query builder serializes filters and date boundaries', () => {
  const empty = buildOrderQuery(EMPTY_ORDER_FILTERS);
  assert.deepEqual(empty, { page: 1, pageSize: 25 });
  assert.equal(hasActiveOrderFilters(EMPTY_ORDER_FILTERS), false);

  const filters = {
    estado: 'Confirmado' as const,
    estadoPago: 'Pagado' as const,
    fechaDesde: '2026-12-01',
    fechaHasta: '2026-12-22',
    codigo: '  ABC123  ',
  };
  const query = buildOrderQuery(filters, 2, 50);
  assert.equal(query.estado, 'Confirmado');
  assert.equal(query.estadoPago, 'Pagado');
  assert.equal(query.codigo, 'ABC123');
  assert.equal(query.page, 2);
  assert.equal(query.pageSize, 50);
  assert.ok(query.fechaDesde && query.fechaDesde.endsWith('Z'));
  assert.ok(query.fechaHasta && query.fechaHasta.endsWith('Z'));
  assert.ok(new Date(query.fechaHasta).getTime() > new Date(query.fechaDesde).getTime());
  assert.equal(hasActiveOrderFilters(filters), true);
});

test('order helpers sum totals, sort events and validate notes and sale ids', () => {
  const summary = (id: number, total: number): AdminOrderSummaryDto => ({
    pedidoPublicoId: id,
    codigoPublico: `C-${id}`,
    estado: 'Nuevo',
    estadoPago: 'Pendiente',
    clienteNombre: 'Cliente',
    clienteEmail: 'cliente@example.com',
    clienteTelefono: '3001234567',
    moneda: 'COP',
    total,
    creadoEn: '2026-12-22T10:00:00Z',
  });

  assert.equal(sumOrdersTotal([summary(1, 52000), summary(2, 18000)]), 70000);
  assert.equal(sumOrdersTotal([]), 0);

  const sorted = sortOrderEvents([
    {
      pedidoPublicoEventoId: 2,
      tipoEvento: 'NotaInterna',
      fechaEvento: '2026-12-22T12:00:00Z',
      nota: 'Segunda',
    },
    {
      pedidoPublicoEventoId: 1,
      tipoEvento: 'Creacion',
      fechaEvento: '2026-12-22T10:00:00Z',
    },
  ]);
  assert.deepEqual(sorted.map((event) => event.pedidoPublicoEventoId), [1, 2]);

  assert.equal(validateInternalNote('   '), 'validationNoteRequired');
  assert.equal(validateInternalNote('Nota válida'), null);
  assert.equal(validateInternalNote('x'.repeat(1001)), 'validationNoteMaxLength');
  assert.equal(validateOptionalNote(''), null);
  assert.equal(validateOptionalNote('x'.repeat(1001)), 'validationNoteMaxLength');

  assert.equal(parseSaleId(' 12 '), 12);
  assert.equal(parseSaleId('0'), null);
  assert.equal(parseSaleId('-3'), null);
  assert.equal(parseSaleId('abc'), null);
  assert.equal(parseSaleId('1.5'), null);

  assert.equal(canConvertOrderToSale({ estado: 'Nuevo', ventaId: null }), true);
  assert.equal(canConvertOrderToSale({ estado: 'Cancelado', ventaId: null }), false);
  assert.equal(canConvertOrderToSale({ estado: 'Nuevo', ventaId: 9 }), false);
});

test('site settings form converts, validates and builds payload', () => {
  const dto: AdminSiteSettingsDto = {
    tarifaEnvio: 12000,
    umbralEnvioGratis: 120000,
    habilitarRecogida: true,
    contactoEmail: 'hola@grieta.example',
    whatsApp: '3001234567',
    telefono: null,
    instagramUrl: 'https://instagram.com/grieta',
    facebookUrl: null,
    tikTokUrl: null,
    textoLegalPrivacidad: 'Privacidad',
    textoLegalTerminos: null,
    textoLegalEnvios: null,
    seoTituloGlobal: 'Grieta Café',
    seoDescripcionGlobal: 'Café de origen',
    existe: true,
    actualizadoEn: '2026-12-22T10:00:00Z',
  };

  const values = siteSettingsToFormValues(dto);
  assert.equal(values.tarifaEnvio, '12000');
  assert.equal(values.whatsApp, '3001234567');
  assert.equal(values.habilitarRecogida, true);
  assert.deepEqual(validateSiteSettingsForm(values), []);

  values.tarifaEnvio = '0';
  values.umbralEnvioGratis = '150000';
  values.whatsApp = '  ';
  const payload = buildSiteSettingsPayload(values);
  assert.equal(payload.tarifaEnvio, 0);
  assert.equal(payload.umbralEnvioGratis, 150000);
  assert.equal(payload.whatsApp, null);
  assert.equal(payload.contactoEmail, 'hola@grieta.example');
  assert.equal(payload.tikTokUrl, null);

  const invalid = emptySiteSettingsFormValues();
  invalid.tarifaEnvio = '-1';
  invalid.umbralEnvioGratis = 'abc';
  invalid.contactoEmail = 'correo-invalido';
  invalid.whatsApp = 'x'.repeat(31);
  invalid.telefono = 'x'.repeat(31);
  invalid.instagramUrl = 'ftp://instagram.com/grieta';
  invalid.facebookUrl = '/relativa';
  invalid.textoLegalTerminos = 'x'.repeat(20001);
  invalid.seoTituloGlobal = 'x'.repeat(201);
  invalid.seoDescripcionGlobal = 'x'.repeat(401);
  const errors = validateSiteSettingsForm(invalid);
  for (const key of [
    'validationTarifaEnvio',
    'validationUmbralEnvioGratis',
    'validationEmail',
    'validationWhatsAppLength',
    'validationTelefonoLength',
    'validationUrl',
    'validationLegalLength',
    'validationSeoTitleLength',
    'validationSeoDescriptionLength',
  ]) {
    assert.ok(errors.includes(key), key);
  }
});

test('web orders and settings translations exist in all four languages', () => {
  const requiredNavigation = ['pedidosWeb', 'ajustesWeb'];
  const requiredWeb = [
    'subtitleOrders',
    'filterPaymentStatus',
    'orderStatusNuevo',
    'paymentStatusPagado',
    'orderDetailTitle',
    'timelineTitle',
    'convertToSaleTitle',
    'subtitleSettings',
    'shippingFee',
    'freeShippingThreshold',
    'whatsAppNumber',
    'legalSettingsTitle',
    'seoSettingsTitle',
    'validationTarifaEnvio',
  ];

  for (const locale of ['es', 'en', 'fr', 'pt']) {
    const messages = JSON.parse(
      readFileSync(join(process.cwd(), 'messages', `${locale}.json`), 'utf8'),
    ) as Record<string, Record<string, string>>;
    for (const key of requiredNavigation) {
      assert.ok(messages.navigation[key], `${locale}.navigation.${key}`);
    }
    for (const key of requiredWeb) {
      assert.ok(messages.web[key], `${locale}.web.${key}`);
    }
  }
});
