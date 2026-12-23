# ADR-001 — Arquitectura de `pc-web` (sitio público de Grieta Café)

- **Estado:** aceptado (Fase 1 del plan `DOCS/PLAN-PC-WEB.md`)
- **Fecha:** 22 de diciembre de 2026
- **Alcance:** aplicación `pc-web` en `Web/`, su despliegue en
  `cae-proyectocafe-prod` y su relación con `pc-api`, `pc-portal` y
  `storagecoffedev`.
- **Fuente de verdad:** `DOCS/PLAN-PC-WEB.md` §1, §3.2, §3.3 y Fase 1.

## Contexto

ProyectoCafe ya opera un backend .NET (`server/api` → `pc-api`) y un portal
administrativo Next.js (`Portal/` → `pc-portal`) en Azure Container Apps con
imágenes públicas de Docker Hub, secretos propios de Container App y una
política de costo Azure $0 estricta. Se necesita un sitio público de marca
Grieta Café (`pc-web`) para editorial, catálogo y pedidos sin pasarela de pago,
sin compartir la sesión administrativa y sin introducir recursos facturables.

## Decisiones

| Tema | Decisión |
| --- | --- |
| **Repositorio** | Monorepo actual con `pc-web` como app hermana en `Web/`. Proyecto npm independiente (sin npm workspaces), con `Dockerfile`, scripts y pipeline propios. `Portal/` conserva MUI + Tailwind. Los cambios entre API, Portal y Web son atómicos en un mismo repo. |
| **Marca** | Misma identidad **Grieta**, extendida en clave editorial. Se reutilizan paleta oficial, Fraunces/Montserrat/Bricolage Grotesque, logotipos, iconos y patrones de `Portal/`. `Web/src/brand/tokens.ts` es espejo de `Portal/src/brand/tokens.ts` con test de paridad en CI; `Portal/src/brand/tokens.ts` es la fuente de verdad. |
| **Almacenamiento** | Única excepción aprobada de costo: recrear `storagecoffedev` (`StorageV2`, `Standard_LRS`, tier `Hot`) en Fase 2. Contenedor `web-media` de lectura pública anónima sin listado; escritura solo desde `pc-api` con identidad administrada de sistema y rol `Storage Blob Data Contributor` acotado al contenedor, sin clave de cuenta ni `storage-connection-string`. |
| **Pagos MVP** | Pedido sin pasarela. `MetodoPago`: Contraentrega, Transferencia, CoordinarPorWhatsApp. El pedido nace pendiente de pago y el operador lo confirma en el Portal. La pasarela queda para Fase 8 con aprobación separada por comisiones. |
| **Pedidos ↔ operación** | Aislado en el esquema `Web` y conversión manual. `PedidoPublico` es propio de `pc-web`; el MVP no escribe en `Ventas`/`Inventario`. `VentaId` queda nullable para una conversión explícita del operador. El stock público (`StockPublico`) es independiente del inventario operativo; `LoteCafeId` es solo trazabilidad de lectura. |
| **Dominio y CORS** | FQDN de Azure por ahora (`pc-web.<defaultDomain>`) con certificado gestionado por ACA (gratuito). `pc-api` conserva su allowlist CORS **solo para `pc-portal`**; las llamadas del navegador de `pc-web` pasan por route handlers BFF de Next en el mismo origen. `pc-web` **nunca** se agrega a `Cors__AllowedOrigins` ni comparte cookies de administración. Dominio propio en Fase 7 como cambio de configuración, con DNS externo o sin costo (Azure DNS requeriría aprobación). |
| **Sesión admin** | Aislada de `pc-web`: las cookies `pc_at`/`pc_csrf` del Portal/API no se comparten con el dominio público. El navegador de `pc-web` solo habla con su propio origen (Server Components/ISR y BFF); el BFF no reenvía cookies de administración. |
| **Costos Azure** | Política $0 estricta con la única excepción de Storage. Prohibido crear o habilitar ACR, Key Vault, Application Insights, Front Door/CDN, WAF, API Management, Redis, Azure DNS, ACS Email/SMS, Defender for Storage, diagnostic settings de Storage, private endpoints, réplicas dedicadas o cualquier recurso/servicio facturable sin aprobación explícita. `minReplicas=0`, `maxReplicas=1` inicial en `pc-web`, presupuesto/alertas de costo y revisión de Cost Management en cada fase. |
| **Envíos y moneda** | Colombia, COP, envío nacional. Totales en COP (`es-CO`). Tarifa plana y umbral de envío gratis configurables en `AjusteSitio`; recogida opcional. Sin transportadoras en el MVP. Habeas Data (Ley 1581 de 2012). |
| **Idioma** | MVP solo en español; el Portal conserva sus 4 idiomas. Multi-idioma de `pc-web` queda post-MVP. |
| **Catálogo** | Precios y stock públicos propios, independientes de `PrecioVenta` y del inventario operativo. El vínculo a lote es opcional y de solo lectura. |
| **Cuentas de cliente** | Compra como invitado. Consulta de pedido por código + token opaco con expiración y `Referrer-Policy: no-referrer`. Sin registro/login en `pc-web`. |
| **Infraestructura** | `pc-web` en `cae-proyectocafe-prod` como Container App: Docker Hub público `frank12th/pc-web:<sha>`, `minReplicas=0`, `maxReplicas=1` (MVP), `0.5 CPU / 1 Gi`, ingress externo `443 → 3000`, imagen multi-etapa `node:22-slim` con `output: 'standalone'` y usuario no root. La concesión gratuita de Container Apps es compartida por suscripción (detalle en §3.3). |
| **Configuración runtime** | `PC_WEB_API_URL`, `PC_WEB_PUBLIC_ORIGIN` y `APP_NAME` se inyectan al contenedor (patrón runtime-config del Portal). La misma imagen sirve en local, QA y producción; no se usan `NEXT_PUBLIC_*` para valores que cambian por entorno. |
| **Probes** | `GET /api/health` propio de Next (no depende de `pc-api`) para liveness/readiness HTTP y startup TCP en `3000`. |

