# Plan de implementación de la identidad Grieta

**Proyecto:** ProyectoCafe — Portal Next.js  
**Marca:** Grieta  
**Documentos relacionados:** `01-DIAGNOSTICO.md`, `02-INVENTARIO-Y-ORGANIZACION.md`, `03-GUIA-USO-RECURSOS.md`, `05-PROMPTS.md`

---

## 1. Estrategia

La implementación se divide en **seis etapas ejecutables en sesiones independientes**. Cada etapa produce un cambio coherente, verificable y reversible, y deja el repositorio en estado compilable.

### Orden y dependencias

```text
Etapa 0 (análisis y recursos) ✅
        │
        ▼
Etapa 1 (tokens, fuentes, paleta, tema)
        │
        ├──────────────┐
        ▼              ▼
Etapa 2 (nombre,   Etapa 3 (logo, sidebar,
metadatos, env)     header, footer)
        │              │
        └──────┬───────┘
               ▼
        Etapa 4 (auth, patrones,
        ilustraciones, superficies)
               │
               ▼
        Etapa 5 (pulido de componentes,
        modo oscuro, accesibilidad)
               │
               ▼
        Etapa 6 (QA visual, documentación,
        limpieza y cierre)
```

- **Etapa 1 es bloqueante** para todo lo demás: define los tokens que consumen las etapas 2–6.
- **Etapas 2 y 3 pueden ejecutarse en paralelo** si se coordinan los archivos de layout; se recomienda hacer 2 y luego 3 para evitar conflictos en `layout.tsx`.
- **Etapa 4** depende de 1 y 3 (usa logo y patrones).
- **Etapa 5** depende de 1, 3 y 4.
- **Etapa 6** cierra y no debe adelantarse.

---

## 2. Resumen de etapas

| Etapa | Objetivo | Archivos principales | Tamaño | Riesgo |
| --- | --- | --- | --- | --- |
| 0 | Analizar, inventariar y preparar recursos. | `DOCS/MARCA`, `Portal/public/brand`, `Portal/src/assets/fonts`, `Portal/src/brand` | M | Bajo (solo recursos). |
| 1 ✅ | Fundación visual: tokens, fuentes, paleta, tipografía y tema. | `default-colors.ts`, `palette.ts`, `typography.ts`, `layout.tsx`, `globals.css`, `ui-config/*` | L | Alto (impacto global). |
| 2 ✅ | Nombre Grieta, metadatos, favicon, OG y configuración de entornos. | `layout.tsx`, `runtime-config.ts`, `messages/*.json`, `compose.yaml`, `infra/main.bicep`, `Portal/Dockerfile` | M | Medio (entornos). |
| 3 ✅ | Logotipo y navegación: componente de marca, sidebar, header, footer. | `components/brand/*`, `app-sidebar.tsx`, `header.tsx`, `footer.tsx` | M | Medio. |
| 4 ✅ | Autenticación y superficies de marca: login, registro, patrones, iconos. | `AuthWrapper1`, `AuthCardWrapper`, `login/page.tsx`, `register/page.tsx` | M | Bajo. |
| 5 ✅ | Pulido de componentes, modo oscuro, accesibilidad y limpieza tipográfica. | `theme/berry/overrides/*`, `Customization`, `FontFamily`, `package.json` | L | Medio. |
| 6 ✅ | QA visual, contraste, responsive, documentación y cierre. | `DOCS/*`, capturas, checklist | S | Bajo. |

**Estimación orientativa:** 1 sesión por etapa (2–4 horas de trabajo asistido), salvo la Etapa 1 y la 5, que pueden requerir 2 sesiones si aparecen ajustes de contraste o regresiones visuales.

---

## 3. Etapa 0 — Análisis y preparación de recursos ✅

**Estado:** completada en esta fase.

### Actividades realizadas

