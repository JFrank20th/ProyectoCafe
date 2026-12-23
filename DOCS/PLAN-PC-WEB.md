# Plan maestro — `pc-web` · Grieta Café

**Estado:** propuesto para aprobación (revisión de costos y seguridad incorporada; 22 de diciembre de 2026)
**Alcance:** nueva aplicación web pública `pc-web` para Grieta Café, su backend en `pc-api` y su administración en `pc-portal`.
**Fuente de verdad de marca:** `Portal/src/brand/tokens.ts` y `DOCS/MARCA/`.
**Política de costos Azure:** costo $0 estricto; única excepción aprobada: Azure Storage (`storagecoffedev`) con la configuración mínima de la sección 3.3.

> Convención: cada tarea accionable está como checklist (`- [ ]`). Al cerrar una fase se marcan como `- [x]` en este archivo y se redacta el prompt de la fase siguiente en `DOCS/WEB/`.

---

## 1. Decisiones acordadas

| Tema | Decisión | Consecuencia |
|---|---|---|
| **Repositorio** | Monorepo actual con `pc-web` como app hermana en `Web/` | Proyecto npm independiente (sin npm workspaces), Dockerfile y pipeline propios. `Portal/` conserva su stack (MUI + Tailwind). Cambios API/Portal/Web atómicos. |
| **Marca** | Misma identidad **Grieta**, extendida en clave editorial | Se reutilizan paleta oficial, Fraunces/Montserrat/Bricolage, logotipos, iconos y patrones existentes. `Web/src/brand/tokens.ts` es espejo de `Portal/src/brand/tokens.ts` con test de paridad. |
| **Almacenamiento** | Recrear `storagecoffedev` (`StorageV2`, `Standard_LRS`) como única excepción de costo | Contenedor `web-media` (lectura pública, sin listado). Escritura solo desde `pc-api` mediante identidad administrada de sistema con rol `Storage Blob Data Contributor` acotado al contenedor (sin clave de cuenta ni `storage-connection-string`). Tier, lifecycle, límites y limpieza de huérfanos en §3.3. |
| **Pagos MVP** | Pedido sin pasarela | `MetodoPago`: Contraentrega, Transferencia, CoordinarPorWhatsApp. El pedido nace pendiente de pago y el operador lo marca/confirma desde el Portal. Pasarela en Fase 8. |
| **Pedidos ↔ operación** | Aislado + conversión manual | `PedidoPublico` vive en el esquema `Web`. Cero escrituras en `Ventas`/`Inventario` en el MVP. `VentaId` nullable para una futura acción explícita "Convertir en venta". Stock público en `ProductoPublicoVariante.StockPublico`; `LoteCafeId` es solo trazabilidad de lectura. |
| **Dominio y CORS** | FQDN de Azure por ahora; CORS acotado | `pc-web.<defaultDomain>` con certificado gestionado por ACA (gratuito). `pc-api` conserva su allowlist CORS **solo para `pc-portal`**; las llamadas de navegador de `pc-web` pasan por route handlers BFF de Next (mismo origen). `pc-web` nunca se agrega a `Cors__AllowedOrigins` ni comparte cookies de administración. Dominio propio en Fase 7 como cambio de configuración, con DNS fuera de Azure o sin costo. |
| **Sesión admin** | Aislada de `pc-web` | Cookies `pc_at`/`pc_csrf` del Portal/API no se comparten con el dominio público. El navegador de `pc-web` solo habla con su propio origen (BFF). Ver §5 Caché y seguridad. |
| **Costos Azure** | Política $0 estricta con una excepción | Prohibido crear o habilitar ACR, Key Vault, Application Insights, Front Door/CDN, WAF, API Management, Redis, Azure DNS, ACS Email/SMS, Defender for Storage, diagnostic settings de Storage, private endpoints, réplicas dedicadas o cualquier recurso/servicio facturable sin aprobación explícita. `minReplicas=0`, `maxReplicas=1` inicial en `pc-web`, presupuesto/alertas de costo desde Fase 1 y revisión de Cost Management en cada fase. Detalle en §3.3. |
| **Envíos y moneda** | Colombia, COP, envío nacional | Totales en COP (`es-CO`). Tarifa plana de envío y umbral de envío gratis configurables en `AjusteSitio`; recogida opcional. Sin integración con transportadoras en el MVP. Habeas Data (Ley 1581 de 2012). |
| **Idioma** | MVP solo en español | El Portal mantiene sus 4 idiomas; `pc-web` multi-idioma queda en post-MVP. |
| **Catálogo** | Precios y stock públicos propios | Independientes de `PrecioVenta` y del inventario operativo. El vínculo a lote es opcional y de solo lectura. |
| **Cuentas de cliente** | Compra como invitado | Consulta de pedido por código + token opaco. Sin registro/login en `pc-web`. |
| **Infraestructura** | `pc-web` en `cae-proyectocafe-prod` | Docker Hub público `frank12th/pc-web:<sha>`, `minReplicas=0`, `maxReplicas=1` (MVP), `0.5 CPU / 1 Gi`, ingress externo `443 → 3000`. La concesión gratuita de Container Apps es compartida por suscripción; ver §3.3. |

---

## 2. Punto de partida verificado en el repositorio

- **Backend (`server/api`):** .NET 10, Clean Architecture real (`Domain` / `Application` / `Infrastructure` / `API`), Minimal APIs bajo `/api/v1/...`, EF Core + SQL Server (`coffee.dev`), JWT por cookie HttpOnly `pc_at` + CSRF para autenticados, catálogo de permisos derivado de los endpoints (`PermissionCatalogService`), NLog, health checks `/health` y `/health/ready`.
- **Frontend administrativo (`Portal/`):** Next.js 15.5.12, React 19.2.4, TypeScript 5.9.3, Tailwind 3.4.19 + MUI 7. Build estricto: `lint`, `type-check`, `test` (node test + tsx) y `build`.
- **Infraestructura:** `rg-proyectocafe-prod` / `cae-proyectocafe-prod`; `infra/main.bicep` y `infra/modules/container-app.bicep`; `minReplicas=0`; sin ACR ni Key Vault; Log Analytics `log-proyectocafe-prod` con cuota diaria `0.1 GB`; SQL gratuito con auto-pausa (verificar retardo configurado: el mínimo documentado de Azure SQL serverless es 15 min; no asumir 60 s sin comprobarlo). CI/CD en `.github/workflows/ci.yml` (build, migración idempotente, push a Docker Hub, `az containerapp update`, verificación Healthy).
- **Marca:** `Portal/src/brand/tokens.ts` es la fuente de verdad. Colores: Ocre `#CC8B3F`, Arena `#D1C4A1`, Oliva `#333C24`, Café `#533C2F`, Hueso `#E9E6DC`, Ámbar `#D98B36` (acento de acción), apoyo Tinta `#2E3111`, Crema `#DACCB1`, Paper `#FBF8F1`. Fuentes variables OFL en `Portal/src/assets/fonts/{fraunces,montserrat,bricolage-grotesque}`. Logos, iconos, patrones y exportes en `Portal/public/brand/`.
- **Hallazgo resuelto:** `storagecoffedev` fue eliminada según `README.md` y `DOCS/DESPLIEGUE-AZURE.md`; se recrea en la Fase 2 como única excepción de costo aprobada y con los controles de §3.3. No debe recrearse ningún otro recurso retirado (ACR, Key Vault, asignaciones `AcrPull`/Key Vault, etc.). La única identidad administrada nueva será la de `pc-api` para acceder a `web-media` con alcance mínimo; no crear identidades ni roles adicionales.
- **Nota de nomenclatura:** el dominio existente está en español (`LoteCafeTerminado`, `Venta`, `PrecioVenta`). Las nuevas entidades usan nombres en español (entre paréntesis el equivalente en inglés propuesto originalmente).

---

## 3. Arquitectura y estructura del repositorio

### 3.1 Estructura

```text
C:\ProyectoCafe
├─ Portal/                     # pc-portal (MUI + Tailwind; solo se agrega la sección Web en Fase 3)
├─ Web/                        # pc-web (NUEVO: Next.js 15 + Tailwind + Radix; sin MUI)
│  ├─ src/app/                 # App Router (páginas + route handlers BFF en api/)
│  ├─ src/components/          # editorial/, shop/, ui/, motion/
│  ├─ src/lib/                 # runtime-config, api client, bff, cart, seo
│  ├─ src/brand/               # tokens espejo de Portal/src/brand
│  ├─ src/assets/fonts/        # Fraunces, Montserrat, Bricolage Grotesque + OFL
│  ├─ public/brand/            # logos, iconos, patrones y exportes de Grieta
│  ├─ Dockerfile               # output: standalone
│  └─ package.json             # proyecto npm independiente (sin workspaces)
├─ server/api/                 # pc-api (se agrega la capa Web en Fase 2)
├─ infra/                      # pc-web en main.bicep (sin agregar pc-web al CORS global)
├─ .github/workflows/ci.yml    # job web + deploy pc-web
├─ compose.yaml                # servicio web local opcional
└─ DOCS/
   ├─ PLAN-PC-WEB.md           # este archivo
   └─ WEB/                     # ADR, prompts de ejecución y runbook
```

