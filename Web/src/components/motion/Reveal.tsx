'use client';

import { motion, useReducedMotion } from 'motion/react';
import type { ReactNode } from 'react';

import { cn } from '@/lib/cn';

type RevealProps = {
  children: ReactNode;
  className?: string;
  /** Retraso escalonado en segundos (listas y grids). */
  delay?: number;
  /** Desplazamiento inicial en px; solo se anima transform/opacity. */
  offset?: number;
};

/**
 * Reveal editorial suave al entrar en viewport.
 *
 * - Solo anima opacity y transform.
 * - Con `prefers-reduced-motion: reduce` renderiza el contenido sin animacion.
 * - El contenido se renderiza en el HTML (SEO) y hay fallback <noscript> en el
 *   layout raiz para que nunca quede oculto si JavaScript no carga.
 */
export function Reveal({ children, className, delay = 0, offset = 18 }: RevealProps) {
  const reduceMotion = useReducedMotion();

  if (reduceMotion) {
    return <div className={className}>{children}</div>;
  }

  return (
    <motion.div
      data-reveal=""
      className={cn(className)}
      initial={{ opacity: 0, y: offset }}
      whileInView={{ opacity: 1, y: 0 }}
      viewport={{ once: true, amount: 0.12, margin: '0px 0px -8% 0px' }}
      transition={{ duration: 0.55, ease: [0.22, 1, 0.36, 1], delay }}
    >
      {children}
    </motion.div>
  );
}