1. Lectura del manual: logotipos, tipografías, colorimetría, iconos y patrones.
2. Diagnóstico del Portal: tema, layout, auth, naming, metadatos y despliegue.
3. Definición de la paleta oficial y roles tipográficos.
4. Copia y adaptación de recursos a `Portal/public/brand` y `Portal/src/assets/fonts`.
5. Creación de `Portal/src/brand/tokens.ts` y documentación en `DOCS/MARCA`.
6. Generación de favicon, iconos PWA y Open Graph.
7. Definición de criterios de uso y plan por etapas.

### Entregables

- `DOCS/MARCA/01-DIAGNOSTICO.md`
- `DOCS/MARCA/02-INVENTARIO-Y-ORGANIZACION.md`
- `DOCS/MARCA/03-GUIA-USO-RECURSOS.md`
- `DOCS/MARCA/04-PLAN-IMPLEMENTACION.md`
- `DOCS/MARCA/05-PROMPTS.md`
- Recursos en `Portal/public/brand`, fuentes en `Portal/src/assets/fonts`, tokens en `Portal/src/brand`.

### Criterio de cierre

- Los recursos existen y son accesibles.
- No se modificó código funcional.
- El repositorio sigue compilando (solo se añadieron assets, docs y un archivo de tokens no importado).

---

## 4. Etapa 1 — Fundación visual

### Objetivo

Sustituir la paleta y la tipografía actuales por los tokens de Grieta, manteniendo la estructura y los componentes existentes.

### Actividades

1. **Tokens de color**
   - Reescribir `Portal/src/theme/berry/default-colors.ts` con la paleta oficial y los neutros derivados.
   - Ajustar `palette.ts` para mapear `primary`, `secondary`, `warning`, `grey`, `text`, `background` y `divider`.
   - Validar contrastes AA en claro y oscuro.
2. **Tipografía**
   - Cargar Fraunces, Montserrat y Bricolage Grotesque con `next/font/local` en `Portal/src/app/layout.tsx`.
   - Exponer variables CSS `--font-brand-display`, `--font-brand-body`, `--font-brand-label`.
   - Reescribir `buildTypography()` para usar Fraunces en títulos, Montserrat en cuerpo/UI y Bricolage en etiquetas.
   - Eliminar las importaciones de `@fontsource/inter`, `poppins` y `roboto` cuando ya no se usen.
3. **Tailwind y CSS global**
   - Alinear `globals.css` con los nuevos valores HSL.
   - Mantener `tailwind.config.ts` sin cambios estructurales.
4. **Configuración de UI**
   - Cambiar `UI_CONFIG_DEFAULTS.fontFamily` a Montserrat.
   - Sanear `localStorage`: si el valor guardado no es una fuente de marca, usar Montserrat.
   - Restringir o retirar las opciones Inter/Poppins/Roboto de `UI_FONT_FAMILIES`.
5. **Validación**
   - Revisar botones, chips, alerts, tablas, diálogos, login y sidebar en claro/oscuro.
   - Ajustar `soft-accent.ts` si los fondos suaves pierden contraste.

### Archivos

- `Portal/src/theme/berry/default-colors.ts`
- `Portal/src/theme/berry/palette.ts`
- `Portal/src/theme/berry/typography.ts`
- `Portal/src/theme/berry/soft-accent.ts`
- `Portal/src/app/layout.tsx`
- `Portal/src/app/globals.css`
- `Portal/src/lib/ui-config/defaults.ts`
- `Portal/src/providers/ui-config-provider.tsx`
- `Portal/src/components/layout/customization/FontFamily.tsx`
- `Portal/package.json` (solo si se eliminan dependencias)

### Impacto

- **Global:** todos los componentes MUI y Tailwind.
- **Riesgo:** regresiones de contraste y de densidad.
- **Mitigación:** cambios solo en tokens; no tocar estructura de componentes en esta etapa.

### Criterio de aceptación

- La app usa Oliva/Café/Ocre/Arena/Hueso en toda la UI.
- Fraunces/Montserrat/Bricolage cargan correctamente y no hay FOUC/CLS perceptible.
- Un usuario con `Roboto` guardado ve Montserrat.
- `npm run lint`, `npm run type-check`, `npm test` y `npm run build` pasan.
- Capturas de login, dashboard, inventario y ventas en claro/oscuro.