### 3.2 Despliegue y consumo

- `pc-web` como Container App en `cae-proyectocafe-prod`, ingress externo `443 → 3000`, `minReplicas=0`, `maxReplicas=1` en el MVP (revisable solo con datos de consumo y aprobación), `0.5 CPU / 1 Gi`, imagen `index.docker.io/frank12th/pc-web:<sha>`.
- `next.config.js` con `output: 'standalone'`; imagen Alpine/slim multi-etapa, usuario no root.
- **Configuración en runtime:** `PC_WEB_API_URL`, `PC_WEB_PUBLIC_ORIGIN` y `APP_NAME` se inyectan al contenedor (patrón `runtime-config` del Portal); la misma imagen sirve para local, QA y producción. No usar variables `NEXT_PUBLIC_*` para valores que cambian por entorno.
- **CORS y BFF:** `pc-web` no emite cabeceras CORS. El navegador nunca llama directamente a `pc-api`: las lecturas se hacen en Server Components/ISR y las interacciones de cliente (`POST /orders`, consulta de pedido) usan route handlers BFF de Next (`Web/src/app/api/.../route.ts`) que reenvían la petición a `pc-api`. Así `pc-api` no necesita agregar el origen de `pc-web` a su allowlist global (que es de administración) y no se comparten cookies `pc_at`/`pc_csrf` con el dominio público.
- **Probes:** `GET /api/health` propio de Next (no depende de la API) + TCP 3000.
- **Costos:** en reposo el cómputo es $0 con `minReplicas=0`; en activo consume la concesión gratuita **compartida por suscripción** de Container Apps (`180 000 vCPU-s`, `360 000 GiB-s`, `2 millones de solicitudes`/mes). Con `0.5 vCPU / 1 GiB` eso equivale a ~100 horas de una réplica al mes para todas las apps; `maxReplicas=1` limita la exposición. La cuota compartida de **Log Analytics (0.1 GB/día ≈ 3 GB/mes)** se cuida con logs de Next mínimos, sin registro por request y sin Application Insights. La franquicia de Log Analytics (`5 GB/mes`) es por cuenta de facturación y compartida por todos los workspaces. La única excepción de costo es Storage (ver §3.3).
- **Cold start:** páginas estáticas/ISR, imágenes pre-generadas y JS de cliente mínimo. El primer acceso tras inactividad puede tardar por el arranque de `pc-web` + `pc-api` + auto-pausa de SQL. El retardo de auto-pausa de SQL debe verificarse en el entorno antes de fijar expectativas de UX.
- **CI/CD:** job `web` en CI; deploy construye y publica `frank12th/pc-web:${SHA}` y `:latest`, actualiza `pc-web` después de `pc-api` y `pc-portal`, y verifica `/api/health`. Incrementa minutos de GitHub Actions (posible costo en repo privado) y pulls a Docker Hub; no crear ACR como respuesta a límites de Docker Hub.

### 3.3 Política de costos Azure y guardrails

> **Regla:** ningún recurso, servicio o configuración que genere cobro en Azure puede crearse, habilitarse o quedar activo sin aprobación explícita. La **única excepción aprobada** es la cuenta de Azure Storage `storagecoffedev`, que debe mantenerse en el costo mínimo posible. Las alertas de presupuesto **no son un tope de gasto**: solo notifican.

| Ámbito | Regla y control |
|---|---|
| **Container Apps** | Mantener `minReplicas=0` y `maxReplicas=1` en `pc-web` durante el MVP. Prohibido cambiar a plan dedicado/workload profiles o `minReplicas>0`. Configurar alertas de presupuesto/consumo (Azure Budgets con notificación por correo; evitar SMS/voz si no están aprobados). Revisar consumo real de `pc-api`, `pc-portal` y `pc-web` contra la concesión gratuita compartida en cada fase. |
| **Log Analytics** | Mantener retención 30 días y cuota diaria `0.1 GB`. Configurar alertas al 60 % y 80 % de la cuota; al alcanzarla se dejan de ingerir logs (no es un límite de facturación). Prohibido Application Insights, diagnostic settings de Storage hacia Log Analytics, logs por request y niveles `Debug` en producción. Verificar la franquicia de `5 GB/mes` por cuenta de facturación y que no haya otros orígenes compitiendo. |
| **Storage (única excepción)** | Cuenta `StorageV2`, `Standard_LRS`, sin GRS/ZRS, sin replicación de objetos. Tier definido y justificado (`Hot` por defecto para imágenes públicas; `Cool` solo si se asume permanencia mínima de 30 días y cargos por lectura; no usar `Archive`). Sin versionado, sin snapshots y sin soft delete salvo que se acote y se calcule el costo de retención. Lifecycle para borrar blobs huérfanos/variantes antiguas; eliminar los blobs al despublicar/eliminar producto o historia; descartar originales tras generar variantes; tope de variantes por imagen. Alertas de capacidad, operaciones y salida de datos. Prohibidos: static website, CDN/Front Door, Defender for Storage (prueba de 30 días que luego factura), diagnostic settings, private endpoints/Private Link, y claves de cuenta de larga duración. Egress: primeros ~100 GB/mes gratuitos a nivel de suscripción; el exceso se cobra. |
| **Azure SQL** | Usar únicamente la base gratuita existente `coffee.dev`; no crear servidor, base, copia de backup ni escalar de tier sin verificar que no genera cobro (la oferta gratuita tiene `100 000 vCore-s/mes`, `32 GB` de datos y `32 GB` de backup). Confirmar que al agotar la oferta la base se auto-pausa y no escala a un nivel facturable. Monitorear consumo; el spam o tráfico público puede agotar la cuota y causar indisponibilidad (no cobro automático). |
| **Servicios prohibidos** | ACR, Key Vault, Application Insights, Azure Front Door/CDN, WAF, Application Gateway, API Management, Azure Cache for Redis, Azure DNS nuevo (usar DNS externo o ya existente), Azure Communication Services Email/SMS, SendGrid/WhatsApp Business API, Logic Apps, Functions adicionales, Container Apps Jobs, Defender for Storage, Private Endpoints y cualquier recurso de red/servicio gestionado con tarifa. Si un requerimiento exige uno de estos, se documenta como excepción con costo estimado y aprobación separada. |
| **Gobernanza** | Presupuesto mensual a nivel de suscripción/grupo de recursos con alertas por correo; revisión de Cost Management y del inventario (`az resource list`) en cada fase; `what-if` antes de cada despliegue Bicep verificando que no aparezcan recursos de pago. Etiquetar `pc-web` y `storagecoffedev` para atribuir costo. |
| **Costos no Azure** | GitHub Actions (minutos extra en repo privado), Docker Hub (límites de pull), licencia de ImageSharp (Six Labors Split License; verificar umbral de ingresos o usar alternativa permisiva). No son cargos de Azure, pero deben considerarse en la decisión. |

---

## 4. Diseño UI/UX y dirección de arte

### Concepto

**"Grieta Café — revista de una micro-tostaduría de autor".** La web se lee como un cuaderno de origen y tueste, no como un e-commerce genérico. El comercio aparece como consecuencia del relato: primero el territorio, la finca y las personas; después el microlote con su ficha de cata y su compra.

### Paleta y roles

Fuente de verdad: `Portal/src/brand/tokens.ts`.

| Rol | Token | Hex | Uso |
|---|---|---|---|
| Fondo principal | Hueso | `#E9E6DC` | Fondo editorial |
| Superficie/tarjeta | Paper | `#FBF8F1` | Fichas de producto, artículos |
| Texto principal | Tinta | `#2E3111` | Títulos y cuerpo (10.76:1 sobre Hueso) |
| Secciones oscuras | Café | `#533C2F` | Bloques de tueste, footer, contraste (8.18:1 con Hueso) |
| Secundario | Oliva | `#333C24` | Enlaces, etiquetas, iconografía |
| Acento de acción | Ámbar | `#D98B36` | Botones y destaque; texto Tinta encima, **nunca texto ámbar/ocre pequeño sobre fondos claros** |
| Bordes/divisores | Arena | `#D1C4A1` | Líneas, marcos de fotografía |
| Apoyo | Crema | `#DACCB1` | Superficies suaves, patrones |

Se permite una sección "noche tostada" con fondo Café `#533C2F` y texto Hueso para romper el ritmo editorial.

### Tipografía

