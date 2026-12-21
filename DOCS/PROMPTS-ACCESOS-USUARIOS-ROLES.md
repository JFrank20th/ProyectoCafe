# Prompts de implementación — Administración de usuarios y roles

> **Uso:** ejecutar los prompts en orden, uno por sesión limpia de IA. Cada bloque
> está pensado para copiarse completo.
>
> **Rama:** trabajar sobre la rama actual ya actualizada. No cambiar de rama, no
> hacer `commit`, no hacer `stage`, no descartar cambios existentes del árbol de
> trabajo y no tocar cambios ajenos a la tarea.
>
> **Decisiones aprobadas:**
> - Se implementan las fases 1, 2 y 3 de la propuesta.
> - Permisos individuales: se puede **conceder y revocar**. Fórmula:
>   `(permisos de roles activos ∪ concesiones) − revocaciones`. La revocación
>   explícita prevalece.
> - Roles predefinidos protegidos y solo duplicables: `Admin`, `Supervisor`,
>   `Ventas`, `Compras`, `Inventario y costos`, `Consulta`. Se conserva el nombre
>   `Admin` existente; no se crea un segundo rol `Administrador`.
> - Las cuentas se crean desde Administración mediante **invitación con enlace de
>   un solo uso copiable**, sin servicio de correo. Se mantiene el auto-registro
>   público.
> - El rol legado `User` se conserva sin cambios como rol personalizado.

## Orden y dependencias

| # | Prompt | Depende de |
| --- | --- | --- |
| 1 | Backend — Roles predefinidos, duplicado y salvaguardas | — |
| 2 | Backend — Excepciones individuales y permisos efectivos | 1 |
| 3 | Backend — Invitaciones, alta y activación con acceso | 1, 2 |
| 4 | Portal — Editor de roles en matriz, plantillas y duplicado | 1 |
| 5 | Portal — Usuarios, ajustes individuales e invitaciones | 2, 3, 4 |
| 6 | Fase 3 — Auditoría, revisión de accesos y catálogo | 1–5 |
| 7 | QA final y documentación | 1–6 |

---

## Prompt 1 — Backend: roles predefinidos, duplicado y salvaguardas

````markdown
# PROMPT 1 — Backend: roles predefinidos, duplicado y salvaguardas

Trabajas en `C:\ProyectoCafe` sobre la rama actual ya actualizada. No cambies de rama, no hagas commit, no hagas stage y no descartes cambios existentes. Implementa solo esta tarea. No agregues mocks ni datos demo. Sigue los patrones existentes de Domain, Application, Infrastructure, API y pruebas.

## Contexto

- El modelo actual es `Usuario → UsuariosRoles → Rol → RolesPermisos (Modulo, Accion)`.
- La API expone 22 módulos y 69 permisos; el catálogo se construye desde los endpoints protegidos (`PermissionCatalogService`).
- Hoy solo se siembran `Admin` y `User`. `Admin` recibe todos los permisos del catálogo al iniciar (`SecurityBootstrapHostedService` / `SecurityBootstrapStore`). `User` no tiene permisos.
- `UpdateUserRolesAsync` ignora silenciosamente roles inexistentes o inactivos y no existe protección del último administrador.
- Archivos clave: `server/api/ProyectoCafe.Application/Services/AdministrationService.cs`, `ProyectoCafe.API/Endpoints/AdminEndpoints.cs`, `ProyectoCafe.Infrastructure/Repositories/{UsuarioRepository,RolRepository,SecurityBootstrapStore}.cs`, `ProyectoCafe.Infrastructure/Data/ProyectoCafeDbContext.cs`, `ProyectoCafe.Domain/Entities/{Rol,Usuario}.cs`, DTOs de `Application/DTOs/Administration`.

## Objetivo

Agregar roles predefinidos protegidos, duplicado de roles, conteo de usuarios por rol, validación estricta de roles asignados y salvaguarda del último administrador activo, sin romper los endpoints actuales.

## Instrucciones

1. **Modelo y migración**
   - Agrega `EsPredefinido` (`bool`, default `false`) a `Rol`.
   - Agrega la columna/tabla mediante migración EF y actualiza `ProyectoCafeDbContextModelSnapshot`; configura la entidad en `ProyectoCafeDbContext`.

