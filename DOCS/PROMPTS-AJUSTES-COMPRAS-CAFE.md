# Prompts de ajuste — Compras de café (tipos configurables y precio manual)

> **Estado:** plan de ejecución. Este documento no implementa los cambios.
> Cada sección marcada como **Prompt N** está pensada para pegarse en una sesión
> nueva de IA, en orden. Antes de ejecutar cada prompt, la sesión debe leer el
> **Contexto común** de este mismo archivo y el estado real del repositorio.
>
> Documento base del módulo ya implementado: `DOCS/PROMPTS-COMPRAS-CAFE.md`.
> Este documento no lo reemplaza; describe únicamente el ajuste solicitado.

## 1. Alcance y decisiones

### 1.1 Lo que pide el issue

1. Configurar en la pestaña **Tipos** cómo se calcula el valor de compra de cada
   presentación (seco, lavado, oreado) con respecto al precio de la carga.
2. Eliminar la pestaña **Precios**. El precio de la carga se captura manualmente
   al registrar cada compra y queda guardado en esa compra.
3. Aplicar la configuración al liquidar, conservar trazabilidad y actualizar
   pruebas.

### 1.2 Decisiones de implementación

| Decisión | Valor |
| --- | --- |
| Parámetros por tipo | `PorcentajePrecioCarga` (`decimal(9,4)`) y `ValorAdicionalPorKg` (`decimal(18,4)`). |
| Fórmula | `valorBase = redondear(pesoInicialKg / 125 × precioCarga × porcentaje / 100 + pesoInicialKg × valorAdicionalPorKg, 2)`. |
| Peso usado | El peso de la fórmula es el peso inicial de la compra; el secado no lo recalcula. |
| Seco | `100 %` y `$0/kg`. |
| Lavado | `50 %` y `$0/kg`. |
| Oreado | `50 %` y `$500/kg`. |
| Incentivos | Se siguen calculando sobre el `ValorBase` ya ajustado por el tipo y sin cascada. |
| Precio de la carga | Se captura por compra, no por catálogo. Se guarda como `PrecioCargaAplicado`. |
| Catálogo de precios | Se retira completo: entidad, tabla, repositorio, servicio, endpoints, permiso y pestaña. |
| Pestaña Precios | Se elimina del Portal junto con sus textos y pruebas. |
| Tipos existentes | La migración conserva el cálculo anterior (`100 % / $0`) y luego aplica los valores acordados por código: `LAVADO = 50/0`, `OREADO = 50/500`. |
| Compras existentes | La migración les asigna snapshots `100 % / $0` para que su histórico siga mostrando la liquidación con la que se registraron. |
| Tipos nuevos | El formulario propone `100 %` y `$0`; el usuario puede cambiarlos. No se siembran tipos automáticamente. |
| Secado | No cambia. Sigue rigiendo `RequiereSecado` y no recalcula el pago. |
| Carga | Sigue siendo fija de **125 kg**. |
| Inventario | No se crea inventario de café verde ni se toca `LoteCafeExistencia`. |
| Permiso `Compras.Precios` | Se elimina del catálogo de módulos porque ya no existen endpoints de precios. |
| Compras | Siguen siendo inmutables: no se agrega edición ni eliminación. |

### 1.3 Ejemplo de liquidación

Para 250 kg con un precio de carga de $1.000.000:

| Tipo | Cálculo | Valor base |
| --- | --- | --- |
| Seco | `250 / 125 × 1.000.000 × 100 % + 250 × 0` | $2.000.000 |
| Lavado | `250 / 125 × 1.000.000 × 50 % + 250 × 0` | $1.000.000 |
| Oreado | `250 / 125 × 1.000.000 × 50 % + 250 × 500` | $1.125.000 |

Los incentivos se suman después, cada uno sobre el valor base del tipo.

### 1.4 Por qué esta configuración es flexible

- Los dos parámetros cubren los tres casos pedidos y cualquier tipo futuro que
  combine un porcentaje sobre la carga con un valor fijo por kilogramo.
- No hay `if` por código, nombre o presentación en el cálculo.
- El porcentaje representa la merma o reducción de peso que se traslada al pago;
  el valor adicional por kg representa el componente fijo del tipo.
- Los parámetros se copian a la compra al registrarla. Cambiar el tipo después no
  altera liquidaciones históricas.

### 1.5 Coherencia con el módulo actual

- El módulo ya centraliza los cálculos en `CompraCafeReglas` y el Portal replica
  solo la presentación. El ajuste mantiene esa única fuente de verdad.
- `CompraCafe` ya guarda snapshots del caficultor, el tipo y el precio. Solo se
  agregan los dos parámetros del tipo y se conserva el snapshot de precio.
- La compra ya es inmutable y el secado ya no recalcula el pago; el ajuste no
  cambia esas reglas.
- El catálogo de precios se usa solo para resolver el precio vigente al crear la
  compra. Al capturarlo manualmente, el catálogo queda sin uso y se retira para
  no dejar código muerto ni endpoints duplicados.

## 2. Estado actual relevante

### 2.1 Backend

- `Domain/Entities/TipoCompraCafe.cs`: `Codigo`, `Nombre`, `RequiereSecado`,
  `Estado`, auditoría y `RowVersion`.
