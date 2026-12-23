# Prompt 12 — Web: BFF, checkout, seguimiento de pedido y flujo completo

**Fase:** 5 (parte B, cierra Fase 5) · **Depende de:** Prompts 05 y 11.

```text
Trabajas en C:\ProyectoCafe (monorepo, rama actual ya actualizada). Lee DOCS/PLAN-PC-WEB.md completo, en especial §3.2 (BFF), §4, §5 (pedidos, token de consulta, caché/seguridad) y Fase 5. Revisa el carrito (Prompt 11) y la API de pedidos (Prompt 05).

Objetivo: cerrar el flujo de compra sin pasarela con BFF de mismo origen, checkout, seguimiento de pedido y pruebas E2E.

Haz lo siguiente:
1. Implementa route handlers BFF en `Web/src/app/api/.../route.ts` para llamadas de navegador (`POST /orders` y consulta de pedido): reenvían a `PC_WEB_API_URL` en el mismo origen, con límites de tamaño/tiempo, sin reenviar cookies de administración ni cabeceras `Cookie` del navegador público y sin exponer el token en logs. No agregues `pc-web` a CORS de `pc-api`.
2. Implementa `/checkout` con datos de contacto/entrega, método de entrega (envío/recogida), método de pago (contraentrega/transferencia/coordinar por WhatsApp), aceptación de Habeas Data y resumen en COP.
3. Integra `POST /orders` a través del BFF con `Idempotency-Key`, recálculo/refresco de precio y stock antes de confirmar, manejo de `409` por stock, estados de carga/error y prevención de doble envío. Vacía el carrito solo tras confirmación.
4. Implementa `/pedido/[code]` con consulta por `X-Order-Token`, expiración, rate limit, `Referrer-Policy: no-referrer`, estados del pedido y copy de confirmación.
5. Implementa la notificación mínima sin costo (enlace/plantilla `wa.me` o aviso en la bandeja de `/web/pedidos`); no agregues servicios de correo/SMS pagos.
6. Agrega pruebas E2E/integración del flujo carrito → checkout → pedido visible en `/web/pedidos` → cambio de estado → consulta pública, verificando que el navegador nunca llama a `pc-api` directamente ni envía cookies admin al BFF. Actualiza documentación de pruebas si aplica.

Restricciones: no crees recursos/servicios pagos; no toques `server/api/` (salvo correcciones imprescindibles documentadas) ni infraestructura; no hagas commit, no cambies de rama ni hagas push.

Verifica en `Web/`: `npm run lint`, `npm run type-check`, `npm test`, `npm run build` y las pruebas E2E del flujo. Marca Fase 5 como completada en DOCS/PLAN-PC-WEB.md solo si todo quedó verificado.
```
