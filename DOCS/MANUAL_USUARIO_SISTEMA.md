<div align="center">

# Manual de Usuario del Sistema ProyectoCafe

## Edición lista para impresión y PDF

**Versión del documento:** 2.4<br/>
**Fecha de emisión:** 1 de diciembre de 2026<br/>
**Formato recomendado:** A4 vertical<br/>
**Margen recomendado:** 18 mm a 20 mm  
**Uso sugerido:** impresión física o exportación a PDF

</div>

| Campo | Valor |
| --- | --- |
| Documento fuente | MANUAL_USUARIO_SISTEMA.md |
| Edición | Impresión / PDF |
| Público objetivo | Usuarios administrativos y operativos |
| Alcance | Administración, Inventario, Ventas, Compras y Dashboard |
| Control editorial | Edición alineada con los módulos implementados en la API y el Portal |

## Recomendaciones de exportación

1. Use tamaño A4 en orientación vertical.
2. Configure márgenes entre 18 mm y 20 mm.
3. Si la herramienta de exportación lo permite, active numeración de páginas en encabezado o pie.
4. Mantenga los saltos de página incluidos en el documento.

<div style="page-break-after: always;"></div>

## 1. Propósito del manual

Este manual explica cómo usar ProyectoCafe en su alcance actual: **Administración**, **Inventario de café terminado**, **Ventas** y **Compras de café (materia prima)**.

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
11. Proceso integral de seguridad y accesos.
12. Buenas prácticas administrativas y operativas.
13. Límites actuales del sistema.
14. Glosario breve.
15. Cierre.

## 2. Alcance del sistema

ProyectoCafe está organizado en los siguientes componentes:

| Componente | Propósito principal |
| --- | --- |
| Acceso y autenticación | Ingreso al sistema, creación de cuenta y control de sesión |
| Administración | Gestión de usuarios, roles y permisos |
| Inventario | Lotes de café tostado, existencias, movimientos y catálogos |
| Ventas | Ventas, historial, precios, clientes, pagos y entregas |
| Compras | Caficultores, tipos de compra con su liquidación, compras, incentivo opcional y secado |
| Dashboard | Resumen operativo de Ventas, Compras, Inventario y Clientes con datos reales |

### 2.1 Administración

Agrupa las pantallas que controlan quién puede entrar al sistema y qué puede hacer cada usuario:

1. **Usuarios**: consulta de cuentas, activación, desactivación, asignación de roles y eliminación lógica.
2. **Roles**: creación y mantenimiento de perfiles de acceso y asignación de permisos por módulo y acción.

### 2.2 Inventario

Gestiona el café terminado disponible para la venta y su relación con la materia prima:

1. **Lotes**: registro y consulta de lotes de café tostado, con fecha de tueste, envasado, vencimiento, mezcla, rendimiento y trazabilidad de la materia prima consumida.
2. **Existencias**: paquetes disponibles por lote, gramaje y presentación, con su peso neto calculado.
3. **Movimientos**: ingresos, salidas y ajustes positivos o negativos sobre las existencias de un lote.
4. **Catálogos**: gramajes, presentaciones (tipos de café) y tipos de tueste. Las variedades y los tipos de compra/proceso se administran en **Compras de café** y alimentan el consumo del lote.
5. **Trazabilidad**: al crear un lote se seleccionan una o varias compras y los kilogramos a consumir. El sistema descuenta el saldo de materia prima en la misma operación, calcula la mezcla y el rendimiento y bloquea los lotes históricos hasta regularizarlos.
6. **Regularización y eliminación**: un lote histórico sin consumos se puede regularizar con saldo actual. Un lote sin ventas ni movimientos posteriores a la producción inicial se puede eliminar revirtiendo su consumo.

### 2.3 Ventas

Registra la salida de inventario y su cobro:

1. **Ventas**: consulta del inventario disponible y registro de una venta.
2. **Historial de ventas**: consulta de ventas, detalle, movimientos asociados, pagos y estado de entrega.
3. **Precios**: tarifas por gramaje que se usan al registrar una venta.
4. **Clientes**: datos básicos de los clientes, con cliente opcional en la venta.

### 2.4 Compras de café

Registra la recepción de café en materia prima y su liquidación:

1. **Compras**: registro de la compra con caficultor, variedad, tipo/proceso, peso inicial, precio de la carga capturado en la compra e incentivo opcional, y consulta de su liquidación.
2. **Caficultores**: datos del productor que entrega el café, independientes de los clientes de Ventas.
3. **Tipos**: único catálogo de proceso/tipo de compra. Clasifica el café recibido (por ejemplo, seco, lavado u oreado) con la bandera de si requiere secado y el porcentaje sobre el precio de la carga.
4. **Variedades**: catálogo de variedades de café. Es obligatorio en las compras nuevas y también se usa al crear lotes de café tostado.
5. **Incentivo opcional**: máximo un incentivo manual por compra, con modalidad fija por kg o porcentaje sobre el valor base. No existe catálogo de incentivos.
6. **Secado**: registro de etapas de secado para las compras cuyo tipo lo requiere. Cada etapa tiene peso de entrada, peso final y libera su peso final como saldo disponible.

