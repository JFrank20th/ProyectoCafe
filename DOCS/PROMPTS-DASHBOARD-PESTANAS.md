# Prompts de implementación — Dashboard organizado en pestañas

> **Uso:** ejecutar las fases en orden, una sesión de IA por fase.
> **Rama:** trabajar sobre la rama actual ya actualizada. No cambiar de rama,
> no hacer `commit` ni `stage` y no descartar cambios existentes del árbol de
> trabajo.
>
> Cada prompt está pensado para iniciar una sesión limpia y copiarse completo
> desde su bloque de código. La Fase 2 hace referencia a la sección
> **Especificación de textos — Fase 2** de este mismo documento, que debe estar
> disponible en el repositorio.

| Fase | Prompt | Depende de |
| --- | --- | --- |
| 1 | [Pestañas y navegación del Dashboard](#fase-1--pestañas-y-navegación-del-dashboard) | — |
| 2 | [Claridad de títulos, etiquetas y textos](#fase-2--claridad-de-títulos-etiquetas-y-textos) | Fase 1 |
| 3 | [QA final y documentación](#fase-3--qa-final-y-documentación) | Fases 1–2 |

---

## Fase 1 — Pestañas y navegación del Dashboard

````markdown
# PROMPT — FASE 1: Pestañas y navegación del Dashboard

Trabajas en `C:\ProyectoCafe` sobre la rama actual ya actualizada. No cambies de rama, no hagas commit, no hagas stage y no descartes cambios existentes del árbol de trabajo. Esta sesión implementa solo la Fase 1. No agregues datos mock, demo ni valores inventados. La marca visible es Grieta. No toques backend ni endpoints.

## Contexto

- El Dashboard de `/dashboard` muestra hoy todos sus bloques en una sola página desde `Portal/src/components/dashboard/dashboard-view.tsx`.
- Se aprobó organizarlo en pestañas dentro de `/dashboard`, sin crear rutas nuevas, sin parámetros de URL nuevos, sin cambios de API/backend y sin permisos nuevos.
- `useDashboardData` ya carga en paralelo las secciones permitidas; debe seguir funcionando igual. Cambiar de pestaña solo debe cambiar la vista, sin nuevas consultas.
- El patrón de pestañas MUI ya se usa en `Portal/src/app/dashboard/ventas/page.tsx` (`Tabs` y `Tab` con `variant="scrollable"` y `allowScrollButtonsMobile`).
- Los permisos disponibles se calculan con `selectDashboardSections` en `Portal/src/lib/dashboard/period.ts`.

## Objetivo

Reorganizar `dashboard-view.tsx` en un encabezado compartido y cinco pestañas:
**Resumen**, **Ventas**, **Compras**, **Inventario** y **Clientes**, conservando todos los componentes, funcionalidades, enlaces, permisos y estados actuales.

## Archivos

Revisa antes de implementar:

```text
Portal/src/components/dashboard/dashboard-view.tsx
Portal/src/components/dashboard/dashboard-header.tsx
Portal/src/components/dashboard/dashboard-alerts.tsx
Portal/src/components/dashboard/dashboard-skeletons.tsx
Portal/src/components/dashboard/section-error.tsx
Portal/src/components/dashboard/empty-state.tsx
Portal/src/components/dashboard/kpi-card.tsx
Portal/src/components/dashboard/section-card.tsx
Portal/src/components/dashboard/sales-summary-card.tsx
Portal/src/components/dashboard/top-clients-table.tsx
Portal/src/components/dashboard/top-products-chart.tsx
Portal/src/components/dashboard/recent-sales-table.tsx
Portal/src/components/dashboard/purchases-summary-card.tsx
Portal/src/components/dashboard/purchases-by-type-chart.tsx
Portal/src/components/dashboard/recent-purchases-table.tsx
Portal/src/components/dashboard/inventory-summary-card.tsx
Portal/src/components/dashboard/inventory-by-presentation-chart.tsx
Portal/src/components/dashboard/expiring-lots-table.tsx
Portal/src/components/dashboard/recent-movements-table.tsx
Portal/src/components/dashboard/clients-summary-card.tsx
Portal/src/hooks/useDashboardData.ts
Portal/src/lib/dashboard/period.ts
Portal/src/lib/dashboard/types.ts
Portal/src/app/dashboard/ventas/page.tsx
Portal/messages/es.json
Portal/messages/en.json
Portal/messages/pt.json
Portal/messages/fr.json
Portal/src/tests/dashboard.test.ts
Portal/src/tests/i18n-parity.test.ts
```

Modifica solo:

```text
Portal/src/components/dashboard/dashboard-view.tsx
Portal/messages/es.json
Portal/messages/en.json
Portal/messages/pt.json
Portal/messages/fr.json   (solo agregar las claves nuevas indicadas)
Portal/src/lib/dashboard/tabs.ts          (nuevo, opcional recomendado)
Portal/src/tests/dashboard-tabs.test.ts   (nuevo)
```

En esta fase no reescribas los textos existentes del namespace `dashboard`; solo agrega las claves nuevas de pestañas y badge. La Fase 2 actualizará los textos existentes.

## Comportamiento requerido

1. **Encabezado compartido:** `DashboardHeader` queda arriba de las pestañas, con título, subtítulo, selector de período, botón Actualizar, última actualización y selector global de período.
2. **Pestañas:** usa `Tabs`/`Tab` de MUI, accesibles y con scroll horizontal en móvil. Orden fijo:
   - `resumen`
   - `ventas`
   - `compras`
   - `inventario`
   - `clientes`
3. **Contenido por pestaña:**
   - **Resumen:** tarjetas KPI generales existentes (con sus estados de carga/error/sin permisos/vacío), gráfico `SalesTrendChart` y `DashboardAlerts`. El gráfico conserva el manejo actual de series disponibles, carga y error parcial.
   - **Ventas:** `SalesSummaryCard`, `TopClientsTable`, `TopProductsChart` y `RecentSalesTable`.
   - **Compras:** `PurchasesSummaryCard`, `PurchasesByTypeChart` y `RecentPurchasesTable`.
   - **Inventario:** `InventorySummaryCard`, `InventoryByPresentationChart`, `ExpiringLotsTable` y `RecentMovementsTable` solo cuando `sections.movimientos` esté permitido y existan datos. La carga de movimientos mantiene su estado actual.
   - **Clientes:** `ClientsSummaryCard`.
4. **Visibilidad por permisos:** la pestaña **Resumen** se muestra siempre que el usuario tenga al menos una sección permitida (`hasSections`). Las pestañas de módulos solo se muestran si su sección está permitida (`sections.ventas`, `sections.compras`, `sections.inventario`, `sections.clientes`). No debe existir una pestaña de movimientos separada.
5. **Estado inicial y fallback:** la pestaña inicial es **Resumen**. Si la pestaña activa deja de estar disponible, se muestra **Resumen**. Renderiza solo el contenido de la pestaña activa; no dupliques ni desmontes datos del hook.
6. **Estados por pestaña:** reutiliza `DashboardKpiSkeleton`, `DashboardSectionSkeleton`, `SectionError` y `EmptyState` para conservar los estados de carga, error, sin permisos y vacío existentes, con reintento funcional. Mantén los estados globales `noModules` y `noIndicators`.
7. **Descripción de pestaña:** muestra debajo de las pestañas una línea descriptiva de la pestaña activa usando la clave `tab<Nombre>Description`.
8. **Alertas:** las alertas se muestran en **Resumen**. Muestra un contador discreto en la pestaña **Resumen** cuando existan alertas distintas del estado `success` ("sin alertas"), con etiqueta accesible; no cuentes el estado `success`. Conserva los enlaces y acciones de cada alerta.
9. **Enlaces y componentes:** conserva todos los enlaces existentes ("Ver historial", "Ver compras", "Ver inventario", "Ver clientes" y enlaces de alertas), sus destinos y todos los componentes actuales.
10. **Accesibilidad:** usa `aria-label` para el grupo de pestañas, asocia cada pestaña con su panel (`role="tabpanel"`, `id`, `aria-labelledby`) y mantén foco visible y navegación por teclado.
11. **i18n:** agrega estas claves nuevas en los cuatro idiomas con valores naturales y consistentes (español como referencia):
   - `tabsAria`: `"Vistas del panel de control"`
   - `tabResumen`: `"Resumen"`
   - `tabVentas`: `"Ventas"`
   - `tabCompras`: `"Compras"`
   - `tabInventario`: `"Inventario"`
   - `tabClientes`: `"Clientes"`
   - `tabResumenDescription`: `"Indicadores clave, evolución de ventas y compras, y situaciones que requieren atención."`
   - `tabVentasDescription`: `"Facturación, cobros, cartera, principales clientes y productos, y últimas ventas del período."`
   - `tabComprasDescription`: `"Compras de café del período, saldo actual de materia prima, avance de secado y principales caficultores."`
   - `tabInventarioDescription`: `"Existencias actuales de café terminado, lotes vencidos o próximos a vencer y movimientos del período."`
   - `tabClientesDescription`: `"Clientes activos y nuevos registrados en el período. No incluye montos de ventas."`
   - `alertsTabBadgeAria`: `"Alertas pendientes: {count}"`
12. **Pruebas:** crea una función pura testeable (por ejemplo en `Portal/src/lib/dashboard/tabs.ts`) para calcular las pestañas disponibles y resolver la pestaña activa con fallback. Agrega `Portal/src/tests/dashboard-tabs.test.ts` cubriendo: sin permisos, solo Ventas, solo Clientes, permisos de Inventario con y sin Movimientos, todos los permisos, orden de pestañas y fallback a Resumen.

## Verificación y cierre

- Ejecuta en `Portal`: `npm run type-check` y `npm test`.
- Corrige solo errores causados por esta fase y repite hasta que pasen.
- No hagas commit. Al terminar, resume archivos modificados, pruebas ejecutadas y decisiones relevantes.
````

---

## Fase 2 — Claridad de títulos, etiquetas y textos

````markdown
# PROMPT — FASE 2: Claridad de títulos, etiquetas y textos del Dashboard

Trabajas en `C:\ProyectoCafe` sobre la rama actual ya actualizada. No cambies de rama, no hagas commit, no hagas stage y no descartes cambios existentes del árbol de trabajo. Esta sesión implementa solo la Fase 2. No agregues datos mock, demo ni valores inventados. No toques backend ni endpoints.

## Contexto

- La Fase 1 ya organizó el Dashboard en las pestañas Resumen, Ventas, Compras, Inventario y Clientes y agregó las claves nuevas `tabsAria`, `tabResumen`, `tabVentas`, `tabCompras`, `tabInventario`, `tabClientes`, `tab*Description` y `alertsTabBadgeAria`.
- Los textos visibles del Dashboard viven en el namespace `dashboard` de `Portal/messages/es.json`, `en.json`, `pt.json` y `fr.json`. La prueba `Portal/src/tests/i18n-parity.test.ts` y `dashboard.test.ts` exigen paridad de claves y algunas claves obligatorias.
- La propuesta aprobada busca nombres claros, eliminar ambigüedades como "Cartera", "Top", "Monto > 30 días" y "Producción registrada", y distinguir períodos de fotos actuales.

## Objetivo

Aplicar la tabla **Especificación de textos — Fase 2** de `DOCS/PROMPTS-DASHBOARD-PESTANAS.md` en los cuatro idiomas y hacer los ajustes mínimos de componentes para las claves nuevas o divididas.

## Instrucciones

1. Lee la sección **Especificación de textos — Fase 2** de `DOCS/PROMPTS-DASHBOARD-PESTANAS.md` y aplica todas las filas.
2. En `Portal/messages/es.json`, `en.json`, `pt.json` y `fr.json`:
   - actualiza los valores de las claves existentes listadas en la tabla;
   - agrega las claves nuevas indicadas (`scopeNote`, `trendSubtitle`, `clientesSummaryTitle`);
   - no elimines ninguna clave existente del namespace `dashboard` ni cambies las claves agregadas en la Fase 1;
   - traduce de forma natural en `en`, `pt` y `fr`, conservando los placeholders (`{range}`, `{count}`, `{percent}`, `{time}`, etc.) y la terminología equivalente;
   - actualiza `navigation.dashboard` en los cuatro idiomas para que coincida con `dashboard.title` de cada idioma.
3. Ajustes mínimos de componentes:
   - `Portal/src/components/dashboard/clients-summary-card.tsx`: usa `t('clientesSummaryTitle')` como título de la tarjeta; conserva subtítulo, tooltip, acción y contenido.
   - `Portal/src/components/dashboard/sales-trend-chart.tsx`: pasa `subtitle={t('trendSubtitle')}` a `SectionCard`; conserva el resto del gráfico.
   - `Portal/src/components/dashboard/dashboard-header.tsx`: muestra `t('scopeNote')` como texto secundario breve debajo del subtítulo, dentro del mismo bloque de título, sin romper el layout responsive ni el modo oscuro.
   - No cambies lógica funcional, permisos, pestañas, endpoints, estilos de marca ni textos fuera del Dashboard y `navigation.dashboard`.
4. Revisa que no quede texto visible hardcodeado ni referencias a claves inexistentes en los componentes del Dashboard.
5. Ejecuta en `Portal`: `npm run type-check` y `npm test`. Corrige solo errores causados por esta fase.

## Verificación y cierre

- No hagas commit. Al terminar, resume claves modificadas y agregadas por idioma, componentes ajustados y pruebas ejecutadas.
````

---

## Especificación de textos — Fase 2

> Esta sección es la fuente de verdad para el prompt anterior. Los valores de
> la columna **Nuevo valor (es)** son el texto de referencia en español. En
> `en`, `pt` y `fr` se traducen manteniendo el mismo significado, formato y
> placeholders. Las claves no listadas se conservan como están.

### Encabezado, navegación y estados generales

| Clave | Nuevo valor (es) |
| --- | --- |
| `navigation.dashboard` | `Panel de control` |
| `subtitle` | `Resumen operativo de Grieta · {range}` |
| `subtitleLoading` | `Resumen operativo de Grieta · consultando período…` |
| `subtitleUnavailable` | `Resumen operativo de Grieta · sin datos del período` |
| `periodAriaLabel` | `Período de los indicadores` |
| `period7d` | `7 días` |
| `period30d` | `30 días` |
| `period90d` | `90 días` |
| `periodMonth` | `Este mes` |
| `noModulesDescription` | `Contacta a un administrador para que asigne permisos de Ventas (incluido Clientes), Compras o Inventario.` |
| `noIndicatorsDescription` | `Cuando tu cuenta tenga permisos de consulta, aquí verás los indicadores correspondientes.` |
| `viewModule` | `Ir al módulo` |
| `errorLoading` | `No se pudo cargar esta sección. Puedes reintentar.` |
| `emptyClientes` | `No hay clientes activos ni nuevos en el período.` |
| `scopeNote` (nueva) | `Cartera e inventario son saldos actuales; el resto corresponde al período seleccionado.` |

### Resumen: KPIs, tendencia y alertas

| Clave | Nuevo valor (es) |
| --- | --- |
| `ventasTitle` | `Ventas del período` |
| `salesCount` | `Ventas registradas` |
| `ticketPromedio` | `Promedio por venta` |
| `carteraTitle` | `Cartera pendiente` |
| `salesWithBalance` | `Ventas con saldo pendiente` |
| `amountOver30` | `Saldo con más de 30 días` |
| `comprasTitle` | `Compras del período` |
| `purchasesCount` | `Compras registradas` |
| `kgPurchased` | `kg recibidos` |
| `inventarioTitle` | `Inventario disponible` |
| `packages` | `Paquetes disponibles` |
| `clientesTitle` | `Clientes activos` |
| `formulaVentas` | `Suma del total facturado de ventas registradas en el período; excluye canceladas y anuladas. El promedio por venta es el total facturado dividido entre el número de ventas.` |
| `formulaClientes` | `Clientes activos (estado actual) y clientes nuevos creados dentro del período consultado.` |
| `trendTitle` | `Ventas y compras por día` |
| `trendSubtitle` (nueva) | `Montos diarios del período; no es utilidad ni margen.` |
| `trendBothInCop` | `Valores en pesos colombianos (COP)` |
| `alertsTitle` | `Alertas y avisos operativos` |
| `alertsSubtitle` | `Situaciones detectadas en Ventas, Compras e Inventario que requieren revisión.` |
| `alertsView` | `Revisar` |
| `alertNoAlerts` | `No hay situaciones pendientes en las secciones disponibles.` |

### Ventas

| Clave | Nuevo valor (es) |
| --- | --- |
| `salesSummaryTitle` | `Facturación y cobros del período` |
| `salesSummarySubtitle` | `Ventas registradas, pagos recibidos y saldo por cobrar en el período.` |
| `billedAmount` | `Total facturado` |
| `averageTicket` | `Promedio por venta` |
| `averageTicketHint` | `Total facturado dividido entre el número de ventas.` |
| `collectionsPeriod` | `Pagos recibidos en el período` |
| `collectionsPeriodHint` | `Pagos registrados en el período según su fecha de pago.` |
| `collectionProgress` | `Avance de cobro de las ventas del período` |
| `collectedOfPeriod` | `Cobrado de las ventas del período` |
| `collectedOfPeriodDetail` | `Cobrado {collected} de {billed} del total facturado.` |
| `paymentStatusTitle` | `Ventas por estado de pago` |
| `noPaymentStatus` | `No hay ventas registradas en el período para clasificar por estado de pago.` |
| `topClientsTitle` | `Clientes con mayores ventas` |
| `topClientsSubtitle` | `Ranking por total vendido. La barra es relativa al cliente con mayor monto.` |
| `salesColumn` | `Nº de ventas` |
| `shareColumn` | `Respecto al mayor` |
| `relativeShareLabel` | `Porcentaje respecto al cliente con mayor monto: {percent}.` |
| `topProductsTitle` | `Productos más vendidos` |
| `topProductsSubtitle` | `Ranking por total vendido: presentación, tipo de café, paquetes y monto.` |
| `recentSalesTitle` | `Últimas ventas del período` |
| `recentSalesSubtitle` | `Ventas registradas más recientes dentro del período seleccionado.` |
| `recentSalesViewAll` | `Ver historial de ventas` |
| `recentSalesViewAllAria` | `Ver historial de ventas: listado completo de ventas` |

### Compras

| Clave | Nuevo valor (es) |
| --- | --- |
| `purchasesSummaryTitle` | `Compras y materia prima` |
| `purchasesSummarySubtitle` | `Compras del período, saldo actual de materia prima y avance de secado.` |
| `purchasesTooltip` | `Incluye compras registradas y con secado completado del período. La materia prima es un inventario separado del café terminado.` |
| `totalPurchased` | `Total comprado en el período` |
| `averagePricePerKg` | `Precio promedio por kg` |
| `averagePricePerKgHint` | `Total comprado dividido entre los kg recibidos.` |
| `farmersWithPurchases` | `Caficultores con compras en el período` |
| `rawMaterialTitle` | `Materia prima (saldo actual)` |
| `rawMaterialAvailable` | `kg disponibles` |
| `rawMaterialAvailableHint` | `Saldo actual de materia prima en el módulo de Compras.` |
| `rawMaterialConsumed` | `kg consumidos en el período` |
| `rawMaterialDriedPeriod` | `kg que ingresaron a secado` |
| `pendingDryingPurchasesHint` | `Compras con peso aún pendiente de secado.` |
| `pendingDryingKg` | `kg pendientes de secado` |
| `pendingDryingKgHint` | `Peso que aún no ha ingresado a secado.` |
| `rawMaterialNote` | `El saldo disponible es actual; los consumos y kg secados corresponden al período seleccionado.` |
| `purchasesByTypeTitle` | `Compras por tipo de café` |
| `purchasesByTypeSubtitle` | `Monto, kg y cantidad de compras por tipo registrado en cada compra.` |
| `topFarmersTitle` | `Caficultores con mayores compras` |
| `topFarmersSubtitle` | `Ranking por total comprado en el período.` |
| `recentPurchasesTitle` | `Últimas compras del período` |
| `recentPurchasesSubtitle` | `Compras registradas más recientes dentro del período seleccionado.` |
| `recentPurchasesViewAll` | `Ver módulo de compras` |
| `recentPurchasesViewAllAria` | `Ver módulo de compras: listado completo de compras de café` |

### Inventario

| Clave | Nuevo valor (es) |
| --- | --- |
| `inventorySummaryTitle` | `Existencias actuales de café terminado` |
| `inventorySummarySubtitle` | `Saldo actual de lotes no eliminados; no depende del período seleccionado.` |
| `inventoryKgAvailable` | `kg netos disponibles` |
| `lotsBlockedWithStock` | `Con existencias` |
| `presentationSubtitle` | `Paquetes y kg disponibles de lotes no eliminados.` |
| `expiringTitle` | `Lotes vencidos o próximos a vencer` |
| `expiringSubtitle` | `Lotes con existencias vencidos o que vencen en los próximos 30 días.` |
| `expiringViewAll` | `Ver módulo de inventario` |
| `expiringViewAllAria` | `Ver módulo de inventario: café tostado` |
| `productionTitle` | `Lotes registrados por fecha de producción` |
| `productionCountLabel` | `lotes con fecha de producción en el período` |
| `productionSubtitle` | `Cantidad de lotes por fecha de producción (no mide kg producidos).` |
| `productionDisclaimer` | `La serie muestra lotes registrados por fecha de producción; el sistema no registra kg producidos.` |
| `noProductionLots` | `No hay lotes con fecha de producción en el período.` |
| `recentMovementsTitle` | `Últimos movimientos del período` |
| `recentMovementsSubtitle` | `Entradas, salidas y ajustes de inventario registrados en el período.` |
| `recentMovementsViewAll` | `Ver movimientos de inventario` |
| `kgColumn` | `kg` |

### Clientes

| Clave | Nuevo valor (es) |
| --- | --- |
| `clientesSummaryTitle` (nueva) | `Resumen de clientes` |
| `clientsSummarySubtitle` | `Clientes activos (estado actual) y clientes nuevos creados en el período. No incluye montos de ventas.` |
| `clientsNoAmountsNote` | `Para ver clientes con mayores ventas y montos, consulta Ventas > Clientes.` |
| `clientsViewAll` | `Ver clientes en Ventas` |
| `clientsViewAllAria` | `Ver clientes en Ventas: módulo de Ventas` |

---

## Fase 3 — QA final y documentación

````markdown
# PROMPT — FASE 3: QA final y documentación del Dashboard

Trabajas en `C:\ProyectoCafe` sobre la rama actual ya actualizada. No cambies de rama, no hagas commit, no hagas stage y no descartes cambios existentes del árbol de trabajo. Esta sesión implementa solo la Fase 3. No agregues funcionalidades nuevas ni datos mock/demo. No toques backend ni endpoints.

## Contexto

- Las Fases 1 y 2 ya deben estar implementadas: pestañas del Dashboard, permisos, contador de alertas en Resumen y textos claros en los cuatro idiomas.
- El Dashboard está en `Portal/src/components/dashboard/`, usa `useDashboardData` y las pruebas están en `Portal/src/tests/`.
- La documentación de usuario afectada es `DOCS/MANUAL_USUARIO_SISTEMA.md` (secciones 2.5 y 6.5) y `DOCS/PORTAL_VISUAL_GUIDE.md` (sección Semántica del Dashboard).
- Existen cambios previos en el árbol de trabajo; respétalos y no los reviertas.

## Objetivo

Verificar el funcionamiento integral de los cambios, corregir solo fallas causadas por estas fases y actualizar la documentación de usuario/guía visual para reflejar la organización en pestañas y los nombres nuevos.

## Instrucciones

1. Revisa los cambios de las Fases 1 y 2 en el Dashboard y confirma:
   - existen las pestañas Resumen, Ventas, Compras, Inventario y Clientes en ese orden;
   - Resumen es la pestaña inicial y el fallback si la activa no está permitida;
   - cada pestaña muestra solo los componentes que le corresponden y no se perdió ninguno de los actuales;
   - el encabezado, período, botón Actualizar y última actualización son compartidos;
   - las pestañas se ocultan según permisos y los movimientos requieren permiso de movimientos;
   - las alertas viven en Resumen, conservan enlaces y el badge no cuenta el estado `success`;
   - se conservan estados de carga, error, sin permisos, vacío, reintento y enlaces;
   - no hay rutas nuevas, llamadas nuevas al backend ni textos visibles hardcodeados;
   - los cuatro idiomas tienen las mismas claves y traducciones coherentes.
2. Ejecuta en `Portal`: `npm run ci` (lint, type-check, test y build). Si falla por causa de estos cambios, corrige lo mínimo necesario y vuelve a ejecutar. No modifiques fallas ajenas al Dashboard; si algo no se puede verificar, déjalo indicado con claridad.
3. Si el entorno permite abrir la aplicación, verifica las pestañas en 320, 768 y 1440 px en claro y oscuro, el scroll horizontal de pestañas en móvil, la navegación por teclado/foco y que cambiar de pestaña no repita consultas. Si no es posible, deja constancia en el resumen.
4. Actualiza solo las secciones del Dashboard de la documentación:
   - `DOCS/MANUAL_USUARIO_SISTEMA.md` (2.5 y 6.5): explica las pestañas Resumen, Ventas, Compras, Inventario y Clientes, la visibilidad por permisos, el alcance de las alertas y los nombres/etiquetas nuevos del período ("7 días", "30 días", "90 días", "Este mes") y de los indicadores.
   - `DOCS/PORTAL_VISUAL_GUIDE.md` (Semántica del Dashboard): actualiza los nombres de KPIs, tablas y gráficos, menciona la organización en pestañas y el contador de alertas en Resumen.
   - No toques secciones no relacionadas ni `DOCS/DASHBOARD-PROPUESTA.md` salvo que sea imprescindible. Conserva los cambios existentes del árbol de trabajo.
5. No hagas commit ni stage.

## Verificación y cierre

- Resume el resultado de `npm run ci`, las comprobaciones realizadas, los archivos de documentación ajustados y cualquier limitación de verificación encontrada.
````