---

## 5. Etapa 2 — Nombre, metadatos y configuración

### Objetivo

Hacer que la aplicación se identifique como **Grieta** en todos los puntos visibles y metadatos, sin cambiar identificadores técnicos.

### Actividades

1. **Nombre visible**
   - `APP_NAME` por defecto `Grieta` en `runtime-config.ts` y `layout.tsx`.
   - `auth.title` y `footer.copyright` en `messages/{es,en,fr,pt}.json`.
   - Revisar textos que muestran `ProyectoCafe` (login, registro, sidebar, footer).
2. **Metadatos**
   - `metadata.title`: `{APP_NAME} — Gestión cafetalera` (fallback `Grieta`), para conservar la configurabilidad por entorno.
   - `description`: propuesta de valor del portal.
   - `applicationName`, `icons`, `openGraph`, `twitter`, `themeColor`.
   - Añadir `Portal/src/app/icon.png` y `apple-icon.png`; `manifest.webmanifest` si se decide PWA. Si se añade manifest, excluirlo del matcher de `src/middleware.ts` (`manifest.webmanifest`) para que sea público.
3. **Configuración de entornos**
   - `Portal/.env.example`: `NEXT_PUBLIC_APP_NAME=Grieta`.
   - `.env.example` raíz: `APP_NAME=Grieta`.
   - `compose.yaml`: `${APP_NAME:-Grieta}`.
   - `infra/main.bicep`: `APP_NAME` por defecto `Grieta`.
   - `Portal/Dockerfile`: `ENV NEXT_PUBLIC_APP_NAME="Grieta"`.
   - Documentar la variable en `DOCS/ENV.md`.
4. **No tocar**
   - `Auth:Jwt:Issuer`, `Auth:Jwt:Audience`, cookies (`pc_at`, `pc_csrf`), rutas de API y nombres de contenedores.

### Archivos

- `Portal/src/app/layout.tsx`
- `Portal/src/lib/runtime-config.ts`
- `Portal/messages/{es,en,fr,pt}.json`
- `Portal/src/app/icon.svg` (nuevo) / `apple-icon.png` (nuevo)
- `Portal/src/app/manifest.ts` o `public/manifest.webmanifest` (opcional)
- `Portal/.env.example`, `.env.example`
- `compose.yaml`, `infra/main.bicep`, `Portal/Dockerfile`
- `DOCS/ENV.md`

### Impacto

- **Visible:** pestaña, login, footer, sidebar, header.
- **Despliegue:** si no se actualiza la variable de entorno, QA/PROD seguirán mostrando `ProyectoCafe`.
- **Riesgo:** cambiar identificadores técnicos por error. Mitigación: lista explícita de “no tocar”.

### Criterio de aceptación

- La pestaña muestra el favicon de Grieta y el título correcto.
- Login, registro, sidebar y footer muestran Grieta; no queda `ProyectoCafe` visible.
- Open Graph se previsualiza correctamente.
- QA/PROD reciben `APP_NAME=Grieta` en la misma release.
- JWT, cookies y API siguen funcionando sin cambios.

---

## 6. Etapa 3 — Logotipo y navegación

### Objetivo

Sustituir los avatares de iniciales por el logotipo oficial y integrar la marca en sidebar, header y footer.

### Actividades

1. **Componente `BrandLogo`**
   - Nuevo `Portal/src/components/brand/brand-logo.tsx`.
   - Props: `variant` (`horizontal` | `stacked` | `isotipo`), `tone` (`color` | `blanco` | `negro` | `arena`), `size`, `withTagline`, `decorative`.
   - Implementación con `next/image`, `width`/`height` explícitos, `object-fit: contain`, area de resguardo. Para SVG, `unoptimized` o `<img>`; no habilitar `dangerouslyAllowSVG` sin revisión.
2. **Sidebar**
   - Logo horizontal sin tagline cuando está abierto.
   - Isotipo cuando está colapsado.
   - Mantener nombre de usuario/email y chip de versión.
