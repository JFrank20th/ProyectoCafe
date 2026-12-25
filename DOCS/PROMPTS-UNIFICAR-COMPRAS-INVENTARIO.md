# Prompts de implementación — Unificar pestañas Compras e Inventario (Compras de café)

> **Estado:** prompts listos para ejecutar en sesiones separadas y en orden.
> Este documento no implementa cambios. Cada prompt es autónomo: incluye el
> contexto y las decisiones ya aprobadas. Ejecutar de 1 a 4 en orden.
>
> Trabajar siempre sobre la rama git actual (ya actualizada), sin crear ramas,
> sin hacer commit ni push. Dejar todos los cambios sin confirmar.

## Decisiones aprobadas (aplican a todos los prompts)

- Ruta y página: `Portal/src/app/compras/cafe/page.tsx` (misma ruta).
- Pestañas `Compras` e `Inventario` se fusionan en **una sola pestaña** llamada
  “Compras y materia prima”, con un selector de vista `Compras | Inventario`
  sobre **una única tabla, una única barra de filtros y un único diálogo de detalle**.
- La vista `Compras` conserva exactamente las columnas, filtros, ordenamiento y
  acciones actuales de la pestaña Compras. La vista `Inventario` conserva
  exactamente las columnas, filtros, ordenamiento y acciones actuales de la
  pestaña Inventario. La vista por defecto es `Compras` si el usuario tiene
  permiso; si solo tiene `Compras.Inventario:Ver`, la única vista es `Inventario`.
- Filtros: los comunes son uno solo (número, caficultor, tipo, variedad, fecha
  desde/hasta). “Estado de compra” (2 valores) y “Estado de inventario”
  (5 valores) son filtros **separados** y solo se muestran si el usuario tiene
  permiso para esa fuente. “Solo con disponible” se conserva con la misma
  tolerancia actual (`> 0.001 kg`) y se muestra si tiene permiso de inventario.
- Permisos actuales intactos: `Compras.Compras:Ver`, `Compras.Compras:Crear`,
  `Compras.Compras:Eliminar`, `Compras.Inventario:Ver`, `Compras.Secado:Crear`.
  Nunca llamar a un endpoint para el que el usuario no tiene permiso.
- Las pestañas Caficultores, Variedades y Tipos no cambian. El backend/API no
  cambia. No ampliar el alcance a otros módulos ni refactorizaciones ajenas.

---

## Prompt 1 — Capa de datos y lógica unificada (sin UI)

```text
Contexto: repositorio C:\ProyectoCafe, portal en `Portal/` (Next.js + TypeScript + MUI). En `Portal/src/app/compras/cafe/page.tsx` las pestañas Compras e Inventario listan compras de café desde dos endpoints: `GET /api/v1/compras/compras` (`CompraCafeResumen`, permiso `Compras.Compras:Ver`) y `GET /api/v1/compras/inventario` (`InventarioCompraCafeResumen`, permiso `Compras.Inventario:Ver`). Tipos y constantes están en `Portal/src/lib/compras/cafe.ts`; el cliente HTTP y la invalidación de caché en `Portal/src/lib/api/client.ts`. Se va a unificar ambas pestañas en una sola; esta tarea es SOLO la capa de datos/lógica, sin tocar componentes ni páginas.

Objetivo: crear la lógica pura y el hook de carga que combinan ambas fuentes por `compraCafeId` respetando permisos, listos para ser consumidos por la UI en tareas posteriores.

Instrucciones:
1. Crea `Portal/src/lib/compras/unificacion.ts` con:
   - Tipo `FilaCompraUnificada = { compraCafeId: number; compra: CompraCafeResumen | null; inventario: InventarioCompraCafeResumen | null }`.
   - `combinarFilas(compras, inventario)`: une por `compraCafeId`; una fuente puede venir vacía o faltar; conserva las filas de compras en su orden y agrega las exclusivas de inventario. No inventa datos faltantes.
   - Tipo `FiltrosCompraUnificados` con el mismo formato de estado que usa la página (strings: `numero`, `caficultorId` con `'all'` por defecto, `tipoCompraCafeId`, `variedadCafeId`, `estadoCompra` `'all'|'1'|'2'`, `estadoInventario` `'all'|'1'..'5'`, `fechaDesde`, `fechaHasta`, `soloDisponibles: boolean`) y `filtrosVacios()`.
   - `filtrarFilas(filas, filtros)`: replica la semántica actual de ambas pestañas. Número ignora `#` inicial y compara el número; caficultor/tipo/variedad comparan el id de la fuente disponible; fechas comparan `toDateOnly(fechaCompra)`; `estadoCompra` solo compara `fila.compra.estado`, `estadoInventario` solo `fila.inventario.estado`; `soloDisponibles` exige `inventario` con `pesoDisponibleKg > 0.001`; si una fila no tiene el dato requerido por un filtro activo, queda excluida.