- **Fraunces** — display y títulos; H1 56–96 px desktop / 36–44 px móvil; cursivas puntuales para citas.
- **Montserrat** — cuerpo y UI; 16–18 px, interlineado 1.6–1.7, párrafos de máximo 68 caracteres.
- **Bricolage Grotesque** — overlines, etiquetas, navegación y metadatos de cata; 12–13 px, mayúsculas, tracking amplio.
- Carga con `next/font/local`, subset latino, `display: swap`, `adjustFontFallback`; optimización a WOFF2/subsetting pendiente.

### Movimiento y fotografía

- **Framer Motion (`motion`)** para reveals suaves, parallax leve, transiciones de página y apertura del carrito; **Lenis** solo en desktop con `prefers-reduced-motion: no-preference` y desactivado en táctil. Todo usable sin animación.
- Presupuesto: animar solo `transform`/`opacity`, nada bloqueante sobre el fold, `priority` solo en la imagen LCP.
- **Fotografía:** gran formato full-bleed, 4:5 y 3:2, luz natural cálida, grano visible, sin stock. Pie de foto con crédito. `next/image` con AVIF/WebP, `sizes` correcto, blurhash.
- **Accesibilidad WCAG 2.2 AA:** foco visible, contraste validado, drawer con focus trap y `Esc`, navegación por teclado, alt obligatorio, `prefers-reduced-motion`.

### Rutas (App Router)

| Ruta | Tipo | Contenido |
|---|---|---|
| `/` | Estática/ISR | Portada editorial |
| `/origen` | Estática/ISR | Territorio, finca, procesos (lavado, honey, natural), cosechas |
| `/historias` | ISR + filtros | Índice editorial con destacada |
| `/historias/[slug]` | ISR + `generateStaticParams` | Artículo por bloques |
| `/tienda` | ISR + filtros | Catálogo curado |
| `/tienda/[slug]` | ISR | Ficha del microlote |
| `/carrito` | Client | Página de respaldo (el carrito principal es drawer) |
| `/checkout` | Client | Datos de contacto/entrega y confirmación |
| `/pedido/[code]` | Dinámica | Confirmación y seguimiento con token opaco (`Referrer-Policy: no-referrer`) |
| `/legal/[slug]` | Estática | Privacidad/Habeas Data, términos, envíos |
| `/sitemap.xml`, `/robots.txt`, `/opengraph-image` | Metadata | SEO |
| `/api/public/[...path]` | Route Handler (BFF) | Reenvía al navegador las llamadas públicas a `pc-api` desde el mismo origen; no expone cookies de admin |

### Wireframes conceptuales

```text
/  (Portada)
┌──────────────────────────────────────────────────────────┐
│ [logo]   Origen  Historias  Tienda      [Buscar] [Carrito]│  header transparente sobre hero
├──────────────────────────────────────────────────────────┤
│ HERO full-bleed 85vh: fotografía de finca/cosecha        │
│ overline: CAFÉ · ENCUENTRO · ORIGEN                      │
│ H1 Fraunces: "El café nace en la grieta de la montaña"   │
│ [Explorar el origen →]                                   │
├──────────────────────────────────────────────────────────┤
│ Manifiesto: párrafo editorial grande + firma de tostador  │
├──────────────────────────────────────────────────────────┤
│ Última cosecha (3 microlotes destacados, cards 4:5)      │
│  foto · nombre · notas de cata · proceso · precio · [Ver] │
├──────────────────────────────────────────────────────────┤
│ Historia destacada (imagen 60% + texto 40%) → /historias │
├──────────────────────────────────────────────────────────┤
│ Procesos: Lavado / Honey / Natural (3 columnas con icono)│
├──────────────────────────────────────────────────────────┤
│ Galería horizontal inmersiva (territorio, grano, manos)  │
├──────────────────────────────────────────────────────────┤
│ Newsletter / "Visita la tostaduría" + footer Café         │
└──────────────────────────────────────────────────────────┘

/origen
Hero "Donde nace" → mapa/relato del territorio → La finca y el productor
→ Cosecha y selección → Procesos (lavado, honey, natural) en secciones
alternadas foto/texto → Tueste y perfil → Cierre con CTA a /tienda

/historias
Header editorial → Artículo destacado grande → Grid 2 columnas con
categorías (Origen, Procesos, Cultura, Recetas) → paginación / cargar más

/historias/[slug]
Hero imagen + título + overline categoría · fecha · autor
→ cuerpo en bloques (párrafo, imagen full, cita, galería, datos)
→ barra de progreso de lectura → "Sigue leyendo" (3 artículos)

/tienda
Intro curatorial → filtros discretos (proceso, tueste, notas)
→ grid de productos 3 col: foto, nombre, notas, altura, proceso, precio
→ cada card abre ficha

/tienda/[slug]
Izquierda sticky: fotografía grande + mini galería
Derecha: nombre, notas de cata, origen/finca/altura/variedad/cosecha/proceso
→ selector gramaje (250/340/500 g) → selector molienda (grano entero,
   V60, prensa, espresso, moka, aeropress, greca) → precio dinámico
→ [Agregar al carrito] → acordeón: historia del lote, método sugerido

Carrito lateral (drawer 420px, backdrop Café 40%)
┌──────────────────────────────┐
│ Tu selección            [X] │
│ ─────────────────────────── │
│ [img] Nombre · 340g · V60   │
│       $52.000   [- 1 +] [×] │
│ ...                          │
│ ─────────────────────────── │
│ Subtotal            $104.000 │
│ Envío            se calcula │
│ [Finalizar pedido →]        │
│ Seguir explorando           │
└──────────────────────────────┘
```

---

## 5. Modelado de datos y backend (`pc-api`)

### Frontera de dominio: esquema propio `Web`

`pc-web` nunca lee ni escribe directamente las tablas operativas (`Inventario`, `Ventas`, `Compras`, `Costos`). Se crea el esquema `Web` con entidades propias y referencias opcionales de solo lectura a lotes/catálogos existentes.

| Entidad | Campos clave |
|---|---|
| `ProductoPublico` (`StoreProduct`) | `Slug` único, `Nombre`, `TituloEditorial`, `Resumen`, `Historia` (bloques), `NotasCata`, `AlturaMsnm`, `VariedadTexto`, `Proceso` (Lavado/Honey/Natural), `Cosecha`, `Tueste`, `Finca`, `Region`, `ProductorPublico`, `LoteCafeId` nullable (trazabilidad, solo lectura), `Estado` (Borrador/Publicado/Archivado), `Destacado`, `Orden`, SEO (`Title`, `Description`), `RowVersion`, timestamps |
| `ProductoPublicoVariante` | `ProductoPublicoId`, `PresentacionGramos` (250/340/500/1000), `Molienda` (GranoEntero, V60, PrensaFrancesa, Espresso, Moka, Aeropress, Greca), `Precio`, `SKU`, `Activo`, `StockPublico` |
| `ArticuloHistoria` (`StoryArticle`) | `Slug` único, `Titulo`, `Extracto`, `Contenido` (JSON de bloques tipados: párrafo, imagen, cita, galería, datos), `ImagenPortadaId`, `Categoria`, `Tags`, `Autor`, `Estado`, `Destacado`, `PublicadoEn`, SEO, timestamps |
| `RecursoMultimedia` | `BlobName`, `Url`, `Ancho`, `Alto`, `Mime`, `Alt`, `Credito`, `BlurHash`, `PuntoFocal`, `CreadoEn` |
| `PedidoPublico` (`PublicOrder`) | `CodigoPublico` (ULID/aleatorio no secuencial), `TokenConsulta` (hash), `Estado` (Nuevo, Confirmado, EnPreparacion, Enviado, Entregado, Cancelado), `EstadoPago` (Pendiente, Pagado, Rechazado, Reembolsado), datos de contacto y entrega, `MetodoEntrega` (Envio/Recogida), `MetodoPago` (Contraentrega/Transferencia/CoordinarPorWhatsApp), `Moneda` (COP), `Subtotal`, `Envio`, `Total`, `IdempotencyKey` único, `Notas`, `AceptaHabeasData`, UTM, `VentaId` nullable, timestamps |
| `PedidoPublicoItem` | Snapshot inmutable: nombre, slug, gramaje, molienda, precio unitario, cantidad, subtotal, `LoteCafeId` nullable |
| `PedidoPublicoEvento` | Bitácora de cambios de estado y pagos (usuario, fecha, nota) |
| `AjusteSitio` (`SiteSetting`) | Tarifa plana de envío, umbral de envío gratis, contacto/WhatsApp, redes, textos legales, SEO global |

Capas: entidades en `Domain/Entities/Web`, DTOs/servicios en `Application/Web` (`PublicCatalogService`, `PublicStoriesService`, `PublicOrdersService`, `MediaService`), repositorios EF y configuraciones en `Infrastructure` con schema `Web`, endpoints en `API/Endpoints/WebPublicEndpoints.cs` y `WebAdminEndpoints.cs`. Una migración EF nueva y regeneración de `tools/sqlserver-migrate-current.sql`.

