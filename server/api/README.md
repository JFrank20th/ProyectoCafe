# ProyectoCafe Backend (server/api)

Estructura por capas inspirada en Next-RPS. Cada capa solo depende de las capas
interiores y la persistencia queda aislada en Infrastructure.

Requiere .NET SDK 10; todos los proyectos apuntan a `net10.0`.

- `ProyectoCafe.Domain` — Entidades y estados del dominio. No depende de ningún
  otro proyecto.
- `ProyectoCafe.Application` — DTOs, casos de uso y puertos de salida. Contiene
  `AuthenticationService`, `AdministrationService`, `CatalogoCafeService`,
  `LoteCafeService`, `PrecioVentaService`, `ClienteService`, `VentaService`,
  `PagoVentaService`, `CaficultorService`, `CompraCafeCatalogoService`,
  `CompraCafeService` e `InventarioCompraCafeService`, además de las interfaces
  `IUsuarioRepository`,
  `IRolRepository`, `IUnitOfWork`, `IPermissionCatalog`, `ILoginRateLimiter`,
  `ISecurityBootstrapStore` y los repositorios de inventario, ventas y compras
  de café. `CompraCafeCatalogoService` administra los tipos de compra (porcentaje
  sobre el precio de la carga y bandera de secado) y las variedades; el precio de
  la carga llega en `CreateCompraCafeRequest` junto con el incentivo opcional y se
  guarda con la variedad y sus snapshots en cada compra. `CatalogoCafeService`
  conserva solo presentaciones, tipos de café y tipos de tueste. No referencia
  EF Core ni ASP.NET Core.
- `ProyectoCafe.Infrastructure` — Implementación de persistencia: `DbContext`,
  configuraciones de EF Core, migraciones y repositorios. Depende de Application
  y Domain. Incluye los repositorios de compras de café
  `CaficultorRepository`, `TipoCompraCafeRepository`,
  `VariedadCafeRepository`, `CompraCafeRepository` e
  `InventarioCompraCafeRepository`. `VariedadCafe` se
  mapea a `Compras.VariedadesCafe`
  (se movió desde `Inventario`) y `TiposCompraCafe` es el único catálogo de
  proceso/tipo de compra.
- `ProyectoCafe.API` — Minimal APIs, composición de dependencias, autenticación
  JWT por cookie, CSRF, CORS y el catálogo de permisos construido a partir de
  los endpoints. Expone autenticación, administración, inventario, ventas y
  compras de café bajo `/api/v1`. Depende de Application (casos de uso) e
  Infrastructure (solo para registrar implementaciones).

## Reglas de dependencias

```text
API ──────────────► Application ──────────────► Domain
 │                        ▲
 └──────────────► Infrastructure ─────────────┘
```

- Los endpoints **no** acceden a `ProyectoCafeDbContext`; invocan servicios de
  Application y traducen sus resultados a respuestas HTTP.
- La lógica de negocio (validaciones, reglas de login, asignación de roles y
  permisos) vive en `ProyectoCafe.Application/Services`.
- Los DTOs de entrada y salida viven en `ProyectoCafe.Application/DTOs`.
- Las consultas y escrituras EF Core viven en
  `ProyectoCafe.Infrastructure/Repositories`.
- `DbContext`, migraciones y configuración de tablas permanecen en
  `ProyectoCafe.Infrastructure`.
- La API conserva únicamente detalles de transporte y seguridad perimetral
  (JWT, cookies HttpOnly, CSRF, CORS, autorización por políticas y catálogo de
  permisos de los endpoints).

## Catálogos de Compras de café

Los catálogos de proceso/tipo y variedad se exponen en Compras:

- `GET/POST/PUT/DELETE /api/v1/compras/tipos-compra` — catálogo único de
  `TipoCompraCafe` (código, nombre, `RequiereSecado` y porcentaje sobre el precio
  de la carga).
- `GET/POST/PUT/DELETE /api/v1/compras/variedades` — catálogo de
  `VariedadCafe` (`Compras.VariedadesCafe`).
