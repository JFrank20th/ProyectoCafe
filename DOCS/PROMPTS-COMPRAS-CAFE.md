# Prompts de implementación — Compras de café (materia prima)

> **Documento histórico.** Describe el diseño previo a la implementación. Las
> menciones a `TipoProcesoCafe` y a `VariedadesCafe` en `Inventario` reflejan el
> estado anterior: el catálogo se unificó en `TipoCompraCafe`, las variedades se
> movieron a `Compras` y la tabla legacy se retiró en la Fase 7. Ver
> [`CIERRE-FASE-7-LIMPIEZA-LEGADO.md`](CIERRE-FASE-7-LIMPIEZA-LEGADO.md).
>
> **Estado original:** diseño y plan de ejecución. Este documento no implementa el módulo.
> Cada sección marcada como **Prompt N** está pensada para pegarse en una sesión
> nueva de IA, en orden. Antes de ejecutar cada prompt, la sesión debe leer el
> **Contexto común** de este mismo archivo y el estado real del repositorio.

## 1. Decisiones confirmadas con el negocio

| Decisión | Valor acordado |
| --- | --- |
| Precio base | Precio por **carga de 125 kg fija**. No se configura el peso de la carga. |
| Fórmula base | `valorBase = pesoInicialKg / 125 × precioCarga` |
| Caficultor | Entidad nueva `Caficultor`, independiente de `Cliente` de Ventas. |
| Catálogo seco/lavado/oreado | Catálogo nuevo `TipoCompraCafe`, con bandera `RequiereSecado`. |
| Incentivos | Varios por compra. Cada uno se calcula sobre el valor base original, sin cascada. |
| Modalidades | Valor fijo por kg y porcentaje sobre el valor base. |
| Secado | Solo para tipos con `RequiereSecado = true`. |
| Pago y secado | El pago se congela al registrar la compra. El secado controla merma y trazabilidad; no recalcula el pago. |
| Inventario | Esta versión **no** crea existencias de café verde ni toca `LoteCafeExistencia`. |
| Edición de compras | Una compra registrada es inmutable: no se edita ni se elimina. |
| Ruta del Portal | `/compras/cafe` |

## 2. Análisis de la arquitectura existente

### 2.1 Lo que se debe reutilizar

- **Capas reales:** `Domain` → `Application` → `Infrastructure`/`API`. Los endpoints
  no acceden a `ProyectoCafeDbContext`; usan servicios de `Application`.
- **Patrón de resultados:** `OperationResult` / `OperationResult<T>` y
  `OperationStatus` (`Success`, `NotFound`, `ValidationFailed`, `Conflict`).
- **Persistencia:** `IUnitOfWork.SaveChangesAsync` y
  `IUnitOfWork.ExecuteInTransactionAsync`; `RowVersion` para concurrencia;
  configuraciones EF en `ProyectoCafeDbContext.OnModelCreating`.
- **Catálogos:** `EstadoCatalogoCafe` (`Activo`, `Inactivo`, `Eliminado`), códigos
  en mayúsculas, nombres únicos, baja lógica y validaciones en el servicio.
- **Auditoría:** `TimeProvider`, campos `CreadoEn`, `ActualizadoEn`, `RowVersion`
  y `UsuarioId` cuando aplique.
- **Precios históricos:** `VentaDetalle` guarda `PrecioUnitario` y `PrecioVentaId`;
  las compras deben hacer lo mismo con el precio de carga y los incentivos.
- **Consecutivos:** `VentaRepository.GetNextNumeroAsync` es el patrón para
  `NumeroCompra`; el índice único protege la unicidad.
- **Seguridad:** permisos por módulo/acción en `ProyectoCafe.API/Auth/Permissions.cs`;
  `RequireAuthorization(Permissions.Policy(...))`; el rol `Admin` recibe el
  catálogo de endpoints automáticamente.
- **Portal:** `apiFetch`, `useAuth().has(...)`, `useTranslations`, tablas MUI,
  diálogos, paneles de catálogo, filtros y mensajes en `messages/{es,en,fr,pt}.json`.
- **Pruebas:** `ProyectoCafeApiFactory` con EF InMemory para endpoints;
  `ProyectoCafeDbContext` InMemory para servicios; Vitest para helpers del Portal.

### 2.2 Lo que no se debe reutilizar

- **`Cliente`** es el tercero de Ventas y no tiene datos de finca/vereda. Usarlo
  mezclaría carteras y reportes. Se crea `Caficultor`.
- **`TipoCafe`** y **`TipoProcesoCafe`** pertenecen al inventario de café
  terminado. Agregar seco/lavado/oreado allí contamina los selectores de lotes y
  ventas. Se crea `TipoCompraCafe`.
- **`LoteCafeExistencia`** está modelado para café terminado por presentación y
  paquete. No se usa para materia prima en esta versión.
- **`PrecioVenta`** es una tarifa de venta por presentación. No se reutiliza para
  el precio de carga de compra.

## 3. Modelo de datos propuesto

Esquema SQL: **`Compras`**. Todas las entidades nuevas viven en
`ProyectoCafe.Domain/Entities`.

### 3.1 Entidades