2. Crea `Portal/src/hooks/useComprasCafeUnificadas.ts`: hook que recibe `{ canViewCompras, canViewInventario, refreshToken? }` y devuelve `{ filas, loading, errors: { compras, inventario }, reload }`. Solo llama al endpoint cuya vista está permitida; si ambas están permitidas, llama en paralelo y combina con `combinarFilas`; si una falla, conserva los datos de la otra y expone el error en su campo. `reload()` invalida la caché con `invalidateApiCache()` y recarga. Evita actualizar estado tras desmontar o con respuestas obsoletas (request id o limpieza equivalente). Sigue el estilo de `Portal/src/hooks/` y `apiFetch`.
3. Crea `Portal/src/tests/compras-unificacion.test.ts` con `node:test` y `node:assert/strict` (mismo estilo que `Portal/src/tests/compras-cafe.test.ts`): combinación con ambas fuentes, solo una fuente, filas exclusivas, cada filtro por separado, estados de compra e inventario independientes, filtro por fecha, `soloDisponibles` con tolerancia 0.001, y exclusión cuando falta el dato.
4. No modifiques `page.tsx`, componentes existentes, traducciones ni backend. No crees componentes de UI.

Verificación: desde `Portal/` ejecuta `npm test` y `npm run type-check`. Si algo del alcance es ambiguo, detente y pregunta antes de asumir. Trabaja sobre la rama actual; no hagas commit ni push.
```

---

## Prompt 2 — Diálogo de detalle unificado

```text
Contexto: repositorio C:\ProyectoCafe, portal en `Portal/` (Next.js + TypeScript + MUI). En `Portal/src/components/compras/` existen dos diálogos de detalle de una compra de café: `compra-cafe-detalle-dialog.tsx` (usa `GET /api/v1/compras/compras/{id}` → `CompraCafeDetalle`; permiso `Compras.Compras:Ver`; subpestañas Resumen con liquidación/incentivos/observación/eliminar, Inventario con saldos y movimientos, Secado, Trazabilidad con lotes consumidos y eventos) e `inventario-compra-detalle-dialog.tsx` (usa `GET /api/v1/compras/inventario/{id}` → `InventarioCompraCafeDetalle`; permiso `Compras.Inventario:Ver`; mismo orden de subpestañas pero Resumen solo general, Trazabilidad solo movimientos). Se está unificando el módulo a una sola pestaña; esta tarea crea el diálogo único. La capa de datos ya existe en `Portal/src/lib/compras/unificacion.ts` y el hook en `Portal/src/hooks/useComprasCafeUnificadas.ts` (no los modifiques).

Objetivo: crear UN diálogo de detalle que sirva para ambos orígenes de datos sin perder ninguna funcionalidad existente.

