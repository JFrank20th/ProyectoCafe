# Prompt 07 - Fase 7: producción, verificación de costos y runbook

**Fase:** 7 (cierra Fase 7) · **Depende de:** Prompt 13 (Fase 6).

```text
Trabajas en C:\ProyectoCafe (monorepo, rama actual ya actualizada). Lee DOCS/PLAN-PC-WEB.md completo, en especial §3.2, §3.3, §5 y Fase 7, y DOCS/WEB/QA-FASE-6.md.

Objetivo: desplegar y verificar `pc-web`, `pc-api` y `pc-portal` en producción con runbook y rollback, respetando la política de costo $0.

Haz lo siguiente:
1. Aplica la migración en Azure SQL y despliega en orden `pc-api` -> `pc-portal` -> `pc-web` (o valida el pipeline completo).
2. Verifica FQDN de Azure, certificado gestionado, probes/estado Healthy de las tres apps y que la allowlist CORS de `pc-api` siga solo con `pc-portal`.
3. Ejecuta smoke test E2E en producción (home, historia, tienda, pedido, health checks), mide cold start real y confirma que un navegador en `pc-web` no recibe CORS administrativo ni envía cookies `pc_at`/`pc_csrf` al dominio público.
4. Revisa en Cost Management: consumo de Container Apps contra la concesión gratuita compartida, cuota de Log Analytics (`0.1 GB/día` y franquicia de cuenta de facturación), operaciones/egress de `storagecoffedev`, límites de Azure SQL (vCore-s, 32 GB), ausencia de secretos/PII en logs e inventario (`az resource list`) sin recursos de pago no aprobados. Revisa también el estado de las alertas de presupuesto/consumo; las alertas de Log Analytics/Storage siguen pendientes de aprobación explícita por posible cargo de Azure Monitor (ver DOCS/WEB/ALERTAS-COSTOS-PENDIENTES.md).
5. Documenta en `DOCS/WEB/` runbook, rollback por imagen y procedimiento de backup verificado sin costo (confirma antes que no genere recursos facturables; no crees Azure SQL adicional). Documenta como opcional el dominio personalizado + certificado gestionado, sin ejecutarlo salvo instrucción explícita.

Restricciones: no crees/habilites recursos o features de pago; no hagas commit, no cambies de rama ni hagas push. Si la sesión no tiene credenciales/permisos de Azure, no inventes ejecuciones ni resultados: entrega runbook y comandos exactos, y reporta el bloqueo.

Marca Fase 7 como completada en DOCS/PLAN-PC-WEB.md solo si las verificaciones se ejecutaron realmente.
```