2. **Roles predefinidos**
   - Siembra de forma idempotente, solo si el rol no existe por nombre, estas plantillas activas con `EsPredefinido = true`:
     - `Admin`: todos los permisos del catálogo (conserva el comportamiento actual de completar permisos faltantes al iniciar).
     - `Supervisor`: todos los permisos del catálogo cuyo módulo no empiece por `Administracion.`, excepto la acción `Eliminar`.
     - `Ventas`: todos los permisos de módulos que empiecen por `Ventas.`.
     - `Compras`: todos los permisos de módulos que empiecen por `Compras.`.
     - `Inventario y costos`: todos los permisos de módulos que empiecen por `Inventario.` o `Costos.`.
     - `Consulta`: `Ver` en todos los módulos que no empiecen por `Administracion.` y que tengan esa acción.
   - Calcula los permisos desde el catálogo real; no inventes claves.
   - El `Admin` existente se marca como predefinido. `User` no se toca.
   - Si ya existe un rol personalizado con el nombre de una plantilla distinta de `Admin`, no sobrescribas sus permisos ni lo marques predefinido; registra una advertencia.
   - Los roles predefinidos no se pueden editar por `PUT /api/v1/admin/roles/{id}`, ni eliminar, ni modificar permisos por `PUT /api/v1/admin/roles/{id}/permissions`. Responde `409 Conflict` con detalle claro. `GET` de permisos sigue permitido.

3. **DTO y listado**
   - Agrega a `RoleDto`: `EsPredefinido` y `UsuariosActivosCount` (usuarios en estado activo con ese rol, sin contar eliminados/inactivos).
   - Mantén compatibilidad con los campos actuales.

4. **Duplicar rol**
   - Agrega `POST /api/v1/admin/roles/{id:int}/duplicate` con body `{ "nombre": string, "descripcion": string | null }`.
   - Requiere `Administracion.Roles:Crear` y `Administracion.Permisos:Editar`.
   - Crea un rol activo personalizado (`EsPredefinido = false`) copiando los permisos vigentes del rol origen (puede ser predefinido o personalizado, no eliminado), filtrando claves válidas del catálogo.
   - Valida nombre requerido, longitud máxima 50 y unicidad; devuelve `201` con `{ "rolId": number }`.

5. **Validación de roles de usuario**
   - En `UpdateUserRolesAsync`, si el request contiene nombres inexistentes, inactivos o eliminados, devuelve validación `400` con mensaje claro. La comparación es case-insensitive y sin duplicados. Lista vacía sigue permitida salvo la regla del punto 6.
   - No cambies el contrato del endpoint `PUT /api/v1/admin/users/{id}/roles`.

6. **Último administrador activo**
   - Impide desactivar o eliminar al último usuario activo que tenga el rol activo `Admin` (`409 Conflict`).
   - Impide que `UpdateUserRolesAsync` quite `Admin` al último administrador activo (`409 Conflict`).
   - Un administrador puede quitarse el rol si queda otro administrador activo.

7. **Pruebas**
   - Cubre siembra idempotente de las seis plantillas, permisos esperados, protección de predefinidos, duplicado (incluidos permisos copiados y validaciones), rechazo de roles inválidos, salvaguarda del último admin y conteo de usuarios activos.
   - Ajusta pruebas existentes que se rompan por nuevos campos o roles sembrados.
   - Ejecuta en `server/api`:
     - `dotnet build ProyectoCafe.sln --configuration Release -warnaserror`
     - `dotnet test ProyectoCafe.sln --configuration Release --filter "PermissionCatalog|Authorization|Administration"`
     - y luego `dotnet test ProyectoCafe.sln --configuration Release` si el tiempo lo permite.
   - No modifiques el Portal.
````

---

## Prompt 2 — Backend: excepciones individuales y permisos efectivos

````markdown
# PROMPT 2 — Backend: excepciones individuales y permisos efectivos

Trabajas en `C:\ProyectoCafe` sobre la rama actual ya actualizada. No cambies de rama, no hagas commit, no hagas stage y no descartes cambios existentes. Implementa solo esta tarea. No agregues mocks ni datos demo. Sigue los patrones existentes.

## Contexto

- Los prompts anteriores ya agregaron `EsPredefinido`, roles predefinidos protegidos, duplicado, validación de roles y salvaguarda del último administrador.
- Hoy los permisos efectivos son solo la unión de permisos de roles activos (`UsuarioRepository.HasPermissionAsync` y `GetActivePermissionPoliciesAsync`). No existen ajustes por usuario.
- La autorización usa `HasPermissionAsync`; login, `/me` y refresh usan `GetActivePermissionPoliciesAsync`.

## Objetivo

Implementar excepciones de permisos por usuario con precedencia de revocación, exponer API para consultar/editar el acceso de un usuario y asegurar que la autorización y la sesión usen los mismos permisos efectivos.

## Regla de negocio

`Permisos efectivos = (unión de permisos de roles activos ∪ excepciones Permitido=true) − excepciones Permitido=false`.

Una revocación explícita prevalece aunque otro rol otorgue el permiso. Los roles inactivos/eliminados no aportan permisos. Las excepciones pueden existir aunque el usuario no tenga roles.

## Instrucciones