## Arquitectura de despliegue y consumo

- `pc-web` es una Container App externa en `cae-proyectocafe-prod`, puerto
  interno `3000`. Dockerfile multi-etapa con salida `standalone`, usuario no
  root y variables de runtime.
- El navegador nunca llama directamente a `pc-api`:
  - lecturas en Server Components/ISR usando `PC_WEB_API_URL`;
  - interacciones de cliente (`POST /orders`, consulta de pedido) mediante route
    handlers BFF de Next (`Web/src/app/api/...`), que reenvían al backend sin
    propagar cookies de administración ni emitir CORS.
- `pc-web` no emite cabeceras CORS (el navegador usa su propio origen). `pc-api`
  mantiene su allowlist exacta con solo `pc-portal`; cualquier verificación de
  que un origen `pc-web` no recibe `Access-Control-Allow-Origin` en endpoints
  administrativos forma parte de las pruebas de seguridad (Fase 2/7).
- En reposo el cómputo es $0 con `minReplicas=0`. En activo se comparte la
  concesión gratuita de Container Apps por suscripción (`180 000 vCPU-s`,
  `360 000 GiB-s`, `2 millones de solicitudes/mes`): con `0.5 vCPU / 1 GiB`
  equivalen a ~100 horas de una réplica al mes para todas las apps. `maxReplicas=1`
  limita la exposición.
- La cuota compartida de Log Analytics (`0.1 GB/día ≈ 3 GB/mes`) se cuida con
  logs mínimos de Next, sin registro por request y sin Application Insights. La
  franquicia de `5 GB/mes` es por cuenta de facturación.
