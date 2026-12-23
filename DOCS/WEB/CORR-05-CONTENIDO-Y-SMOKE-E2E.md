# CORR-05 — Publicar contenido mínimo y ejecutar smoke E2E real en producción

**Sesión:** correctiva 5 de 6 · **Depende de:** CORR-04 (pipeline desplegado y aislamiento de cookies activo) · **Habilita:** CORR-06
**Permisos de escritura de esta sesión:**
- Publicar/archivar contenido en producción **solo** a través del Portal/API administrativa con credenciales autorizadas del responsable (no escribir directamente en SQL, no ejecutar seeds en producción sin autorización explícita, no crear usuarios).
- Crear y cancelar un pedido de prueba identificable a través del BFF público de `pc-web` (escritura funcional acordada por este prompt).
- Documentación en `DOCS/WEB/`.

## Contexto verificado (22–23/12/2026)

- Producción devolvió `GET /api/public/v1/products` y `/api/public/v1/stories` con `total: 0`; no hay producto publicado con stock ni historia publicada.
- Las páginas públicas `/`, `/origen`, `/historias`, `/tienda`, `/legal/privacidad`, `/sitemap.xml`, `/robots.txt` y health checks respondieron `200`, pero no se pudo ejecutar ficha de producto/historia ni crear pedido de prueba identificable; no se creó ningún pedido.

## Objetivo

Disponer de contenido mínimo publicado en producción y ejecutar el smoke test E2E completo (home, origen, historia, tienda, ficha, pedido identificable vía BFF, consulta con token, verificación en Portal, cancelación/liberación de stock y comprobación de navegador sin cookies admin) con evidencia real.

## Pasos

1. Comprobar precondiciones:
   - Confirmar (solo lectura) que el último run de `Development` desplegó `success` las tres apps con el mismo SHA y revisiones Healthy, y que el aislamiento de cookies de CORR-04 está activo.
   - Confirmar acceso administrativo al Portal con un usuario autorizado proporcionado por el responsable (no crear usuarios ni compartir credenciales en logs).
   - Si no hay credenciales o contenido disponible, detenerse y reportar el bloqueo; no inventar resultados ni crear pedidos sin producto.
2. **Publicar contenido mínimo** (preferentemente contenido real del negocio):
   - Publicar al menos **un producto** en estado `Publicado` con al menos una variante activa (`Precio > 0`, `StockPublico` suficiente, por ejemplo ≥ 5), datos editoriales mínimos y SEO; usar el Portal (`/web/productos/nuevo` o edición) o la API administrativa autenticada.
   - Publicar al menos **una historia** en estado `Publicada` con slug, título, extracto, contenido mínimo y portada/SEO si aplica (`/web/historias`).
   - Si el negocio no tiene contenido real listo, solicitar en la sesión autorización explícita para publicar contenido QA identificable (por ejemplo nombre/notas `SMOKE-FASE7`), planificando su archivado/eliminación al terminar el smoke. No usar el script de seed directamente sobre producción sin aprobación explícita.
   - Verificar por API pública que `GET /api/public/v1/products` devuelve al menos 1 producto con variante activa y stock, y `GET /api/public/v1/stories` al menos 1 historia.
3. **Smoke test de páginas y health checks** (timeouts amplios por cold start; medir `time_total`):
   - `/`, `/origen`, `/historias`, `/historias/<slug>`, `/tienda`, `/tienda/<slug>`, `/legal/privacidad`, `/sitemap.xml`, `/robots.txt`.
   - `pc-api /health`, `/health/ready`; `pc-portal /login`; `pc-web /api/health`.
