<div align="center">

# Manual de Usuario del Sistema ProyectoCafe

## Edición lista para impresión y PDF

**Versión del documento:** 2.6<br/>
**Fecha de emisión:** 21 de diciembre de 2026<br/>
**Formato recomendado:** A4 vertical<br/>
**Margen recomendado:** 18 mm a 20 mm  
**Uso sugerido:** impresión física o exportación a PDF

</div>

| Campo | Valor |
| --- | --- |
| Documento fuente | MANUAL_USUARIO_SISTEMA.md |
| Edición | Impresión / PDF |
| Público objetivo | Usuarios administrativos y operativos |
| Alcance | Administración, Inventario, Ventas, Compras, Costos y Dashboard |
| Control editorial | Edición alineada con los módulos implementados en la API y el Portal |

## Recomendaciones de exportación

1. Use tamaño A4 en orientación vertical.
2. Configure márgenes entre 18 mm y 20 mm.
3. Si la herramienta de exportación lo permite, active numeración de páginas en encabezado o pie.
4. Mantenga los saltos de página incluidos en el documento.

<div style="page-break-after: always;"></div>

## 1. Propósito del manual

Este manual explica cómo usar ProyectoCafe en su alcance actual: **Administración**, **Inventario de café terminado**, **Ventas**, **Compras de café (materia prima)**, **Costos y rentabilidad por lote** y **Dashboard**.

El documento está pensado para usuarios no técnicos. Se enfoca en lo que el usuario ve en pantalla, qué debe hacer en cada paso y cómo validar que la información quedó correctamente registrada.

ProyectoCafe no incluye módulos de producción ni contabilidad. El inventario de café terminado es el que se vende y se registra contra precios configurados. Las compras de café registran la recepción de materia prima, su liquidación y su propio inventario por compra; ese inventario es independiente del café terminado.

## Índice

1. Propósito del manual.
2. Alcance del sistema.
3. Reglas generales de uso.
4. Conceptos clave.
5. Acceso al sistema.
6. Navegación general y Dashboard.
7. Módulo Administración.
8. Módulo Inventario.
9. Módulo Ventas.
10. Módulo Compras de café (materia prima).
11. Módulo Costos y rentabilidad.
12. Proceso integral de seguridad y accesos.
13. Buenas prácticas administrativas y operativas.
14. Límites actuales del sistema.
15. Glosario breve.
16. Cierre.

## 2. Alcance del sistema

ProyectoCafe está organizado en los siguientes componentes:

| Componente | Propósito principal |
| --- | --- |
| Acceso y autenticación | Ingreso al sistema, creación de cuenta y control de sesión |
| Administración | Gestión de usuarios, roles y permisos |
| Inventario | Lotes de café tostado, existencias, movimientos y catálogos |
| Ventas | Ventas, historial, precios, clientes, pagos y entregas |
| Compras | Caficultores, tipos de compra con su liquidación, compras, incentivo opcional y secado |
| Costos y rentabilidad | Resumen con simulador, lotes, vendedores y comisiones, hoja de costos con materia prima automática, gastos adicionales y distribución por kg producido |
| Dashboard | Resumen operativo de Ventas, Compras, Inventario y Clientes con datos reales |

### 2.1 Administración

Agrupa las pantallas que controlan quién puede entrar al sistema y qué puede hacer cada usuario:

1. **Usuarios**: consulta de cuentas, invitaciones, alta y activación con acceso, asignación de roles, ajustes individuales de permisos, desactivación y eliminación lógica.
2. **Revisión de accesos**: resumen de accesos, usuarios activos sin rol, roles activos sin usuarios, permisos nuevos del catálogo y cambios recientes de auditoría.
3. **Roles**: creación y mantenimiento de perfiles de acceso, plantillas predefinidas protegidas, duplicado de roles y edición de permisos por módulo y acción con matriz.

### 2.2 Inventario

Gestiona el café terminado disponible para la venta y su relación con la materia prima:

1. **Lotes**: registro y consulta de lotes de café tostado, con fecha de tueste, envasado, vencimiento, mezcla, rendimiento y trazabilidad de la materia prima consumida.
2. **Existencias**: paquetes disponibles por lote, gramaje y presentación, con su peso neto calculado.
3. **Movimientos**: ingresos, salidas y ajustes positivos o negativos sobre las existencias de un lote.
4. **Catálogos**: gramajes, presentaciones (tipos de café) y tipos de tueste. Las variedades y los tipos de compra/proceso se administran en **Compras de café** y alimentan el consumo del lote.
5. **Trazabilidad**: al crear un lote se seleccionan una o varias compras y los kilogramos a consumir. El sistema descuenta el saldo de materia prima en la misma operación, calcula la mezcla y el rendimiento y bloquea los lotes históricos hasta regularizarlos.
6. **Edición de materia prima**: en el detalle de un lote elegible se pueden corregir los consumos de materia prima con observación obligatoria, ajuste de saldos y recosteo automático, conservando el historial de consumos. Si el lote no es elegible, la acción se muestra deshabilitada con el motivo visible.
7. **Regularización y eliminación**: un lote histórico sin consumos se puede regularizar con saldo actual. Un lote sin ventas activas ni movimientos bloqueantes se puede eliminar revirtiendo su consumo; las ventas canceladas o anuladas no bloquean la eliminación.
8. **Hoja de costos**: desde el lote se puede abrir `/costos/lotes/{id}` para revisar materia prima automática, gastos adicionales, distribución y rentabilidad.

### 2.3 Ventas

Registra la salida de inventario y su cobro:

1. **Ventas**: consulta del inventario disponible y registro de una venta.
2. **Historial de ventas**: consulta de ventas, detalle, movimientos asociados, pagos y estado de entrega.
3. **Precios**: tarifas por gramaje que se usan al registrar una venta.
4. **Clientes**: datos básicos de los clientes, con cliente opcional en la venta.
5. **Vendedor y comisión**: selección de un vendedor activo con regla vigente, vista previa de comisión y margen de la línea, y comisión congelada al guardar. Cancelar o anular la venta restituye el stock y anula la comisión.

### 2.4 Compras de café

Registra la recepción de café en materia prima y su liquidación:

1. **Compras**: registro de la compra con caficultor, variedad, tipo/proceso, peso inicial, precio de la carga capturado en la compra e incentivo opcional, y consulta de su liquidación.
2. **Caficultores**: datos del productor que entrega el café, independientes de los clientes de Ventas.
3. **Tipos**: único catálogo de proceso/tipo de compra. Clasifica el café recibido (por ejemplo, seco, lavado u oreado) con la bandera de si requiere secado y el porcentaje sobre el precio de la carga.
4. **Variedades**: catálogo de variedades de café. Es obligatorio en las compras nuevas y también se usa al crear lotes de café tostado.
5. **Incentivo opcional**: máximo un incentivo manual por compra, con modalidad fija por kg o porcentaje sobre el valor base. No existe catálogo de incentivos.
6. **Secado**: registro único y editable mientras esté parcial para las compras cuyo tipo lo requiere; guarda el peso final, calcula la reducción y al completarse libera su peso final como saldo disponible.

El precio de la carga de 125 kg no se configura en un catálogo: se ingresa al registrar cada compra y queda guardado en esa compra.

Las compras de café crean inventario de materia prima por compra. Ese saldo se consulta en la pestaña **Inventario** de Compras, se ajusta con permiso y motivo, y es la fuente que consume el alta de lotes de **Inventario > Café Tostado**. El inventario de materia prima es independiente del inventario de café terminado: consumir materia prima no crea existencias de café terminado por sí solo.

### 2.5 Dashboard

Es la pantalla de entrada del sistema. Resume el estado operativo sin reemplazar
a los módulos: sirve para detectar qué revisar y desde allí abrir Ventas, Compras
o Inventario. Se organiza en cinco pestañas en este orden:

1. **Resumen**: indicadores generales del período (**Ventas del período**,
   **Cartera pendiente**, **Compras del período**, **Inventario disponible** y
   **Clientes activos**), gráfico **Ventas y compras por día** y **Alertas y
   avisos operativos**. El contador de la pestaña cuenta solo alertas pendientes
   y no incluye el aviso informativo de estado `success`.
2. **Ventas**: **Facturación y cobros del período**, **Clientes con mayores
   ventas**, **Productos más vendidos** y **Últimas ventas del período**.
3. **Compras**: **Compras y materia prima** (incluye saldo actual de materia
   prima, avance de secado y **Caficultores con mayores compras**), **Compras por
   tipo de café** y **Últimas compras del período**.
4. **Inventario**: **Existencias actuales de café terminado** (incluye **Lotes
   registrados por fecha de producción**), **Paquetes disponibles por
   presentación**, **Lotes vencidos o próximos a vencer** y **Últimos movimientos
   del período** cuando el usuario tiene permiso de movimientos.
5. **Clientes**: **Resumen de clientes** con clientes activos y nuevos del
   período; no incluye montos de ventas.

El encabezado es compartido por todas las pestañas: título **Panel de control**,
rango del período, nota de alcance, selector **7 días**, **30 días**, **90 días**
y **Este mes**, botón **Actualizar** y última actualización. Cambiar de pestaña
solo cambia la vista, sin repetir consultas.

La pestaña **Resumen** es la inicial y el respaldo si la pestaña activa deja de
estar permitida. Las pestañas de módulo se muestran solo con su permiso:
**Ventas** requiere `Ventas.Ventas:Ver`; **Compras** requiere
`Compras.Compras:Ver`; **Inventario** requiere `Inventario.Lotes:Ver` e
`Inventario.Existencias:Ver`; **Clientes** requiere `Ventas.Clientes:Ver`; y los
movimientos dentro de Inventario requieren además `Inventario.Movimientos:Ver`.
Las alertas se calculan únicamente con las secciones disponibles y permitidas. Si
el usuario no tiene ninguno de los permisos de Ventas, Compras o Inventario, se
muestra un mensaje y no se consultan datos.

### 2.6 Costos y rentabilidad

Convierte la trazabilidad física en información económica por lote:

1. **Resumen**: KPIs económicos, primeros pasos, análisis y simulador integrado en una sección desplegable.
2. **Lotes**: filtros por fecha, estado de costeo, variedad y margen; acceso a la hoja de costos.
3. **Configuración**: solo vendedores, reglas de comisión y comisiones de venta. No existe configuración de conceptos, tarifas ni parámetros de costeo.
4. **Hoja de costos del lote**: materia prima automática consolidada desde los consumos, gastos adicionales con concepto y valor total, ajustes, distribución automática por kg producido y costo unitario.
5. **Vendedores y comisiones**: reglas de comisión con vigencia y una comisión congelada por venta, con pago y anulación auditados.
6. **Rentabilidad y simulador**: ingresos, costo vendido, comisión, utilidad bruta y neta, márgenes, inventario disponible, Pareto de costos, cobertura de costos y escenarios de precio, costo y volumen que no modifican datos.

### 2.7 Acceso compartido

Las pantallas de inicio de sesión y registro son infraestructura compartida. No son un módulo de negocio, pero condicionan el uso de todos los módulos. El registro admite tanto el auto-registro público como la aceptación de una invitación mediante el parámetro `invitacion`.

## 3. Reglas generales de uso

Antes de trabajar en el sistema, tenga presentes estas reglas:

1. Las opciones visibles en el menú dependen de los permisos del usuario. Si no ve una pantalla, normalmente significa que no tiene autorización para usarla.
2. Toda cuenta creada por auto-registro queda pendiente de activación hasta que un administrador la habilite. Las cuentas invitadas desde Administración quedan activas cuando la persona acepta la invitación y define su contraseña.
3. Un usuario activo sin rol solo accede a lo que le concedan sus ajustes individuales de permisos; sin roles ni concesiones no puede acceder a las secciones protegidas del portal.
4. Los permisos se agrupan por módulo y acción. Los módulos vigentes son los de Administración, Inventario, Ventas, Compras y Costos; el Dashboard resume Ventas, Compras, Inventario y Clientes según los permisos del usuario.
5. El botón **Actualizar** recarga la información visible. Es útil después de activar usuarios, cambiar roles, modificar permisos o registrar movimientos.
6. La eliminación de usuarios, roles y catálogos es lógica: el registro deja de mostrarse en las listas, pero conserva su historial.
7. Las ventas no se eliminan: se **cancelan** o se **anulan** con un motivo, y el inventario se restituye cuando la operación lo permite.
8. Solo los catálogos activos se pueden seleccionar en lotes, movimientos, ventas y compras.
9. Un lote bloqueado no admite movimientos.
10. Los ajustes de inventario requieren una observación.
11. Una compra de café se puede editar mientras no tenga un lote de café tostado vigente asociado; un lote **Eliminado** no bloquea la edición. Si el cambio de tipo modifica `RequiereSecado` y ya existe un secado registrado, la edición se bloquea.
12. El secado posterior no recalcula la liquidación de la compra; una edición de la compra sí recalcula el valor base, el incentivo y el total con el tipo y el precio vigentes.
13. Solo los tipos de compra que requieren secado permiten registrar un secado. Cada compra tiene un único secado editable mientras no esté marcado como completo; al completarse libera su peso final y bloquea cambios posteriores.
14. Un lote nuevo debe consumir materia prima de una o varias compras y no se crea si la suma solicitada supera el saldo disponible.
15. Un lote histórico sin consumos queda bloqueado: no admite movimientos ni ventas nuevas hasta que se regularice con saldo actual.
16. Un lote con trazabilidad completa, sin ventas activas y sin movimientos bloqueantes puede editar sus consumos de materia prima con observación obligatoria; la edición ajusta el inventario por diferencias, versiona el ledger y resincroniza el costo automático. Se consideran ventas activas únicamente las ventas en estado **Registrada**; las ventas canceladas o anuladas no bloquean la edición. Los movimientos bloqueantes son los de origen ajuste u otro, distintos de producción inicial, venta, cancelación de venta y anulación de venta.
17. Solo se puede eliminar un lote sin ventas activas ni movimientos bloqueantes; las ventas canceladas o anuladas no bloquean la eliminación. La eliminación devuelve el saldo consumido a las compras.
17. Un lote anterior a la fecha de inicio del costeo es **histórico**: no recibe materia prima automática, no calcula márgenes y se muestra como sin costeo.
18. Cualquier costo del lote puede editarse o eliminarse lógicamente, excepto la materia prima automática, que proviene de la compra, conserva su valor original y se sincroniza desde los consumos del lote. Si el lote ya tiene ventas, los cambios actualizan el costo vigente de las líneas activas mediante ajustes trazables sin modificar los snapshots originales; las ventas canceladas o anuladas no se tocan y las comisiones pagadas no se recalculan.
19. Una venta tiene como máximo un vendedor y una comisión. Al cancelar o anular la venta, la comisión queda anulada y conserva su monto y motivo.
20. La comisión por porcentaje de utilidad exige costo trazable en todas las líneas; si falta, el sistema rechaza la venta.
21. Los roles predefinidos (`Admin`, `Supervisor`, `Ventas`, `Compras`, `Inventario y costos` y `Consulta`) son plantillas protegidas de solo lectura: no se editan ni eliminan, solo se duplican.
22. Los permisos efectivos de un usuario son `(permisos de roles activos ∪ concesiones) − revocaciones`; una revocación explícita prevalece sobre los roles.
23. Debe existir siempre al menos un usuario activo con el rol activo `Admin`; no se puede desactivar, eliminar ni quitar `Admin` al último administrador activo.
24. Las invitaciones son de un solo uso, expiran en 72 horas y el enlace solo se muestra una vez al crear la invitación.

## 4. Conceptos clave

### 4.1 Usuario

Es una cuenta con correo, nombre, contraseña y estado. Puede estar pendiente de activación, activa, inactiva o eliminada.

### 4.2 Rol

Es un perfil de acceso que agrupa permisos. Se asigna a los usuarios para definir qué pantallas y acciones pueden usar. Puede ser **predefinido** (plantilla protegida de solo lectura que solo se duplica) o **personalizado** (se crea, edita, duplica y elimina lógicamente).

### 4.3 Permiso