| Entidad | Tabla | Campos principales |
| --- | --- | --- |
| `Caficultor` | `Caficultores` | `CaficultorId`, `TipoIdentificacion`, `NumeroIdentificacion` (único), `Nombre`, `Telefono`, `Vereda`, `Finca`, `Observacion`, `Estado`, `CreadoEn`, `ActualizadoEn`, `RowVersion` |
| `TipoCompraCafe` | `TiposCompraCafe` | `TipoCompraCafeId`, `Codigo` (único), `Nombre` (único), `RequiereSecado`, `Estado`, timestamps, `RowVersion` |
| `PrecioCompraCafe` | `PreciosCompraCafe` | `PrecioCompraCafeId`, `FechaVigencia` (única, solo fecha), `PrecioCarga` `decimal(18,2)`, `Estado`, timestamps, `RowVersion` |
| `IncentivoCompraCafe` | `IncentivosCompraCafe` | `IncentivoCompraCafeId`, `Codigo` (único), `Nombre` (único), `Modalidad`, `Valor` `decimal(18,4)`, `Estado`, timestamps, `RowVersion` |
| `CompraCafe` | `ComprasCafe` | `CompraCafeId`, `NumeroCompra` (único), `FechaCompra`, `CaficultorId`, `TipoCompraCafeId`, `PesoInicialKg` `decimal(18,3)`, snapshots de café/tipo/precio, `ValorBase`, `ValorIncentivos`, `TotalPagar` `decimal(18,2)`, `Estado`, `Observacion`, `RegistradoPorUsuarioId?`, timestamps, `RowVersion` |
| `CompraCafeIncentivo` | `ComprasCafeIncentivos` | Snapshot del incentivo: `IncentivoCompraCafeId`, `CodigoAplicado`, `NombreAplicado`, `ModalidadAplicada`, `ValorAplicado`, `MontoCalculado`; único por compra+incentivo |
| `SecadoCompraCafe` | `SecadosCompraCafe` | `SecadoCompraCafeId`, `CompraCafeId` (único), `FechaRecoleccion`, `PesoFinalKg` `decimal(18,3)`, `FechaPesajeFinal`, `ReduccionKg` `decimal(18,3)`, `ReduccionPorcentaje` `decimal(9,4)`, `Observacion`, `RegistradoPorUsuarioId?`, timestamps, `RowVersion` |
| `CompraCafeEvento` | `EventosCompraCafe` | `CompraCafeEventoId`, `CompraCafeId`, `TipoEvento`, `FechaEvento`, `Descripcion` (250), `UsuarioId?`, `CreadoEn` |

### 3.2 Snapshots obligatorios en `CompraCafe`

Para conservar la trazabilidad aunque cambien los catálogos:

- `CaficultorNombreAplicado`, `CaficultorIdentificacionAplicada`
- `TipoCompraCodigoAplicado`, `TipoCompraNombreAplicado`,
  `RequiereSecadoAplicado`
- `PrecioCompraCafeId`, `PrecioCargaAplicado`, `PesoCargaKgAplicado` (125)
- `ValorBase`, `ValorIncentivos`, `TotalPagar`

Los DTOs de compra muestran los valores aplicados, no los valores actuales del
catálogo.

### 3.3 Enumeraciones

```csharp
public enum EstadoCompraCafe
{
    Registrada = 1,
    SecadoCompletado = 2,
}

public enum ModalidadIncentivoCompraCafe
{
    ValorFijoPorKg = 1,
    PorcentajeSobreValorBase = 2,
}

public enum TipoEventoCompraCafe
{
    Registro = 1,
    SecadoRegistrado = 2,
}
```

### 3.4 Reglas de cálculo centralizadas

Crear `ProyectoCafe.Domain/Rules/CompraCafeReglas.cs`:

- `public const decimal PesoCargaKg = 125m;`
- `CalcularValorBase(pesoKg, precioCarga)`: divide entre 125 y redondea a 2
  decimales con `MidpointRounding.AwayFromZero`.
- `CalcularMontoIncentivo(modalidad, valor, pesoKg, valorBase)`:
  - `ValorFijoPorKg`: `valor × pesoKg`.
  - `PorcentajeSobreValorBase`: `valorBase × valor / 100`.
  - Redondeo a 2 decimales.
- `CalcularReduccion(pesoInicialKg, pesoFinalKg)`: devuelve kg con 3 decimales y
  porcentaje con 4 decimales; el porcentaje se calcula sobre el peso inicial.
- Helpers `RedondearMoneda`, `RedondearPeso`, `RedondearPorcentaje`.

**Nunca** duplicar estas fórmulas en servicios, endpoints o frontend. El Portal
puede tener una copia de presentación para el preview, pero el backend es la
fuente autoritativa.

### 3.5 Reglas de negocio

1. **Precio vigente:** el precio aplicable es el `PrecioCompraCafe` con
   `Estado = Activo` y `FechaVigencia <= FechaCompra` más reciente. Si no existe,
   la compra se rechaza con error de validación.
2. **Fecha de compra:** no puede ser futura. Se normaliza a fecha (sin hora).
3. **Peso inicial:** mayor que 0 y máximo 3 decimales.
4. **Caficultor, tipo e incentivos:** deben existir y estar `Activos` al registrar
   la compra. Un incentivo no puede repetirse en la misma compra.
5. **Valor base:** según la fórmula de 125 kg.
6. **Incentivos:** cada porcentaje se calcula sobre el valor base original. No hay
   cascada ni orden de selección.
7. **Total:** `TotalPagar = ValorBase + suma(MontoCalculado de incentivos)`.
8. **Inmutabilidad:** no hay `PUT` ni `DELETE` de compras. La única mutación es
   registrar el secado.
9. **Secado:** solo si `RequiereSecadoAplicado = true`; una sola vez por compra;
   `PesoFinalKg > 0` y `<= PesoInicialKg`; `FechaRecoleccion` no futura;
   `FechaPesajeFinal >= FechaRecoleccion` y no futura.
10. **Reducción:** `PesoInicialKg - PesoFinalKg` y porcentaje sobre el inicial.
11. **Pago congelado:** el secado no modifica `ValorBase`, `ValorIncentivos` ni
    `TotalPagar`.
12. **Consecutivo:** `NumeroCompra` se obtiene dentro de la transacción, con
    índice único. Si hay conflicto, devolver `Conflict`.
13. **Baja lógica de catálogos:** caficultores, tipos, precios e incentivos se
    desactivan/eliminan lógicamente; las compras históricas usan snapshots y no
    se rompen.
14. **Precio usado:** si un precio ya fue usado en una compra, no se puede cambiar
    su `FechaVigencia` ni su `PrecioCarga`; sí se puede inactivar o eliminar
    lógicamente.
15. **Sin inventario:** no se crean movimientos en `MovimientosLoteCafe`.

### 3.6 Estados y transiciones

```
Registrada ──(registrar secado, solo si RequiereSecado)──► SecadoCompletado
```

- Tipo `seco` (`RequiereSecado = false`): queda en `Registrada` y el Portal
  muestra “No requiere secado”.
- Tipo lavado/oreado: queda en `Registrada` y el Portal muestra “Pendiente de
  secado” hasta que exista `SecadoCompraCafe`.