**Stock público y concurrencia:** `StockPublico` es independiente del inventario operativo, pero el pedido debe ser consistente. `PublicOrdersService` descuenta/reserva stock dentro de una transacción con control de concurrencia (o valida y descuenta atómicamente) al crear el pedido; si no hay stock responde `409` sin crear el pedido. Al cancelar un pedido se libera el stock reservado. El Portal permite ajustar `StockPublico` manualmente; la conversión a venta es una acción explícita del operador y no descuenta dos veces.

**Token de consulta:** `TokenConsulta` se genera con alta entropía, se guarda como hash y se entrega una sola vez al crear el pedido; tiene expiración configurable y la consulta está limitada por rate limit. No se registra en logs ni en URLs de terceros (`Referrer-Policy: no-referrer`).

### Imágenes en `storagecoffedev`

- Cuenta `StorageV2` / `Standard_LRS` (sin replicación adicional), contenedor `web-media` con lectura pública anónima y **sin listado**. Escritura solo desde `pc-api` con la identidad administrada de sistema de la Container App y el rol `Storage Blob Data Contributor` acotado al contenedor `web-media` (sin `storage-connection-string`, sin clave de cuenta y sin `AllowSharedKeyAccess`). Si la identidad administrada no fuera viable por permisos del tenant, se requiere aprobación para usar un SAS de contenedor con permisos mínimos y rotación; nunca la clave completa de la cuenta.
- **Costo mínimo:** tier `Hot` por defecto; si se elige `Cool`, documentar el ahorro esperado y asumir la permanencia mínima de 30 días y los cargos por lectura. Sin versionado, sin snapshots y sin soft delete salvo que se acote y presupueste. Lifecycle para borrar blobs huérfanos y variantes antiguas. Al despublicar o eliminar un producto/historia, `MediaService` elimina sus blobs. No se guardan originales: solo variantes optimizadas. Máximo 8 MB por carga y hasta 4 tamaños × 2 formatos por imagen. Alertas de capacidad, transacciones y egress; el exceso de salida sobre ~100 GB/mes se cobra. No habilitar static website, CDN/Front Door, Defender for Storage, diagnostic settings, private endpoints ni otras features no aprobadas.
- Convención: `products/{slug}/{uuid}-{ancho}.{ext}`, `stories/{slug}/{uuid}-{ancho}.{ext}`, `og/{slug}.jpg`.
- Subida desde el Portal → API: valida MIME real, tamaño (≤ 8 MB), dimensiones máximas (límite de píxeles contra decompression bombs) y recodifica con ImageSharp (elimina EXIF) generando variantes 480/960/1600/2400 en WebP/AVIF + blurhash. Verificar la licencia de ImageSharp (Six Labors Split License: gratuita para open source/empresas bajo el umbral de ingresos; si el negocio lo supera, usar una alternativa permisiva o adquirir licencia). El procesamiento ocurre en un contenedor de `0.5 CPU / 1 GiB`: limitar variantes y dimensiones para evitar timeouts y consumo de CPU; se guardan ya optimizadas para no depender del optimizador de Next en runtime.
- `Cache-Control: public, max-age=31536000, immutable` por nombre con hash.

### Endpoints públicos `/api/public/v1/*` (anónimos)

| Método | Ruta | Uso |
|---|---|---|
| GET | `/site` | Ajustes públicos |
| GET | `/products`, `/products/{slug}` | Catálogo publicado (paginado/filtros) |
| GET | `/stories`, `/stories/{slug}` | Historias publicadas |
| POST | `/orders` | Crear pedido (recalcula precios y totales en servidor; `Idempotency-Key`; honeypot; descuento atómico de stock) |
| GET | `/orders/{code}` | Estado del pedido con header `X-Order-Token` (sin PII de más; token con hash/expiración) |

El navegador no llama directamente a `pc-api`: las lecturas llegan por Server Components/ISR y las llamadas de cliente pasan por los route handlers BFF de `pc-web` (mismo origen). Por eso `pc-api` no incorpora el origen de `pc-web` a su allowlist CORS global.

Endpoints administrativos (cookie JWT + permiso, mismos patrones que el resto): CRUD `/api/v1/web/products`, `/api/v1/web/stories`, `/api/v1/web/media/upload`, `/api/v1/web/orders` (listar, detalle, cambiar estado, marcar pago, convertir en venta), `/api/v1/web/settings`. Permisos nuevos: `Web.Productos`, `Web.Historias`, `Web.Pedidos`, `Web.Medios`, `Web.Ajustes`. Verificar que los endpoints `AllowAnonymous` no entren al `PermissionCatalogService`.

### Caché y seguridad

- **Output Caching nativo de .NET 10** (`AddOutputCache`/`UseOutputCache`), no configurado hoy: política `PublicContent` (60–120 s, variando por query) con tags `products`, `stories`, `site`; invalidación por tag (`EvictByTagAsync`) al publicar/editar. `GET /orders/{code}` sin caché compartida (`no-store`); `POST /orders` nunca se cachea. La caché en memoria es por réplica: con `maxReplicas=1` en el MVP es consistente; si se escala a más réplicas, asumir consistencia eventual y TTL corto (la invalidación por tag solo afecta a la réplica que atiende la petición). No agregar Redis ni caché distribuida (servicio facturable).
- **Segunda capa en Next:** ISR/`fetch` con `next: { revalidate, tags }`; revalidación por tiempo + opcional webhook autenticado desde el Portal. El caché ISR es efímero y local al contenedor; se reconstruye tras escalar desde cero.
- **Rate limiting nativo** (`AddRateLimiter`), tampoco configurado hoy: `public-orders` (p. ej. 5/min y 20/hora por IP), `public-read` holgado, particionado por IP real usando `UseForwardedHeaders` (ya configurado con `ForwardLimit=1`). `UseRateLimiter` después de forwarded headers. Añadir límites de creación de pedidos por ventana y monitoreo de consumo de SQL para que spam o tráfico no agoten la oferta gratuita.
- **Buenas prácticas:** validación estricta, límite de body, `Idempotency-Key` único en BD, código de pedido no enumerable, sin costos ni datos internos de lotes/caficultores en respuestas públicas, logs sin PII, honeypot y Turnstile si aparece spam, Habeas Data con política de retención/eliminación de datos personales. Añadir cabeceras de seguridad en Next (CSP, `Referrer-Policy: no-referrer`, HSTS) y revisar que el BFF no reenvíe cookies de administración ni cabeceras `Cookie` del navegador público.
- **Sesión admin aislada de `pc-web`:** `pc-api` mantiene su allowlist CORS global solo para `pc-portal`; `pc-web` nunca se agrega a `Cors__AllowedOrigins`. Las cookies `pc_at`/`pc_csrf` no se comparten con el dominio público: el navegador de `pc-web` solo usa su propio origen (route handlers BFF) y, si en el futuro se usan dominios personalizados, el dominio público no debe pertenecer al mismo dominio registrable que el Portal/API de administración. Verificar con pruebas que un origen `pc-web` no recibe `Access-Control-Allow-Origin` en endpoints administrativos y que no se filtran cookies al BFF.

---

## 6. Módulo de gestión en `pc-portal`

Nueva sección **"Web"** en `Portal/src/lib/navigation.ts`, con permisos y traducciones en `messages/{es,en,fr,pt}.json`. Reutiliza MUI, DataGrid, diálogos, toasts y formularios existentes.

| Vista | Ruta | Contenido mínimo |
|---|---|---|
| Productos públicos | `/web/productos` | Listado con estado, destacado, precio, stock/variantes; publicar/archivar/preview; "Nuevo producto" |
| Formulario de producto | `/web/productos/nuevo`, `/web/productos/[id]` | Pestañas **Comercial** (nombre, slug, variantes gramaje/molienda/precio/SKU/stock, vínculo opcional a lote), **Editorial** (resumen, historia, notas de cata, altura, variedad, proceso, cosecha, finca/región, productor), **Imágenes** (subida, orden, alt, crédito, portada), **Publicación** (borrador/publicado, destacado, SEO) |
| Historias | `/web/historias`, `/web/historias/nuevo`, `/web/historias/[id]` | Listado y editor por bloques (párrafo, imagen, cita, galería, datos), portada, categoría, autor, estado, fecha, destacado, SEO, preview |
| Pedidos | `/web/pedidos`, `/web/pedidos/[id]` | Bandeja con filtros por estado/fecha; detalle con ítems, cliente, totales, línea de tiempo; transiciones de estado, marcar pagado, nota interna, imprimir/compartir, "Convertir en venta" |
| Ajustes | `/web/ajustes` | Envío, umbral de envío gratis, contacto/WhatsApp, redes, textos legales, SEO |