1. **Modelo y migración**
   - Crea la entidad `ExcepcionPermisoUsuario` con: `UsuarioId`, `Modulo` (máx. 120), `Accion` (máx. 12), `Permitido` (`bool`).
   - Tabla `Seguridad.ExcepcionesPermisosUsuario`, PK compuesta `(UsuarioId, Modulo, Accion)`, FK a `Usuarios` con borrado en cascada.
   - Configura en `ProyectoCafeDbContext`, agrega DbSet, crea migración EF y actualiza el snapshot.

2. **Evaluación efectiva**
   - Actualiza `HasPermissionAsync` y `GetActivePermissionPoliciesAsync` en `UsuarioRepository` para aplicar la fórmula anterior. Ambos métodos deben coincidir siempre.
   - Mantén el formato actual de políticas `perm:Modulo:Accion` en la sesión.
   - Asegura que login, refresh, `/me` y `PermissionAuthorizationHandler` reflejen automáticamente las excepciones sin cambios adicionales de contrato.

3. **DTO y repositorio**
   - Agrega a `UserDto` el campo `AjustesCount` (cantidad de excepciones registradas del usuario) y calculalo en `GetUsersAsync`.
   - Agrega las abstracciones/implementaciones necesarias para listar y reemplazar excepciones de un usuario y consultar roles activos con sus permisos. Respeta la arquitectura Application/Infrastructure existente.

4. **Endpoints (todos bajo `/api/v1/admin`)**
   - `GET /users/access-options` — requiere `Administracion.Usuarios:Ver`. Devuelve:
     `{ "roles": [{ "rolId", "nombre", "descripcion", "esPredefinido", "permisos": [{ "modulo", "accion" }] }], "catalogo": [{ "modulo", "acciones": ["Ver", ...] }] }`.
     Incluye solo roles activos, ordenados por nombre, con permisos filtrados al catálogo vigente.
   - `GET /users/{id:int}/access` — requiere `Administracion.Usuarios:Ver`. Devuelve:
     `{ "usuarioId", "roles": string[], "excepciones": [{ "modulo", "accion", "permitido" }], "permisosHeredados": [...], "permisosConcedidos": [...], "permisosRevocados": [...], "permisosEfectivos": [...] }`.
     `404` si el usuario no existe o está eliminado. Los permisos son objetos `{ modulo, accion }`.
   - `PUT /users/{id:int}/access` — requiere `Administracion.Usuarios:Editar`. Body:
     `{ "roles": string[], "excepciones": [{ "modulo", "accion", "permitido": bool }] }`.
     Reemplaza roles y excepciones del usuario en una sola operación. Valida: usuario no eliminado; roles activos existentes (misma validación estricta del prompt 1); excepciones con claves válidas del catálogo y sin claves duplicadas; aplica la salvaguarda del último administrador si cambian los roles. Devuelve `204` o errores `400/404/409`.
   - `PUT /users/{id:int}/roles` debe seguir funcionando y preservar las excepciones existentes.

5. **Pruebas**
   - Cubre: permiso extra sin rol; revocación prevalece sobre uno o varios roles; retirar excepción restaura el permiso heredado; sesión (`/me` o login) devuelve permisos efectivos correctos; `ajustesCount`; `GET` de opciones/access; `PUT` de access atómico; validaciones de claves/roles; endpoint de roles preserva excepciones; último admin sigue protegido.
   - Ejecuta en `server/api`:
     - `dotnet build ProyectoCafe.sln --configuration Release -warnaserror`
     - `dotnet test ProyectoCafe.sln --configuration Release --filter "Administration|Authorization|AuthSession"`
     - y luego `dotnet test ProyectoCafe.sln --configuration Release` si el tiempo lo permite.
   - No modifiques el Portal.
````

---

## Prompt 3 — Backend: invitaciones, alta y activación con acceso

````markdown
# PROMPT 3 — Backend: invitaciones, alta y activación con acceso

Trabajas en `C:\ProyectoCafe` sobre la rama actual ya actualizada. No cambies de rama, no hagas commit, no hagas stage y no descartes cambios existentes. Implementa solo esta tarea. No agregues mocks ni datos demo. Sigue los patrones existentes.

## Contexto

- Hoy las cuentas solo nacen por `POST /api/v1/auth/register` y quedan `PendienteActivacion`. El administrador debe activarlas y luego asignar roles/ajustes en acciones separadas.
- Los prompts 1 y 2 ya implementaron roles predefinidos, validación de roles, último administrador, excepciones individuales, `GET /users/access-options`, `GET /users/{id}/access` y `PUT /users/{id}/access`.
- Se aprobó agregar alta por invitación desde Administración con enlace de un solo uso copiable, sin correo, manteniendo el auto-registro público.
- Los endpoints públicos de autenticación están en `AuthEndpoints.cs`; `AuthenticationService.RegisterAsync` valida email, nombre y contraseña (8 a 100 caracteres, sin espacios extremos).

## Objetivo

