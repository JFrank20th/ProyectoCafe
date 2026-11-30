# Diagnóstico visual de ProyectoCafe

**Fecha:** 30 de noviembre de 2026  
**Alcance:** Portal Next.js (`Portal/`). No incluye el rediseño funcional de la API ni de la base de datos.  
**Manual de referencia:** `C:\Users\Frank(work)\OneDrive - KinPOS Corporation\Escritorio\Marca`

> Este diagnóstico describe el estado del Portal **antes** de preparar los recursos de esta fase. Los assets, fuentes y tokens ya están disponibles en el repositorio; aún no están conectados al tema.

---

## 1. Resumen ejecutivo

ProyectoCafe tiene una base técnica adecuada para adoptar la identidad de Grieta: el tema MUI está centralizado, existen variables CSS para Tailwind, hay modo claro/oscuro y los componentes semánticos (chips, alerts, tablas, diálogos) ya consumen la paleta del tema.

Sin embargo, **la aplicación todavía no usa la identidad de Grieta**:

- El nombre visible es `ProyectoCafe`, no `Grieta`.
- No se usa ningún logotipo: sidebar, header, login y registro muestran las iniciales `PC` en un avatar.
- La paleta es cálida y cafetera, pero no coincide con los cinco colores oficiales del manual.
- La tipografía por defecto es Roboto; las tres familias corporativas no están instaladas.
- No hay favicon, iconos de aplicación, imagen Open Graph ni metadatos de marca.
- Los patrones, iconos ilustrados y variantes del logotipo del manual no se utilizan.

La brecha es principalmente de **identidad visual**, no de estructura. La mayor parte del trabajo puede resolverse en el tema global y en cuatro puntos de integración: layout raíz, sidebar, header y pantallas de autenticación.

---

## 2. Estado actual por elemento

| Elemento | Estado | Evidencia | Brecha principal |
| --- | --- | --- | --- |
| Nombre visible | Parcial | `APP_NAME` por defecto `ProyectoCafe` en `Portal/src/lib/runtime-config.ts` y `Portal/src/app/layout.tsx`; `auth.title` y `footer.copyright` en los 4 idiomas. | El manual define **GRIETA** como marca y `Café · Encuentro · Origen` como tagline. |
| Logotipo | Ausente | `app-sidebar.tsx` (líneas 129–150), `header.tsx` (70–107), `login/page.tsx` (80–143), `register/page.tsx` (79–154) generan iniciales `PC`. | No hay componente de logo ni assets en `public/`. |
| Paleta | Parcial | `Portal/src/theme/berry/default-colors.ts`: primario `#587246`, secundario `#77543B`, paper `#FDFBF7`. | No coinciden con Oliva `#68633E`, Café `#533C2F`, Hueso `#E9E6DC`, Arena `#D1C4A1` ni Ocre `#CC8B3F`. |
| Tipografía | Ausente | `Portal/src/app/layout.tsx` carga `@fontsource/inter`, `poppins` y `roboto`; `ui-config/defaults.ts` usa Roboto por defecto. | Faltan Fraunces, Montserrat y Bricolage Grotesque. |
| Favicon / app icons | Ausente | No existe `Portal/src/app/icon.*`, `apple-icon.*` ni `manifest`. `public/` solo contiene `.gitkeep`. | Sin icono de pestaña, iOS/Android ni imagen social. |
| Metadatos | Mínimo | `layout.tsx` solo define `title`. | Faltan description, icons, openGraph, themeColor y manifest. |
| Patrones e ilustraciones | Ausentes | No hay referencias a patrones ni a los iconos del manual. | Sin uso de los recursos gráficos disponibles. |
| Pantallas de acceso | Genéricas | `AuthWrapper1` usa `grey[100]` liso; `AuthCardWrapper` es una card estándar. | No comunican la marca; son el mejor lugar para el logo apilado y un patrón. |
| Sidebar | Funcional, sin marca | Logo = avatar con iniciales; nombre = `APP_NAME`; versión en chip. | Falta isotipo/logo compacto y jerarquía tipográfica de marca. |
| Header | Funcional, sin marca | Nombre = `APP_NAME` en `Typography h5`; avatar de menú. | Falta wordmark o isotipo; el nombre compite con el título de página. |
| Footer | Genérico | `© {year} ProyectoCafe.` + versión. | Falta marca y tagline; puede ser más sobrio. |
| Personalización | Contradice la marca | Drawer permite cambiar a Inter, Poppins o Roboto. | La tipografía corporativa no debería ser intercambiable por fuentes ajenas. |
| Modo oscuro | Funcional | `BerryThemeProvider` con `colorSchemes` y `.dark`. | La paleta oscura es derivada, no está validada contra la marca. |
| Documentación visual | Parcial | `DOCS/PORTAL_VISUAL_GUIDE.md` describe semántica de módulos. | No existe guía de identidad, assets ni criterios de uso. |

---

## 3. Lo que ya funciona y conviene conservar

