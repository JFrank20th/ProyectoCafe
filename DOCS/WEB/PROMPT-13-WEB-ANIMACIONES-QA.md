# Prompt 13 — Web: animaciones, pulido, QA y seguridad

**Fase:** 6 (cierra Fase 6) · **Depende de:** Prompt 12 (y páginas de Prompts 09–10).

```text
Trabajas en C:\ProyectoCafe (monorepo, rama actual ya actualizada). Lee DOCS/PLAN-PC-WEB.md completo, en especial §3.2, §3.3, §4 (movimiento, accesibilidad, rendimiento) y Fase 6.

Objetivo: pulir la experiencia editorial de `pc-web` con animaciones contenidas y completar QA, rendimiento y seguridad.

Haz lo siguiente:
1. Integra Framer Motion (`motion`) y Lenis (solo desktop con `prefers-reduced-motion: no-preference`, desactivado en táctil). Implementa reveals suaves, parallax leve, transiciones de página, apertura del carrito y galería inmersiva. Anima solo `transform`/`opacity`, nada bloqueante sobre el fold y `priority` solo en la imagen LCP. Todo usable sin animación.
2. Ejecuta QA con Playwright (compra completa, teclado, móvil), axe y Lighthouse; revisa cold start y carga. Si hay acceso a Azure, valida que el volumen de logs no acerque la cuota diaria de Log Analytics al límite y que las alertas de presupuesto/consumo funcionen; si no, documenta la verificación pendiente con comandos.
3. Revisa cabeceras de seguridad en `Web/` (CSP, `Referrer-Policy: no-referrer`, HSTS), que el BFF no propague cookies admin y que el token de pedido no aparezca en logs ni URLs de terceros. Corrige lo necesario.
4. Ajusta copy, microinteracciones, estados de error y metadatos finales; documenta el QA en `DOCS/WEB/`.
5. No agregues Application Insights, CDN/Front Door ni servicios pagos.

Restricciones: no toques `server/api/` ni `Portal/` salvo correcciones imprescindibles documentadas; no hagas commit, no cambies de rama ni hagas push.

Verifica en `Web/`: `npm ci`, `npm run lint`, `npm run type-check`, `npm test`, `npm run build`. Marca Fase 6 como completada en DOCS/PLAN-PC-WEB.md solo si todo quedó verificado.
```