4. **Pedido de prueba identificable** (crear por el BFF de `pc-web`, nunca llamando directamente a `pc-api` desde el navegador/cliente final):
   - Usar `POST https://<pc-web>/api/public/orders` con `Idempotency-Key` único, producto/variante publicado con stock, `clienteNombre = "PRUEBA SMOKE FASE 7 - NO PROCESAR"`, `clienteEmail = "smoke-fase7@example.invalid"`, `clienteTelefono = "3000000000"`, `metodoEntrega` válido según `GET /api/public/v1/site` (Recogida si está habilitada; si no, Envío con datos de prueba), `metodoPago = "Contraentrega"`, `notas = "SMOKE-FASE7-<timestamp> - pedido de verificacion, cancelar en Portal"`, `aceptaHabeasData = true`, honeypot vacío.
   - Comprobar respuesta con `codigoPublico`, `tokenConsulta`, totales en COP y estado inicial; reintentar con la misma `Idempotency-Key` y verificar que no duplica el pedido (mismo código, sin doble descuento de stock).
   - Consultar por BFF con cabecera `X-Order-Token` (nunca token en URL); abrir `/pedido/<code>` y verificar `Referrer-Policy: no-referrer` y que el token no aparece en enlaces `wa.me`, logs ni HTML público.
   - Verificar que el stock público se descontó/reservó atómicamente (leer variante antes/después por API pública o Portal) y que el pedido aparece en `/web/pedidos` con la marca identificable.
5. **Limpieza:** desde Portal `/web/pedidos`, cambiar el pedido de prueba a `Cancelado` para liberar el stock reservado; verificar que el stock vuelve al valor previo y que el pedido no queda pendiente. Si el contenido QA fue temporal, archivarlo/eliminarlo y verificar limpieza de medios si aplica (sin borrar contenido real). Registrar código de pedido, marca, fecha y resultado de la cancelación.
6. **Comprobación de navegador y red (obligatoria, perfil limpio/incógnito):**
   - Abrir `pc-web`, navegar por home/historias/tienda/ficha, agregar al carrito y llegar al checkout. Confirmar en DevTools que el navegador solo llama a `pc-web` (BFF `/api/public/...`), nunca directamente a `pc-api`.
   - Confirmar que no hay solicitudes con `Cookie: pc_at`/`pc_csrf` hacia `pc-web` ni cookies `pc_at`/`pc_csrf` almacenadas para el dominio público.
   - En otra pestaña/perfil, iniciar sesión en `pc-portal`, repetir la comprobación en `pc-web` (sin enviar cookies admin), y confirmar que la sesión del Portal sigue funcionando.
   - Confirmar que respuestas de `pc-web` no traen `Access-Control-Allow-Origin` ni `Set-Cookie` de administración; preflight desde `pc-web` a endpoint admin de `pc-api` sin `Access-Control-Allow-Origin`.
   - Confirmar logs sin secretos/PII/token de consulta durante el smoke (revisar solo patrones, sin volcar datos personales).
7. Documentar evidencia real en `DOCS/WEB/VERIFICACION-FASE-7-PENDIENTE.md` y actualizar `DOCS/WEB/RUNBOOK-PRODUCCION.md` si hace falta (tiempos de cold start, producto/historia usados, código de pedido cancelado, resultado de las comprobaciones, incidencias). No marcar Fase 7 como completada (eso corresponde a CORR-06).

## Criterios de aceptación

- [ ] Al menos 1 producto publicado con variante activa y stock y 1 historia publicada en producción; contenido real o QA identificable con plan de limpieza.
- [ ] Páginas públicas, fichas y health checks en `200` con tiempos registrados.
- [ ] Pedido `SMOKE-FASE7-…` creado vía BFF con idempotencia verificada, consultado con token por cabecera, visible en Portal y **cancelado** con stock liberado.
- [ ] Navegador en `pc-web` sin cookies `pc_at`/`pc_csrf`, sin CORS administrativo y sin llamadas directas a `pc-api`, incluso tras iniciar sesión en `pc-portal`.
- [ ] Evidencia documentada en `DOCS/WEB/`; sin recursos de pago creados ni cambios de código/infraestructura.

## Restricciones

- No crear usuarios ni usar datos personales reales de clientes; usar `example.invalid` y marcas `SMOKE-FASE7`.
- No escribir directamente en la base de datos ni ejecutar scripts de seed sobre producción sin autorización explícita.
- No dejar pedidos de prueba pendientes ni contenido QA sin plan de retiro.
- No modificar código, workflows, infraestructura ni configuración de Azure fuera de la publicación normal de contenido/ pedido por las interfaces autorizadas.
- Si falla cualquier paso, no ocultar ni simular el resultado; documentar el bloqueo con run/ID/código de pedido (sin tokens ni secretos).
