'use client';

import { motion, useReducedMotion, useScroll, useTransform } from 'motion/react';
import { useEffect, useRef, useState, type ReactNode } from 'react';

import { cn } from '@/lib/cn';

type ParallaxProps = {
  children: ReactNode;
  className?: string;
  /** Desplazamiento total en porcentaje (mitad arriba, mitad abajo). */
  strength?: number;
};

/**
 * Parallax leve basado en scroll. Solo usa transform y se desactiva en tactil,
 * pantallas pequenas y con `prefers-reduced-motion: reduce`.
 */
export function Parallax({ children, className, strength = 4 }: ParallaxProps) {
  const containerRef = useRef<HTMLDivElement>(null);
  const reduceMotion = useReducedMotion();
  const [enabled, setEnabled] = useState(false);

  useEffect(() => {
    const query = window.matchMedia(
      '(min-width: 768px) and (hover: hover) and (pointer: fine) and (prefers-reduced-motion: no-preference)',
    );
    const update = () => setEnabled(query.matches && !reduceMotion);
    update();
    query.addEventListener('change', update);
    return () => query.removeEventListener('change', update);
  }, [reduceMotion]);

  const { scrollYProgress } = useScroll({
    target: containerRef,
    offset: ['start end', 'end start'],
  });
  const y = useTransform(scrollYProgress, [0, 1], [`${-strength}%`, `${strength}%`]);

  return (
    <div ref={containerRef} className={cn('overflow-hidden', className)}>
      {enabled ? (
        <motion.div style={{ y }} className="relative h-full w-full will-change-transform">
          {children}
        </motion.div>
      ) : (
        children
      )}
    </div>
  );
}