Permitir que un administrador invite usuarios con roles y excepciones preconfigurados, que la persona acepte la invitación creando su contraseña y quede activa, y que la activación de cuentas pendientes pueda guardar estado y acceso en una sola operación.

## Instrucciones

1. **Permiso de creación**
   - Protege el endpoint de crear invitación con el permiso existente `Administracion.Usuarios:Crear` (`Permissions.Actions.Crear`). Esto agrega la acción `Crear` al módulo `Administracion.Usuarios` del catálogo.
   - Actualiza pruebas del catálogo (`PermissionCatalogEndpointTests` y afines) y cualquier expectativa de acciones del módulo.

2. **Modelo y migración**
   - Crea `InvitacionUsuario`: `InvitacionUsuarioId`, `Email`, `EmailNormalizado`, `Nombre`, `TokenHash`, `CreadoEn`, `ExpiraEn`, `UsadoEn?`, `CanceladaEn?`, `UsuarioId?`.
   - Tablas hijas para el acceso preconfigurado: roles (`InvitacionUsuarioRol`) y excepciones (`InvitacionUsuarioPermiso` con `Modulo`, `Accion`, `Permitido`).
   - Token aleatorio criptográfico de 32 bytes en formato URL-safe; guarda solo su hash SHA-256 (índice único). Expira en 72 horas.
   - Configura en `ProyectoCafeDbContext`, agrega DbSet, crea migración EF y actualiza el snapshot.

3. **Endpoints de administración**
   - `POST /api/v1/admin/users/invitations` — requiere `Administracion.Usuarios:Crear`.
     Body: `{ "email", "name", "roles": string[], "excepciones": [{ "modulo", "accion", "permitido": bool }] }`.
     Valida email y nombre, que el email no exista entre usuarios no eliminados ni tenga otra invitación pendiente vigente, roles activos, excepciones válidas y sin duplicados. Crea la invitación. Devuelve `201` con `{ "invitacionId", "email", "expiraEn", "token" }`; el token plano solo se devuelve aquí.
   - `GET /api/v1/admin/users/invitations` — requiere `Administracion.Usuarios:Ver`.
     Lista invitaciones con `{ invitacionId, email, name, roles, estado, creadoEn, expiraEn, usadoEn }`; `estado` calculado: `Pendiente`, `Expirada`, `Aceptada` o `Cancelada`. Nunca devuelve el token.
   - `DELETE /api/v1/admin/users/invitations/{id:int}` — requiere `Administracion.Usuarios:Editar`.
     Cancela una invitación pendiente (`CanceladaEn`). Si ya fue usada, cancelada o no existe, responde `409/404` según corresponda.
   - `POST /api/v1/admin/users/{id:int}/activate-with-access` — requiere `Administracion.Usuarios:Editar`.
     Body igual a `PUT /users/{id}/access`: `{ "roles": string[], "excepciones": [...] }`.
     En una sola operación valida y guarda estado `Activo`, roles y excepciones. Rechaza usuarios eliminados o ya activos según criterio claro (`409`). Mantén funcionando `POST /users/{id}/activate` sin cambios de contrato.

4. **Endpoints públicos de invitación (anónimos)**
   - `GET /api/v1/auth/invitations/{token}` — si la invitación está pendiente y vigente devuelve `{ "email", "name", "expiraEn" }`; si no existe, expiró, fue usada o cancelada devuelve `404`.
   - `POST /api/v1/auth/invitations/{token}/accept` — body `{ "password": "..." }`.
     Valida contraseña con las mismas reglas del registro. Revalida que la invitación siga vigente y que roles/excepciones sigan siendo válidos; si un rol quedó inactivo o una clave salió del catálogo, rechaza con `409` sin consumir la invitación. Verifica que el email siga libre. En una transacción crea el `Usuario` en estado `Activo` con contraseña hasheada, asigna roles y excepciones, marca `UsadoEn` y `UsuarioId`. Devuelve `200` con `{ "message": "..." }`. No inicia sesión automáticamente.

5. **Pruebas**
   - Cubre creación/listado/cancelación de invitación, permisos requeridos, token no recuperable, aceptación exitosa e inicio de sesión posterior con los permisos preconfigurados, token expirado/usado/cancelado/inexistente, contraseña inválida, email duplicado, rol inactivado antes de aceptar, excepciones aplicadas y `activate-with-access` atómico.
   - Ejecuta en `server/api`:
     - `dotnet build ProyectoCafe.sln --configuration Release -warnaserror`
     - `dotnet test ProyectoCafe.sln --configuration Release --filter "Administration|Auth|PermissionCatalog|Authorization"`
     - y luego `dotnet test ProyectoCafe.sln --configuration Release` si el tiempo lo permite.
   - No modifiques el Portal.
````

---

## Prompt 4 — Portal: editor de roles en matriz, plantillas y duplicado