El precio de la carga de 125 kg no se configura en un catálogo: se ingresa al registrar cada compra y queda guardado en esa compra.

Las compras de café crean inventario de materia prima por compra. Ese saldo se consulta en la pestaña **Inventario** de Compras, se ajusta con permiso y motivo, y es la fuente que consume el alta de lotes de **Inventario > Café Tostado**. El inventario de materia prima es independiente del inventario de café terminado: consumir materia prima no crea existencias de café terminado por sí solo.

### 2.5 Dashboard

Es la pantalla de entrada del sistema. Resume el estado operativo sin reemplazar
a los módulos: sirve para detectar qué revisar y desde allí abrir Ventas, Compras
o Inventario.

1. **Ventas**: facturado, número de ventas, ticket promedio, cartera y avance de
   cobro del período.
2. **Compras**: total comprado, kg recibidos, precio promedio por kg y avance del
   secado.
3. **Inventario**: existencias actuales, lotes por estado, vencimientos,
   movimientos y lotes registrados por fecha de producción.
4. **Clientes**: clientes activos y nuevos del período.
5. **Alertas operativas**: vencimientos, bloqueos, secado pendiente, cartera con
   más de 30 días, entregas abiertas y abonos parciales.

El Dashboard solo muestra las secciones para las que el usuario tiene permiso.
Si no tiene ninguno de los permisos de Ventas, Compras o Inventario, se muestra
un mensaje y no se consultan datos.

### 2.6 Acceso compartido

Las pantallas de inicio de sesión y registro son infraestructura compartida. No son un módulo de negocio, pero condicionan el uso de todos los módulos.

## 3. Reglas generales de uso

Antes de trabajar en el sistema, tenga presentes estas reglas:

1. Las opciones visibles en el menú dependen de los permisos del usuario. Si no ve una pantalla, normalmente significa que no tiene autorización para usarla.
2. Toda cuenta nueva queda pendiente de activación hasta que un administrador la habilite.
3. Un usuario activo sin rol asignado no puede acceder a las secciones protegidas del portal.
4. Los permisos se agrupan por módulo y acción. Los módulos vigentes son los de Administración, Inventario, Ventas y Compras; el Dashboard resume los tres últimos según los permisos del usuario.
5. El botón **Actualizar** recarga la información visible. Es útil después de activar usuarios, cambiar roles, modificar permisos o registrar movimientos.
6. La eliminación de usuarios, roles y catálogos es lógica: el registro deja de mostrarse en las listas, pero conserva su historial.
7. Las ventas no se eliminan: se **cancelan** o se **anulan** con un motivo, y el inventario se restituye cuando la operación lo permite.
8. Solo los catálogos activos se pueden seleccionar en lotes, movimientos, ventas y compras.
9. Un lote bloqueado no admite movimientos.
10. Los ajustes de inventario requieren una observación.
11. Una compra de café registrada es inmutable: no se edita ni se elimina.
12. El pago de una compra se congela al registrarla; el secado no lo recalcula.
13. Solo los tipos de compra que requieren secado permiten registrar etapas de secado. Una compra puede tener varias etapas y cada una libera su propio peso final.
14. Un lote nuevo debe consumir materia prima de una o varias compras y no se crea si la suma solicitada supera el saldo disponible.
15. Un lote histórico sin consumos queda bloqueado: no admite movimientos ni ventas nuevas hasta que se regularice con saldo actual.
16. Solo se puede eliminar un lote sin ventas ni movimientos distintos a su producción inicial; la eliminación devuelve el saldo consumido a las compras.

## 4. Conceptos clave

### 4.1 Usuario

Es una cuenta con correo, nombre, contraseña y estado. Puede estar pendiente de activación, activa, inactiva o eliminada.

### 4.2 Rol

Es un perfil de acceso que agrupa permisos. Se asigna a los usuarios para definir qué pantallas y acciones pueden usar.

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
3. **Entrega**: estado logístico de la venta: pendiente de preparación, en preparación, lista para entregar o entregada.

### 4.13 Caficultor

Es el productor que entrega café en materia prima. Tiene identificación única, nombre, datos de contacto y ubicación de la finca. Es independiente del cliente de Ventas.

### 4.14 Compra de café y liquidación

Es el registro inmutable de la recepción de café. La liquidación se calcula con el peso inicial, el precio de la carga de 125 kg capturado en la compra, el porcentaje del tipo y, si se capturó, un único incentivo manual. El total a pagar queda congelado al registrar la compra.

Cada compra exige una variedad activa y guarda snapshots de caficultor, variedad, tipo y condiciones de liquidación. Al registrarse nace su **inventario de materia prima**: las compras sin secado reciben el peso inicial; las que requieren secado empiezan en cero y liberan saldo por cada etapa. El saldo se consulta en la pestaña **Inventario**, se ajusta con permiso y motivo y se consume al crear lotes de café tostado.

### 4.15 Secado