- El primer acceso tras inactividad puede tardar por cold start de `pc-web` +
  `pc-api` + auto-pausa de Azure SQL; páginas estáticas/ISR, imágenes
  pre-generadas y JS de cliente mínimo reducen el impacto. Verificar el retardo
  real de auto-pausa de SQL (mínimo documentado de Azure SQL serverless: 15 min)
  antes de fijar expectativas de UX.
- CI/CD: job `web` obligatorio en CI (`lint`, `type-check`, `test`, `build` en
  `Web/`) agregado a `ci-success`; `deploy` publica
  `frank12th/pc-web:${GITHUB_SHA}` y `:latest`, guarda la imagen previa, actualiza
  `pc-web` después de `pc-api`/`pc-portal` y verifica `/api/health`.
- Impacto fuera de Azure: minutos extra de GitHub Actions (posible costo en repo
  privado) y pulls/push a Docker Hub (límites de cuentas gratuitas/anónimas). No
  crear ACR como respuesta; cualquier registro alternativo requiere aprobación.

## Política de costos Azure (§3.3) y guardrails

> **Regla:** ningún recurso, servicio o configuración que genere cobro en Azure
> puede crearse, habilitarse o quedar activo sin aprobación explícita. La única
> excepción aprobada es `storagecoffedev`, mantenida en su costo mínimo. Las
> alertas de presupuesto **no son un tope de gasto**: solo notifican.

| Ámbito | Regla y control |
| --- | --- |
| **Container Apps** | `minReplicas=0` y `maxReplicas=1` en `pc-web` durante el MVP. Prohibido plan dedicado/workload profiles o `minReplicas>0`. Alertas de presupuesto/consumo por correo (evitar SMS/voz no aprobados). Revisar consumo real de `pc-api`, `pc-portal` y `pc-web` contra la concesión gratuita compartida en cada fase. |
| **Log Analytics** | Retención 30 días y cuota diaria `0.1 GB`. Alertas al 60 % y 80 % de la cuota; al alcanzarla se deja de ingerir (no es límite de facturación). Prohibidos Application Insights, diagnostic settings de Storage hacia Log Analytics, logs por request y niveles `Debug` en producción. Verificar la franquicia de `5 GB/mes` por cuenta de facturación. |
| **Storage (única excepción)** | `StorageV2`, `Standard_LRS`, sin GRS/ZRS ni replicación de objetos. Tier `Hot` por defecto para imágenes públicas (`Cool` solo con permanencia mínima de 30 días y cargos por lectura; nunca `Archive`). Sin versionado, snapshots ni soft delete no acotado. Lifecycle para huérfanos/variantes antiguas, limpieza al despublicar/eliminar, descarte de originales, máximo 8 MB por carga y hasta 4 tamaños × 2 formatos (WebP/AVIF) por imagen. Alertas de capacidad, operaciones, egress y presupuesto. Prohibidos static website, CDN/Front Door, Defender for Storage, diagnostic settings, private endpoints/Private Link y claves de larga duración. Egress gratuito ~100 GB/mes a nivel de suscripción; el exceso se cobra. |
| **Azure SQL** | Usar solo la base gratuita existente `coffee.dev` (`100 000 vCore-s/mes`, `32 GB` datos, `32 GB` backup); no crear servidor/base/copia ni escalar sin verificar que no cobra. Confirmar auto-pausa al agotar la oferta y monitorear consumo. |
| **Servicios prohibidos** | ACR, Key Vault, Application Insights, Front Door/CDN, WAF, Application Gateway, API Management, Redis, Azure DNS nuevo, ACS Email/SMS, SendGrid/WhatsApp Business API, Logic Apps, Functions adicionales, Container Apps Jobs, Defender for Storage, Private Endpoints y cualquier recurso/servicio de red o gestión con tarifa. Si algo lo exige, se documenta como excepción con costo estimado y aprobación separada. |
| **Gobernanza** | Presupuesto mensual a nivel de suscripción/grupo de recursos con alertas por correo; revisión de Cost Management y de `az resource list` en cada fase; `what-if` antes de cada despliegue Bicep verificando que no aparezcan recursos de pago. Etiquetar `pc-web` y `storagecoffedev` para atribuir costo. |
| **Costos no Azure** | Minutos de GitHub Actions (repo privado), límites de pull de Docker Hub, licencia de ImageSharp (Six Labors Split License: verificar umbral de ingresos o usar alternativa permisiva). No son cargos de Azure, pero deben considerarse. |

