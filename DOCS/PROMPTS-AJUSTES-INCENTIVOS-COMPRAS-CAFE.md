# Prompts — Incentivos y tipos en Compras de café

Cada bloque es independiente y se puede copiar tal cual en una sesión nueva.
Ejecutarlos en este orden:

| Orden | Prompt | Depende de |
| --- | --- | --- |
| 1 | Backend: retirar valor adicional por kg | — |
| 2 | Backend: incentivo único manual | 1 |
| 3 | Portal: retirar valor adicional por kg | 1 |
| 4 | Portal: incentivo único manual | 2 y 3 |
| 5 | Documentación, SQL y validación | 1 a 4 |

## Prompt 1 — Backend: retirar valor adicional por kg

```text
Trabaja en C:\ProyectoCafe, módulo de compras de café (/compras/cafe).
Arquitectura .NET por capas: Domain, Application, Infrastructure y API. Una carga
de café son 125 kg. Las compras son inmutables y el secado no recalcula el pago.
No toques Administración, Inventario ni Ventas.

Tarea: eliminar el valor adicional por kilogramo de los tipos de compra y de la
liquidación. No retires todavía el catálogo de incentivos ni cambies el Portal.

Backend:
1. Domain/Entities/TipoCompraCafe.cs: elimina ValorAdicionalPorKg. Conserva
   PorcentajePrecioCarga.
2. Domain/Entities/CompraCafe.cs: elimina ValorAdicionalPorKgAplicado.
3. Domain/Rules/CompraCafeReglas.cs: cambia la firma a
   CalcularValorBase(pesoKg, precioCarga, porcentajePrecioCarga) y calcula:
   RedondearMoneda(pesoKg / 125 * precioCarga * porcentajePrecioCarga / 100).
   Conserva el redondeo AwayFromZero y no dupliques la fórmula.
4. DTOs ComprasCafeDtos.cs:
   - quita ValorAdicionalPorKg de UpsertTipoCompraCafeRequest y TipoCompraCafeDto;
   - quita ValorAdicionalPorKgAplicado de CompraCafeResumenDto y
     CompraCafeDetalleDto.
5. CompraCafeCatalogoService.cs: elimina validación, asignación, normalización y
   mapeo de ValorAdicionalPorKg.
6. CompraCafeService.cs: llama a la nueva firma y elimina el snapshot y el mapeo
   de ValorAdicionalPorKgAplicado.
7. ProyectoCafeDbContext.cs: elimina configuración y check constraints
   CK_Compras_TiposCompraCafe_ValorAdicionalPorKg y
   CK_Compras_ComprasCafe_ValorAdicionalPorKgAplicado. No toques incentivos.
8. Genera la migración desde server/api:
   dotnet ef migrations add RetirarValorAdicionalPorKgCompra --project ProyectoCafe.Infrastructure --startup-project ProyectoCafe.API
   Revisa que elimine los constraints antes de las columnas. No recalcules
   ValorBase, ValorIncentivos ni TotalPagar de compras existentes. No edites el
   snapshot del modelo a mano.

Pruebas:
- ComprasCafeModelTests.cs: actualiza las llamadas a CalcularValorBase; elimina
  casos y aserciones del valor adicional; conserva redondeo e incentivos.
- ComprasCafeServiceTests.cs: quita el parámetro del seed y los snapshots;
  convierte los casos de valor adicional a porcentaje sin adicional y ajusta
  importes.
- ComprasCafeEndpointTests.cs: quita valorAdicionalPorKg de helpers, cuerpos PUT
  y aserciones.
- No toques pruebas del Portal.

Validación:
dotnet build ProyectoCafe.sln --configuration Release -warnaserror
dotnet test ProyectoCafe.sln --configuration Release --filter ComprasCafe

Aceptación: no quedan referencias a ValorAdicionalPorKg ni
ValorAdicionalPorKgAplicado; la fórmula usa solo peso, precio y porcentaje; la
migración no recalcula compras; el catálogo de incentivos sigue igual.
```

## Prompt 2 — Backend: incentivo único manual