- `GET/POST/PUT/DELETE /api/v1/compras/caficultores`.

No existe el catálogo de incentivos: no hay `/api/v1/compras/incentivos`, tabla
`Compras.IncentivosCompraCafe` ni permiso `Compras.Incentivos`. El incentivo se
captura manualmente en cada compra, es opcional y admite como máximo uno, con
modalidad fija por kg o porcentaje sobre el valor base.

Ya no existen `/api/v1/inventario/variedades` ni
`/api/v1/inventario/tipos-proceso`. Los permisos son `Compras.Tipos` y
`Compras.Variedades`; la migración
`UnificarCatalogoProcesosYVariedades` mueve las filas equivalentes de
`Seguridad.RolesPermisos`.

`CreateCompraCafeRequest` exige `VariedadCafeId` activo. La compra guarda
`VariedadCodigoAplicado` y `VariedadNombreAplicado` además del id. Los lotes de
café tostado usan `TipoCompraCafeId`; los lotes históricos se backfillearon por
código/nombre desde el catálogo anterior.

La tabla temporal `Compras.TiposProcesoCafeLegacy` se retiró en la Fase 7 con la
migración `EliminarTiposProcesoCafeLegacy`, después de validar que todos sus
tipos tenían equivalente en `Compras.TiposCompraCafe`. El esquema vigente tiene 41 migraciones; la de edición de consumos es
`20261225235450_AgregarEdicionConsumoLote` y el cierre funcional está en
`DOCS/CIERRE-EDICION-MATERIA-PRIMA.md`. Ver también
`DOCS/CIERRE-FASE-7-LIMPIEZA-LEGADO.md`.

## Inventario de materia prima y secado único editable

Cada compra tiene una fila en `Compras.InventarioCompraCafe` y su historial en
`Compras.MovimientosInventarioCompraCafe`:

- `EntradaCompra`: compras sin secado requerido, por el peso inicial.
- `EntradaSecado`: el único secado de la compra, por los kilogramos secados.
- `AjustePositivo` y `AjusteNegativo`: ajustes auditados con motivo.
- `ConsumoLote`: consumo de un lote tostado, registrado en la misma transacción
  que crea el lote.
- `ReversaConsumo`: devolución de saldo cuando se elimina un lote elegible.

Endpoints:

- `GET /api/v1/compras/inventario` (`Compras.Inventario:Ver`).
- `GET /api/v1/compras/inventario/{compraCafeId}` (`Compras.Inventario:Ver`).
- `GET /api/v1/compras/inventario/{compraCafeId}/movimientos`
  (`Compras.Inventario:Ver`).
- `PUT /api/v1/compras/compras/{id}` (`Compras.Compras:Editar`): actualiza una
  compra sin lote de café tostado vigente (los lotes `Eliminado` no bloquean),
  recalcula la liquidación con el tipo y el precio vigentes, actualiza los
  snapshots, ajusta el inventario y el ledger por la diferencia de peso y
  registra el evento `Edicion`. Se bloquea si el cambio de tipo modifica
  `RequiereSecado` y ya existe un secado registrado. Los snapshots de costos
  históricos no se modifican.
- `POST /api/v1/compras/inventario/{compraCafeId}/ajustes`
  (`Compras.Compras:Editar`): recibe `pesoDisponibleObjetivoKg` y una
  `observacion` obligatoria (máximo 250 caracteres). En una transacción con
  bloqueo de la compra revalida que no exista un lote de café tostado vigente,
  calcula la diferencia frente al saldo actual, ignora diferencias dentro de la
  tolerancia de `0.001 kg` y registra un movimiento `AjustePositivo` o
  `AjusteNegativo` con peso absoluto, fecha, usuario, referencia y observación.
  Actualiza `PesoDisponibleKg` y `ActualizadoEn` sin modificar
  `PesoConsumidoKg`, y devuelve el detalle actualizado de la compra. Un ajuste
  con lote vigente se rechaza; los lotes con `Estado = Eliminado` no bloquean.
  Las operaciones de alta y regularización de lotes bloquean las compras
  consumidas en orden ascendente para serializarse con edición, ajuste y
  eliminación de compras.