- `Domain/Entities/CompraCafe.cs`: snapshots de caficultor, tipo, precio,
  `PesoCargaKgAplicado`, valores e `Incentivos`, `Secado`, `Eventos`.
- `Domain/Rules/CompraCafeReglas.cs`:
  `CalcularValorBase(pesoKg, precioCarga)` con `PesoCargaKg = 125`.
- `Application/DTOs/Compras/ComprasCafeDtos.cs`: DTOs de tipos, precios,
  incentivos y compras.
- `Application/Services/CompraCafeCatalogoService.cs`: CRUD de tipos, precios e
  incentivos; consulta de precio vigente.
- `Application/Services/CompraCafeService.cs`: resuelve el precio vigente,
  calcula el valor base y guarda snapshots.
- `API/Endpoints/ComprasCafeEndpoints.cs`: grupos `/caficultores`,
  `/tipos-compra`, `/precios`, `/incentivos`, `/compras`.
- `API/Auth/Permissions.cs`: módulo `Compras.Precios`.
- `Infrastructure/Data/ProyectoCafeDbContext.cs`: configuración de
  `PreciosCompraCafe` y FK desde `ComprasCafe`.

### 2.2 Portal

- `src/lib/compras/cafe.ts`: tipos, `calcularValorBase`,
  `calcularLiquidacionCompra` y formateadores.
- `src/lib/compras/catalogos.ts`: formularios, validaciones y rutas de
  caficultores, tipos, precios e incentivos.
- `src/lib/compras/operations.ts`: validación y payload de compra y secado.
- `src/app/compras/cafe/page.tsx`: pestañas Compras, Caficultores, Precios,
  Incentivos y Tipos.
- `src/components/compras/compra-cafe-form-dialog.tsx`: consulta el precio
  vigente por fecha y muestra el preview de liquidación.
- `src/components/compras/compra-catalogo-dialog.tsx` y
  `compra-catalogo-panel.tsx`: CRUD genérico de tipos, precios e incentivos.
- `src/components/compras/compra-cafe-detalle-dialog.tsx`: muestra snapshots,
  incentivos, secado y trazabilidad.
- `src/lib/navigation.ts` y `src/lib/auth/route-access.ts`: incluyen
  `Compras.Precios:Ver`.
- Traducciones en `Portal/messages/{es,en,fr,pt}.json`.

### 2.3 Pruebas existentes

- `ProyectoCafe.Tests/ComprasCafeModelTests.cs`
- `ProyectoCafe.Tests/ComprasCafeServiceTests.cs`
- `ProyectoCafe.Tests/ComprasCafeEndpointTests.cs`
- `ProyectoCafe.Tests/AuthorizationEndpointTests.cs`
- `ProyectoCafe.Tests/PermissionCatalogEndpointTests.cs`
- `Portal/src/tests/compras-cafe.test.ts`
- `Portal/src/tests/compras-catalogos.test.ts`
- `Portal/src/tests/compras-operations.test.ts`
- `Portal/src/tests/navigation.test.ts`
- `Portal/src/tests/route-access.test.ts`

## 3. Contexto común para todas las sesiones

Copiar este bloque al inicio de cada prompt, o indicar a la sesión que lea esta
sección antes de trabajar.

```text
Trabaja en el repositorio ProyectoCafe (C:\ProyectoCafe). Antes de cambiar nada,
lee DOCS/PROMPTS-AJUSTES-COMPRAS-CAFE.md completo, en especial la sección 3
"Contexto común", y revisa el estado real del código. No reestructures el
proyecto.

Contexto:
- El módulo de compras de café ya está implementado en /compras/cafe.
- Una carga de café sigue siendo 125 kg fija.
- El módulo usa el esquema SQL "Compras" y la arquitectura Domain → Application
  → Infrastructure/API.
- Los endpoints no acceden a ProyectoCafeDbContext; usan servicios de
  Application.
- Los cálculos compartidos viven en Domain/Rules/CompraCafeReglas.cs. No
  dupliques fórmulas en servicios, endpoints ni componentes.
- Las compras son inmutables. El secado no recalcula el pago.

Arquitectura obligatoria:
- Backend .NET 10 por capas: Domain (entidades/reglas, sin dependencias),
  Application (DTOs, puertos, casos de uso), Infrastructure (EF Core,
  repositorios, migraciones) y API (Minimal APIs, permisos, CSRF, cookies).
- EF Core: configuraciones en ProyectoCafeDbContext.OnModelCreating, migraciones
  en Infrastructure/Migrations, RowVersion para concurrencia.
- Frontend Next.js + MUI + TypeScript. Usa apiFetch, useAuth().has(...),
  useTranslations y los patrones de las pantallas de Inventario/Ventas/Compras.
- Traducciones en Portal/messages/{es,en,fr,pt}.json. No dejes textos en español
  hardcodeados en el JSX.
- Pruebas: xUnit + EF InMemory/ProyectoCafeApiFactory en backend; node:test para
  helpers del Portal (`npm test`).
- Reutiliza OperationResult, IUnitOfWork, TimeProvider, EstadoCatalogoCafe,
  permisos y componentes existentes.
- Cambios mínimos y consistentes. Actualiza pruebas y documentación si el cambio
  lo requiere. Ejecuta las validaciones indicadas y corrige los errores
  relacionados.
- No toques Administración, Inventario ni Ventas, salvo que el prompt lo pida.
- No reincorporar módulos legacy ni crear inventario de café verde.

Decisiones cerradas de este ajuste:
- Cada tipo de compra se liquida con:
  valorBase = pesoKg / 125 * precioCarga * porcentajePrecioCarga / 100
              + pesoKg * valorAdicionalPorKg
  redondeado a 2 decimales con AwayFromZero.
- Valores acordados: SECO 100 % / $0 por kg; LAVADO 50 % / $0 por kg;
  OREADO 50 % / $500 por kg.
- Los porcentajes válidos son mayores que 0 y menores o iguales a 100.
- El valor adicional por kg es mayor o igual a 0.
- Los incentivos se calculan sobre el ValorBase ya ajustado, sin cascada.
- El precio de la carga se captura en cada compra y se guarda en
  PrecioCargaAplicado. No se consulta un catálogo de precios.
- La pestaña Precios, su catálogo, sus endpoints y su permiso se eliminan.
- Se conservan snapshots de precio y de los parámetros del tipo en cada compra.
- No se agrega edición ni eliminación de compras.
```

