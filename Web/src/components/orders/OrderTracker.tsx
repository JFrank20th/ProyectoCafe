'use client';

import Link from 'next/link';
import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';

import { Badge } from '@/components/ui/Badge';
import { Button, ButtonLink } from '@/components/ui/Button';
import { Card } from '@/components/ui/Card';
import { Container } from '@/components/ui/Container';
import { Body, Heading, Overline } from '@/components/ui/typography';
import { formatCop } from '@/lib/format';
import {
  buildWhatsAppOrderUrl,
  DELIVERY_METHOD_LABELS,
  getOrderStatusDescription,
  getOrderStepIndex,
  isPublicOrderStatus,
  isStoredOrderTokenExpired,
  isValidOrderToken,
  loadOrderToken,
  normalizeOrderCode,
  ORDER_STATUS_LABELS,
  ORDER_STATUS_STEPS,
  ORDER_TOKEN_EXPIRATION_COPY,
  orderStatusBffPath,
  PAYMENT_METHOD_LABELS,
  PAYMENT_STATUS_LABELS,
  readOrderResponseError,
  removeOrderToken,
  saveOrderToken,
  type OrderRequestError,
  type PublicOrderStatus,
} from '@/lib/orders';
import { getGrindLabel } from '@/lib/shop';
import { cn } from '@/lib/cn';

type OrderTrackerProps = {
  code: string;
  whatsApp: string | null;
};

type TrackerPhase = 'initializing' | 'loading' | 'ready' | 'missing' | 'error';

function formatDateTime(value: string | null | undefined): string | null {
  if (!value) {
    return null;
  }
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return null;
  }
  return new Intl.DateTimeFormat('es-CO', {
    day: 'numeric',
    month: 'long',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    timeZone: 'America/Bogota',
  }).format(date);
}

function orderError(
  kind: OrderRequestError['kind'],
  message: string,
  status = 404,
): OrderRequestError {
  return {
    status,
    kind,
    title: kind === 'expired' ? 'Consulta no disponible' : 'Error',
    message,
    fieldErrors: {},
    retryAfterSeconds: null,
  };
}

