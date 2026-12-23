/**
 * Runtime Configuration — pc-web
 *
 * Lee variables de entorno en RUNTIME (no en build time).
 * - Cliente: lee de window.__RUNTIME_ENV__ (inyectado por app/layout.tsx)
 * - Servidor: lee de process.env
 *
 * No usar variables públicas horneadas en build para valores por entorno.
 */

export const DEFAULT_APP_NAME = 'Grieta Café';
export const DEFAULT_API_URL = 'http://localhost:5000';
export const DEFAULT_PUBLIC_ORIGIN = 'http://localhost:3020';

declare global {
  interface Window {
    __RUNTIME_ENV__?: RuntimeConfig;
  }
}

export type RuntimeConfig = {
  API_URL: string;
  PUBLIC_ORIGIN: string;
  APP_NAME: string;
};

function getServerRuntimeConfig(): RuntimeConfig {
  return {
    API_URL: process.env['PC_WEB_API_URL'] || DEFAULT_API_URL,
    PUBLIC_ORIGIN: process.env['PC_WEB_PUBLIC_ORIGIN'] || DEFAULT_PUBLIC_ORIGIN,
    APP_NAME: process.env['APP_NAME'] || DEFAULT_APP_NAME,
  };
}

export function getRuntimeConfig(): RuntimeConfig {
  if (typeof window !== 'undefined' && window.__RUNTIME_ENV__) {
    return window.__RUNTIME_ENV__;
  }

  return getServerRuntimeConfig();
}