## 4. Prompts en orden de ejecución

### Prompt 1 — Backend: tipos con liquidación configurable

**Depende de:** estado actual del módulo de compras.
**No incluye:** retirar el catálogo de precios, endpoints nuevos ni Portal.

```text
Implementa la configuración de liquidación por tipo de compra en el backend.
Aplica el contexto común de DOCS/PROMPTS-AJUSTES-COMPRAS-CAFE.md.

Objetivo:
- Agregar a TipoCompraCafe los parámetros de liquidación.
- Calcular el valor base con esos parámetros y guardar snapshots en la compra.
- Exponer y validar los parámetros en los DTOs y servicios de Application.
- Mantener intacto el catálogo de precios en este prompt.

Modelo de dominio:
- En Domain/Entities/TipoCompraCafe.cs agrega:
  - `decimal PorcentajePrecioCarga` (porcentaje sobre el valor de la carga).
  - `decimal ValorAdicionalPorKg` (valor fijo por kilogramo).
  - Documenta ambas propiedades con XML docs.
- En Domain/Entities/CompraCafe.cs agrega los snapshots:
  - `decimal PorcentajePrecioCargaAplicado`.
  - `decimal ValorAdicionalPorKgAplicado`.
- No elimines todavía PrecioCompraCafe ni PrecioCompraCafeId.

Reglas:
- En Domain/Rules/CompraCafeReglas.cs reemplaza la firma de
  `CalcularValorBase` por:
  `CalcularValorBase(decimal pesoKg, decimal precioCarga,
  decimal porcentajePrecioCarga, decimal valorAdicionalPorKg)`.
- Implementa exactamente:
  `RedondearMoneda(pesoKg / PesoCargaKg * precioCarga * porcentajePrecioCarga / 100m + pesoKg * valorAdicionalPorKg)`.
- Mantén `PesoCargaKg = 125m` y el redondeo AwayFromZero.
- No dupliques la fórmula en servicios ni endpoints.
- Actualiza todos los llamados existentes a la nueva firma.

DTOs y Application:
- En Application/DTOs/Compras/ComprasCafeDtos.cs:
  - `UpsertTipoCompraCafeRequest`: agrega `decimal? PorcentajePrecioCarga` y
    `decimal? ValorAdicionalPorKg`.
  - `TipoCompraCafeDto`: agrega `required decimal PorcentajePrecioCarga` y
    `required decimal ValorAdicionalPorKg`.
  - `CompraCafeResumenDto` y `CompraCafeDetalleDto`: agrega
    `PorcentajePrecioCargaAplicado` y `ValorAdicionalPorKgAplicado`.
  - No cambies todavía los DTOs de precios.
- En CompraCafeCatalogoService:
  - Valida el porcentaje: requerido, mayor que 0, menor o igual a 100 y máximo
    4 decimales. Usa `CompraCafeReglas.RedondearPorcentaje` para comprobar los
    decimales.
  - Valida el valor adicional por kg: requerido, mayor o igual a 0 y máximo 4
    decimales. Usa redondeo AwayFromZero a 4 decimales para comprobarlos.
  - Guarda y actualiza ambos campos en CreateTipoAsync y UpdateTipoAsync.
  - Inclúyelos en `TipoNormalizado` y `MapTipo`.
  - Mensajes de validación en español, claros y con la clave del campo.
- En CompraCafeService:
  - Al crear la compra, usa el porcentaje y el valor adicional del tipo activo.
  - Calcula el valor base con la nueva firma.
  - Guarda `PorcentajePrecioCargaAplicado` y `ValorAdicionalPorKgAplicado`.
  - Los incentivos se calculan sobre ese valor base ajustado.
  - Incluye los snapshots en MapResumen y MapDetalle.
- No cambies aún la resolución del precio vigente: en este prompt la compra
  sigue usando PrecioCompraCafe.

EF Core y migración:
- En ProyectoCafeDbContext.OnModelCreating:
  - TipoCompraCafe: `PorcentajePrecioCarga` decimal(9,4) no nulo y
    `ValorAdicionalPorKg` decimal(18,4) no nulo.
  - CompraCafe: `PorcentajePrecioCargaAplicado` decimal(9,4) no nulo y
    `ValorAdicionalPorKgAplicado` decimal(18,4) no nulo.
  - Check constraints:
    `[PorcentajePrecioCarga] > 0 AND [PorcentajePrecioCarga] <= 100`,
    `[ValorAdicionalPorKg] >= 0`,
    `[PorcentajePrecioCargaAplicado] > 0 AND [PorcentajePrecioCargaAplicado] <= 100`,
    `[ValorAdicionalPorKgAplicado] >= 0`.
- Genera la migración desde server/api:
  `dotnet ef migrations add AgregarParametrosLiquidacionTipoCompra --project ProyectoCafe.Infrastructure --startup-project ProyectoCafe.API`
- Ajusta el método Up generado para que las columnas nuevas se puedan poblar sin
  violar los check constraints:
  1. Agrega las columnas como nullable.
  2. Actualiza los tipos existentes a 100 % / 0.
  3. Actualiza por código: `LAVADO` a 50 % / 0 y `OREADO` a 50 % / 500.
  4. Actualiza las compras existentes a 100 % / 0.
  5. Cambia las columnas a no nullable.
  6. Agrega los check constraints.
- No edites el snapshot del modelo a mano.
- Verifica que la migración compile y que no toque PreciosCompraCafe.

Pruebas:
- ComprasCafeModelTests:
  - Seco: 250 kg a 1.000.000 por carga, 100 % / 0 => 2.000.000.
  - Lavado: 250 kg, 50 % / 0 => 1.000.000.
  - Oreado: 250 kg, 50 % / 500 => 1.125.000.
  - Un tipo con 100 % y valor adicional > 0.
  - Un tipo con porcentaje < 100 y valor adicional > 0.
  - Redondeo a 2 decimales.
  - El modelo contiene las columnas y check constraints nuevos.
- ComprasCafeServiceTests:
  - Ajusta el seed para aceptar porcentaje y valor adicional.
  - Conserva los totales existentes usando 100 % / 0 donde corresponda.
  - Agrega una compra lavada y una oreada con los valores esperados.
  - Verifica que los snapshots del tipo queden en el detalle.
  - Verifica que los incentivos se calculen sobre el valor base ajustado.
  - Verifica que cambiar el tipo después de la compra no altere el detalle.
- ComprasCafeEndpointTests:
  - Actualiza el helper CreateTipoAsync para enviar porcentaje y valor adicional
    con valores por defecto 100 / 0.
  - Verifica que el DTO de tipo devuelva ambos campos.
  - No elimines todavía las pruebas de precios.
- No agregues pruebas del Portal.

Validación:
- dotnet build ProyectoCafe.sln --configuration Release -warnaserror
- dotnet test ProyectoCafe.sln --configuration Release --filter ComprasCafe

Criterios de aceptación:
- La solución compila sin warnings.
- La migración existe y puebla los valores acordados.
- Los cálculos usan la nueva firma y no hay fórmulas duplicadas.
- Las compras guardan los snapshots del tipo.
- El catálogo de precios sigue funcionando sin cambios.
```

