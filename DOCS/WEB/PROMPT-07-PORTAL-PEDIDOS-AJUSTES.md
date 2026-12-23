# Prompt 07 — Portal: pedidos, ajustes, pruebas y documentación

**Fase:** 3 (parte B, cierra Fase 3) · **Depende de:** Prompt 06.

```text
Trabajas en C:\ProyectoCafe (monorepo, rama actual ya actualizada). Lee DOCS/PLAN-PC-WEB.md completo, en especial §6 y Fase 3, y revisa la sección Web creada en el Prompt 06.

Objetivo: completar la gestión de pedidos públicos y ajustes del sitio en el Portal.

Haz lo siguiente:
1. Crea `/web/pedidos`: bandeja con filtros por estado y fecha, estado de pago y totales.
2. Crea `/web/pedidos/[id]`: detalle con ítems, cliente, totales, línea de tiempo, transiciones de estado, marcar pagado, nota interna, imprimir/compartir y acción manual "Convertir en venta" (registra `VentaId`; sin doble descuento de stock).
3. Crea `/web/ajustes`: tarifa de envío, umbral de envío gratis, contacto/WhatsApp, redes, textos legales y SEO.
4. Agrega pruebas de navegación/permisos para pedidos y ajustes y actualiza la documentación del Portal.
5. Revisa que las pantallas de la sección Web respeten los permisos `Web.*` y funcionen en los 4 idiomas configurados.

Restricciones: no toques `server/api/` ni `Web/`; no hagas commit, no cambies de rama ni hagas push.

Verifica en `Portal/`: `npm ci`, `npm run lint`, `npm run type-check`, `npm test`, `npm run build`. Marca Fase 3 como completada en DOCS/PLAN-PC-WEB.md solo si todo quedó verificado.
```
