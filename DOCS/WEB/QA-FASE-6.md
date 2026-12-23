# QA, rendimiento y seguridad — Fase 6 (`pc-web`)

- **Fecha:** 22 de diciembre de 2026
- **Alcance:** `Web/` (Next.js App Router), QA con Playwright + axe + Lighthouse, revisión de cabeceras de seguridad, BFF y verificación read-only de Azure.
- **Sin servicios pagos nuevos:** no se agregó Application Insights, CDN/Front Door, WAF, Log Analytics adicional ni ningún recurso facturable. `pc-web` todavía no se despliega (Fase 7).

## 1. Animaciones y movimiento

Se integró `motion` (Framer Motion, `motion/react`) y `lenis` como dependencias de producción de `Web/`.

| Elemento | Implementación | Presupuesto / accesibilidad |
| --- | --- | --- |
| Scroll suave | `src/components/motion/SmoothScroll.tsx` con `lenis` cargado dinámicamente (`import('lenis')`) | Solo en desktop (`min-width: 1024px`), puntero fino y `navigator.maxTouchPoints === 0`; desactivado en táctil y con `prefers-reduced-motion: reduce` (`respectReducedMotion: true`). |
| Reveals | `src/components/motion/Reveal.tsx` y reveals nativos en `Gallery`, `ProductGallery` y carrito | Solo `transform` y `opacity`; `viewport={{ once: true }}`; con `prefers-reduced-motion: reduce` renderiza contenido estático sin opacidad inicial. Fallback `<noscript>` en el layout raíz. |
| Parallax leve | `src/components/motion/Parallax.tsx` aplicado en imágenes editoriales (`SplitFeature`, `FeaturedStory`) | Solo `transform`; desactivado en táctil, pantallas `< 768px` y movimiento reducido. |
| Transiciones de página | `src/components/motion/PageTransition.tsx` | Solo en navegación cliente (no en carga inicial ni sobre el fold); `opacity` + `translateY(6px)`; desactivado con movimiento reducido. |
| Apertura del carrito | `src/components/cart/CartDrawer.tsx` con `AnimatePresence`; badge del header y menú móvil en `Header.tsx` | `opacity` + `translateX`/`translateY`; foco, `Esc`, focus trap y bloqueo de scroll intactos; duración 0 con movimiento reducido. |
| Galería inmersiva | `src/components/editorial/Gallery.tsx` | Scroll horizontal con snap, flechas accesibles, contador, barra de progreso con `scaleX`, reveals; `data-lenis-prevent-horizontal` para scroll anidado. |
| Progreso de lectura | `src/components/editorial/ReadingProgress.tsx` | Barra con `transform: scaleX()` en lugar de animar `width`. |

Reglas de rendimiento aplicadas:

- `priority` queda solo en la imagen LCP de cada página (`Hero`, `PageHero`, primera imagen de `ProductGallery`, portada de `StoryFeatured`/`StoryCard` cuando corresponde). Se retiró `priority` del logo del header. Test estático en `src/tests/security-headers.test.ts`.
- Lenis no entra en el bundle inicial: se importa dinámicamente solo cuando se cumplen las condiciones.
- Nada bloquea el render sobre el fold: `Hero`/`PageHero` no usan reveals de entrada; las animaciones se aplican a secciones inferiores.
- Todo el contenido es visible sin animación (reduced motion, táctil o fallo de chunk de Lenis).

## 2. Cabeceras de seguridad y BFF

Revisado y corregido en `Web/next.config.js` (`poweredByHeader: false`, headers globales `/:path*`):

- `Content-Security-Policy`: `default-src 'self'`, `script-src 'self' 'unsafe-inline'` (sin `unsafe-eval` en producción), `style-src 'self' 'unsafe-inline'`, `img-src 'self' data: blob: https://*.blob.core.windows.net`, `font-src 'self' data:`, `connect-src 'self'`, `object-src 'none'`, `base-uri 'self'`, `form-action 'self'`, `frame-ancestors 'none'`, `upgrade-insecure-requests` en producción.
  - **Nota de riesgo aceptado/documentado:** `'unsafe-inline'` en `script-src` es necesario por los scripts inline de hidratación de Next y el bootstrap de `window.__RUNTIME_ENV__` (runtime-config sin nonce, para conservar ISR/estáticas). No se permite `eval` en producción ni conexiones/frames externos. Si en el futuro se migra el runtime config a un archivo servido por el BFF, se puede endurecer la CSP con hashes/nonces.
  - `'unsafe-inline'` en `style-src` es necesario por atributos `style` de React/Framer Motion.