### Prompt 2 — Backend: precio manual y retiro del catálogo de precios

**Depende de:** Prompt 1.
**No incluye:** cambios del Portal.

```text
Implementa el precio de carga manual por compra y retira el catálogo de precios
del backend. Aplica el contexto común de
DOCS/PROMPTS-AJUSTES-COMPRAS-CAFE.md y verifica que el Prompt 1 ya esté
implementado.

Objetivo:
- Recibir el precio de la carga en CreateCompraCafeRequest.
- Guardarlo en PrecioCargaAplicado y usarlo para liquidar.
- Eliminar PrecioCompraCafe, su tabla, repositorio, servicio, endpoints y
  permiso.
- Actualizar todas las pruebas del backend.

Dominio y Application:
- Elimina Domain/Entities/PrecioCompraCafe.cs.
- En CompraCafe.cs elimina `PrecioCompraCafeId` y la navegación
  `PrecioCompraCafe`.
- En ComprasCafeDtos.cs:
  - Elimina `UpsertPrecioCompraCafeRequest` y `PrecioCompraCafeDto`.
  - En `CreateCompraCafeRequest` agrega `decimal? PrecioCarga`.
  - En `CompraCafeResumenDto` y `CompraCafeDetalleDto` elimina
    `PrecioCompraCafeId`.
  - Conserva `PrecioCargaAplicado` y `PesoCargaKgAplicado`.
- Elimina Application/Abstractions/Persistence/IPrecioCompraCafeRepository.cs.
- En CompraCafeCatalogoService:
  - Elimina la dependencia de precios, todos los métodos GetPrecios, GetPrecio,
    GetPrecioVigente, CreatePrecio, UpdatePrecio y DeletePrecio.
  - Elimina TryNormalizePrecio, PrecioNormalizado y MapPrecio.
- En CompraCafeService:
  - Elimina la dependencia IPrecioCompraCafeRepository.
  - Elimina la consulta de precio vigente.
  - Valida `PrecioCarga`: requerido, mayor que 0 y máximo 2 decimales. Usa
    `CompraCafeReglas.RedondearMoneda` para comprobar los decimales.
  - Usa `data.PrecioCarga` para calcular el valor base y guardar
    `PrecioCargaAplicado`.
  - No cambies los snapshots del tipo ni las reglas del Prompt 1.
  - Actualiza CompraNormalizada con PrecioCarga.
- El precio no se puede tomar del cuerpo si llega nulo o inválido. Devuelve
  ValidationFailed con la clave `PrecioCarga`.

Infrastructure:
- Elimina Infrastructure/Repositories/PrecioCompraCafeRepository.cs.
- En ProyectoCafeDbContext:
  - Elimina el DbSet PreciosCompraCafe.
  - Elimina la configuración de PrecioCompraCafe.
  - Elimina la FK y la propiedad PrecioCompraCafeId de CompraCafe.
- En Infrastructure/Extensions/ServiceCollectionExtensions.cs elimina el
  registro de IPrecioCompraCafeRepository.
- Genera la migración desde server/api:
  `dotnet ef migrations add RetirarCatalogoPreciosCompra --project ProyectoCafe.Infrastructure --startup-project ProyectoCafe.API`
- Revisa que la migración elimine la FK, el índice, la columna
  PrecioCompraCafeId y la tabla PreciosCompraCafe, en ese orden.
- No elimines PrecioCargaAplicado ni los snapshots del tipo.
- No edites el snapshot del modelo a mano.

API y permisos:
- En ComprasCafeEndpoints.cs elimina MapPrecios y su llamado.
- En Permissions.cs elimina la constante ComprasPrecios y su entrada en
  Modulos.All.
- No agregues endpoints nuevos.
- No toques los permisos de compras, caficultores, incentivos, tipos ni secado.

Pruebas:
- ComprasCafeModelTests:
  - Elimina las aserciones de la tabla PreciosCompraCafe.
  - Verifica que PrecioCompraCafeId ya no exista en el modelo de CompraCafe.
  - Verifica que PrecioCargaAplicado y los snapshots del tipo permanezcan.
- ComprasCafeServiceTests:
  - Elimina PrecioCompraCafe del seed y del helper CreateCompraService.
  - Agrega `PrecioCarga = 1_000_000m` a CompraRequest.
  - Elimina la prueba CreateCompra_SinPrecioVigente.
  - Agrega pruebas de PrecioCarga nulo, cero, negativo y con 3 decimales.
  - Agrega una prueba con dos compras y precios manuales distintos; cada
    detalle debe conservar su propio PrecioCargaAplicado y total.
  - Conserva las pruebas de tipos, incentivos y secado del Prompt 1.
- ComprasCafeEndpointTests:
  - Elimina CreatePrecioAsync y todas las pruebas de /precios y /precios/vigente.
  - Elimina las entradas de ComprasPrecios de AllComprasPermissions.
  - Agrega `precioCarga` a PostCompraAsync y CreateCompraAsync, con valor por
    defecto 1.000.000.
  - Elimina PrecioCompraCafeId de IdResponse.
  - Envía precioCarga en cada CreateCompra.
  - Agrega una prueba de precio requerido/inválido que devuelva 400 con la clave
    PrecioCarga.
  - Verifica que las compras creadas devuelvan PrecioCargaAplicado.
- AuthorizationEndpointTests y PermissionCatalogEndpointTests:
  - Elimina Compras.Precios de las listas esperadas.
  - Ajusta el conteo de módulos de 20 a 19.

Validación:
- dotnet build ProyectoCafe.sln --configuration Release -warnaserror
- dotnet test ProyectoCafe.sln --configuration Release --filter ComprasCafe
- dotnet test ProyectoCafe.sln --configuration Release --filter PermissionCatalog
- dotnet test ProyectoCafe.sln --configuration Release --filter Authorization

Criterios de aceptación:
- No queda ninguna referencia a PrecioCompraCafe en el backend.
- La compra usa exclusivamente el precio manual y lo conserva.
- /api/v1/compras/precios ya no existe.
- El catálogo de permisos ya no incluye Compras.Precios.
- Las pruebas del backend pasan.
- No se modificó el Portal.
```