Es el proceso posterior a la compra para los tipos de café que lo requieren. Se registra por **etapas**: cada etapa tiene peso de entrada, peso final, fechas y observación. La suma de pesos de entrada no puede superar el peso inicial de la compra y cada etapa libera su peso final como saldo disponible. El pendiente es el peso inicial menos la suma de entradas; no hay cierre manual. El secado no modifica los valores de la liquidación.

## 5. Acceso al sistema

### 5.1 Descripción general

El acceso se realiza desde las pantallas de inicio de sesión y registro. Un usuario puede entrar con sus credenciales o crear una cuenta, la cual queda pendiente de activación por un administrador.

### 5.2 Funcionalidades principales

1. Iniciar sesión con correo y contraseña.
2. Crear una cuenta nueva.
3. Volver a la pantalla de inicio desde el registro.
4. Trabajar con una sesión autenticada para que el sistema muestre solo las opciones permitidas.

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

### 5.4 Flujo paso a paso

1. Abra el portal.
2. Ingrese su correo y contraseña.
3. Haga clic en **Ingresar**.
4. Si su usuario está activo, verá el menú lateral con las opciones habilitadas.
5. Si aún no tiene acceso, use **Crear cuenta** y complete el registro.
6. Espere la activación y la asignación de roles por parte de un administrador.

### 5.5 Ejemplo práctico

Una nueva persona del equipo operativo se registra con su correo corporativo. Luego un administrador la activa y le asigna un rol con permisos de Inventario y Ventas. Al iniciar sesión, verá el menú lateral y solo las pantallas que sus permisos permitan.

<div style="page-break-after: always;"></div>

## 6. Navegación general

### 6.1 Descripción general

La navegación se realiza desde el menú lateral. El sistema agrupa las opciones en estas secciones:

1. **Principal**: Dashboard (resumen operativo).
2. **Inventario**: Café Tostado.
3. **Compras**: Compras de café.
4. **Ventas**: Ventas.
5. **Administración**: Usuarios y Roles, dentro del grupo Seguridad.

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
Compras o Inventario.

**Período.** El selector superior ofrece **7 d**, **30 d**, **90 d** y **Mes**.
El período afecta a ventas, compras, movimientos, clientes nuevos y lotes
registrados por producción. La cartera y las existencias son fotos actuales y no
cambian con el selector. El rango exacto aparece bajo el título y el comparativo
usa la ventana inmediatamente anterior de igual duración.

**KPIs.**

1. **Ventas**: total facturado de ventas registradas, número de ventas y ticket
   promedio. No incluye ventas canceladas ni anuladas.
2. **Cartera**: saldo pendiente de ventas registradas, ventas con saldo y monto
   con más de 30 días. Es una foto actual.
3. **Compras**: total pagado y kg recibidos de compras registradas o con secado
   completado. La variación es informativa. Incluye kg de **materia prima
   disponible** (foto actual), kg **consumidos por lotes en el período** y kg
   **pendientes reales de secado**.
4. **Inventario**: kg netos y paquetes disponibles de lotes no eliminados.
5. **Clientes**: clientes activos y nuevos del período.

Cuando no existe período anterior con base, el chip indica **Sin comparación**.
No se muestran porcentajes inventados ni valores infinitos.

**Alertas.** Se ordenan por severidad y enlazan al módulo correspondiente:
lotes vencidos con stock, lotes por vencer en 30 días, lotes bloqueados con
stock, compras pendientes de secado, cartera con más de 30 días, entregas
abiertas y ventas con abono parcial. Si no hay condiciones, se muestra “Sin
alertas operativas”.

**Gráficos y tablas.** La evolución de ventas y compras es una comparación de
montos de módulos distintos, no una utilidad ni un margen. Las tablas muestran
ventas y compras recientes, top clientes, lotes vencidos o por vencer y
movimientos recientes. Los enlaces “Ver…” abren el módulo para actuar.

**Límites.** El Dashboard no muestra:

- kg producidos globales ni eficiencia de producción agregada; el rendimiento
  se consulta en el detalle de cada lote y no existe un módulo de Producción;
- utilidad, margen, rentabilidad ni valor del inventario, porque no hay costos
  por lote;
- la materia prima sumada al inventario de café terminado: son inventarios
  separados y el Dashboard los muestra por separado;
- “stock bajo”, porque no hay stock mínimo configurado;
- filtros propios ni exportación; para filtrar o actuar se usa el módulo.

**Enlaces a módulos.**

| Sección | Enlace |
| --- | --- |
| Ventas, cartera, top clientes y productos | `/dashboard/ventas` |
| Clientes | `/dashboard/ventas` |
| Compras y secado | `/compras/cafe` |
| Inventario y vencimientos | `/inventario/CafeTostado` |
| Movimientos | `/inventario/CafeTostado` |

Si una sección falla, las demás siguen visibles y la sección afectada ofrece
**Reintentar**. Si el usuario no tiene permisos, la sección se omite.

### 6.6 Ejemplo práctico

Un administrador abre **Administración > Usuarios**, detecta que hay cuentas activas sin rol y les asigna el rol correspondiente. Un operador abre **Inventario > Café Tostado** y consulta las existencias del lote que va a vender.