3. **Header**
   - Wordmark horizontal o nombre en Fraunces; evitar duplicar el nombre en sidebar y header en desktop.
   - Mantener acciones, búsqueda, notificaciones y perfil.
4. **Footer**
   - `© {year} Grieta.` y tagline en Bricolage, versión discreta.
5. **Accesibilidad**
   - `alt="Grieta"` en el lockup; `alt=""` en decorativos.
   - No usar el logo como texto de botón sin nombre accesible.

### Archivos

- `Portal/src/components/brand/brand-logo.tsx` (nuevo)
- `Portal/src/components/layout/app-sidebar.tsx`
- `Portal/src/components/layout/header.tsx`
- `Portal/src/components/layout/footer.tsx`
- `Portal/src/brand/tokens.ts` (solo lectura)

### Impacto

- **Todas las pantallas autenticadas.**
- **Riesgo:** romper el layout del sidebar colapsado o el header responsive. Mitigación: probar 320/768/1024/1440 y ambos estados del drawer.

### Criterio de aceptación

- No quedan iniciales `PC` en sidebar/header/footer.
- El logo no se deforma ni se recorta; el área de resguardo se respeta.
- Sidebar abierto/colapsado y header móvil se ven correctos.
- El logo cambia a blanco/Arena sobre fondos oscuros si aplica.

---

## 7. Etapa 4 — Autenticación y superficies de marca

### Objetivo

Convertir login y registro en la expresión más clara de la marca, sin alterar validaciones ni flujo.

### Actividades

1. **Fondo y tarjeta**
   - `AuthWrapper1`: Hueso + patrón sutil (8–15 % de opacidad) con `aria-hidden`.
   - `AuthCardWrapper`: Paper, borde Arena, sombra actual; radio coherente.
2. **Contenido**
   - Logo apilado Full Color (o blanco si el fondo es Café).
   - Título en Fraunces Café; subtítulo Montserrat.
   - Tagline `Café · Encuentro · Origen` en Bricolage, discreta.
   - Botón principal Oliva; enlaces Café/Oliva.
3. **Registro**
   - Misma composición que login, con textos de marca.
4. **Empty states**
   - Si se abordan en esta etapa, usar iconos ilustrados + título Fraunces + texto Montserrat. No agregar contenido funcional al Dashboard vacío.
5. **Responsive**
   - Probar 320, 768 y 1440; la tarjeta no debe desbordar.

### Archivos

- `Portal/src/components/auth/AuthWrapper1.tsx`
- `Portal/src/components/auth/AuthCardWrapper.tsx`
- `Portal/src/app/login/page.tsx`
- `Portal/src/app/register/page.tsx`
- `Portal/src/components/brand/brand-logo.tsx`
- Recursos en `Portal/public/brand/patterns` e `icons`

### Impacto

- **Solo acceso y registro** (y empty states si se incluyen).
- **Riesgo:** patrones que distraen o reducen legibilidad. Mitigación: opacidad baja, máscara y pruebas en móvil.

### Criterio de aceptación

- Login y registro comparten composición y marca.
- El patrón no interfiere con campos ni mensajes de error.
- Contraste AA en textos y botones.
- El flujo de autenticación no cambia.

---

## 8. Etapa 5 — Pulido de componentes y modo oscuro ✅

**Estado:** completada. Se validaron login, dashboard, administración, inventario, ventas y compras en claro/oscuro.

### Cambios realizados

- `Button`: foco Oliva visible, hover accesible en oscuro y sin sombras.
- `Chip`: variante `light` tintada, `default` adaptado a oscuro y anillo de foco.
- `Alert`: mensajes heredan el color de la severidad y mantienen la paleta.
- `DataGrid`, `TableCell` y `TableRow`: encabezado neutro cálido, hover/selección con Oliva y borde Arena/Divider según el modo.
- `Dialog`, `DialogTitle` y `Paper`: superficies Paper, títulos Fraunces y bordes Arena sin fondos pastel en oscuro.
- `InputBase` y `OutlinedInput`: borde Arena, foco Oliva y placeholder legible.
- `Tabs`: se eliminó el borde duplicado, indicador y foco en Oliva.
- Personalización: se retiró el selector tipográfico; solo queda el radio de borde. El drawer ya no queda oculto bajo la AppBar.
- `package.json` no contiene `@fontsource/inter`, `poppins` ni `roboto`; `localStorage` heredado cae en Montserrat.