1. **Tema centralizado.** `Portal/src/theme/BerryThemeProvider.tsx` construye el tema MUI desde `palette.ts`, `typography.ts`, `custom-shadows.ts` y `overrides/`. Cambiar la paleta y la tipografía ahí impacta toda la aplicación.
2. **Variables CSS y Tailwind.** `globals.css` y `tailwind.config.ts` ya usan variables (`--primary`, `--background`, etc.). Se pueden alinear con MUI sin reescribir componentes.
3. **Componentes semánticos.** `Chip.ts`, `Alert.tsx`, `DataGrid.ts`, `Dialog.ts`, `TableCell.ts` y `soft-accent.ts` consumen la paleta; un cambio de tokens bien hecho se propaga de forma consistente.
4. **Modo claro/oscuro.** La infraestructura existe y funciona con la clase `.dark`.
5. **Layout responsive.** Sidebar colapsable, header fijo, breadcrumbs y contenido principal están resueltos.
6. **Estructura de autenticación.** `AuthWrapper1` y `AuthCardWrapper` ya centralizan el fondo y la tarjeta; solo falta la capa de marca.
7. **Recursos estáticos.** `Portal/public` se copia en la imagen Docker (`COPY --from=builder /app/public ./public`), por lo que los assets de marca llegarán a producción sin cambios de infraestructura.
8. **Iconografía funcional.** Tabler Icons se usa para acciones; los iconos del manual pueden reservarse para ilustración editorial y no competir con la UI.

---

## 4. Brechas detalladas

### 4.1 Nombre y relato

El manual usa **GRIETA** en todos los lockups y la tagline **CAFÉ · ENCUENTRO · ORIGEN**. La aplicación muestra `ProyectoCafe` en:

- `Portal/src/app/layout.tsx` → `metadata.title` y `APP_NAME` por defecto.
- `Portal/src/lib/runtime-config.ts` → fallback `ProyectoCafe`.
- `Portal/src/components/layout/app-sidebar.tsx` y `header.tsx` → nombre y título.
- `Portal/src/app/login/page.tsx` y `register/page.tsx` → iniciales y título.
- `Portal/messages/{es,en,fr,pt}.json` → `auth.title` y `footer.copyright`.
- `compose.yaml`, `infra/main.bicep` y `Portal/Dockerfile` → `APP_NAME` / `NEXT_PUBLIC_APP_NAME`.

**Decisión propuesta:** la UI muestra **Grieta**; `ProyectoCafe` permanece como nombre interno del repositorio, la solución .NET, las cookies, el issuer/audience JWT y los nombres de contenedores. No se deben cambiar identificadores técnicos por motivos visuales.

### 4.2 Paleta

Valores actuales frente al manual:

| Rol actual | Valor actual | Valor oficial propuesto | Observación |
| --- | --- | --- | --- |
| Primario | `#587246` | Oliva `#68633E` | El actual es más verde y saturado. |
| Secundario | `#77543B` | Café `#533C2F` | El actual es más claro y cálido. |
| Fondo | `#F6F1E8` | Hueso `#E9E6DC` | El actual es más amarillo. |
| Paper | `#FDFBF7` | Paper derivado `#FBF8F1` | Se propone aclarar Hueso para tarjetas. |
| Acento | `#C7963E` | Ocre `#CC8B3F` | Muy cercano; se alinea al oficial. |
| Bordes | `#D8CBBC` | Arena `#D1C4A1` | Se usa Arena como base de bordes y superficies. |

Contrastes relevantes calculados:

- Oliva sobre blanco: **6.10:1** (AA texto normal).
- Oliva sobre Hueso: **4.88:1** (AA texto normal, justo).
- Café sobre Hueso: **8.18:1**.
- Tinta `#2E3111` sobre Hueso: **10.76:1**.
- Ocre sobre blanco: **2.86:1** → **no usar Ocre para texto pequeño sobre blanco**; sí para acentos, iconos grandes o fondos con texto tinta.
- Tinta sobre Ocre: **4.69:1** (AA texto normal).

### 4.3 Tipografía

- El layout carga Inter, Poppins y Roboto con `@fontsource`; el tema usa la familia elegida en `UI_CONFIG_DEFAULTS` (Roboto).
- El manual incluye Fraunces, Montserrat y Bricolage Grotesque en formato variable y estático, con licencia OFL.
- La guía de colorimetría usa Montserrat Thin para etiquetas; el logotipo es un serif de estilo Fraunces; la tagline es una sans geométrica de la familia Montserrat/Bricolage.
- **Roles propuestos:** Fraunces para títulos y display; Montserrat para cuerpo, formularios, tablas y botones; Bricolage Grotesque para etiquetas, overlines, chips y subtítulos de sección. El manual no trae una escala tipográfica explícita; esta asignación se basa en el logotipo, la tagline y el uso de Montserrat Thin en la colorimetría.
- El selector de fuentes del drawer de personalización permite Inter/Poppins/Roboto. Debe eliminarse o restringirse a presets de marca para no romper la coherencia.