La biblioteca centralizada `/web/medios` queda para después del MVP; en el MVP la subida es inline en cada formulario. Al eliminar o despublicar un producto/historia, el Portal/Servicio debe eliminar o marcar para lifecycle los blobs asociados en `web-media` (sin dejar huérfanos que sigan consumiendo almacenamiento).

---

## 7. Cronograma por fases

Estimación indicativa con **1 desarrollador senior full-time**. MVP funcional ≈ 5–7 semanas; producción con animaciones y QA ≈ 7–9 semanas.

### Fase 1 — Fundaciones e infraestructura (3–5 días)

**Objetivo:** `pc-web` desplegable y verificable en `cae-proyectocafe-prod` con identidad base, health check y pipeline, sin lógica de negocio todavía.

- [x] Crear `DOCS/WEB/ADR-001-arquitectura-pc-web.md` con las decisiones de la sección 1, la política de costos §3.3, el aislamiento CORS/sesión admin y el alcance de `pc-web`.
- [x] Crear `Web/` como proyecto Next.js 15.5.12 + React 19.2.4 + TypeScript 5.9.3 estricto + Tailwind 3.4.19 + ESLint 9 (`eslint-config-next`), App Router con `src/`, sin MUI y sin dependencias de `Portal/`.
- [x] Configurar scripts `dev` (puerto 3020), `build`, `start`, `lint`, `type-check`, `test` (`node scripts/run-tests.mjs` con `tsx`) y `ci`; agregar `package-lock.json`.
- [x] Configurar `Web/next.config.js` con `output: 'standalone'`, `outputFileTracingRoot`, `devtoolSegmentExplorer: false` (workaround Windows de Next 15) y sin cabeceras CORS (el navegador usa el propio origen vía BFF).
- [x] Crear `Web/src/brand/tokens.ts` espejo de `Portal/src/brand/tokens.ts` y test de paridad en `Web/src/tests/brand-tokens.test.ts`.
- [x] Copiar fuentes OFL (`fraunces`, `montserrat`, `bricolage-grotesque`) a `Web/src/assets/fonts/` y assets de `Portal/public/brand/` a `Web/public/brand/`; cargar fuentes con `next/font/local` en `Web/src/app/layout.tsx`; definir metadatos base (título, descripción, Open Graph, iconos, `lang="es-CO"`) y `Web/src/app/globals.css` con variables de marca.
- [x] Crear `Web/src/lib/runtime-config.ts` con `PC_WEB_API_URL`, `PC_WEB_PUBLIC_ORIGIN` y `APP_NAME` (por defecto `Grieta Café`), inyección runtime en layout y `Web/.env.example`; agregar `.gitignore` y `.dockerignore`.
- [x] Crear `Web/src/app/api/health/route.ts` (`GET` → `{ "status": "ok" }`, dinámico, `no-store`) y una página provisional en `Web/src/app/page.tsx` con la tipografía y paleta de marca (sin diseño editorial definitivo).
- [x] Crear `Web/Dockerfile` multi-etapa (`node:22-slim`, standalone, usuario no root, puerto 3000, configuración por variables de runtime) modelado sobre `Portal/Dockerfile`.
- [x] Extender `infra/main.bicep`: parámetros `webAppName`, `webImageName`, `webPublicFqdn`, `webImage`; Container App `pc-web` (`minReplicas: 0`, `maxReplicas: 1`, `0.5 CPU / 1 Gi`, puerto 3000, probes HTTP `/api/health` + TCP 3000); variables `PC_WEB_API_URL`, `PC_WEB_PUBLIC_ORIGIN`, `APP_NAME`; outputs de `pc-web`. **No** agregar `pc-web` a `Cors__AllowedOrigins` de `pc-api` (la allowlist global sigue solo con `pc-portal`); verificar que el `what-if` no muestre recursos de pago nuevos. Actualizar `infra/main.parameters.example.json` e `infra/README.md` (incluida la excepción autorizada de Storage y sus límites).
- [ ] Configurar alertas de presupuesto y consumo (Azure Budgets por suscripción/grupo de recursos, notificación por correo) y revisar `Cost Management` antes/después del despliegue; confirmar que `pc-web` no crea más recurso que la Container App y que se cumple §3.3.
  - Presupuesto mensual `presupuesto-proyectocafe-prod` creado y verificado (alertas 60/80/100 %). Pendiente por política $0: reglas de alerta de log search 60/80 % de cuota de Log Analytics (facturables por Azure Monitor). Comandos exactos en `DOCS/WEB/ALERTAS-COSTOS-PENDIENTES.md`.
- [x] Extender `.github/workflows/ci.yml`: job `web` (lint, type-check, test, build en `Web/`), incluirlo en `ci-success`; en `deploy`, construir/publicar `frank12th/pc-web:${GITHUB_SHA}` y `:latest`, guardar imagen previa, actualizar `pc-web` después de `pc-api`/`pc-portal` y verificar `/api/health`. No crear ACR ni otros registros/servicios de pago; documentar el impacto en minutos de GitHub Actions y límites de pull de Docker Hub.
- [x] Agregar servicio `web` a `compose.yaml` (build `./Web`, `3020:3000`, variables de API y healthcheck).
- [x] Documentar `pc-web` en `README.md`, `DOCS/ENV.md` y `DOCS/DESPLIEGUE-AZURE.md` (variables, imagen, BFF/CORS, política de costos §3.3, verificación y rollback).
- [x] Verificar: `npm ci`, `npm run lint`, `npm run type-check`, `npm test`, `npm run build` en `Web/`; `az bicep build --file infra/main.bicep --stdout > $null`; `az deployment group what-if` (revisar que solo aparezca `pc-web` y cambios de configuración, sin recursos de pago); `docker build` si hay Docker disponible; `git status` y `git diff --stat` limpios de secretos.
- [x] Actualizar esta checklist de Fase 1 a `- [x]` y redactar `DOCS/WEB/PROMPT-02-FASE-2.md` para el siguiente chat limpio.

**Verificación de salida:** build de `Web/` en verde, Bicep compilando, `what-if` sin recursos de pago, pipeline con job `web` y `pc-web` definida en infraestructura con `minReplicas=0`/`maxReplicas=1`, presupuesto/alertas configurados, sin cambios en CORS global de `pc-api`. No se toca `server/api` ni `Portal/` en esta fase.

### Fase 2 — Backend: dominio, datos, almacenamiento y endpoints (5–7 días)

**Objetivo:** API pública `/api/public/v1/*` y API administrativa `/api/v1/web/*` estables, con datos, imágenes y seguridad.

- [x] Recrear `storagecoffedev` con configuración de costo mínimo (§3.3): `StorageV2`, `Standard_LRS`, tier `Hot`, sin versionado/snapshots/soft-delete no acotado, sin replicación adicional; habilitar `AllowBlobPublicAccess` a nivel de cuenta solo para permitir `publicAccess: Blob` en el contenedor `web-media` (lectura pública anónima sin listado; el resto de contenedores privados). Script idempotente documentado en `scripts/`. Configurar lifecycle para huérfanos y limpieza de variantes; verificar que no queden habilitados Defender for Storage, diagnostic settings ni features de pago.
  - `scripts/setup-storage-web.ps1` ejecutado y verificado: cuenta `StorageV2`/`Standard_LRS`/`Hot`, `AllowSharedKeyAccess=false`, `AllowBlobPublicAccess=true`, `web-media` con `publicAccess=Blob`, lifecycle `tmp/` (1 día) / `orphans/` y `obsolete/` (7 días); sin static website, Defender, diagnostic settings ni versionado/soft delete.
- [x] Asignar identidad administrada de sistema a `pc-api` y el rol `Storage Blob Data Contributor` acotado al contenedor `web-media` (documentar el permiso requerido para crear la asignación; sin Key Vault). Fallback solo con aprobación: SAS de contenedor con permisos mínimos y rotación; nunca clave completa de la cuenta ni `storage-connection-string`.
  - Identidad `SystemAssigned` de `pc-api` y rol acotado al contenedor verificados; `infra/main.bicep` declara la identidad y variables `Storage__*`. Permisos para el script: `Microsoft.Storage/storageAccounts/write`, `Microsoft.App/containerApps/write` y `Microsoft.Authorization/roleAssignments/write`.
- [ ] Configurar alertas de capacidad, transacciones y egress de Storage y presupuesto; validar en Cost Management que el único recurso con costo potencial sea `storagecoffedev` y que SQL/Container Apps/Log Analytics sigan dentro de sus límites gratuitos.
  - Presupuesto existente y revisión de inventario/Cost Management/Azure SQL realizados (ver `DOCS/WEB/ALERTAS-COSTOS-PENDIENTES.md`); reglas de métricas de Storage documentadas pero **no creadas** por posible cargo de Azure Monitor bajo la política $0, pendientes de aprobación explícita.
