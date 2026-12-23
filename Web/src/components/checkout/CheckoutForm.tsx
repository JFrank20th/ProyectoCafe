'use client';

import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { useMemo, useRef, useState, type FormEvent } from 'react';

import { useCart } from '@/components/cart/CartProvider';
import { Button, ButtonLink } from '@/components/ui/Button';
import { Card } from '@/components/ui/Card';
import { Container } from '@/components/ui/Container';
import { EmptyState } from '@/components/ui/EmptyState';
import { Body, Heading, Overline } from '@/components/ui/typography';
import type { PublicSite } from '@/lib/api/types';
import { toCartCatalog } from '@/lib/cart';
import { cn } from '@/lib/cn';
import { formatCop } from '@/lib/format';
import {
  buildOrderRequest,
  buildOrderTotals,
  createEmptyCheckoutForm,
  fetchCatalogViaBff,
  generateIdempotencyKey,
  hasCheckoutErrors,
  mapApiFieldErrorsToCheckout,
  ORDER_BFF_BASE,
  orderPath,
  readOrderResponseError,
  saveOrderToken,
  validateCheckoutForm,
  type CheckoutFieldErrors,
  type CheckoutFormValues,
  type MetodoEntrega,
  type MetodoPago,
} from '@/lib/orders';
import { getGrindLabel } from '@/lib/shop';

type CheckoutFormProps = {
  site: PublicSite;
};

const inputClasses =
  'mt-1.5 w-full rounded-sm border border-arena bg-paper px-3.5 py-2.5 font-body text-sm text-tinta placeholder:text-tinta/40 transition-colors focus:border-oliva focus:outline-none focus:ring-2 focus:ring-oliva/30 disabled:cursor-not-allowed disabled:opacity-60';

const labelClasses =
  'font-label text-[0.66rem] font-semibold uppercase tracking-[0.16em] text-oliva';

const PAYMENT_COPY: Record<MetodoPago, string> = {
  Contraentrega: 'Pagas en efectivo al recibir tu pedido en la dirección indicada.',
  Transferencia: 'Te compartiremos los datos bancarios para que realices la transferencia.',
  CoordinarPorWhatsApp: 'Acordamos el medio de pago y la entrega por WhatsApp.',
};

function FieldError({ id, message }: { id: string; message?: string }) {
  if (!message) {
    return null;
  }
  return (
    <p id={id} role="alert" className="mt-1.5 font-body text-xs leading-relaxed text-cafe">
      {message}
    </p>
  );
}

