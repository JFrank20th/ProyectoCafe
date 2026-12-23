# Prompts correctivos — cierre de Fase 7 (`pc-web`, `pc-api`, `pc-portal`)

- **Origen:** bloqueos y hallazgos de la verificación del 22–23/12/2026 sobre `Development` (`0504ff7…`), documentados en [`VERIFICACION-FASE-7-PENDIENTE.md`](VERIFICACION-FASE-7-PENDIENTE.md).
- **Objetivo:** resolver cada bloqueo en una sesión independiente y, solo al final, cerrar Fase 7.
- **Uso:** copiar el contenido del archivo de cada prompt en una sesión limpia de OpenCode en `C:\ProyectoCafe`. Cada prompt indica precondiciones, permisos de escritura, pasos, validaciones y criterios de aceptación.
- **Importante:** el Prompt 14 original prohibía editar código/workflow y ejecutar acciones de escritura. Este plan correctivo **amplía expresamente** esos permisos por sesión, solo en los ámbitos indicados en cada prompt. Ninguna sesión debe crear recursos de pago (ACR, Key Vault, Application Insights, Front Door/CDN, WAF, Redis, Functions, Logic Apps, Container Apps Jobs, Defender, diagnostic settings, private endpoints, Azure DNS nuevo, Azure SQL adicional/copias, etc.) ni desplegar manualmente imágenes fuera del pipeline.

## Orden de ejecución

| Orden | Prompt | Resuelve | Depende de |
| --- | --- | --- | --- |
| 1 | [`CORR-01-POLITICA-DESPLIEGUE-CI.md`](CORR-01-POLITICA-DESPLIEGUE-CI.md) | `ci.yml` permite desplegar desde `main` y por `workflow_dispatch` desde `main` | Verificación Prompt 14 |
| 2 | [`CORR-02-AISLAMIENTO-COOKIES-ADMIN.md`](CORR-02-AISLAMIENTO-COOKIES-ADMIN.md) | `Auth__Cookie__Domain` compartido con `pc-web`; cookies `pc_at`/`pc_csrf` llegarían al dominio público | CORR-01 (para que el pipeline solo despliegue desde `Development`) |
| 3 | [`CORR-03-COSTOS-PRESUPUESTO-LOGS.md`](CORR-03-COSTOS-PRESUPUESTO-LOGS.md) | Presupuesto no cubre RG `AzureSql`; gasto histórico de bases eliminadas; consulta KQL vacía; métricas Storage sin datos | Independiente (puede ejecutarse en paralelo con CORR-02 si se respeta el árbol limpio de `Development`) |
| 4 | [`CORR-04-DESPLIEGUE-PIPELINE-Y-CONFIG.md`](CORR-04-DESPLIEGUE-PIPELINE-Y-CONFIG.md) | Run actual `waiting`; producción sigue en SHA anterior; falta activar cookies host-only/BFF en producción | CORR-01 y CORR-02 integrados en `Development` |
| 5 | [`CORR-05-CONTENIDO-Y-SMOKE-E2E.md`](CORR-05-CONTENIDO-Y-SMOKE-E2E.md) | Catálogo/stories vacíos en producción; smoke E2E de pedido, Portal y navegador no ejecutado | CORR-04 (despliegue y aislamiento activos) |
| 6 | [`CORR-06-VERIFICACION-FINAL-CIERRE-FASE-7.md`](CORR-06-VERIFICACION-FINAL-CIERRE-FASE-7.md) | Verificación final integral y marca de Fase 7 en `DOCS/PLAN-PC-WEB.md` | CORR-01 a CORR-05 completados y verificados |

## Reglas comunes a todas las sesiones

- Trabajar en `C:\ProyectoCafe`; si un prompt requiere rama `Development`, comprobar `git branch --show-current`, `git status --porcelain=v1` y `git rev-parse HEAD` vs `origin/Development` al iniciar. No hacer `reset`, `stash` ni `checkout` automático para “arreglar” un árbol sucio.
- No crear ni habilitar recursos o features de pago; única excepción aprobada de costo: `storagecoffedev` con la configuración mínima de §3.3 de `DOCS/PLAN-PC-WEB.md`.
- No desplegar imágenes manualmente (`docker push`, `az containerapp update --image` fuera de rollback aprobado) ni usar `workflow_dispatch` para saltar el pipeline. El despliegue de aplicaciones es exclusivamente por GitHub Actions desde `Development` tras `ci-success`.
- No exponer valores de secretos, cadenas de conexión, tokens ni PII en logs, documentación o respuestas. En consultas de logs, revisar sin volcar datos sensibles.
- Al terminar cada sesión, reportar: cambios realizados, comandos ejecutados, evidencia de validación, bloqueos restantes y archivos modificados. Si un paso de escritura no está autorizado en el prompt, detenerse y reportar en lugar de ejecutarlo.