### Prompt 3 — Portal: tipos configurables, precio manual y retiro de Precios

**Depende de:** Prompt 2.
**No incluye:** el detalle de la compra (Prompt 4).

```text
Implementa en el Portal la configuración de tipos, el precio manual y el retiro
de la pestaña Precios. Aplica el contexto común de
DOCS/PROMPTS-AJUSTES-COMPRAS-CAFE.md y usa el contrato del backend de los
Prompts 1 y 2.

Objetivo:
- Configurar porcentaje y valor adicional por kg al crear y editar tipos.
- Capturar el precio de la carga en el formulario de compra.
- Calcular el preview con los parámetros del tipo seleccionado.
- Eliminar la pestaña, el catálogo y los helpers de precios.
- Actualizar traducciones y pruebas.

Tipos y cálculos (src/lib/compras/cafe.ts):
- Agrega a TipoCompraCafe: `porcentajePrecioCarga: number` y
  `valorAdicionalPorKg: number`.
- Elimina el tipo PrecioCompraCafe.
- En CompraCafeResumen y CompraCafeDetalle:
  - Elimina `precioCompraCafeId`.
  - Agrega `porcentajePrecioCargaAplicado: number` y
    `valorAdicionalPorKgAplicado: number`.
- En CreateCompraCafePayload agrega `precioCarga: number`.
- Cambia la firma de `calcularValorBase` a:
  `calcularValorBase(pesoKg, precioCarga, porcentajePrecioCarga, valorAdicionalPorKg)`.
- Implementa la misma fórmula del backend y el mismo redondeo.
- En CalcularLiquidacionCompraInput agrega `porcentajePrecioCarga` y
  `valorAdicionalPorKg`; pásalos a `calcularValorBase`.
- Mantén `PESO_CARGA_CAFE_KG = 125` y los formateadores.
- No dupliques la fórmula en componentes.

Catálogos (src/lib/compras/catalogos.ts):
- Elimina PrecioCompraCafeFormValues, PrecioCompraCafeFieldErrors,
  UpsertPrecioCompraCafePayload, validatePrecioCompraCafeInput,
  buildPrecioCompraCafePayload, toPrecioCompraCafeRow, PRECIOS_COMPRA_CAFE_PATH
  y precioVigentePath.
- Elimina `'precio'` de CatalogoCompraCafeKind y sus ramas en
  catalogoCompraCafePath.
- Elimina fechaVigencia y precioCarga de CatalogoCompraCafeRow.
- Agrega a TipoCompraCafeFormValues:
  `porcentajePrecioCarga: string` y `valorAdicionalPorKg: string`.
- Agrega a TipoCompraCafeFieldErrors los errores necesarios.
- Agrega a UpsertTipoCompraCafePayload ambos campos numéricos.
- Valida:
  - porcentaje requerido, numérico, mayor que 0 y menor o igual a 100;
  - valor adicional requerido, numérico y mayor o igual a 0;
  - ambos con máximo 4 decimales.
- Agrega los campos al payload y a toTipoCompraCafeRow.
- Actualiza CatalogoCompraCafeFieldError con los códigos nuevos que uses.

Compra (src/lib/compras/operations.ts):
- Agrega `precioCarga: string` a CompraCafeFormValues.
- Agrega los errores de precio que correspondan (`invalidPrice`,
  `priceTooManyDecimals` o equivalentes claros).
- Valida precio requerido, mayor que 0 y máximo 2 decimales.
- Agrega el precio al payload.
- Actualiza CompraCafeFieldError.

Rutas y permisos:
- En src/lib/navigation.ts elimina `perm:Compras.Precios:Ver` del ítem de
  compras.
- En src/lib/auth/route-access.ts elimina `Compras.Precios` de la ruta
  COMPRAS_CAFE_ROUTE.
- No cambies la ruta ni la sección de navegación.

Página (src/app/compras/cafe/page.tsx):
- Elimina 'precios' del tipo ComprasTab, de availableTabs, de las pestañas y de
  los permisos de precio.
- Elimina el bloque que renderiza CompraCatalogoPanel kind="precio".
- `canRegisterCompra` ya no debe exigir canViewPrecios.
- Deja de pasar canLoadPrecios al formulario.
- Conserva las pestañas Compras, Caficultores, Incentivos y Tipos.

Catálogo de tipos:
- En compra-catalogo-dialog.tsx:
  - Elimina la rama isPrecio, sus imports, estados, validaciones y campos.
  - Para kind tipoCompra agrega dos campos numéricos:
    - porcentaje sobre el precio de la carga (0 < valor <= 100, step 0.0001);
    - valor adicional por kg (>= 0, step 0.0001).
  - Valores iniciales: 100 y 0.
  - Muestra ayuda clara de la fórmula y del significado de cada campo.
  - Mantén el checkbox RequiereSecado y el estado.
- En compra-catalogo-panel.tsx:
  - Elimina isPrecio, columnas de fecha/precio y sus imports.
  - Para tipos muestra las columnas de porcentaje y valor adicional por kg,
    formateadas con `formatPorcentaje` y `formatCop`.
  - Ajusta títulos, conteos, labels, mensajes y el ancho mínimo de la tabla.
- En compra-catalogo-delete-dialog.tsx elimina la rama de precio.
- No dejes referencias a precios en estos componentes.

Formulario de compra (compra-cafe-form-dialog.tsx):
- Elimina la consulta de precio vigente, precioVigentePath, PrecioCompraCafe,
  precioLoading, precioError y noPrecio.
- Elimina la prop canLoadPrecios.
- Agrega un campo de precio por carga de 125 kg:
  - requerido, mayor que 0, step 0.01;
  - muestra el equivalente por kg calculado con el valor ingresado / 125;
  - muestra error de validación del precio.
- Usa el tipo seleccionado para el preview:
  - `calcularLiquidacionCompra` recibe `porcentajePrecioCarga` y
    `valorAdicionalPorKg` del tipo seleccionado;
  - si no hay tipo seleccionado o no hay peso/precio, no muestres el preview.
- Muestra en el preview, además del valor base, una línea con la condición del
  tipo (porcentaje y valor adicional por kg) para que el usuario entienda el
  cálculo.
- El precio enviado es el del formulario; no lo tomes de ningún catálogo.
- `submitDisabled` no debe depender de precio vigente; sí de precio válido,
  caficultores y tipos activos.

Traducciones (Portal/messages/es.json, en.json, fr.json, pt.json):
- Elimina las claves exclusivas del catálogo de precios y de la pestaña Precios:
  tabPrecios, preciosTitle, preciosCount, newPrecio, noPrecios,
  errorLoadingPrecios, newPrecioTitle, editPrecioTitle, precioCreated,
  precioUpdated, precioDeleted, errorSavingPrecio, deletePrecioTitle,
  fechaVigencia, fechaVigenciaHelp, precioCargaHelp, equivalentPerKg,
  equivalentPerKgValue, dateRequired, precioEditRestrictions, precioVigente,
  precioPorCarga, precioPorKg, precioVigenciaDesde, noPrecioVigente,
  errorLoadingPrecioVigente.
- Conserva `priceRequired` y `priceInvalid` si los reutilizas para el precio de
  la compra; si no, reemplázalos por claves nuevas y elimínalos.
- Reutiliza o agrega claves para:
  - configuración de liquidación del tipo;
  - porcentaje sobre el precio de la carga;
  - valor adicional por kg;
  - ayudas y errores de ambos campos;
  - precio de la carga en la compra;
  - ayuda y errores del precio;
  - condición del tipo en el preview.
- No dejes textos hardcodeados en el JSX.
- Aplica las mismas claves en los cuatro idiomas.

Pruebas del Portal:
- compras-cafe.test.ts:
  - Cubre 100/0, 50/0 y 50/500 con los importes acordados.
  - Cubre porcentaje + valor adicional y redondeo.
  - Cubre la liquidación con incentivos sobre el valor base ajustado.
- compras-catalogos.test.ts:
  - Elimina todas las pruebas de precios.
  - Agrega validación de porcentaje (requerido, <= 0, > 100, decimales).
  - Agrega validación de valor adicional (requerido, negativo, decimales).
  - Verifica el payload y la fila del tipo con ambos campos.
- compras-operations.test.ts:
  - Agrega precioCarga al fixture.
  - Cubre precio requerido, inválido y con más de 2 decimales.
  - Verifica que el payload incluya precioCarga.
- navigation.test.ts y route-access.test.ts:
  - Elimina Compras.Precios de las expectativas.
  - Verifica que la ruta siga accesible con los permisos restantes.

Validación:
- npm run type-check
- npm run lint
- npm test
- npm run build

Criterios de aceptación:
- La pestaña Precios ya no aparece.
- Los tipos se crean y editan con porcentaje y valor adicional.
- La compra captura el precio manual y el preview usa el tipo seleccionado.
- No quedan helpers, rutas ni textos del catálogo de precios.
- Las cuatro traducciones están completas.
- No se modificó el detalle de compra (Prompt 4).
```