- [x] Crear entidades y reglas en `ProyectoCafe.Domain/Entities/Web`: `ProductoPublico`, `ProductoPublicoVariante`, `ArticuloHistoria`, `RecursoMultimedia`, `PedidoPublico`, `PedidoPublicoItem`, `PedidoPublicoEvento`, `AjusteSitio`.
- [x] Crear DTOs, puertos y servicios en `ProyectoCafe.Application/Web`: `PublicCatalogService`, `PublicStoriesService`, `PublicOrdersService`, `MediaService`, con validadores y reglas de publicación/estado.
- [x] Implementar en `ProyectoCafe.Infrastructure`: configuraciones EF con schema `Web`, repositorios, migración EF y regeneración de `tools/sqlserver-migrate-current.sql`.
  - Migración `20261222202607_AddWebSchema`; script SQL idempotente aplicado dos veces sobre base vacía (8 tablas `Web`).
- [x] Implementar almacenamiento de imágenes con ImageSharp: validación de MIME/tamaño/dimensiones máximas (protección contra decompression bombs), eliminación de EXIF, variantes 480/960/1600/2400 WebP/AVIF, blurhash, nombres con hash, descarte de originales y borrado de blobs al despublicar/eliminar. Verificar la licencia de ImageSharp (Six Labors Split License) para el caso del negocio; si no aplica, usar una alternativa permisiva con licencia compatible o adquirir licencia con aprobación. Medir CPU/memoria del contenedor `0.5 CPU / 1 GiB` y limitar variantes para evitar timeouts.
  - Se verificó que ImageSharp 3.2+/4.x exige clave de licencia Six Labors (no disponible para el proyecto) y se usó la alternativa permisiva **Magick.NET Q8 AnyCPU 15.1.2 (Apache-2.0)** con el mismo `IImageProcessor`; límites de 8 MB / 8000 px / 40 MP y máximo 4 tamaños × 2 formatos (WebP/AVIF) + JPEG OG. La medición de CPU/memoria dentro del contenedor `0.5 CPU / 1 GiB` queda pendiente de validar en despliegue (Docker local no disponible); pruebas funcionales y de rendimiento local en verde.
- [x] Exponer endpoints públicos `/api/public/v1/site`, `/products`, `/products/{slug}`, `/stories`, `/stories/{slug}`, `POST /orders` y `GET /orders/{code}` (anónimos, fuera del catálogo de permisos). No agregar `pc-web` a la allowlist CORS global: el BFF de Next consume estos endpoints desde el servidor/mismo origen.
- [x] Configurar Output Caching (`PublicContent` con tags `products`/`stories`/`site` e invalidación por tag) y Rate Limiting (`public-orders`, `public-read`) con partición por IP real; asumir caché por réplica y consistencia eventual si se escala a más de una réplica (no agregar Redis).
  - Política `PublicContent` (90 s, variación por query, tags por endpoint) e invalidación por tag; rate limiting nativo en memoria tras `UseForwardedHeaders` con ventanas dobles para pedidos (`public-orders` 5/min y 20/h) y consulta de pedido.
- [x] Exponer endpoints administrativos `/api/v1/web/products`, `/stories`, `/media/upload`, `/orders`, `/settings` con permisos `Web.Productos`, `Web.Historias`, `Web.Pedidos`, `Web.Medios`, `Web.Ajustes`.
- [x] Implementar `Idempotency-Key`, recálculo de precios/totales en servidor, token de consulta de pedido (alta entropía, hash en BD, expiración, rate limit y `Referrer-Policy: no-referrer`), honeypot, límites de body y descuento/reserva atómica de `StockPublico` con control de concurrencia (sin sobreventa; liberar stock al cancelar).
- [x] Crear seed de contenido de prueba y pruebas de integración/seguridad: precio manipulado, IDOR en pedidos, token expirado/incorrecto, rate limit, invalidación de caché, permisos, concurrencia de stock/sobreventa, spam de pedidos, ausencia de PII en logs y rechazo de origen `pc-web` en CORS administrativo.
  - `scripts/seed-web-demo.sql` idempotente y pruebas unitarias/servicio/endpoint/SQL de concurrencia en verde.
- [x] Verificar `dotnet build ProyectoCafe.sln -c Release -warnaserror`, `dotnet test`, migración contra base de prueba, regeneración del script SQL y revisión de límites de la oferta gratuita de Azure SQL (vCore-s y tamaño); actualizar `DOCS/ENV.md` y `DOCS/DESPLIEGUE-AZURE.md` con la excepción de Storage y sus controles.
- [x] Actualizar checklist de Fase 2 a `- [x]` y redactar `DOCS/WEB/PROMPT-03-FASE-3.md`.
  - Nota: la Fase 2 queda completada funcionalmente y verificada en local/CI; el ítem de alertas de Storage permanece abierto por política $0 (documentado como pendiente de aprobación), la medición en contenedor `0.5/1Gi` queda para el despliegue y la migración `AddWebSchema` aún debe aplicarse a `coffee.dev` antes de desplegar la nueva imagen de `pc-api`.

### Fase 3 — Portal: gestión de contenido y pedidos (4–6 días)

**Objetivo:** el equipo publica catálogo e historias y atiende pedidos sin tocar código ni base de datos.

- [x] Agregar permisos y sección "Web" a `Portal/src/lib/navigation.ts` y traducciones en `messages/{es,en,fr,pt}.json`.
- [x] Crear `/web/productos` y formulario `/web/productos/nuevo` y `/web/productos/[id]` con pestañas Comercial, Editorial, Imágenes y Publicación; subida inline de imágenes con alt, crédito, orden y portada; al eliminar/despublicar se ejecuta la limpieza de blobs asociados.
- [x] Crear `/web/historias`, `/web/historias/nuevo` y `/web/historias/[id]` con editor de bloques (párrafo, imagen, cita, galería, datos), portada, categoría, autor, estado, fecha, destacado, SEO y preview; misma limpieza de medios al despublicar/eliminar.
- [x] Crear `/web/pedidos` y `/web/pedidos/[id]` con filtros, detalle, ítems, cliente, totales, línea de tiempo, transiciones de estado, marcar pagado, nota interna, imprimir/compartir y acción "Convertir en venta" (manual, con `VentaId`).
- [x] Crear `/web/ajustes` para tarifa de envío, umbral de envío gratis, contacto/WhatsApp, redes, textos legales y SEO.
- [x] Agregar pruebas de navegación/permisos y actualizar la documentación del Portal.
- [x] Verificar en `Portal/`: `npm ci`, `npm run lint`, `npm run type-check`, `npm test`, `npm run build`.
- [x] Actualizar checklist de Fase 3 a `- [x]` y redactar `DOCS/WEB/PROMPT-04-FASE-4.md`.
  - Verificado en `Portal/`: `npm ci`, `lint`, `type-check`, `test` (357 pruebas en verde) y `build`. Los prompts de Fase 4 ya están desglosados en `DOCS/WEB/PROMPT-08-WEB-EDITORIAL-BASE.md`, `PROMPT-09-WEB-HISTORIAS.md` y `PROMPT-10-WEB-TIENDA.md`.

### Fase 4 — `pc-web` editorial y catálogo (7–10 días) — núcleo del MVP

**Objetivo:** web pública navegable con contenido real, SEO y rendimiento.

- [x] Construir el design system base en `Web/src/components/ui`: tipografía, grid, botones, cards, header/footer y componentes editoriales con tokens de marca.
- [x] Implementar layout público (header con navegación y carrito, footer Café) y `/` con hero, manifiesto, destacados, historia, procesos y galería.
- [x] Implementar `/origen` con relato del territorio, finca/productor, cosecha, procesos (lavado, honey, natural) y tueste.
- [x] Implementar `/historias` y `/historias/[slug]` con renderizador de bloques, categorías y artículos relacionados.
- [x] Implementar `/tienda` y `/tienda/[slug]` con filtros, ficha de cata, selector de gramaje y molienda, precio dinámico y estados vacíos/carga/error.
- [x] Integrar consumo de API: Server Components/ISR para lecturas server-side con `PC_WEB_API_URL`; no llamar a `pc-api` desde el navegador. Configurar `revalidate`/tags y asumir caché efímera por réplica.
- [x] Implementar SEO: metadata por página, Open Graph, JSON-LD (`Product`, `Article`), sitemap, robots, canonical y `opengraph-image`.
- [x] Implementar `/legal/[slug]` con contenido de Habeas Data, términos y envíos.
- [x] QA responsive 360/768/1024/1440, accesibilidad AA (teclado, foco, contraste) y `next/image` optimizado.
- [ ] Verificar en `Web/`: `npm ci`, `npm run lint`, `npm run type-check`, `npm test`, `npm run build`; revisar Lighthouse y presupuesto de JS.
- [ ] Actualizar checklist de Fase 4 a `- [x]` y redactar `DOCS/WEB/PROMPT-05-FASE-5.md`.