Instrucciones:
1. Crea `Portal/src/lib/compras/detalle-unificado.ts` con una función pura que normalice `CompraCafeDetalle | InventarioCompraCafeDetalle` a un modelo de vista tipado (detecta el origen por la forma del DTO) con secciones opcionales: datos generales, liquidación/incentivos (solo origen compras), inventario, secados, movimientos, consumos por lote y eventos (estos dos últimos vacíos si el origen es inventario), y datos de eliminación (solo origen compras). No alteres los DTO en `cafe.ts`.
2. Crea `Portal/src/components/compras/compra-cafe-detalle-unificado-dialog.tsx` (client component) con props: `open`, `compraCafeId: number | null`, `canViewCompras`, `canViewInventario`, `canRegisterSecado`, `canDeleteCompra`, `initialTab?: 'summary' | 'inventory' | 'drying' | 'traceability'` (por defecto `'summary'`), `onClose`, `onSecadoRegistered?`, `onDeleted?`. Al abrir con `initialTab` debe seleccionar esa subpestaña.
3. Carga de datos: si `canViewCompras`, usa `GET ${COMPRAS_CAFE_PATH}/{id}`; si no, y `canViewInventario`, usa `GET ${INVENTARIO_CAFE_PATH}/{id}`. Nunca llames a un endpoint sin permiso. Protege contra respuestas obsoletas como en el diálogo de inventario.
4. Conserva las 4 subpestañas en el mismo orden y con las mismas etiquetas/traducciones existentes (`detailTabSummary`, `detailTabInventory`, `detailTabDrying`, `detailTabTraceability`): Resumen (general; si hay origen compras: observación, liquidación con incentivos, total y tarjeta de eliminar compra con `EliminarCompraDialog` y bloqueo `puedeEliminarse`), Inventario (saldos y, si existen, movimientos —incluye columna observación cuando el origen compras la tenga—), Secado (`SecadoTab` + `SecadoDialog` con `canRegisterSecado`), Trazabilidad (si origen compras: lotes consumidos y eventos cronológicos; si origen inventario: solo movimientos, como hoy). Con origen inventario no muestres liquidación ni eliminar.
5. Tras registrar/actualizar secado: conserva el comportamiento actual (cerrar `SecadoDialog`, mensaje de éxito `dryingRegisteredSuccess`/`dryingUpdatedSuccess`, invocar `onSecadoRegistered`, recargar detalle contra el GET). Tras eliminar: cerrar, invocar `onDeleted`. Reutiliza `resolveInventoryError`, `useTableSort`, `format*` y claves i18n existentes; no agregues textos nuevos salvo que falten claves, en cuyo caso añádelas en los 4 idiomas (`Portal/messages/es.json`, `en.json`, `fr.json`, `pt.json`).
6. Crea `Portal/src/tests/compras-detalle-unificado.test.ts` para la función de normalización: ambos DTO, secciones presentes/ausentes, listas vacías para origen inventario, y que no se fabriquen datos de liquidación/eliminación con origen inventario.
7. No conectes aún el diálogo a `page.tsx` ni elimines los diálogos antiguos (se hará en tareas posteriores). No cambies backend ni otros módulos.

Verificación: desde `Portal/` ejecuta `npm test` y `npm run type-check`. Si algo es ambiguo, detente y pregunta. Trabaja sobre la rama actual; no hagas commit ni push.
```

---

## Prompt 3 — Página con una sola pestaña y selector de vista

```text
Contexto: repositorio C:\ProyectoCafe, portal en `Portal/` (Next.js + TypeScript + MUI). `Portal/src/app/compras/cafe/page.tsx` tiene hoy 5 pestañas: Compras, Inventario, Caficultores, Variedades y Tipos. Las dos primeras serán una sola pestaña “Compras y materia prima” con selector de vista `Compras | Inventario` sobre una misma tabla, filtros y diálogo. Ya existen (no los rehagas ni cambies su API salvo lo indicado): `Portal/src/lib/compras/unificacion.ts` (tipos, `combinarFilas`, `filtrarFilas`, `filtrosVacios`), `Portal/src/hooks/useComprasCafeUnificadas.ts` (devuelve `{ filas, loading, errors, reload }`) y `Portal/src/components/compras/compra-cafe-detalle-unificado-dialog.tsx` (props `open`, `compraCafeId`, `canViewCompras`, `canViewInventario`, `canRegisterSecado`, `canDeleteCompra`, `initialTab`, `onClose`, `onSecadoRegistered`, `onDeleted`). Revisa sus firmas reales antes de consumirlos.

Objetivo: integrar la pestaña única en `page.tsx` conservando todas las funcionalidades y permisos actuales.