````markdown
# PROMPT 4 — Portal: editor de roles en matriz, plantillas y duplicado

Trabajas en `C:\ProyectoCafe` sobre la rama actual ya actualizada. No cambies de rama, no hagas commit, no hagas stage y no descartes cambios existentes. Implementa solo esta tarea. No agregues mocks ni datos demo. Sigue los patrones de Next.js 15, MUI, TypeScript e i18n existentes.

## Contexto

- El portal muestra `/administracion/roles` en `Portal/src/app/administracion/roles/page.tsx` y utilidades en `Portal/src/lib/admin/roles.ts`.
- Hoy los permisos se editan en un diálogo con una tarjeta por módulo y una casilla por acción (22 módulos, 69 permisos), sin presets, búsqueda, selección masiva ni impacto.
- El prompt 1 ya agregó al backend: `esPredefinido` y `usuariosActivosCount` en roles, protección de roles predefinidos y `POST /api/v1/admin/roles/{id}/duplicate`.
- Roles predefinidos: `Admin`, `Supervisor`, `Ventas`, `Compras`, `Inventario y costos`, `Consulta`; son de solo lectura y solo duplicables.
- El portal usa `useTranslations` y mensajes en `Portal/messages/{es,en,fr,pt}.json`; hay prueba de paridad i18n.

## Objetivo

Rediseñar la gestión de roles con una matriz de permisos reutilizable, presets por módulo, búsqueda y acciones masivas, mostrando plantillas protegidas, impacto en usuarios y duplicado de roles. No toques la pantalla de usuarios ni el backend.

## Instrucciones

1. **Tipos y utilidades**
   - Actualiza `Portal/src/lib/admin/roles.ts` (o crea utilidades nuevas bajo `Portal/src/lib/admin/`) con: tipos para `esPredefinido` y `usuariosActivosCount`, agrupación de módulos por área (`Administracion`, `Compras`, `Inventario`, `Ventas`, con fallback para módulos futuros), acciones ordenadas (`Ver`, `Crear`, `Editar`, `Eliminar` y `Otras` para `Cancelar`/`Anular`), presets por fila y reglas de coherencia.
   - Presets por módulo según acciones disponibles: `Sin acceso`, `Consulta` (`Ver`), `Operar` (`Ver` + `Crear` + `Editar` disponibles), `Total` (todas las acciones del módulo).
   - Coherencia: si el módulo tiene `Ver`, activar cualquier otra acción agrega `Ver`; quitar `Ver` quita las demás. Si el módulo no tiene `Ver` (p. ej. `Compras.Secado`), no se fuerza.
   - Funciones puras testeables para agrupar, aplicar preset, alternar permiso, contar seleccionados por área y detectar cambios sin guardar.

2. **Componente reutilizable**
   - Crea `Portal/src/components/admin/permission-matrix.tsx` con la matriz de permisos.
   - Debe recibir catálogo, permisos seleccionados y callback de cambio; soportar modo solo lectura y permitir reutilizarlo después para ajustes individuales (estados por celda).
   - Incluye búsqueda por nombre de módulo, botones `Seleccionar todo lo visible` / `Quitar todo lo visible`, contadores por área y total, y presentación legible de módulos/acciones.
   - Muestra nombres amigables traducidos para los módulos conocidos y fallback al identificador crudo si el catálogo trae uno nuevo. Agrega las claves necesarias a los cuatro idiomas.

3. **Pantalla de roles**
   - Lista: nombre, descripción, estado, permisos, usuarios activos y chip `Rol base` cuando `esPredefinido`.
   - Roles predefinidos: acciones `Ver permisos` (matriz solo lectura) y `Duplicar`; sin editar, eliminar ni guardar permisos.
   - Roles personalizados: conservar crear/editar/eliminar y edición de permisos usando la nueva matriz.
   - `Nuevo rol`: mantener alta de nombre/descripción y, al crearse, abrir automáticamente el editor de permisos del rol nuevo.
   - Editor de permisos: usar la matriz; si el rol tiene `usuariosActivosCount > 0`, advertir antes de guardar que el cambio afecta a esos usuarios activos. Manejar cambios sin guardar al cerrar.
   - `Duplicar`: diálogo con nombre (obligatorio, máx. 50) y descripción opcional; llama a `POST /api/v1/admin/roles/{id}/duplicate`; requiere `Administracion.Roles:Crear` y `Administracion.Permisos:Editar`; refresca la lista y muestra el rol creado.
   - Mantén los permisos de UI actuales (`Administracion.Roles:Ver/Crear/Editar/Eliminar`, `Administracion.Permisos:Ver/Editar`).

4. **Pruebas y verificación**
   - Agrega/actualiza pruebas puras en `Portal/src/tests/admin-roles.test.ts` para agrupación, presets, coherencia, conteo y payloads.
   - Asegura paridad i18n y actualiza pruebas de textos/roles si aplica.
   - Ejecuta en `Portal`: `npm run type-check`, `npm run test` y `npm run build` (o `npm run ci`). Corrige solo lo relacionado con esta tarea.
   - No modifiques backend, usuarios ni registro.