```text
Trabaja en C:\ProyectoCafe, módulo de compras de café. Arquitectura .NET por
capas: Domain, Application, Infrastructure y API. Una carga son 125 kg. Las
compras son inmutables y el secado no recalcula el pago. No toques
Administración, Inventario ni Ventas.

Asume que ya se ejecutó el Prompt 1: el valor adicional por kg ya no existe y la
fórmula es redondear2(pesoKg / 125 * precioCarga * porcentaje / 100).

Tarea: retirar el catálogo de incentivos y permitir como máximo un incentivo
opcional por compra, con modalidad y valor manuales.

Decisiones:
- Modalidades existentes: ValorFijoPorKg y PorcentajeSobreValorBase. Conserva el
  enum ModalidadIncentivoCompraCafe.
- Incentivo opcional y máximo uno.
- Porcentaje sobre el ValorBase, sin cascada. Fijo sobre PesoInicialKg.
- Se conserva la tabla ComprasCafeIncentivos con modalidad, valor y monto, sin
  FK al catálogo, con máximo una fila por compra.
- La limpieza histórica está aprobada: se borran las filas de incentivos
  aplicados, pero no se recalculan ValorBase, ValorIncentivos ni TotalPagar.

Backend:
1. Elimina Domain/Entities/IncentivoCompraCafe.cs,
   IIncentivoCompraCafeRepository.cs e IncentivoCompraCafeRepository.cs.
2. CompraCafeIncentivo.cs: conserva Id, CompraCafeId, CompraCafe,
   ModalidadAplicada, ValorAplicado y MontoCalculado; elimina
   IncentivoCompraCafeId, la navegación, CodigoAplicado y NombreAplicado.
3. ComprasCafeDtos.cs:
   - elimina UpsertIncentivoCompraCafeRequest e IncentivoCompraCafeDto;
   - agrega CreateCompraCafeIncentivoRequest { Modalidad, Valor? };
   - en CreateCompraCafeRequest reemplaza IncentivoIds por
     CreateCompraCafeIncentivoRequest? Incentivo;
   - en CompraCafeIncentivoDto quita id de catálogo, código y nombre;
   - conserva CompraCafeDetalleDto.Incentivos como lista de 0 o 1 elementos.
4. CompraCafeCatalogoService.cs: quita la dependencia de incentivos y todos sus
   métodos, validaciones, normalización y mapeo.
5. CompraCafeService.cs:
   - quita la dependencia y la búsqueda de incentivos;
   - actualiza TryNormalizeCreate y CompraNormalizada para el incentivo opcional;
   - si Incentivo es null: sin incentivo y ValorIncentivos = 0;
   - si existe: modalidad válida, valor requerido, > 0, máximo 4 decimales y,
     para porcentaje, <= 100;
   - claves de error: "Incentivo.Modalidad" e "Incentivo.Valor";
   - calcula un solo monto con CalcularMontoIncentivo, crea como máximo una fila
     y elimina la validación de duplicados.
6. CompraCafeRepository.cs: quita ThenInclude(IncentivoCompraCafe).
7. ServiceCollectionExtensions.cs: quita el registro del repositorio.
8. ProyectoCafeDbContext.cs:
   - quita DbSet y configuración de IncentivoCompraCafe;
   - en CompraCafeIncentivo quita la FK y las columnas de catálogo;
   - reemplaza el único (CompraCafeId, IncentivoCompraCafeId) por un único
     UQ_Compras_ComprasCafeIncentivos_CompraCafeId sobre CompraCafeId.
9. ComprasCafeEndpoints.cs: elimina MapIncentivos y su llamado.
10. Permissions.cs: elimina ComprasIncentivos de constantes y Modulos.All.
11. Genera la migración desde server/api:
    dotnet ef migrations add IncentivoUnicoManualCompra --project ProyectoCafe.Infrastructure --startup-project ProyectoCafe.API
    Ajusta Up en este orden:
    a. DELETE FROM Compras.ComprasCafeIncentivos;
    b. quita FK hacia IncentivosCompraCafe;
    c. quita índices del catálogo;
    d. quita columnas IncentivoCompraCafeId, CodigoAplicado y NombreAplicado;
    e. agrega el único por CompraCafeId;
    f. elimina la tabla IncentivosCompraCafe.
    No recalcules importes históricos ni edites el snapshot a mano.

Pruebas:
- ComprasCafeModelTests.cs: quita el catálogo de mapeo, índices, precisión y
  constraints; ajusta la persistencia a un solo CompraCafeIncentivo; verifica el
  único por CompraCafeId y la FK solo a CompraCafe.
- ComprasCafeServiceTests.cs: quita incentivos del seed y del helper; ajusta
  CompraRequest al incentivo opcional; cubre sin incentivo, fijo, porcentual,
  valor nulo/cero/negativo, modalidad inválida, porcentaje > 100 y decimales;
  elimina duplicados, inactivos y dos incentivos; ajusta totales.
- ComprasCafeEndpointTests.cs: quita permisos de incentivos y el CRUD de
  incentivos; agrega prueba de que /api/v1/compras/incentivos no existe; ajusta
  PostCompraAsync y CreateCompraAsync; cubre sin incentivo, fijo, porcentual e
  inválido.
- AuthorizationEndpointTests.cs: quita ComprasIncentivos de la lista esperada.
- PermissionCatalogEndpointTests.cs: quita Compras.Incentivos, cambia el conteo
  de 19 a 18 y elimina su aserción de acciones.

Validación:
dotnet build ProyectoCafe.sln --configuration Release -warnaserror
dotnet test ProyectoCafe.sln --configuration Release --filter ComprasCafe
dotnet test ProyectoCafe.sln --configuration Release --filter PermissionCatalog
dotnet test ProyectoCafe.sln --configuration Release --filter Authorization

Aceptación: no existe el catálogo, /incentivos ni Compras.Incentivos; la compra
acepta cero o un incentivo manual; ComprasCafeIncentivos admite una fila por
compra; build y pruebas pasan. No modifiques el Portal.
```