- `POST /api/v1/compras/compras/{id}/secado` (`Compras.Secado:Crear`) crea el
  único registro de secado y admite guardados parciales con `completo=false`.
- `PUT /api/v1/compras/compras/{id}/secado` (`Compras.Secado:Crear`) actualiza
  fecha de recolección, kilogramos secados y observación. Al enviar
  `completo=true` registra la fecha de pesaje actual, marca el secado y la compra
  como `SecadoCompletado` y bloquea cambios posteriores.

Reglas principales:

- Solo existe un secado por compra (`UQ_Compras_SecadosCompraCafe_CompraCafeId`).
- `pesoFinalKg` debe ser mayor que cero, tener máximo 3 decimales y no superar
  `PesoInicialKg`; la reducción se calcula contra el peso inicial.
- Cada cambio de `pesoFinalKg` ajusta el saldo disponible por la diferencia y
  actualiza el mismo movimiento `EntradaSecado`.
- El saldo y el ledger se actualizan en la misma transacción y con
  `RowVersion`.
- La eliminación física de una compra solo procede sin lote vigente ni costos
  históricos; por sí sola, el borrado elimina en cascada inventario, secado,
  incentivos, movimientos y eventos, incluidos los movimientos asociados a
  lotes eliminados. Si existen costos históricos devuelve un error de
  validación indicando el bloqueo. Las referencias `Restrict` y los snapshots
  de costos históricos se conservan.
- La edición de una compra solo se bloquea por un lote vigente o por un cambio
  de tipo que modifique `RequiereSecado` cuando ya existe un secado registrado;
  los lotes `Eliminado` no bloquean la edición, el ajuste ni la eliminación
  (esta última sigue sujeta a costos históricos).
- El Dashboard considera pendientes las compras que requieren secado y aún no
  tienen `completo=true`, con `PesoInicialKg - PesoFinalKg`.

La migración `AgregarInventarioMateriaPrimaYSecadoPorEtapas` backfillea el
inventario histórico y su conciliación está documentada en
`DOCS/MIGRACION-INVENTARIO-MATERIA-PRIMA.md`. La migración
`SecadoUnicoEditable` consolida las etapas históricas en un único registro por
compra y consolida el movimiento `EntradaSecado`.

## Trazabilidad de lotes de café tostado

El alta de lote es transaccional y recibe `consumos` e `ingresos`:

- `POST /api/v1/inventario/lotes` (`Inventario.Lotes:Crear`) valida el lote,
  el tueste, la observación, al menos un consumo y al menos un ingreso; descuenta
  el saldo de cada compra y registra `ConsumoLote` en la misma transacción.
- `GET /api/v1/inventario/lotes/{id}` (`Inventario.Lotes:Ver`) devuelve
  `EsMezcla`, `PesoMateriaPrimaKg`, `PesoProducidoKg`,
  `RendimientoPorcentaje`, `TrazabilidadCompleta`, `PuedeEliminarse`, las listas
  de variedades/tipos y los consumos.
- `POST /api/v1/inventario/lotes/{id}/regularizar-trazabilidad`
  (`Inventario.Lotes:Editar` + `Compras.Compras:Ver` +
  `Compras.Inventario:Crear`) regulariza un lote histórico con consumos y saldo
  actual.
- `PUT /api/v1/inventario/lotes/{id}/consumos` (`Inventario.Lotes:Editar` +
  `Compras.Compras:Ver` + `Compras.Inventario:Crear`, los tres permisos
  obligatorios) edita de forma auditada los consumos de materia prima de un
  lote existente. Reemplaza los consumos vigentes por los nuevos, ajusta el
  inventario por diferencias, conserva el historial en el ledger y resincroniza
  el costo automático de materia prima en la misma transacción.