````

---

## Prompt 5 — Portal: usuarios, ajustes individuales e invitaciones

````markdown
# PROMPT 5 — Portal: usuarios, ajustes individuales e invitaciones

Trabajas en `C:\ProyectoCafe` sobre la rama actual ya actualizada. No cambies de rama, no hagas commit, no hagas stage y no descartes cambios existentes. Implementa solo esta tarea. No agregues mocks ni datos demo. Sigue los patrones de Next.js 15, MUI, TypeScript e i18n existentes.

## Contexto

- `/administracion/usuarios` (`Portal/src/app/administracion/usuarios/page.tsx`) solo lista usuarios, activa/desactiva/elimina y asigna roles con un multiselect. No crea usuarios ni muestra permisos efectivos.
- `/register` (`Portal/src/app/register/page.tsx`) solo permite auto-registro público.
- Los prompts anteriores ya implementaron en backend:
  - `GET /api/v1/admin/users` con `ajustesCount`; `GET /api/v1/admin/users/access-options`; `GET/PUT /api/v1/admin/users/{id}/access`; `PUT /users/{id}/roles` vigente.
  - `POST /api/v1/admin/users/invitations` → `{ invitacionId, email, expiraEn, token }`; `GET /api/v1/admin/users/invitations`; `DELETE /api/v1/admin/users/invitations/{id}`.
  - `POST /api/v1/admin/users/{id}/activate-with-access`.
  - Públicos: `GET /api/v1/auth/invitations/{token}` y `POST /api/v1/auth/invitations/{token}/accept`.
- El prompt 4 creó `Portal/src/components/admin/permission-matrix.tsx`, agrupación, presets y utilidades de permisos.
- Permisos nuevos: `Administracion.Usuarios:Crear` para invitar y el existente `Editar` para acceso/activación/cancelación.

## Objetivo

Convertir Usuarios en un flujo guiado de alta/activación y acceso: elegir roles, ver permisos efectivos, aplicar concesiones/revocaciones individuales y guardar todo junto; además, invitar usuarios y aceptar la invitación desde el registro público.

## Instrucciones

1. **Tipos y lógica pura**
   - Crea/actualiza utilidades en `Portal/src/lib/admin/` para: roles activos con permisos, cálculo de permisos heredados, derivar excepciones a partir de permisos efectivos deseados (`Heredado` / `Concedido` / `Revocado`), limpiar ajustes y payloads de acceso/invitación.
   - Fórmula: `efectivos = (heredados ∪ concedidos) − revocados`; una revocación prevalece. Si el estado deseado coincide con el heredado, no debe existir excepción para esa clave.
   - Agrega pruebas puras en `Portal/src/tests/admin-users.test.ts` (o archivo nuevo) para estos cálculos y payloads.

2. **Pantalla Usuarios**
   - Cabecera con `Nuevo usuario` (habilitado solo con `Administracion.Usuarios:Crear`).
   - Sección/tabla de invitaciones con email, roles, expiración, estado y acción cancelar (con `Administracion.Usuarios:Editar`). El token no se puede recuperar desde la lista.
   - Tabla de usuarios: mantener acciones actuales y permisos; en la columna de acceso mostrar chips de roles y badge `N ajustes` si `ajustesCount > 0`.
   - Para usuarios pendientes, acción principal `Activar y configurar acceso` (sin activar primero por separado). Para activos/inactivos, `Editar acceso` con el asistente.
   - Cargar roles/catálogo desde `/api/v1/admin/users/access-options` (no depender de `Administracion.Roles:Ver`).

3. **Asistente de acceso (drawer o diálogo pasos)**
   - **Nuevo usuario:** paso 1 email y nombre; paso 2 selección múltiple de roles con descripción y resumen; paso 3 vista previa y ajustes; al guardar llama a `POST /api/v1/admin/users/invitations` y muestra un diálogo final con enlace copiable `${window.location.origin}/register?invitacion=${token}`. Advertir que el enlace solo se muestra una vez. No agregues correo.
   - **Usuario pendiente:** datos de cuenta solo lectura; pasos de roles y resumen; guarda con `POST /api/v1/admin/users/{id}/activate-with-access`.
   - **Usuario existente:** roles y resumen; guarda con `PUT /api/v1/admin/users/{id}/access`.
   - **Paso de resumen:** permisos efectivos agrupados por área usando la matriz en solo lectura; botón `Ajustar permisos` habilita edición del estado efectivo deseado. Mostrar claramente `Heredado`, `Concedido`, `Revocado` y `Sin acceso`; permitir presets por fila y `Limpiar ajustes`.
   - No persistas concepto de “rol principal”: se permiten uno o varios roles.