### Prompt 4 — Portal: detalle y trazabilidad de las condiciones aplicadas

**Depende de:** Prompt 3.
**No incluye:** cambios de backend ni de la lógica de cálculo.

```text
Completa el detalle de la compra en el Portal para mostrar las condiciones del
tipo y el precio manual aplicados. Aplica el contexto común de
DOCS/PROMPTS-AJUSTES-COMPRAS-CAFE.md y reutiliza el detalle existente.

Objetivo:
- Mostrar en la liquidación el precio por carga aplicado y los parámetros del
  tipo aplicados.
- Conservar la visualización de snapshots aunque el catálogo cambie después.
- Actualizar traducciones y pruebas de presentación si existen.

Componente:
- Portal/src/components/compras/compra-cafe-detalle-dialog.tsx

Cambios:
- En la tarjeta de liquidación muestra, junto al peso inicial, precio por carga
  aplicado, peso de carga aplicado y valor base:
  - porcentaje aplicado sobre el precio de la carga;
  - valor adicional por kg aplicado.
- Usa `formatPorcentaje(locale, detalle.porcentajePrecioCargaAplicado)` y
  `formatCop(locale, detalle.valorAdicionalPorKgAplicado)`.
- Mantén el precio por carga aplicado y no muestres valores actuales del
  catálogo de tipos.
- Aclara en la interfaz que el precio y las condiciones quedaron congelados al
  registrar la compra.
- No agregues ni quites acciones de secado.
- No agregues edición ni eliminación de compras.
- No cambies el cálculo ni los datos que devuelve el backend.

Traducciones:
- Agrega en Portal/messages/{es,en,fr,pt}.json las claves nuevas para:
  - porcentaje aplicado;
  - valor adicional por kg aplicado;
  - nota de condiciones congeladas.
- Reutiliza claves existentes cuando el texto coincida.
- No dejes textos hardcodeados.

Pruebas y validación:
- Agrega pruebas de helpers solo si el Prompt 3 no cubrió algún caso.
- npm run type-check
- npm run lint
- npm test
- npm run build

Criterios de aceptación:
- El detalle muestra el porcentaje y el valor adicional aplicados.
- Los valores históricos no cambian si el tipo se edita después.
- El pago sigue sin cambiar tras el secado.
- Las cuatro traducciones están completas.
- No se modificó el backend.
```

