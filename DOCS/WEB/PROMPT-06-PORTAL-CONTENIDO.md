# Prompt 06 — Portal: permisos, productos e historias

**Fase:** 3 (parte A) · **Depende de:** Prompt 05.

```text
Trabajas en C:\ProyectoCafe (monorepo, rama actual ya actualizada). Lee DOCS/PLAN-PC-WEB.md completo, en especial §6 y Fase 3, y revisa los endpoints administrativos creados en `server/api` (Prompt 05).

Objetivo: agregar la sección Web al Portal y permitir gestionar productos públicos e historias con sus imágenes inline.

Haz lo siguiente:
1. Agrega la sección "Web" en `Portal/src/lib/navigation.ts`, permisos correspondientes y traducciones en `messages/{es,en,fr,pt}.json`.
2. Crea `/web/productos` (listado con estado, destacado, precio, stock/variantes; publicar/archivar/preview; "Nuevo producto") y el formulario `/web/productos/nuevo` y `/web/productos/[id]` con pestañas Comercial (nombre, slug, variantes gramaje/molienda/precio/SKU/stock, vínculo opcional a lote), Editorial (resumen, historia, notas de cata, altura, variedad, proceso, cosecha, finca/región, productor), Imágenes (subida inline, orden, alt, crédito, portada) y Publicación (borrador/publicado, destacado, SEO). Al eliminar/despublicar, ejecuta la limpieza de blobs asociados mediante la API.
3. Crea `/web/historias`, `/web/historias/nuevo` y `/web/historias/[id]` con editor de bloques (párrafo, imagen, cita, galería, datos), portada, categoría, autor, estado, fecha, destacado, SEO y preview. Misma limpieza de medios al despublicar/eliminar.
4. Reutiliza MUI, DataGrid, diálogos, toasts, formularios y `apiFetch` existentes; agrega pruebas de navegación/permisos para esta parte.

Restricciones: no implementes todavía pedidos ni ajustes (van en el Prompt 07); no toques `server/api/` ni `Web/`; no hagas commit, no cambies de rama ni hagas push.

Verifica en `Portal/`: `npm ci`, `npm run lint`, `npm run type-check`, `npm test`, `npm run build`. Marca en DOCS/PLAN-PC-WEB.md solo los ítems de Fase 3 completados y reporta el resultado.
```