### 3.7 Permisos y navegación

Agregar en `ProyectoCafe.API/Auth/Permissions.cs`:

| Módulo | Acciones usadas |
| --- | --- |
| `Compras.Compras` | `Ver`, `Crear` |
| `Compras.Secado` | `Crear` |
| `Compras.Caficultores` | `Ver`, `Crear`, `Editar`, `Eliminar` |
| `Compras.Tipos` | `Ver`, `Crear`, `Editar`, `Eliminar` |
| `Compras.Precios` | `Ver`, `Crear`, `Editar`, `Eliminar` |
| `Compras.Incentivos` | `Ver`, `Crear`, `Editar`, `Eliminar` |

Agregar los seis módulos a `Permissions.Modulos.All`. Actualizar la lista
esperada de módulos en `AuthorizationEndpointTests`.

Ruta del Portal: `COMPRAS_CAFE_ROUTE = '/compras/cafe'`, sección de navegación
`compras`, ítem `comprasCafe`. El acceso a la ruta se permite con cualquiera de
los permisos `Ver` de los catálogos o de compras.

### 3.8 Contrato HTTP propuesto

Base: `/api/v1/compras`.

| Método | Ruta | Permiso | Uso |
| --- | --- | --- | --- |
| GET | `/caficultores` | `Compras.Caficultores:Ver` | Listar |
| GET | `/caficultores/{id}` | `Compras.Caficultores:Ver` | Detalle |
| POST | `/caficultores` | `Compras.Caficultores:Crear` | Crear |
| PUT | `/caficultores/{id}` | `Compras.Caficultores:Editar` | Editar |
| DELETE | `/caficultores/{id}` | `Compras.Caficultores:Eliminar` | Baja lógica |
| GET | `/tipos-compra` | `Compras.Tipos:Ver` | Listar seco/lavado/oreado |
| GET | `/tipos-compra/{id}` | `Compras.Tipos:Ver` | Detalle |
| POST | `/tipos-compra` | `Compras.Tipos:Crear` | Crear |
| PUT | `/tipos-compra/{id}` | `Compras.Tipos:Editar` | Editar |
| DELETE | `/tipos-compra/{id}` | `Compras.Tipos:Eliminar` | Baja lógica |
| GET | `/precios` | `Compras.Precios:Ver` | Listar |
| GET | `/precios/vigente?fecha=YYYY-MM-DD` | `Compras.Precios:Ver` | Precio vigente |
| GET | `/precios/{id}` | `Compras.Precios:Ver` | Detalle |
| POST | `/precios` | `Compras.Precios:Crear` | Crear |
| PUT | `/precios/{id}` | `Compras.Precios:Editar` | Editar |
| DELETE | `/precios/{id}` | `Compras.Precios:Eliminar` | Baja lógica |
| GET | `/incentivos` | `Compras.Incentivos:Ver` | Listar |
| GET | `/incentivos/{id}` | `Compras.Incentivos:Ver` | Detalle |
| POST | `/incentivos` | `Compras.Incentivos:Crear` | Crear |
| PUT | `/incentivos/{id}` | `Compras.Incentivos:Editar` | Editar |
| DELETE | `/incentivos/{id}` | `Compras.Incentivos:Eliminar` | Baja lógica |
| GET | `/compras` | `Compras.Compras:Ver` | Listar con filtros |
| GET | `/compras/{id}` | `Compras.Compras:Ver` | Detalle + trazabilidad |
| POST | `/compras` | `Compras.Compras:Crear` | Registrar y liquidar |
| POST | `/compras/{id}/secado` | `Compras.Secado:Crear` | Registrar secado |

DTOs principales (nombres exactos):

- `CaficultorDto`, `UpsertCaficultorRequest`
- `TipoCompraCafeDto`, `UpsertTipoCompraCafeRequest`
- `PrecioCompraCafeDto`, `UpsertPrecioCompraCafeRequest`
- `IncentivoCompraCafeDto`, `UpsertIncentivoCompraCafeRequest`
- `CreateCompraCafeRequest`: `CaficultorId`, `FechaCompra?`,
  `TipoCompraCafeId`, `PesoInicialKg`, `IncentivoIds`, `Observacion`
- `RegistrarSecadoCompraCafeRequest`: `FechaRecoleccion`, `PesoFinalKg`,
  `FechaPesajeFinal?`, `Observacion`
- `CompraCafeFiltro`: `NumeroCompra?`, `CaficultorId?`, `TipoCompraCafeId?`,
  `Estado?`, `FechaDesde?`, `FechaHasta?`
- `CompraCafeResumenDto`, `CompraCafeDetalleDto`, `CompraCafeIncentivoDto`,
  `SecadoCompraCafeDto`, `CompraCafeEventoDto`

## 4. Contexto común para todas las sesiones

Copiar este bloque al inicio de cada prompt, o indicar a la sesión que lea esta
sección del archivo antes de trabajar.

```text
Trabaja en el repositorio ProyectoCafe (C:\ProyectoCafe). Antes de cambiar nada,
lee DOCS/PROMPTS-COMPRAS-CAFE.md completo, en especial la sección 4 "Contexto
común", y revisa el estado real del código. No reestructures el proyecto.

Arquitectura obligatoria:
- Backend .NET 10 por capas: Domain (entidades/reglas, sin dependencias),
  Application (DTOs, puertos, casos de uso), Infrastructure (EF Core,
  repositorios, migraciones) y API (Minimal APIs, permisos, CSRF, cookies).
- Los endpoints NO acceden a ProyectoCafeDbContext. Usan servicios de Application.
- La lógica de negocio y validaciones vive en Application; las fórmulas
  compartidas viven en Domain/Rules/CompraCafeReglas.cs.
- EF Core: configuraciones en ProyectoCafeDbContext.OnModelCreating, migraciones
  en Infrastructure/Migrations, RowVersion para concurrencia.
- Frontend Next.js + MUI + TypeScript. Usa apiFetch, useAuth().has(...),
  useTranslations y los patrones de las pantallas de Inventario/Ventas.
- Traducciones en Portal/messages/{es,en,fr,pt}.json. No dejes textos hardcodeados.
- Pruebas: xUnit + EF InMemory/ProyectoCafeApiFactory en backend; Vitest para
  helpers del Portal.
- No reincorporar módulos legacy ni eliminar Administración, Inventario o Ventas.
- No dupliques funcionalidad existente. Reutiliza OperationResult, IUnitOfWork,
  TimeProvider, EstadoCatalogoCafe, permisos y componentes existentes.
- Cambios mínimos y consistentes. Actualiza pruebas y documentación si el cambio
  lo requiere. Ejecuta las validaciones indicadas y corrige los errores
  relacionados. Si una decisión no está en este documento, no improvises una
  arquitectura nueva: aplica el patrón existente más cercano y documéntalo.

Decisiones cerradas de este módulo:
- 1 carga = 125 kg fija. valorBase = pesoInicialKg / 125 * precioCarga.
- Caficultor es entidad nueva; no se reutiliza Cliente.
- TipoCompraCafe es catálogo nuevo con RequiereSecado; no se reutiliza TipoCafe
  ni TipoProcesoCafe.
- Varios incentivos por compra, cada uno sobre el valor base original.
- El pago se congela al registrar la compra; el secado no lo recalcula.
- La compra es inmutable: no hay edición ni eliminación de compras.
- No se crea inventario de café verde en esta versión.
- Ruta del Portal: /compras/cafe.
```

