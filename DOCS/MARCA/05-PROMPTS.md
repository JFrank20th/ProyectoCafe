# Prompts por etapa

**Uso:** ejecutar un prompt por sesión, en orden. Cada prompt asume que las etapas anteriores ya están cerradas y que el repositorio compila. Antes de empezar, la IA debe leer los documentos indicados y respetar los límites de alcance.

> **Estado:** las etapas 0–6 ya fueron ejecutadas y cerradas. Este documento se conserva como registro del procedimiento; los prompts no deben reejecutarse sobre `main` sin abrir una nueva etapa.

**Contexto común para todas las sesiones:**

- Repositorio: `C:\ProyectoCafe`.
- Portal: `C:\ProyectoCafe\Portal` (Next.js 15, React 19, MUI 7, Tailwind 3).
- Documentación de marca: `DOCS/MARCA/`.
- Tokens: `Portal/src/brand/tokens.ts`.
- Recursos: `Portal/public/brand/` y `Portal/src/assets/fonts/`.
- Marca visible: **Grieta**. `ProyectoCafe` es el nombre interno/técnico.
- No modificar lógica de negocio, API, JWT, cookies, base de datos ni flujos de autenticación.

---

## Prompt 1 — Fundación visual (tokens, fuentes, paleta y tema)

```text
Trabajas en C:\ProyectoCafe, un portal Next.js 15 + MUI 7 + Tailwind 3. Vas a ejecutar la Etapa 1 del plan de identidad de marca Grieta.

Antes de codificar, lee:
- DOCS/MARCA/03-GUIA-USO-RECURSOS.md
- DOCS/MARCA/04-PLAN-IMPLEMENTACION.md (Etapa 1)
- Portal/src/brand/tokens.ts
- Portal/src/theme/berry/default-colors.ts, palette.ts, typography.ts, soft-accent.ts
- Portal/src/app/layout.tsx y globals.css
- Portal/src/lib/ui-config/defaults.ts y Portal/src/providers/ui-config-provider.tsx

Objetivo: aplicar la paleta oficial (Ocre #CC8B3F, Arena #D1C4A1, Oliva #68633E, Café #533C2F, Hueso #E9E6DC) y las fuentes Fraunces, Montserrat y Bricolage Grotesque sin cambiar la estructura de componentes.

Tareas:
1. Reescribe default-colors.ts y palette.ts con los tokens de marca, incluyendo modo claro y oscuro y los neutros derivados.
2. Carga las tres fuentes variables con next/font/local en layout.tsx, expón variables CSS y actualiza buildTypography(): Fraunces para títulos, Montserrat para cuerpo/UI, Bricolage para etiquetas. Retira los imports de @fontsource que queden sin uso.
3. Alinea globals.css con los nuevos valores HSL.
4. Cambia el default de ui-config a Montserrat y sanea localStorage para que un valor antiguo (Roboto/Inter/Poppins) caiga en Montserrat.
5. Ajusta soft-accent.ts si los fondos suaves pierden contraste.
6. No toques nombres, logos, auth, metadatos ni lógica de negocio.

Criterios de aceptación:
- La UI usa la paleta oficial en claro y oscuro, con contraste AA.
- Las tres fuentes cargan sin FOUC/CLS perceptible.
- Un usuario con una fuente antigua guardada ve Montserrat.
- npm run lint, type-check, test y build pasan.
- Entrega un resumen de archivos cambiados y capturas de login, dashboard, inventario y ventas en claro/oscuro.
```

---

## Prompt 2 — Nombre, metadatos y configuración

