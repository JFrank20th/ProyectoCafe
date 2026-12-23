import { randomBytes } from 'node:crypto';
import { createServer } from 'node:http';

/**
 * Backend falso local para QA de pc-web (Playwright, axe y Lighthouse).
 * No forma parte de produccion: replica el contrato publico `/api/public/v1/*`
 * y expone `/__qa/state` solo en 127.0.0.1 para auditoria de la prueba.
 */

const PORT = Number(process.env.QA_MOCK_PORT || 5199);
const HOST = '127.0.0.1';

const site = {
  tarifaEnvio: 12000,
  umbralEnvioGratis: 150000,
  habilitarRecogida: true,
  contactoEmail: 'hola@grieta.test',
  whatsApp: '3001234567',
  telefono: '+57 300 123 4567',
  instagramUrl: 'https://instagram.com/grietacafe',
  facebookUrl: null,
  tikTokUrl: null,
  textoLegalPrivacidad: null,
  textoLegalTerminos: null,
  textoLegalEnvios: null,
  seoTituloGlobal: 'Grieta Café - Café de origen',
  seoDescripcionGlobal:
    'Revista de una micro-tostaduría de autor: café de origen, historias de finca y microlotes colombianos.',
};

function variants(baseId, price) {
  return [
    {
      productoPublicoVarianteId: baseId,
      presentacionGramos: 250,
      molienda: 'GranoEntero',
      precio: price,
      sku: `QA-${baseId}-250-GE`,
      activo: true,
      stockPublico: 40,
    },
    {
      productoPublicoVarianteId: baseId + 1,
      presentacionGramos: 250,
      molienda: 'V60',
      precio: price + 2000,
      sku: `QA-${baseId + 1}-250-V60`,
      activo: true,
      stockPublico: 25,
    },
    {
      productoPublicoVarianteId: baseId + 2,
      presentacionGramos: 340,
      molienda: 'GranoEntero',
      precio: price + 14000,
      sku: `QA-${baseId + 2}-340-GE`,
      activo: true,
      stockPublico: 18,
    },
    {
      productoPublicoVarianteId: baseId + 3,
      presentacionGramos: 500,
      molienda: 'PrensaFrancesa',
      precio: price + 30000,
      sku: `QA-${baseId + 3}-500-PF`,
      activo: true,
      stockPublico: 12,
    },
  ];
}

const products = [
  {
    productoPublicoId: 1,
    slug: 'huila-demo',
    nombre: 'Café Huila Demo',
    tituloEditorial: 'El filo de la montaña',
    resumen: 'Microlote de demostración con notas florales y dulces.',
    historia:
      'Un lote de altura cultivado en ladera.\n\nCosechado a mano y secado con cuidado para mantener su claridad en taza.',
    notasCata: 'Jazmín, panela, cítricos.',
    alturaMsnm: 1750,
    variedadTexto: 'Castillo',
    proceso: 'Lavado',
    cosecha: '2026',
    tueste: 'Medio',
    finca: 'La Esperanza',
    region: 'Huila',
    productorPublico: 'Familia caficultora',
    destacado: true,
    orden: 1,
    seoTitle: null,
    seoDescription: null,
    precioDesde: 42000,
    variantes: variants(100, 42000),
  },
  {
    productoPublicoId: 2,
    slug: 'honey-demo',
    nombre: 'Café Honey Demo',
    tituloEditorial: 'Dulzor que envuelve',
    resumen: 'Proceso honey con cuerpo sedoso y fruta madura.',
    historia: 'El mucílago permanece durante el secado y aporta dulzor.',
    notasCata: 'Panela, durazno, cacao.',
    alturaMsnm: 1850,
    variedadTexto: 'Caturra',
    proceso: 'Honey',
    cosecha: '2026',
    tueste: 'Medio',
    finca: 'La Esperanza',
    region: 'Huila',
    productorPublico: 'Familia caficultora',
    destacado: true,
    orden: 2,
    seoTitle: null,
    seoDescription: null,
    precioDesde: 46000,
    variantes: variants(200, 46000),
  },
  {
    productoPublicoId: 3,
    slug: 'natural-demo',
    nombre: 'Café Natural Demo',
    tituloEditorial: 'Fruta al sol',
    resumen: 'Secado del fruto entero con intensidad aromática.',
    historia: 'La cereza entera se seca al sol en camas elevadas.',
    notasCata: 'Fresa, fermento, panela.',
    alturaMsnm: 1950,
    variedadTexto: 'Geisha',
    proceso: 'Natural',
    cosecha: '2026',
    tueste: 'Medio',
    finca: 'El Mirador',
    region: 'Tolima',
    productorPublico: 'Familia caficultora',
    destacado: true,
    orden: 3,
    seoTitle: null,
    seoDescription: null,
    precioDesde: 54000,
    variantes: variants(300, 54000),
  },
];