## 5. Prompts en orden de ejecución

### Prompt 1 — Dominio, modelo EF y migración

**Depende de:** nada.
**No incluye:** servicios, endpoints, Portal.

```text
Implementa la base de dominio y persistencia del módulo de compras de café en
ProyectoCafe. Aplica el contexto común de DOCS/PROMPTS-COMPRAS-CAFE.md.

Objetivo:
- Crear las entidades del esquema Compras y sus reglas de cálculo.
- Configurar EF Core y generar la migración AddComprasCafe.
- Agregar pruebas de las reglas de cálculo y del modelo.

Archivos y nombres exactos:
- Domain/Entities/Caficultor.cs
- Domain/Entities/TipoCompraCafe.cs
- Domain/Entities/PrecioCompraCafe.cs
- Domain/Entities/IncentivoCompraCafe.cs
- Domain/Entities/CompraCafe.cs (incluye EstadoCompraCafe y
  TipoEventoCompraCafe; puede incluir ModalidadIncentivoCompraCafe o un archivo
  aparte)
- Domain/Entities/CompraCafeIncentivo.cs
- Domain/Entities/SecadoCompraCafe.cs
- Domain/Entities/CompraCafeEvento.cs
- Domain/Rules/CompraCafeReglas.cs
- Infrastructure/Data/ProyectoCafeDbContext.cs (DbSets + OnModelCreating)
- Infrastructure/Migrations/<timestamp>_AddComprasCafe.cs (generada con dotnet ef)
- ProyectoCafe.Tests/ComprasCafeModelTests.cs

Modelo:
- Esquema SQL "Compras".
- Tablas: Caficultores, TiposCompraCafe, PreciosCompraCafe,
  IncentivosCompraCafe, ComprasCafe, ComprasCafeIncentivos,
  SecadosCompraCafe, EventosCompraCafe.
- Campos y snapshots según la sección 3 del documento.
- Decimales: pesos decimal(18,3), dinero decimal(18,2), porcentaje decimal(9,4),
  valor de incentivo decimal(18,4).
- `CompraCafe.NumeroCompra` único; `SecadoCompraCafe.CompraCafeId` único;
  `Caficultor.NumeroIdentificacion`, `TipoCompraCafe.Codigo/Nombre`,
  `PrecioCompraCafe.FechaVigencia` e `IncentivoCompraCafe.Codigo/Nombre` únicos.
- `ComprasCafeIncentivos` único por (CompraCafeId, IncentivoCompraCafeId).
- FKs de catálogos con DeleteBehavior.Restrict; hijos de la compra con Cascade;
  usuario con Restrict.
- Check constraints: peso inicial > 0, precio de carga > 0, valor de incentivo
  > 0, valores monetarios >= 0, TotalPagar = ValorBase + ValorIncentivos,
  peso final > 0, reducción >= 0 y porcentaje entre 0 y 100.
- RowVersion en entidades mutables.
- Índices por fecha de compra, caficultor, tipo y estado.

Reglas:
- `CompraCafeReglas.PesoCargaKg = 125m`.
- Implementa las fórmulas de la sección 3.4 con redondeo AwayFromZero.
- No dupliques las fórmulas en otros archivos.
- No crees servicios ni endpoints en este prompt.

Migración:
- Ejecuta desde server/api:
  dotnet ef migrations add AddComprasCafe --project ProyectoCafe.Infrastructure
  --startup-project ProyectoCafe.API
- Revisa que la migración cree el esquema y las tablas esperadas.
- No edites a mano el snapshot generado.

Pruebas (ComprasCafeModelTests):
- Valor base con 250 kg y precio 1.000.000 por carga = 2.000.000.
- Incentivo fijo de 500/kg sobre 250 kg = 125.000.
- Incentivo del 10% sobre 2.000.000 = 200.000.
- Dos incentivos se suman sin cascada.
- Reducción de 250 kg a 200 kg = 50 kg y 20%.
- Redondeos a 2/3/4 decimales.
- Configuración EF: las entidades se pueden persistir en InMemory y las
  propiedades clave existen.

Validación:
- dotnet build ProyectoCafe.sln --configuration Release -warnaserror
- dotnet test ProyectoCafe.sln --configuration Release --filter ComprasCafeModelTests

Criterios de aceptación:
- La solución compila sin warnings.
- La migración existe y el modelo incluye el esquema Compras.
- Las pruebas de cálculo pasan.
- No se modificó ningún endpoint, servicio de Application ni el Portal.
```

### Prompt 2 — Application, repositorios y reglas de negocio

**Depende de:** Prompt 1.
**No incluye:** endpoints HTTP ni Portal.