```text
Trabajas en C:\ProyectoCafe, portal Next.js. La Etapa 1 (tokens, paleta y fuentes) ya está implementada. Vas a ejecutar la Etapa 2: identidad visible y metadatos de Grieta.

Antes de codificar, lee:
- DOCS/MARCA/01-DIAGNOSTICO.md
- DOCS/MARCA/04-PLAN-IMPLEMENTACION.md (Etapa 2)
- Portal/src/app/layout.tsx, Portal/src/lib/runtime-config.ts
- Portal/messages/es.json, en.json, fr.json, pt.json
- compose.yaml, infra/main.bicep, Portal/Dockerfile, .env.example, Portal/.env.example

Objetivo: que la aplicación se identifique como Grieta en UI, pestaña, favicon y redes, sin cambiar identificadores técnicos.

Tareas:
1. Cambia el APP_NAME visible y los fallbacks a "Grieta" en runtime-config.ts y layout.tsx.
2. Actualiza auth.title, footer.copyright y cualquier texto visible "ProyectoCafe" en los 4 idiomas.
3. Completa metadata: title construido con APP_NAME (fallback "Grieta") + " — Gestión cafetalera", description, applicationName, icons, openGraph y twitter. Usa los recursos ya generados en Portal/public/brand/exports/favicon y /og. Si defines themeColor, hazlo en el export `viewport`, no en `metadata`.
4. Añade src/app/icon.png y src/app/apple-icon.png a partir de las exportaciones. Si añades manifest, excluye `manifest.webmanifest` en el matcher de `src/middleware.ts` para que sea público.
5. Actualiza APP_NAME/NEXT_PUBLIC_APP_NAME en .env.example, compose.yaml, infra/main.bicep, Portal/Dockerfile y DOCS/ENV.md.
6. No cambies Auth:Jwt:Issuer, Auth:Jwt:Audience, cookies pc_at/pc_csrf, rutas de API ni nombres de contenedores.

Criterios de aceptación:
- Pestaña con favicon y título de Grieta.
- Login, registro, sidebar y footer muestran Grieta; no queda "ProyectoCafe" visible.
- Open Graph correcto.
- La configuración de QA/PROD queda documentada para aplicar APP_NAME=Grieta.
- lint, type-check, test y build pasan.
```

---

## Prompt 3 — Logotipo y navegación

```text
Trabajas en C:\ProyectoCafe, portal Next.js + MUI. Las etapas 1 y 2 ya están implementadas: paleta/fuentes de Grieta y nombre visible actualizados. Vas a ejecutar la Etapa 3: logotipo y navegación.

Antes de codificar, lee:
- DOCS/MARCA/02-INVENTARIO-Y-ORGANIZACION.md
- DOCS/MARCA/03-GUIA-USO-RECURSOS.md (sección Logotipo)
- DOCS/MARCA/04-PLAN-IMPLEMENTACION.md (Etapa 3)
- Portal/src/components/layout/app-sidebar.tsx, header.tsx, footer.tsx
- Portal/public/brand/logos/ y Portal/src/brand/tokens.ts

Objetivo: sustituir los avatares de iniciales "PC" por el logotipo oficial y dejar una navegación coherente.

Tareas:
1. Crea Portal/src/components/brand/brand-logo.tsx con props variant (horizontal|stacked|isotipo), tone (color|blanco|negro|arena), size, withTagline y decorative. Usa next/image con width/height explícitos, object-fit contain y `unoptimized` para SVG (o un <img>); no habilites dangerouslyAllowSVG.
2. Sidebar: logo horizontal sin tagline cuando está abierto; isotipo cuando está colapsado. Conserva usuario, email y chip de versión.
3. Header: wordmark horizontal o nombre en Fraunces; evita duplicar el nombre en sidebar y header en desktop. Conserva búsqueda, notificaciones, tema, idioma y perfil.
4. Footer: "© {year} Grieta." y tagline en Bricolage, versión discreta.
5. Aplica área de resguardo (25% de la altura del isotipo) y alt correcto; alt="" en decorativos.
6. No cambies rutas, permisos, navegación ni lógica.

Criterios de aceptación:
- No quedan iniciales PC en sidebar/header/footer.
- Logo sin deformar, con resguardo, en sidebar abierto/colapsado y header móvil.
- Pruebas en 320/768/1024/1440 px.
- lint, type-check, test y build pasan.
```

---

## Prompt 4 — Autenticación y superficies de marca

```text
Trabajas en C:\ProyectoCafe, portal Next.js + MUI. Las etapas 1–3 ya están implementadas: tema Grieta, nombre, metadatos y logotipo en navegación. Vas a ejecutar la Etapa 4: login, registro y superficies de marca.

Antes de codificar, lee:
- DOCS/MARCA/03-GUIA-USO-RECURSOS.md (auth, patrones e iconos)
- DOCS/MARCA/04-PLAN-IMPLEMENTACION.md (Etapa 4)
- Portal/src/components/auth/AuthWrapper1.tsx y AuthCardWrapper.tsx
- Portal/src/app/login/page.tsx y register/page.tsx
- Portal/public/brand/patterns/ e icons/

Objetivo: convertir login y registro en la expresión más clara de Grieta sin alterar validaciones, campos ni flujo.

Tareas:
1. AuthWrapper1: fondo Hueso + patrón sutil (8–15% opacidad, aria-hidden, pointer-events none), con máscara/desvanecido.
2. AuthCardWrapper: Paper, borde Arena y sombra actual; conserva medidas y responsive.
3. Login y registro: logo apilado Full Color, título en Fraunces Café, subtítulo Montserrat, tagline "Café · Encuentro · Origen" en Bricolage, botón principal Oliva y enlaces Café/Oliva.
4. Si el fondo es Café en algún breakpoint, usa la variante blanca del logo.
5. Mantén exactamente los campos, mensajes de error y llamadas a la API.
6. No agregues contenido funcional al Dashboard.

Criterios de aceptación:
- Login y registro comparten composición y marca.
- El patrón no interfiere con campos, errores ni teclado.
- Contraste AA y responsive en 320/768/1440.
- El flujo de autenticación no cambia.
- lint, type-check, test y build pasan.
```

