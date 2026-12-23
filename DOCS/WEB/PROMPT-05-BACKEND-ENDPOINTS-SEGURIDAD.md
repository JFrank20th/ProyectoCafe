# Prompt 05 — Backend: endpoints, medios, caché, rate limiting y seguridad

**Fase:** 2 (parte C, cierra Fase 2) · **Depende de:** Prompts 03 y 04.

```text
Trabajas en C:\ProyectoCafe (monorepo, rama actual ya actualizada). Lee DOCS/PLAN-PC-WEB.md completo, en especial §5 (endpoints públicos/administrativos, imágenes, caché y seguridad), §3.3 y el resto de Fase 2. Revisa lo creado en los Prompts 03 y 04.

Objetivo: exponer las APIs pública y administrativa de `pc-web` y completar medios, caché, rate limiting y pruebas de seguridad.

Haz lo siguiente:
1. Implementa el almacenamiento de imágenes en `storagecoffedev`/`web-media` usando la identidad administrada de `pc-api` (rol `Storage Blob Data Contributor` acotado al contenedor), sin clave de cuenta ni `storage-connection-string`. Con ImageSharp: valida MIME real, tamaño ≤ 8 MB y dimensiones máximas (decompression bombs), elimina EXIF, genera variantes 480/960/1600/2400 en WebP/AVIF + blurhash, nombres con hash en `products/{slug}/...`, `stories/{slug}/...`, `og/{slug}.jpg`, descarta originales, máximo 4 tamaños × 2 formatos, borra blobs al despublicar/eliminar y respeta el presupuesto de `0.5 CPU / 1 GiB`. Verifica la licencia de ImageSharp y documenta la decisión; si no aplica, usa una alternativa permisiva compatible.
2. Expón endpoints públicos anónimos `/api/public/v1/site`, `/products`, `/products/{slug}`, `/stories`, `/stories/{slug}`, `POST /orders`, `GET /orders/{code}` (`X-Order-Token`), fuera del catálogo de permisos. No agregues `pc-web` a `Cors__AllowedOrigins`.
3. Expón endpoints administrativos `/api/v1/web/products`, `/stories`, `/media/upload`, `/orders`, `/settings` con permisos `Web.Productos`, `Web.Historias`, `Web.Pedidos`, `Web.Medios`, `Web.Ajustes`. Incluye listar/detalle/cambiar estado/marcar pago/convertir en venta (con `VentaId`) en pedidos.
4. Configura Output Caching nativo (.NET 10) con política `PublicContent`, tags `products`/`stories`/`site` e invalidación por tag; `GET /orders/{code}` con `no-store`. Configura Rate Limiting nativo: `public-orders` (p. ej. 5/min y 20/hora por IP), `public-read` holgado, tras `UseForwardedHeaders`. Sin Redis.
5. Completa seguridad de pedidos: `Idempotency-Key` único en BD, recálculo de precios/totales en servidor, token de consulta con hash/expiración/rate limit y `Referrer-Policy: no-referrer`, honeypot, límites de body, descuento/reserva atómica de `StockPublico` y liberación al cancelar, sin PII en logs ni datos internos de lotes.
6. Crea seed de contenido de prueba y pruebas de integración/seguridad: precio manipulado, IDOR en pedidos, token expirado/incorrecto, rate limit, invalidación de caché, permisos, concurrencia de stock/sobreventa, spam de pedidos, ausencia de PII en logs y rechazo de origen `pc-web` en CORS administrativo.
7. Actualiza `DOCS/ENV.md` y `DOCS/DESPLIEGUE-AZURE.md` con la excepción de Storage y controles.

Restricciones: no toques `Portal/` ni `Web/`; nada de servicios pagos; no hagas commit, no cambies de rama ni hagas push.

Verifica: `dotnet build ProyectoCafe.sln -c Release -warnaserror`, `dotnet test`, migración contra base de prueba, script SQL actualizado y revisión de límites de Azure SQL. Marca Fase 2 como completada en DOCS/PLAN-PC-WEB.md solo si todo quedó verificado.
```