const storyBase = {
  imagenPortadaId: null,
  tags: ['origen', 'huila'],
  autor: 'Equipo editorial',
  seoTitle: null,
  seoDescription: null,
};

const storyDetails = [
  {
    ...storyBase,
    articuloHistoriaId: 1,
    slug: 'donde-nace-el-cafe',
    titulo: 'Donde nace el café',
    extracto: 'Una mañana entre montañas, cerezas maduras y manos que conocen su oficio.',
    categoria: 'Origen',
    destacado: true,
    publicadoEn: '2026-12-01T12:00:00Z',
    contenido: [
      { tipo: 'parrafo', texto: 'El café nace en la ladera, entre niebla y paciencia.' },
      {
        tipo: 'imagen',
        url: '/brand/editorial/cosecha.svg',
        alt: 'Cerezas de café maduras en la rama',
        credito: 'Grieta Café',
      },
      { tipo: 'cita', texto: 'Cosechar a mano cambia el sabor de todo lo que viene después.', autor: 'La tostadora' },
      {
        tipo: 'datos',
        titulo: 'Ficha de origen',
        items: [
          { etiqueta: 'Altura', valor: '1750 msnm' },
          { etiqueta: 'Proceso', valor: 'Lavado' },
        ],
      },
    ],
  },
  {
    ...storyBase,
    articuloHistoriaId: 2,
    slug: 'tres-maneras-de-procesar',
    titulo: 'Tres maneras de procesar una cereza',
    extracto: 'Lavado, honey y natural: tres caminos que cambian la taza.',
    categoria: 'Procesos',
    destacado: false,
    publicadoEn: '2026-11-18T12:00:00Z',
    contenido: [
      { tipo: 'parrafo', texto: 'Cada proceso deja una huella distinta en el cuerpo y la acidez.' },
      { tipo: 'parrafo', texto: 'El secado decide buena parte del perfil final.' },
    ],
  },
  {
    ...storyBase,
    articuloHistoriaId: 3,
    slug: 'la-mesa-compartida',
    titulo: 'La mesa compartida',
    extracto: 'Preparar café para otros es también una forma de contar el territorio.',
    categoria: 'Cultura',
    destacado: false,
    publicadoEn: '2026-10-05T12:00:00Z',
    contenido: [{ tipo: 'parrafo', texto: 'Una taza compartida abre conversaciones que valen la pena.' }],
  },
];

const orders = [];
const publicRequests = [];
const idempotency = new Map();
let nextOrderId = 1;

function sendJson(res, status, body, headers = {}) {
  res.writeHead(status, {
    'Content-Type': 'application/json; charset=utf-8',
    ...headers,
  });
  res.end(JSON.stringify(body));
}

function findVariant(slug, gramos, molienda) {
  const product = products.find((item) => item.slug === slug);
  if (!product) return null;
  const variant = product.variantes.find(
    (item) =>
      item.activo &&
      item.presentacionGramos === Number(gramos) &&
      item.molienda === molienda,
  );
  return variant ? { product, variant } : null;
}

function orderSummary(order) {
  return {
    pedidoPublicoId: order.id,
    codigoPublico: order.codigoPublico,
    estado: order.estado,
    estadoPago: order.estadoPago,
    clienteNombre: order.clienteNombre,
    clienteEmail: order.clienteEmail,
    clienteTelefono: order.clienteTelefono,
    moneda: 'COP',
    total: order.total,
    ventaId: null,
    creadoEn: order.creadoEn,
    actualizadoEn: order.actualizadoEn,
  };
}

function orderStatus(order) {
  return {
    codigoPublico: order.codigoPublico,
    estado: order.estado,
    estadoPago: order.estadoPago,
    metodoEntrega: order.metodoEntrega,
    metodoPago: order.metodoPago,
    moneda: 'COP',
    subtotal: order.subtotal,
    envio: order.envio,
    total: order.total,
    creadoEn: order.creadoEn,
    actualizadoEn: order.actualizadoEn,
    items: order.items,
  };
}