### Prompt 5 — Documentación, script SQL y validación integral

**Depende de:** Prompts 1 a 4.

```text
Cierra el ajuste de compras de café con documentación, script SQL y validación
integral. Aplica el contexto común de
DOCS/PROMPTS-AJUSTES-COMPRAS-CAFE.md.

Objetivo:
- Actualizar la documentación del repositorio.
- Regenerar el script idempotente de SQL Server.
- Ejecutar toda la validación del backend y del frontend.
- Corregir solo errores relacionados con este ajuste.

Documentación:
- README.md: si menciona el catálogo de precios de compra, actualízalo para
  indicar que el precio de la carga se captura por compra y que los tipos
  configuran su liquidación.
- server/api/README.md:
  - elimina PrecioCompraCafeRepository de la lista de repositorios;
  - describe que CompraCafeCatalogoService administra tipos e incentivos, y que
    el precio de la carga llega en CreateCompraCafeRequest;
  - no reescribas secciones no relacionadas.
- DOCS/MANUAL_USUARIO_SISTEMA.md, sección "Compras de café (materia prima)":
  - elimina la pestaña y los pasos de configuración de precios;
  - explica que el precio de la carga se ingresa al registrar cada compra y
    queda guardado en esa compra;
  - documenta la configuración de tipos con porcentaje sobre el precio de la
    carga y valor adicional por kg;
  - incluye los valores acordados: seco 100 % / $0, lavado 50 % / $0, oreado
    50 % / $500 por kg;
  - actualiza los ejemplos de liquidación con la fórmula nueva;
  - elimina Compras.Precios de la tabla de permisos;
  - aclara que el secado no recalcula el pago y que las compras son inmutables.
- Si existe una guía de pruebas manuales o smoke, agrega los pasos del ajuste.
- No reescribas documentación no relacionada.

Script SQL:
- Desde server/api, regenera el script oficial:
  `dotnet ef migrations script --idempotent --project ProyectoCafe.Infrastructure --startup-project ProyectoCafe.API --output ..\..\tools\sqlserver-migrate-current.sql`
- No edites el archivo generado a mano.
- Verifica que el script incluya:
  - las columnas nuevas de TiposCompraCafe y ComprasCafe;
  - el retiro de PreciosCompraCafe y de PrecioCompraCafeId;
  - las actualizaciones de datos de la migración.
- Ejecuta las pruebas de migración existentes.

Validación completa:
- Backend:
  `dotnet build ProyectoCafe.sln --configuration Release -warnaserror`
  `dotnet test ProyectoCafe.sln --configuration Release`
- Frontend:
  `npm run lint`
  `npm run type-check`
  `npm test`
  `npm run build`
- Revisa que no haya warnings de TypeScript/ESLint ni pruebas omitidas por
  filtros.
- Si algo falla por una causa no relacionada con el ajuste, no lo ocultes:
  informa el fallo y diferencia claramente lo causado por este cambio.

Criterios de aceptación:
- Documentación actualizada y coherente con la implementación real.
- Script SQL idempotente regenerado.
- Build, pruebas, lint, type-check y build del Portal en verde.
- Informe final con archivos modificados, comandos ejecutados y resultados.
```