Es la combinación de un módulo y una acción. Por ejemplo, el permiso **Ver** sobre el módulo **Inventario.Lotes** habilita la consulta de lotes.

### 4.4 Módulo

Es el área funcional sobre la que se aplica un permiso. En el alcance actual existen módulos de Administración, Inventario, Ventas y Compras.

### 4.5 Acción

Es la operación permitida sobre un módulo. Las acciones disponibles son **Ver**, **Crear**, **Editar**, **Eliminar**, **Cancelar** y **Anular**, según lo que exponga cada pantalla.

### 4.6 Estado de usuario

1. **Pendiente de activación**: la cuenta se registró, pero aún no fue habilitada.
2. **Activo**: la cuenta puede iniciar sesión y usar los módulos permitidos por sus roles.
3. **Inactivo**: la cuenta existe, pero no puede operar.
4. **Eliminado**: la cuenta fue retirada de las listas activas.

### 4.7 Estado de rol

1. **Activo**: el rol puede asignarse y sus permisos se aplican.
2. **Inactivo**: el rol se conserva, pero no se considera vigente.
3. **Eliminado**: el rol fue retirado de las listas activas.

### 4.8 Lote de café tostado

Es la unidad de producción y trazabilidad del café terminado. Tiene un código único, fechas de tueste, envasado y vencimiento, existencias asociadas y la materia prima consumida de una o varias compras.

Un lote puede ser **simple** (una variedad y un tipo/proceso) o **mezcla** (varias variedades o tipos). El sistema calcula:

1. **Kg de materia prima**: suma de los kilogramos consumidos de las compras.
2. **Kg producidos**: suma de los ingresos iniciales del lote.
3. **Rendimiento**: kg producidos ÷ kg de materia prima × 100.
4. **Trazabilidad completa**: verdadera cuando el lote tiene consumos registrados o un peso de materia prima mayor que cero.

Un lote **histórico** (creado antes de la trazabilidad) no tiene consumos y se muestra como **Sin trazabilidad**. Permanece bloqueado para movimientos y ventas hasta que se regularice.

### 4.9 Existencia

Es la cantidad de paquetes disponibles de un lote para una combinación de gramaje y presentación. El sistema calcula el peso neto a partir del peso unitario y la cantidad de paquetes.

### 4.10 Movimiento

Es un registro que modifica las existencias de un lote: ingreso, salida, ajuste positivo o ajuste negativo. Las ventas generan salidas; una cancelación o anulación genera un ajuste positivo de restitución.

### 4.11 Gramaje, presentación y catálogos

1. **Gramaje**: empaque por peso (por ejemplo, 250 g o 454 g) con su peso unitario.
2. **Presentación**: tipo de café ofrecido (por ejemplo, grano o molido).
3. **Variedad** y **tipo de compra/proceso**: se administran en Compras y se derivan de las compras consumidas por el lote. El **tipo de tueste** se selecciona al crear el lote.

### 4.12 Venta, pago y entrega

1. **Venta**: operación comercial con número único, cliente opcional, productos y total.
2. **Pago**: abono registrado contra una venta. La venta puede quedar pendiente, con abono parcial o pagada.
3. **Entrega**: estado logístico de la venta: pendiente de preparación, lista para entregar o entregada.

### 4.13 Caficultor

Es el productor que entrega café en materia prima. Tiene identificación única, nombre, datos de contacto y ubicación de la finca. Es independiente del cliente de Ventas.

### 4.14 Compra de café y liquidación

Es el registro de la recepción de café. La liquidación se calcula con el peso inicial, el precio de la carga de 125 kg capturado en la compra, el porcentaje del tipo y, si se capturó, un único incentivo manual. La liquidación queda guardada en la compra y se recalcula cuando la compra se edita con el tipo y el precio vigentes.

Cada compra exige una variedad activa y guarda snapshots de caficultor, variedad, tipo y condiciones de liquidación. Al registrarse nace su **inventario de materia prima**: las compras sin secado reciben el peso inicial; las que requieren secado empiezan en cero y liberan saldo al completar el único secado. El saldo se consulta en la pestaña **Inventario**, se ajusta mediante un movimiento de ledger con permiso y observación, y se consume al crear lotes de café tostado.

### 4.15 Secado

Es el proceso posterior a la compra para los tipos de café que lo requieren. Cada compra tiene un único registro de secado con fecha de recolección, peso final, fecha de pesaje, observación y marca de completado. El peso final no puede superar el peso inicial y su reducción se calcula contra el peso inicial. Mientras el secado esté parcial se puede editar; al marcarse como completo libera su peso final como saldo disponible y bloquea cambios posteriores. El secado no modifica los valores de la liquidación.

### 4.16 Rol predefinido

Es una plantilla de permisos administrada por el sistema, marcada como **Rol base**. Se siembra al iniciar y no se puede editar, eliminar ni modificar por API; para personalizarla se duplica y se edita la copia.

### 4.17 Ajuste individual y permisos efectivos

Un **ajuste individual** es una excepción de permiso para un usuario específico: una **concesión** (`Permitido = true`) agrega un permiso que sus roles no otorgan y una **revocación** (`Permitido = false`) quita un permiso aunque algún rol lo otorgue. Los **permisos efectivos** son `(permisos de roles activos ∪ concesiones) − revocaciones`; la revocación prevalece. Los ajustes pueden existir aunque el usuario no tenga roles.

### 4.18 Invitación

Es un enlace de un solo uso creado por un administrador para que una persona cree su cuenta con contraseña y quede activa con roles y ajustes preconfigurados. Expira en 72 horas, no se envía por correo y el token solo se muestra al crearla; después solo se conserva su hash y el estado de la invitación.

### 4.19 Revisión de accesos y auditoría

La **revisión de accesos** es la vista administrativa que resume el estado de usuarios y roles, detecta usuarios sin rol activo, roles sin usuarios activos y permisos nuevos del catálogo, y muestra los cambios recientes. La **auditoría de accesos** registra cada mutación de roles, usuarios, invitaciones y catálogo con actor, acción, entidad, resumen y datos antes/después cuando aplica, sin guardar contraseñas ni tokens.

## 5. Acceso al sistema

### 5.1 Descripción general

El acceso se realiza desde las pantallas de inicio de sesión y registro. Un usuario puede entrar con sus credenciales, crear una cuenta por auto-registro (queda pendiente de activación por un administrador) o aceptar una invitación creada desde Administración (define su contraseña y la cuenta queda activa con roles y ajustes preconfigurados).

### 5.2 Funcionalidades principales

1. Iniciar sesión con correo y contraseña.
2. Crear una cuenta nueva por auto-registro.
3. Aceptar una invitación mediante un enlace de un solo uso.
4. Volver a la pantalla de inicio desde el registro.
5. Trabajar con una sesión autenticada para que el sistema muestre solo las opciones permitidas.

### 5.3 Pantallas y opciones

#### Pantalla de inicio de sesión

1. Email.
2. Contraseña.
3. Botón **Ingresar**.
4. Enlace **Crear cuenta**.

#### Pantalla de registro

1. Nombre.
2. Email.
3. Contraseña.
4. Mensaje de que la cuenta quedará pendiente de activación.
5. Botón **Registrarse**.
6. Enlace **Volver a iniciar sesión**.

#### Pantalla de registro con invitación

Al abrir un enlace `/register?invitacion=<token>` la pantalla cambia al flujo de invitación:

1. Email y nombre de la persona invitada, en solo lectura.
2. Campo **Contraseña** para que la persona defina su clave (8 a 100 caracteres).
3. Botón **Aceptar invitación**.
4. Si el token no existe, expiró, ya fue usado o fue cancelado, se muestra una alerta de invitación no válida y el botón **Ir al registro normal**.
5. Si la aceptación es exitosa, se muestra el mensaje de confirmación y el enlace **Ir a iniciar sesión**; la persona no inicia sesión automáticamente.

### 5.4 Flujo paso a paso

1. Abra el portal.
2. Ingrese su correo y contraseña.
3. Haga clic en **Ingresar**.
4. Si su usuario está activo, verá el menú lateral con las opciones habilitadas.
5. Si aún no tiene acceso y no recibió invitación, use **Crear cuenta** y complete el registro.
6. Si recibió una invitación, abra el enlace, defina su contraseña y haga clic en **Aceptar invitación**; luego inicie sesión.
7. Si se auto-registró, espere la activación y la asignación de roles por parte de un administrador.

### 5.5 Ejemplo práctico

Una nueva persona del equipo operativo se registra con su correo corporativo. Luego un administrador la activa y le asigna un rol con permisos de Inventario y Ventas. Al iniciar sesión, verá el menú lateral y solo las pantallas que sus permisos permitan.

### 5.6 Ejemplo práctico con invitación

Un administrador crea una invitación con el rol **Ventas** y una revocación individual de `Ventas.Precios:Editar`, copia el enlace y lo comparte por un canal seguro. La persona lo abre, define su contraseña y acepta; la cuenta queda activa de inmediato y puede iniciar sesión con los permisos efectivos configurados. Si el enlace expira o se cancela antes de usarse, la persona debe solicitar una nueva invitación.

<div style="page-break-after: always;"></div>

## 6. Navegación general

### 6.1 Descripción general

La navegación se realiza desde el menú lateral. El sistema agrupa las opciones en estas secciones:

1. **Principal**: Dashboard (resumen operativo).
2. **Inventario**: Café Tostado.
3. **Compras**: Compras de café.
4. **Ventas**: Ventas.
5. **Administración**: Usuarios, Revisión de accesos y Roles, dentro del grupo Seguridad.

### 6.2 Funcionalidades principales

1. Acceso directo a cada pantalla habilitada.
2. Ocultamiento automático de opciones no autorizadas.
3. Botones comunes para actualizar, crear, editar, asignar permisos o eliminar.

### 6.3 Elementos visibles más comunes

1. Dashboard como pantalla de entrada con indicadores del período.
2. Botón **Actualizar** para recargar datos.
3. Botones **Nuevo lote**, **Nueva venta**, **Nuevo rol**, según la pantalla.
4. Listados en tabla con estado y acciones.
5. Chips o etiquetas para mostrar estados.
6. Cuadros de diálogo para crear, editar, asignar permisos, registrar movimientos o confirmar eliminaciones.

### 6.4 Flujo de uso paso a paso

1. Ingrese al sistema.
2. Revise el menú lateral.
3. Entre al módulo que necesite: Inventario, Compras, Ventas o Administración.
4. Use **Actualizar** si necesita refrescar la información.
5. Use las acciones disponibles según su nivel de permiso.

### 6.5 Dashboard

**Propósito.** Ofrecer una lectura rápida del negocio con datos de los módulos
existentes. No es un módulo de captura: todas las acciones se hacen en Ventas,
Compras o Inventario. La pantalla se organiza en cinco pestañas en este orden:
**Resumen**, **Ventas**, **Compras**, **Inventario** y **Clientes**.

**Encabezado compartido.** El título **Panel de control**, el subtítulo con el
rango del período, la nota de alcance, el selector de período, el botón
**Actualizar** y la última actualización están arriba de las pestañas y son
comunes a todas. Bajo las pestañas se muestra una descripción de la vista activa.
Cambiar de pestaña solo cambia el contenido visible y no repite consultas; el
período y **Actualizar** renuevan los datos.

**Período.** El selector superior ofrece **7 días**, **30 días**, **90 días** y
**Este mes**; por defecto se usa **30 días**. El período afecta a ventas,
compras, movimientos, clientes nuevos y lotes registrados por producción. La
cartera pendiente y las existencias son saldos actuales y no cambian con el
selector; la nota de alcance lo indica: «Cartera e inventario son saldos actuales;
el resto corresponde al período seleccionado.». El rango exacto aparece bajo el
título y el comparativo usa la ventana inmediatamente anterior de igual duración.

**Pestañas y permisos.** **Resumen** es la pestaña inicial y el respaldo si la
pestaña activa deja de estar permitida. Las pestañas de módulo se ocultan según
los permisos y la API sigue siendo la autoridad final:

- **Resumen**: visible siempre que el usuario tenga al menos una sección
  permitida.
- **Ventas**: requiere `Ventas.Ventas:Ver`.
- **Compras**: requiere `Compras.Compras:Ver`.
- **Inventario**: requiere `Inventario.Lotes:Ver` e `Inventario.Existencias:Ver`.
  No existe una pestaña independiente de Movimientos: **Últimos movimientos del
  período** vive dentro de Inventario y requiere además `Inventario.Movimientos:Ver`.
- **Clientes**: requiere `Ventas.Clientes:Ver`.

Si la cuenta no tiene ninguno de esos permisos, se muestra **Tu cuenta no tiene
módulos asignados** y no se consultan datos. Si una sección responde sin permisos,
se muestra el estado **Sin permisos** en su pestaña.

**Contenido por pestaña.**

1. **Resumen.** Tarjetas **Ventas del período** (total facturado, **Ventas
   registradas** y **Promedio por venta**), **Cartera pendiente** (**Ventas con
   saldo pendiente** y **Saldo con más de 30 días**; foto actual), **Compras del
   período** (**Compras registradas** y **kg recibidos**; variación informativa),
   **Inventario disponible** (total de paquetes disponibles, desglose de paquetes
   por presentación y **Lotes activos**; foto actual) y **Clientes activos**
   (**Nuevos en el período**). Incluye el gráfico
   **Ventas y compras por día** y el bloque **Alertas y avisos operativos**.