<div style="page-break-after: always;"></div>

## 7. Módulo Administración

### 7.1 Descripción general del propósito

Este módulo controla quién puede entrar al sistema y qué puede hacer cada usuario. Está orientado a la seguridad operativa del portal.

### 7.2 Funcionalidades principales

1. Consultar usuarios registrados.
2. Activar o desactivar usuarios.
3. Asignar roles a usuarios.
4. Crear, editar y eliminar roles.
5. Asignar permisos por módulo y acción.
6. Consultar el catálogo de permisos expuesto por la API.

### 7.3 Pantalla Usuarios

#### Propósito

Permite administrar el estado operativo de cada usuario y asignarle roles.

Nota operativa: esta pantalla administra cuentas ya registradas. La creación inicial se realiza desde el flujo de registro del portal; luego el administrador activa la cuenta y asigna roles.

#### Opciones y campos de la pantalla

1. Email.
2. Nombre.
3. Estado del usuario.
4. Fecha de creación.
5. Último login.
6. Roles asignados.
7. Acción **Editar roles**.
8. Acción **Activar** o **Desactivar**.
9. Acción **Eliminar**.

#### Flujo de uso paso a paso

1. Entre a **Administración**.
2. Abra **Usuarios**.
3. Revise el estado de la cuenta.
4. Si el usuario está pendiente, use **Activar**.
5. Si necesita cambiar el acceso, use **Editar roles**.
6. Seleccione uno o varios roles.
7. Guarde los cambios.
8. Si el usuario no debe seguir operando, desactívelo o elimínelo según la política interna.

#### Ejemplo práctico

Una nueva persona se registra en el portal y queda pendiente. El administrador la activa, le asigna el rol **User** o un rol operativo y guarda. A partir de ese momento la cuenta puede iniciar sesión y ver las pantallas que sus permisos habiliten.

### 7.4 Pantalla Roles

#### Propósito

Permite crear perfiles de acceso y definir qué módulos y acciones puede usar cada perfil.

#### Opciones y campos de la pantalla

1. Nombre del rol.
2. Descripción.
3. Estado del rol.
4. Cantidad de permisos asignados.
5. Acción **Editar**.
6. Acción **Permisos**.
7. Acción **Eliminar**.
8. Botón **Nuevo rol**.

#### Gestión de permisos

Desde la opción **Permisos** se seleccionan acciones por módulo. El catálogo se construye automáticamente a partir de los endpoints protegidos que expone la API. En el alcance actual aparecen estos módulos:

| Módulo | Acciones disponibles |
| --- | --- |
| Administracion.Usuarios | Ver, Editar, Eliminar |
| Administracion.Roles | Ver, Crear, Editar, Eliminar |
| Administracion.Permisos | Ver, Editar |
| Inventario.Lotes | Ver, Crear |
| Inventario.Existencias | Ver |
| Inventario.Movimientos | Ver, Crear |
| Inventario.Presentaciones | Ver, Crear, Editar, Eliminar |
| Inventario.TiposCafe | Ver, Crear, Editar, Eliminar |
| Inventario.TiposTueste | Ver, Crear, Editar, Eliminar |
| Ventas.Ventas | Ver, Crear, Editar, Cancelar, Anular |
| Ventas.Precios | Ver, Crear, Editar |
| Ventas.Clientes | Ver, Crear, Editar |
| Compras.Compras | Ver, Crear |
| Compras.Secado | Crear |
| Compras.Caficultores | Ver, Crear, Editar, Eliminar |
| Compras.Tipos | Ver, Crear, Editar, Eliminar |
| Compras.Variedades | Ver, Crear, Editar, Eliminar |

La acción **Eliminar** se usa en la interfaz como capacidad para retirar registros de las listas activas. Las acciones **Cancelar** y **Anular** aplican a ventas y exigen un motivo.

#### Flujo de uso paso a paso

1. Abra **Administración**.
2. Ingrese a **Roles**.
3. Haga clic en **Nuevo rol** si necesita crear uno.
4. Capture nombre, descripción y estado.
5. Guarde.
6. Abra la acción **Permisos**.
7. Marque los módulos y acciones necesarios.
8. Guarde nuevamente.

#### Ejemplo práctico

La empresa crea el rol **Operador de inventario**. Ese rol recibe permisos para ver y crear lotes, ver existencias y registrar movimientos, pero no recibe permisos de ventas ni de administración. Con ese perfil, la persona puede operar el inventario sin modificar la configuración de seguridad.

### 7.5 Catálogo de permisos

El catálogo de permisos no se mantiene a mano. Se descubre a partir de las rutas protegidas de la API, de modo que cualquier nueva pantalla que use la política de permisos aparece automáticamente en el diálogo de **Permisos**.

Esto implica dos reglas prácticas:

1. Si una acción no existe en la API, no aparece en el catálogo.
2. Si se retira una funcionalidad, sus permisos dejan de ofrecerse en la administración.

### 7.6 Roles iniciales

El sistema crea y mantiene dos roles base:

1. **Admin**: recibe automáticamente todos los permisos que la API expone.
2. **User**: rol de apoyo para cuentas sin privilegios administrativos.

El rol **Admin** se sincroniza al iniciar la aplicación: si aparece un permiso nuevo, se agrega a este rol sin intervención manual.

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
7. Regularizar lotes históricos y eliminar lotes elegibles con reversa del consumo.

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
4. Haga clic en **Ver detalle** sobre el lote.
5. Revise las existencias y los movimientos que aparecen debajo.
6. Use **Actualizar** para recargar la información.

### 8.4 Existencias y movimientos de un lote

Al seleccionar un lote, la pantalla muestra:

1. **Existencias por presentación y tipo**: gramaje, presentación, paquetes, peso unitario, peso neto y fecha de actualización.
2. **Historial de movimientos**: fecha, tipo de movimiento, gramaje, presentación, cantidad, peso neto, usuario, observación y referencia.

Si un lote está **bloqueado**, aparece una advertencia y no se permite registrar movimientos ni venderlo. Si hay existencias asociadas a catálogos inactivos o eliminados, se muestran igualmente para conservar el historial.

El detalle muestra además los **consumos de materia prima** (compra, caficultor, variedad, tipo/proceso y kg), las listas de variedades y tipos si el lote es mezcla, los kg de materia prima, los kg producidos y el rendimiento. Para un lote histórico sin consumos, muestra **Sin trazabilidad** y la acción **Regularizar**.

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
2. Cliente.
3. Estado de la venta (registrada, cancelada o anulada).
4. Estado de pago (pendiente de pago, abono parcial o pagada).
5. Estado de entrega (pendiente de preparación, en preparación, lista para entregar o entregada).
6. Rango de fechas.

La acción **Ver detalle** abre el detalle de la venta con tres pestañas:

1. **Resumen de venta**: número, fecha, cliente, estado, total, total pagado, saldo pendiente, estado de pago y estado de entrega.
2. **Pagos**: historial de pagos y formulario para registrar un pago.
3. **Gestión**: cambio de estado de entrega, cancelación y anulación.

#### Registrar un pago

1. Abra el detalle de la venta.
2. Entre a la pestaña **Pagos**.
3. Indique el monto, la fecha, el método y una referencia si aplica.
4. Guarde el pago.

El monto debe ser mayor que cero y no puede superar el saldo pendiente. Si la venta ya está pagada, el sistema no permite registrar otro pago.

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

En ambos casos el sistema conserva el historial y restituye los paquetes al inventario con un ajuste positivo. No se puede cancelar ni anular una venta que ya está entregada.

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
4. Complete los datos obligatorios: tipo y número de identificación, y nombre.
5. Guarde.
6. Use **Editar** para actualizar los datos.

El número de identificación no puede repetirse. El cliente es opcional en la venta; si no se selecciona, la venta queda registrada como **Sin cliente**.

### 9.7 Flujo completo de ejemplo

1. Se configura la tarifa **Público 250 g** para el gramaje de 250 g.
2. Se registra el cliente **Cafetería Central**.
3. Se consulta el inventario disponible y se elige un lote.
4. Se registra la venta con dos líneas de producto.
5. Se registra un abono parcial; la venta queda con saldo pendiente.
6. Se actualiza la entrega a **En preparación** y luego a **Entregada**.
7. Cuando la venta queda entregada, ya no se puede cancelar ni anular.
8. Si el cliente hubiera desistido antes de la entrega, se cancelaría la venta con un motivo y el inventario se restituiría.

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
7. Registrar etapas de secado de las compras que lo requieren.
8. Consultar el inventario de materia prima y sus movimientos por compra.
9. Registrar ajustes positivos o negativos con motivo y permiso.
10. Consultar el detalle y la trazabilidad de cada compra.
11. Consultar los lotes que consumieron la compra y los kg consumidos o revertidos.
12. Usar el saldo disponible como materia prima al crear lotes en **Inventario > Café Tostado**.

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

El pago se congela al registrar la compra. El secado posterior no recalcula el valor base, el incentivo ni el total. La compra es inmutable: no se edita ni se elimina.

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

El precio de la carga y las condiciones del tipo quedan guardados en esa compra. Cambiar el precio o editar el tipo después no altera las compras históricas.

Una compra registrada es **inmutable**: no se edita ni se elimina. La única operación posterior permitida es registrar el secado, cuando el tipo lo requiere.

### 10.8 Consultar la liquidación y el detalle

La pestaña **Compras** permite filtrar por número de compra, caficultor, tipo, estado y rango de fechas. La tabla muestra número, fecha, caficultor, tipo, variedad, peso inicial, valor base, incentivo, total y estado. Las compras históricas sin variedad muestran **No especificado**.

La acción **Ver detalle** abre:

1. **Información general**: número, fecha, estado, caficultor, tipo y variedad con los datos aplicados, y si requiere secado.
2. **Liquidación**: peso inicial, precio por carga aplicado, peso de carga aplicado (125 kg), porcentaje aplicado sobre el precio de la carga, valor base, incentivo con modalidad, valor aplicado y monto (o la indicación de que no hubo incentivo), valor de incentivos y total a pagar. La pantalla aclara que el precio y las condiciones quedaron congelados al registrar la compra.
3. **Inventario de materia prima**: kg comprados, kg secados, pendiente de secado, kg consumidos, ajustes netos, kg disponibles y estado calculado.
4. **Secado**: etapas registradas con fechas, peso de entrada, peso final, reducción en kilogramos y porcentaje, y usuario.
5. **Movimientos de inventario**: entradas por compra o secado, consumos, reversas y ajustes, con fecha, peso, referencia, usuario y observación.
6. **Trazabilidad**: eventos de la compra en orden cronológico.

Los estados de la compra son **Registrada** y **Secado completado**. El estado del inventario es calculado y puede ser **Pendiente de secado**, **En secado**, **Secado completado**, **Parcialmente utilizada** o **Agotada**.

### 10.9 Consultar el inventario de materia prima

La pestaña **Inventario** muestra una fila por compra con:

1. Número, fecha, caficultor, tipo y variedad.
2. Kg comprados, kg secados, kg consumidos, ajustes netos y kg disponibles.
3. Estado calculado y pendiente de secado cuando aplica.

Los filtros permiten acotar por caficultor, variedad, tipo, estado y disponibilidad. La acción **Ver inventario** abre el detalle de la compra con sus etapas y movimientos.

### 10.10 Registrar una etapa de secado

1. Abra el detalle de una compra que requiera secado.
2. Haga clic en **Registrar secado** o **Registrar nueva etapa**. La acción solo aparece con el permiso correspondiente y cuando hay café pendiente.
3. Indique la fecha de recolección. No puede ser futura.
4. Indique la fecha de pesaje final. Por defecto es la fecha actual, no puede ser anterior a la recolección ni futura.
5. Capture el **peso de entrada** de la porción. Debe ser mayor que cero, máximo tres decimales y no puede superar el pendiente de secado.
6. Capture el **peso final**. Debe ser mayor que cero, máximo tres decimales y no puede superar el peso de entrada.
7. Revise la reducción estimada en kilogramos y porcentaje.
8. Agregue una observación si aplica y confirme.

El sistema calcula `reduccionKg = pesoEntradaKg - pesoFinalKg`, con el porcentaje sobre el peso de entrada. La etapa libera su peso final como saldo disponible y crea un movimiento `EntradaSecado`.

Una compra puede tener varias etapas. El pendiente es `pesoInicialKg - suma(pesoEntradaKg)` y la compra pasa a **Secado completado** cuando llega a cero. El secado **no recalcula el pago**: el valor base, el incentivo y el total a pagar permanecen iguales.

### 10.11 Ajustar el inventario de una compra

1. Abra el detalle o el inventario de la compra con permiso **Compras.Inventario:Crear**.
2. Haga clic en **Ajustar inventario**.
3. Seleccione **Ajuste positivo** o **Ajuste negativo**.
4. Capture el peso. Un ajuste negativo no puede superar el saldo disponible.
5. Escriba el motivo. Es obligatorio, máximo 250 caracteres.
6. Confirme. El movimiento queda en el historial con el usuario que lo registró.

Los ajustes solo operan sobre saldo disponible; no modifican el pendiente de secado ni la liquidación de la compra.

### 10.12 Revisar la trazabilidad

El detalle de la compra muestra los eventos en orden cronológico:

1. **Registro**: creación de la compra con su liquidación congelada.
2. **Secado registrado**: registro de cada etapa de secado.

Cada evento muestra su fecha, descripción y usuario cuando está disponible. El inventario de materia prima agrega su propio ledger de movimientos —entradas, consumos de lotes, reversas y ajustes— separado del inventario de café terminado. En el detalle también se ven los lotes que consumieron la compra y los kg correspondientes.

### 10.13 Flujo completo de ejemplo

1. Se crea el caficultor **Juan Pérez** con su identificación única.
2. Se configura el tipo **Lavado** con **Requiere secado = Sí** y porcentaje de **50 %**.
3. Se registra una compra de **250 kg** de café lavado, variedad **Castillo**, con un precio manual de **1.000.000** por carga.
4. Se captura un incentivo opcional: **Fijo por kg** de **500**. La liquidación muestra valor base 1.000.000, incentivo por 125.000 y total 1.125.000. El inventario nace en cero y pendiente de 250 kg.
5. Si en lugar del fijo se hubiera capturado un incentivo del **10 %**, el monto sería 100.000 y el total 1.100.000. Solo se aplica una modalidad.
6. Se registra una primera etapa de 120 kg de entrada con 90 kg finales: el inventario disponible sube a 90 kg y quedan 130 kg pendientes.
7. Se registra una segunda etapa de 130 kg de entrada con 100 kg finales: el disponible sube a 190 kg, el pendiente queda en cero y la compra pasa a **Secado completado**.
8. El total a pagar sigue siendo 1.125.000 y la trazabilidad muestra **Registro** y las dos etapas de secado. El secado no recalcula el valor base ni el incentivo.
9. En **Inventario > Café Tostado** se crea un lote que consume 100 kg de esa compra. El saldo de materia prima baja a 90 kg y el lote muestra 100 kg de materia prima, el peso producido y su rendimiento.
10. Si el lote se elimina antes de tener ventas o movimientos posteriores, el sistema devuelve los 100 kg al saldo de la compra y conserva el historial de consumo y reversa.
11. Un lote histórico sin consumos aparece como **Sin trazabilidad** y no se puede vender hasta regularizarlo con saldo actual.

