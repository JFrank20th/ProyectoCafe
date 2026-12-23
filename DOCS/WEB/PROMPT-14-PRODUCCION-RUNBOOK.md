# Prompt 14 — Producción, verificación de costos y runbook

**Fase:** 7 (cierra Fase 7) · **Depende de:** Prompt 13.

```text
Trabajas en C:\ProyectoCafe (monorepo). Lee DOCS/PLAN-PC-WEB.md completo, en especial §3.2, §3.3, §5 y Fase 7.

Precondición de rama: el despliegue a producción solo se autoriza desde Development. Debes ejecutar en un checkout limpio de Development sincronizado con origin/Development. No cambies de rama ni hagas stash, reset o checkout automáticamente. Si la rama actual no es Development o hay cambios sin confirmar, no ejecutes verificaciones dependientes del commit actual ni acciones sobre Azure: reporta el bloqueo y limita la entrega a documentar el runbook y el procedimiento pendiente en DOCS/WEB/.

Objetivo: cerrar Fase 7 verificando el despliegue a producción de pc-web, pc-api y pc-portal realizado exclusivamente por GitHub Actions desde Development, ejecutar las comprobaciones funcionales y de costo, y documentar runbook y rollback.

Política de despliegue que debes verificar y documentar (no implementar ni alterar en este prompt):
- Solo un push o merge a Development puede activar el despliegue automático a producción, después de que pase el job ci-success.
- Los cambios en main no deben desencadenar ningún despliegue a producción.
- La ejecución manual solo se permite con workflow_dispatch seleccionando Development como rama y deploy=true; cualquier otra rama debe quedar bloqueada para desplegar.
- El pipeline conserva: validaciones backend/frontend/web, compilación y publicación de imágenes Docker (tag SHA y latest) de pc-api, pc-portal y pc-web, migración SQL idempotente, actualización en orden pc-api → pc-portal → pc-web, verificación de revisiones/health checks y rollback por imagen previa.

Haz lo siguiente:
1. Revisa .github/workflows/ci.yml y confirma que cumple la política anterior. Si aún permite desplegar desde main o por workflow_dispatch desde otra rama, repórtalo como bloqueo/acción pendiente; no edites el workflow ni fuerces el despliegue.
2. Localiza la ejecución del workflow asociada al commit actual de Development y valida que completó correctamente: CI en verde, imágenes publicadas con el SHA del commit, migración aplicada, actualizaciones en orden pc-api → pc-portal → pc-web y revisiones Healthy. No apliques migraciones ni ejecutes az containerapp update/create/delete ni workflow_dispatch para desplegar por tu cuenta; si el pipeline no se ejecutó o falló, reporta el bloqueo sin sustituirlo por un despliegue manual.
3. Verifica FQDN de Azure, certificado gestionado, probes/estado Healthy de las tres apps y que la allowlist CORS de pc-api siga solo con pc-portal.
4. Ejecuta smoke test E2E en producción (home, historia, tienda, pedido de prueba identificable y health checks) y confirma que un navegador en pc-web no recibe CORS administrativo ni envía cookies pc_at/pc_csrf al dominio público.
5. Revisa en Cost Management: consumo de Container Apps contra la concesión gratuita compartida, cuota de Log Analytics (0.1 GB/día y franquicia de cuenta de facturación), operaciones/egress de storagecoffedev, límites de Azure SQL (vCore-s, 32 GB), ausencia de secretos/PII en logs e inventario (az resource list) sin recursos de pago no aprobados.
6. Documenta en DOCS/WEB/ un runbook completo que incluya como mínimo:
   - Política de ramas y matriz de disparadores: push/merge a Development despliega tras ci-success; main no despliega; pull_request no despliega; workflow_dispatch solo despliega seleccionando Development con deploy=true.
   - Pasos del pipeline y orden de despliegue, incluidas validaciones, build/publicación de imágenes, migración SQL y health checks.
   - Procedimiento de verificación post-despliegue y smoke tests.
   - Rollback por imagen previa (aclarando que no revierte migraciones SQL por sí solo) y procedimiento de backup verificado sin costo (confirma antes que no genere recursos facturables; no crees Azure SQL adicional).
   - Procedimiento ante fallos o bloqueos y qué no hacer (no desplegar manualmente fuera del pipeline, no crear recursos de pago).
   - Dominio personalizado + certificado gestionado como opcional, sin ejecutarlo salvo instrucción explícita.
7. Marca Fase 7 como completada en DOCS/PLAN-PC-WEB.md solo si todas las verificaciones se ejecutaron realmente y el despliegue del pipeline fue confirmado.

Restricciones:
- No crees ni habilites recursos, features o configuraciones de pago; no crees Azure SQL adicional.
- No hagas commit, no cambies de rama, no hagas push ni PR, y no ejecutes despliegues directos (az containerapp update/create/delete, aplicación manual de migraciones SQL, docker push ni workflow_dispatch).
- No modifiques código de aplicación, infraestructura ni workflows; las únicas escrituras permitidas son documentación en DOCS/WEB/ y, si corresponde, la marca de Fase 7 en DOCS/PLAN-PC-WEB.md.
- Si la sesión no tiene credenciales/permisos de Azure o acceso al historial de GitHub Actions, no inventes ejecuciones ni resultados: entrega el runbook y los comandos de verificación exactos, y reporta el bloqueo.
```