Instrucciones:
1. Pestañas: elimina la pestaña `inventario`; deja `compras`, `caficultores`, `variedades`, `tipos` con el mismo orden y lógica de permisos. La pestaña `compras` se rotula con nueva clave i18n `tabComprasMateriaPrima` (“Compras y materia prima”) en los 4 archivos de `Portal/messages/` (`es`, `en`, `fr`, `pt`); no borres claves todavía.
2. Datos: carga con `useComprasCafeUnificadas` usando `canViewCompras` y `canViewInventario`; el botón “Actualizar” y las acciones que lo requieran usan `reload()` e invalidación de caché como hoy, mostrando `refreshSuccess`. Maneja carga y errores con los mensajes existentes (`errorLoadingCompras`, `errorLoadingInventory`, `resolveInventoryError`) sin ocultar datos de la fuente que sí respondió.
3. Vista: estado local `vista: 'compras' | 'inventario'`; por defecto `compras` si `canViewCompras`, si no `inventario`. Si solo hay una vista permitida, no muestres el selector. El selector se rotula con claves existentes `tabCompras`/`tabInventario` y no debe perder filtros al cambiar de vista.
4. Filtros en una sola tarjeta: número, caficultor, tipo, variedad, fecha desde/hasta (comunes); “Estado de compra” solo con los 2 valores actuales si `canViewCompras`; “Estado de inventario” solo con los 5 valores actuales si `canViewInventario`; botón “Solo con disponible” si `canViewInventario`; “Limpiar filtros” único. Opciones de caficultor/tipo/variedad derivadas de las filas cargadas (de la fuente disponible). Aplica `filtrarFilas` antes de `useTableSort` (puedes conservar `useTableSort` configurado por vista).
5. Tabla única: en vista `compras` muestra exactamente las columnas actuales de Compras (#, fecha, caficultor+identificación, tipo+código, variedad+código, peso inicial, peso final, valor base, incentivos, total, estado de compra, acción) con sus mismas claves, orden y ancho mínimo 1440. En vista `inventario` muestra exactamente las actuales de Inventario (#, fecha, caficultor+identificación, tipo, variedad, comprado, secado+pendiente, consumido, ajustado, disponible, estado de inventario, acción) con ancho mínimo 1500. Una sola acción por fila “Ver detalle” (clave `viewDetail`) que abre el diálogo unificado; desde vista inventario abre con `initialTab="inventory"`, desde compras con `initialTab="summary"`. Conserva resaltado de fila seleccionada, contador y mensajes de vacío/error existentes según la vista.
6. Cabecera: “Nueva compra” visible si `canRegisterCompra && canViewCompras` en cualquier vista (no solo en compras), con el mismo `CompraCafeFormDialog`; al crear, cambia la vista a `compras`, conserva el comportamiento actual de alerta/resumen y recarga. “Actualizar” disponible como hoy.
7. Usa `CompraCafeDetalleUnificadoDialog` en lugar de `CompraCafeDetalleDialog` e `InventarioMateriaPrimaPanel`/`InventarioCompraDetalleDialog`. Al registrarse secado: mismo mensaje `dryingRegisteredSuccess`/`dryingUpdatedSuccess`, recargar lista sin salir de la vista actual. Al eliminar: mismo mensaje `compraDeleted`, cerrar detalle, limpiar selección y recargar. Mantén intactos los catálogos (`CaficultoresPanel`, `CompraCatalogoPanel`), sus permisos y `refreshToken`.
8. No elimines aún archivos de componentes antiguos ni claves i18n; no añadas filtros, columnas, vistas, persistencia ni backend nuevos.

Verificación: desde `Portal/` ejecuta `npm test`, `npm run type-check` y `npm run lint`. Si algo es ambiguo, detente y pregunta. Trabaja sobre la rama actual; no hagas commit ni push.
```

---

## Prompt 4 — Limpieza y verificación integral

```text
Contexto: repositorio C:\ProyectoCafe, portal en `Portal/`. Las tareas previas ya unificaron Compras e Inventario en una sola pestaña en `Portal/src/app/compras/cafe/page.tsx`, usando `useComprasCafeUnificadas`, `Portal/src/lib/compras/unificacion.ts`, `Portal/src/lib/compras/detalle-unificado.ts` y `Portal/src/components/compras/compra-cafe-detalle-unificado-dialog.tsx`. Esta tarea solo limpia lo obsoleto y verifica todo; no agrega funcionalidad.

Objetivo: eliminar código/traducciones huérfanas de la UI anterior y dejar el módulo verificado.

Instrucciones:
1. Comprueba con búsquedas en `Portal/src` que estos archivos ya no se importan en ningún sitio y, solo si es así, elimínalos: `Portal/src/components/compras/inventario-materia-prima-panel.tsx`, `Portal/src/components/compras/inventario-compra-detalle-dialog.tsx`, `Portal/src/components/compras/compra-cafe-detalle-dialog.tsx`. Si alguno sigue en uso, no lo borres e informa por qué.
2. Revisa las claves de `compras` en `Portal/messages/es.json`, `en.json`, `fr.json` y `pt.json`: elimina únicamente las que hayan quedado sin referencias tras la unificación (verifica referencias en `Portal/src` y pruebas) y mantén la paridad exacta de claves entre los 4 idiomas. Conserva las claves que sigan usándose y las nuevas de la pestaña única.
3. Revisa que `Portal/src/tests/` no referencie archivos o textos eliminados y ajusta solo lo imprescindible; no debilites pruebas existentes de permisos, cálculos, i18n ni navegación.
4. No modifiques backend, otros módulos ni documentación no relacionada.

Verificación: desde `Portal/` ejecuta `npm run ci` (lint, type-check, tests y build). Corrige solo errores causados por estos cambios; si falla algo ajeno, repórtalo sin tocarlo. Informa al final archivos eliminados, claves retiradas y resultado de la verificación. Trabaja sobre la rama actual; no hagas commit ni push.
```