## Alcance de `pc-web`

**Dentro del alcance del MVP:**

- Sitio editorial público en español (`/`, `/origen`, `/historias`,
  `/historias/[slug]`, `/tienda`, `/tienda/[slug]`, `/carrito`, `/checkout`,
  `/pedido/[code]`, `/legal/[slug]`) con SEO (`sitemap.xml`, `robots.txt`,
  Open Graph, JSON-LD), accesibilidad WCAG 2.2 AA y rendimiento cuidado.
- Consumo de la API pública `/api/public/v1/*` desde servidor/ISR y BFF del mismo
  origen; catálogo público, historias y pedidos sin pasarela de pago.
- Carrito en cliente, checkout ligero, creación de pedido con idempotencia y
  descuento atómico de `StockPublico`, consulta de pedido con token opaco.
- Imágenes optimizadas almacenadas en `web-media` (`storagecoffedev`) y servidas
  con cache inmutable; subida y gestión desde el Portal (Fase 3).
- `GET /api/health` propio, variables de runtime, imagen standalone no root,
  Container App `pc-web` en `infra/main.bicep`, job `web` de CI y `deploy` con
  verificación y rollback por imagen.
- Documentación operativa: este ADR, `infra/README.md`, `DOCS/ENV.md`,
  `DOCS/DESPLIEGUE-AZURE.md`, `README.md` y estado de alertas de costo.

**Fuera del alcance del MVP (requiere fase/aprobación posterior):**

- Pasarela de pago, conversión automática de pedido a venta y reserva
  automática de inventario operativo.
- Registro/login de clientes, reseñas, cupones, newsletter, analítica de
  terceros, multi-idioma y biblioteca centralizada de medios.
- CDN/Front Door, dominio propio con Azure DNS, correo transaccional (ACS,
  SendGrid), WhatsApp Business API, Redis, ACR, Key Vault, Application Insights,
  Functions/Logic Apps y cualquier recurso facturable no aprobado.
- Cambios en `server/api/` o `Portal/` en la Fase 1: esta fase solo agregará
  `Web/`, infraestructura, CI, Compose y documentación.

## Consecuencias

- **Positivas:** despliegue reproducible y de bajo costo; sesión admin y
  navegador público quedan aislados; la misma imagen sirve en todos los entornos;
  la allowlist CORS administrativa no se amplía; el pipeline valida la app web
  antes de desplegar.
- **Costos/riesgos asumidos:** cold start y dependencia de la concesión gratuita
  compartida; límites de Docker Hub/GitHub Actions; necesidad de vigilancia de
  costos y de alertas (presupuesto y Log Analytics); `storagecoffedev` queda como
  excepción controlada a partir de Fase 2.
- **Verificación mínima:** build/lint/test de `Web/`, `az bicep build`, `what-if`
  sin recursos de pago, `docker build` local si hay Docker, revisión de
  inventario y `git diff` sin secretos.

## Referencias

- `DOCS/PLAN-PC-WEB.md` §1, §3.2, §3.3, §5 (caché y seguridad) y Fase 1.
- `DOCS/WEB/ALERTAS-COSTOS-PENDIENTES.md` — estado y comandos de alertas.
- `infra/main.bicep`, `infra/README.md`, `.github/workflows/ci.yml`,
  `compose.yaml`.
- `DOCS/ENV.md` y `DOCS/DESPLIEGUE-AZURE.md`.