export function CheckoutForm({ site }: CheckoutFormProps) {
  const router = useRouter();
  const { lines, subtotal, count, hydrated, canCheckout, hayNoDisponibles, clearCart, syncCatalog } =
    useCart();
  const [form, setForm] = useState<CheckoutFormValues>(() => createEmptyCheckoutForm());
  const [errors, setErrors] = useState<CheckoutFieldErrors>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [phase, setPhase] = useState<'idle' | 'refreshing' | 'submitting' | 'done'>('idle');
  const submittingRef = useRef(false);
  const idempotencyKeyRef = useRef('');

  const busy = phase !== 'idle';
  const totals = useMemo(
    () =>
      buildOrderTotals({
        subtotal,
        metodoEntrega: form.metodoEntrega,
        site,
      }),
    [subtotal, form.metodoEntrega, site],
  );

  const setField = <K extends keyof CheckoutFormValues>(key: K, value: CheckoutFormValues[K]) => {
    setForm((current) => ({ ...current, [key]: value }));
    if (errors[key]) {
      setErrors((current) => {
        const next = { ...current };
        delete next[key];
        return next;
      });
    }
    if (formError) {
      setFormError(null);
    }
  };

  const handleDeliveryChange = (metodoEntrega: MetodoEntrega) => {
    if (metodoEntrega === 'Recogida' && !site.habilitarRecogida) {
      return;
    }
    setField('metodoEntrega', metodoEntrega);
  };

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (submittingRef.current || busy) {
      return;
    }
    if (!hydrated) {
      return;
    }

    setNotice(null);
    setFormError(null);

    const validationErrors = validateCheckoutForm(form, {
      habilitarRecogida: site.habilitarRecogida,
    });
    setErrors(validationErrors);
    if (hasCheckoutErrors(validationErrors)) {
      setFormError('Revisa los campos marcados antes de confirmar tu pedido.');
      return;
    }

    if (!canCheckout || lines.length === 0) {
      setFormError(
        hayNoDisponibles
          ? 'Hay artículos no disponibles en tu carrito. Elimínalos antes de confirmar.'
          : 'Tu carrito está vacío o no tiene stock disponible.',
      );
      return;
    }

    submittingRef.current = true;
    let succeeded = false;

    try {
      setPhase('refreshing');
      const freshProducts = await fetchCatalogViaBff();
      const freshValidation = syncCatalog(toCartCatalog(freshProducts));

      if (freshValidation.subtotal !== subtotal) {
        setNotice(
          `Actualizamos el precio de tu selección a ${formatCop(freshValidation.subtotal)} antes de confirmar.`,
        );
      } else if (
        freshValidation.lines.some((line) => line.cantidadAjustada || line.precioActualizado)
      ) {
        setNotice('Actualizamos cantidades o precios según el catálogo vigente.');
      }

      if (!freshValidation.canCheckout) {
        setFormError(
          'Actualizamos disponibilidad y hay productos agotados o sin stock suficiente. Revisa tu carrito antes de continuar.',
        );
        return;
      }

      if (!idempotencyKeyRef.current) {
        idempotencyKeyRef.current = generateIdempotencyKey();
      }

      const search = typeof window !== 'undefined' ? new URLSearchParams(window.location.search) : null;
      const payload = buildOrderRequest(form, freshValidation.linesActualizadas, {
        source: search?.get('utm_source'),
        medium: search?.get('utm_medium'),
        campaign: search?.get('utm_campaign'),
      });

      setPhase('submitting');
      const response = await fetch(ORDER_BFF_BASE, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          Accept: 'application/json',
          'Idempotency-Key': idempotencyKeyRef.current,
        },
        body: JSON.stringify(payload),
        cache: 'no-store',
        credentials: 'omit',
      });

      if (!response.ok) {
        const apiError = await readOrderResponseError(response);
        const mapped = mapApiFieldErrorsToCheckout(apiError.fieldErrors);
        if (Object.keys(mapped.formErrors).length > 0) {
          setErrors((current) => ({ ...current, ...mapped.formErrors }));
        }
        setFormError(
          mapped.generalErrors[0] && apiError.kind === 'validation'
            ? mapped.generalErrors[0]
            : apiError.message,
        );

        if (apiError.kind === 'stock') {
          idempotencyKeyRef.current = '';
          try {
            const refreshed = await fetchCatalogViaBff();
            syncCatalog(toCartCatalog(refreshed));
          } catch {
            // Si el refresco falla, el error de stock sigue siendo válido.
          }
        } else if (apiError.kind === 'validation') {
          idempotencyKeyRef.current = '';
        }
        return;
      }

      const data: unknown = await response.json();
      if (
        !data ||
        typeof data !== 'object' ||
        typeof (data as { codigoPublico?: unknown }).codigoPublico !== 'string'
      ) {
        setFormError(
          'Recibimos una respuesta inesperada del servicio. Revisa tu carrito antes de reintentar.',
        );
        return;
      }

      const result = data as {
        codigoPublico: string;
        tokenConsulta?: string | null;
        tokenConsultaExpiraEn?: string | null;
      };

      if (result.tokenConsulta) {
        saveOrderToken(typeof window !== 'undefined' ? window.sessionStorage : null, result.codigoPublico, {
          token: result.tokenConsulta,
          expiresAt: result.tokenConsultaExpiraEn ?? null,
        });
      }

      idempotencyKeyRef.current = '';
      clearCart();
      succeeded = true;
      setPhase('done');
      router.push(orderPath(result.codigoPublico));
    } catch (error) {
      setFormError(
        error instanceof Error && error.message.includes('catálogo')
          ? 'No pudimos verificar precios y stock en este momento. Tu carrito se conserva; inténtalo de nuevo.'
          : 'No pudimos confirmar tu pedido. Tu carrito se conserva; inténtalo de nuevo en unos segundos.',
      );
    } finally {
      if (!succeeded) {
        submittingRef.current = false;
        setPhase('idle');
      }
    }
  };

  if (!hydrated) {
    return (
      <main id="contenido" className="bg-hueso pb-16 pt-[6.5rem] sm:pb-24 sm:pt-[8rem]">
        <Container>
          <p
            role="status"
            className="border border-dashed border-arena bg-paper/70 p-8 font-body text-sm text-tinta/75"
          >
            Cargando tu selección…
          </p>
        </Container>
      </main>
    );
  }

  if (lines.length === 0) {
    return (
      <main id="contenido" className="bg-hueso pb-16 pt-[6.5rem] sm:pb-24 sm:pt-[8rem]">
        <Container>
          <nav aria-label="Ruta de navegación">
            <ol className="flex flex-wrap items-center gap-x-2 gap-y-1 font-label text-[0.68rem] uppercase tracking-[0.16em] text-[#6A5B4F]">
              <li>
                <Link href="/carrito" className="underline decoration-arena underline-offset-4 hover:text-oliva">
                  Carrito
                </Link>
              </li>
              <li aria-hidden="true">/</li>
              <li aria-current="page" className="text-oliva">
                Checkout
              </li>
            </ol>
          </nav>
          <EmptyState
            className="mt-10"
            title="No hay productos para confirmar"
            description="Agrega un microlote a tu carrito para continuar con el checkout."
            action={
              <ButtonLink href="/tienda" variant="primary">
                Ir a la tienda
              </ButtonLink>
            }
          />
        </Container>
      </main>
    );
  }

  const submitLabel =
    phase === 'refreshing'
      ? 'Actualizando precios y stock…'
      : phase === 'submitting'
        ? 'Confirmando pedido…'
        : phase === 'done'
          ? 'Pedido confirmado, abriendo seguimiento…'
          : 'Confirmar pedido';

  return (
    <main id="contenido" className="bg-hueso pb-16 pt-[6.5rem] sm:pb-24 sm:pt-[8rem]">
      <Container>
        <nav aria-label="Ruta de navegación">
          <ol className="flex flex-wrap items-center gap-x-2 gap-y-1 font-label text-[0.68rem] uppercase tracking-[0.16em] text-[#6A5B4F]">
            <li>
              <Link href="/carrito" className="rounded-sm underline decoration-arena underline-offset-4 hover:text-oliva focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-oliva">
                Carrito
              </Link>
            </li>
            <li aria-hidden="true">/</li>
            <li aria-current="page" className="text-oliva">
              Checkout
            </li>
          </ol>
        </nav>

        <div className="mt-7">
          <Overline>Checkout</Overline>
          <Heading as="h1" size="lg" className="mt-2">
            Confirma tu pedido
          </Heading>
          <Body tone="muted" className="mt-3 max-w-2xl">
            Compra como invitado. Antes de confirmar refrescamos precios y stock con el catálogo
            vigente; el valor final se recalcula en el servidor en pesos colombianos (COP).
          </Body>
        </div>

        <div className="mt-9 grid gap-8 lg:grid-cols-[minmax(0,1fr)_380px] lg:items-start lg:gap-12">
          <form
            id="checkout-form"
            onSubmit={handleSubmit}
            noValidate
            className="space-y-7"
            aria-busy={busy}
          >
            <section aria-labelledby="checkout-contact-title" className="border border-arena/70 bg-paper p-5 sm:p-7">
              <h2 id="checkout-contact-title" className="font-display text-2xl font-semibold text-tinta">
                Datos de contacto
              </h2>
              <p className="mt-1 font-body text-sm text-[#6A5B4F]">
                Los usamos solo para gestionar y coordinar tu pedido.
              </p>

              <div className="mt-5 grid gap-5 sm:grid-cols-2">
                <div className="sm:col-span-2">
                  <label htmlFor="clienteNombre" className={labelClasses}>
                    Nombre completo *
                  </label>
                  <input
                    id="clienteNombre"
                    name="clienteNombre"
                    autoComplete="name"
                    value={form.clienteNombre}
                    onChange={(event) => setField('clienteNombre', event.target.value)}
                    disabled={busy}
                    aria-invalid={Boolean(errors.clienteNombre)}
                    aria-describedby={errors.clienteNombre ? 'clienteNombre-error' : undefined}
                    className={inputClasses}
                    maxLength={150}
                  />
                  <FieldError id="clienteNombre-error" message={errors.clienteNombre} />
                </div>

                <div>
                  <label htmlFor="clienteEmail" className={labelClasses}>
                    Correo electrónico *
                  </label>
                  <input
                    id="clienteEmail"
                    name="clienteEmail"
                    type="email"
                    inputMode="email"
                    autoComplete="email"
                    value={form.clienteEmail}
                    onChange={(event) => setField('clienteEmail', event.target.value)}
                    disabled={busy}
                    aria-invalid={Boolean(errors.clienteEmail)}
                    aria-describedby={errors.clienteEmail ? 'clienteEmail-error' : undefined}
                    className={inputClasses}
                    maxLength={150}
                  />
                  <FieldError id="clienteEmail-error" message={errors.clienteEmail} />
                </div>

                <div>
                  <label htmlFor="clienteTelefono" className={labelClasses}>
                    Teléfono / WhatsApp *
                  </label>
                  <input
                    id="clienteTelefono"
                    name="clienteTelefono"
                    type="tel"
                    inputMode="tel"
                    autoComplete="tel"
                    value={form.clienteTelefono}
                    onChange={(event) => setField('clienteTelefono', event.target.value)}
                    disabled={busy}
                    aria-invalid={Boolean(errors.clienteTelefono)}
                    aria-describedby={errors.clienteTelefono ? 'clienteTelefono-error' : undefined}
                    className={inputClasses}
                    maxLength={30}
                  />
                  <FieldError id="clienteTelefono-error" message={errors.clienteTelefono} />
                </div>

                <div>
                  <label htmlFor="clienteDocumento" className={labelClasses}>
                    Documento (opcional)
                  </label>
                  <input
                    id="clienteDocumento"
                    name="clienteDocumento"
                    value={form.clienteDocumento}
                    onChange={(event) => setField('clienteDocumento', event.target.value)}
                    disabled={busy}
                    aria-invalid={Boolean(errors.clienteDocumento)}
                    aria-describedby={errors.clienteDocumento ? 'clienteDocumento-error' : undefined}
                    className={inputClasses}
                    maxLength={30}
                  />
                  <FieldError id="clienteDocumento-error" message={errors.clienteDocumento} />
                </div>
              </div>
            </section>

            <section aria-labelledby="checkout-delivery-title" className="border border-arena/70 bg-paper p-5 sm:p-7">
              <h2 id="checkout-delivery-title" className="font-display text-2xl font-semibold text-tinta">
                Entrega
              </h2>

              <fieldset className="mt-5">
                <legend className={labelClasses}>Método de entrega</legend>
                <div className="mt-3 grid gap-3 sm:grid-cols-2">
                  {(['Envio', 'Recogida'] as const).map((option) => {
                    const disabled = option === 'Recogida' && !site.habilitarRecogida;
                    const checked = form.metodoEntrega === option;
                    return (
                      <label
                        key={option}
                        className={cn(
                          'flex cursor-pointer gap-3 rounded-sm border p-4 transition-colors focus-within:ring-2 focus-within:ring-oliva focus-within:ring-offset-2 focus-within:ring-offset-paper',
                          checked ? 'border-oliva bg-hueso/70' : 'border-arena bg-paper',
                          disabled && 'cursor-not-allowed opacity-55',
                        )}
                      >
                        <input
                          type="radio"
                          name="metodoEntrega"
                          value={option}
                          checked={checked}
                          disabled={disabled || busy}
                          onChange={() => handleDeliveryChange(option)}
                          className="mt-1 h-4 w-4 accent-[#333C24]"
                        />
                        <span>
                          <span className="block font-body text-sm font-semibold text-tinta">
                            {option === 'Envio' ? 'Envío nacional' : 'Recogida en tostaduría'}
                          </span>
                          <span className="mt-1 block font-body text-xs leading-relaxed text-[#6A5B4F]">
                            {option === 'Envio'
                              ? `Tarifa ${formatCop(site.tarifaEnvio)} · gratis desde ${formatCop(site.umbralEnvioGratis)}`
                              : disabled
                                ? 'No habilitada en este momento.'
                                : 'Sin costo de envío. Te indicaremos la dirección al confirmar.'}
                          </span>
                        </span>
                      </label>
                    );
                  })}
                </div>
                <FieldError id="metodoEntrega-error" message={errors.metodoEntrega} />
              </fieldset>

              {form.metodoEntrega === 'Envio' ? (
                <div className="mt-5 grid gap-5 sm:grid-cols-2">
                  <div className="sm:col-span-2">
                    <label htmlFor="direccionEntrega" className={labelClasses}>
                      Dirección de entrega *
                    </label>
                    <input
                      id="direccionEntrega"
                      name="direccionEntrega"
                      autoComplete="street-address"
                      value={form.direccionEntrega}
                      onChange={(event) => setField('direccionEntrega', event.target.value)}
                      disabled={busy}
                      aria-invalid={Boolean(errors.direccionEntrega)}
                      aria-describedby={errors.direccionEntrega ? 'direccionEntrega-error' : undefined}
                      className={inputClasses}
                      maxLength={250}
                    />
                    <FieldError id="direccionEntrega-error" message={errors.direccionEntrega} />
                  </div>
                  <div>
                    <label htmlFor="ciudad" className={labelClasses}>
                      Ciudad *
                    </label>
                    <input
                      id="ciudad"
                      name="ciudad"
                      autoComplete="address-level2"
                      value={form.ciudad}
                      onChange={(event) => setField('ciudad', event.target.value)}
                      disabled={busy}
                      aria-invalid={Boolean(errors.ciudad)}
                      aria-describedby={errors.ciudad ? 'ciudad-error' : undefined}
                      className={inputClasses}
                      maxLength={100}
                    />
                    <FieldError id="ciudad-error" message={errors.ciudad} />
                  </div>
                  <div>
                    <label htmlFor="departamento" className={labelClasses}>
                      Departamento *
                    </label>
                    <input
                      id="departamento"
                      name="departamento"
                      autoComplete="address-level1"
                      value={form.departamento}
                      onChange={(event) => setField('departamento', event.target.value)}
                      disabled={busy}
                      aria-invalid={Boolean(errors.departamento)}
                      aria-describedby={errors.departamento ? 'departamento-error' : undefined}
                      className={inputClasses}
                      maxLength={100}
                    />
                    <FieldError id="departamento-error" message={errors.departamento} />
                  </div>
                  <div>
                    <label htmlFor="codigoPostal" className={labelClasses}>
                      Código postal (opcional)
                    </label>
                    <input
                      id="codigoPostal"
                      name="codigoPostal"
                      autoComplete="postal-code"
                      value={form.codigoPostal}
                      onChange={(event) => setField('codigoPostal', event.target.value)}
                      disabled={busy}
                      aria-invalid={Boolean(errors.codigoPostal)}
                      aria-describedby={errors.codigoPostal ? 'codigoPostal-error' : undefined}
                      className={inputClasses}
                      maxLength={20}
                    />
                    <FieldError id="codigoPostal-error" message={errors.codigoPostal} />
                  </div>
                </div>
              ) : null}
            </section>

            <section aria-labelledby="checkout-payment-title" className="border border-arena/70 bg-paper p-5 sm:p-7">
              <h2 id="checkout-payment-title" className="font-display text-2xl font-semibold text-tinta">
                Pago
              </h2>
              <p className="mt-1 font-body text-sm text-[#6A5B4F]">
                Este pedido no pasa por pasarela: queda pendiente de pago y lo confirmamos contigo.
              </p>

              <fieldset className="mt-5">
                <legend className={labelClasses}>Método de pago</legend>
                <div className="mt-3 space-y-3">
                  {(['Contraentrega', 'Transferencia', 'CoordinarPorWhatsApp'] as const).map(
                    (option) => {
                      const checked = form.metodoPago === option;
                      return (
                        <label
                          key={option}
                          className={cn(
                            'flex cursor-pointer gap-3 rounded-sm border p-4 transition-colors focus-within:ring-2 focus-within:ring-oliva focus-within:ring-offset-2 focus-within:ring-offset-paper',
                            checked ? 'border-oliva bg-hueso/70' : 'border-arena bg-paper',
                          )}
                        >
                          <input
                            type="radio"
                            name="metodoPago"
                            value={option}
                            checked={checked}
                            disabled={busy}
                            onChange={() => setField('metodoPago', option)}
                            className="mt-1 h-4 w-4 accent-[#333C24]"
                          />
                          <span>
                            <span className="block font-body text-sm font-semibold text-tinta">
                              {option === 'Contraentrega'
                                ? 'Contraentrega'
                                : option === 'Transferencia'
                                  ? 'Transferencia bancaria'
                                  : 'Coordinar por WhatsApp'}
                            </span>
                            <span className="mt-1 block font-body text-xs leading-relaxed text-[#6A5B4F]">
                              {PAYMENT_COPY[option]}
                            </span>
                          </span>
                        </label>
                      );
                    },
                  )}
                </div>
                <FieldError id="metodoPago-error" message={errors.metodoPago} />
              </fieldset>

              <div className="mt-5">
                <label htmlFor="notas" className={labelClasses}>
                  Notas para la entrega (opcional)
                </label>
                <textarea
                  id="notas"
                  name="notas"
                  rows={3}
                  value={form.notas}
                  onChange={(event) => setField('notas', event.target.value)}
                  disabled={busy}
                  aria-invalid={Boolean(errors.notas)}
                  aria-describedby={errors.notas ? 'notas-error' : undefined}
                  className={inputClasses}
                  maxLength={500}
                />
                <FieldError id="notas-error" message={errors.notas} />
              </div>
            </section>

            <section aria-labelledby="checkout-consent-title" className="border border-arena/70 bg-paper p-5 sm:p-7">
              <h2 id="checkout-consent-title" className="font-display text-xl font-semibold text-tinta">
                Autorización de datos
              </h2>
              <label className="mt-4 flex cursor-pointer gap-3">
                <input
                  id="aceptaHabeasData"
                  name="aceptaHabeasData"
                  type="checkbox"
                  checked={form.aceptaHabeasData}
                  disabled={busy}
                  onChange={(event) => setField('aceptaHabeasData', event.target.checked)}
                  aria-invalid={Boolean(errors.aceptaHabeasData)}
                  aria-describedby={errors.aceptaHabeasData ? 'aceptaHabeasData-error' : undefined}
                  className="mt-1 h-4 w-4 shrink-0 accent-[#333C24]"
                />
                <span className="font-body text-sm leading-relaxed text-tinta">
                  Acepto la{' '}
                  <Link
                    href="/legal/privacidad"
                    target="_blank"
                    className="font-semibold text-oliva underline decoration-arena decoration-2 underline-offset-4 hover:text-tinta"
                  >
                    política de Habeas Data y privacidad
                  </Link>{' '}
                  y autorizo el tratamiento de mis datos para gestionar este pedido (Ley 1581 de 2012). *
                </span>
              </label>
              <FieldError id="aceptaHabeasData-error" message={errors.aceptaHabeasData} />

              <div className="absolute left-[-9999px] h-px w-px overflow-hidden" aria-hidden="true">
                <label htmlFor="honeypot">No completar este campo</label>
                <input
                  id="honeypot"
                  name="honeypot"
                  type="text"
                  tabIndex={-1}
                  autoComplete="off"
                  value={form.honeypot}
                  onChange={(event) => setField('honeypot', event.target.value)}
                />
              </div>
            </section>

            {formError ? (
              <div
                role="alert"
                className="border border-cafe/40 bg-[#F7EDE4] p-4 font-body text-sm leading-relaxed text-cafe"
              >
                {formError}
                {hayNoDisponibles ? (
                  <>
                    {' '}
                    <Link href="/carrito" className="font-semibold underline underline-offset-4">
                      Revisar carrito
                    </Link>
                  </>
                ) : null}
              </div>
            ) : null}
          </form>

          <aside aria-labelledby="checkout-summary-title" className="lg:sticky lg:top-[6.5rem]">
            <Card className="p-5 sm:p-6">
              <div className="flex items-baseline justify-between gap-3">
                <h2 id="checkout-summary-title" className="font-display text-xl font-semibold text-tinta">
                  Resumen
                </h2>
                <span className="font-label text-[0.64rem] uppercase tracking-[0.16em] text-[#6A5B4F]">
                  {count} {count === 1 ? 'unidad' : 'unidades'}
                </span>
              </div>

              <ul className="mt-4 divide-y divide-arena/70 border-y border-arena/70">
                {lines.map((line) => (
                  <li key={line.productoPublicoVarianteId} className="flex justify-between gap-3 py-3">
                    <div className="min-w-0">
                      <p className="truncate font-body text-sm font-semibold text-tinta">{line.nombre}</p>
                      <p className="mt-0.5 font-label text-[0.6rem] uppercase tracking-[0.12em] text-oliva">
                        {line.presentacionGramos} g · {getGrindLabel(line.molienda)} · x{line.cantidad}
                      </p>
                      {!line.disponible ? (
                        <p className="mt-1 font-body text-xs text-cafe">{line.motivo ?? 'No disponible'}</p>
                      ) : null}
                    </div>
                    <p className="shrink-0 font-body text-sm font-semibold text-tinta">
                      {line.disponible ? formatCop(line.subtotal) : '—'}
                    </p>
                  </li>
                ))}
              </ul>

              <dl className="mt-4 space-y-2 font-body text-sm">
                <div className="flex items-baseline justify-between gap-4">
                  <dt className="text-[#6A5B4F]">Subtotal</dt>
                  <dd className="text-tinta">{formatCop(totals.subtotal)}</dd>
                </div>
                <div className="flex items-baseline justify-between gap-4">
                  <dt className="text-[#6A5B4F]">
                    Envío {form.metodoEntrega === 'Recogida' ? '(recogida)' : ''}
                  </dt>
                  <dd className="text-tinta">
                    {form.metodoEntrega === 'Recogida'
                      ? 'Sin costo'
                      : totals.envio === 0
                        ? 'Gratis'
                        : formatCop(totals.envio)}
                  </dd>
                </div>
                <div className="flex items-baseline justify-between gap-4 border-t border-arena/70 pt-3">
                  <dt className="font-semibold text-tinta">Total estimado</dt>
                  <dd className="font-display text-2xl font-semibold text-tinta">
                    {formatCop(totals.total)}
                  </dd>
                </div>
              </dl>

              <p className="mt-3 font-body text-xs leading-relaxed text-[#6A5B4F]">
                El servidor recalcula precios, envío y stock al crear el pedido. Si algo cambia, te
                lo mostraremos antes o durante la confirmación.
              </p>

              {notice ? (
                <p
                  role="status"
                  aria-live="polite"
                  className="mt-4 border border-arena bg-hueso/70 p-3 font-body text-xs leading-relaxed text-cafe"
                >
                  {notice}
                </p>
              ) : null}

              {hayNoDisponibles ? (
                <p
                  role="status"
                  className="mt-4 border border-arena bg-hueso/70 p-3 font-body text-xs leading-relaxed text-cafe"
                >
                  Hay artículos no disponibles.{' '}
                  <Link href="/carrito" className="font-semibold underline underline-offset-4">
                    Revísalos en tu carrito
                  </Link>{' '}
                  antes de confirmar.
                </p>
              ) : null}

              <Button
                type="submit"
                form="checkout-form"
                variant="primary"
                className="mt-5 w-full"
                disabled={busy || !canCheckout}
                aria-disabled={busy || !canCheckout}
                withArrow
              >
                {submitLabel}
              </Button>

              <ButtonLink href="/carrito" variant="ghost" className="mt-2 w-full" withArrow={false}>
                Volver al carrito
              </ButtonLink>
            </Card>
          </aside>
        </div>
      </Container>
    </main>
  );
}
