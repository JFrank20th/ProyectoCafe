# Identidad de marca Grieta — ProyectoCafe

Esta carpeta reúne el análisis, los recursos y el plan para adaptar la identidad
visual de **Grieta** al Portal de **ProyectoCafe**.

## Documentos

| Documento | Contenido |
| --- | --- |
| [`01-DIAGNOSTICO.md`](01-DIAGNOSTICO.md) | Estado visual actual, brechas, contrastes, riesgos y decisiones. |
| [`02-INVENTARIO-Y-ORGANIZACION.md`](02-INVENTARIO-Y-ORGANIZACION.md) | Inventario del manual, recursos seleccionados, árbol del repo y convenciones. |
| [`03-GUIA-USO-RECURSOS.md`](03-GUIA-USO-RECURSOS.md) | Criterios de color, tipografía, logotipo, patrones y componentes. |
| [`04-PLAN-IMPLEMENTACION.md`](04-PLAN-IMPLEMENTACION.md) | Plan por etapas, dependencias, impactos, rollback y DoD. |
| [`05-PROMPTS.md`](05-PROMPTS.md) | Prompts cortos e independientes para ejecutar cada etapa. |
| [`06-QA-CIERRE.md`](06-QA-CIERRE.md) | QA visual, accesibilidad, rendimiento, limpieza, CI/Docker y cierre. |
| [`fuente/Colorimetria Grieta.pdf`](fuente/Colorimetria%20Grieta.pdf) | Copia de referencia de la colorimetría oficial. |

## Recursos preparados

- **Logotipos:** 15 SVG en `Portal/public/brand/logos` (horizontal con/sin tagline, apilado e isotipo; color, blanco, negro y Arena).
- **Iconos:** 12 SVG sin fondo en `Portal/public/brand/icons` (6 motivos × crema/olivo).
- **Patrones:** 6 SVG en `Portal/public/brand/patterns`.
- **Exportaciones:** favicon ICO/PNG, iconos PWA/Apple y Open Graph en `Portal/public/brand/exports`.
- **Tipografías:** Fraunces, Montserrat y Bricolage Grotesque en `Portal/src/assets/fonts`, con licencias OFL.
- **Tokens:** `Portal/src/brand/tokens.ts`.

## Decisiones clave

1. La UI muestra **Grieta**; `ProyectoCafe` queda como nombre interno y técnico.
2. Paleta oficial: Ocre `#CC8B3F`, Arena `#D1C4A1`, Oliva `#68633E`, Café `#533C2F`, Hueso `#E9E6DC`.
3. Tipografía: Fraunces (títulos), Montserrat (cuerpo/UI), Bricolage Grotesque (etiquetas).
4. No se modifican JWT, cookies, API, base de datos ni lógica de negocio.
5. Los recursos originales del manual no se modificaron; las copias web están recortadas al área de tinta.

## Estado de la fase

- **Etapas 0–6: completadas y verificadas.**
- La identidad Grieta está aplicada en login, registro, dashboard, administración, inventario, ventas y compras.
- La UI no muestra `ProyectoCafe`; solo permanece en nombres internos y variables técnicas.
- CI y build de Docker validados. Evidencia: [`06-QA-CIERRE.md`](06-QA-CIERRE.md).

## Decisiones cerradas

- La UI muestra **Grieta**; `ProyectoCafe` es el nombre interno/técnico.
- El selector de tipografía se retiró; solo queda el radio de borde.
- Manifest PWA mínimo implementado; sin service worker ni offline.
- Los empty states no se rediseñaron en esta fase (Dashboard sigue vacío).
- Los bordes de inputs usan `grey.400` para cumplir AA no textual; los divisores conservan Arena.

## Pendientes (no bloquean el cierre)

- Optimización de fuentes a WOFF2/subsetting para reducir transferencia.
- PWA completa con service worker, si el negocio la requiere.
- Identidad en correos transaccionales, si existen.
- Rediseño de empty states de módulos en una etapa funcional posterior.