export function OrderTracker({ code, whatsApp }: OrderTrackerProps) {
  const normalizedCode = normalizeOrderCode(code);
  const [phase, setPhase] = useState<TrackerPhase>('initializing');
  const [order, setOrder] = useState<PublicOrderStatus | null>(null);
  const [error, setError] = useState<OrderRequestError | null>(null);
  const [tokenInput, setTokenInput] = useState('');
  const [tokenError, setTokenError] = useState<string | null>(null);
  const activeTokenRef = useRef<string | null>(null);
  const requestSeqRef = useRef(0);

  const lookup = useCallback(
    async (token: string) => {
      activeTokenRef.current = token;
      const sequence = requestSeqRef.current + 1;
      requestSeqRef.current = sequence;
      setPhase('loading');
      setError(null);
      setTokenError(null);

      try {
        const response = await fetch(orderStatusBffPath(normalizedCode), {
          method: 'GET',
          headers: {
            Accept: 'application/json',
            'X-Order-Token': token,
          },
          cache: 'no-store',
          credentials: 'omit',
        });

        if (requestSeqRef.current !== sequence) {
          return;
        }

        if (!response.ok) {
          if (response.status === 404) {
            removeOrderToken(typeof window !== 'undefined' ? window.sessionStorage : null, normalizedCode);
            activeTokenRef.current = null;
            setOrder(null);
            setError(orderError('expired', ORDER_TOKEN_EXPIRATION_COPY, 404));
            setPhase('error');
            return;
          }

          const requestError = await readOrderResponseError(
            response,
            'No pudimos consultar el estado de tu pedido.',
          );
          if (requestSeqRef.current !== sequence) {
            return;
          }
          setError(requestError);
          setPhase('error');
          return;
        }

        const data: unknown = await response.json();
        if (requestSeqRef.current !== sequence) {
          return;
        }
        if (!isPublicOrderStatus(data)) {
          setError(
            orderError(
              'server',
              'Recibimos una respuesta inesperada al consultar tu pedido. Intenta de nuevo.',
              502,
            ),
          );
          setPhase('error');
          return;
        }

        setOrder(data);
        setError(null);
        setPhase('ready');
      } catch {
        if (requestSeqRef.current !== sequence) {
          return;
        }
        setError(
          orderError(
            'network',
            'No pudimos conectar con el servicio en este momento. Revisa tu conexión e inténtalo de nuevo.',
            0,
          ),
        );
        setPhase('error');
      }
    },
    [normalizedCode],
  );

  useEffect(() => {
    requestSeqRef.current += 1;
    setOrder(null);
    setError(null);
    setTokenError(null);
    activeTokenRef.current = null;

    const storage = typeof window !== 'undefined' ? window.sessionStorage : null;
    const stored = loadOrderToken(storage, normalizedCode);
    if (!stored) {
      activeTokenRef.current = null;
      setPhase('missing');
      return;
    }

    if (isStoredOrderTokenExpired(stored)) {
      removeOrderToken(storage, normalizedCode);
      activeTokenRef.current = null;
      setError(orderError('expired', ORDER_TOKEN_EXPIRATION_COPY, 404));
      setPhase('error');
      return;
    }

    void lookup(stored.token);

    return () => {
      requestSeqRef.current += 1;
    };
  }, [normalizedCode, lookup]);

  const handleTokenSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const token = tokenInput.trim();
    if (!isValidOrderToken(token)) {
      setTokenError('Ingresa el token de consulta completo que recibiste al crear el pedido.');
      return;
    }
    const storage = typeof window !== 'undefined' ? window.sessionStorage : null;
    saveOrderToken(storage, normalizedCode, { token, expiresAt: null });
    setTokenInput('');
    setTokenError(null);
    void lookup(token);
  };

  const handleRefresh = () => {
    if (activeTokenRef.current) {
      void lookup(activeTokenRef.current);
    }
  };

  const whatsAppUrl = buildWhatsAppOrderUrl(whatsApp, normalizedCode);
  const loading = phase === 'loading' || phase === 'initializing';
  const showTokenForm = phase === 'missing' || (phase === 'error' && !activeTokenRef.current);
  const stepIndex = order ? getOrderStepIndex(order.estado) : -1;

  return (
    <main id="contenido" className="bg-hueso pb-16 pt-[6.5rem] sm:pb-24 sm:pt-[8rem]">
      <Container>
        <nav aria-label="Ruta de navegación">
          <ol className="flex flex-wrap items-center gap-x-2 gap-y-1 font-label text-[0.68rem] uppercase tracking-[0.16em] text-[#6A5B4F]">
            <li>
              <Link
                href="/"
                className="rounded-sm underline decoration-arena underline-offset-4 hover:text-oliva focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva"
              >
                Inicio
              </Link>
            </li>
            <li aria-hidden="true">/</li>
            <li>
              <Link
                href="/tienda"
                className="rounded-sm underline decoration-arena underline-offset-4 hover:text-oliva focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva"
              >
                Tienda
              </Link>
            </li>
            <li aria-hidden="true">/</li>
            <li aria-current="page" className="text-oliva">
              Pedido {normalizedCode}
            </li>
          </ol>
        </nav>

        <div className="mt-7">
          <Overline>Seguimiento de pedido</Overline>
          <Heading as="h1" size="lg" className="mt-2">
            {order ? ORDER_STATUS_LABELS[order.estado] : 'Tu pedido'}
          </Heading>
          <p className="mt-3 font-label text-[0.76rem] uppercase tracking-[0.18em] text-oliva">
            Código público: {normalizedCode}
          </p>
          <Body tone="muted" className="mt-3 max-w-2xl">
            Consulta el avance de tu pedido con el token privado que recibiste al confirmarlo. El
            token no se guarda en la URL ni se comparte con terceros.
          </Body>
        </div>

        {loading && !order ? (
          <p
            role="status"
            aria-live="polite"
            className="mt-9 border border-dashed border-arena bg-paper/70 p-8 font-body text-sm text-tinta/75"
          >
            Consultando el estado de tu pedido…
          </p>
        ) : null}

        {!loading && error ? (
          <div
            role="alert"
            className="mt-9 border border-cafe/40 bg-[#F7EDE4] p-5 font-body text-sm leading-relaxed text-cafe sm:p-6"
          >
            <p className="font-semibold">{error.title}</p>
            <p className="mt-1">{error.message}</p>
            {error.retryAfterSeconds ? (
              <p className="mt-2 text-xs">
                Puedes reintentar en aproximadamente {error.retryAfterSeconds} segundos.
              </p>
            ) : null}
            {error.kind === 'network' || error.kind === 'server' || error.kind === 'rate-limit' ? (
              activeTokenRef.current ? (
                <div className="mt-4">
                  <Button type="button" variant="outline" onClick={handleRefresh} disabled={loading}>
                    Reintentar consulta
                  </Button>
                </div>
              ) : null
            ) : null}
          </div>
        ) : null}

        {showTokenForm ? (
          <Card className="mt-8 max-w-xl p-5 sm:p-6">
            <h2 className="font-display text-xl font-semibold text-tinta">Consultar con token</h2>
            <p className="mt-2 font-body text-sm leading-relaxed text-tinta/80">
              Por seguridad, el token de consulta solo se entrega una vez al crear el pedido y
              tiene vigencia limitada. Pégalo aquí si abriste este seguimiento en otro momento o
              dispositivo.
            </p>
            <form onSubmit={handleTokenSubmit} className="mt-4" noValidate>
              <label
                htmlFor="order-token"
                className="font-label text-[0.66rem] font-semibold uppercase tracking-[0.16em] text-oliva"
              >
                Token de consulta
              </label>
              <input
                id="order-token"
                name="token"
                type="text"
                autoComplete="off"
                spellCheck={false}
                value={tokenInput}
                onChange={(event) => {
                  setTokenInput(event.target.value);
                  if (tokenError) setTokenError(null);
                }}
                aria-invalid={Boolean(tokenError)}
                aria-describedby={tokenError ? 'order-token-error' : undefined}
                className="mt-1.5 w-full rounded-sm border border-arena bg-paper px-3.5 py-2.5 font-mono text-sm text-tinta focus:border-oliva focus:outline-none focus:ring-2 focus:ring-oliva/30"
              />
              {tokenError ? (
                <p id="order-token-error" role="alert" className="mt-1.5 font-body text-xs text-cafe">
                  {tokenError}
                </p>
              ) : null}
              <Button type="submit" variant="primary" className="mt-4" disabled={loading}>
                {loading ? 'Consultando…' : 'Consultar pedido'}
              </Button>
            </form>
          </Card>
        ) : null}

        {order ? (
          <div className="mt-9 grid gap-8 lg:grid-cols-[minmax(0,1fr)_360px] lg:items-start lg:gap-12">
            <div className="space-y-6">
              <Card className="p-5 sm:p-7" aria-live="polite">
                <div className="flex flex-wrap items-center gap-3">
                  <Badge
                    tone={order.estado === 'Cancelado' ? 'outline' : 'default'}
                    className={order.estado === 'Cancelado' ? 'border-cafe text-cafe' : undefined}
                  >
                    {ORDER_STATUS_LABELS[order.estado]}
                  </Badge>
                  <Badge tone="outline">{PAYMENT_STATUS_LABELS[order.estadoPago]}</Badge>
                </div>
                <h2 className="mt-4 font-display text-2xl font-semibold text-tinta">
                  {order.estado === 'Nuevo'
                    ? '¡Gracias! Recibimos tu pedido'
                    : ORDER_STATUS_LABELS[order.estado]}
                </h2>
                <Body className="mt-2" tone="muted">
                  {getOrderStatusDescription(order.estado, order.metodoPago)}
                </Body>

                {order.estado === 'Cancelado' ? (
                  <div className="mt-5 border border-cafe/30 bg-hueso/70 p-4 font-body text-sm text-cafe">
                    Este pedido está cancelado. El stock reservado fue liberado.
                  </div>
                ) : (
                  <ol className="mt-6 grid gap-3 sm:grid-cols-5" aria-label="Avance del pedido">
                    {ORDER_STATUS_STEPS.map((step, index) => {
                      const done = stepIndex > index;
                      const current = stepIndex === index;
                      return (
                        <li
                          key={step.estado}
                          aria-current={current ? 'step' : undefined}
                          className={cn(
                            'border-t-2 pt-2 font-label text-[0.62rem] uppercase tracking-[0.14em]',
                            done || current ? 'border-oliva text-oliva' : 'border-arena text-[#6A5B4F]',
                            current && 'font-bold text-tinta',
                          )}
                        >
                          {index + 1}. {step.label}
                        </li>
                      );
                    })}
                  </ol>
                )}

                <div className="mt-6 flex flex-wrap gap-3">
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    onClick={handleRefresh}
                    disabled={loading}
                  >
                    {loading ? 'Actualizando…' : 'Actualizar estado'}
                  </Button>
                  {whatsAppUrl ? (
                    <ButtonLink
                      href={whatsAppUrl}
                      variant="primary"
                      size="sm"
                      external
                      withArrow
                    >
                      Escribir por WhatsApp
                    </ButtonLink>
                  ) : null}
                </div>
                {whatsAppUrl ? (
                  <p className="mt-3 font-body text-xs leading-relaxed text-[#6A5B4F]">
                    La notificación por WhatsApp es opcional y gratuita: el pedido ya quedó
                    registrado en la bandeja de la tostaduría. El mensaje solo incluye tu código.
                  </p>
                ) : null}
              </Card>

              <Card className="p-5 sm:p-7">
                <h2 className="font-display text-xl font-semibold text-tinta">Productos</h2>
                <ul className="mt-4 divide-y divide-arena/70 border-y border-arena/70">
                  {order.items.map((item, index) => (
                    <li
                      key={`${item.slugProducto}-${item.presentacionGramos}-${item.molienda}-${index}`}
                      className="flex justify-between gap-3 py-3"
                    >
                      <div className="min-w-0">
                        <p className="font-body text-sm font-semibold text-tinta">{item.nombreProducto}</p>
                        <p className="mt-0.5 font-label text-[0.6rem] uppercase tracking-[0.12em] text-oliva">
                          {item.presentacionGramos} g · {getGrindLabel(item.molienda)} · x{item.cantidad}
                        </p>
                        <p className="mt-1 font-body text-xs text-[#6A5B4F]">
                          {formatCop(item.precioUnitario)} c/u
                        </p>
                      </div>
                      <p className="shrink-0 font-body text-sm font-semibold text-tinta">
                        {formatCop(item.subtotal)}
                      </p>
                    </li>
                  ))}
                </ul>

                <dl className="mt-4 space-y-2 font-body text-sm">
                  <div className="flex justify-between gap-4">
                    <dt className="text-[#6A5B4F]">Subtotal</dt>
                    <dd className="text-tinta">{formatCop(order.subtotal)}</dd>
                  </div>
                  <div className="flex justify-between gap-4">
                    <dt className="text-[#6A5B4F]">Envío</dt>
                    <dd className="text-tinta">
                      {order.envio === 0 ? 'Sin costo' : formatCop(order.envio)}
                    </dd>
                  </div>
                  <div className="flex justify-between gap-4 border-t border-arena/70 pt-3">
                    <dt className="font-semibold text-tinta">Total</dt>
                    <dd className="font-display text-2xl font-semibold text-tinta">
                      {formatCop(order.total)}
                    </dd>
                  </div>
                </dl>
              </Card>
            </div>

            <aside className="space-y-4 lg:sticky lg:top-[6.5rem]">
              <Card className="p-5 sm:p-6">
                <h2 className="font-display text-xl font-semibold text-tinta">Detalle</h2>
                <dl className="mt-4 space-y-3 font-body text-sm">
                  <div>
                    <dt className="font-label text-[0.62rem] uppercase tracking-[0.14em] text-oliva">
                      Entrega
                    </dt>
                    <dd className="mt-0.5 text-tinta">{DELIVERY_METHOD_LABELS[order.metodoEntrega]}</dd>
                  </div>
                  <div>
                    <dt className="font-label text-[0.62rem] uppercase tracking-[0.14em] text-oliva">
                      Pago
                    </dt>
                    <dd className="mt-0.5 text-tinta">{PAYMENT_METHOD_LABELS[order.metodoPago]}</dd>
                  </div>
                  <div>
                    <dt className="font-label text-[0.62rem] uppercase tracking-[0.14em] text-oliva">
                      Creado
                    </dt>
                    <dd className="mt-0.5 text-tinta">{formatDateTime(order.creadoEn) ?? '—'}</dd>
                  </div>
                  {order.actualizadoEn ? (
                    <div>
                      <dt className="font-label text-[0.62rem] uppercase tracking-[0.14em] text-oliva">
                        Última actualización
                      </dt>
                      <dd className="mt-0.5 text-tinta">
                        {formatDateTime(order.actualizadoEn) ?? '—'}
                      </dd>
                    </div>
                  ) : null}
                </dl>
                <p className="mt-4 border-t border-arena/70 pt-4 font-body text-xs leading-relaxed text-[#6A5B4F]">
                  Conserva tu código público <strong>{normalizedCode}</strong>. Por seguridad, el
                  token de consulta no se puede recuperar si cierras esta sesión.
                </p>
              </Card>
              <ButtonLink href="/tienda" variant="ghost" className="w-full" withArrow={false}>
                Seguir explorando la tienda
              </ButtonLink>
            </aside>
          </div>
        ) : null}
      </Container>
    </main>
  );
}
