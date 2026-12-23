# Prompt 04 — Backend: dominio, aplicación, EF y migración

**Fase:** 2 (parte B) · **Depende de:** Prompt 02 (no requiere esperar al Prompt 03 para codificar).

```text
Trabajas en C:\ProyectoCafe (monorepo, rama actual ya actualizada). Lee DOCS/PLAN-PC-WEB.md completo, en especial §5 (frontera de dominio `Web`, entidades, stock/concurrencia, token de consulta) y Fase 2 (entidades, DTOs/servicios, infraestructura). Revisa los patrones reales de `server/api` (Clean Architecture, `OperationResult`, `IUnitOfWork`, `TimeProvider`, permisos, migraciones EF).

Objetivo: implementar la capa de dominio/aplicación y persistencia del esquema `Web`, sin exponer aún endpoints HTTP ni integrar almacenamiento real de blobs.

Haz lo siguiente:
1. Crea entidades y reglas en `ProyectoCafe.Domain/Entities/Web`: `ProductoPublico`, `ProductoPublicoVariante`, `ArticuloHistoria`, `RecursoMultimedia`, `PedidoPublico`, `PedidoPublicoItem`, `PedidoPublicoEvento`, `AjusteSitio`, con los campos y estados de §5 (incluye `RowVersion`, timestamps, `VentaId` nullable, `LoteCafeId` nullable, `StockPublico`, snapshots de ítems).
2. Crea DTOs, puertos, validadores y servicios en `ProyectoCafe.Application/Web`: `PublicCatalogService`, `PublicStoriesService`, `PublicOrdersService`, `MediaService`, con reglas de publicación/estado, recálculo de precios/totales en servidor, `IdempotencyKey`, token de consulta con alta entropía/hash/expiración, y reserva/descuento atómico de `StockPublico` con liberación al cancelar (sin sobreventa). Define el puerto de almacenamiento de medios para implementarlo después.
3. Implementa en `ProyectoCafe.Infrastructure`: configuraciones EF con schema `Web`, repositorios y una migración EF nueva. Regenera `tools/sqlserver-migrate-current.sql` con el procedimiento existente.
4. Crea pruebas unitarias/de servicios para reglas de dominio, publicación, cálculos, idempotencia, stock/concurrencia y token. No dupliques aún las pruebas de integración/seguridad de endpoints (van en el Prompt 05).

Restricciones: no toques `Portal/` ni `Web/`; no agregues servicios de pago ni Redis; `PedidoPublico` no escribe en tablas operativas (`Ventas`/`Inventario`); no hagas commit, no cambies de rama ni hagas push.

Verifica: `dotnet build ProyectoCafe.sln -c Release -warnaserror`, `dotnet test`, migración contra base de prueba y regeneración del script SQL. Si tienes acceso, revisa límites de la oferta gratuita de Azure SQL y documenta el estado. Marca en DOCS/PLAN-PC-WEB.md solo los ítems de Fase 2 realmente completados y reporta el resultado.
```