- `DELETE /api/v1/inventario/lotes/{id}` (`Inventario.Lotes:Eliminar`) elimina
  lógicamente un lote sin ventas activas ni movimientos bloqueantes, registra
  `ReversaConsumo` por cada consumo vigente y devuelve el saldo. Se consideran
  ventas activas únicamente las ventas con `Estado = Registrada`; las ventas
  `Cancelada` y `Anulada` no bloquean la eliminación. Solo son movimientos
  bloqueantes los orígenes `Ajuste` y `Otro`; `ProduccionInicial`, `Venta`,
  `CancelacionVenta` y `AnulacionVenta` se conservan como historial.

Reglas principales:

- Cada consumo exige una compra existente, con saldo y sin repetir en la misma
  solicitud; el peso debe ser positivo y no superar el disponible.
- `PesoMateriaPrimaKg` es la suma de consumos; `PesoProducidoKg` es la suma de
  los ingresos iniciales; `RendimientoPorcentaje` es su cociente por 100.
- `EsMezcla` es verdadero si hay más de una variedad o más de un tipo/proceso.
  En mezcla, el lote no guarda una variedad/tipo único y muestra las listas.
- Un lote sin `PesoMateriaPrimaKg` ni consumos tiene `TrazabilidadCompleta =
  false`: no admite movimientos ni ventas nuevas hasta regularizarse.
- La regularización descuenta saldo actual y deja auditoría en el lote y en el
  ledger; si no alcanza el saldo, falla y el lote sigue bloqueado.
- La eliminación conserva existencias, movimientos, consumos y reversas; el lote
  queda `Estado = Eliminado` y deja de mostrarse.
- Una venta está activa solo cuando su estado es `Registrada`. Las ventas
  activas no bloquean la edición de materia prima ni la edición de código/fecha
  del lote, pero sí bloquean la eliminación; las ventas `Cancelada` y `Anulada`
  no bloquean ninguna de esas operaciones.
- El reintento de un alta de lote no duplica el consumo porque `CodigoLote` es
  único; la concurrencia se protege con transacción y `RowVersion`.

### Edición auditada de materia prima del lote

`PUT /api/v1/inventario/lotes/{id}/consumos` recibe `consumos` (lista de
`compraCafeId` y `pesoKg`) y una `observacion` obligatoria de máximo 250
caracteres. El response es el detalle actualizado del lote.

Elegibilidad (el resumen y el detalle exponen `PuedeEditarMateriaPrima`,
`PuedeEditarLote`, `PuedeEliminarse` y las listas `MotivosNoEditarMateriaPrima`,
`MotivosNoEditarLote` y `MotivosNoEliminarLote` con códigos estables; si falla
una regla el endpoint rechaza la operación):

- El lote debe estar en estado `Activo` o `Agotado`; los estados bloqueado o
  eliminado no son elegibles.
- Debe tener trazabilidad completa (consumos vigentes o peso de materia prima
  mayor que cero).
- Las ventas activas (`Estado = Registrada`) no bloquean la edición de materia
  prima; los cambios se reflejan en esas ventas mediante ajustes de costo sin
  alterar sus snapshots.
- No debe tener movimientos bloqueantes: solo se permiten `ProduccionInicial`,
  `Venta`, `CancelacionVenta` y `AnulacionVenta`; los orígenes `Ajuste` y `Otro`
  bloquean la operación.
- Debe existir configuración de costeo y la fecha de producción del lote no puede
  ser anterior a `FechaInicioCosteo` (los lotes históricos no son elegibles).
- La solicitud debe traer al menos una compra, sin repetir compra, con peso
  positivo de máximo 3 decimales. La disponibilidad efectiva para una compra es
  `PesoDisponibleKg` actual más el consumo vigente del propio lote en esa compra,
  de modo que se puede redistribuir o retirar lo ya consumido sin superar el
  saldo resultante. Si la materia prima no alcanza, se responde error de
  validación con el mensaje de materia prima insuficiente.

