# Cierre — Costos y rentabilidad por lote

> **Fecha:** 2 de diciembre de 2026
> **Rama:** `Development`
> **Base de partida:** `1986a7c`
> **Alcance validado:** Prompts 1 a 8 de
> [`PROMPTS-COSTOS-RENTABILIDAD-LOTES.md`](PROMPTS-COSTOS-RENTABILIDAD-LOTES.md),
> conforme a [`COSTOS-RENTABILIDAD-PROPUESTA.md`](COSTOS-RENTABILIDAD-PROPUESTA.md)
> secciones 10, 11 y 12.
> **Moneda:** COP, sin IVA ni retenciones.

## 1. Resultado ejecutivo

La iniciativa quedó implementada y validada de extremo a extremo:

- Backend compila en `Release` con `-warnaserror` y **0 advertencias / 0 errores**.
- **417 pruebas backend** aprobadas, 0 fallidas, 0 omitidas.
- Portal: `npm ci`, lint, type-check, **266 pruebas** y build de producción correctos.
- Script idempotente regenerado y aplicado **dos veces** sobre una base limpia de
  LocalDB; la segunda ejecución no falló ni duplicó filas.
- Migraciones de costos **sin backfill**: no actualizan lotes, ventas ni detalles
  históricos; solo crean tablas/columnas y siembran catálogo y parámetros.
- Conciliación SQL ejecutada sobre la base migrada: **0 anomalías** en los 15
  controles de duplicados, huérfanos, ventas sin costo y backfill.
- Smoke funcional completo por HTTP aprobado: compras A/B y secado, lote de
  60 kg A + 20 kg B con tres presentaciones, materia prima y estimados, reales,
  venta con vendedor 5 %, comisión, utilidad, margen, cancelación con reversa,
  dashboard, alertas y simulador.
- Se encontraron y corrigieron **dos defectos** de cálculo; ambos quedaron con
  pruebas de regresión.

## 2. Comandos y resultados

### 2.1 Backend

```powershell
Set-Location C:\ProyectoCafe\server\api
dotnet build ProyectoCafe.sln --configuration Release -warnaserror
dotnet test  ProyectoCafe.sln --configuration Release
```

| Comando | Resultado |
| --- | --- |
| `dotnet build ... -warnaserror` | Compilación correcta: 0 advertencias, 0 errores |
| `dotnet test ...` | 417 correctas, 0 con error, 0 omitidas (2 m 20 s) |

Pruebas nuevas de cierre:

- `CierreCostosSmokeTests`: flujo HTTP completo de la sección 6 del prompt 9.
- `CosteoDistribucionTests.EstimadoPorPresentacion_SeReemplazaPorRealAunqueElRealTengaTipo`:
  regresión del segundo defecto corregido.

### 2.2 Portal

```powershell
Set-Location C:\ProyectoCafe\Portal
npm ci
npm run lint
npm run type-check
npm test
npm run build
```

| Comando | Resultado |
| --- | --- |
| `npm ci` | 500 paquetes instalados; audita 19 vulnerabilidades preexistentes del árbol de dependencias |
| `npm run lint` | Sin advertencias ni errores de ESLint (`next lint` muestra aviso de deprecación de Next 16) |
| `npm run type-check` | Sin errores de TypeScript |
| `npm test` | 266 pruebas aprobadas, 0 fallidas |
| `npm run build` | Build de producción correcto; rutas `/costos` y `/costos/lotes/[id]` generadas |

## 3. Migración idempotente

### 3.1 Script regenerado

```powershell
Set-Location C:\ProyectoCafe\server\api
dotnet ef migrations script --idempotent `
  --project ProyectoCafe.Infrastructure `
  --startup-project ProyectoCafe.API `
  --output ..\..\tools\sqlserver-migrate-current.sql
