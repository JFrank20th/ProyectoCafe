# Prompt 10 — Web: tienda (catálogo y ficha de producto)

**Fase:** 4 (parte C) · **Depende de:** Prompt 08.

```text
Trabajas en C:\ProyectoCafe (monorepo, rama actual ya actualizada). Lee DOCS/PLAN-PC-WEB.md completo, en especial §4 (rutas, wireframes de tienda y ficha) y Fase 4. Revisa el design system, layout, SEO y consumo ISR creados en el Prompt 08 y los endpoints `/api/public/v1/products`.

Objetivo: implementar el catálogo curado y la ficha de microlote en `pc-web`.

Haz lo siguiente:
1. Implementa `/tienda`: intro curatorial, filtros discretos (proceso, tueste, notas), grid de productos en 3 columnas (foto, nombre, notas, altura, proceso, precio) y enlace a la ficha.
2. Implementa `/tienda/[slug]`: ISR, columna izquierda sticky con fotografía grande y mini galería; columna derecha con nombre, notas de cata, origen/finca/altura/variedad/cosecha/proceso, selector de gramaje (250/340/500 g), selector de molienda (grano entero, V60, prensa francesa, espresso, moka, aeropress, greca), precio dinámico según precio/stock de la variante de la API, CTA "Agregar al carrito" y acordeón de historia del lote/método sugerido.
3. Agrega metadata/Open Graph, canonical y JSON-LD `Product`, y estados vacíos/carga/error/sin stock coherentes con la marca.
4. Deja el CTA del carrito preparado para conectar el estado global en el Prompt 11 (sin implementar aún el carrito completo). Mantén accesibilidad AA y `next/image` optimizado.

Restricciones: no implementes `/historias`, carrito, checkout ni BFF; no toques `server/api/`, `Portal/` ni infraestructura; no hagas commit, no cambies de rama ni hagas push.

Verifica en `Web/`: `npm run lint`, `npm run type-check`, `npm test`, `npm run build`. Marca en DOCS/PLAN-PC-WEB.md solo los ítems de Fase 4 completados y reporta el resultado.
```