## 5. Dependencias y orden

```text
Prompt 1 (Backend: tipos configurables + migración)
   └── Prompt 2 (Backend: precio manual + retiro de precios + permisos)
          └── Prompt 3 (Portal: tipos, precio manual y retiro de Precios)
                 └── Prompt 4 (Portal: detalle y trazabilidad)
                        └── Prompt 5 (Documentación + SQL + validación)
```

Cada prompt debe ejecutarse sobre el resultado del anterior, en la misma rama de
trabajo. Se recomienda un commit por prompt para aislar cambios y facilitar la
revisión. Si una sesión detecta que el prompt anterior quedó incompleto, debe
corregirlo de forma mínima antes de continuar, sin rediseñar el módulo.

## 6. Checklist funcional final

- [ ] Se configuran porcentaje sobre el precio de la carga y valor adicional por
      kg al crear y editar un tipo.
- [ ] Los tipos nuevos no requieren cambios de código.
- [ ] Seco liquida al 100 % y $0/kg.
- [ ] Lavado liquida al 50 % y $0/kg.
- [ ] Oreado liquida al 50 % y $500/kg.
- [ ] Los incentivos se calculan sobre el valor base ajustado, sin cascada.
- [ ] La pestaña Precios ya no existe.
- [ ] El precio de la carga se captura manualmente en cada compra.
- [ ] Cada compra conserva su propio precio y sus condiciones del tipo.
- [ ] Cambiar un tipo después no altera compras históricas.
- [ ] El secado sigue sin recalcular el pago.
- [ ] No se creó inventario de café verde ni se tocó `LoteCafeExistencia`.
- [ ] El permiso `Compras.Precios` ya no existe.
- [ ] Las traducciones es/en/fr/pt están completas.
- [ ] Build, pruebas, lint, type-check y build del Portal pasan.