### Objetivo

Revisar los componentes que no se cubren solo con tokens y garantizar coherencia en claro/oscuro.

### Actividades

1. **Overrides**
   - Revisar `Button`, `Chip`, `Alert`, `DataGrid`, `TableCell`, `TableRow`, `Dialog`, `InputBase`, `OutlinedInput`, `Tabs`, `Tabs`, `Paper`.
   - Ajustar fondos suaves, bordes, hover y foco a la paleta.
2. **Modo oscuro**
   - Validar todos los pares texto/fondo.
   - Ajustar `soft-accent.ts` y los `applyStyles('dark')`.
3. **Personalización**
   - Retirar el selector de fuentes no corporativas o sustituirlo por presets de marca.
   - Mantener el selector de radio si se desea.
4. **Limpieza**
   - Eliminar `@fontsource/inter`, `poppins` y `roboto` de `package.json` si ya no se usan.
   - Eliminar imports y referencias muertas.
5. **Semántica**
   - Revisar chips de estado, alerts, tablas y formularios en Administración, Inventario, Ventas y Compras.
   - Mantener las reglas de `DOCS/PORTAL_VISUAL_GUIDE.md`.

### Archivos

- `Portal/src/theme/berry/overrides/*`
- `Portal/src/theme/berry/soft-accent.ts`
- `Portal/src/components/layout/customization/Customization.tsx`
- `Portal/src/components/layout/customization/FontFamily.tsx`
- `Portal/package.json`
- Páginas de módulos (solo estilos, no lógica)

### Impacto

- **Toda la UI operativa.**
- **Riesgo:** regresiones en tablas y formularios densos. Mitigación: revisar módulo por módulo y no cambiar estructura.

### Criterio de aceptación

- Chips, alerts, tablas, diálogos y formularios usan la paleta de marca.
- Modo oscuro legible y coherente.
- No quedan fuentes no corporativas en la UI.
- No se modificó lógica de negocio.

---

## 9. Etapa 6 — QA, documentación y cierre ✅

**Estado:** completada. Evidencia en
[`06-QA-CIERRE.md`](06-QA-CIERRE.md), capturas en
[`capturas/etapa-6/`](capturas/etapa-6/) y validación de CI/Docker registrada
en ese informe.

### Objetivo

Verificar que la identidad está completa, documentada y lista para producción.

### Actividades

1. **QA visual**
   - Capturas de login, registro, dashboard, administración, inventario, ventas y compras en claro/oscuro y 320/768/1440.
   - Revisar favicon, título, OG y manifest.
2. **Accesibilidad**
   - Contraste AA, foco, teclado, `alt`, `aria-hidden` y reduced motion.
3. **Rendimiento**
   - Peso de fuentes, preload, CLS, LCP.
   - Peso de patrones; lazy loading si aplica.
4. **Documentación**
   - Actualizar `README.md`, `DOCS/PORTAL_VISUAL_GUIDE.md` y `DOCS/MARCA`.
   - Registrar decisiones y pendientes.
5. **Limpieza**
   - Eliminar assets no usados, imports muertos y dependencias.
   - Verificar que `Portal/public/brand` no tenga archivos temporales.
6. **CI**
   - `npm run ci` y build de Docker.

### Criterio de aceptación

- Checklist de `03-GUIA-USO-RECURSOS.md` completo.
- CI verde y build de Docker correcto.
- No queda `ProyectoCafe` visible en la UI.
- Documentación actualizada y prompts/etapas cerradas.

### Resultado

