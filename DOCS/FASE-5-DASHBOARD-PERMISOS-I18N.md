# Fase 5 — Dashboard de materia prima, navegación, permisos e i18n

> **Fase:** 5 del plan de trazabilidad.
> **Depende de:** Fases 2 y 3 (inventario de materia prima y consumo desde lotes).
> **Alcance:** solo lectura/KPIs, navegación, permisos y traducciones. No cambia
> reglas de inventario ni de consumo.

## 1. KPIs agregados al Dashboard de compras

El endpoint existente `GET /api/v1/dashboard/compras` mantiene su permiso
`Compras.Compras:Ver`. No se agregaron endpoints nuevos.

| KPI (DTO) | Origen | Regla |
| --- | --- | --- |
| `KgMateriaPrimaDisponible` | `Compras.InventarioCompraCafe.PesoDisponibleKg` | Suma del saldo actual de todas las compras. |
| `KgMateriaPrimaConsumidaPeriodo` | `Compras.MovimientosInventarioCompraCafe` | `SUM(ConsumoLote) - SUM(ReversaConsumo)` con `FechaMovimiento` dentro del período. |
| `ComprasPendientesSecado` | `Compras.ComprasCafe` + `SecadosCompraCafe` | Compras con `RequiereSecadoAplicado = 1` y `PesoInicialKg - SUM(PesoEntradaKg) > 0.001`. |
| `KgPendientesSecado` | `Compras.ComprasCafe` + `SecadosCompraCafe` | Suma de `PesoInicialKg - SUM(PesoEntradaKg)` de esas compras. |
| `KgSecadosPeriodo` | `Compras.MovimientosInventarioCompraCafe` | `SUM(EntradaSecado)` con `FechaMovimiento` dentro del período. |

Notas:

- El pendiente de secado **no** usa `EstadoCompraCafe`: una compra puede estar
  `Registrada` con etapas parciales y el KPI muestra el peso real restante.
- El saldo disponible es una foto actual, no del período. Los consumos y secados
  sí son del período seleccionado.
- Los valores se redondean a 3 decimales con `MidpointRounding.AwayFromZero` en
  `DashboardService`, igual que el resto del inventario.
- El Portal solo formatea los valores; no recalcula saldos.

## 2. Alerta de secado pendiente

`buildDashboardAlerts` usa `comprasPendientesSecado` y `kgPendientesSecado` del
DTO. Si por compatibilidad no llegaran, cae a `secado.pendientes` y
`secado.kgPendientes`. La alerta sigue enlazando a `/compras/cafe`.

## 3. Navegación y route-access

- **Compras** (`/compras/cafe`) se muestra con cualquiera de:
  `Compras.Compras`, `Compras.Inventario`, `Compras.Caficultores`,
  `Compras.Incentivos`, `Compras.Tipos`, `Compras.Variedades` (`:Ver`).
- **Café tostado** (`/inventario/CafeTostado`) se muestra con
  `Inventario.Lotes`, `Inventario.Presentaciones` o `Inventario.TiposCafe`
  (`:Ver`). Ya **no** se abre con `Compras.Variedades` ni `Compras.Tipos`.
- Variedades y tipos de proceso se administran dentro de Compras.
- El Dashboard de compras sigue oculto sin `Compras.Compras:Ver`, aunque el
  usuario tenga `Compras.Inventario:Ver`.

## 4. Auditoría de permisos

La migración `20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas`
ejecuta una migración set-based sobre `Seguridad.RolesPermisos`:

```sql
INSERT INTO Seguridad.RolesPermisos (RolId, Modulo, Accion)
SELECT DISTINCT origen.RolId, N'Compras.Inventario', N'Ver'
FROM Seguridad.RolesPermisos origen
WHERE (
        (origen.Modulo = N'Compras.Compras' AND origen.Accion IN (N'Ver', N'Crear'))
        OR (origen.Modulo = N'Inventario.Lotes' AND origen.Accion = N'Crear')
      )
  AND NOT EXISTS (
      SELECT 1 FROM Seguridad.RolesPermisos destino
      WHERE destino.RolId = origen.RolId
        AND destino.Modulo = N'Compras.Inventario'
        AND destino.Accion = N'Ver');
```