```text
Implementa la capa Application y los repositorios EF del módulo de compras de
café. Aplica el contexto común de DOCS/PROMPTS-COMPRAS-CAFE.md y verifica que el
Prompt 1 ya esté implementado (entidades, reglas y migración).

Objetivo:
- DTOs, puertos de persistencia y servicios de Application.
- Implementaciones de repositorios en Infrastructure.
- Registro de DI en Application e Infrastructure.
- Pruebas de servicios con EF InMemory.

DTOs (Application/DTOs/Compras/ComprasCafeDtos.cs):
- CaficultorDto, UpsertCaficultorRequest.
- TipoCompraCafeDto, UpsertTipoCompraCafeRequest.
- PrecioCompraCafeDto, UpsertPrecioCompraCafeRequest.
- IncentivoCompraCafeDto, UpsertIncentivoCompraCafeRequest.
- CreateCompraCafeRequest, RegistrarSecadoCompraCafeRequest, CompraCafeFiltro.
- CompraCafeResumenDto, CompraCafeDetalleDto, CompraCafeIncentivoDto,
  SecadoCompraCafeDto, CompraCafeEventoDto.
Los DTOs de compra deben exponer los snapshots aplicados (nombre de caficultor,
identificación, código/nombre del tipo, requiere secado, precio de carga,
peso de carga, valores). No expongas solo los valores actuales del catálogo.

Puertos (Application/Abstractions/Persistence):
- ICaficultorRepository
- ITipoCompraCafeRepository
- IPrecioCompraCafeRepository
- IIncentivoCompraCafeRepository
- ICompraCafeRepository

Métodos mínimos:
- List/Find/Add por catálogo.
- Exists por código/nombre/identificación/fecha.
- `IPrecioCompraCafeRepository.FindVigenteAsync(DateTime fecha, CancellationToken)`.
- `IPrecioCompraCafeRepository.HasComprasAsync(int precioId, ...)`.
- `ICompraCafeRepository.ListAsync(CompraCafeFiltro?, ...)`.
- `ICompraCafeRepository.FindAsync(int id, ...)` con includes de caficultor,
  tipo, precio, incentivos, secado y eventos.
- `ICompraCafeRepository.GetNextNumeroAsync(...)`.
- `ICompraCafeRepository.AddAsync(...)`.

Servicios (Application/Services):
- CaficultorService: CRUD con validaciones de identificación única, campos
  requeridos, longitudes y baja lógica.
- CompraCafeCatalogoService: CRUD de tipos, precios e incentivos; consulta de
  precio vigente; validaciones de unicidad y reglas de precio usado.
- CompraCafeService: listar, detalle, crear compra, registrar secado y
  trazabilidad.

Reglas de CompraCafeService:
- Validar caficultor/tipo/incentivos activos y existentes.
- Validar fecha no futura y peso inicial > 0 con máximo 3 decimales.
- Obtener el precio vigente; si no existe, devolver ValidationFailed con un
  error claro en `PrecioCompraCafeId` o `FechaCompra`.
- Calcular con CompraCafeReglas. No dupliques fórmulas.
- Guardar snapshots de caficultor, tipo, precio y cada incentivo.
- Crear el evento `Registro`.
- Obtener NumeroCompra dentro de ExecuteInTransactionAsync.
- Devolver OperationResult<CompraCafeDetalleDto> al crear, con los valores
  calculados por el servidor.
- Registrar secado solo si RequiereSecadoAplicado; una sola vez; validar pesos y
  fechas; calcular reducción; crear evento `SecadoRegistrado`; cambiar estado a
  SecadoCompletado; no tocar los valores de pago.
- Devolver Conflict ante ConcurrencyConflictException.
- No implementar edición ni eliminación de compras.

Repositorios (Infrastructure/Repositories):
- Implementaciones EF Core siguiendo el estilo de VentaRepository,
  ClienteRepository y CatalogoCafeRepository.
- Consultas AsNoTracking para listas; includes necesarios para detalle.
- GetNextNumeroAsync con OrderByDescending(NumeroCompra).
- Aplicar filtros de CompraCafeFiltro en servidor.

DI:
- Application/Extensions/ServiceCollectionExtensions.cs: registrar los tres
  servicios como Scoped.
- Infrastructure/Extensions/ServiceCollectionExtensions.cs: registrar los cinco
  repositorios como Scoped.

Pruebas (ProyectoCafe.Tests/ComprasCafeServiceTests.cs, InMemory):
- Compra con 250 kg y precio 1.000.000/carga: base 2.000.000.
- Incentivo fijo 500/kg: 125.000.
- Incentivo 10%: 200.000.
- Total con ambos: 2.325.000.
- Sin precio vigente: ValidationFailed.
- Incentivo repetido o inactivo: ValidationFailed.
- Peso inicial inválido: ValidationFailed.
- Secado 250 -> 200: reducción 50 kg / 20%, estado SecadoCompletado y total
  sin cambios.
- Secado en tipo que no lo requiere: ValidationFailed.
- Segundo secado: ValidationFailed.
- Peso final mayor que inicial: ValidationFailed.
- Snapshot: cambiar el nombre del caficultor o el precio después de la compra no
  altera el detalle histórico.
- Conflicto de concurrencia simulado: Conflict.

Validación:
- dotnet build ProyectoCafe.sln --configuration Release -warnaserror
- dotnet test ProyectoCafe.sln --configuration Release --filter ComprasCafe

Criterios de aceptación:
- Servicios y repositorios registrados y compilando.
- Pruebas de negocio pasan.
- No hay endpoints nuevos todavía.
- No se modificó el Portal.
```

### Prompt 3 — API, permisos y pruebas de endpoints

**Depende de:** Prompt 2.
**No incluye:** UI del Portal.

