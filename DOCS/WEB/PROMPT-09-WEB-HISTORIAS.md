# Prompt 09 — Web: historias (índice y artículo)

**Fase:** 4 (parte B) · **Depende de:** Prompt 08.

```text
Trabajas en C:\ProyectoCafe (monorepo, rama actual ya actualizada). Lee DOCS/PLAN-PC-WEB.md completo, en especial §4 (rutas y wireframes de historias) y Fase 4. Revisa el design system, layout, SEO y consumo ISR creados en el Prompt 08 y los endpoints `/api/public/v1/stories`.

Objetivo: implementar el módulo editorial de historias en `pc-web`.

Haz lo siguiente:
1. Implementa `/historias`: header editorial, artículo destacado grande, grid de 2 columnas con categorías (Origen, Procesos, Cultura, Recetas), filtros discretos y paginación o "cargar más".
2. Implementa `/historias/[slug]`: ISR con `generateStaticParams`, hero con imagen/título/overline categoría · fecha · autor, renderizador de bloques tipados (párrafo, imagen full, cita, galería, datos), barra de progreso de lectura y "Sigue leyendo" con 3 artículos relacionados.
3. Agrega metadata/Open Graph, canonical y JSON-LD `Article` por artículo, y estados vacíos/carga/error coherentes con la marca.
4. Mantén accesibilidad AA (navegación por teclado, foco, contraste, alt obligatorio) y `next/image` optimizado.

Restricciones: no implementes `/tienda`, carrito ni checkout; no toques `server/api/`, `Portal/` ni infraestructura; no hagas commit, no cambies de rama ni hagas push.

Verifica en `Web/`: `npm run lint`, `npm run type-check`, `npm test`, `npm run build`. Marca en DOCS/PLAN-PC-WEB.md solo los ítems de Fase 4 completados y reporta el resultado.
```