### Fase 5 — Carrito, pedidos y checkout ligero (5–7 días) — cierra el MVP

**Objetivo:** compra real sin pasarela, con pedidos visibles y gestionables en el Portal.

- [x] Implementar estado del carrito en cliente (persistencia en `localStorage`, cantidades, gramaje/molienda, validación de stock/precio) y drawer lateral accesible (focus trap, `Esc`).
  - Prompt 11 completado: módulo `Web/src/lib/cart.ts`, `CartProvider` con persistencia y validación contra el catálogo público, drawer lateral de 420px (backdrop Café al 40 %, focus trap, cierre con `Esc` y foco gestionado), botón del header y CTA de `/tienda/[slug]` conectados, `/carrito` de respaldo y pruebas del módulo.
- [x] Implementar route handlers BFF en `Web/src/app/api/.../route.ts` para las llamadas de navegador (`POST /orders`, consulta de pedido): mismo origen, reenvío a `PC_WEB_API_URL`, sin reenviar cookies de administración y con límites de tamaño/tiempo; no agregar `pc-web` a CORS de `pc-api`.
  - Prompt 12 completado: `Web/src/app/api/public/orders/route.ts`, `Web/src/app/api/public/orders/[code]/route.ts`, `Web/src/app/api/public/products/route.ts` y utilidades en `Web/src/lib/server/bff.ts` (límite 64 KiB, timeouts, rate limit local, allowlist de cabeceras, sin CORS ni `Cookie`/`Authorization` reenviados).
- [x] Implementar `/carrito` como respaldo y `/checkout` con datos de contacto/entrega, método de entrega (envío/recogida), método de pago (contraentrega/transferencia/WhatsApp), aceptación de Habeas Data y resumen en COP.
- [x] Integrar `POST /api/public/v1/orders` a través del BFF con `Idempotency-Key`, manejo de errores (`409` por stock), estados de carga, prevención de doble envío y refresco de precio/stock antes de confirmar.
  - Incluye `honeypot` invisible y vaciado del carrito únicamente tras confirmación.
- [x] Implementar `/pedido/[code]` con consulta por token (expiración, rate limit, `Referrer-Policy: no-referrer`) y estados del pedido; copy de confirmación.
  - Token guardado en `sessionStorage` (no en la URL), cabecera `X-Order-Token`, expiración local/servidor, rate limit BFF/API y cabeceras `Referrer-Policy: no-referrer` / `Cache-Control: no-store` en `next.config.js` y route handler.
- [x] Configurar notificación mínima de pedido nuevo **sin costo**: enlace/plantilla de WhatsApp (`wa.me`) o aviso en la bandeja de `/web/pedidos`; anti-spam (honeypot/rate limit, Turnstile gratuito si aparece abuso). Si se requiere correo transaccional, documentarlo como excepción con costo estimado y aprobación explícita: no crear Azure Communication Services Email, SendGrid, Logic Apps ni Functions sin aprobación.
  - Sin servicios pagos: el pedido queda en la bandeja `/web/pedidos` y `/pedido/[code]` ofrece un enlace `wa.me` con plantilla que solo contiene el código público.
- [x] Probar el flujo completo: carrito → checkout → pedido en `/web/pedidos` → cambio de estado → consulta pública; verificar que el navegador nunca llama a `pc-api` directamente ni envía cookies de admin al BFF.
  - `Web/src/tests/order-flow.e2e.test.ts`, `Web/src/tests/bff-routes.test.ts`, `Web/src/tests/orders.test.ts` y `Web/src/tests/client-boundary.test.ts`; detalle en `DOCS/WEB/PRUEBAS-WEB.md`.
- [x] Verificar en `Web/`: `npm run lint`, `npm run type-check`, `npm test`, `npm run build`; pruebas E2E del flujo de compra.
- [x] Actualizar checklist de Fase 5 a `- [x]` y redactar `DOCS/WEB/PROMPT-06-FASE-6.md`.
  - El prompt de Fase 6 ya está desglosado en `DOCS/WEB/PROMPT-13-WEB-ANIMACIONES-QA.md` (Fase 6).

### Fase 6 — Animaciones, pulido y QA (4–6 días)

**Objetivo:** experiencia editorial pulida sin sacrificar rendimiento ni accesibilidad.

- [x] Integrar Framer Motion (`motion`) y Lenis con presupuesto de rendimiento, `prefers-reduced-motion` y desactivación en táctil cuando aplique.
- [x] Implementar reveals, parallax leve, transiciones de página y apertura del carrito; galería inmersiva.
- [x] Ejecutar QA: Playwright (compra completa, teclado, móvil), axe, Lighthouse, revisión de cold start y carga; validar que el volumen de logs generado no acerque la cuota diaria de Log Analytics al límite y que las alertas de presupuesto/consumo funcionen.
  - Ejecutado con backend local de QA (`scripts/qa-mock-api.mjs`): 21 pruebas Playwright en verde, axe WCAG 2.2 AA sin violaciones y Lighthouse 99–100 en Performance con 100 en Accessibility/Best Practices/SEO en las 6 rutas medidas. Azure verificado en modo lectura: Log Analytics con 20,994 MB en 30 días frente a cuota diaria de 0,1 GB, sin App Insights; presupuesto y notificaciones 60/80/100 % activos (pendientes las alertas de Log Analytics/Storage por política $0). Detalle en `DOCS/WEB/QA-FASE-6.md`.
- [x] Revisar cabeceras de seguridad (CSP, `Referrer-Policy: no-referrer`, HSTS), que el BFF no propague cookies admin y que el token de pedido no aparezca en logs.
  - CSP/Referrer-Policy/HSTS/anti-framing globales en `next.config.js`, respuestas BFF endurecidas sin CORS ni reenvío de cookies, token en `sessionStorage` + cabecera `X-Order-Token`, sin logs ni URLs de terceros. Se actualizó `next` a 15.5.31 (patch de seguridad) y `overrides.next.postcss` a 8.5.35; `npm audit` en 0 vulnerabilidades.
- [x] Ajustar copy, microinteracciones, estados de error y metadatos finales.
  - Se añadieron errores raíz y global, microinteracciones del carrito/header, metadatos con `referrer: no-referrer` y `htmlLimitedBots: /.*/` para metadatos en `<head>` en rutas dinámicas; se corrigieron etiquetas accesibles y contraste detectados por axe.
- [x] Verificar `Web/`: `npm ci`, `npm run lint`, `npm run type-check`, `npm test`, `npm run build`; actualizar documentación de QA en `DOCS/WEB/`.
  - Verificado en verde tras `npm ci`: 89 pruebas unitarias, build standalone correcto y `npm audit` sin vulnerabilidades. Documentación en `DOCS/WEB/QA-FASE-6.md` y `DOCS/WEB/PRUEBAS-WEB.md`.
- [x] Actualizar checklist de Fase 6 a `- [x]` y redactar `DOCS/WEB/PROMPT-07-FASE-7.md`.

### Fase 7 — Producción (2–3 días)

**Objetivo:** salida a producción verificada, con runbook y rollback.

- [x] Aplicar migración en Azure SQL y desplegar en orden `pc-api` → `pc-portal` → `pc-web` (o validar el pipeline completo).
  - CORR-06 (23/12/2026): run `51247694563` de `Development` @ `0b9b19f…` en `success`; migración idempotente `tools/sqlserver-migrate-current.sql` sobre `coffee.dev` antes de `pc-api`, orden `pc-api` (04:49:57 UTC) → `pc-portal` (04:50:54) → `pc-web` (04:51:32), imágenes `<SHA>` publicadas/desplegadas y revisiones Healthy con tráfico `100`.
- [x] Verificar FQDN de Azure, CORS (allowlist de `pc-api` solo con `pc-portal`), certificado gestionado, probes y revisión Healthy de las tres apps.
  - CORR-06: FQDN de las tres apps, certificado gestionado vigente hasta `2027-03-16`, probes configurados, health checks `200`, `pc-web` `minReplicas=0`/`maxReplicas=1`/`0.5 CPU`/`1Gi`, allowlist CORS solo `pc-portal` y preflight desde `pc-web`/origen no permitido sin `Access-Control-Allow-Origin`.
- [x] Ejecutar smoke test E2E en producción (home, historia, tienda, pedido, health checks) y confirmar que un navegador en `pc-web` no recibe CORS administrativo ni envía cookies `pc_at`/`pc_csrf` al dominio público.
  - CORR-05 ejecutó el smoke real con contenido QA `SMOKE-FASE7` y pedido `GRT-BEC789672E2CCEB1` cancelado con stock liberado y contenido retirado; CORR-06 lo confirmó con logs KQL, páginas/health `200`, `Referrer-Policy: no-referrer`, navegador limpio sin cookies admin/CORS/llamadas directas a `pc-api` y cookie host-only aislada del Portal. Observación residual no bloqueante: caché pública de catálogo mostró stock 10 tras crear el pedido mientras Portal/API administrativa mostró 9.