## Prompt 3 — Portal: retirar valor adicional por kg

```text
Trabaja en C:\ProyectoCafe\Portal, módulo /compras/cafe. Next.js + MUI +
TypeScript. Una carga son 125 kg. Las compras son inmutables y el secado no
recalcula el pago. No toques otros módulos.

Asume que ya se ejecutó el Prompt 1: el backend ya no envía ni acepta
valorAdicionalPorKg.

Tarea: retirar el valor adicional por kg de tipos, liquidación y detalle. No
toques todavía la pestaña ni la selección de incentivos.

Cambios:
1. src/lib/compras/cafe.ts: quita valorAdicionalPorKg de TipoCompraCafe y
   valorAdicionalPorKgAplicado de CompraCafeResumen/Detalle. Cambia
   calcularValorBase(pesoKg, precioCarga, porcentajePrecioCarga) y calcula
   pesoKg / 125 * precioCarga * porcentaje / 100 con redondeo a 2 decimales.
   Quita el campo de CalcularLiquidacionCompraInput.
2. src/lib/compras/catalogos.ts: quita valorAdicionalPorKg de formularios,
   errores, payload, validación, fila y CatalogoCompraCafeRow. Elimina los
   errores invalidAdditionalValue y additionalValueTooManyDecimals. Conserva el
   porcentaje.
3. compra-catalogo-dialog.tsx: quita estado, inicialización, campo y mensajes del
   valor adicional. Conserva porcentaje, RequiereSecado y estado.
4. compra-catalogo-panel.tsx: quita la columna de valor adicional y sus imports
   sin uso. Conserva la rama de incentivos.
5. compra-cafe-form-dialog.tsx: no pases valorAdicionalPorKg a la liquidación.
   La condición del tipo debe mostrar solo el porcentaje.
6. compra-cafe-detalle-dialog.tsx: quita el BoxInfo de valor adicional aplicado.
7. messages/{es,en,fr,pt}.json: elimina valorAdicionalPorKg,
   valorAdicionalPorKgHelp/Required/Invalid/TooManyDecimals y
   detailAppliedAdditionalValuePerKg. Actualiza tipoCondicionPreview para
   mencionar solo el porcentaje. Aplica los cuatro idiomas.
8. Pruebas compras-cafe.test.ts: usa la nueva firma y quita el caso 50 % + 500.
   compras-catalogos.test.ts: quita fixture, pruebas, payload y fila del valor
   adicional. No cambies compras-operations.test.ts.

Validación:
npm run type-check
npm run lint
npm test
npm run build

Aceptación: no quedan referencias a valorAdicionalPorKg en el Portal; tipos,
preview y detalle usan solo el porcentaje; el catálogo de incentivos sigue
funcionando; las cuatro traducciones están completas; validación en verde.
```

