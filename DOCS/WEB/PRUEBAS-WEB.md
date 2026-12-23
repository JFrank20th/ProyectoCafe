# Pruebas de `pc-web` (Fase 5)

`Web/` usa `node:test` con `tsx` (sin dependencias adicionales ni servicios pagos).
La suite completa se ejecuta con `npm test`; el flujo de compra también puede
lanzarse aislado con `npm run test:e2e`.

## Comandos

```powershell
Set-Location C:\ProyectoCafe\Web
npm run lint
npm run type-check
npm test
npm run test:e2e
npm run build
```

## Cobertura del flujo de pedidos

- **`src/tests/order-flow.e2e.test.ts`** — integración E2E/contrato del flujo
  completo con un `pc-api` falso levantado en `127.0.0.1` y los route handlers BFF
  reales invocados como lo haría el navegador en el mismo origen:
  1. Catálogo inicial por `GET /api/public/products` y carrito con `lib/cart`.
  2. Cambio de precio/stock en el backend y refresco del catálogo por el BFF
     antes de confirmar.
  3. `POST /api/public/orders` con `Idempotency-Key`; el backend recalcula
     precios/envío (COP) y descuenta stock. El carrito solo se vacía tras la
     confirmación.
  4. Reintento con la misma `Idempotency-Key`: respuesta idempotente sin
     duplicar pedido ni stock.
  5. Guardado del token en `sessionStorage` y consulta pública con
     `X-Order-Token` (nunca en la URL), con `Referrer-Policy: no-referrer` y
     `Cache-Control: no-store`.
  6. Simulación del Portal autenticado: el pedido aparece en la bandeja
     administrativa (`GET /api/v1/web/orders`), se cambia a `Confirmado`
     (`POST /api/v1/web/orders/{id}/estado`) y la consulta pública refleja el
     nuevo estado.
  7. Conflicto de stock (`409`) sin crear un pedido nuevo.
  8. Auditoría de tráfico: todas las llamadas del BFF al backend público salen
     sin `Cookie` ni `Authorization`; el BFF nunca invoca `/api/v1/web/*`; las
     llamadas administrativas solo las realiza el cliente del Portal con su
     cookie aislada; el token de consulta no aparece en URLs ni en logs.

  La prueba usa un backend en memoria para ser determinista y no depender de
  Azure SQL ni de servicios externos. La verificación contra el entorno real se
  mantiene en el smoke test de Fase 7.

- **`src/tests/bff-routes.test.ts`** — pruebas de los route handlers BFF con un
  servidor HTTP local:
  - reenvío de `POST /api/public/orders` y `GET /api/public/orders/{code}` a
    `PC_WEB_API_URL`, sin propagar `Cookie`, `Authorization` ni `Set-Cookie`;
  - límite de cuerpo de 64 KiB, tipo JSON, `Idempotency-Key` obligatorio,
    rechazo de origen cruzado, timeout (`504`) y propagación de `409`;
  - token en cabecera `X-Order-Token`, headers de respuesta segura y token
    ausente de logs;
  - rate limit local (`429` con `Retry-After`) para consulta de pedidos;
  - allowlist de query en `GET /api/public/products`.

- **`src/tests/orders.test.ts`** — validación del formulario de checkout,
  cálculo de envío/umbral en COP, construcción del payload, expiración y
  almacenamiento del token, enlace gratuito `wa.me` sin token, parseo de
  errores `400/404/409/429` y paginación del catálogo por el BFF.

- **`src/tests/client-boundary.test.ts`** — verificación estática de que los
  componentes `'use client'` no conocen `PC_WEB_API_URL`, no importan el cliente
  servidor de `pc-api` ni llaman a `/api/public/v1/*`; checkout y seguimiento
  usan el BFF del mismo origen con `credentials: 'omit'`; `next.config.js` no
  emite CORS y define `Referrer-Policy: no-referrer` para `/pedido/*`,
  `/checkout` y `/api/public/*`.

## Notificación de pedidos nuevos

No se usan correos/SMS ni servicios pagos. El pedido queda visible en la
bandeja `/web/pedidos` del Portal y la página `/pedido/[code]` ofrece un enlace
gratuito `wa.me` con una plantilla que solo contiene el código público.

## QA de Fase 6 (animaciones, axe, Lighthouse, seguridad)

La Fase 6 agregó pruebas de navegador con Playwright + axe + Lighthouse y un
backend local de QA (`scripts/qa-mock-api.mjs`) que reproduce el contrato
público sin depender de Azure SQL:

```powershell
npm run qa:e2e
```

- `e2e/purchase.spec.ts`: compra completa desktop y verificación de token fuera
  de URL/logs/terceros.
- `e2e/keyboard.spec.ts`: skip link, drawer con focus trap/`Esc`, header, móvil
  y compra completa en viewport 390×844.
- `e2e/accessibility.spec.ts`: axe WCAG 2.2 AA (7 páginas + drawer + checkout).
- `e2e/animations.spec.ts`: Lenis en desktop, desactivado en táctil y
  `prefers-reduced-motion`, reveals y galería.
- `e2e/security.spec.ts` y `e2e/metadata.spec.ts`: CSP, HSTS,
  `Referrer-Policy: no-referrer`, sin CORS, BFF sin cookies admin, metadatos y
  `noindex` en checkout/pedido.
- `src/tests/security-headers.test.ts`: pruebas unitarias de cabeceras,
  `priority` solo en LCP y BFF endurecido.

Resultado completo, métricas Lighthouse y verificación read-only de Azure en
`DOCS/WEB/QA-FASE-6.md`. La suite unitaria `npm test` tiene 89 pruebas en verde.