- 42 capturas finales (7 pantallas × claro/oscuro × 320/768/1440) en producción.
- Contraste de texto AA verificado en DOM; sin fallos reales (solo botones deshabilitados, exentos).
- Foco, teclado, `alt`, `aria-hidden`, `prefers-reduced-motion` y responsive revisados y corregidos.
- Título, favicon, manifest, Open Graph y `robots.txt` verificados en runtime.
- Fuentes locales con `swap` y preload solo de Montserrat; CLS máximo medido por debajo de 0,1 y sin overflow horizontal.
- Limpieza de log temporal y revisión de assets/imports/dependencias.
- CI (lint, type-check, 166 pruebas y build) y `docker build` del Portal verificados.

---

## 10. Matriz de impactos

| Cambio | Pantallas afectadas | Datos/lógica | Despliegue | Reversible |
| --- | --- | --- | --- | --- |
| Paleta y tema | Todas | No | No | Sí (git revert). |
| Fuentes | Todas | No | Build | Sí. |
| `APP_NAME` | Login, registro, sidebar, header, footer, metadata | No | **Sí** (env/Bicep/Compose) | Sí. |
| Favicon/OG | Navegador, redes | No | Build | Sí. |
| Logo y navegación | Autenticadas | No | Build | Sí. |
| Auth y patrones | Login/registro | No | Build | Sí. |
| Overrides de componentes | Módulos | No | Build | Sí. |

---

## 11. Rollback

1. Cada etapa se implementa en un commit independiente con mensaje `brand(etapa-n): ...`.
2. Si una etapa falla, `git revert` del commit; las etapas posteriores se rebasan o se reordenan.
3. Los cambios de entorno (`APP_NAME`) se revierten en la variable de Azure/Compose sin tocar código.
4. No hay migraciones de base de datos ni cambios de API, por lo que el rollback es inmediato.
5. Mantener una rama `feature/brand-grieta` hasta cerrar la Etapa 6.

---

## 12. Definición de terminado (DoD)

- [x] La UI muestra **Grieta** y la tagline donde corresponde.
- [x] Paleta oficial aplicada en claro y oscuro, con AA.
- [x] Fraunces, Montserrat y Bricolage cargan localmente y se usan según su rol.
- [x] Logotipo oficial en sidebar, header, auth, favicon y OG; sin iniciales `PC`.
- [x] Patrones e iconos usados con moderación y sin afectar legibilidad.
- [x] Metadatos, favicon, manifest y Open Graph completos.
- [x] `ProyectoCafe` solo aparece en contextos técnicos/internos.
- [x] `npm run ci` y build Docker pasan.
- [x] Documentación y capturas actualizadas.
- [x] No se modificó lógica de negocio, API, auth ni base de datos.

---

## 13. Decisiones y pendientes

### Decisiones cerradas

1. **Nombre comercial:** la UI muestra **Grieta**; `ProyectoCafe` queda como nombre interno/técnico y variable de infraestructura.
2. **Selector de tipografía:** se retiró. La personalización conserva solo el radio de borde.
3. **PWA/manifest:** se implementó el manifest mínimo (iconos 192/512, standalone, colores de marca); no hay service worker ni modo offline.
4. **Empty states:** no se rediseñaron en esta fase. El Dashboard sigue vacío por decisión funcional.
5. **Bordes de input:** se usa `grey.400` en lugar de Arena para cumplir 3:1 sobre Paper; los divisores decorativos conservan Arena.
6. **Foco y controles:** los iconos del header pasaron de `Avatar` clicable a `IconButton` para foco y teclado.

### Pendientes (no bloquean el cierre)

1. **Optimización de fuentes:** evaluar WOFF2/subsetting para reducir la transferencia (Montserrat ~277 KB gzip precargada).
2. **PWA completa:** service worker, caché offline y estrategia de actualización, si el negocio lo requiere.
3. **Correo/plantillas externas:** aplicar la identidad Grieta si existen correos transaccionales.
4. **Empty states de módulos:** rediseñar con los iconos ilustrados del manual en una etapa funcional posterior.
5. **Automatización de capturas:** el script de QA es local y no se versionó para no añadir dependencias; puede incorporarse a CI visual más adelante.