4. **Registro con invitación**
   - En `/register`, leer el parámetro `invitacion` (query string) sin romper el auto-registro normal.
   - Con token: consultar `GET /api/v1/auth/invitations/{token}`, mostrar email/nombre de solo lectura y campo contraseña; enviar `POST /api/v1/auth/invitations/{token}/accept`; mostrar éxito con enlace a login.
   - Token inválido/expirado/usado/cancelado: alerta clara y opción de ir al registro normal.
   - Mantener la ruta pública en middleware y las pruebas de rutas.

5. **Textos y verificación**
   - Agrega todos los textos nuevos en `es`, `en`, `fr` y `pt`; conserva paridad i18n.
   - Ejecuta en `Portal`: `npm run type-check`, `npm run test` y `npm run build` (o `npm run ci`). Corrige solo lo relacionado con esta tarea.
   - No modifiques backend.
````

---

## Prompt 6 — Fase 3: auditoría, revisión de accesos y avisos de catálogo

````markdown
# PROMPT 6 — Fase 3: auditoría, revisión de accesos y avisos de catálogo

Trabajas en `C:\ProyectoCafe` sobre la rama actual ya actualizada. No cambies de rama, no hagas commit, no hagas stage y no descartes cambios existentes. Implementa solo esta tarea. No agregues mocks ni datos demo. Sigue los patrones existentes de API, EF, MUI, TypeScript e i18n.

## Contexto

- Los prompts 1 a 5 ya implementaron: roles predefinidos, excepciones individuales, permisos efectivos, invitaciones, activación con acceso, editor de roles en matriz y asistente de usuarios.
- No existe historial de cambios de accesos ni detección de permisos nuevos del catálogo.
- El catálogo se construye desde endpoints protegidos al arrancar (`PermissionCatalogService`, `SecurityBootstrapHostedService`). Los permisos nuevos se agregan automáticamente solo a `Admin`; los demás roles no.
- El Portal tiene `/administracion/usuarios` y `/administracion/roles`, navegación en `Portal/src/lib/navigation.ts` y mensajes en cuatro idiomas.

## Objetivo

Registrar auditoría de cambios de acceso, detectar permisos nuevos del catálogo y agregar una vista de revisión de accesos en Administración con resumen, usuarios sin rol, roles sin usuarios, permisos nuevos y cambios recientes.

## Instrucciones — Backend

1. **Auditoría**
   - Crea entidad/tabla `Seguridad.AuditoriaAccesos` con: `AuditoriaAccesoId` (long), `ActorUsuarioId` (int?, FK opcional a Usuarios), `Accion` (máx. 60), `Entidad` (máx. 40), `EntidadId` (máx. 80, opcional), `Resumen` (máx. 500), `DatosAntes` (JSON opcional), `DatosDespues` (JSON opcional), `CreadoEn` (UTC). Índice por `CreadoEn`.
   - Agrega una abstracción de usuario actual (`ICurrentUser`, `int? UsuarioId`) en Application e impleméntala en API leyendo el claim `uid` de `IHttpContextAccessor`; regístrala en DI.
   - Registra auditoría en la misma transacción que cada mutación exitosa, sin guardar contraseñas ni tokens:
     - Roles: crear, editar datos/estado, eliminar, duplicar, actualizar permisos.
     - Usuarios: activar, desactivar, eliminar, actualizar roles, actualizar acceso, activar con acceso.
     - Invitaciones: crear, cancelar, aceptar.
     - Catálogo: marcar permisos nuevos como revisados.
   - Los eventos deben incluir actor, acción, entidad, id y resumen legible; para cambios de permisos/roles guarda antes/después en JSON.
   - Crea migración EF y actualiza snapshot.

2. **Seguimiento del catálogo**
   - Crea entidad/tabla `Seguridad.PermisosCatalogo` con PK `(Modulo, Accion)`, `DetectadoEn`, `RevisadoEn?`.
   - Sincroniza al iniciar con el catálogo real: si la tabla está vacía, inserta todos los permisos actuales con `RevisadoEn = ahora` (línea base, sin avisos falsos); si ya tiene datos, inserta solo los faltantes con `RevisadoEn = null`. No borres claves retiradas.
   - Asegura que la sincronización sea idempotente y tolere arranques concurrentes igual que el bootstrap actual.