Los motivos de no elegibilidad son `EstadoInvalido`, `SinTrazabilidad`,
`VentaActiva`, `MovimientoBloqueante`, `CosteoNoDisponible` y
`FechaAnteriorInicioCosteo`. `VentaActiva` solo aplica a la eliminación del lote,
no a la edición de materia prima ni a la edición de sus datos. El Portal usa
estos motivos para mostrar las acciones del lote deshabilitadas con el motivo
visible cuando falta elegibilidad, mientras que oculta la acción cuando falta el
permiso base.

`PUT /api/v1/inventario/lotes/{id}` edita el código y la fecha de tueste de un
lote activo o agotado, incluso con ventas activas. Recalcula `FechaVencimiento` como
tueste + 3 meses, valida que la fecha no sea posterior a fechas históricas
(envasado, movimientos o costos) y no modifica snapshots de venta, movimientos,
costos ni existencias.

Modelo versionado de consumos:

- `Compras.MovimientosInventarioCompraCafe` añade `ConsumoVigente` (bit, default
  `true`) y `EdicionConsumoLoteId` (FK nullable a
  `Compras.EdicionesConsumoLote`). Los consumos anteriores se conservan y se
  marcan `ConsumoVigente = false`; se insertan movimientos `ReversaConsumo` por
  los consumos anteriores y `ConsumoLote` nuevos como vigentes.
- El índice único `UQ_Compras_MovimientosInventarioCompraCafe_ConsumoLote` pasa a
  filtrar por `[TipoMovimiento] = 3 AND [ConsumoVigente] = 1` sobre
  `(LoteCafeId, CompraCafeId)`.
- La consulta de consumos, el alta, la regularización, la eliminación, la
  reversa y el cálculo de costos consideran solo consumos vigentes.
- `Compras.EdicionesConsumoLote` registra `LoteCafeId`, `UsuarioId`,
  `FechaEdicion`, `Observacion` y `CreadoEn`.
  `Compras.EdicionesConsumoLoteDetalle` registra por compra intervenida
  `PesoAnteriorKg` y `PesoNuevoKg` (`decimal(18,3)` con `CHECK >= 0`), incluido
  `0` para compras agregadas o retiradas. Todas las FK de auditoría usan
  `Restrict`.

Actualización de inventario, lote y auditoría (una sola transacción con bloqueo
de compras en orden ascendente y luego del lote):

- Por cada compra intervenida, `delta = pesoNuevo - pesoAnterior`:
  `PesoDisponibleKg -= delta` y `PesoConsumidoKg += delta` (sin bajar de cero),
  actualizando también `ActualizadoEn` en inventario y compra.
- El lote recalcula `PesoMateriaPrimaKg`, `EsMezcla`, `VariedadCafeId` y
  `TipoCompraCafeId`; no modifica `PesoProducidoKg` ni las existencias.
- Los movimientos nuevos usan la referencia `EDICION-LOTE-{CodigoLote}`, el
  usuario autenticado, la fecha de edición y la observación.
- Un conflicto de concurrencia (por ejemplo, una edición simultánea que cambia
  la composición) devuelve `409 Conflict`; el bloqueo ordenado evita
  interbloqueos con alta, regularización, eliminación, ajuste y venta.

Resincronización de costos:

- Al finalizar la edición se invoca
  `CostoLoteService.SincronizarMateriaPrimaAsync` dentro de la misma transacción.
  El único costo activo de materia prima automática del lote se recalcula de
  forma idempotente a partir de los consumos vigentes, regenerando sus detalles
  enlazados a cada movimiento vigente sin duplicar cabeceras ni detalles.
- La sincronización se omite para lotes no activos/agotados, sin parámetros de
  costeo, anteriores al inicio de costeo o con movimientos bloqueantes (`Ajuste`
  u `Otro`). Las ventas activas, canceladas o anuladas no impiden la
  sincronización.
