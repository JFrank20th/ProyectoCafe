# ProyectoCafe Portal

Portal en Next.js (App Router) alineado a la estructura y tooling del Portal de Next-RPS.

## Desarrollo

- `npm install`
- `npm run dev`

## Variables de entorno

Usa `.env.local` (no commitear). Ver `.env.example`.

## Sección Web (contenido público)

El Portal incluye la sección **Web** para administrar el contenido de `pc-web`
sin tocar código ni base de datos. Consume los endpoints administrativos
`/api/v1/web/*` de `pc-api` con los permisos `Web.Productos`, `Web.Historias`,
`Web.Pedidos`, `Web.Medios` y `Web.Ajustes`. Las pantallas de lectura exigen
`Web.*:Ver` y las acciones de edición exigen `Web.*:Editar`.

- `/web/productos`: listado con estado, destacado, precio desde, stock y
  variantes. Permite publicar, despublicar, archivar, previsualizar y eliminar.
- `/web/productos/nuevo` y `/web/productos/[id]`: pestañas **Comercial**
  (nombre, slug, variantes gramaje/molienda/precio/SKU/stock y lote opcional),
  **Editorial**, **Imágenes** (subida inline, orden, alt, crédito y portada) y
  **Publicación** (estado, destacado, orden y SEO).
- `/web/historias`: listado con categoría, autor, estado, destacado y fecha.
- `/web/historias/nuevo` y `/web/historias/[id]`: editor de bloques (párrafo,
  imagen, cita, galería y datos), portada, categoría, autor, etiquetas, estado,
  fecha, destacado, SEO y vista previa.
- `/web/pedidos`: bandeja de pedidos públicos con filtros por estado, estado de
  pago, rango de fechas y código; muestra cliente, estado, pago, total, venta
  vinculada, total de la página y paginación.
- `/web/pedidos/[id]`: detalle con ítems, datos del cliente y entrega, totales,
  línea de tiempo, transiciones de estado permitidas, marcado de pago, nota
  interna, imprimir/compartir y conversión manual a venta indicando el
  `VentaId` (sin doble descuento de stock). Requiere `Web.Pedidos:Editar` para
  las acciones de escritura.
- `/web/ajustes`: tarifa de envío, umbral de envío gratis, habilitación de
  recogida, contacto/WhatsApp/teléfono, redes sociales, textos legales
  (privacidad/Habeas Data, términos y envíos) y SEO global. Requiere
  `Web.Ajustes:Editar` para guardar.

Todas las pantallas de la sección Web están traducidas en `es`, `en`, `fr` y
`pt`, y sus rutas declaran el permiso de lectura en
`src/lib/auth/route-access.ts` y en el layout de servidor de cada sección.

Al eliminar o despublicar un producto o una historia se invoca la API de estado
o borrado, que ejecuta la limpieza de los blobs asociados en `web-media`
(`products/{slug}/`, `stories/{slug}/` y `og/{slug}.jpg`). Las subidas se envían
como `multipart/form-data` a `/api/v1/web/media/upload`.

## Imagen Docker

`Dockerfile` es multi-etapa y usa el contexto `Portal`:

- Build (`node:22-slim`): `npm ci` y `npm run build` con `output: 'standalone'`.
  El lint y el typecheck se ejecutan en el build (no se desactivan para Docker).
- Runner (`node:22-slim`): usuario no-root `nextjs` (UID 1001).
  Copia `.next/standalone`, `.next/static` y `public/`, escucha en
  `0.0.0.0:3000` (`PORT=3000`, `HOSTNAME=0.0.0.0`) y arranca con `node server.js`.
- `public/.gitkeep` mantiene el directorio `public/` en el repo: el `COPY` del
  runner falla si no existe.
- `.dockerignore` excluye `node_modules`, `.next`, `.env`, `.env.*`
  (excepto `.env.example`), `coverage` y `test-results`; `.env.local` nunca
  forma parte de la imagen.

### Build

```powershell
Set-Location -Path "c:\ProyectoCafe"
docker build -t pc-portal:local Portal
```

### Run

```powershell
docker run --rm -p 3000:3000 -e PROYECTOCAFE_API_URL=http://localhost:8080 pc-portal:local

curl.exe -i http://localhost:3000/login
# HTTP/1.1 200 OK
```

### Variables de runtime

Las variables `NEXT_PUBLIC_*` las quema Next.js en build time; por eso la URL de
la API se inyecta en runtime con `PROYECTOCAFE_API_URL`
(ver `src/lib/runtime-config.ts` y `src/app/layout.tsx`). La misma imagen sirve
para DEV, QA y PROD cambiando solo las variables del contenedor.

La URL se reparte entre dos consumidores distintos:

1. **Navegador**: llama únicamente a `/api/backend/...` en su propio origen
   (BFF same-origin del Portal). El route handler reenvía la petición a la API y
   elimina `Domain` de `Set-Cookie` para que `pc_at`/`pc_csrf` queden host-only.
   `app/layout.tsx` sigue publicando `PROYECTOCAFE_API_URL` en
   `window.__RUNTIME_ENV__` por compatibilidad, pero el cliente no la usa.
2. **Servidor del Portal**: el middleware, los Server Components y el BFF validan
   la sesión y reenvían peticiones usando `PROYECTOCAFE_API_URL_INTERNAL` y, si
   no está definida, `PROYECTOCAFE_API_URL`.

En Docker Compose el navegador usa `http://localhost:5000` y el contenedor del
Portal usa `http://api:8080` (host interno de la red). `PROYECTOCAFE_API_URL_INTERNAL`
no se publica al cliente. Ejemplo:

```powershell
Set-Location -Path "c:\ProyectoCafe"
docker compose up --build
```

Ver también `compose.yaml`, `.env.example` y
[`DOCS/ARRANQUE-LOCAL.md`](../DOCS/ARRANQUE-LOCAL.md#5-levantar-api-y-portal-juntos-con-docker-compose-azure-sql).