Resultado esperado:

- Roles con `Compras.Compras:Ver` (o `:Crear`) reciben `Compras.Inventario:Ver`.
- Roles con `Inventario.Lotes:Crear` reciben `Compras.Inventario:Ver`.
- El rol **Admin** recibe el permiso por el bootstrap
  (`SecurityBootstrapHostedService` toma el catálogo dinámico de endpoints).
- La migración de la Fase 1 ya movió `Inventario.Variedades:*` a
  `Compras.Variedades:*` y `Inventario.TiposProceso:*` a `Compras.Tipos:*`, y
  eliminó las filas viejas.

### Asignación manual necesaria

La migración no puede inferir accesos que nunca existieron. Revisar y asignar
manualmente, si aplica:

1. Roles personalizados que solo tenían `Compras.Secado` y deben consultar el
   inventario de materia prima: agregar `Compras.Inventario:Ver`.
2. Roles que solo tenían `Inventario.Existencias` o `Inventario.Movimientos`
   y no `Inventario.Lotes:Crear`: no reciben el permiso automáticamente.
3. Roles de solo lectura de Compras que no tenían `Compras.Compras:Ver` (por
   ejemplo, un rol que solo veía `Compras.Caficultores`): asignar
   `Compras.Inventario:Ver` si deben ver saldos.
4. Roles que requieran ajustes de inventario: asignar `Compras.Inventario:Crear`
   de forma explícita (nunca se concede por la migración).

Consulta de verificación posterior:

```sql
-- Roles sin Compras.Inventario:Ver que sí ven compras o crean lotes.
SELECT DISTINCT rp.RolId, r.Nombre
FROM Seguridad.RolesPermisos rp
INNER JOIN Seguridad.Roles r ON r.RolId = rp.RolId
WHERE (
        (rp.Modulo = N'Compras.Compras' AND rp.Accion IN (N'Ver', N'Crear'))
        OR (rp.Modulo = N'Inventario.Lotes' AND rp.Accion = N'Crear'))
  AND NOT EXISTS (
      SELECT 1 FROM Seguridad.RolesPermisos destino
      WHERE destino.RolId = rp.RolId
        AND destino.Modulo = N'Compras.Inventario'
        AND destino.Accion = N'Ver');
```

## 5. Traducciones

Se agregaron las claves del namespace `dashboard` en `es`, `en`, `fr` y `pt`:

- `rawMaterialTitle`, `rawMaterialAvailable`, `rawMaterialAvailableHint`
- `rawMaterialConsumed`, `rawMaterialConsumedHint`
- `rawMaterialDriedPeriod`, `rawMaterialDriedPeriodHint`
- `pendingDryingPurchases`, `pendingDryingPurchasesHint`
- `pendingDryingKg`, `pendingDryingKgHint`
- `rawMaterialNote`

La prueba `dashboard.test.ts` verifica que los cuatro idiomas tengan exactamente
las mismas claves. `purchasesNoGreenInventory` se conserva por compatibilidad,
pero ya no afirma que Compras no genere inventario: apunta al ledger.

## 6. Pruebas

- `DashboardComprasEndpointTests`: base vacía, pendiente de secado por peso real
  y conciliación de `KgMateriaPrimaDisponible`, consumos netos y secados del
  período contra el ledger.
- `dashboard-period.test.ts`: el Dashboard de compras se oculta sin
  `Compras.Compras:Ver`.
- `dashboard-alerts.test.ts`: la alerta usa el pendiente real del KPI.
- `navigation.test.ts` y `route-access.test.ts`: Café tostado solo se abre con
  permisos de inventario; Compras incluye Inventario y Variedades.
- `PermissionCatalogEndpointTests` y `AuthorizationEndpointTests`: el catálogo
  sigue exponiendo `Compras.Inventario` con `Ver`/`Crear`.
