# Prompt 08 — Web: design system, layout, portada, origen y legal

**Fase:** 4 (parte A) · **Depende de:** Prompt 05 (API) y Prompt 01 (base `Web/`).

```text
Trabajas en C:\ProyectoCafe (monorepo, rama actual ya actualizada). Lee DOCS/PLAN-PC-WEB.md completo, en especial §3.2, §4, §5 (endpoints públicos) y Fase 4. Revisa `Web/` (Prompt 01) y la API pública (Prompt 05).

Objetivo: construir la base visual editorial de `pc-web` y las páginas públicas estáticas/ISR iniciales, consumiendo la API desde servidor.

Haz lo siguiente:
1. Construye el design system base en `Web/src/components/ui` (tipografía, grid, botones, cards, header/footer y componentes editoriales) usando los tokens de marca existentes.
2. Implementa el layout público con header (navegación y botón de carrito) y footer Café, y las páginas `/` (hero full-bleed, manifiesto, última cosecha, historia destacada, procesos, galería horizontal, CTA/footer), `/origen` (territorio, finca/productor, cosecha, procesos lavado/honey/natural, tueste) y `/legal/[slug]` (Habeas Data, términos, envíos), según los wireframes de §4.
3. Integra el consumo de API con Server Components/ISR usando `PC_WEB_API_URL` (nunca desde el navegador), configura `revalidate`/tags y asume caché efímera por réplica. Usa runtime-config, no `NEXT_PUBLIC_*`.
4. Implementa SEO base: metadata por página, Open Graph, helpers de JSON-LD, `/sitemap.xml`, `/robots.txt`, `/opengraph-image` y canonical.
5. Asegura responsive 360/768/1024/1440, accesibilidad WCAG 2.2 AA (teclado, foco, contraste, alt) y `next/image` optimizado. No implementes aún `/historias`, `/tienda`, carrito ni checkout (van en prompts posteriores); puedes dejar enlaces y estados vacíos.

Restricciones: no toques `server/api/`, `Portal/` ni infraestructura; no uses MUI; no hagas commit, no cambies de rama ni hagas push.

Verifica en `Web/`: `npm ci`, `npm run lint`, `npm run type-check`, `npm test`, `npm run build`. Marca en DOCS/PLAN-PC-WEB.md solo los ítems de Fase 4 completados y reporta el resultado.
```