3. **Endpoints**
   - `GET /api/v1/admin/access/review` — requiere `Administracion.Usuarios:Ver`. Devuelve:
     `resumen` (`usuariosActivos`, `rolesActivos`, `usuariosSinRolActivo`, `rolesSinUsuariosActivos`, `usuariosConAjustes`, `rolesPredefinidos`),
     `usuariosSinRol` (usuarios activos sin rol activo: `usuarioId`, `email`, `name`, `estado`),
     `rolesSinUsuarios` (roles activos sin usuarios activos: `rolId`, `nombre`, `esPredefinido`),
     `permisosNuevos` (`modulo`, `accion`, `detectadoEn` de claves con `RevisadoEn = null` que sigan en el catálogo),
     `cambiosRecientes` (últimos 25 eventos con actor email/nombre si existe, acción, entidad, resumen y fecha).
   - `POST /api/v1/admin/permissions/catalog/review` — requiere `Administracion.Permisos:Editar`. Marca como revisados todos los permisos actuales con `RevisadoEn = null`, registra auditoría con la cantidad y devuelve `{ "actualizados": number }`.

## Instrucciones — Portal

4. **Pantalla de revisión**
   - Agrega la ruta `/administracion/usuarios/revision` (protegida por el prefijo existente de `Administracion.Usuarios:Ver`; verifica middleware/route-access) y un ítem de navegación `Revisión de accesos` bajo Seguridad con `Administracion.Usuarios:Ver`, más breadcrumbs y traducciones.
   - Muestra: tarjetas de resumen; tablas de usuarios sin rol y roles sin usuarios; alerta/tabla de permisos nuevos con botón `Marcar como revisados` solo si el usuario tiene `Administracion.Permisos:Editar`; tabla de cambios recientes. Estados vacíos claros y carga/error.
   - Enlaza desde la pantalla de usuarios a la revisión si aporta claridad. No agregues permisos nuevos.

5. **Pruebas y verificación**
   - Backend: auditoría en mutaciones representativas, línea base y permisos nuevos, endpoints de revisión con permisos correctos, resumen/listas, marcar revisados y registro de auditoría.
   - Portal: actualiza pruebas de navegación/rutas/breadcrumbs/i18n y agrega pruebas puras de formateo/agrupación si aplica; paridad i18n en cuatro idiomas.
   - Ejecuta:
     - `server/api`: `dotnet build ProyectoCafe.sln --configuration Release -warnaserror` y `dotnet test ProyectoCafe.sln --configuration Release`.
     - `Portal`: `npm run ci`.
   - Corrige solo lo relacionado con esta tarea.
````

---

## Prompt 7 — QA final y documentación

````markdown
# PROMPT 7 — QA final y documentación

Trabajas en `C:\ProyectoCafe` sobre la rama actual ya actualizada. No cambies de rama, no hagas commit, no hagas stage y no descartes cambios existentes. Esta sesión no agrega funcionalidades nuevas: verifica la integración de los prompts 1–6, corrige solo defectos causados por esos cambios y actualiza la documentación.

## Contexto

- Se implementaron roles predefinidos protegidos, duplicado de roles, ajustes individuales de permisos con revocación prevalente, invitaciones y alta administrativa, activación con acceso, editor de roles en matriz, asistente de usuarios, auditoría, revisión de accesos y avisos de catálogo.
- La documentación del módulo está en `README.md`, `DOCS/MANUAL_USUARIO_SISTEMA.md`, `DOCS/PORTAL_VISUAL_GUIDE.md` y `DOCS/ENV.md` (si aplica). Revisa el estado real antes de editar.

## Objetivo

Dejar la implementación verificada de extremo a extremo y la documentación alineada, sin introducir cambios de diseño no pedidos.

## Instrucciones

1. **Verificación técnica**
   - En `server/api`:
     - `dotnet build ProyectoCafe.sln --configuration Release -warnaserror`
     - `dotnet test ProyectoCafe.sln --configuration Release`
   - En `Portal`: `npm run ci` (lint, type-check, test y build).
   - Si falla algo por causa de los cambios de accesos/roles, corrige lo mínimo necesario y vuelve a ejecutar. No modifiques fallas ajenas al alcance; si algo no puede verificarse, indícalo.
   - Revisa que migraciones y snapshot estén consistentes, que no haya permisos huérfanos en pruebas de catálogo, que la paridad i18n se cumpla y que no queden mocks, TODOs ni textos provisionales.

2. **Documentación**
   - Actualiza `DOCS/MANUAL_USUARIO_SISTEMA.md`: roles predefinidos y duplicado, invitación y aceptación, activación con acceso, ajustes individuales (concesión/revocación), matriz de permisos, revisión de accesos y auditoría.
   - Actualiza `README.md` si cambió el alcance o la descripción de Administración.
   - Actualiza `DOCS/PORTAL_VISUAL_GUIDE.md` si se agregó la ruta de revisión o cambió la navegación.
   - Actualiza `DOCS/ENV.md` solo si se agregó configuración de entorno; no inventes variables.
   - No reescribas documentos históricos ni prompts de fases anteriores.

3. **Cierre**
   - Resume: pruebas ejecutadas y resultado, correcciones realizadas, documentos actualizados y limitaciones de verificación.
   - Confirma que no se hizo commit ni stage.
````