- Si el lote tiene ventas activas (`Estado = Registrada`), el cambio de materia
  prima se refleja en sus líneas mediante `AjustesCostoVenta` acumulativos sin
  modificar los snapshots de `VentaDetalle`. Las líneas `SinCosto` también
  reciben su primer ajuste usando cero como costo efectivo anterior; las ventas
  canceladas o anuladas no reciben ajustes.
- La migración `20261225235450_AgregarEdicionConsumoLote` crea las tablas y
  columnas anteriores, marca los consumos existentes como vigentes y recrea el
  índice único filtrado. El script idempotente
  `tools/sqlserver-migrate-current.sql` incluye la migración.

Endpoints retirados (ya no existen):

- `GET/POST/PUT/DELETE /api/v1/inventario/variedades`.
- `GET/POST/PUT/DELETE /api/v1/inventario/tipos-proceso`.

Los permisos vigentes son `Compras.Tipos`, `Compras.Variedades`,
`Compras.Inventario`, `Inventario.Lotes` (con `Editar` y `Eliminar`),
`Inventario.Existencias`, `Inventario.Movimientos`, `Inventario.Presentaciones`,
`Inventario.TiposCafe` e `Inventario.TiposTueste`.

La conciliación y el smoke test de la Fase 6 están en
`DOCS/CIERRE-FASE-6-TRAZABILIDAD.md`; las consultas reutilizables están en
`DOCS/CONCILIACION-TRAZABILIDAD.sql`.

## Build y pruebas

```powershell
Set-Location -Path "c:\ProyectoCafe\server\api"
dotnet build ProyectoCafe.sln --configuration Release -warnaserror
dotnet test ProyectoCafe.sln --configuration Release
```

## Imagen Docker

`Dockerfile` es multi-etapa y usa el contexto `server/api`:

- Build: `mcr.microsoft.com/dotnet/sdk:10.0`.
- Runtime: `mcr.microsoft.com/dotnet/aspnet:10.0`.
- El `restore` ocupa una capa propia que solo copia los `.csproj`.
- `publish` en `Release`, salida a `/app/publish` y `/p:UseAppHost=false`.
- El runtime corre como usuario no-root `app` (`$APP_UID`) en el puerto `8080`.
- `appsettings.Development.json` se elimina del artefacto publicado y
  `.dockerignore` excluye `bin`, `obj`, `.artifacts` (incluidos respaldos de BD),
  `.git`, `TestResults`, `.vs`, `*.user` y `.env*`. La imagen no contiene
  secretos ni cadenas de conexión.

### Build

```powershell
Set-Location -Path "c:\ProyectoCafe"
docker build -t pc-api:local server/api
```

La imagen local ocupa aproximadamente **459 MB** (`docker images`), sin contar
la caché de build. Si se compila en una máquina ARM para Azure Container Apps,
añade `--platform linux/amd64`.

### Run

```powershell
$key = [Convert]::ToBase64String(
    [System.Security.Cryptography.RandomNumberGenerator]::GetBytes(48))

docker run --rm --name pc-api-local -p 8080:8080 `
  -e "Database__ConnectionString=$env:Database__ConnectionString" `
  -e "Auth__Jwt__SigningKey=$key" `
  -e "Cors__AllowedOrigins__0=http://localhost:3010" `
  pc-api:local
```

Health checks:

```powershell
# Liveness: no consulta la base de datos
curl.exe -i http://localhost:8080/health
# HTTP/1.1 200 OK
# {"status":"ok"}

# Readiness: comprueba la conexión con SQL Server
curl.exe -i http://localhost:8080/health/ready
# HTTP/1.1 200 OK
# {"status":"Healthy"}
# Si la base de datos no responde: HTTP 503 {"status":"Unhealthy"}
```

En Azure Container Apps configura el *target port* `8080` y estos probes:

| Probe | App `pc-api` | App `pc-portal` |
| --- | --- | --- |
| Startup / Liveness | HTTP `GET /health` en `8080` | TCP en `3000` |
| Readiness | HTTP `GET /health/ready` en `8080` | TCP en `3000` |

