# Prompt 11 — Web: carrito y drawer accesible

**Fase:** 5 (parte A) · **Depende de:** Prompt 10.

```text
Trabajas en C:\ProyectoCafe (monorepo, rama actual ya actualizada). Lee DOCS/PLAN-PC-WEB.md completo, en especial §4 (wireframe del carrito) y Fase 5 (primer ítem). Revisa `/tienda/[slug]` y los tipos de producto creados en el Prompt 10.

Objetivo: implementar el carrito de compras en cliente con drawer lateral accesible y página de respaldo.

Haz lo siguiente:
1. Implementa el estado del carrito en cliente con persistencia en `localStorage`: líneas con producto/variante, gramaje/molienda, cantidades, subtotal en COP, validación de stock/precio contra los datos públicos del catálogo y manejo de líneas no disponibles.
2. Conecta el CTA "Agregar al carrito" de `/tienda/[slug]` y el botón del header con el carrito.
3. Implementa el drawer lateral (420px, backdrop Café al 40%) con lista de ítems, controles de cantidad/eliminar, subtotal, texto de envío "se calcula", CTA "Finalizar pedido" y "Seguir explorando"; accesible con focus trap, cierre con `Esc` y foco gestionado.
4. Implementa `/carrito` como página de respaldo con el mismo resumen y acciones.
5. Agrega pruebas del módulo de carrito (persistencia, cantidades, validaciones, totales).

Restricciones: no implementes todavía checkout, BFF ni `/pedido/[code]`; no uses `NEXT_PUBLIC_*` para configuración de entorno; no toques `server/api/`, `Portal/` ni infraestructura; no hagas commit, no cambies de rama ni hagas push.

Verifica en `Web/`: `npm run lint`, `npm run type-check`, `npm test`, `npm run build`. Marca en DOCS/PLAN-PC-WEB.md los ítems de Fase 5 completados y reporta el resultado.
```