### 10.14 Regularizar un lote histórico

1. Abra **Inventario > Café Tostado** y localice un lote con el indicador **Sin trazabilidad**.
2. Abra el detalle y haga clic en **Regularizar**. La acción requiere `Inventario.Lotes:Editar` y `Compras.Inventario:Ver/Crear`.
3. Seleccione una o varias compras con saldo disponible e indique los kg consumidos. No repita compras ni supere el saldo.
4. Confirme. El sistema descuenta el saldo actual, registra los consumos con la fecha del lote y completa kg de materia prima, mezcla, variedades/tipos, peso producido y auditoría.
5. Si no hay saldo suficiente, la operación falla y el lote sigue bloqueado. No se modifican ventas ni movimientos históricos.

### 10.15 Eliminar un lote con reversa

1. Abra el detalle de un lote que muestre **Puede eliminarse**.
2. Haga clic en **Eliminar lote** y confirme. La acción requiere `Inventario.Lotes:Eliminar`.
3. El sistema solo permite la eliminación si el lote no tiene ventas ni movimientos distintos a su producción inicial.
4. Por cada consumo registra una reversa y devuelve el saldo a la compra. El lote queda **Eliminado** y deja de mostrarse.
5. El historial de la compra conserva el consumo original y la reversa. No se borran físicamente lotes, existencias ni movimientos.

### 10.16 Permisos del módulo

Las pestañas y acciones dependen de los permisos **Compras.Compras**, **Compras.Inventario**, **Compras.Caficultores**, **Compras.Tipos**, **Compras.Variedades** y **Compras.Secado**. Para registrar una compra se requiere **Crear** en Compras.Compras y consulta de los catálogos necesarios; el incentivo opcional se captura con ese mismo permiso y no tiene permiso propio. Para registrar el secado se requiere **Crear** en Compras.Secado. Para consultar el inventario se requiere **Ver** en Compras.Inventario y para ajustarlo o regularizar un lote, **Crear** en Compras.Inventario.

La regularización de un lote también requiere **Editar** en `Inventario.Lotes`; la eliminación requiere **Eliminar** en `Inventario.Lotes`. Las variedades se consultan y administran con **Compras.Variedades**.

<div style="page-break-after: always;"></div>

## 11. Proceso integral de seguridad y accesos

### 11.1 Secuencia recomendada

1. La persona se registra en el portal.
2. El administrador revisa la cuenta en **Administración > Usuarios**.
3. El administrador activa la cuenta.
4. El administrador asigna uno o varios roles.
5. Si hace falta un perfil nuevo, se crea en **Administración > Roles**.
6. Se asignan los permisos por módulo y acción.
7. Se guarda y se verifica que el usuario vea las pantallas esperadas.

### 11.2 Escenario práctico: habilitar a una persona nueva

1. La persona se registra con su correo corporativo.
2. Queda en estado **Pendiente de activación**.
3. El administrador la activa.
4. Le asigna el rol **User** o un rol personalizado.
5. La persona inicia sesión y confirma que ve las pantallas autorizadas.

### 11.3 Escenario práctico: crear un perfil de solo consulta

1. En **Roles**, crear el rol **Consulta operativa**.
2. Asignar **Ver** en Administración, Inventario, Ventas y Compras según lo que deba consultar.
3. Guardar.
4. En **Usuarios**, asignar ese rol a la persona correspondiente.
5. Verificar que la persona pueda consultar sin ver botones de edición o eliminación.

### 11.4 Escenario práctico: separar inventario y ventas

1. Crear el rol **Operador de inventario** con permisos de lotes, existencias y movimientos.
2. Crear el rol **Vendedor** con permisos de ventas, precios y clientes.
3. Asignar cada rol a las personas correspondientes.
4. Verificar que el operador no pueda registrar ventas y que el vendedor no pueda modificar movimientos de inventario.

### 11.5 Escenario práctico: retirar acceso a una persona

1. En **Usuarios**, ubicar la cuenta.
2. Usar **Desactivar** si el acceso debe poder reactivarse.
3. Usar **Eliminar** si la cuenta debe salir de las listas activas.

### 11.6 Verificación de consistencia

Después de un cambio de seguridad, conviene validar:

1. Que el usuario pueda iniciar sesión.
2. Que vea solo las opciones permitidas.
3. Que las acciones sensibles estén bloqueadas cuando corresponda.
4. Que los permisos de inventario y ventas correspondan a la función real de la persona.

<div style="page-break-after: always;"></div>

