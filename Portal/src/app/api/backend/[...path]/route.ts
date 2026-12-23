import {
  handleBackendProxyRequest,
  type BackendProxyContext,
} from '@/lib/server/backend-proxy';

export const dynamic = 'force-dynamic';
export const runtime = 'nodejs';

/**
 * BFF same-origin del Portal. El navegador llama a `/api/backend/...` en su
 * propio origen; este handler reenvía a `pc-api` con allowlist estricta y
 * reescribe `Set-Cookie` sin `Domain` para que `pc_at`/`pc_csrf` queden
 * host-only del host del Portal.
 */
export async function GET(request: Request, context: BackendProxyContext): Promise<Response> {
  return handleBackendProxyRequest(request, context);
}

export async function POST(request: Request, context: BackendProxyContext): Promise<Response> {
  return handleBackendProxyRequest(request, context);
}

export async function PUT(request: Request, context: BackendProxyContext): Promise<Response> {
  return handleBackendProxyRequest(request, context);
}

export async function DELETE(request: Request, context: BackendProxyContext): Promise<Response> {
  return handleBackendProxyRequest(request, context);
}

export async function OPTIONS(): Promise<Response> {
  return new Response(
    JSON.stringify({ error: { code: 'METHOD_NOT_ALLOWED', message: 'Método no permitido.' } }),
    {
      status: 405,
      headers: {
        'Content-Type': 'application/json; charset=utf-8',
        'Cache-Control': 'no-store',
        Allow: 'GET, POST, PUT, DELETE',
      },
    },
  );
}
