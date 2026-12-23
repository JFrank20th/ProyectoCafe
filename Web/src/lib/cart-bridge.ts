import type { MoliendaPublica } from './api/types';

/**
 * Puente mínimo entre la ficha de producto y el carrito global (Prompt 11).
 *
 * La ficha emite un evento de dominio en `window` con la variante seleccionada.
 * El estado global del carrito escuchará `CART_ADD_EVENT` para añadir la línea,
 * sin acoplar todavía la ficha a un store concreto.
 */
export const CART_ADD_EVENT = 'grieta:cart:add';

export type CartAddDetail = {
  productoPublicoId: number;
  slug: string;
  nombre: string;
  productoPublicoVarianteId: number;
  presentacionGramos: number;
  molienda: MoliendaPublica;
  precio: number;
  stockPublico: number;
  cantidad: number;
  proceso?: string;
};

export function emitCartAdd(detail: CartAddDetail): boolean {
  if (typeof window === 'undefined') {
    return false;
  }

  return window.dispatchEvent(new CustomEvent<CartAddDetail>(CART_ADD_EVENT, { detail }));
}