## Prompt 4 — Portal: incentivo único manual

```text
Trabaja en C:\ProyectoCafe\Portal, módulo /compras/cafe. Next.js + MUI +
TypeScript. Las compras son inmutables y el secado no recalcula el pago. No
toques otros módulos.

Asume que ya se ejecutaron los Prompts 2 y 3: el backend ya no tiene catálogo de
incentivos, la compra recibe un incentivo opcional con modalidad y valor, y el
valor adicional por kg ya no existe.

Tarea: eliminar la pestaña/catálogo de incentivos y permitir cero o un incentivo
manual en la compra.

Decisiones:
- Dos modalidades: ValorFijoPorKg y PorcentajeSobreValorBase.
- Incentivo opcional, máximo uno.
- Valor manual; porcentaje sobre el valor base; fijo sobre el peso inicial.
- Se elimina el permiso Compras.Incentivos.

Cambios:
1. src/lib/compras/cafe.ts:
   - elimina el tipo IncentivoCompraCafe;
   - CompraCafeIncentivo queda con id, modalidadAplicada, valorAplicado y monto;
   - CreateCompraCafePayload usa incentivo: { modalidad, valor } | null;
   - los tipos de liquidación usan un incentivo singular;
   - calcularLiquidacionCompra calcula 0 o un monto y suma al valor base.
2. src/lib/compras/catalogos.ts: elimina path, kind, formularios, validaciones,
   payload, fila y errores exclusivos de incentivos (invalidModality,
   valueRequired, valueInvalid). Conserva percentageTooHigh para el porcentaje
   del tipo.
3. src/lib/compras/operations.ts:
   - CompraCafeFormValues usa incentivoModalidad: '' | '1' | '2' e
     incentivoValor: string;
   - sin modalidad y sin valor es válido;
   - modalidad sin valor: requerido; valor sin modalidad: modalidad requerida;
   - valor inválido, > 4 decimales o porcentaje > 100 según modalidad;
   - buildCompraCafePayload envía incentivo null o { modalidad, valor }.
4. src/app/compras/cafe/page.tsx: quita tab, permisos, panel y prop de
   incentivos; canAccessCompras y canRegisterCompra no dependen de incentivos.
5. compra-catalogo-dialog.tsx, compra-catalogo-panel.tsx y
   compra-catalogo-delete-dialog.tsx: elimina toda la rama de incentivos y sus
   imports. Conserva caficultor, tipo y variedad.
6. compra-cafe-form-dialog.tsx:
   - quita carga/estado/lista de incentivos y la prop canLoadIncentivos;
   - agrega selector opcional de modalidad (vacío = sin incentivo) y campo de
     valor visible solo si hay modalidad;
   - valida y muestra el incentivo en el preview;
   - submitDisabled no depende de incentivos.
7. compra-cafe-detalle-dialog.tsx: tabla de incentivos con modalidad, valor
   aplicado y monto; elimina nombre y código.
8. navigation.ts y auth/route-access.ts: quita Compras.Incentivos.
9. messages/{es,en,fr,pt}.json: elimina tabIncentivos, incentivosTitle,
   incentivosCount, newIncentivo, noIncentivos, errorLoadingIncentivos,
   newIncentivoTitle, editIncentivoTitle, incentivoCreated, incentivoUpdated,
   incentivoDeleted, errorSavingIncentivo, deleteIncentivoTitle, modalidadHelp,
   incentiveFixedHelp, incentivePercentageHelp, valueRequired, valueInvalid,
   modalityInvalid, noActiveIncentivos, incentivosHelp,
   noIncentivosSeleccionados, incentivoInvalid, incentivoDuplicate y
   detailIncentiveName. Conserva incentivos, modalidad, valor,
   incentiveFixedPerKg, incentivePercentage y percentageTooHigh. Agrega claves
   para el incentivo opcional, modalidad, valor manual, ayudas y errores. Aplica
   los cuatro idiomas.
10. Pruebas:
    - compras-cafe.test.ts: liquidación singular; sin incentivo, fijo y
      porcentual; elimina varios incentivos.
    - compras-catalogos.test.ts: elimina todo lo de incentivos.
    - compras-operations.test.ts: cubre opcional, modalidad/valor requeridos,
      valor inválido, decimales y porcentaje > 100; verifica el payload.
    - navigation.test.ts y route-access.test.ts: quita Compras.Incentivos.

Validación:
npm run type-check
npm run lint
npm test
npm run build

Aceptación: la pestaña ya no existe; no quedan helpers, rutas, permisos ni textos
del catálogo; la compra permite cero o un incentivo manual; preview y detalle
muestran máximo uno; validación en verde.
```