```text
Expón el módulo de compras de café en la API y agrega los permisos. Aplica el
contexto común de DOCS/PROMPTS-COMPRAS-CAFE.md y verifica que los Prompts 1 y 2
estén implementados.

Objetivo:
- Endpoints Minimal API bajo /api/v1/compras.
- Permisos por módulo/acción y registro en el catálogo.
- Pruebas de endpoints con ProyectoCafeApiFactory.

Archivos:
- ProyectoCafe.API/Endpoints/ComprasCafeEndpoints.cs
- ProyectoCafe.API/Extensions/WebApplicationExtensions.cs (mapear el grupo)
- ProyectoCafe.API/Auth/Permissions.cs (seis módulos nuevos en Modulos.All)
- ProyectoCafe.Tests/ComprasCafeEndpointTests.cs
- ProyectoCafe.Tests/AuthorizationEndpointTests.cs (actualizar la lista esperada
  de módulos, en orden alfabético)

Endpoints (sección 3.8 del documento):
- Caficultores: GET lista, GET detalle, POST, PUT, DELETE lógico.
- Tipos de compra: GET lista, GET detalle, POST, PUT, DELETE lógico.
- Precios: GET lista, GET vigente?fecha=, GET detalle, POST, PUT, DELETE lógico.
- Incentivos: GET lista, GET detalle, POST, PUT, DELETE lógico.
- Compras: GET lista con filtros, GET detalle, POST crear, POST secado.
- No agregar PUT/DELETE de compras.

Reglas de transporte:
- Cada endpoint usa RequireAuthorization(Permissions.Policy(modulo, accion)).
- El usuario se obtiene del claim "uid" para RegistradoPorUsuarioId. Si no se
  puede parsear, devolver Unauthorized (igual que InventarioCafeEndpoints).
- Traducir OperationResult a HTTP: 404 NotFound, 400 ValidationProblem,
  409 Problem de conflicto, 201 Created con la ruta del recurso.
- Para GET /precios/vigente sin precio, devolver 404.
- No acceder a ProyectoCafeDbContext desde los endpoints.
- Mantener el estilo y los helpers Failure de los endpoints existentes.

Permisos:
- Compras.Compras: Ver, Crear.
- Compras.Secado: Crear.
- Compras.Caficultores: Ver, Crear, Editar, Eliminar.
- Compras.Tipos: Ver, Crear, Editar, Eliminar.
- Compras.Precios: Ver, Crear, Editar, Eliminar.
- Compras.Incentivos: Ver, Crear, Editar, Eliminar.
- Agregar los seis a Permissions.Modulos.All.
- Verificar que el rol Admin recibe los permisos automáticamente por el catálogo
  de endpoints; no agregar siembras manuales innecesarias.

Pruebas de endpoints:
- Crear caficultor, tipo, precio e incentivos; crear compra y verificar 201,
  snapshots y totales.
- GET detalle devuelve incentivos, secado (null al inicio) y evento Registro.
- GET lista filtra por fecha, caficultor, tipo y estado.
- POST secado devuelve 201 con reducción y estado SecadoCompletado.
- Secado en tipo seco devuelve 400.
- Sin precio vigente devuelve 400 con error de validación.
- Usuario sin permiso devuelve 403.
- Usuario no autenticado devuelve 401.
- Precio vigente devuelve 200 y el precio correcto; fecha sin precio devuelve 404.
- La lista de módulos de AuthorizationEndpointTests incluye los seis nuevos.

Validación:
- dotnet build ProyectoCafe.sln --configuration Release -warnaserror
- dotnet test ProyectoCafe.sln --configuration Release --filter ComprasCafe
- dotnet test ProyectoCafe.sln --configuration Release

Criterios de aceptación:
- Endpoints documentados y protegidos.
- Pruebas de endpoints y autorización pasan.
- No se modificó el Portal.
```

### Prompt 4 — Portal: tipos, cálculos y capa de datos

**Depende de:** Prompt 3.
**No incluye:** componentes visuales ni página.

```text
Implementa la capa de datos y cálculos del módulo de compras en el Portal.
Aplica el contexto común de DOCS/PROMPTS-COMPRAS-CAFE.md y usa el contrato HTTP
del Prompt 3.

Objetivo:
- Tipos TypeScript, validaciones y cálculos de liquidación/secado.
- Constantes de ruta y navegación.
- Pruebas Vitest de helpers.

Archivos:
- Portal/src/lib/compras/cafe.ts
- Portal/src/lib/compras/catalogos.ts
- Portal/src/lib/compras/operations.ts
- Portal/src/lib/routes.ts (COMPRAS_CAFE_ROUTE = '/compras/cafe')
- Portal/src/lib/navigation.ts (sección compras, ítem comprasCafe)
- Portal/src/lib/auth/route-access.ts (PERMISSION_ROUTES para la ruta)
- Portal/src/tests/compras-cafe.test.ts
- Portal/src/tests/compras-catalogos.test.ts
- Portal/src/tests/compras-operations.test.ts
- Portal/src/tests/navigation.test.ts y route-access.test.ts (actualizar)

Tipos:
- Caficultor, TipoCompraCafe, PrecioCompraCafe, IncentivoCompraCafe.
- EstadoCompraCafe = 1 | 2.
- ModalidadIncentivoCompraCafe = 1 | 2.
- CompraCafeResumen, CompraCafeDetalle, CompraCafeIncentivo, SecadoCompraCafe,
  CompraCafeEvento.
- Filtros y payloads de creación/secado.
Usa camelCase y replica exactamente los DTOs del backend.

Constantes y cálculos:
- PESO_CARGA_CAFE_KG = 125.
- calcularValorBase(pesoKg, precioCarga).
- calcularMontoIncentivo(modalidad, valor, pesoKg, valorBase).
- calcularLiquidacionCompra({ pesoKg, precioCarga, incentivos }): devuelve
  valorBase, detalle de incentivos, valorIncentivos y totalPagar.
- calcularReduccionSecado(pesoInicialKg, pesoFinalKg): kg y porcentaje.
- Redondeos equivalentes al backend (2/3/4 decimales, AwayFromZero).
- Formateadores de moneda COP, kg y porcentaje con Intl. No hardcodear símbolos
  en los componentes.

Validaciones:
- Formulario de compra: caficultor requerido, fecha requerida/no futura, tipo
  requerido, peso > 0 con máximo 3 decimales, al menos un incentivo opcional,
  sin duplicados.
- Formulario de secado: peso final > 0, <= peso inicial, fecha recolección
  requerida/no futura, fecha pesaje >= recolección y no futura.
- Catálogos: código/nombre requeridos y longitudes; precio > 0; valor de
  incentivo > 0 y porcentaje <= 100; fecha de vigencia requerida.
- Errores tipados por campo, siguiendo el patrón de
  lib/inventario/operations.ts y lib/inventario/catalogos.ts.

Rutas y permisos:
- COMPRAS_CAFE_ROUTE = '/compras/cafe'.
- Navegación: sección 'compras' con ítem 'comprasCafe', visible si el usuario
  tiene cualquiera de los permisos Ver de Compras.Compras, Compras.Caficultores,
  Compras.Precios, Compras.Incentivos o Compras.Tipos.
- PERMISSION_ROUTES: misma lista de permisos alternativos.
- Actualizar las pruebas de navegación y acceso a rutas.

Pruebas:
- 250 kg y 1.000.000/carga => 2.000.000.
- Fijo 500/kg => 125.000; 10% => 200.000; total 2.325.000.
- Varios incentivos se suman sin cascada.
- Reducción 250 -> 200 => 50 kg / 20%.
- Validaciones de peso, fechas, porcentaje y duplicados.
- La ruta y el ítem de navegación aparecen solo con permisos.

Validación:
- npm run type-check
- npm run lint
- npm test

Criterios de aceptación:
- Helpers puros y probados.
- Sin componentes de página todavía.
- No se modifican los módulos de Inventario/Ventas.
```