### 4.4 Logotipo y recursos gráficos

- El manual ofrece 39 SVG y 39 PNG de logotipo, con variantes Full Color, Blanco, Negro, Escala de Grises y Alternativo (Arena), en versiones horizontal con/sin tagline, apilada e isotipo.
- También ofrece 12 iconos ilustrados sin fondo (Finca, Flor, Grano, Hoja, Montaña, Taza; en crema y olivo), 18 iconos con fondo en PNG/SVG y 6 patrones en SVG/JPG.
- La aplicación no usa ninguno. El sidebar, header y auth usan iniciales.
- Los SVG originales tienen mucho espacio en blanco alrededor del arte. Se prepararon copias recortadas al área de tinta para uso web; el espacio de resguardo debe aplicarse con CSS.

### 4.5 Metadatos, favicon y experiencia de acceso

- No hay `icon.svg`, `apple-icon.png`, `manifest.webmanifest`, `openGraph` ni `description`.
- `AuthWrapper1` es un fondo gris liso; no hay patrón ni ilustración.
- La tarjeta de login/registro es genérica; el logo apilado y la tagline pueden darle identidad sin alterar el flujo.
- El footer solo muestra copyright y versión; puede incorporar la tagline de forma discreta.

### 4.6 Configuración y despliegue

- `APP_NAME` se inyecta en runtime desde `layout.tsx` y se puede sobrescribir por entorno.
- `compose.yaml` usa `${APP_NAME:-ProyectoCafe}`; `infra/main.bicep` fija `APP_NAME='ProyectoCafe'`; `Portal/Dockerfile` fija `NEXT_PUBLIC_APP_NAME="ProyectoCafe"` en build.
- Cambiar solo el código no cambia el nombre en Azure si la variable de entorno sigue apuntando a `ProyectoCafe`. La etapa de naming debe coordinar código, `.env.example`, Compose, Bicep y el pipeline.
- No cambiar `Auth:Jwt:Issuer`, `Auth:Jwt:Audience`, nombres de cookies ni rutas de API: son identificadores técnicos y su cambio invalidaría sesiones o integraciones.

### 4.7 Riesgos de implementación

| Riesgo | Impacto | Mitigación |
| --- | --- | --- |
| Cambio global de paleta | Afecta chips, alerts, tablas, botones y estados. | Implementar en una sola etapa, revisar contraste y hacer capturas antes/después. |
| Fuentes variables | Peso de descarga y posible CLS. | `next/font/local`, `display: swap`, subconjunto latino y preload de la fuente de cuerpo. |
| `localStorage` con fuente antigua | Usuarios con `Roboto` guardado pueden quedar fuera de marca. | Migrar/sanear `proyectocafe-ui-config` en `ui-config-provider.tsx`. |
| `APP_NAME` por entorno | La UI puede seguir mostrando `ProyectoCafe` en QA/PROD. | Actualizar código, ejemplos, Compose, Bicep y variable del pipeline en la misma etapa. |
| Logos recortados | Si se usan sin margen, el arte queda pegado al borde. | Definir área de resguardo en CSS (25 % de la altura del isotipo). |
| Ocre con texto blanco | Contraste insuficiente. | Usar tinta sobre Ocre o reservar Ocre para acentos. |
| Nombre comercial | “Grieta” puede no ser el nombre legal/dominio. | Confirmar con negocio antes de la Etapa 2; el nombre visible queda centralizado en un token. |

---

## 5. Decisiones y supuestos

1. **Marca visible:** `Grieta` (GRIETA). `ProyectoCafe` se conserva como nombre interno y técnico.
2. **Paleta oficial:** solo los cinco colores del manual. `ink`, `crema` y `paper` son colores de apoyo documentados, no oficiales.
3. **Tipografía:** se adoptan las tres familias con roles fijos; no se permiten fuentes ajenas en la UI.
4. **Logotipo:** se usan variantes oficiales sin recolorear; el isotipo se reserva para favicon, sidebar colapsado y espacios cuadrados.
5. **Alcance técnico:** no se modifican JWT, cookies, endpoints, base de datos ni lógica de negocio.
6. **Pendiente de confirmación:** si el nombre comercial debe seguir siendo `ProyectoCafe` en la UI. Si es así, se aplica toda la identidad visual y se usa el wordmark de Grieta solo como marca de producto, pero el `APP_NAME` visible se mantiene.

---

## 6. Conclusión

La aplicación está lista para recibir la identidad de Grieta con un trabajo ordenado: primero tokens, tipografía y paleta; después nombre, metadatos y logotipo; finalmente autenticación, componentes y control de calidad. No se requiere reescribir la UI ni la arquitectura. El plan detallado y los prompts por etapa están en `DOCS/MARCA/04-PLAN-IMPLEMENTACION.md` y `DOCS/MARCA/05-PROMPTS.md`.