## Prompt 5 — Documentación, SQL y validación integral

```text
Trabaja en C:\ProyectoCafe, módulo de compras de café. Asume que ya se ejecutaron
los Prompts 1 a 4.

Tarea: actualizar documentación, scripts SQL y ejecutar la validación completa.

Documentación:
1. README.md y server/api/README.md: quita referencias al catálogo de
   incentivos, al valor adicional por kg y a la selección múltiple. Describe las
   dos modalidades, el incentivo opcional único, el valor manual y la ausencia de
   /incentivos y Compras.Incentivos.
2. DOCS/MANUAL_USUARIO_SISTEMA.md: elimina configuración de incentivos y valor
   adicional; documenta tipos solo con porcentaje y secado; explica las dos
   modalidades, el valor manual y el cálculo sobre el valor base; actualiza
   ejemplos, permisos y notas de inmutabilidad y secado.
3. DOCS/LINEA-BASE-TRAZABILIDAD.md y DOCS/CIERRE-FASE-6-TRAZABILIDAD.md:
   actualiza solo fórmula, valor adicional, selección múltiple y permiso.
4. No modifiques DOCS/PROMPTS-COMPRAS-CAFE.md ni
   DOCS/PROMPTS-AJUSTES-COMPRAS-CAFE.md.

SQL:
1. Desde server/api regenera:
   dotnet ef migrations script --idempotent --project ProyectoCafe.Infrastructure --startup-project ProyectoCafe.API --output ..\..\tools\sqlserver-migrate-current.sql
   Verifica retiro de columnas/constraints, borrado de incentivos, retiro de la
   tabla del catálogo y nuevo único por CompraCafeId. No recalcules importes.
2. tools/sqlserver-reset-datos-operativos.sql: quita
   Compras.IncentivosCompraCafe del encabezado y de las listas; conserva
   ComprasCafeIncentivos como tabla operativa y TiposCompraCafe como catálogo.

Validación:
dotnet build ProyectoCafe.sln --configuration Release -warnaserror
dotnet test ProyectoCafe.sln --configuration Release
npm run lint
npm run type-check
npm test
npm run build

Revisa en código y documentación vigente que no queden:
IncentivoCompraCafe (entidad/tabla/repositorio), IncentivosCompraCafe,
Compras.Incentivos, incentivoIds, valorAdicionalPorKg,
ValorAdicionalPorKgAplicado, tabIncentivos o INCENTIVOS_COMPRA_CAFE_PATH.
No cuentes el enum ModalidadIncentivoCompraCafe. Verifica que es/en/fr/pt tengan
las mismas claves.

Aceptación: documentación coherente, scripts actualizados, sin referencias
obsoletas y backend/frontend en verde. Informa archivos modificados y comandos
ejecutados.
```