---

## Prompt 5 — Pulido de componentes y modo oscuro

```text
Trabajas en C:\ProyectoCafe, portal Next.js + MUI. Las etapas 1–4 ya están implementadas. Vas a ejecutar la Etapa 5: pulido de componentes, modo oscuro, accesibilidad y limpieza tipográfica.

Antes de codificar, lee:
- DOCS/MARCA/03-GUIA-USO-RECURSOS.md
- DOCS/MARCA/04-PLAN-IMPLEMENTACION.md (Etapa 5)
- DOCS/PORTAL_VISUAL_GUIDE.md
- Portal/src/theme/berry/overrides/*, soft-accent.ts
- Portal/src/components/layout/customization/Customization.tsx y FontFamily.tsx
- Portal/package.json

Objetivo: revisar lo que no se cubre solo con tokens y dejar la UI coherente en claro/oscuro, sin tocar lógica.

Tareas:
1. Revisa Button, Chip, Alert, DataGrid, TableCell, TableRow, Dialog, InputBase, OutlinedInput, Tabs y Paper; ajusta fondos suaves, bordes, hover y foco a la paleta.
2. Valida modo oscuro en login, dashboard, administración, inventario, ventas y compras; corrige contrastes.
3. Retira el selector de fuentes no corporativas o sustitúyelo por presets de marca. Mantén el selector de radio si se desea.
4. Elimina @fontsource/inter, poppins y roboto de package.json si ya no se usan, junto con imports muertos.
5. Revisa chips de estado, alerts, tablas y formularios; respeta DOCS/PORTAL_VISUAL_GUIDE.md.
6. No cambies estructura, rutas, permisos ni lógica de negocio.

Criterios de aceptación:
- Componentes y estados usan la paleta de marca.
- Modo oscuro legible y coherente; sin fondos pastel reutilizados.
- No quedan fuentes no corporativas en la UI.
- lint, type-check, test y build pasan.
```

---

## Prompt 6 — QA visual, documentación y cierre

```text
Trabajas en C:\ProyectoCafe, portal Next.js + MUI. Las etapas 1–5 ya están implementadas. Vas a ejecutar la Etapa 6: QA visual, accesibilidad, documentación y cierre.

Antes de empezar, lee:
- DOCS/MARCA/03-GUIA-USO-RECURSOS.md (checklist)
- DOCS/MARCA/04-PLAN-IMPLEMENTACION.md (Etapa 6 y DoD)
- README.md y DOCS/PORTAL_VISUAL_GUIDE.md

Objetivo: verificar que la identidad Grieta está completa, documentada y lista para producción.

Tareas:
1. Genera capturas de login, registro, dashboard, administración, inventario, ventas y compras en claro/oscuro y 320/768/1440.
2. Revisa contraste AA, foco, teclado, alt, aria-hidden, reduced motion y responsive.
3. Revisa favicon, título, manifest y Open Graph.
4. Revisa peso/carga de fuentes y patrones (CLS/LCP); aplica lazy loading si hace falta.
5. Actualiza README.md y DOCS/PORTAL_VISUAL_GUIDE.md; registra decisiones y pendientes en DOCS/MARCA.
6. Limpia assets/imports/dependencias no usados y verifica que no queden archivos temporales.
7. Ejecuta npm run ci y el build de Docker.

Criterios de aceptación:
- Checklist y DoD completos.
- CI y Docker build verdes.
- No queda "ProyectoCafe" visible en la UI.
- Documentación actualizada.
- No se introdujeron cambios funcionales ni nuevos alcances.
```

---

## Notas para el operador

1. **Una etapa por sesión.** No mezclar prompts para evitar cambios parciales difíciles de revisar.
2. **Rama por etapa.** `feature/brand-grieta-etapa-1`, etc., o una sola rama con commits separados.
3. **Antes de cada prompt,** confirmar que la etapa anterior está mergeada y que `npm run ci` pasa.
4. **Si una etapa falla,** no avanzar: corregir y volver a ejecutar el mismo prompt.
5. **Capturas:** guardar en `DOCS/MARCA/capturas/etapa-n/` para comparar antes/después.
6. **Decisiones pendientes:** resolverlas antes de la etapa correspondiente (nombre comercial, selector de fuentes, PWA, empty states).