2. **Ventas.** **Facturación y cobros del período** (**Total facturado**,
   **Promedio por venta**, **Pagos recibidos en el período**, **Avance de cobro de
   las ventas del período**/**Cobrado de las ventas del período** y **Ventas por
   estado de pago**), **Clientes con mayores ventas**, **Productos más vendidos**
   y **Últimas ventas del período**, con el enlace **Ver historial de ventas**.
3. **Compras.** **Compras y materia prima** (**Total comprado en el período**,
   **Precio promedio por kg**, **Caficultores con compras en el período**,
   **Materia prima (saldo actual)** con **kg disponibles**, **kg consumidos en el
   período**, **kg que ingresaron a secado**, **Compras pendientes de secado** y
   **kg pendientes de secado**, **Avance de secado** y **Caficultores con mayores
   compras**), **Compras por tipo de café** y **Últimas compras del período**, con
   el enlace **Ver módulo de compras**.
4. **Inventario.** **Existencias actuales de café terminado** (**Paquetes
   disponibles** como cifra principal, **Presentaciones con stock**, **Lotes
   activos**, **Lotes agotados**, **Lotes bloqueados** con **Con existencias** y
   **Lotes registrados por fecha de producción**), **Paquetes disponibles por
   presentación** (una tarjeta por presentación con la cantidad de paquetes,
   participación en el total y barra comparativa), **Lotes vencidos o próximos
   a vencer** y, si hay permiso de movimientos, **Últimos movimientos del
   período**. Los enlaces abren **Ver módulo de inventario** o **Ver movimientos
   de inventario**.
5. **Clientes.** **Resumen de clientes** con **Clientes activos** y **Nuevos en
   el período**, sin montos de ventas. La nota indica que los montos y clientes
   con mayores ventas se consultan en Ventas > Clientes, con el enlace **Ver
   clientes en Ventas**.

**Alertas.** Viven en la pestaña **Resumen** y se construyen solo con las
secciones de Ventas, Compras e Inventario disponibles y permitidas; las secciones
sin permiso o con error no generan alertas. Se ordenan por severidad y enlazan al
módulo correspondiente con el botón **Revisar**: lotes vencidos con stock
(error), lotes por vencer en 30 días, lotes bloqueados con stock, compras
pendientes de secado y cartera con más de 30 días (warning), entregas abiertas y
ventas con abono parcial (info). Si no hay condiciones pendientes, se muestra el
aviso de estado `success` **No hay situaciones pendientes en las secciones
disponibles.**. El contador de la pestaña **Resumen** cuenta solo alertas
pendientes (no cuenta el estado `success`) y se oculta cuando no hay pendientes.

**Indicadores y comparación.** El **Total facturado** excluye ventas canceladas y
anuladas. La **Cartera pendiente** muestra saldo de ventas registradas, ventas con
saldo y saldo con más de 30 días; es una foto actual. En **Compras del período**,
el total comprado incluye compras registradas o con secado completado del período
y la variación es informativa. La materia prima es un inventario separado del café
terminado. Cuando no existe período anterior con base, el chip indica **Sin
comparación**. No se muestran porcentajes inventados ni valores infinitos.

**Gráficos y tablas.** **Ventas y compras por día** compara montos diarios de
módulos distintos en COP; no es una utilidad ni un margen. **Ventas por estado de
pago** usa una dona con leyenda Pendiente, Abono parcial y Pagada. Las barras
horizontales muestran **Productos más vendidos**, **Compras por tipo de café** y
**Clientes con mayores ventas**; **Paquetes disponibles por presentación** usa
tarjetas con la cantidad de paquetes como cifra principal. Las tablas
muestran **Últimas ventas del período**, **Últimas compras del período**,
**Caficultores con mayores compras**, **Lotes vencidos o próximos a vencer** y
**Últimos movimientos del período**. Los botones de acción (**Ver historial de
ventas**, **Ver módulo de compras**, **Ver módulo de inventario**, **Ver
movimientos de inventario**, **Ver clientes en Ventas** y **Revisar** en las
alertas) abren el módulo correspondiente para actuar.

**Estados.** Cada pestaña conserva estados de carga con esqueletos, error con
**Reintentar**, **Sin permisos**, estados vacíos y **No hay indicadores
disponibles para tus permisos.** cuando corresponde. Si una sección falla, las
demás siguen visibles y la sección afectada ofrece **Reintentar**.

**Límites.** El Dashboard no muestra:

- kg producidos globales ni eficiencia de producción agregada; el rendimiento
  se consulta en el detalle de cada lote y no existe un módulo de Producción;
- utilidad, margen, rentabilidad ni valor del inventario; esos indicadores se
  consultan en **Costos y rentabilidad**;
- la materia prima sumada al inventario de café terminado: son inventarios
  separados y el Dashboard los muestra por separado;
- “stock bajo”, porque no hay stock mínimo configurado;
- filtros propios ni exportación; para filtrar o actuar se usa el módulo.

**Enlaces a módulos.**

| Sección | Enlace |
| --- | --- |
| Ventas, cartera, clientes con mayores ventas y productos | `/dashboard/ventas` |
| Clientes | `/dashboard/ventas` |
| Compras, materia prima y secado | `/compras/cafe` |
| Inventario, existencias y vencimientos | `/inventario/CafeTostado` |
| Movimientos | `/inventario/CafeTostado` |

### 6.6 Ejemplo práctico

Un administrador abre **Administración > Revisión de accesos**, detecta que hay cuentas activas sin rol y las corrige desde **Usuarios** asignándoles el rol correspondiente. Un operador abre **Inventario > Café Tostado** y consulta las existencias del lote que va a vender.

<div style="page-break-after: always;"></div>

## 7. Módulo Administración

### 7.1 Descripción general del propósito

Este módulo controla quién puede entrar al sistema y qué puede hacer cada usuario. Está orientado a la seguridad operativa del portal e incluye usuarios, invitaciones, ajustes individuales de permisos, roles predefinidos y personalizados, revisión de accesos y auditoría de cambios.

### 7.2 Funcionalidades principales

1. Consultar usuarios registrados e invitaciones.
2. Invitar usuarios con roles y ajustes de permisos preconfigurados.
3. Activar usuarios pendientes y configurar su acceso en una sola operación.
4. Activar y desactivar usuarios, y asignar roles o ajustes individuales.
5. Crear, editar, duplicar y eliminar lógicamente roles personalizados.
6. Consultar y duplicar roles predefinidos protegidos.
7. Editar permisos por módulo y acción con una matriz, búsqueda, plantillas y selección masiva.
8. Consultar el catálogo de permisos expuesto por la API.
9. Revisar accesos: resumen, usuarios sin rol activo, roles sin usuarios activos, permisos nuevos del catálogo y cambios recientes.
10. Marcar como revisados los permisos nuevos del catálogo.

### 7.3 Pantalla Usuarios

#### Propósito

Permite administrar cuentas, invitaciones, estados y acceso (roles y ajustes individuales de permisos).

#### Opciones y campos de la pantalla

1. Botones **Revisión de accesos**, **Actualizar** y **Nuevo usuario** (este último requiere `Administracion.Usuarios:Crear`).
2. Sección **Invitaciones**: email, roles, expiración, estado (**Pendiente**, **Expirada**, **Aceptada** o **Cancelada**) y acción **Cancelar invitación** para invitaciones pendientes (requiere `Administracion.Usuarios:Editar`). El enlace o token no se muestra en esta lista.
3. Tabla de usuarios:
   1. Email.
   2. Nombre.
   3. Estado del usuario (**Pendiente activación**, **Activo**, **Inactivo** o **Eliminado**).
   4. Fecha de creación.
   5. Último login.
   6. Columna **Acceso**: chips de roles asignados y distintivo **N ajustes** cuando el usuario tiene ajustes individuales de permisos.
   7. Acciones **Activar y configurar acceso** (usuario pendiente), **Editar acceso** (usuario activo o inactivo), **Activar** o **Desactivar**, y **Eliminar**. Cada acción respeta los permisos `Administracion.Usuarios:Ver`, `Crear`, `Editar` y `Eliminar`.

#### Invitar a un usuario nuevo

El alta administrativa se hace por invitación con enlace de un solo uso; no se envía correo automático. Requiere `Administracion.Usuarios:Crear`.

1. En **Usuarios**, haga clic en **Nuevo usuario**.
2. Paso **Cuenta**: capture email y nombre.
3. Paso **Roles**: seleccione uno o varios roles activos. La pantalla muestra la descripción y cantidad de permisos de cada rol; los permisos heredados se calculan con todos los roles activos seleccionados.
4. Paso **Resumen de acceso**: revise los permisos efectivos agrupados en la matriz. Puede dejar los permisos heredados o pulsar **Ajustar permisos** para conceder o revocar permisos individuales (ver 7.6).
5. Haga clic en **Crear invitación**.
6. En **Invitación creada** copie el enlace `/register?invitacion=<token>` con **Copiar enlace**. El enlace solo se muestra una vez, no se puede recuperar desde la lista de invitaciones y expira en 72 horas. Compártalo por un canal seguro con la persona invitada.

La invitación valida que el email no exista entre usuarios no eliminados ni tenga otra invitación pendiente vigente, que el nombre y el email sean válidos y que los roles y ajustes correspondan a roles activos y permisos vigentes del catálogo.

#### Activar un usuario existente con acceso

El auto-registro público y las cuentas creadas antes de este flujo quedan en **Pendiente activación**. Para habilitarlas sin pasos separados:

1. En la fila del usuario pendiente, haga clic en **Activar y configurar acceso** (requiere `Administracion.Usuarios:Editar`).
2. Los datos de la cuenta se muestran en solo lectura.
3. Pulse **Siguiente**, seleccione uno o varios roles y revise o ajuste los permisos individuales en el paso **Resumen de acceso**.
4. Haga clic en **Activar usuario**. En una sola operación el usuario pasa a **Activo** y guarda sus roles y ajustes.

La acción **Activar** simple sigue disponible para usuarios inactivos y no cambia los roles ni los ajustes. La activación con acceso rechaza usuarios eliminados o que ya estén activos. Debe existir siempre al menos un usuario activo con rol activo **Admin**: no se puede desactivar, eliminar ni quitar el rol **Admin** al último administrador activo; el sistema responde con conflicto.

#### Editar acceso de un usuario

Para usuarios activos o inactivos, **Editar acceso** abre el asistente sin el paso de cuenta:

1. Seleccione los roles activos.
2. Revise los permisos efectivos en la matriz.
3. Si necesita excepciones, use **Ajustar permisos**.
4. Haga clic en **Guardar acceso**. Se reemplazan los roles y las excepciones del usuario en una sola operación.

La edición de roles conserva las excepciones existentes cuando se realiza desde el endpoint de roles; el asistente de acceso guarda en conjunto roles y ajustes.

#### Opciones de estado y eliminación

1. **Desactivar** cambia un usuario activo a inactivo; no permite operar, pero conserva su historial.
2. **Activar** reactiva un usuario inactivo.
3. **Eliminar** hace eliminación lógica; la cuenta deja de mostrarse en las listas activas.
4. Las tres acciones están protegidas por la salvaguarda del último administrador activo.

#### Ejemplo práctico

Una persona nueva recibe una invitación con el rol **Ventas** y una revocación individual de `Ventas.Precios:Editar`. Al abrir el enlace y definir su contraseña, la cuenta queda **Activa** y puede iniciar sesión con exactamente los permisos efectivos configurados. Alternativamente, una persona que se auto-registró queda pendiente y el administrador la activa y configura su acceso en un solo paso.

### 7.4 Pantalla Roles

#### Propósito

Permite administrar perfiles de acceso. Los roles predefinidos son plantillas protegidas de solo lectura; los roles personalizados se crean, editan, duplican y eliminan lógicamente.

#### Opciones y campos de la pantalla

1. Nombre del rol.
2. Descripción.
3. Estado del rol (**Activo**, **Inactivo** o **Eliminado**).
4. Cantidad de permisos asignados.
5. Cantidad de usuarios activos con ese rol.
6. Distintivo **Rol base** para roles predefinidos.
7. Acciones según el tipo de rol:
   - Predefinido: **Ver permisos** y **Duplicar**.
   - Personalizado: **Editar**, **Permisos**, **Duplicar** y **Eliminar**.
8. Botón **Nuevo rol**.

Los permisos de un rol predefinido no se pueden modificar, ni el rol editar o eliminar: la API responde conflicto. Para personalizar una plantilla, duplíquela y edite la copia.

#### Crear y editar un rol personalizado

1. Abra **Administración > Roles**.
2. Haga clic en **Nuevo rol**.
3. Capture nombre (obligatorio, máximo 50 caracteres), descripción y estado.
4. Guarde. Al crear un rol, el sistema abre automáticamente el editor de permisos del rol nuevo.
5. En el editor use la matriz para seleccionar módulos y acciones (ver 7.5).
6. Si el rol tiene usuarios activos, al guardar aparece una confirmación que advierte cuántos usuarios se verán afectados.
7. Si intenta cerrar con cambios sin guardar, el sistema pide confirmar que desea descartarlos.

Para editar nombre, descripción o estado de un rol personalizado use **Editar**. Para cambiar sus permisos después use **Permisos**.

#### Duplicar un rol

La acción **Duplicar** está disponible para roles predefinidos y personalizados y requiere `Administracion.Roles:Crear` y `Administracion.Permisos:Editar`.

1. Haga clic en **Duplicar** en la fila del rol origen.
2. Indique el nombre del nuevo rol (obligatorio, máximo 50, único) y una descripción opcional.
3. Confirme. El sistema crea un rol activo **personalizado** (sin **Rol base**) con los permisos válidos del rol origen; puede ser predefinido o personalizado, siempre que no esté eliminado.
4. La lista se actualiza con el nuevo rol y sus permisos quedan listos para editarlos como rol personalizado.

#### Eliminar un rol

La eliminación es lógica y solo aplica a roles personalizados. El rol deja de mostrarse en las listas activas, pero se conserva para el historial.

### 7.5 Editor de permisos en matriz

El editor de permisos muestra una matriz con los módulos agrupados por área (**Administración**, **Compras**, **Inventario**, **Ventas** y **Otros** para módulos futuros) y las acciones como columnas: **Ver**, **Crear**, **Editar**, **Eliminar** y **Otras** (por ejemplo **Cancelar** o **Anular**).

Funciones de la matriz:

1. **Búsqueda** por nombre de módulo.
2. **Seleccionar todo lo visible** y **Quitar todo lo visible** sobre los módulos filtrados.
3. **Contadores** de permisos seleccionados por área y en total.
4. **Plantilla por módulo** con las opciones disponibles según sus acciones: **Sin acceso**, **Consulta** (`Ver`), **Operar** (`Ver`, `Crear` y `Editar` disponibles) y **Total** (todas las acciones del módulo). Si la combinación no coincide con una plantilla, se muestra **Personalizado**.
5. **Coherencia con Ver**: si el módulo tiene `Ver`, activar cualquier otra acción agrega automáticamente `Ver`, y quitar `Ver` quita las demás acciones del módulo. Si un módulo no tiene `Ver` (por ejemplo `Compras.Secado`), no se fuerza.
6. **Nombres amigables** traducidos para los módulos y acciones conocidos; si el catálogo expone un módulo nuevo, se muestra su identificador.

En los ajustes individuales de usuarios la misma matriz muestra estados por celda: **Heredado**, **Concedido**, **Revocado** y **Sin acceso** (ver 7.6).

### 7.6 Ajustes individuales de permisos

Además de los roles, un usuario puede tener excepciones individuales de permisos. La regla es:

```text
permisos efectivos = (permisos de roles activos ∪ concesiones) − revocaciones
```

1. **Heredado**: el permiso proviene de uno o varios roles activos y no tiene excepción.
2. **Concedido**: el permiso no está en los roles activos, pero se agregó una excepción `Permitido = true`.
3. **Revocado**: el permiso está en los roles activos, pero se agregó una excepción `Permitido = false`. La revocación prevalece sobre todos los roles.
4. **Sin acceso**: el permiso no está en los roles activos ni fue concedido.

Reglas prácticas:

1. Una revocación explícita prevalece aunque otro rol otorgue el mismo permiso.
2. Los roles inactivos o eliminados no aportan permisos.
3. Las excepciones pueden existir aunque el usuario no tenga roles.
4. Los permisos individuales deben pertenecer al catálogo vigente y no se pueden repetir para el mismo módulo y acción.
5. Si el estado deseado coincide con el heredado, no se guarda excepción para esa clave.
6. **Limpiar ajustes** elimina todas las concesiones y revocaciones y deja los permisos heredados de los roles seleccionados.
7. La sesión (login, refresco y consulta de sesión) y la autorización de la API usan siempre los mismos permisos efectivos.

El botón **Ajustar permisos** del asistente de acceso habilita la edición del estado efectivo deseado sobre la matriz. Al guardar, el sistema deriva las excepciones necesarias junto con los roles seleccionados.

### 7.7 Catálogo de permisos

El catálogo de permisos no se mantiene a mano. Se descubre a partir de los endpoints protegidos de la API, de modo que cualquier nueva pantalla que use la política de permisos aparece automáticamente en el editor de roles y en las opciones de acceso. En el alcance actual expone 22 módulos y 85 permisos:

| Módulo | Acciones disponibles |
| --- | --- |
| Administracion.Usuarios | Ver, Crear, Editar, Eliminar |
| Administracion.Roles | Ver, Crear, Editar, Eliminar |
| Administracion.Permisos | Ver, Editar |
| Compras.Caficultores | Ver, Crear, Editar, Eliminar |
| Compras.Compras | Ver, Crear, Editar, Eliminar |
| Compras.Inventario | Ver, Crear |
| Compras.Secado | Crear |
| Compras.Tipos | Ver, Crear, Editar, Eliminar |
| Compras.Variedades | Ver, Crear, Editar, Eliminar |
| Costos.Lotes | Ver, Crear, Editar, Eliminar |
| Costos.Rentabilidad | Ver |
| Inventario.Existencias | Ver |
| Inventario.Lotes | Ver, Crear, Editar, Eliminar |
| Inventario.Movimientos | Ver, Crear |
| Inventario.Presentaciones | Ver, Crear, Editar, Eliminar |
| Inventario.TiposCafe | Ver, Crear, Editar, Eliminar |
| Inventario.TiposTueste | Ver, Crear, Editar, Eliminar |
| Ventas.Clientes | Ver, Crear, Editar |
| Ventas.Comisiones | Ver, Editar, Anular |
| Ventas.Precios | Ver, Crear, Editar |
| Ventas.Vendedores | Ver, Crear, Editar, Eliminar |
| Ventas.Ventas | Ver, Crear, Editar, Anular, Cancelar |

La acción **Eliminar** se usa en la interfaz como capacidad para retirar registros de las listas activas. Las acciones **Cancelar** y **Anular** aplican a ventas y exigen un motivo.

Esto implica dos reglas prácticas:

1. Si una acción no existe en la API, no aparece en el catálogo.
2. Si se retira una funcionalidad, sus permisos dejan de ofrecerse en la administración.

#### Avisos de permisos nuevos

Al iniciar, la API sincroniza el catálogo con una tabla de seguimiento:

1. Si la tabla está vacía (primer arranque), registra todos los permisos actuales como ya revisados; es la línea base y no genera avisos falsos.
2. En arranques posteriores, los permisos que aparecen por primera vez se registran como pendientes de revisión.
3. Las claves retiradas del catálogo no se borran de la tabla.

Los permisos nuevos pendientes se muestran en **Revisión de accesos**. Con `Administracion.Permisos:Editar` se pueden marcar como revisados; la operación registra la auditoría con la cantidad actualizada.

### 7.8 Roles predefinidos

El sistema siembra y mantiene seis roles predefinidos activos con **Rol base**:

1. **Admin**: todos los permisos del catálogo. Se marca como predefinido si ya existía y se le agregan automáticamente los permisos nuevos al iniciar.
2. **Supervisor**: todos los permisos fuera de módulos `Administracion.*`, excepto la acción `Eliminar`.
3. **Ventas**: todos los permisos de módulos `Ventas.*`.
4. **Compras**: todos los permisos de módulos `Compras.*`.
5. **Inventario y costos**: todos los permisos de módulos `Inventario.*` y `Costos.*`.
6. **Consulta**: acción `Ver` en todos los módulos fuera de `Administracion.*` que tengan esa acción.

La siembra es idempotente y se calcula desde el catálogo real. Si ya existe un rol personalizado con el nombre de una plantilla distinta de `Admin`, el sistema no lo sobrescribe ni lo marca como predefinido y registra una advertencia. El rol legado **User** se conserva sin cambios como rol personalizado (en una instalación nueva nace sin permisos) y no se marca como predefinido.

### 7.9 Revisión de accesos y auditoría

La ruta `/administracion/usuarios/revision` (**Administración > Seguridad > Revisión de accesos**) requiere `Administracion.Usuarios:Ver` y ofrece:

1. **Resumen de accesos** con seis tarjetas: usuarios activos, roles activos, usuarios sin rol activo, roles sin usuarios activos, usuarios con ajustes y roles predefinidos.
2. **Permisos nuevos del catálogo**: alerta y tabla con módulo, permiso y fecha de detección. El botón **Marcar como revisados** solo aparece si el usuario tiene `Administracion.Permisos:Editar`.
3. **Usuarios sin rol**: usuarios activos sin rol activo, con email, nombre y estado.
4. **Roles sin usuarios**: roles activos sin usuarios activos, con nombre e indicación de si es predefinido.
5. **Cambios recientes**: últimos 25 eventos de auditoría con fecha, actor (o **Sistema**), acción, entidad e identificador y resumen.

La pantalla muestra estados vacíos claros, carga y error; el botón **Usuarios** vuelve a la gestión de usuarios.

La **auditoría de accesos** registra cada cambio exitoso en la misma transacción de la mutación, con actor, acción, entidad, identificador, resumen legible y, cuando aplica, datos antes y después en JSON. Se auditan:

1. Roles: crear, editar datos/estado, eliminar, duplicar y actualizar permisos.
2. Usuarios: activar, desactivar, eliminar, actualizar roles, actualizar acceso y activar con acceso.
3. Invitaciones: crear, cancelar y aceptar.
4. Catálogo: marcar permisos nuevos como revisados.

Nunca se guardan contraseñas ni tokens en la auditoría. En la aceptación de una invitación el actor es el nuevo usuario. Los cambios se consultan en **Revisión de accesos** como cambios recientes.

<div style="page-break-after: always;"></div>

## 8. Módulo Inventario

### 8.1 Descripción general del propósito

El módulo **Inventario** administra el café tostado terminado: los lotes, sus existencias por gramaje y presentación, los movimientos que las modifican y los catálogos que se usan para clasificarlos.

La pantalla principal está en **Inventario > Café Tostado**. Su contenido se organiza en pestañas; solo aparecen las que el usuario puede ver según sus permisos.

### 8.2 Funcionalidades principales

1. Consultar lotes de café tostado y filtrarlos.
2. Crear lotes con sus consumos de materia prima y líneas de ingreso en una sola operación.
3. Consultar las existencias de un lote.
4. Registrar ingresos, salidas y ajustes.
5. Consultar el historial de movimientos y los consumos de materia prima.
6. Mantener los catálogos de gramajes, presentaciones y tipos de tueste. Las variedades y los tipos de compra/proceso se administran en Compras de café.
7. Regularizar lotes históricos, editar la materia prima de lotes elegibles y eliminar lotes elegibles con reversa del consumo.

### 8.3 Pantalla Lotes

#### Propósito

Permite localizar un lote, revisar sus atributos y abrir su detalle de existencias y movimientos.

#### Filtros disponibles

1. Código de lote.
2. Estado del lote: activo, agotado o bloqueado.
3. Fecha de tueste desde.
4. Fecha de tueste hasta.
5. Botón **Limpiar filtros**.

#### Columnas del listado

1. Código de lote.
2. Fecha de tueste.
3. Fecha de vencimiento.
4. Estado.
5. Atributos del lote (variedad y tipo/proceso derivados, o **Mezcla**; tipo de tueste).
6. Indicador **Sin trazabilidad** para lotes históricos bloqueados.
7. Total de paquetes.
8. Peso neto total.
9. Acción **Ver detalle**.

Los kg de materia prima, los kg producidos y el rendimiento se muestran en el detalle del lote, no en la tabla del listado.

#### Flujo de uso paso a paso

1. Abra **Inventario > Café Tostado**.
2. Ubique la pestaña **Lotes**.
3. Use los filtros si necesita encontrar un lote específico.
4. Haga clic en **Ver detalle** sobre el lote; el detalle se abre en una ventana modal.
5. Revise las existencias y los movimientos en las pestañas de la ventana modal.
6. Use **Actualizar** para recargar la información.

### 8.4 Existencias y movimientos de un lote

Al seleccionar un lote, la pantalla muestra:

1. **Existencias por presentación y tipo**: gramaje, presentación, paquetes, peso unitario, peso neto y fecha de actualización.
2. **Historial de movimientos**: fecha, tipo de movimiento, gramaje, presentación, cantidad, peso neto, usuario, observación y referencia.

Si un lote está **bloqueado**, aparece una advertencia y no se permite registrar movimientos ni venderlo. Si hay existencias asociadas a catálogos inactivos o eliminados, se muestran igualmente para conservar el historial.

El detalle muestra además los **consumos de materia prima** (compra, caficultor, variedad, tipo/proceso y kg), las listas de variedades y tipos si el lote es mezcla, los kg de materia prima, los kg producidos y el rendimiento. Para un lote histórico sin consumos, muestra **Sin trazabilidad** y la acción **Regularizar**. Las acciones **Editar materia prima**, **Editar lote** y **Eliminar lote** se muestran cuando el usuario tiene el permiso base correspondiente; si el lote no cumple las reglas de elegibilidad, el botón aparece deshabilitado y debajo se muestra el motivo (por ejemplo, **El lote tiene ventas activas**), asociado al botón para lectores de pantalla. Cuando falta el permiso base, la acción no se muestra. Una venta se considera activa solo cuando su estado es **Registrada**; las ventas canceladas o anuladas no impiden editar la materia prima ni eliminar el lote.

#### Editar materia prima de un lote

La edición corrige los consumos de materia prima de un lote ya creado sin cambiar los kg producidos ni las existencias del café terminado.

1. Abra **Inventario > Café Tostado** y seleccione el lote en la pestaña **Lotes**.
2. Verifique que el detalle muestre la acción **Editar materia prima** y haga clic en ella.
3. En el diálogo se advierte que el saldo de cada compra se ajustará por la diferencia entre el consumo actual y el nuevo, y que el costo automático de materia prima se recalculará.
4. Modifique los kilogramos de las compras actuales, retire líneas con el icono de eliminar o agregue compras nuevas con **Agregar consumo**. No repita una compra. La columna **Disponible efectivo** muestra el saldo actual más el consumo actual del lote en esa compra, que es el máximo editable; los kg deben ser positivos, con máximo 3 decimales.
5. Revise los totales de consumo actual, consumo nuevo y diferencia. Agregue una observación obligatoria de máximo 250 caracteres que explique el motivo del cambio.
6. Haga clic en **Guardar cambios**. El sistema ajusta los saldos de inventario, marca los consumos anteriores como no vigentes, registra reversas y consumos nuevos, actualiza la mezcla y el rendimiento del lote, guarda la auditoría con usuario, fecha y observación, y resincroniza el costo automático de materia prima. La pantalla refresca el detalle, la lista de lotes y el inventario de compras.

Restricciones de elegibilidad: solo se editan lotes en estado **Activo** o **Agotado**, con trazabilidad completa, sin ventas activas y sin movimientos bloqueantes; además debe existir configuración de costeo y el lote no puede ser anterior a la fecha de inicio del costeo. Se consideran ventas activas únicamente las que están en estado **Registrada**; las ventas canceladas o anuladas no bloquean la edición. Los movimientos bloqueantes son los de origen ajuste u otro; los movimientos de producción inicial, venta, cancelación de venta y anulación de venta se conservan como historial y no bloquean. Los lotes históricos sin trazabilidad deben regularizarse primero. Si el lote no es elegible, el botón **Editar materia prima** se muestra deshabilitado con el motivo visible (por ejemplo, **El lote tiene ventas activas**) y la API rechaza la operación aunque se intente por fuera del Portal. Un cambio concurrente puede devolver un conflicto y obliga a recargar el lote; si no hay saldo suficiente la edición falla sin modificar inventario ni costos.

Permisos: la acción requiere `Inventario.Lotes:Editar`, `Compras.Compras:Ver` y `Compras.Inventario:Crear` (los tres son obligatorios). Si falta el permiso base, la acción no se muestra; la API aplica la misma regla y rechaza la edición sin permisos. El historial conserva los consumos anteriores no vigentes, las reversas, los consumos nuevos y la cabecera de edición con sus detalles; no se borran movimientos ni se alteran ventas o costos históricos de ventas.

#### Registrar un movimiento

1. Seleccione el lote.
2. Haga clic en **Registrar ajuste**.
3. Elija el tipo de movimiento: **Ingreso**, **Salida**, **Ajuste positivo** o **Ajuste negativo**.
4. Seleccione gramaje y presentación.
5. Indique la cantidad de paquetes.
6. Complete la observación. Es obligatoria para los ajustes.
7. Confirme la operación.

Para una salida o un ajuste negativo, el saldo disponible debe cubrir la cantidad indicada. Si no alcanza, el sistema muestra un error y no registra el movimiento.

### 8.5 Crear un lote

1. En la pestaña **Lotes**, haga clic en **Nuevo lote**.
2. Capture el código del lote. Debe ser único y se guarda en mayúsculas.
3. Indique la fecha de producción (tueste). No puede ser futura.
4. Indique la fecha de envasado si aplica. No puede ser anterior a la producción.
5. La fecha de vencimiento la calcula el backend (producción + 3 meses); si se muestra, no puede ser anterior a las fechas anteriores.
6. Seleccione el **tipo de tueste** activo.
7. En la sección **Materia prima**, seleccione una o varias compras con saldo disponible e indique los kg a consumir. No se puede repetir una compra ni superar su saldo. Si necesita combinar variedades o tipos, el lote se marcará como **Mezcla**.
8. Agregue una observación. Es obligatoria para el alta de lote, con máximo 250 caracteres.
9. Añada una o más líneas de ingreso: presentación, tipo de café y cantidad de paquetes.
10. Revise el total de paquetes, el peso producido, la materia prima y el rendimiento estimado.
11. Haga clic en **Crear lote**.

El alta es transaccional: si falla un consumo o un ingreso, no se crea el lote ni se descuenta materia prima. No se puede crear un lote sin consumos ni sin líneas de ingreso. Las variedades y los tipos/procesos no se seleccionan en el lote: se derivan de las compras consumidas.

Si un lote combina más de una variedad o más de un tipo/proceso, queda marcado como **Mezcla** y muestra las listas. Si es simple, conserva la variedad y el tipo únicos. El rendimiento se calcula como kg producidos ÷ kg de materia prima × 100 y no se captura manualmente.

### 8.6 Catálogos del inventario

La pantalla incluye pestañas para mantener los catálogos que se usan en lotes, movimientos y ventas:

| Pestaña | Qué administra | Acciones típicas |
| --- | --- | --- |
| **Gramajes** | Empaques por peso, con código, nombre, gramos por paquete y estado | Crear, editar, eliminar |
| **Presentaciones** | Tipos de café, con código, nombre y estado | Crear, editar, eliminar |
| **Tipos de tueste** | Niveles o estilos de tueste, con código, nombre y estado | Crear, editar, eliminar |

Las variedades y los tipos de compra/proceso ya no se administran aquí: viven en **Compras de café**. Al crear un lote no se seleccionan variedad ni tipo/proceso: se derivan de las compras consumidas. El catálogo de tipos de tueste sí se selecciona en el lote.

Reglas de los catálogos:

1. Solo los catálogos **activos** se pueden seleccionar en lotes, movimientos y ventas.
2. La eliminación es lógica: el registro deja de mostrarse, pero se conserva para el historial.
3. Un gramaje con existencias históricas no permite cambiar su peso.
4. No se puede inactivar un gramaje o una presentación que tenga existencias disponibles.
5. Los tipos de tueste pueden inactivarse sin afectar las existencias. Las variedades y los tipos de compra/proceso pueden inactivarse desde Compras sin afectar las existencias.
6. El código se guarda en mayúsculas y no puede repetirse.
7. Un catálogo asociado a existencias históricas se muestra con una etiqueta de inactivo o eliminado.

### 8.7 Flujo completo de ejemplo

1. Un operador crea el gramaje **250 g**, la presentación **Grano** y el tipo de tueste **Medio** si no existen.
2. En **Compras > Compras de café** verifica que haya compras con saldo de materia prima.
3. Registra el lote **LOTE-2026-001** con fecha de producción, tipo de tueste y una observación.
4. En **Materia prima**, selecciona una compra con saldo e indica los kg a consumir. Si usa dos compras de variedades o tipos distintos, el lote se marca como **Mezcla**.
5. Añade una línea de ingreso con 40 paquetes de 250 g de café en grano.
6. El sistema descuenta la materia prima, crea la existencia y el movimiento de ingreso en una sola transacción.
7. El detalle muestra kg de materia prima, kg producidos, rendimiento y consumos.
8. Si se venden 5 paquetes, la venta descuenta la existencia y registra una salida.
9. Si la venta se cancela, el sistema restituye los paquetes con un ajuste positivo.
10. Si el lote es histórico y no tiene trazabilidad, no admite movimientos ni ventas hasta regularizarlo. Si es elegible, se puede eliminar y el sistema devuelve la materia prima a las compras.

<div style="page-break-after: always;"></div>

## 9. Módulo Ventas

### 9.1 Descripción general del propósito

El módulo **Ventas** registra la salida de café terminado, administra precios y clientes, y da seguimiento a pagos y entregas. La pantalla está en **Ventas** y se organiza en pestañas.

La venta consume existencias reales del inventario. Por eso, para registrar una venta se necesitan permisos de consulta sobre el inventario y los catálogos, además del permiso de creación de ventas.

### 9.2 Funcionalidades principales

1. Consultar el inventario disponible para vender.
2. Registrar una venta con cliente opcional y varias líneas de producto.
3. Consultar el historial de ventas y su detalle.
4. Registrar pagos y consultar el saldo pendiente.
5. Actualizar el estado de entrega.
6. Cancelar o anular una venta con motivo.
7. Mantener precios por gramaje.
8. Mantener clientes.

### 9.3 Pestaña Ventas e inventario disponible

Muestra las existencias disponibles para la venta y permite filtrarlas por lote, gramaje y presentación. Cada fila indica la cantidad de paquetes disponibles.

Los lotes con trazabilidad incompleta (**Sin trazabilidad**) no se pueden seleccionar ni vender. El panel los oculta o los muestra deshabilitados con un aviso; la API también rechaza la venta aunque se intente por fuera del Portal. Después de regularizar el lote, vuelve a estar disponible para la venta.

#### Registrar una venta

1. Abra **Ventas**.
2. En la pestaña **Ventas**, haga clic en **Nueva venta**.
3. Seleccione un cliente o déjelo vacío.
4. Por cada producto, seleccione gramaje, presentación, lote, cantidad y tarifa.
5. Verifique el precio unitario, el subtotal y el total.
6. Use **Agregar producto** si necesita más líneas.
7. Use **Validar venta** si quiere comprobar el formulario sin registrar la operación.
8. Haga clic en **Registrar venta** para confirmar.

El sistema valida que el lote y la tarifa correspondan al gramaje, que la tarifa esté activa y que la cantidad no supere las existencias disponibles. Al registrar la venta, descuenta los paquetes y crea los movimientos de salida.

### 9.4 Pestaña Historial de ventas

Permite consultar las ventas registradas y filtrarlas por:

1. Número de venta.
2. Cliente (multiselección con búsqueda).
3. Lote (multiselección con búsqueda).
4. Estado de la venta (registrada, cancelada o anulada).
5. Estado de pago (pendiente de pago, abono parcial, pagada o sin cobro).
6. Estado de entrega (pendiente de preparación, lista para entregar o entregada).
7. Rango de fechas.

Los filtros categóricos (cliente, lote, estado de venta, estado de pago y estado de entrega) permiten seleccionar varios valores; una lista vacía equivale a **Todos**. Dentro de un mismo filtro los valores seleccionados se combinan con **OR** (se muestran las ventas que coinciden con cualquiera de ellos) y entre filtros distintos se combinan con **AND** (deben cumplirse todos los filtros activos). **Sin cobro** es una opción explícita del filtro de estado de pago. Por defecto, las ventas en estado **Anulada** no aparecen en el listado del historial ni en la vista **Por cliente**; para consultarlas, seleccione explícitamente **Anulada** en el filtro de estado de venta. Las ventas **Cancelada** siguen mostrándose en el historial. La columna **Productos** desglosa las unidades vendidas por presentación (**250 g**, **454 g** y **2.500 g**, mostrando 0 cuando no se vendió esa presentación) e incluye el total de unidades de la venta, incluidos los obsequios. Las columnas **Total / Pagado** y **Estado / Estado de pago** agrupan sus valores en una sola columna para mantener la tabla compacta sin perder información.

El selector de vista ofrece **Ventas**, que muestra el listado individual de ventas, y **Por cliente**, que agrupa las ventas por cliente. Los filtros se aplican antes de agrupar, de modo que cada grupo refleja únicamente las ventas que cumplen los filtros activos. En la vista **Por cliente** la paginación es por cliente (no por venta) y el orden inicial es por **Total** descendente; las columnas de la tabla permiten cambiar el orden por cliente, ventas, unidades, total, pagado, saldo o última venta.

El resumen por cliente muestra las columnas **Cliente**, **Ventas**, **Unidades**, **Total / Pagado**, **Saldo** y **Última venta**, además de la acción para expandir el grupo. **Ventas** indica la cantidad de ventas registradas del cliente; **Unidades** suma los paquetes vendidos; **Total / Pagado** muestra el monto total y, debajo, lo pagado; **Saldo** es la diferencia pendiente y **Última venta** la fecha de la venta más reciente. Los totales y las unidades continúan sumando solo las ventas en estado **Registrada**; las ventas **Cancelada** o **Anulada** no se computan, incluso cuando las anuladas se muestran al seleccionar ese estado en el filtro, y se informan como no computables con el distintivo **N no computable(s)** en la columna **Ventas** y, cuando corresponde, un aviso informativo.

La opción **Sin cliente** está disponible en el filtro de cliente, para localizar las ventas sin cliente seleccionado, y como grupo **Sin cliente** en la vista **Por cliente**. Puede combinarse con otros clientes en el filtro y también se muestra como grupo al agrupar todas las ventas sin cliente.

Al expandir un cliente con el botón de la columna de acciones se listan sus ventas con los mismos filtros aplicados, en páginas de cinco ventas; desde cada fila se puede abrir **Ver detalle**.

La acción **Ver detalle** abre el detalle de la venta con tres pestañas:

1. **Resumen de venta**: número, fecha, cliente, estado, total, total pagado, saldo pendiente, estado de pago y estado de entrega.
2. **Pagos**: historial de pagos, formulario para registrar un pago y acción para anular un pago.
3. **Gestión**: cambio de estado de entrega, cancelación y anulación.

#### Registrar un pago

1. Abra el detalle de la venta.
2. Entre a la pestaña **Pagos**.
3. Indique el monto, la fecha, el método y una referencia si aplica.
4. Guarde el pago.

El monto debe ser mayor que cero y no puede superar el saldo pendiente. Si la venta ya está pagada, el sistema no permite registrar otro pago.

#### Anular un pago

1. Abra el detalle de la venta.
2. Entre a la pestaña **Pagos**.
3. En el historial de pagos, ubique el pago y use la acción **Anular pago**.
4. Escriba el motivo. Es obligatorio y debe tener entre 1 y 250 caracteres.
5. Confirme la operación.

El pago no se elimina: queda visible en el historial como **Anulado** con su motivo, usuario y fecha de anulación. El sistema recalcula automáticamente el total pagado, el saldo pendiente y el estado de pago de la venta.

Si la venta está **Entregada**, la anulación del pago no genera un reembolso automático; el reintegro al cliente debe gestionarse por fuera del sistema.

Esta acción está disponible solo para usuarios con el permiso **Ventas.Ventas:Eliminar**. No se permite anular pagos en ventas canceladas o anuladas, en pagos que ya estén anulados ni en ventas sin cobro.

#### Actualizar la entrega

1. Abra la pestaña **Gestión**.
2. Seleccione el nuevo estado de entrega.
3. Haga clic en **Guardar entrega**.

No se puede cambiar la entrega de una venta cancelada o anulada.

#### Cancelar o anular una venta

1. Abra la pestaña **Gestión**.
2. Elija **Cancelar venta** o **Anular venta**.
3. Escriba el motivo. Es obligatorio y no puede exceder 250 caracteres.
4. Confirme la operación.

Diferencias prácticas:

1. **Cancelar**: se usa cuando la operación comercial no se completa, por ejemplo, si el cliente desiste de la compra.
2. **Anular**: se usa para corregir errores administrativos, registros duplicados o ventas registradas incorrectamente.

En ambos casos el sistema conserva el historial y restituye los paquetes al inventario con un ajuste positivo. La cancelación y la anulación están permitidas en cualquier estado de entrega, incluida **Entregada**; en ese caso el estado de entrega se conserva, los pagos existentes se mantienen visibles pero no se reembolsan automáticamente y, si la venta tiene comisión, esta pasa a **Anulada** conservando su monto y datos de pago. Una vez cancelada o anulada la venta, ya no se pueden anular sus pagos.

A los efectos de inventario y costos, una venta está activa solo cuando su estado es **Registrada**. Las ventas **Cancelada** o **Anulada** no bloquean la edición de materia prima ni la eliminación de un lote.

### 9.5 Pestaña Precios

Permite configurar las tarifas que se usan en las ventas:

1. Nombre de la tarifa.
2. Gramaje al que aplica.
3. Precio.
4. Estado (activo o inactivo).

Flujo de uso:

1. Abra **Ventas > Precios**.
2. Haga clic en **Nueva tarifa**.
3. Capture nombre, gramaje, precio y estado.
4. Guarde.
5. Use **Editar** para cambiar una tarifa existente.
6. Use **Activar** o **Desactivar** según corresponda.

Una tarifa inactiva no se puede seleccionar en una venta nueva.

### 9.6 Pestaña Clientes

Permite administrar los datos básicos de los clientes:

1. Tipo de identificación.
2. Número de identificación.
3. Nombre o razón social.
4. Teléfono.
5. Correo electrónico.
6. Dirección.
7. Observación.
8. Estado (activo o inactivo).

Flujo de uso:

1. Abra **Ventas > Clientes**.
2. Use el buscador o el filtro de estado para localizar un cliente.
3. Haga clic en **Nuevo cliente** para crear uno.
4. Complete los datos obligatorios: seleccione el **tipo de identificación** en la lista desplegable (CC – Cédula de ciudadanía, CE – Cédula de extranjería, TI – Tarjeta de identidad, NIT – Número de Identificación Tributaria, PPT – Permiso por Protección Temporal o PA – Pasaporte; CC es la opción predeterminada), e indique el número de identificación y el nombre.
5. Guarde.
6. Use **Editar** para actualizar los datos.

El número de identificación no puede repetirse. El cliente es opcional en la venta; si no se selecciona, la venta queda registrada como **Sin cliente**.

### 9.7 Flujo completo de ejemplo

1. Se configura la tarifa **Público 250 g** para el gramaje de 250 g.
2. Se registra el cliente **Cafetería Central**.
3. Se consulta el inventario disponible y se elige un lote.
4. Se registra la venta con dos líneas de producto.
5. Se registra un abono parcial; la venta queda con saldo pendiente.
6. Se actualiza la entrega a **Lista para entregar** y luego a **Entregada**.
7. Si se requiere corregir un pago, se anula con un motivo desde la pestaña **Pagos**; el pago queda visible como anulado y se recalculan el total pagado, el saldo pendiente y el estado de pago.
8. La venta entregada también puede cancelarse o anularse con un motivo; el inventario se restituye y los pagos se conservan sin reembolso automático.
9. Si el cliente desiste, se cancela la venta con un motivo en cualquier estado de entrega y el inventario se restituye.

<div style="page-break-after: always;"></div>

## 10. Módulo Compras de café (materia prima)

### 10.1 Descripción general del propósito

El módulo **Compras** registra la recepción de café en materia prima, calcula su liquidación y conserva la trazabilidad de la compra, del secado y de su inventario. La pantalla está en **Compras > Compras de café** y se organiza en pestañas: **Compras**, **Inventario**, **Caficultores**, **Variedades** y **Tipos**. Solo aparecen las pestañas y acciones que el usuario puede ver según sus permisos.

La pestaña **Tipos** es el único catálogo de proceso/tipo de compra; **Variedades** es el único catálogo de variedades. Ambos se usan también al registrar lotes de café tostado.

Las compras de café crean y mantienen un inventario de materia prima por compra. Ese inventario es independiente del inventario de café terminado de **Inventario > Café Tostado** y es la fuente que consumen los lotes al crearse. Consumir materia prima no crea existencias de café terminado por sí solo.

### 10.2 Funcionalidades principales

1. Registrar y consultar compras de café con su variedad, su liquidación y su tipo/proceso.
2. Mantener los caficultores que entregan la materia prima.
3. Configurar los tipos de compra/proceso, su liquidación y si requieren secado.
4. Mantener las variedades de café disponibles para compras y lotes.
5. Capturar el precio de la carga al registrar cada compra.
6. Capturar un incentivo opcional y único por compra, en modalidad fija por kg o porcentaje sobre el valor base.
7. Registrar o editar el secado único de las compras que lo requieren.
8. Consultar el inventario de materia prima y sus movimientos por compra.
9. Registrar ajustes positivos o negativos con observación y permiso `Compras.Compras:Editar`.
10. Editar una compra sin lote vigente y eliminarla físicamente en cascada sin lote vigente ni costos históricos.
11. Consultar el detalle y la trazabilidad de cada compra.
12. Consultar los lotes que consumieron la compra y los kg consumidos o revertidos.
13. Usar el saldo disponible como materia prima al crear lotes en **Inventario > Café Tostado**.

### 10.3 Regla de cálculo de la carga de 125 kg

El precio se captura por **carga de café**, y una carga siempre equivale a **125 kg**. El peso de la carga no se configura en el sistema ni en cada compra.

Cada tipo de compra define cómo se liquida: un porcentaje sobre el precio de la carga y si requiere secado. La fórmula del valor base es:

```text
valorBase = redondear(
  pesoInicialKg / 125 × precioCarga × porcentajePrecioCarga / 100,
  2
)
```

El porcentaje debe ser mayor que 0 y menor o igual a 100, con máximo cuatro decimales.

Con un precio de 1.000.000 por carga y una compra de 250 kg, los valores acordados producen:

| Tipo | Porcentaje | Cálculo | Valor base |
| --- | --- | --- | --- |
| Seco | 100 % | `250 / 125 × 1.000.000 × 100 %` | 2.000.000 |
| Lavado | 50 % | `250 / 125 × 1.000.000 × 50 %` | 1.000.000 |
| Oreado | 50 % | `250 / 125 × 1.000.000 × 50 %` | 1.000.000 |

El incentivo es **opcional y único** por compra. Si se captura, se elige una sola modalidad y el valor se ingresa manualmente:

1. **Fijo por kilogramo**: `valor × pesoInicialKg`.
2. **Porcentaje sobre el valor base**: `valorBase × valor / 100`; el valor no puede superar 100.
3. **Total a pagar**: `valorBase + monto del incentivo` (si no hay incentivo, el monto es 0).

El porcentaje del incentivo se calcula sobre el valor base original del tipo, sin cascada y sin sumar otros incentivos. Para la compra seca del ejemplo (valor base 2.000.000), un incentivo fijo de 500 por kg aporta 125.000 y deja un total de 2.125.000; un incentivo del 10 % aporta 200.000 y deja un total de 2.200.000. Solo se aplica la modalidad capturada.

El pago queda guardado al registrar la compra y el secado posterior no lo recalcula. La compra se puede editar si no tiene un lote de café tostado vigente asociado y se puede eliminar físicamente en cascada si no tiene lote vigente ni costos históricos asociados.

### 10.4 Crear un caficultor

1. Abra **Compras > Compras de café**.
2. Entre a la pestaña **Caficultores**.
3. Haga clic en **Nuevo caficultor**.
4. Seleccione el **tipo de identificación** en la lista (CC – Cédula de ciudadanía, CE – Cédula de extranjería, TI – Tarjeta de identidad, NIT – Número de Identificación Tributaria, PPT – Permiso por Protección Temporal o PA – Pasaporte; CC es la opción predeterminada) e indique el número de identificación y el nombre. El número de identificación es único.
5. Complete teléfono, vereda, finca y observación si aplica.
6. Seleccione el estado y guarde.

Solo los caficultores **activos** se pueden seleccionar en una compra nueva. La eliminación es lógica: el registro deja de estar disponible para nuevas compras, pero las compras históricas conservan los datos aplicados en el momento del registro.

### 10.5 Configurar los tipos de compra y proceso

Este catálogo reemplaza al antiguo catálogo de tipos de proceso de Inventario. Un mismo registro define el tipo/proceso y cómo se liquida la compra.

1. Entre a la pestaña **Tipos**.
2. Haga clic en **Nuevo tipo**.
3. Capture un código y un nombre únicos. El código se guarda en mayúsculas.
4. Indique si el tipo **requiere secado**. Por ejemplo, un café seco no lo requiere; un café lavado u oreado sí.
5. Capture el **porcentaje sobre el precio de la carga**. Debe ser mayor que 0 y menor o igual a 100, con máximo cuatro decimales. El formulario propone 100 % para un tipo nuevo.
6. Seleccione el estado y guarde.

La pantalla explica la fórmula del valor base y muestra el porcentaje y la bandera de secado en la tabla de tipos. La configuración acordada para los tipos habituales es:

| Tipo | Porcentaje sobre el precio de la carga | Requiere secado |
| --- | --- | --- |
| Seco | 100 % | No |
| Lavado | 50 % | Sí |
| Oreado | 50 % | Sí |

Solo los tipos activos se pueden usar en compras nuevas. Si un tipo cambia después de una compra, el detalle histórico mantiene el código, el nombre, la bandera de secado y el porcentaje aplicado; los cambios no alteran compras anteriores.

### 10.5.1 Configurar las variedades

1. Entre a la pestaña **Variedades**.
2. Haga clic en **Nueva variedad**.
3. Capture un código y un nombre únicos. El código se guarda en mayúsculas.
4. Seleccione el estado y guarde.

Solo las variedades activas se pueden seleccionar en compras nuevas y en lotes de café tostado. La eliminación es lógica: las compras y lotes históricos conservan los datos aplicados.

### 10.6 Capturar el incentivo opcional

El incentivo no se configura en un catálogo. Se captura al registrar la compra y es **opcional**: puede dejarse vacío o registrar como máximo uno.

1. En el formulario de compra, deje el selector de modalidad vacío si no aplica incentivo.
2. Para aplicar uno, elija la modalidad: **Fijo por kg** o **% sobre valor base**.
3. Capture el **valor manual**. Debe ser mayor que cero, admitir máximo cuatro decimales y, en la modalidad porcentual, no superar 100.
4. La vista previa muestra el monto calculado sobre el valor base del tipo seleccionado.

No existe pestaña de incentivos, catálogo, endpoint `/incentivos` ni permiso `Compras.Incentivos`. El incentivo se calcula sobre el valor base original: el fijo multiplica el valor por el peso inicial y el porcentual aplica el valor sobre el valor base, sin cascada. Queda congelado en la compra al registrarla; cambiarlo después no altera compras históricas.

### 10.7 Registrar una compra

1. Entre a la pestaña **Compras** y haga clic en **Nueva compra**.
2. Seleccione un caficultor activo.
3. Indique la fecha de compra. Por defecto es la fecha actual y no puede ser futura.
4. Seleccione una variedad activa.
5. Seleccione un tipo de compra/proceso activo. La pantalla indica si requiere secado y la condición de liquidación del tipo.
6. Capture el peso inicial en kilogramos. Debe ser mayor que cero y admite máximo tres decimales.
7. Capture el **precio por carga de 125 kg**. Es obligatorio, debe ser mayor que cero y admite máximo dos decimales. La pantalla muestra el equivalente por kilogramo.
8. Capture el **incentivo opcional** si aplica: elija modalidad y valor manual, o déjelo vacío. La vista previa usa el precio ingresado y los parámetros del tipo seleccionado.
9. Agregue una observación si es necesario.
10. Haga clic en **Registrar compra**.

El servidor vuelve a calcular la liquidación y esos valores son los definitivos. Al registrar, se asigna un número de compra, se guardan los datos aplicados de caficultor, variedad, tipo, precio de la carga, porcentaje sobre la carga y el incentivo único si se capturó, y se crea el evento de trazabilidad **Registro**.

El precio de la carga y las condiciones del tipo quedan guardados en esa compra. Cambiar el catálogo de precios o tipos después no altera las compras existentes; solo una edición explícita de la compra recalcula la liquidación con el tipo y el precio vigentes.

Una compra registrada se puede editar si no está asociada a un lote de café tostado vigente (los lotes eliminados no bloquean). La edición se bloquea si el cambio de tipo modifica la bandera `RequiereSecado` y ya existe un secado registrado. La eliminación es física y en cascada, y solo procede si la compra no tiene un lote vigente ni costos históricos asociados; conserva los lotes eliminados y bloquea cuando existen snapshots de costos históricos.

### 10.8 Consultar la liquidación y el detalle

La pestaña **Compras** permite filtrar por número de compra, caficultor, tipo, estado y rango de fechas. La tabla muestra número, fecha, caficultor, tipo, variedad, peso inicial, valor base, incentivo, total y estado. Las compras históricas sin variedad muestran **No especificado**.

La acción **Ver detalle** abre:

1. **Información general**: número, fecha, estado, caficultor, tipo y variedad con los datos aplicados, y si requiere secado.
2. **Liquidación**: peso inicial, precio por carga aplicado, peso de carga aplicado (125 kg), porcentaje aplicado sobre el precio de la carga, valor base, incentivo con modalidad, valor aplicado y monto (o la indicación de que no hubo incentivo), valor de incentivos y total a pagar. La pantalla aclara que al editar la compra la liquidación se recalcula con el tipo y el precio vigentes.
3. **Inventario de materia prima**: kg comprados, kg secados, pendiente de secado, kg consumidos, ajustes netos, kg disponibles y estado calculado.
4. **Secado**: registro único con fechas, peso final, reducción en kilogramos y porcentaje, estado de completado y usuario.
5. **Movimientos de inventario**: entradas por compra o secado, consumos, reversas y ajustes, con fecha, peso, referencia, usuario y observación.
6. **Trazabilidad**: eventos de la compra en orden cronológico, incluidos registro, secado y edición.

Los estados de la compra son **Registrada** y **Secado completado**. El estado del inventario es calculado y puede ser **Pendiente de secado**, **En secado**, **Secado completado**, **Parcialmente utilizada** o **Agotada**.

### 10.9 Consultar el inventario de materia prima

La pestaña **Inventario** muestra una fila por compra con:

1. Número, fecha, caficultor, tipo y variedad.
2. Kg comprados, kg secados, kg consumidos, ajustes netos y kg disponibles.
3. Estado calculado y pendiente de secado cuando aplica.

Los filtros permiten acotar por caficultor, variedad, tipo, estado y disponibilidad. La acción **Ver inventario** abre el detalle de la compra con su secado y movimientos.

### 10.10 Registrar o editar el secado

1. Abra el detalle de una compra que requiera secado.
2. Haga clic en **Registrar secado** o **Editar secado**. La acción requiere **Crear** en `Compras.Secado`.
3. Indique la fecha de recolección. No puede ser futura.
4. Capture el **peso final**. Debe ser mayor que cero, máximo tres decimales y no puede superar el peso inicial de la compra.
5. Agregue una observación si aplica.
6. Marque **Secado completado** si el proceso terminó y confirme.

El sistema calcula `reduccionKg = pesoInicialKg - pesoFinalKg`, con el porcentaje sobre el peso inicial. Cada compra tiene un único registro de secado; mientras esté parcial se puede editar y cada cambio ajusta el saldo disponible y actualiza el mismo movimiento `EntradaSecado`. Al marcarlo como completo se registra la fecha de pesaje y se bloquean cambios posteriores. El secado **no recalcula el pago**: el valor base, el incentivo y el total a pagar permanecen iguales.

### 10.11 Ajustar el inventario de una compra

1. Abra el detalle de la compra con permiso **Compras.Compras:Editar**.
2. Haga clic en **Ajustar materia prima**.
3. Indique el **peso disponible objetivo** en kilogramos (mayor o igual a cero, máximo tres decimales).
4. Escriba la observación. Es obligatoria, máximo 250 caracteres.
5. Confirme. El sistema calcula la diferencia frente al saldo actual y registra un movimiento `AjustePositivo` o `AjusteNegativo` en el ledger con fecha, usuario, referencia y observación.

El ajuste no modifica el peso consumido (`PesoConsumidoKg`) ni la liquidación de la compra. Se rechaza si la compra tiene un lote de café tostado vigente asociado; los lotes **Eliminado** no bloquean.

### 10.11.1 Editar una compra

1. Abra el detalle de la compra. La tarjeta **Editar compra** solo aparece con **Compras.Compras:Editar** y muestra el motivo si la edición está bloqueada.
2. Haga clic en **Editar compra** y ajuste caficultor, fecha, tipo, variedad, peso inicial, precio de la carga, incentivo u observación.
3. Guarde. El sistema recalcula la liquidación con el tipo y el precio vigentes, actualiza los snapshots, ajusta el inventario por la diferencia de peso y registra el evento **Edición**.

La edición se permite sin lote vigente o con lotes eliminados. Se bloquea si la compra está asociada a un lote de café tostado vigente o si el cambio de tipo modifica `RequiereSecado` y ya existe un secado registrado. Los snapshots de costos históricos no se modifican.

### 10.11.2 Eliminar una compra

1. Abra el detalle de la compra con permiso **Compras.Compras:Eliminar**.
2. Revise la tarjeta **Eliminar compra**: si la compra no es elegible se muestra el motivo (lote vigente o costos históricos).
3. Si es elegible, haga clic en **Eliminar compra** y confirme.

La eliminación es física y en cascada: borra la compra, su liquidación, incentivos, secado, inventario, movimientos y eventos, incluidos los movimientos asociados a lotes **Eliminado**. No se permite si existe un lote de café tostado vigente o costos históricos asociados; en ese caso los lotes, snapshots de costos y referencias `Restrict` se conservan.

### 10.12 Revisar la trazabilidad

El detalle de la compra muestra los eventos en orden cronológico:

1. **Registro**: creación de la compra con su liquidación guardada.
2. **Secado registrado**: registro o actualización del secado.
3. **Edición**: actualización de los datos de la compra.

Cada evento muestra su fecha, descripción y usuario cuando está disponible. El inventario de materia prima agrega su propio ledger de movimientos —entradas, consumos de lotes, reversas y ajustes— separado del inventario de café terminado. En el detalle también se ven los lotes que consumieron la compra y los kg correspondientes.

### 10.13 Flujo completo de ejemplo

1. Se crea el caficultor **Juan Pérez** con su identificación única.
2. Se configura el tipo **Lavado** con **Requiere secado = Sí** y porcentaje de **50 %**.
3. Se registra una compra de **250 kg** de café lavado, variedad **Castillo**, con un precio manual de **1.000.000** por carga.
4. Se captura un incentivo opcional: **Fijo por kg** de **500**. La liquidación muestra valor base 1.000.000, incentivo por 125.000 y total 1.125.000. El inventario nace en cero y pendiente de 250 kg.
5. Si en lugar del fijo se hubiera capturado un incentivo del **10 %**, el monto sería 100.000 y el total 1.100.000. Solo se aplica una modalidad.
6. Se registra el secado único con 190 kg finales: el inventario disponible sube a 190 kg, el pendiente queda en cero y la compra pasa a **Secado completado**.
7. El total a pagar sigue siendo 1.125.000 y la trazabilidad muestra **Registro** y **Secado registrado**. El secado no recalcula el valor base ni el incentivo.
8. En **Inventario > Café Tostado** se crea un lote que consume 100 kg de esa compra. El saldo de materia prima baja a 90 kg y el lote muestra 100 kg de materia prima, el peso producido y su rendimiento.
9. Si el lote se elimina sin ventas activas ni movimientos bloqueantes (las ventas canceladas o anuladas no bloquean), el sistema devuelve los 100 kg al saldo de la compra y conserva el historial de consumo y reversa.
10. Un lote histórico sin consumos aparece como **Sin trazabilidad** y no se puede vender hasta regularizarlo con saldo actual.

### 10.14 Regularizar un lote histórico

1. Abra **Inventario > Café Tostado** y localice un lote con el indicador **Sin trazabilidad**.
2. Abra el detalle y haga clic en **Regularizar**. La acción requiere `Inventario.Lotes:Editar`, `Compras.Compras:Ver` y `Compras.Inventario:Crear` (los tres son obligatorios).
3. Seleccione una o varias compras con saldo disponible e indique los kg consumidos. No repita compras ni supere el saldo.
4. Confirme. El sistema descuenta el saldo actual, registra los consumos con la fecha del lote y completa kg de materia prima, mezcla, variedades/tipos, peso producido y auditoría.
5. Si no hay saldo suficiente, la operación falla y el lote sigue bloqueado. No se modifican ventas ni movimientos históricos.

### 10.15 Eliminar un lote con reversa

1. Abra el detalle de un lote. Si no es elegible, **Eliminar lote** se muestra deshabilitado con el motivo visible.
2. Haga clic en **Eliminar lote** y confirme. La acción requiere `Inventario.Lotes:Eliminar`.
3. El sistema solo permite la eliminación si el lote no tiene ventas activas ni movimientos bloqueantes. Se consideran ventas activas solo las que están en estado **Registrada**; las ventas canceladas o anuladas no bloquean. Los movimientos bloqueantes son los de origen ajuste u otro; producción inicial, venta, cancelación de venta y anulación de venta se conservan como historial.
4. Por cada consumo registra una reversa y devuelve el saldo a la compra. El lote queda **Eliminado** y deja de mostrarse.
5. El historial de la compra conserva el consumo original y la reversa. No se borran físicamente lotes, existencias ni movimientos.

### 10.16 Editar materia prima de un lote

1. Abra **Inventario > Café Tostado** y seleccione un lote. Si no es elegible, la acción **Editar materia prima** se muestra deshabilitada con el motivo visible.
2. Haga clic en **Editar materia prima**. La acción requiere `Inventario.Lotes:Editar`, `Compras.Compras:Ver` y `Compras.Inventario:Crear` (los tres son obligatorios).
3. Ajuste los kg de las compras actuales, retire consumos o agregue compras nuevas sin superar el disponible efectivo de cada compra. No repita compras y use pesos positivos de máximo 3 decimales.
4. Escriba la observación obligatoria (máximo 250 caracteres) y confirme con **Guardar cambios**.
5. El sistema versiona el ledger: marca los consumos anteriores como no vigentes, registra reversas y consumos nuevos, ajusta `PesoDisponibleKg` y `PesoConsumidoKg` por diferencias, recalcula la mezcla y el rendimiento, conserva los kg producidos y las existencias, y resincroniza el costo automático de materia prima en la misma transacción.
6. Si falla por falta de materia prima, permisos, lote inexistente o conflicto de concurrencia, no se modifica nada y se muestra el error correspondiente.
7. No se editan lotes bloqueados, eliminados, sin trazabilidad completa, históricos anteriores al inicio de costeo, con movimientos bloqueantes ni con ventas activas. Se consideran ventas activas únicamente las que están en estado **Registrada**; las ventas canceladas o anuladas no bloquean la edición. Los movimientos bloqueantes son los de origen ajuste u otro; producción inicial, venta, cancelación de venta y anulación de venta no bloquean.

### 10.17 Permisos del módulo

Las pestañas y acciones dependen de los permisos **Compras.Compras**, **Compras.Inventario**, **Compras.Caficultores**, **Compras.Tipos**, **Compras.Variedades** y **Compras.Secado**. Para registrar una compra se requiere **Crear** en Compras.Compras y consulta de los catálogos necesarios; el incentivo opcional se captura con ese mismo permiso y no tiene permiso propio. Para editar una compra o ajustar su inventario de materia prima se requiere **Editar** en `Compras.Compras`; para eliminarla, **Eliminar** en `Compras.Compras`. Para registrar el secado se requiere **Crear** en Compras.Secado. Para consultar el inventario se requiere **Ver** en Compras.Inventario.

La regularización de un lote requiere **Editar** en `Inventario.Lotes`, **Ver** en `Compras.Compras` y **Crear** en `Compras.Inventario` (los tres son obligatorios). La eliminación requiere **Eliminar** en `Inventario.Lotes`. La edición de materia prima requiere **Editar** en `Inventario.Lotes`, **Ver** en `Compras.Compras` y **Crear** en `Compras.Inventario` (los tres son obligatorios). Cuando falta el permiso base, la acción correspondiente no se muestra. Las variedades se consultan y administran con **Compras.Variedades**.

<div style="page-break-after: always;"></div>

## 11. Módulo Costos y rentabilidad

### 11.1 Descripción general del propósito

El módulo **Costos** responde cuánto costó producir cada lote, cuánto de ese costo es materia prima, cuánto se ganó al vender y qué gasto adicional está afectando el margen. No reemplaza Compras, Inventario ni Ventas: toma sus datos, agrega el ledger económico y conserva un snapshot en cada venta para que un cambio posterior de costos no altere la historia.

El alcance es COP sin IVA ni retenciones. Los costos de producción y los gastos de comercialización se presentan separados. La comisión del vendedor se descuenta después de la utilidad bruta para obtener la utilidad neta.

### 11.2 Pantallas y navegación

El menú **Costos** abre `/costos` y está visible con `Costos.Rentabilidad:Ver`, `Ventas.Vendedores:Ver` o `Ventas.Comisiones:Ver`. La pantalla se organiza en tres secciones principales:

1. **Resumen**: KPIs del período, tarjeta de primeros pasos, evolución de márgenes, lotes y análisis; incluye el **simulador** integrado en una sección desplegable. Requiere `Costos.Rentabilidad:Ver`.
2. **Lotes**: filtros por fecha, estado de costeo, variedad y margen; permite abrir la hoja de costos. Requiere `Costos.Rentabilidad:Ver`.
3. **Configuración**: contiene únicamente **Vendedores y comisiones**: catálogo de vendedores, reglas de comisión y comisiones de venta. Se muestra con `Ventas.Vendedores:Ver` o `Ventas.Comisiones:Ver`. No existe gestión de conceptos de costo, tarifas de costo, parámetros de costeo ni estimados.

Las pestañas y subsecciones sin permiso no se muestran. La sección y subsección activas se sincronizan en la URL (`seccion=resumen`, `seccion=lotes` o `seccion=configuracion` con `config=comisiones`); si se solicita una no disponible, se abre la primera permitida. La API vuelve a validar el permiso en cada operación.

La **hoja de costos** se abre en `/costos/lotes/{id}` desde la pestaña Lotes, desde el Resumen o desde el lote en **Inventario > Café Tostado**. El formulario de venta en `/dashboard/ventas` permite elegir vendedor y muestra la comisión y el margen de cada línea.

### 11.3 Configuración: vendedores y comisiones

La única configuración del módulo **Costos** es **Vendedores y comisiones**:

- **Vendedores**: catálogo compacto con nombre, resumen legible de su regla (por ejemplo, porcentaje de la venta o valor fijo por unidad), estado y acciones. El diálogo de vendedor pide nombre y regla de comisión; el documento y los demás datos están en **Opciones avanzadas**.
- **Reglas de comisión**: se consultan y editan en la sección desplegable **Reglas de comisión** de **Vendedores**. Si el usuario tiene permiso de edición de comisiones, el selector de regla permite crear una regla nueva en línea (nombre, modalidad y valor; vigencia y observación en las opciones avanzadas).
- **Comisiones**: pestañas **Pendientes**, **Pagadas** y **Todas**, con filtros por vendedor y rango de fechas, pago y anulación auditados.

### 11.4 Hoja de costos: materia prima automática, gastos adicionales y ajustes

Al confirmar un lote en **Inventario > Café Tostado**, el sistema consolida automáticamente su **materia prima**:

1. Toma cada consumo de compras del lote y calcula su costo con `TotalPagar` de la compra y el peso final del secado cuando está completo; si el secado no está completo o el peso final es cero, usa el peso inicial.
2. El monto es kilogramos consumidos por costo/kg y queda trazado por cada consumo en el detalle del costo.
3. El lote tiene un único costo activo de materia prima, que se actualiza de forma idempotente si cambian los consumos. La materia prima automática no se edita ni se elimina: se sincroniza desde los consumos del lote.

El resto de los costos de producción se captura como **gastos adicionales** con solo dos datos:

1. **Concepto**: texto libre o sugerido por el sistema (por ejemplo Maquila, Transporte o Bolsas).
2. **Valor total**: monto total del gasto para todo el lote, en COP con máximo dos decimales.

El diálogo de registro o edición pide **Concepto** y **Monto**. El gasto se registra en la fecha actual y se distribuye automáticamente entre las presentaciones. Cualquier gasto adicional activo puede editarse o eliminarse lógicamente en cualquier momento, salvo que el lote sea histórico. Si el lote ya tiene ventas, el cambio se refleja en las líneas de venta activas mediante ajustes trazables; también se puede registrar un **gasto posterior** con concepto propio. No se crean ajustes manuales nuevos.

Los **ajustes** históricos registrados antes de retirar la acción **Corregir con ajuste** se conservan en el ledger con su motivo y auditoría, pueden editarse o eliminarse lógicamente y se consultan en una sección desplegable. Toda edición, eliminación o gasto posterior a la venta genera automáticamente los ajustes trazables de venta correspondientes.

La tabla compacta de costos muestra materia prima automática, gastos adicionales y ajustes con su clase, monto vigente y detalle expandible por fila. El resumen de costos lista materia prima, gastos adicionales, ajustes y total.

Reglas de edición:

- Cualquier costo activo del lote (gasto adicional o ajuste histórico) puede editarse o eliminarse lógicamente antes o después de la primera venta. La eliminación marca el costo como **Anulado** y conserva su fila, historial y auditoría.
- La materia prima automática no se edita ni se elimina; se sincroniza desde los consumos del lote.
- Después de la primera venta, editar, eliminar o registrar un gasto recalcula el costo real unitario vigente redistribuyéndose entre todas las unidades producidas del lote y agrega **ajustes trazables por cada línea de venta activa** para actualizar su costo de ventas. Los ajustes de venta son acumulativos: no se sobrescriben ni se borran, los snapshots originales de cada venta se conservan intactos, las ventas canceladas o anuladas no se modifican y las comisiones pagadas no se recalculan.
- Los lotes históricos no se recalculan ni admiten cambios de costos.
- Si el lote se elimina, sus costos se marcan como anulados y no se borran.

### 11.5 Distribución automática por kg producido

El costo total de producción del lote (materia prima, gastos adicionales y ajustes) se distribuye automáticamente entre los SKU con producción en proporción a sus **kg netos producidos**:

```text
participación del SKU = kg netos producidos del SKU / kg netos producidos del lote
costo asignado = costo total de producción del lote × participación
```

La producción neta usa los ingresos iniciales más ajustes positivos menos ajustes negativos, sin ventas: vender no cambia el costo unitario. Si un lote no tiene kg netos producidos, el sistema usa un fallback por unidades y lo informa como advertencia. El residual de redondeo se asigna al SKU de mayor monto para que la suma de las asignaciones coincida con el costo total del lote.

La hoja muestra en el encabezado el costo total, costo por kg, utilidad neta y margen neto; el resto de indicadores (variedad, kg de materia prima, kg producidos, rendimiento, merma, costo unitario promedio e ingresos) está en **Ver más indicadores**. Por presentación muestra producidas, vendidas, disponibles, kg, costo asignado, costo unitario, costo del inventario disponible, precio promedio, ingreso, costo vendido, comisión asignada, utilidad y margen. También muestra costo total, costo por kg, rendimiento, merma y costo aproximado de la merma.

### 11.6 Venta, vendedor, comisión y margen

En **Ventas > Ventas** cada línea elige lote, presentación, tipo de café, precio y cantidad. El formulario consulta la previsualización de costo, utilidad y margen de la línea y advierte si el lote no está costeado. Al guardar, el backend congela en la línea:

- `LoteCafeId`;
- costo unitario y total de materia prima aplicados;
- costo unitario y total de producción aplicados;
- utilidad y margen de la línea.

La venta admite un **vendedor activo con regla vigente**. La comisión se calcula una sola vez y se congela con los snapshots de vendedor, regla, modalidad, valor, base y monto. Modalidades:

1. **Porcentaje del total de la venta**: base = total de la venta.
2. **Monto fijo por venta**: monto fijo.
3. **Monto fijo por unidad vendida**: valor por paquete vendido.
4. **Porcentaje de la utilidad bruta**: base = total de la venta menos costo de producción aplicado. Exige costo en todas las líneas; si falta, la venta se rechaza con un mensaje claro.

El panel de **Comisiones** se organiza en pestañas **Pendientes** (predeterminada), **Pagadas** y **Todas**, con filtros desplegables por vendedor y rango de fechas. La tabla muestra venta, vendedor, modalidad, valor aplicado, base, monto, estado, fechas de cálculo y pago. Estados de la comisión: **Pendiente**, **Pagada** y **Anulada**. Al marcar **Pagada**, el diálogo pide la fecha de pago y deja referencia y observación en **Más detalles**; una comisión pagada no se borra: se conserva con fecha, referencia y usuario. Al **cancelar** o **anular** la venta, el stock se restituye y la comisión pasa a **Anulada** conservando monto y motivo; el diálogo de anulación exige el motivo. Las ventas históricas sin lote o sin costo siguen funcionando con valores nulos y se excluyen de los márgenes.

### 11.7 Reportes y simulador

La sección **Resumen** y la hoja del lote presentan:

- cuatro KPIs principales: ingresos, costo de producción vendido, utilidad neta y margen neto;
- **Ver más indicadores** con comisión, utilidad bruta, margen bruto y lotes con costeo pendiente;
- una tarjeta de **Primeros pasos** con accesos a Configuración, Lotes y Ventas cuando el período no tiene ventas; se puede cerrar;
- avisos de cobertura de costos y advertencias del período;
- evolución de márgenes y tabla de lotes con código, fecha, kg producidos, costo/kg, unidades vendidas, disponibles, ingreso, utilidad neta, margen y estado de costeo;
- **Ver análisis** con el Pareto de costos y el margen por lote.

Los avisos de cobertura y las advertencias del período informan si alguna línea de venta no tiene costo trazable; el detalle por lote se consulta en la hoja de costos, que muestra **Alertas del lote** cuando faltan costos o hay advertencias del cálculo.

El **simulador** no es una pestaña independiente: está integrado en **Resumen** dentro de la sección desplegable **Simular escenario** y solo se carga al expandirla. Permite ajustar precio, costo y volumen en porcentaje y elegir el alcance (un lote o todos); muestra ingresos, costo vendido, comisión, utilidad neta y margen neto actuales vs simulados, y un comparativo por lote desplegable. No persiste nada ni modifica ventas, costos, comisiones o inventario. Si la cobertura de costos es baja, muestra una advertencia sobre la proyección.

### 11.8 Flujo paso a paso

1. Registre la compra de café y complete el secado. El costo de materia prima usará el peso final cuando el secado esté completo.
2. Cree el lote consumiendo una o varias compras e indique las presentaciones y paquetes producidos. Verifique que la materia prima automática quedó calculada desde los consumos.
3. Abra la hoja de costos en **Costos** o desde **Inventario > Café Tostado**.
4. Registre los gastos adicionales con **Registrar gasto**, indicando solo el concepto (por ejemplo Maquila, Transporte o Bolsas) y el valor total del lote.
5. Revise la distribución automática por kg producido, el costo total, el costo por kg y el costo unitario por presentación.
6. Si el lote ya tiene ventas, puede editar o eliminar un gasto o ajuste existente (salvo materia prima), o registrar un gasto posterior o un ajuste con monto y motivo. Los cambios generan ajustes por línea de venta activa; los snapshots originales se conservan y las ventas canceladas o anuladas no se modifican.
7. En **Costos > Configuración > Vendedores y comisiones**, cree el vendedor y su regla (o regla nueva en línea). Verifique en la venta la comisión y el margen de cada línea.
8. Registre la venta, consulte la comisión en la pestaña **Pendientes**, la utilidad bruta/neta y el margen en el detalle y en la hoja del lote.
9. Cancele una venta de prueba y confirme que el stock se restituye y que la comisión queda **Anulada** con su motivo.
10. Abra **Costos > Resumen**, revise KPIs, primeros pasos y análisis, y expanda **Simular escenario** para ejecutar una simulación. Al terminar, compruebe que los costos y el inventario no cambiaron.
11. Para lotes o ventas anteriores a la fecha de inicio, confirme que se muestran como históricos, sin costeo y excluidos de márgenes.

### 11.9 Ejemplo práctico

Un lote consume **60 kg de la compra A** (costo seco 5.000/kg) y **20 kg de la compra B** (costo seco 7.200/kg):

```text
Materia prima = 60 × 5.000 + 20 × 7.200 = 444.000
```

Produce 123 paquetes de 250 g, 71 de 454 g y 2 de 2.500 g (196 paquetes, 67,984 kg). Registra gastos adicionales con concepto y valor total: Maquila 117.976, Empaque/Bolsas 142.700, Etiquetas 31.730, Transporte 50.000 y Selección 40.000, por **382.406**. El costo total es **826.406** y se distribuye automáticamente entre los tres SKU en proporción a sus kg producidos (30,75 / 32,234 / 5,00 kg); los costos unitarios de referencia son 3.038,97 / 5.518,77 / 30.389,73.

Si se venden 80, 40 y 1 paquete a 9.000, 16.000 y 65.000, los ingresos son **1.425.000**, la comisión del 5 % es **71.250** y la utilidad neta ronda **857.865** con margen neto de **60,20 %**. El cálculo interno usa costo unitario a 6 decimales y moneda a 2; por eso pueden aparecer diferencias de centavos frente a cálculos hechos con el unitario ya redondeado.

### 11.10 Permisos del módulo

| Módulo | Acciones | Uso |
| --- | --- | --- |
| `Costos.Lotes` | Ver, Crear, Editar, Eliminar | Hoja de costos, gastos adicionales, ajustes y anulaciones |
| `Costos.Rentabilidad` | Ver | Resumen, Lotes y simulador |
| `Ventas.Vendedores` | Ver, Crear, Editar, Eliminar | Configuración > Vendedores y comisiones: catálogo de vendedores |
| `Ventas.Comisiones` | Ver, Editar, Anular | Reglas de comisión, pago y anulación de comisiones |

La sección **Resumen** y **Lotes** requieren `Costos.Rentabilidad:Ver`. La sección **Configuración** aparece con `Ventas.Vendedores:Ver` o `Ventas.Comisiones:Ver`. Las acciones de registro sobre la hoja requieren `Costos.Lotes:Crear`; la edición o eliminación de cualquier costo salvo materia prima requiere `Costos.Lotes:Editar` o `Costos.Lotes:Eliminar` según la acción, sin bloqueo por ventas; los cambios posteriores a la venta generan ajustes trazables. Crear una regla desde el diálogo de vendedor requiere `Ventas.Comisiones:Editar` (o el permiso de administración de reglas correspondiente).

### 11.11 Buenas prácticas específicas

1. Verifique que los consumos del lote y el secado estén completos: de ellos depende el costo automático de materia prima.
2. Registre los gastos adicionales con un concepto claro y su valor total respaldado por factura o soporte.
3. Revise la distribución por kg producido y la cobertura de costos antes de conclusiones de margen. Una cobertura menor al 100 % se muestra como advertencia.
4. Si corrige un costo después de vender, hágalo desde la hoja mediante edición, eliminación lógica o un ajuste con motivo; el sistema conserva los snapshots y genera los ajustes de venta trazables.
5. Cancele o anule la venta cuando corresponda; no borre ni edite la comisión por fuera del flujo.
6. Mantenga la fecha de inicio del costeo documentada: los datos anteriores son históricos y no se recalculan.
7. Ejecute `DOCS/CONCILIACION-COSTOS.sql` después de la migración y del smoke para detectar duplicados, huérfanos o backfill.

## 12. Proceso integral de seguridad y accesos

### 12.1 Secuencia recomendada

1. Cree la cuenta desde **Administración > Usuarios > Nuevo usuario** mediante invitación o permita que la persona se auto-registre en `/register`.
2. Si es invitación, comparta el enlace de un solo uso; la persona define su contraseña y la cuenta queda **Activa**. Si es auto-registro, la cuenta queda **Pendiente activación**.
3. Para cuentas pendientes, use **Activar y configurar acceso** para activar y guardar roles y ajustes en una sola operación.
4. Si hace falta un perfil nuevo, duplique un rol predefinido o cree un rol personalizado en **Administración > Roles**.
5. Ajuste los permisos en la matriz o aplique concesiones/revocaciones individuales en el asistente de acceso.
6. Guarde y verifique que el usuario vea las pantallas esperadas.
7. Revise periódicamente **Administración > Revisión de accesos** para detectar permisos nuevos, usuarios sin rol y roles sin usuarios.

### 12.2 Escenario práctico: habilitar a una persona nueva

Opción A, por invitación:

1. El administrador crea la invitación con email, nombre, rol y ajustes.
2. Copia el enlace y lo comparte por un canal seguro.
3. La persona abre el enlace, define su contraseña y acepta la invitación.
4. La cuenta queda activa y la persona inicia sesión con los permisos preconfigurados.

Opción B, por auto-registro:

1. La persona se registra con su correo corporativo y queda en estado **Pendiente de activación**.
2. El administrador la habilita con **Activar y configurar acceso**, eligiendo roles y ajustes en el mismo asistente.
3. La persona inicia sesión y confirma que ve las pantallas autorizadas.

### 12.3 Escenario práctico: crear un perfil de solo consulta

1. En **Roles**, duplique el rol predefinido **Consulta** o cree el rol **Consulta operativa**.
2. Verifique o asigne **Ver** en los módulos de Inventario, Ventas y Compras que deba consultar; evite permisos de Administración si no los necesita.
3. Guarde.
4. En **Usuarios**, asigne ese rol a la persona correspondiente.
5. Verificar que la persona pueda consultar sin ver botones de edición o eliminación.

### 12.4 Escenario práctico: separar inventario y ventas

1. Duplicar el rol predefinido **Inventario y costos** si hace falta un perfil ajustado o crear **Operador de inventario** con permisos de lotes, existencias y movimientos.
2. Duplicar el rol predefinido **Ventas** o crear **Vendedor** con permisos de ventas, precios y clientes.
3. Asignar cada rol a las personas correspondientes.
4. Verificar que el operador no pueda registrar ventas y que el vendedor no pueda modificar movimientos de inventario.

### 12.5 Escenario práctico: retirar acceso a una persona

1. En **Usuarios**, ubicar la cuenta.
2. Usar **Desactivar** si el acceso debe poder reactivarse.
3. Usar **Eliminar** si la cuenta debe salir de las listas activas.
4. Si la persona tenía una invitación pendiente, usar **Cancelar invitación** en la sección **Invitaciones**.
5. Recuerde que no se puede desactivar, eliminar ni quitar el rol `Admin` al último administrador activo.

### 12.6 Escenario práctico: aplicar una excepción individual

1. En **Usuarios**, abra **Editar acceso** para un usuario activo o inactivo.
2. Seleccione sus roles y pase al **Resumen de acceso**.
3. Pulse **Ajustar permisos** y marque o desmarque el permiso necesario: se mostrará como **Concedido** o **Revocado**.
4. Use **Limpiar ajustes** si desea volver a los permisos heredados de los roles.
5. Guarde el acceso. La columna **Acceso** mostrará el distintivo **N ajustes**.

### 12.7 Revisión periódica y auditoría

1. Abra **Administración > Revisión de accesos**.
2. Revise usuarios activos sin rol y roles activos sin usuarios.
3. Si hay permisos nuevos del catálogo, determine si deben asignarse a algún rol y use **Marcar como revisados**.
4. Consulte **Cambios recientes** para verificar quién realizó los últimos cambios de acceso y qué acción ejecutó.

### 12.8 Verificación de consistencia

Después de un cambio de seguridad, conviene validar:

1. Que el usuario pueda iniciar sesión.
2. Que vea solo las opciones permitidas.
3. Que las acciones sensibles estén bloqueadas cuando corresponda.
4. Que los permisos de inventario y ventas correspondan a la función real de la persona.
5. Que las excepciones individuales (concesiones y revocaciones) se reflejen en la sesión y en la API.
6. Que **Revisión de accesos** no muestre pendientes que deban corregirse.

<div style="page-break-after: always;"></div>

## 13. Buenas prácticas administrativas y operativas

1. Active las cuentas solo después de validar la identidad de la persona.
2. Asigne el rol de menor privilegio suficiente para la tarea.
3. Use roles por función y evite asignar permisos individuales sin un perfil claro.
4. Desactive las cuentas que dejan la organización antes de eliminarlas, para conservar el historial.
5. Documente internamente qué significa cada rol personalizado.
6. No comparta credenciales entre personas.
7. Mantenga el rol **Admin** reservado para tareas de configuración.
8. Mantenga los catálogos de inventario actualizados antes de registrar lotes o ventas.
9. Verifique el saldo disponible antes de una salida o un ajuste negativo.
10. Use **Cancelar** para operaciones comerciales que no se completan y **Anular** solo para corregir errores administrativos.
11. Puede cancelar o anular una venta entregada cuando corresponda; documente el motivo porque el inventario se restituye y los pagos no se reembolsan automáticamente.
12. Revise el historial de movimientos cuando una existencia no coincida con lo esperado.
13. Mantenga caficultores y tipos de compra actualizados antes de registrar compras.
14. Revise el porcentaje sobre el precio de la carga de cada tipo antes de usarlo en una compra nueva.
15. Ingrese el precio de la carga al registrar cada compra; queda guardado en esa compra y no se toma de un catálogo.
16. Registre o edite el secado de las compras que lo requieren y recuerde que ese paso no altera el pago ni la liquidación; al marcarlo como completo ya no admite cambios.
17. Revise el inventario de materia prima y registre ajustes solo con un motivo verificable.
18. Verifique los consumos y el secado antes de crear el lote: la materia prima automática depende de ellos.
19. Registre los gastos adicionales con concepto y valor total respaldados, y revise la cobertura antes de tomar decisiones de margen.
20. Puede editar o eliminar lógicamente cualquier costo existente salvo la materia prima; el lote histórico conserva su bloqueo. Si el lote ya tiene ventas, el cambio genera ajustes trazables por cada línea de venta activa y conserva los snapshots originales; las ventas anuladas o canceladas no se modifican y las comisiones pagadas no se recalculan. Cancele o anule la venta para revertir stock y comisión.
21. Prefiera duplicar un rol predefinido antes de crear un rol desde cero; los roles predefinidos no se editan ni eliminan.
22. Trate el enlace de invitación como una credencial de un solo uso: compártalo por un canal seguro, verifique el destinatario y cancélelo si ya no se usará.
23. Revise **Revisión de accesos** después de cambios de seguridad y cuando aparezcan permisos nuevos del catálogo.
24. Mantenga siempre al menos un administrador activo con el rol `Admin` y asigne el menor privilegio suficiente.

<div style="page-break-after: always;"></div>

## 14. Límites actuales del sistema

Para no inducir a error, tenga en cuenta estos límites del alcance actual:

1. El sistema no incluye módulos de producción ni contabilidad.
2. El inventario de café terminado y el inventario de materia prima por compra son independientes. Consumir materia prima descuenta ese saldo, pero no crea existencias de café terminado por sí solo; el alta del lote crea sus ingresos en la misma transacción.
3. El Dashboard operativo es un resumen de lectura de Ventas, Compras, Inventario y Clientes. Los indicadores económicos (costo, utilidad, margen, comisión y valor de inventario) viven en el módulo **Costos** y no reemplazan el Dashboard operativo.
4. Las cuentas se crean por invitación desde **Administración > Usuarios** o por auto-registro público. La administración no captura la contraseña de la persona invitada ni envía correos automáticos: el enlace de invitación se comparte manualmente.
5. La recuperación de contraseña no forma parte de este manual.
6. La eliminación de usuarios, roles y catálogos es lógica, no física.
7. Las ventas no se eliminan: se cancelan o se anulan con motivo.
8. Las compras de café se pueden editar sin lote vigente y eliminar físicamente en cascada sin lote vigente ni costos históricos; admiten un secado único editable y ajustes de inventario auditados con permiso `Compras.Compras:Editar`. Las compras nuevas exigen variedad y las históricas se muestran como **No especificado**.
9. El catálogo de permisos depende de los endpoints realmente expuestos por la API.
10. Las ventas, los movimientos y las compras dependen de que sus catálogos estén configurados.
11. El bloqueo de lotes históricos no tiene un interruptor de configuración en esta release. Para desbloquear un lote hay que regularizarlo con saldo actual.
12. No se puede vender ni mover un lote sin trazabilidad; la API y el Portal lo impiden aunque se intente por fuera de la pantalla.
13. Los lotes y ventas anteriores a `FechaInicioCosteo` no se recalculan ni reciben materia prima automática. No existe backfill histórico en esta release.
14. El módulo de costos trabaja en COP sin IVA, retenciones ni moneda extranjera. No genera asientos contables ni cierres de período.
15. La distribución por presentación se calcula automáticamente por kg neto producido con la producción neta (ingresos y ajustes), no con el stock actual. Vender no cambia el costo unitario.
16. Si un lote o SKU no tiene producción o costo vigente, el costo unitario queda nulo y se muestra una advertencia; no se divide por cero ni se inventan cifras.
17. El simulador proyecta escenarios y no escribe datos. La utilidad proyectada del inventario no es utilidad realizada.
18. Los roles predefinidos son de solo lectura: no se editan ni eliminan, solo se duplican. No se puede quedar sin al menos un administrador activo con rol `Admin`.
19. Las invitaciones son de un solo uso, expiran a las 72 horas y el enlace solo se muestra al crearlas; no se puede recuperar después desde la lista de invitaciones.
20. La auditoría de accesos se consulta como los últimos 25 cambios en **Revisión de accesos**; no hay una pantalla histórica completa de auditoría ni exportación en el alcance actual.

<div style="page-break-after: always;"></div>

## 15. Glosario breve

| Término | Significado |
| --- | --- |
| Usuario | Cuenta que puede iniciar sesión en el portal |
| Rol | Perfil que agrupa permisos y se asigna a usuarios |
| Rol predefinido | Plantilla de permisos protegida y de solo lectura que solo se duplica; se muestra con el distintivo **Rol base** |
| Rol personalizado | Rol creado o duplicado por un administrador, editable y eliminable lógicamente; incluye el rol legado User |
| Permiso | Combinación de módulo y acción autorizada |
| Permiso efectivo | Permiso resultante de `(roles activos ∪ concesiones) − revocaciones` |
| Ajuste individual | Excepción de permiso concedida o revocada para un usuario específico |
| Invitación | Enlace de un solo uso que permite a una persona crear su contraseña y quedar activa con roles y ajustes preconfigurados |
| Revisión de accesos | Vista administrativa con resumen, usuarios sin rol, roles sin usuarios, permisos nuevos y cambios recientes |
| Auditoría de accesos | Registro de cambios de roles, usuarios, invitaciones y catálogo con actor, resumen y datos antes/después |
| Módulo | Área funcional sobre la que se aplica un permiso |
| Acción | Operación permitida: Ver, Crear, Editar, Eliminar, Cancelar o Anular |
| Activación | Cambio de una cuenta pendiente a estado activo |
| Eliminación lógica | Retiro de un registro de las listas activas sin borrar su historial |
| Catálogo de permisos | Lista de módulos y acciones descubierta desde la API |
| Lote | Conjunto de café tostado con código, fechas, existencias y trazabilidad de la materia prima consumida |
| Lote histórico | Lote creado antes de la trazabilidad, sin consumos registrados; queda bloqueado hasta regularizarse |
| Mezcla | Lote que consume más de una variedad o más de un tipo/proceso |
| Rendimiento | Relación entre kg producidos y kg de materia prima consumida, en porcentaje |
| Existencia | Paquetes disponibles de un lote para un gramaje y presentación |
| Movimiento | Ingreso, salida o ajuste que modifica una existencia |
| Gramaje | Empaque por peso, con su peso unitario |
| Presentación | Tipo de café ofrecido, por ejemplo grano o molido |
| Venta | Operación comercial que descuenta inventario |
| Pago | Abono registrado contra una venta |
| Entrega | Estado logístico de una venta |
| Cancelación | Cierre de una venta por una operación comercial no completada |
| Anulación | Corrección administrativa de una venta registrada incorrectamente |
| Caficultor | Productor que entrega café en materia prima |
| Compra de café | Registro de recepción de materia prima, con variedad, tipo/proceso, liquidación e inventario propio; editable sin lote vigente y eliminable en cascada sin lote vigente ni costos históricos |
| Inventario de materia prima | Saldo de café por compra, con kg comprados, secados, consumidos, ajustados y disponibles |
| Ledger de materia prima | Historial inmutable de entradas, consumos, reversas y ajustes que respalda el saldo de una compra |
| Consumo de lote | Descuento de materia prima de una compra al crear un lote tostado |
| Regularización | Registro auditado de consumos para desbloquear un lote histórico, descontando saldo actual |
| Reversa de consumo | Devolución de materia prima a la compra al eliminar un lote elegible |
| Variedad | Clasificación del café (por ejemplo, Castillo o Caturra); se administra en Compras |
| Carga | Unidad de precio de la compra; equivale a 125 kg fijos |
| Porcentaje sobre el precio de la carga | Parte del valor de la carga que se liquida para un tipo de compra |
| Incentivo | Valor opcional y único por compra; se captura manualmente como fijo por kg o porcentaje sobre el valor base |
| Secado | Proceso único y editable mientras esté parcial para compras que lo requieren; registra peso final y reducción, y al completarse libera su peso final como saldo y bloquea cambios |
| Trazabilidad | Relación entre un lote tostado y las compras, consumos, mezcla y rendimiento que lo originaron; también el historial de eventos de una compra |
| Costo del lote | Suma de materia prima automática, gastos adicionales (maquila, transporte, bolsas y otros) y ajustes |
| Materia prima automática | Único costo consolidado por lote calculado desde sus consumos de compras; no se edita ni se elimina |
| Gasto adicional | Gasto de producción registrado con un concepto y un valor total para todo el lote |
| Ledger de costos | Registro de filas de costo por lote con clase (materia prima, gasto adicional o ajuste), monto, origen y estado |
| Distribución por kg producido | Reparto automático del costo total de producción entre los SKU según sus kg netos producidos |
| Ajuste de costo | Corrección positiva o negativa histórica o automática por cambio posterior a la venta que no modifica la fila original |
| Comisión | Monto calculado y congelado por la venta según la regla del vendedor |
| Utilidad bruta | Ingresos menos costo de producción vendido |
| Utilidad neta | Utilidad bruta menos comisión y gastos de comercialización |
| Margen | Utilidad dividida por ingresos, expresada en porcentaje |
| Cobertura de costos | Porcentaje de líneas vendidas que tienen costo trazable |
| Fecha de inicio del costeo | Fecha que separa los datos históricos de los que se costean y reportan |
| Simulador | Cálculo de escenarios de precio, costo y volumen que no persiste cambios |

<div style="page-break-after: always;"></div>

## 16. Cierre

Si el usuario sigue este manual en el orden propuesto, podrá:

1. Ingresar al portal y entender el estado de su cuenta.
2. Invitar usuarios, aceptar invitaciones y activar cuentas con su acceso.
3. Crear, duplicar y ajustar roles con la matriz de permisos, aplicar concesiones y revocaciones individuales y consultar los roles predefinidos.
4. Revisar accesos, permisos nuevos del catálogo y cambios recientes de auditoría.
5. Gestionar lotes, existencias, movimientos y catálogos de inventario.
6. Registrar ventas, precios, clientes, pagos y entregas.
7. Administrar caficultores y tipos de compra con su liquidación, y capturar el incentivo opcional al registrar compras.
8. Registrar compras de café con su precio de carga, consultar su liquidación, registrar el secado único y, cuando corresponda, editar o eliminar la compra según su elegibilidad.
9. Consultar y ajustar el inventario de materia prima de cada compra.
10. Crear lotes consumiendo una o varias compras, verificar mezcla y rendimiento y rechazar consumos sin saldo.
11. Regularizar lotes históricos, editar la materia prima de lotes sin ventas activas (las ventas canceladas o anuladas no bloquean), venderlos después y eliminar lotes elegibles con reversa del consumo.
12. Revisar la materia prima automática del lote, registrar, editar o eliminar gastos adicionales con concepto y valor total y verificar la distribución automática por kg producido.
13. Vender con vendedor y comisión, consultar utilidad y margen, cancelar una venta y verificar la reversa y la anulación de la comisión.
14. Revisar el Resumen y el simulador, y confirmar que los históricos quedan excluidos con cobertura informada.
15. Verificar que cada usuario vea las pantallas autorizadas y revisar periódicamente la seguridad de accesos.

La recomendación final es revisar la asignación de roles y permisos después de cada cambio de seguridad, y validar el inventario después de registrar ventas, cancelaciones o anulaciones. Para las compras de café, verifique el precio de la carga ingresado, la liquidación y la trazabilidad de cada operación.