### Prompt 5 — Portal: catálogos y registro de compras

**Depende de:** Prompt 4.
**No incluye:** detalle de compra ni formulario de secado (Prompt 6).

```text
Implementa la pantalla principal y los catálogos del módulo de compras en el
Portal. Aplica el contexto común de DOCS/PROMPTS-COMPRAS-CAFE.md y reutiliza los
patrones de Portal/src/app/inventario/CafeTostado/page.tsx y
Portal/src/components/inventario/*.

Objetivo:
- Página /compras/cafe con pestañas.
- Catálogos de caficultores, tipos, precios e incentivos.
- Registro y liquidación de compras.
- Traducciones es/en/fr/pt.

Página:
- Portal/src/app/compras/cafe/layout.tsx
- Portal/src/app/compras/cafe/page.tsx (client component)
- Pestañas: Compras, Caficultores, Precios, Incentivos, Tipos.
- Cada pestaña se muestra solo si el usuario tiene el permiso Ver
  correspondiente.
- Estado, loading, error y éxito con Alert, igual que Inventario.
- Filtros de compras: número, caficultor, tipo, estado, fecha desde/hasta.
- Tabla de compras: número, fecha, caficultor, tipo, peso inicial, valor base,
  incentivos, total, estado, acción Ver detalle.
- La acción Ver detalle puede abrir un diálogo o seleccionar la fila; el
  contenido de detalle se implementa en el Prompt 6.

Componentes nuevos (Portal/src/components/compras/):
- caficultor-dialog.tsx
- caficultores-panel.tsx
- compra-catalogo-dialog.tsx (tipos, precios e incentivos; o tres diálogos
  separados si el patrón existente lo favorece)
- compra-catalogo-panel.tsx
- compra-cafe-form-dialog.tsx
- compra-catalogo-delete-dialog.tsx (confirmación de baja lógica de catálogos)
Reutiliza Dialog, Button, Table, Chip, Alert, TextField, Select y el estilo de
los componentes de inventario/ventas. No copies el archivo completo de
CafeTostado; extrae solo los patrones necesarios.

Formulario de compra:
- Caficultor activo, fecha de compra, tipo de compra activo, peso inicial.
- Cargar el precio vigente con GET /api/v1/compras/precios/vigente?fecha=...
  al cambiar la fecha. Mostrar precio por carga y equivalente por kg.
- Si no hay precio vigente, mostrar advertencia y deshabilitar el registro.
- Selección múltiple de incentivos activos, con modalidad y valor visibles.
- Preview de liquidación: valor base, cada incentivo, total a pagar.
- Enviar POST /api/v1/compras con incentivoIds y mostrar el resultado del
  servidor; no confiar solo en el cálculo del navegador.
- Al crear, refrescar la lista y mostrar éxito.

Catálogos:
- Caficultores: CRUD, identificación única, estado, baja lógica.
- Tipos: código, nombre, requiere secado, estado.
- Precios: fecha de vigencia, precio por carga, estado. Mostrar equivalente por
  kg. No permitir duplicar fecha.
- Incentivos: código, nombre, modalidad, valor, estado. Mostrar “fijo por kg” o
  “% sobre valor base”.
- Respetar permisos Ver/Crear/Editar/Eliminar en botones y acciones.

Traducciones:
- Agregar claves en Portal/messages/es.json, en.json, fr.json y pt.json.
- Namespace `compras`, más `navigation.compras` y `navigation.comprasCafe`.
- No dejar textos en español hardcodeados en el JSX.
- Reutiliza `fields` cuando exista una etiqueta equivalente; agrega solo las
  nuevas.

Validación:
- npm run type-check
- npm run lint
- npm test
- npm run build

Criterios de aceptación:
- La página carga y respeta permisos.
- Se puede crear una compra y ver su liquidación.
- Los catálogos se pueden administrar.
- Las cuatro traducciones están completas para las claves nuevas.
- No se implementa aún el detalle ni el secado.
```

### Prompt 6 — Portal: detalle, secado y trazabilidad

**Depende de:** Prompt 5.
**No incluye:** cambios de backend.