```

Migraciones de la iniciativa incluidas en el script:

| Migración | Contenido |
| --- | --- |
| `20261202025624_AddCostosCatalogos` | Esquema `Costos`, conceptos, tarifas, parámetros y siembra de `MATERIA_PRIMA` + fila única de parámetros |
| `20261202031812_AddCostosLote` | Ledger `Costos.CostosLote`, FKs, checks e índices únicos filtrados |
| `20261202041126_AddVentasVendedoresComisionesYSnapshotCosto` | Vendedores, reglas, comisiones y columnas nullable de snapshot de costo en `VentaDetalles` |

El script final tiene **121.573 bytes** y **658 líneas nuevas** frente a la versión
anterior del repositorio.

### 3.2 Aplicación doble en base de prueba

```powershell
$env:Database__ConnectionString = "Server=(localdb)\MSSQLLocalDB;Database=ProyectoCafe.CostosCierre;Trusted_Connection=True;TrustServerCertificate=True"
pwsh -File .\scripts\db-migrate.ps1 -CreateDatabaseIfMissing
pwsh -File .\scripts\db-migrate.ps1
```

| Ejecución | Código de salida | Resultado |
| --- | --- | --- |
| Primera | 0 | Esquema aplicado correctamente |
| Segunda | 0 | Sin cambios; no falló |

Estado final de la base de prueba:

| Verificación | Valor |
| --- | --- |
| Filas en `dbo.__EFMigrationsHistory` | 25 |
| Conceptos de costo | 1 (`MATERIA_PRIMA`) |
| Filas en `Costos.ParametrosCosteo` | 1 |
| Tablas del esquema `Costos` | 4 |
| Filas en `Costos.CostosLote` | 0 (sin backfill) |

### 3.3 Idempotencia y concurrencia

La suite incluye `CostoLoteConcurrenciaSqlTests`, que verifica sobre SQL Server
que dos solicitudes del mismo estimado por lote/concepto/SKU solo confirman una y
la otra choca con el índice único filtrado. También se validaron las restricciones
de materia prima por movimiento y comisión única por venta.

## 4. Histórico protegido (sin backfill)

Evidencia:

1. **Migraciones:** las tres migraciones nuevas no ejecutan `UPDATE` sobre
   `Inventario.LotesCafeTerminado`, `Ventas.Ventas` ni `Ventas.VentaDetalles`, ni
   insertan filas en `Costos.CostosLote` a partir de datos existentes. Solo crean
   estructuras y siembran catálogo/parámetros.
2. **Generador de costos:** `CostoLoteService.GenerarCostosInicialesAsync` retorna
   sin crear filas cuando `FechaProduccion < FechaInicioCosteo`. Prueba:
   `LoteCafeCostosTests.RegularizacionDeLoteAnteriorAFechaInicio_NoGeneraCostos`.
3. **Ventas históricas:** las columnas `LoteCafeId` y de costo son nullable y las
   ventas anteriores conservan `null` y `TipoCosteoAplicado = SinCosto` cuando
   corresponde. Prueba: `VentasCostoSnapshotTests.VentaHistorica_MantieneLoteYCostoNulos`.
4. **Reportes:** las consultas de rentabilidad filtran por
   `FechaProduccion >= FechaInicioCosteo`; los históricos se excluyen de márgenes y
   la cobertura se calcula sobre las líneas del período costeable. Pruebas:
   `RentabilidadResumenTests.Resumen_ExcluyeLotesAnterioresAFechaInicioCosteoEInformaCobertura`
   y `RentabilidadLoteTests.LoteHistorico_NoCalculaMargenes`.
5. **Conciliación:** las consultas 7.1 y 7.2 de
   [`CONCILIACION-COSTOS.sql`](CONCILIACION-COSTOS.sql) devuelven únicamente lotes
   históricos con costos o ventas históricas con lote/costo (posible backfill).

## 5. Conciliación SQL

Archivo: [`DOCS/CONCILIACION-COSTOS.sql`](CONCILIACION-COSTOS.sql).

Controles incluidos, todos de solo lectura y con criterio “devuelve solo anomalías”:

1. Materia prima sin movimiento, movimiento duplicado o movimiento de otro
   lote/tipo.
2. Estimados duplicados por lote/concepto/SKU.
3. Comisiones duplicadas, faltantes o inconsistentes con el estado de la venta.
4. Ventas con costo nulo en lotes costeables.
5. Suma de asignaciones vs costo total por lote:
   - el total congelado de la línea debe ser costo unitario × paquetes;
   - el costo vendido no puede superar el costo de producción del lote.
6. Costos huérfanos, de lotes eliminados o con FKs rotas.
7. Histórico protegido: lotes históricos con costos, ventas históricas con lote o
   costo, y cobertura informativa de lotes/líneas.

Resultado sobre `ProyectoCafe.CostosCierre`:

| Resultado | Consulta | Filas |
| --- | --- | --- |
| 1 | Materia prima sin movimiento | 0 |
| 2 | Materia prima duplicada por movimiento | 0 |
| 3 | Materia prima con movimiento inválido | 0 |
| 4 | Estimados duplicados | 0 |
| 5 | Comisiones duplicadas | 0 |
| 6 | Venta con vendedor sin comisión | 0 |
| 7 | Comisión anulada de venta vigente | 0 |
| 8 | Comisión vigente de venta cancelada/anulada | 0 |
| 9 | Venta sin costo en lote costeable | 0 |
| 10 | Total de línea distinto de unitario × paquetes | 0 |
| 11 | Costo vendido mayor que costo del lote | 0 |
| 12 | Costos huérfanos o de lote eliminado | 0 |
| 13 | Materia prima de lote eliminado | 0 |
| 14 | Lote histórico con costos | 0 |
| 15 | Venta histórica con lote/costo | 0 |
| 16 | Cobertura de lotes (informativa) | 1 fila agregada |
| 17 | Cobertura de líneas (informativa) | 1 fila agregada |

La base de prueba está vacía de datos operativos; por eso los controles devuelven
0 anomalías. **La ejecución sobre una copia de la base real es un paso obligatorio
del despliegue** (ver sección 9).

## 6. Smoke funcional completo

Prueba: `CierreCostosSmokeTests.FlujoCompleto_CompraSecadoLoteCostosVentaCancelacionReportes`.
Se ejecutó por HTTP contra la API de pruebas, sin datos ficticios: cada entidad se
creó por sus endpoints.

| Paso | Resultado verificado |
| --- | --- |
| Catálogos | Caficultor, variedad, tipo de compra con secado, tres presentaciones, tipo de café y tipo de tueste creados |
| Compra A | 500 kg, precio de carga 500.000, total 2.000.000; secado final 400 kg |
| Compra B | 300 kg, precio de carga 750.000, total 1.800.000; secado final 250 kg |
| Lote | 60 kg A + 20 kg B; 123 × 250 g, 71 × 454 g y 2 × 2.500 g; 80 kg MP, 67,984 kg producidos, rendimiento 84,98 % |
| Materia prima | 2 filas automáticas por movimiento, total 444.000, sin duplicados |
| Estimados | Plantilla y tarifas vigentes; total estimado inicial 812.809,20 (incluye MP real) |
| Reales | Trilla, tostión, transporte, selección, empaque y etiqueta; costo total 826.406 |
| Comparación | Tostión: real 101.976 vs estimado 88.379,20; diferencia 13.596,80 y variación 15,3846 % |
| Costo unitario | 3.147,53 / 5.433,92 / 26.725,35; suma de presentaciones = 826.406 |
| Venta | 80 × 250 g, 40 × 454 g y 1 × 2.500 g; total 1.425.000 |
| Comisión | Vendedor con regla 5 %; comisión 71.250, base 1.425.000, estado Pendiente |
| Utilidad | Costo vendido 495.885,04; utilidad bruta 929.114,96; utilidad neta 857.864,96; margen neto 60,2010 % |
| Cancelación | Segunda venta de 2 paquetes: stock 43 → 41 → 43; comisión Anulada con motivo |
| Reportes | Hoja del lote, resumen y cobertura 100 %; la venta cancelada no aparece en rentabilidad |
| Dashboard | `GET /api/v1/dashboard/ventas?periodo=30d` responde 200 |
| Alertas | Alerta `VariacionEstimadoReal` del lote por la tostión (supera el umbral de 10 %) |
| Simulador | +10 % precio: ingresos simulados 1.567.500 y utilidad neta mayor; no escribe datos y el costo del lote sigue en 826.406 |

Nota de precisión: el ejemplo de la propuesta muestra costo vendido 495.884,55 porque
usa el costo unitario ya redondeado a 2 decimales. La implementación congela el
unitario a 6 decimales y redondea el total de la línea a 2, por lo que el resultado
end-to-end es 495.885,04 (diferencia de 0,49). El margen neto coincide en 60,20 %
al mostrarse con 2 decimales. No se cambió la regla de precisión.

## 7. Defectos encontrados y corregidos

### 7.1 Total estimado no comparable con el real

- **Síntoma:** `CostoTotalEstimado` sumaba solo filas `Estimado`; la materia prima
  (siempre real) y los costos reales sin estimado quedaban fuera. La diferencia
  estimado/real del lote comparaba bases distintas.
- **Corrección:** la base estimada usa el estimado cuando existe y, si el concepto
  no tiene estimado, usa el vigente (real). Archivo:
  `CostoLoteCalculadora.cs`.
- **Regresión:** aserciones en `CosteoDistribucionTests.HojaCosteo_EjemploSeccion6...`
  y en el smoke.

### 7.2 Doble conteo de estimado y real directo con tipo de café

- **Síntoma:** empaque/etiqueta generan un estimado por presentación con
  `TipoCafeId = null`. Si el usuario registraba el real del mismo concepto y
  presentación con un tipo de café concreto, el estimado y el real se sumaban
  (ejemplo reproducido: 11.000 en lugar de 5.000).
- **Corrección:** al calcular la hoja, un real directo del concepto/presentación
  reemplaza al estimado de esa presentación; no se suman. Archivo:
  `CostoLoteCalculadora.cs`.
- **Regresión:**
  `CosteoDistribucionTests.EstimadoPorPresentacion_SeReemplazaPorRealAunqueElRealTengaTipo`.
- **Consecuencia operativa:** si un concepto directo se registra por tipo, se
  recomienda registrar el real de todos los tipos de esa presentación o registrarlo
  sin tipo; el estimado de la presentación se reemplaza por los reales.

## 8. Riesgos residuales

| Riesgo | Estado / mitigación |
| --- | --- |
| El smoke usa la base en memoria del factory de pruebas | La idempotencia y las restricciones únicas se probaron aparte sobre LocalDB. El smoke HTTP valida contratos, permisos y reglas de aplicación |
| La conciliación se ejecutó sobre una base de prueba vacía | Ejecutarla sobre una copia restaurada de la base real antes de producción y después del despliegue |
| Diferencias de centavos frente al ejemplo de la propuesta | Es redondeo documentado: unitario a 6 decimales y moneda a 2; no afecta márgenes a 2 decimales |
| Costo directo real registrado solo para un tipo de café | El real reemplaza el estimado de la presentación; completar los reales de los demás tipos o registrar sin tipo |
| Ajustes posteriores a la venta | Se reflejan en inventario y conciliación, no en snapshots históricos de venta; es el comportamiento diseñado |
| Dependencias del Portal | `npm ci` reporta 19 vulnerabilidades preexistentes; no se modificaron dependencias en esta iniciativa |
| Herramienta EF 9.0.15 vs runtime 10.0.15 | Aviso informativo del CLI; el script se generó y aplicó correctamente |
| `next lint` deprecado | Aviso de Next 15; no afecta el resultado del lint actual |

No quedan pendientes funcionales de los Prompts 1 a 8. Los pendientes de despliegue
están en la sección 9.

## 9. Plan de rollback

### 9.1 Antes de migrar

1. Congelar escrituras o poner la API en modo mantenimiento.
2. Tomar un **backup completo verificado** de la base:

```sql
BACKUP DATABASE [proyectcoffee.dev]
TO DISK = N'C:\backups\proyectcoffee-dev-20261202.bak'
WITH COPY_ONLY, COMPRESSION, CHECKSUM, STATS = 10;
RESTORE VERIFYONLY FROM DISK = N'C:\backups\proyectcoffee-dev-20261202.bak'
WITH CHECKSUM;
```

3. Restaurar el backup en una base de ensayo y ejecutar allí el script idempotente,
   la conciliación y el smoke. No usar la base real para el ensayo.

### 9.2 Despliegue

1. Aplicar `tools/sqlserver-migrate-current.sql` con
   `scripts/db-migrate.ps1` (o `sqlcmd -b -i` para Entra ID). Verificar código 0.
2. Ejecutar `DOCS/CONCILIACION-COSTOS.sql` en la base migrada. Los controles 1–15
   deben devolver 0 filas.
3. Desplegar la API y el Portal nuevos.
4. Ejecutar el smoke de la sección 6 y validar login, venta, hoja de costos,
   comisiones y reportes.

### 9.3 Si falla la validación

- **Rollback de datos (recomendado):** detener el tráfico, restaurar el backup
  completo y volver a desplegar las imágenes anteriores. Es la única forma de
  recuperar exactamente el estado previo, incluidos pagos, ventas y comisiones
  creados durante la ventana.
- **Rollback de aplicación sin restaurar datos:** como las migraciones son
  aditivas y las columnas nuevas son nullable, una versión anterior de la API puede
  ignorar las tablas/columnas de costos. Sirve para una contingencia inmediata, pero
  no elimina los datos nuevos.
- **`Down` de EF:** solo en una copia de ensayo. En producción **no** se ejecuta
  `dotnet ef database update` hacia atrás porque eliminaría `Costos.CostosLote`,
  vendedores, reglas, comisiones y snapshots de venta sin respaldo transaccional.

```powershell
# Ensayo únicamente: volver a la migración anterior
dotnet ef database update 20261201195626_SecadoUnicoEditable `
  --project ProyectoCafe.Infrastructure `
  --startup-project ProyectoCafe.API
```

Después de restaurar el backup, validar `GET /health` y `GET /health/ready`, el
login y una consulta de solo lectura de Ventas e Inventario.

## 10. Pendientes de despliegue

1. Ejecutar la migración y la conciliación sobre una **copia de la base real**.
2. Programar la ventana, el backup y la verificación de restauración.
3. Ejecutar el smoke manual en el Portal desplegado (login, permisos, responsive
   320/768/1440) y confirmar que las pestañas de Costos solo aparecen con permiso.
4. Definir la fecha de inicio del costeo definitiva para producción antes de crear
   los primeros lotes costeables.
5. Configurar conceptos, tarifas, vendedores y reglas reales; la plantilla crea los
   conceptos, pero las tarifas y reglas son datos de operación.
