# Tipografías de marca

Fuente: `Marca/2. Tipografías` del manual de identidad. Se copiaron los archivos
variables y sus licencias **OFL** sin modificarlos.

| Familia | Archivo | Rol propuesto |
| --- | --- | --- |
| Fraunces | `fraunces/Fraunces-VariableFont.ttf` | Títulos editoriales, logotipo y pantallas de acceso. |
| Montserrat | `montserrat/Montserrat-VariableFont.ttf` | Cuerpo, formularios, tablas, botones y navegación. |
| Bricolage Grotesque | `bricolage-grotesque/BricolageGrotesque-VariableFont.ttf` | Etiquetas, overlines, chips y subtítulos de sección. |

## Carga prevista

Se cargarán con `next/font/local` en `Portal/src/app/layout.tsx`, exponiendo
variables CSS (`--font-brand-display`, `--font-brand-body`, `--font-brand-label`)
y asignándolas en `buildTypography()`.

```ts
import localFont from 'next/font/local';

const brandDisplay = localFont({
  src: '../assets/fonts/fraunces/Fraunces-VariableFont.ttf',
  variable: '--font-brand-display',
  display: 'swap',
  weight: '100 900',
  preload: false,
});

const brandBody = localFont({
  src: '../assets/fonts/montserrat/Montserrat-VariableFont.ttf',
  variable: '--font-brand-body',
  display: 'swap',
  weight: '100 900',
  preload: true,
});

const brandLabel = localFont({
  src: '../assets/fonts/bricolage-grotesque/BricolageGrotesque-VariableFont.ttf',
  variable: '--font-brand-label',
  display: 'swap',
  weight: '200 800',
  preload: false,
});
```

## Licencias

Cada carpeta incluye `OFL.txt`. Las fuentes se distribuyen bajo SIL Open Font
License 1.1; se permite su uso y redistribución dentro de la aplicación.
