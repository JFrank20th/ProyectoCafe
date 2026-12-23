'use client';

import { usePathname } from 'next/navigation';
import { useEffect, useRef } from 'react';

/**
 * Scroll suave con Lenis solo en desktop, con puntero fino, sin tactil y con
 * `prefers-reduced-motion: no-preference`.
 *
 * La libreria se carga dinamicamente para no penalizar el bundle inicial en
 * movil ni en equipos con movimiento reducido.
 */
export function SmoothScroll() {
  const pathname = usePathname();
  const lenisRef = useRef<{ scrollTo: (target: number, options?: { immediate?: boolean }) => void; destroy: () => void } | null>(null);

  useEffect(() => {
    if (typeof window === 'undefined') {
      return;
    }

    const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
    const finePointer = window.matchMedia('(hover: hover) and (pointer: fine)');
    const desktop = window.matchMedia('(min-width: 1024px)');
    let cancelled = false;

    const shouldEnable = () =>
      !reducedMotion.matches &&
      finePointer.matches &&
      desktop.matches &&
      navigator.maxTouchPoints === 0;

    const teardown = () => {
      lenisRef.current?.destroy();
      lenisRef.current = null;
      document.documentElement.classList.remove('lenis', 'lenis-smooth');
    };

    const setup = async () => {
      teardown();
      if (cancelled || !shouldEnable()) {
        return;
      }

      try {
        const { default: Lenis } = await import('lenis');
        if (cancelled || !shouldEnable()) {
          return;
        }
        const instance = new Lenis({
          autoRaf: true,
          lerp: 0.11,
          smoothWheel: true,
          syncTouch: false,
          wheelMultiplier: 0.9,
          anchors: true,
          respectReducedMotion: true,
        });
        lenisRef.current = instance;
      } catch {
        // Si el chunk de Lenis no carga, la pagina conserva el scroll nativo.
      }
    };

    void setup();

    const handlePreferenceChange = () => {
      void setup();
    };

    reducedMotion.addEventListener('change', handlePreferenceChange);
    finePointer.addEventListener('change', handlePreferenceChange);
    desktop.addEventListener('change', handlePreferenceChange);

    return () => {
      cancelled = true;
      reducedMotion.removeEventListener('change', handlePreferenceChange);
      finePointer.removeEventListener('change', handlePreferenceChange);
      desktop.removeEventListener('change', handlePreferenceChange);
      teardown();
    };
  }, []);

  useEffect(() => {
    lenisRef.current?.scrollTo(0, { immediate: true });
  }, [pathname]);

  return null;
}
