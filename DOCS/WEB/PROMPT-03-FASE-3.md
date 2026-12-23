# Prompt 03 — Fase 3: Portal, gestión de contenido y pedidos

**Fase:** 3 · **Depende de:** Fase 2 completada (backend Web, esquema `Web`,
endpoints públicos/administrativos, storage `storagecoffedev` y pruebas).

```text
Trabajas en C:\ProyectoCafe (monorepo, rama actual ya actualizada). Lee
DOCS/PLAN-PC-WEB.md completo, en especial §3.3, §5, §6 y la Fase 3; revisa
DOCS/WEB/ADR-001-arquitectura-pc-web.md y los prompts
DOCS/WEB/PROMPT-06-PORTAL-CONTENIDO.md y
DOCS/WEB/PROMPT-07-PORTAL-PEDIDOS-AJUSTES.md, además de lo implementado en
server/api (endpoints /api/v1/web/*, permisos Web.* y almacenamiento).

Objetivo: implementar en Portal/ la sección "Web" para que el equipo publique
catálogo e historias y gestione pedidos, medios y ajustes sin tocar código ni
base de datos, consumiendo los endpoints administrativos de pc-api.

Haz lo siguiente:
1. Agregar los permisos Web.Productos, Web.Historias, Web.Pedidos, Web.Medios
   y Web.Ajustes a Portal/src/lib/navigation.ts, con sección "Web" y
   traducciones en Portal/messages/{es,en,fr,pt}.json. No modificar el catálogo
   derivado del backend ni duplicar reglas de autorización.
2. Crear /web/productos, /web/productos/nuevo y /web/productos/[id] con
   pestañas Comercial (nombre, slug, variantes gramaje/molienda/precio/SKU/stock,
   vínculo opcional a lote), Editorial (resumen, historia, notas de cata, altura,
   variedad, proceso, cosecha, finca/región, productor), Imágenes (subida inline
   a /api/v1/web/media/upload con alt, crédito, orden y portada) y Publicación
   (borrador/publicado/destacado/SEO). Al despublicar/eliminar, verificar que el
   backend limpie los blobs asociados.
3. Crear /web/historias, /web/historias/nuevo y /web/historias/[id] con editor
   de bloques (párrafo, imagen, cita, galería, datos), portada, categoría,
   autor, estado, fecha, destacado, SEO y vista previa.
4. Crear /web/pedidos y /web/pedidos/[id] con filtros por estado/fecha, detalle
   con ítems, cliente, totales, línea de tiempo, transiciones de estado, marcar
   pago, nota interna, imprimir/compartir y acción manual "Convertir en venta"
   usando VentaId. No escribir en tablas operativas desde Portal: usar los
   endpoints de pc-api.
5. Crear /web/ajustes para tarifa de envío, umbral de envío gratis, recogida,
   contacto/WhatsApp, redes, textos legales y SEO global.
6. Agregar pruebas de navegación/permisos y actualizar la documentación del
   Portal. Revisar accesibilidad, manejo de errores 400/403/409 y que las
   cookies pc_at/pc_csrf sigan aisladas de pc-web.
7. Verificar en Portal/: npm ci, npm run lint, npm run type-check, npm test y
   npm run build. No agregar dependencias de Web/ a Portal/ ni viceversa.

Restricciones: no toques Web/ ni el backend salvo bugs concretos documentados;
no agregues pc-web a Cors__AllowedOrigins de pc-api; política de costo $0 con
única excepción storagecoffedev (sin ACR, Key Vault, Application Insights,
Front Door/CDN, WAF, API Management, Redis, Azure DNS, ACS/SendGrid/WhatsApp
API, Logic Apps, Functions, Container Apps Jobs, Defender for Storage,
diagnostic settings, static website ni private endpoints); no hagas commit, no
cambies de rama ni hagas push.

Verifica build/lint/test/type-check de Portal/ y reporta el estado. Marca en
DOCS/PLAN-PC-WEB.md solo los ítems de Fase 3 realmente completados y redacta
DOCS/WEB/PROMPT-04-FASE-4.md para el siguiente chat limpio.
```
