'use client';

import { motion, useReducedMotion } from 'motion/react';
import { usePathname } from 'next/navigation';
import { useEffect, useRef, type ReactNode } from 'react';

/**
 * Transicion suave entre rutas del App Router.
 *
 * Solo se anima en navegaciones del cliente (no en la carga inicial ni sobre el
 * fold) y se desactiva con `prefers-reduced-motion: reduce`.
 */
export function PageTransition({ children }: { children: ReactNode }) {
  const pathname = usePathname();
  const reduceMotion = useReducedMotion();
  const initialRenderRef = useRef(true);

  useEffect(() => {
    initialRenderRef.current = false;
  }, [pathname]);

  if (reduceMotion) {
    return <>{children}</>;
  }

  const animateEnter = !initialRenderRef.current;

  return (
    <motion.div
      key={pathname}
      initial={animateEnter ? { opacity: 0, y: 6 } : false}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.28, ease: [0.22, 1, 0.36, 1] }}
    >
      {children}
    </motion.div>
  );
}