- `Referrer-Policy: no-referrer` global (además de `/pedido/*`, `/checkout`, `/api/public/*`).
- `Strict-Transport-Security: max-age=31536000; includeSubDomains` en producción.
- `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Permissions-Policy` restrictivo, `Cross-Origin-Opener-Policy: same-origin`, `Cross-Origin-Resource-Policy: same-origin`.
- Sin cabeceras CORS (`pc-web` nunca emite `Access-Control-Allow-Origin`).
- `htmlLimitedBots: /.*/` para que los metadatos de rutas dinámicas (`/tienda`, `/historias`) se rendericen siempre en `<head>` en el HTML inicial y no en streaming dentro del `<body>` (detectado por Lighthouse como `meta-description` ausente de forma intermitente).
- Las respuestas JSON del BFF (`src/lib/server/bff.ts`) incluyen `Cache-Control: no-store`, `Pragma: no-cache`, `Referrer-Policy: no-referrer`, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, CSP `default-src 'none'; frame-ancestors 'none'` y HSTS.
- El BFF nunca reenvía `Cookie`, `Authorization`, `Proxy-Authorization`, `Set-Cookie` ni cabeceras internas al upstream; solo copia `Content-Type` y `Retry-After` de la respuesta upstream.
- Token de pedido: se guarda en `sessionStorage` (`grieta:order-token:v1:<code>`), viaja en la cabecera `X-Order-Token` (nunca en la URL), no aparece en logs del BFF (`bff.ts` no usa `console.*`), no se incluye en enlaces `wa.me` (solo código público) y `Referrer-Policy: no-referrer` evita filtración a terceros.

### Dependencias y auditoría

- Se actualizó `next` de `15.5.12` a **`15.5.31`** (patch de seguridad dentro de la línea 15.5) y se fijó `overrides.next.postcss = 8.5.35`; `sharp` quedó en `0.35.6` vía `npm audit fix`.
- `npm audit --omit=dev` y `npm audit` tras `npm ci`: **0 vulnerabilidades**.
- `Portal/` y `server/api/` no se modificaron en esta fase.

## 3. QA ejecutado

Herramientas añadidas como devDependencies: `@playwright/test`, `@axe-core/playwright`, `lighthouse` (sin costo de servicios). El backend de QA es `Web/scripts/qa-mock-api.mjs` (HTTP local en `127.0.0.1:5199`, implementa el contrato `/api/public/v1/*`); reproduce compra completa, validaciones, stock y consulta con token sin depender de Azure SQL.

### Verificación de build y pruebas unitarias

Comandos ejecutados en `Web/`:

```powershell
npm ci
npm run lint
npm run type-check
npm test
npm run build
```

Resultado: **todo en verde**. `npm test` ejecuta **89 pruebas** (`node:test` + `tsx`), incluyendo el flujo E2E de contrato del Prompt 12, pruebas de BFF/seguridad y la nueva prueba de cabeceras/prioridad LCP.

### Playwright + axe (21 pruebas, 21 en verde)

Script reproducible: `npm run qa:e2e` (levanta mock, compila con `PC_WEB_API_URL` apuntando al mock, inicia `next start` en `127.0.0.1:3020`, corre Playwright y luego Lighthouse).

Cobertura (`Web/e2e/`):