## 12. Buenas prácticas administrativas y operativas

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
11. No cancele ni anule ventas ya entregadas; use el procedimiento administrativo que defina la organización.
12. Revise el historial de movimientos cuando una existencia no coincida con lo esperado.
13. Mantenga caficultores y tipos de compra actualizados antes de registrar compras.
14. Revise el porcentaje sobre el precio de la carga de cada tipo antes de usarlo en una compra nueva.
15. Ingrese el precio de la carga al registrar cada compra; queda guardado en esa compra y no se toma de un catálogo.
16. Registre las etapas de secado de las compras que lo requieren y recuerde que ese paso no altera el pago ni la liquidación.
17. Revise el inventario de materia prima y registre ajustes solo con un motivo verificable.

<div style="page-break-after: always;"></div>

## 13. Límites actuales del sistema

Para no inducir a error, tenga en cuenta estos límites del alcance actual:

1. El sistema no incluye módulos de producción ni contabilidad.
2. El inventario de café terminado y el inventario de materia prima por compra son independientes. Consumir materia prima descuenta ese saldo, pero no crea existencias de café terminado por sí solo; el alta del lote crea sus ingresos en la misma transacción.
3. El Dashboard es un resumen de lectura de Ventas, Compras, Inventario y Clientes; incluye los KPIs de materia prima, pero no producción agregada, utilidad, margen, valor de inventario ni stock mínimo.
4. Los usuarios se crean desde el registro del portal; la administración no crea cuentas manualmente.
5. La recuperación de contraseña no forma parte de este manual.
6. La eliminación de usuarios, roles y catálogos es lógica, no física.
7. Las ventas no se eliminan: se cancelan o se anulan con motivo.
8. Las compras de café no se editan ni se eliminan; admiten etapas de secado y ajustes de inventario auditados. Las compras nuevas exigen variedad y las históricas se muestran como **No especificado**.
9. El catálogo de permisos depende de los endpoints realmente expuestos por la API.
10. Las ventas, los movimientos y las compras dependen de que sus catálogos estén configurados.
11. El bloqueo de lotes históricos no tiene un interruptor de configuración en esta release. Para desbloquear un lote hay que regularizarlo con saldo actual.
12. No se puede vender ni mover un lote sin trazabilidad; la API y el Portal lo impiden aunque se intente por fuera de la pantalla.

<div style="page-break-after: always;"></div>

## 14. Glosario breve

| Término | Significado |
| --- | --- |
| Usuario | Cuenta que puede iniciar sesión en el portal |
| Rol | Perfil que agrupa permisos y se asigna a usuarios |
| Permiso | Combinación de módulo y acción autorizada |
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
| Compra de café | Registro inmutable de recepción de materia prima, con variedad, tipo/proceso, liquidación e inventario propio |
| Inventario de materia prima | Saldo de café por compra, con kg comprados, secados, consumidos, ajustados y disponibles |
| Ledger de materia prima | Historial inmutable de entradas, consumos, reversas y ajustes que respalda el saldo de una compra |
| Consumo de lote | Descuento de materia prima de una compra al crear un lote tostado |
| Regularización | Registro auditado de consumos para desbloquear un lote histórico, descontando saldo actual |
| Reversa de consumo | Devolución de materia prima a la compra al eliminar un lote elegible |
| Variedad | Clasificación del café (por ejemplo, Castillo o Caturra); se administra en Compras |
| Carga | Unidad de precio de la compra; equivale a 125 kg fijos |
| Porcentaje sobre el precio de la carga | Parte del valor de la carga que se liquida para un tipo de compra |
| Incentivo | Valor opcional y único por compra; se captura manualmente como fijo por kg o porcentaje sobre el valor base |
| Secado | Proceso por etapas para compras que lo requieren; cada etapa registra peso de entrada, peso final y reducción, y libera su peso final como saldo |
| Trazabilidad | Relación entre un lote tostado y las compras, consumos, mezcla y rendimiento que lo originaron; también el historial de eventos de una compra |

<div style="page-break-after: always;"></div>

## 15. Cierre

Si el usuario sigue este manual en el orden propuesto, podrá:

1. Ingresar al portal y entender el estado de su cuenta.
2. Activar cuentas y asignar roles.
3. Crear roles y ajustar permisos por módulo y acción.
4. Gestionar lotes, existencias, movimientos y catálogos de inventario.
5. Registrar ventas, precios, clientes, pagos y entregas.
6. Administrar caficultores y tipos de compra con su liquidación, y capturar el incentivo opcional al registrar compras.
7. Registrar compras de café con su precio de carga, consultar su liquidación y registrar el secado por etapas.
8. Consultar y ajustar el inventario de materia prima de cada compra.
9. Crear lotes consumiendo una o varias compras, verificar mezcla y rendimiento y rechazar consumos sin saldo.
10. Regularizar lotes históricos, venderlos después y eliminar lotes elegibles con reversa del consumo.
11. Verificar que cada usuario vea las pantallas autorizadas.

La recomendación final es revisar la asignación de roles y permisos después de cada cambio de seguridad, y validar el inventario después de registrar ventas, cancelaciones o anulaciones. Para las compras de café, verifique el precio de la carga ingresado, la liquidación y la trazabilidad de cada operación.