const server = createServer(async (req, res) => {
  const chunks = [];
  for await (const chunk of req) {
    chunks.push(Buffer.isBuffer(chunk) ? chunk : Buffer.from(chunk));
  }
  const rawBody = Buffer.concat(chunks).toString('utf8');
  const url = new URL(req.url ?? '/', `http://${HOST}:${PORT}`);
  const method = req.method ?? 'GET';

  if (method === 'GET' && url.pathname === '/__qa/state') {
    sendJson(res, 200, {
      orders: orders.map((order) => ({
        id: order.id,
        codigoPublico: order.codigoPublico,
        estado: order.estado,
        total: order.total,
        items: order.items,
      })),
      publicRequests,
      productStock: products.map((product) => ({
        slug: product.slug,
        stock: product.variantes.reduce((sum, variant) => sum + variant.stockPublico, 0),
      })),
    });
    return;
  }

  if (url.pathname.startsWith('/api/public/v1/')) {
    publicRequests.push({
      method,
      path: url.pathname + url.search,
      headers: {
        cookie: req.headers.cookie ?? null,
        authorization: req.headers.authorization ?? null,
        'x-order-token': Boolean(req.headers['x-order-token']),
      },
    });
  }

  if (method === 'GET' && url.pathname === '/api/public/v1/site') {
    sendJson(res, 200, site);
    return;
  }

  if (method === 'GET' && url.pathname === '/api/public/v1/products') {
    const page = Math.max(1, Number(url.searchParams.get('page') || 1));
    const pageSize = Math.min(48, Math.max(1, Number(url.searchParams.get('pageSize') || 12)));
    const destacado = url.searchParams.get('destacado');
    const proceso = url.searchParams.get('proceso');
    const busqueda = (url.searchParams.get('busqueda') || '').toLowerCase();
    let items = products.slice();
    if (destacado === 'true') items = items.filter((item) => item.destacado);
    if (destacado === 'false') items = items.filter((item) => !item.destacado);
    if (proceso) items = items.filter((item) => item.proceso.toLowerCase() === proceso.toLowerCase());
    if (busqueda) {
      items = items.filter((item) =>
        [item.nombre, item.notasCata, item.finca, item.region]
          .join(' ')
          .toLowerCase()
          .includes(busqueda),
      );
    }
    const total = items.length;
    const totalPages = total > 0 ? Math.ceil(total / pageSize) : 0;
    const start = (page - 1) * pageSize;
    sendJson(res, 200, {
      items: items.slice(start, start + pageSize),
      page,
      pageSize,
      total,
      totalPages,
    });
    return;
  }

  const productMatch = /^\/api\/public\/v1\/products\/([^/]+)$/.exec(url.pathname);
  if (method === 'GET' && productMatch) {
    const slug = decodeURIComponent(productMatch[1]).toLowerCase();
    const product = products.find((item) => item.slug === slug);
    if (!product) {
      res.writeHead(404);
      res.end();
      return;
    }
    sendJson(res, 200, product);
    return;
  }

  if (method === 'GET' && url.pathname === '/api/public/v1/stories') {
    const page = Math.max(1, Number(url.searchParams.get('page') || 1));
    const pageSize = Math.min(48, Math.max(1, Number(url.searchParams.get('pageSize') || 7)));
    const categoria = url.searchParams.get('categoria');
    let items = storyDetails.map(({ contenido, ...summary }) => summary);
    if (categoria) {
      items = items.filter((item) => item.categoria?.toLowerCase() === categoria.toLowerCase());
    }
    const total = items.length;
    const totalPages = total > 0 ? Math.ceil(total / pageSize) : 0;
    const start = (page - 1) * pageSize;
    sendJson(res, 200, {
      items: items.slice(start, start + pageSize),
      page,
      pageSize,
      total,
      totalPages,
    });
    return;
  }

  const storyMatch = /^\/api\/public\/v1\/stories\/([^/]+)$/.exec(url.pathname);
  if (method === 'GET' && storyMatch) {
    const slug = decodeURIComponent(storyMatch[1]).toLowerCase();
    const story = storyDetails.find((item) => item.slug === slug);
    if (!story) {
      res.writeHead(404);
      res.end();
      return;
    }
    sendJson(res, 200, story);
    return;
  }

  if (method === 'POST' && url.pathname === '/api/public/v1/orders') {
    const idempotencyKey = String(req.headers['idempotency-key'] || '').trim();
    if (!idempotencyKey) {
      sendJson(res, 400, {
        title: 'Validation',
        errors: { 'Idempotency-Key': ['La cabecera Idempotency-Key es requerida.'] },
      });
      return;
    }
    if (idempotency.has(idempotencyKey)) {
      const existing = idempotency.get(idempotencyKey);
      sendJson(res, 200, {
        pedidoPublicoId: existing.id,
        codigoPublico: existing.codigoPublico,
        tokenConsulta: null,
        tokenConsultaExpiraEn: existing.tokenConsultaExpiraEn,
        estado: existing.estado,
        estadoPago: existing.estadoPago,
        moneda: 'COP',
        subtotal: existing.subtotal,
        envio: existing.envio,
        total: existing.total,
        esReintentoIdempotente: true,
        items: existing.items,
      });
      return;
    }

    let payload;
    try {
      payload = JSON.parse(rawBody || '{}');
    } catch {
      sendJson(res, 400, { title: 'Validation', detail: 'JSON inválido.' });
      return;
    }

    if (payload.honeypot) {
      sendJson(res, 400, { title: 'Validation', detail: 'Solicitud rechazada.' });
      return;
    }
    if (!payload.aceptaHabeasData) {
      sendJson(res, 400, {
        title: 'Validation',
        errors: { AceptaHabeasData: ['Debes aceptar la política de Habeas Data.'] },
      });
      return;
    }
    if (!Array.isArray(payload.items) || payload.items.length === 0) {
      sendJson(res, 400, { title: 'Validation', detail: 'El pedido no tiene productos.' });
      return;
    }

    const items = [];
    let subtotal = 0;
    for (const line of payload.items) {
      const match = findVariant(line.productoSlug, line.presentacionGramos, line.molienda);
      if (!match) {
        sendJson(res, 400, { title: 'Validation', detail: 'Producto o variante no disponible.' });
        return;
      }
      const cantidad = Number(line.cantidad);
      if (!Number.isInteger(cantidad) || cantidad <= 0 || cantidad > 20) {
        sendJson(res, 400, { title: 'Validation', detail: 'Cantidad inválida.' });
        return;
      }
      if (match.variant.stockPublico < cantidad) {
        sendJson(res, 409, {
          title: 'Conflicto',
          detail: `No hay stock suficiente para ${match.product.nombre}.`,
          status: 409,
        });
        return;
      }
      items.push({
        nombreProducto: match.product.nombre,
        slugProducto: match.product.slug,
        presentacionGramos: match.variant.presentacionGramos,
        molienda: match.variant.molienda,
        precioUnitario: match.variant.precio,
        cantidad,
        subtotal: match.variant.precio * cantidad,
      });
      subtotal += match.variant.precio * cantidad;
    }

    for (const line of payload.items) {
      const match = findVariant(line.productoSlug, line.presentacionGramos, line.molienda);
      match.variant.stockPublico -= Number(line.cantidad);
    }

    const envio =
      payload.metodoEntrega === 'Recogida' ||
      (site.umbralEnvioGratis > 0 && subtotal >= site.umbralEnvioGratis)
        ? 0
        : site.tarifaEnvio;
    const total = subtotal + envio;
    const now = new Date().toISOString();
    const token = randomBytes(32).toString('base64url');
    const order = {
      id: nextOrderId++,
      codigoPublico: `GRT-${randomBytes(8).toString('hex').toUpperCase()}`,
      tokenConsulta: token,
      tokenConsultaExpiraEn: new Date(Date.now() + 24 * 60 * 60 * 1000).toISOString(),
      estado: 'Nuevo',
      estadoPago: 'Pendiente',
      clienteNombre: payload.clienteNombre,
      clienteEmail: payload.clienteEmail,
      clienteTelefono: payload.clienteTelefono,
      metodoEntrega: payload.metodoEntrega,
      metodoPago: payload.metodoPago,
      subtotal,
      envio,
      total,
      creadoEn: now,
      actualizadoEn: null,
      items,
    };
    orders.push(order);
    idempotency.set(idempotencyKey, order);
    sendJson(res, 201, {
      pedidoPublicoId: order.id,
      codigoPublico: order.codigoPublico,
      tokenConsulta: token,
      tokenConsultaExpiraEn: order.tokenConsultaExpiraEn,
      estado: order.estado,
      estadoPago: order.estadoPago,
      moneda: 'COP',
      subtotal,
      envio,
      total,
      esReintentoIdempotente: false,
      items,
    });
    return;
  }

  const orderMatch = /^\/api\/public\/v1\/orders\/([^/]+)$/.exec(url.pathname);
  if (method === 'GET' && orderMatch) {
    const code = decodeURIComponent(orderMatch[1]);
    const token = String(req.headers['x-order-token'] || '');
    const order = orders.find(
      (item) => item.codigoPublico === code && item.tokenConsulta === token,
    );
    if (!order) {
      res.writeHead(404);
      res.end();
      return;
    }
    sendJson(res, 200, orderStatus(order));
    return;
  }

  // Compatibilidad con consultas basicas de la bandeja del Portal durante QA.
  if (method === 'GET' && url.pathname === '/api/v1/web/orders') {
    sendJson(res, 200, {
      items: orders.map(orderSummary),
      page: 1,
      pageSize: 50,
      total: orders.length,
      totalPages: orders.length > 0 ? 1 : 0,
    });
    return;
  }

  res.writeHead(404, { 'Content-Type': 'application/json' });
  res.end(JSON.stringify({ title: 'Not found' }));
});

server.listen(PORT, HOST, () => {
  console.log(`[qa-mock-api] escuchando en http://${HOST}:${PORT}`);
});
