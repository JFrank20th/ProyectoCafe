# =============================================================================
# ProyectoCafe Web (pc-web) — Dockerfile multi-etapa
# =============================================================================
# PATRÓN RUNTIME CONFIG: las variables de entorno NO se hornean en build time.
# Se inyectan en runtime desde:
#   - app/layout.tsx        -> window.__RUNTIME_ENV__ (server-side)
#   - lib/runtime-config.ts -> getRuntimeConfig()      (client-side)
#
# La MISMA imagen Docker funciona en local, QA y PROD sin rebuild. Solo se
# pasan como env vars al contenedor: PC_WEB_API_URL, PC_WEB_PUBLIC_ORIGIN y
# APP_NAME. Ver .env.example para la lista completa.
# =============================================================================

# ── Etapa 1: Dependencias ────────────────────────────────────────────────────
FROM node:22-slim AS deps
WORKDIR /app

COPY package.json package-lock.json* ./
RUN npm ci

# ── Etapa 2: Builder ─────────────────────────────────────────────────────────
FROM node:22-slim AS builder
WORKDIR /app

COPY --from=deps /app/node_modules ./node_modules
COPY . .

ENV NEXT_TELEMETRY_DISABLED=1
ENV NODE_ENV=production

# Lint y typecheck se ejecutan siempre en el build (igual que en CI).
# Las URLs y el nombre de la app se inyectan en runtime; no se definen aquí.

RUN npm run build

# ── Etapa 3: Runner ──────────────────────────────────────────────────────────
FROM node:22-slim AS runner
WORKDIR /app

ENV NODE_ENV=production
ENV NEXT_TELEMETRY_DISABLED=1

# Usuario no-root
RUN groupadd --system --gid 1001 nodejs \
 && useradd  --system --uid 1001 -g nodejs nextjs

# Copiar artefactos del build standalone
COPY --from=builder /app/public              ./public
COPY --from=builder /app/.next/standalone    ./
COPY --from=builder /app/.next/static        ./.next/static

RUN chown -R nextjs:nodejs /app

USER nextjs

EXPOSE 3000

# =============================================================================
# Variables de runtime — DEBEN pasarse al contenedor (Azure Container Apps,
# docker-compose, etc.). Ver .env.example para la lista completa.
#
# PC_WEB_API_URL: URL base de pc-api, leída solo en el servidor de Next
#   (Server Components y route handlers BFF). El navegador nunca la usa.
# PC_WEB_PUBLIC_ORIGIN: origen público de pc-web para URLs absolutas/SEO.
# APP_NAME: nombre visible de la marca (por defecto Grieta Café).
# =============================================================================
ENV PORT=3000
ENV HOSTNAME="0.0.0.0"

CMD ["node", "server.js"]