- [x] Revisar en Cost Management: consumo de Container Apps contra la concesión gratuita compartida, cuota de Log Analytics (`0.1 GB/día` y franquicia de cuenta de facturación), operaciones/egress de `storagecoffedev`, límites de Azure SQL (vCore-s, 32 GB) y ausencia de secretos/PII en logs. Confirmar inventario (`az resource list`) sin recursos de pago no aprobados.
  - CORR-06: Cost Management suscripción USD 40.115010 (histórico bases eliminadas + ACR retirado), RG prod USD 2.857011, RG `AzureSql` USD 37.257999; `coffee.dev`/Log Analytics/Container Apps USD 0; presupuesto de suscripción con avisos 60/80/100 activos; inventario de 9 recursos esperados sin prohibidos; Log Analytics `PerGB2018`/30 d/`0.1 GB/día`/`RespectQuota` (`Usage` 30 d 22.1584 MB, 24 h 2.5487 MB); KQL 7 d sin secretos/PII; Storage mínimo y Azure SQL dentro de oferta gratuita.
- [x] Documentar runbook, rollback por imagen y procedimiento de backup verificado sin costo (si se usa copia de base o export, confirmar antes que no genere un recurso facturable; no crear Azure SQL adicional sin aprobación).
  - CORR-06: [`DOCS/WEB/RUNBOOK-PRODUCCION.md`](WEB/RUNBOOK-PRODUCCION.md) y [`DOCS/WEB/VERIFICACION-FASE-7-PENDIENTE.md`](WEB/VERIFICACION-FASE-7-PENDIENTE.md) actualizados con evidencia final, rollback por imágenes previas y backup sin costo documentado.
- [ ] Opcional (cuando negocio lo decida): dominio personalizado + certificado gestionado (gratuito en ACA) + DNS fuera de Azure o ya existente (si se usa Azure DNS, requiere aprobación por costo) + actualización de `PC_WEB_API_URL`/`PC_WEB_PUBLIC_ORIGIN` y cookies; verificar que el dominio público quede aislado del dominio de administración.
  - No ejecutado por decisión del negocio (CORR-06); se mantiene pendiente opcional.
- [x] Actualizar checklist de Fase 7 a `- [x]`.
  - Cerrado en CORR-06 (23/12/2026) tras confirmar todas las verificaciones obligatorias y el despliegue del pipeline.

### Fase 8 — Post-MVP / escala (backlog priorizado)

> **Política $0:** esta fase no está aprobada para ejecución bajo la política de costo $0. Cada ítem requiere evaluación de costos y aprobación explícita; en particular, pasarela de pago (comisiones), correo/newsletter (servicio pago), analítica (servicio pago) y CDN/Front Door (Azure pago) quedan fuera de la aprobación actual.

- [ ] Integrar pasarela de pago (Wompi / Mercado Pago / Stripe) con webhooks idempotentes, conciliación y reintentos (implica comisiones; aprobación separada).
- [ ] Conversión automática de pedido pagado a `Venta` y descuento/reserva de inventario por lote.
- [ ] Biblioteca de medios centralizada `/web/medios`.
- [ ] Cupones, envío calculado por zonas y transportadoras.
- [ ] Reseñas de productos, newsletter y analítica respetuosa de privacidad (evaluar costo del proveedor).
- [ ] Multi-idioma, optimización de fuentes a WOFF2/subsetting; CDN/Front Door solo con presupuesto aprobado (no forma parte de esta aprobación).

---

## 8. Riesgos y mitigaciones

| Riesgo | Mitigación |
|---|---|
| Cold start triple (`pc-web` + `pc-api` + SQL auto-pausa) | ISR/caché de Next, imágenes pre-generadas, expectativa de UX en primer acceso, precalentamiento en smoke tests. CDN/Front Door solo con presupuesto aprobado (no incluido). Verificar retardo real de auto-pausa de SQL. |
| Sobreconsumo de la concesión gratuita de Container Apps (compartida por suscripción) | `minReplicas=0` obligatorio, `maxReplicas=1` en MVP, alertas de presupuesto/consumo, revisión en Cost Management por fase; no cambiar a plan dedicado ni a `minReplicas>0`. |
| Cuota de Log Analytics (`0.1 GB/día`, franquicia `5 GB/mes` por cuenta de facturación) | Logs mínimos en Next, sin log por request, niveles de NLog controlados, sin Application Insights ni diagnostic settings; alertas al 60/80 % y asumir corte de ingesta al alcanzar la cuota. |
| Costo no acotado de Azure Storage (única excepción) | `StorageV2`/`Standard_LRS`, tier justificado, sin versionado/snapshots/replicación; lifecycle y limpieza de huérfanos, descarte de originales, límite de variantes; identidad administrada/RBAC acotado (sin clave de cuenta); alertas de capacidad/transacciones/egress; prohibidos Defender, diagnostic settings, private endpoints, static website y CDN/Front Door. |
| Features de pago que parecen gratuitas o incluidas | Verificar antes de habilitar: Defender for Storage (prueba que luego factura), Application Insights, diagnostic settings, Azure Front Door/CDN, Azure DNS, ACS Email/SMS, Logic Apps/Functions, copias de SQL; revisión de inventario y `what-if` en cada fase. |
| Agotamiento de la oferta gratuita de Azure SQL por tráfico o spam | `100 000 vCore-s/mes`, `32 GB`; comprobar que el límite auto-pausa y no escala a pago; caché, rate limiting, honeypot/Turnstile y monitoreo de consumo desde Fase 2. |
| Deriva de tokens entre Portal y Web | Test de paridad obligatorio en CI; `Portal/src/brand/tokens.ts` es la fuente de verdad. |
| `storagecoffedev` inexistente | Recreación planificada en Fase 2 como única excepción autorizada, antes de cualquier subida y con los controles de §3.3. |
| Precios/stock duplicados y sobreventa | Catálogo público propio; vínculo a lote solo de lectura; descuento/reserva atómica de `StockPublico` con control de concurrencia; conversión a venta manual; pruebas de concurrencia. |
| CORS/cookies de administración compartidas con `pc-web` | `pc-web` nunca se agrega a la allowlist CORS global; navegador público solo habla con BFF del mismo origen; no reenviar cookies admin; dominio público aislado del dominio de administración; pruebas de CORS y de cabeceras. |
| Datos personales y Habeas Data | Política y consentimiento explícito en checkout; minimización de datos; política de retención/eliminación; sin PII en logs; token de consulta con hash, expiración y `Referrer-Policy: no-referrer`. |
| Licencia o CPU de procesamiento de imágenes (ImageSharp / `0.5 CPU / 1 GiB`) | Verificar Six Labors Split License según ingresos del negocio o usar alternativa permisiva; limitar dimensiones/variantes, medir tiempos y memoria, proteger contra decompression bombs. |
| Límites de Docker Hub / minutos de GitHub Actions | Documentar impacto de CI y pulls; no crear ACR ni recursos pagos como reacción; evaluar optimización de builds o runners según necesidad. |
| Regresiones en operación | `PedidoPublico` aislado en schema `Web`; cero escrituras en tablas operativas en el MVP; pruebas de no contaminación. |

---

## 9. Registro de la revisión (22 de diciembre de 2026)

Cambios incorporados antes de la aprobación:

- Se añadió la política de costos Azure §3.3 con lista blanca/negra, guardrails de Container Apps, Log Analytics, Storage y SQL, y gobernanza de presupuesto/alertas.
- `pc-web` inicia con `maxReplicas=1`; se documenta que la concesión gratuita de Container Apps es compartida por suscripción.
- Se sustituyó el `storage-connection-string` por identidad administrada con RBAC acotado al contenedor `web-media`; se definieron configuración mínima, lifecycle, limpieza de huérfanos, límites de variantes y prohibiciones de features pagas de Storage.
- Se eliminó `pc-web` de CORS global: las llamadas de navegador pasan por route handlers BFF del mismo origen, aislando cookies de administración.
- Se concretó la notificación sin costo (`wa.me`/bandeja del Portal) y se prohibieron servicios pagos sin aprobación (ACS Email, SendGrid, Logic Apps, Functions).
- Se marcó la Fase 8 como no aprobada bajo la política $0 (pasarela, newsletter, analítica, CDN/Front Door con presupuesto separado).
- Se añadieron controles de concurrencia de stock, token de pedido, caché por réplica, licencia de ImageSharp, observabilidad dentro de la cuota y verificación de límites de Azure SQL.
