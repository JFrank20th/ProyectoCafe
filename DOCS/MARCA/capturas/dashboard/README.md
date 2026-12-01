# Capturas del Dashboard — cierre Fase 6

Evidencia visual del Dashboard implementado en `/dashboard`.

| Archivo | Tema | Ancho |
| --- | --- | --- |
| `dashboard-light-320.png` | Claro | 320 px |
| `dashboard-dark-320.png` | Oscuro | 320 px |
| `dashboard-light-768.png` | Claro | 768 px |
| `dashboard-dark-768.png` | Oscuro | 768 px |
| `dashboard-light-1440.png` | Claro | 1440 px |
| `dashboard-dark-1440.png` | Oscuro | 1440 px |

- Capturadas con Chrome headless sobre el build de producción del Portal
  (`next start`), con la sesión de un usuario autorizado y el período **90 d**
  para mostrar datos reales.
- No se insertaron datos de demostración: las cifras provienen de la base de
  desarrollo local existente.
- Las capturas son de página completa; las tablas conservan su scroll interno en
  móvil, por lo que el ancho del documento no supera el viewport.
- La verificación automatizada de accesibilidad (axe-core), contraste, foco,
  teclado, `aria-label`, encabezados de tabla y `prefers-reduced-motion` se
  registra en `DOCS/MARCA/06-QA-CIERRE.md`.

Archivos de evidencia:

- `qa-summary.json`: cifras del Dashboard contrastadas con Ventas, Compras e
  Inventario, códigos HTTP y resultado de los `checks`.
- `qa-audit.json`: axe-core en 320/1440, claro/oscuro, con 0 violaciones WCAG
  2 A/AA; sin desbordamiento de página; sin controles sin nombre.
- `qa-runtime.json`: error parcial y cuenta sin permisos.
