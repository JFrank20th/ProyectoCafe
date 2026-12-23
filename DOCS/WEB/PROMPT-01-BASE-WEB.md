# Prompt 01 — Base del proyecto `Web/`

**Fase:** 1 (parte A) · **Depende de:** nada.

```text
Trabajas en C:\ProyectoCafe (monorepo, rama actual ya actualizada). Lee DOCS/PLAN-PC-WEB.md completo, en especial §1, §3.1, §3.2, §4 y Fase 1.

Objetivo: crear la aplicación `Web/` (pc-web) como proyecto npm independiente, sin tocar `server/api/`, `Portal/`, `infra/`, CI ni documentación de despliegue.

Haz lo siguiente:
1. Crea `Web/` con Next.js 15.5.12 + React 19.2.4 + TypeScript 5.9.3 estricto + Tailwind 3.4.19 + ESLint 9 (`eslint-config-next`), App Router con `src/`, sin MUI ni dependencias de `Portal/`.
2. Scripts `dev` (puerto 3020), `build`, `start`, `lint`, `type-check`, `test` (`node scripts/run-tests.mjs` con `tsx`) y `ci`; genera `package-lock.json`.
3. `Web/next.config.js` con `output: 'standalone'`, `outputFileTracingRoot`, `devtoolSegmentExplorer: false` y sin cabeceras CORS.
4. `Web/src/brand/tokens.ts` espejo de `Portal/src/brand/tokens.ts` y test de paridad en `Web/src/tests/brand-tokens.test.ts`.
5. Copia fuentes OFL (`fraunces`, `montserrat`, `bricolage-grotesque`) a `Web/src/assets/fonts/` y assets de `Portal/public/brand/` a `Web/public/brand/`. Carga fuentes con `next/font/local` en `Web/src/app/layout.tsx`, metadatos base (título, descripción, Open Graph, iconos, `lang="es-CO"`) y `Web/src/app/globals.css` con variables de marca.
6. `Web/src/lib/runtime-config.ts` con `PC_WEB_API_URL`, `PC_WEB_PUBLIC_ORIGIN` y `APP_NAME` (por defecto `Grieta Café`), inyección runtime en layout, `Web/.env.example`, `.gitignore` y `.dockerignore`.
7. `Web/src/app/api/health/route.ts` (`GET` → `{ "status": "ok" }`, dinámico, `no-store`) y página provisional `Web/src/app/page.tsx` con tipografía y paleta de marca, sin diseño editorial definitivo.
8. `Web/Dockerfile` multi-etapa (`node:22-slim`, standalone, usuario no root, puerto 3000, configuración por variables de runtime) modelado sobre `Portal/Dockerfile`.

Restricciones: no uses `NEXT_PUBLIC_*` para valores que cambian por entorno; no implementes lógica de negocio; no hagas commit, no cambies de rama ni hagas push.

Verifica en `Web/`: `npm ci`, `npm run lint`, `npm run type-check`, `npm test`, `npm run build`. Marca en DOCS/PLAN-PC-WEB.md solo los ítems de Fase 1 que realmente completaste y reporta el resultado.
```