- **Compra completa desktop y móvil** (`purchase.spec.ts`, `keyboard.spec.ts › móvil`): tienda → ficha → agregar al carrito → drawer → checkout → confirmar → `/pedido/[code]`; verifica token en `sessionStorage` fuera de la URL, enlace `wa.me` sin token, pedido creado en el backend de QA, ausencia de cookies/Authorization hacia el upstream y ausencia de peticiones a dominios externos desde la app.
- **Teclado y focus trap** (`keyboard.spec.ts`): skip link, foco inicial en drawer, Tab/Shift+Tab atrapado, `Esc` cierra y devuelve foco al botón que abrió, navegación del header, menú móvil con foco/`Esc`, ancho de drawer ≤ 390 px en móvil.
- **Movimiento** (`animations.spec.ts`): Lenis activo en desktop, reveals con opacidad final > 0.9, galería con flechas y scroll, Lenis desactivado y contenido visible con `prefers-reduced-motion: reduce`, Lenis desactivado en táctil (`maxTouchPoints > 0`).
- **Seguridad** (`security.spec.ts`): CSP/Referrer-Policy/HSTS/anti-framing/sin CORS/sin `X-Powered-By`; `no-store` y `X-Robots-Tag: noindex` en checkout y pedido; BFF con cookies `pc_at`/`pc_csrf` presentes en el navegador no las propaga al backend.
- **Metadatos** (`metadata.spec.ts`): `lang="es-CO"`, descripción, `referrer=no-referrer`, canonical, Open Graph, `noindex` en checkout y pedido.
- **axe WCAG 2.2 AA** (`accessibility.spec.ts`): 7 páginas (`/`, `/origen`, `/historias`, `/historias/[slug]`, `/tienda`, `/tienda/[slug]`, `/legal/privacidad`) + drawer de carrito abierto + checkout vacío. **0 violaciones** con tags `wcag2a`, `wcag2aa`, `wcag21a`, `wcag21aa`, `wcag22aa`.
  - Correcciones aplicadas durante QA: eliminado `aria-label` redundante en tarjetas de producto que ocultaba texto visible; etiquetas de gramaje alineadas con el texto visible (`250 g`); botón de carrito con texto accesible coherente (sin `aria-label` en conflicto); contraste del crédito de imagen corregido (sin `opacity-75`).

### Lighthouse (producción local, mobile)

Reportes JSON en `Web/qa-artifacts/lighthouse/` (carpeta ignorada por git). Resultados con el build de producción de QA:

| Ruta | Performance | Accessibility | Best Practices | SEO | LCP | CLS | TBT |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `/` | 100 | 100 | 100 | 100 | 1.1 s | 0.002 | 70 ms |
| `/origen` | 99 | 100 | 100 | 100 | 1.1 s | 0 | 120 ms |
| `/historias` | 100 | 100 | 100 | 100 | 1.1 s | 0 | 50 ms |
| `/historias/[slug]` | 100 | 100 | 100 | 100 | 0.9 s | 0 | 60 ms |
| `/tienda` | 100 | 100 | 100 | 100 | 1.1 s | 0 | 40 ms |
| `/tienda/[slug]` | 99 | 100 | 100 | 100 | 0.9 s | 0 | 140 ms |

Presupuesto JS del build con catálogo mock (`next build`): **103 kB First Load JS compartido**; rutas entre 117 kB (`/carrito`), 123 kB (`/checkout`), 150–159 kB (catálogo/ficha/historias). Lenis se carga aparte solo en desktop.

### Cold start y carga local

- `next start` local quedó listo en **~0,65–0,81 s** en las ejecuciones de QA (build de producción, mock local).
- El primer acceso en Azure (cold start de `pc-web` + `pc-api` + auto-pausa de SQL) **queda pendiente de Fase 7** porque `pc-web` aún no está desplegada. Comandos de verificación en el runbook de Fase 7; expectativa documentada en `PLAN-PC-WEB.md` §3.2 y §8.

## 4. Verificación read-only de Azure (sin cambios de infraestructura)

Se ejecutaron consultas de lectura con la suscripción `Azure subscription 1` (`fe111718-3dfb-477b-a126-3f492091bf75`) y `rg-proyectocafe-prod`:

| Elemento | Resultado | Estado |
| --- | --- | --- |
| Inventario (`az resource list`) | `log-proyectocafe-prod`, `cae-proyectocafe-prod`, `pc-api`, `pc-portal`, `storagecoffedev`. Sin ACR, Key Vault, App Insights, Front Door, WAF, Redis, Functions ni Jobs. `pc-web` aún no desplegada (Fase 7). | OK |
| Log Analytics | Workspace `log-proyectocafe-prod`: SKU `PerGB2018`, retención 30 días, cuota diaria `0.1 GB` (`RespectQuota`). Consumo `Usage` últimos 30 días: **20,994 MB / 49 registros**; sin datos en la ventana reciente; muy por debajo del límite. Sin diagnostic settings ni Application Insights. | OK |
| Presupuesto | `presupuesto-proyectocafe-prod` configurado (1 USD/mes, ámbito RG, notificaciones **60 / 80 / 100 % actual** y **100 % previsto** habilitadas por correo `joya1028@gmail.com`). `currentSpend = 2,857 USD` y `forecastSpend = 4,329 USD` corresponden al cargo histórico de Container Registry (ACR retirado, documentado en fases anteriores), no a recursos nuevos. | Configurado; revisar que el cargo histórico no genere alertas falsas recurrentes |
| Cost Management (MonthToDate) | `Container Registry: 2.856998 USD` (histórico); `Log Analytics: 0.0 USD`; sin Storage facturable al corte. | OK |
| Alertas de Log Analytics 60/80 % y Storage | No existen `scheduledQueryRules` ni `actionGroups` (consulta ARM: listas vacías). Están **pendientes por política $0** de aprobación explícita por posible cargo de Azure Monitor; comandos exactos en `DOCS/WEB/ALERTAS-COSTOS-PENDIENTES.md`. | Pendiente de aprobación (no bloquea Fase 6) |
| Storage `storagecoffedev` | `StorageV2` / `Standard_LRS` / `Hot`, `AllowSharedKeyAccess=false`, `AllowBlobPublicAccess=true`, TLS 1.2. | OK |
| Container Apps | `pc-api` y `pc-portal`: `minReplicas=0`, CPU 0.5 / 1 GiB. `pc-web` se desplegará con 0/1 en Fase 7. | OK |

Comandos usados (read-only) para reproducir la verificación de Azure:

```powershell
az resource list -g rg-proyectocafe-prod -o table
az monitor log-analytics workspace show -g rg-proyectocafe-prod -n log-proyectocafe-prod `
  --query "{sku:sku.name,retention:retentionInDays,quota:workspaceCapping.dailyQuotaGb,status:workspaceCapping.dataIngestionStatus}" -o json
az rest --method get --url "https://management.azure.com/subscriptions/fe111718-3dfb-477b-a126-3f492091bf75/resourceGroups/rg-proyectocafe-prod/providers/Microsoft.Consumption/budgets/presupuesto-proyectocafe-prod?api-version=2023-05-01" -o json
az monitor metrics list --resource (az monitor log-analytics workspace show -g rg-proyectocafe-prod -n log-proyectocafe-prod --query id -o tsv) --metric "Ingestion Volume" --interval PT1H --aggregation Total -o json
```

## 5. Pendientes explícitos para Fase 7

1. Ejecutar smoke test real contra Azure (`pc-web` + `pc-api` + SQL) y medir cold start de las tres apps; documentar tiempos de primer acceso.
2. Crear alertas de Log Analytics 60/80 % y Storage solo si se aprueba el posible cargo de Azure Monitor (o se confirma franquicia); mientras tanto, la cuota diaria ya limita la ingesta y el presupuesto notifica.
3. Confirmar en producción que el FQDN de `pc-web` no recibe `Access-Control-Allow-Origin` del API administrativo y que no existen cookies `pc_at`/`pc_csrf` en el dominio público.
4. Opcional (requiere decisión): endurecer CSP con hashes/nonces si se externaliza el runtime config.

## 6. Reproducir el QA

```powershell
Set-Location C:\ProyectoCafe\Web
npm ci
npm run lint
npm run type-check
npm test
npm run build
npm run qa:e2e   # build con mock + Playwright + axe + Lighthouse
```

Requisitos de QA: Google Chrome instalado (o `PLAYWRIGHT_CHANNEL=chromium` con `npx playwright install chromium`). Reportes en `Web/qa-artifacts/` (ignorada por git).