```text
Completa la experiencia de detalle, secado y trazabilidad del módulo de compras
en el Portal. Aplica el contexto común de DOCS/PROMPTS-COMPRAS-CAFE.md y
reutiliza la página y los componentes creados en el Prompt 5.

Objetivo:
- Detalle completo de una compra.
- Registro de secado con cálculo de reducción.
- Línea de tiempo de trazabilidad.
- Traducciones es/en/fr/pt.

Componentes:
- Portal/src/components/compras/compra-cafe-detalle-dialog.tsx
- Portal/src/components/compras/secado-dialog.tsx
- Ajustes mínimos en Portal/src/app/compras/cafe/page.tsx para abrir el detalle
  y refrescar tras el secado.

Detalle:
- Encabezado: número, fecha, estado, caficultor (snapshot), tipo (snapshot),
  requiere secado.
- Liquidación: peso inicial, precio por carga aplicado, peso de carga aplicado,
  valor base, tabla de incentivos con modalidad/valor aplicado/monto, valor de
  incentivos y total a pagar.
- Secado: si existe, mostrar fecha de recolección, fecha de pesaje final, peso
  final, reducción en kg y porcentaje, observación y usuario.
- Si el tipo requiere secado y no existe, mostrar botón “Registrar secado” solo
  con permiso Compras.Secado:Crear.
- Si el tipo no requiere secado, mostrar “No requiere secado”.
- Trazabilidad: lista cronológica de eventos (Registro, SecadoRegistrado) con
  fecha, descripción y usuario. No inventar eventos que el backend no devuelva.

Formulario de secado:
- Fecha de recolección, fecha de pesaje final (por defecto hoy), peso final,
  observación.
- Preview de reducción kg y porcentaje usando calcularReduccionSecado.
- Validar peso final > 0 y <= peso inicial; fechas no futuras y pesaje >=
  recolección.
- Enviar POST /api/v1/compras/{id}/secado.
- Al éxito, cerrar el diálogo, refrescar el detalle y la lista, y mostrar mensaje.
- No permitir registrar dos veces; el backend también lo valida.

Traducciones:
- Agregar todas las claves nuevas de detalle/secado/trazabilidad en es, en, fr y
  pt. Mantén consistencia con las claves del Prompt 5.
- Formatea moneda, kg y porcentaje con los helpers de lib/compras/cafe.ts.

Pruebas y validación:
- Agrega pruebas de helpers si el Prompt 4 no cubrió algún caso.
- npm run type-check
- npm run lint
- npm test
- npm run build

Criterios de aceptación:
- El detalle muestra snapshots y no valores actuales de catálogos.
- El secado calcula y muestra la reducción.
- El pago no cambia después del secado.
- La trazabilidad se ve en orden.
- Los permisos ocultan acciones no autorizadas.
- Las cuatro traducciones están completas.
```

### Prompt 7 — Documentación, script SQL y validación integral

**Depende de:** Prompts 1 a 6.

```text
Cierra el módulo de compras de café con documentación, script SQL y validación
integral. Aplica el contexto común de DOCS/PROMPTS-COMPRAS-CAFE.md.

Objetivo:
- Actualizar la documentación del repositorio.
- Regenerar el script idempotente de SQL Server.
- Ejecutar toda la validación del backend y del frontend.
- Corregir solo errores relacionados con este módulo.

Documentación:
- README.md: agregar Compras a la tabla de módulos y a la descripción de alcance.
- server/api/README.md: mencionar CaficultorService, CompraCafeCatalogoService y
  CompraCafeService, y los nuevos repositorios.
- DOCS/MANUAL_USUARIO_SISTEMA.md: nueva sección “Compras de café (materia prima)”
  con el flujo: crear caficultor, configurar tipos, precio de carga, incentivos,
  registrar compra, consultar liquidación, registrar secado y revisar
  trazabilidad. Incluir la regla de 125 kg y que el secado no recalcula el pago.
- Si existe una guía de pruebas manuales o smoke, agregar los pasos del módulo.
- No reescribas documentación no relacionada.

Script SQL:
- Desde server/api, regenerar el script oficial:
  dotnet ef migrations script --idempotent
  --project ProyectoCafe.Infrastructure
  --startup-project ProyectoCafe.API
  --output ..\..\tools\sqlserver-migrate-current.sql
- No editar el archivo generado a mano.
- Verificar que el script incluya el esquema Compras y las tablas nuevas.
- Ejecutar las pruebas de migración existentes.

Validación completa:
- Backend:
  dotnet build ProyectoCafe.sln --configuration Release -warnaserror
  dotnet test ProyectoCafe.sln --configuration Release
- Frontend:
  npm ci (solo si hace falta)
  npm run lint
  npm run type-check
  npm test
  npm run build
- Revisar que no haya warnings de TypeScript/ESLint ni pruebas omitidas por
  filtros.
- Si algo falla por una causa no relacionada con el módulo, no lo ocultes:
  informa el fallo y diferencia claramente lo causado por este cambio.

Criterios de aceptación:
- Documentación actualizada y coherente con la implementación real.
- Script SQL idempotente regenerado.
- Build, pruebas, lint, type-check y build del Portal en verde.
- Informe final con archivos modificados, comandos ejecutados y resultados.
```

## 6. Dependencias y orden

```text
Prompt 1 (Domain + EF + migración)
   └── Prompt 2 (Application + repositorios + reglas)
          └── Prompt 3 (API + permisos + pruebas de endpoints)
                 └── Prompt 4 (Portal: tipos/cálculos/rutas)
                        └── Prompt 5 (Portal: catálogos + registro)
                               └── Prompt 6 (Portal: detalle + secado + trazabilidad)
                                      └── Prompt 7 (Documentación + SQL + validación)
```

Cada prompt debe ejecutarse sobre el resultado del anterior, en la misma rama de
trabajo. Se recomienda un commit por prompt para aislar cambios y facilitar la
revisión. Si una sesión detecta que el prompt anterior quedó incompleto, debe
corregirlo de forma mínima antes de continuar, sin rediseñar el módulo.

## 7. Checklist funcional final

- [ ] Un caficultor se registra, edita, inactiva y elimina lógicamente.
- [ ] Se configuran tipos seco/lavado/oreado y su bandera de secado.
- [ ] Se configura el precio de la carga por fecha de vigencia.
- [ ] Se configuran incentivos fijos por kg y porcentuales.
- [ ] Una compra toma el precio vigente de la fecha y lo congela.
- [ ] El valor base usa 125 kg por carga.
- [ ] Se seleccionan varios incentivos y cada uno se calcula sobre el valor base.
- [ ] El total a pagar es la suma de valor base e incentivos.
- [ ] Una compra lavada/oreada queda pendiente de secado.
- [ ] Un tipo seco no permite registrar secado.
- [ ] El secado registra fecha de recolección, peso final y calcula reducción.
- [ ] El pago no cambia después del secado.
- [ ] El detalle conserva snapshots aunque cambien los catálogos.
- [ ] La trazabilidad muestra registro y secado en orden.
- [ ] Los permisos se respetan en API y Portal.
- [ ] Las traducciones es/en/fr/pt están completas.
- [ ] No se creó inventario de café verde ni se tocó `LoteCafeExistencia`.
- [ ] Build, pruebas, lint, type-check y build del Portal pasan.
