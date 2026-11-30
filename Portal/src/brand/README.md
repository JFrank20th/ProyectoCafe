# Brand GRIETA — código y tokens

Esta carpeta contiene la capa de código de la identidad de marca. En la fase de
análisis **no está conectada al tema**; sirve como fuente única para las etapas
de implementación.

## Archivos

| Archivo | Uso |
| --- | --- |
| `tokens.ts` | Nombre, tagline, colores oficiales, fuentes, mapeo semántico y rutas de recursos. |

## Reglas de consumo

1. Importar siempre los valores desde `@/brand/tokens`; no duplicar hex, nombres
   de fuente ni rutas de assets en componentes.
2. Los recursos viven en `Portal/public/brand` y se referencian con rutas
   absolutas (`/brand/...`) mediante `next/image` o `<img>` según el caso.
3. Las fuentes viven en `Portal/src/assets/fonts` y se cargan con
   `next/font/local` en `src/app/layout.tsx`.
4. No cambiar los valores oficiales sin actualizar el manual y este archivo.
5. El nombre visible es **Grieta**. `ProyectoCafe` queda como nombre interno del
   repositorio, la solución .NET y los identificadores técnicos (JWT, cookies,
   imágenes de contenedor).

## Ejemplo futuro

```tsx
import { BRAND, BRAND_ASSETS } from '@/brand/tokens';

<h1>{BRAND.name}</h1>
<img src={BRAND_ASSETS.logos.isotipoColor} alt="" width={32} height={32} />
```