`/health` es liveness y no depende de SQL; `/health/ready` solo responde `200` cuando
la API puede abrir conexión con la base de datos. La salida no incluye descripciones,
excepciones ni cadenas de conexión.

### Variables obligatorias

| Variable | Obligatoria | Descripción |
| --- | --- | --- |
| `Database__ConnectionString` | Sí | Cadena de conexión a SQL Server/Azure SQL. No está incluida en la imagen. |
| `Auth__Jwt__SigningKey` | Sí | Clave HS256 de al menos 32 bytes. En Azure Container Apps usa una referencia a Key Vault. |
| `Cors__AllowedOrigins__0` | Sí | Origen exacto del Portal (`esquema://host:puerto`). Para más orígenes usa `__1`, `__2`, ... No se admite `*`. |

Opcionales: `ASPNETCORE_ENVIRONMENT` (por defecto `Production`),
`Auth__Jwt__Issuer`, `Auth__Jwt__Audience`,
`Auth__Jwt__AccessTokenLifetimeMinutes`, `Auth__Cookie__SameSite`
(`Lax`/`Strict`/`None`), `Auth__Cookie__Secure` y el resto de claves documentadas en
[`DOCS/ENV.md`](../../DOCS/ENV.md). `ASPNETCORE_URLS` ya vale
`http://+:8080`; en Azure Container Apps configura el *target port* `8080`.

La API procesa `X-Forwarded-For` y `X-Forwarded-Proto` del ingress (solo el valor
derecho de `X-Forwarded-For`). No expongas `pc-api` directamente sin proxy: consulta
el riesgo de spoofing en [`DOCS/ENV.md`](../../DOCS/ENV.md).

En `Production` no se permite `Auth:Users` y la API **no aplica migraciones**:
las migraciones automáticas solo ocurren en `Development`. El job `deploy` de
CI aplica el script idempotente contra Azure SQL antes de actualizar la API. Para
un despliegue manual, aplica el mismo esquema con:

```powershell
Set-Location -Path "c:\ProyectoCafe"
$env:Database__ConnectionString = "<cadena de Azure SQL>"
pwsh -File .\scripts\db-migrate.ps1
```

`tools/sqlserver-migrate-current.sql` se genera con
`dotnet ef migrations script --idempotent` y puede aplicarse dos veces sin
error. Los detalles para regenerarlo están en
[`tools/README.md`](../../tools/README.md), el procedimiento manual en
[`DOCS/ENV.md`](../../DOCS/ENV.md) y el despliegue automatizado en
[`DOCS/DESPLIEGUE-AZURE.md`](../../DOCS/DESPLIEGUE-AZURE.md).

El bootstrap de seguridad reintenta la siembra de roles y permisos si dos
instancias chocan con un índice único. Aun así, configura `maxReplicas=1` en
`pc-api` como precaución durante el primer despliegue o una actualización de
esquema; el rate limiting de login también es en memoria y por instancia.

### Fail-fast al arrancar

La API valida la configuración antes de escuchar tráfico. Si algo falta, el
contenedor termina con código distinto de cero y `GET /health` no responde:

- Sin cadena de conexión:
  `Missing required config: Database:ConnectionString`.
- Sin clave JWT o con una clave corta/provisional: error de
  `Auth:Jwt:SigningKey` con la indicación de configurarla por variable de
  entorno o gestor de secretos.
- Sin orígenes CORS, con `*` o con una URL inválida: error de `Cors:AllowedOrigins`.
- Base de datos inaccesible o insegura (por ejemplo, firewall de Azure SQL o
  credenciales por defecto): `Security bootstrap no pudo ejecutarse. Se aborta
  el arranque de la API.` acompañado de la excepción original.

> Validación local de esta tarea: el build de la imagen fue correcto, se
> comprobó el fail-fast sin cadena de conexión y, con la IP del host autorizada
> en el firewall de Azure SQL, el comando de `docker run` anterior respondió
> `HTTP 200 {"status":"ok"}` en `GET /health`.
