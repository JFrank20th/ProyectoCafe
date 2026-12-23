'use client';

import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from 'react';

import {
  addCartItem,
  CART_STORAGE_KEY,
  clearCartItems,
  loadCartFromStorage,
  parseCartLines,
  removeCartItem,
  saveCartToStorage,
  updateCartItemQuantity,
  validateCart,
  type AddToCartResult,
  type CartCatalogProduct,
  type CartLine,
  type CartLineView,
  type CartValidation,
} from '@/lib/cart';
import { CART_ADD_EVENT, type CartAddDetail } from '@/lib/cart-bridge';

type CartContextValue = {
  lines: CartLineView[];
  count: number;
  subtotal: number;
  hayNoDisponibles: boolean;
  canCheckout: boolean;
  hydrated: boolean;
  isOpen: boolean;
  notice: string | null;
  addItem: (detail: CartAddDetail) => AddToCartResult;
  updateQuantity: (productoPublicoVarianteId: number, cantidad: number) => void;
  removeItem: (productoPublicoVarianteId: number) => void;
  clearCart: () => void;
  /** Reemplaza el catálogo por uno recién consultado y revalida el carrito. */
  syncCatalog: (products: CartCatalogProduct[]) => CartValidation;
  openCart: () => void;
  closeCart: () => void;
};

const CartContext = createContext<CartContextValue | null>(null);

function getBrowserStorage(): Storage | null {
  if (typeof window === 'undefined') {
    return null;
  }
  try {
    return window.localStorage;
  } catch {
    return null;
  }
}

export function useCart(): CartContextValue {
  const context = useContext(CartContext);
  if (!context) {
    throw new Error('useCart debe usarse dentro de CartProvider.');
  }
  return context;
}

type CartProviderProps = {
  products: CartCatalogProduct[];
  children: ReactNode;
};

export function CartProvider({ products, children }: CartProviderProps) {
  const [lines, setLines] = useState<CartLine[]>([]);
  const [hydrated, setHydrated] = useState(false);
  const [isOpen, setIsOpen] = useState(false);
  const [notice, setNotice] = useState<string | null>(null);
  const linesRef = useRef<CartLine[]>([]);
  const catalogRef = useRef(products);
  const [catalog, setCatalog] = useState<CartCatalogProduct[]>(products);

  useEffect(() => {
    catalogRef.current = products;
    setCatalog(products);
  }, [products]);

  const commitLines = useCallback((next: CartLine[]) => {
    linesRef.current = next;
    setLines(next);
  }, []);

  // Hidratación única desde localStorage: el primer render SSR siempre parte vacío.
  useEffect(() => {
    const stored = loadCartFromStorage(getBrowserStorage());
    linesRef.current = stored;
    setLines(stored);
    setHydrated(true);
  }, []);

  // Persistencia después de hidratar para no pisar el carrito guardado con [].
  useEffect(() => {
    if (!hydrated) {
      return;
    }
    saveCartToStorage(getBrowserStorage(), lines);
  }, [hydrated, lines]);

  // Sincroniza cambios hechos desde otra pestaña.
  useEffect(() => {
    if (!hydrated) {
      return;
    }

    const handleStorage = (event: StorageEvent) => {
      if (event.key !== CART_STORAGE_KEY) {
        return;
      }
      const next = parseCartLines(event.newValue);
      linesRef.current = next;
      setLines(next);
    };

    window.addEventListener('storage', handleStorage);
    return () => window.removeEventListener('storage', handleStorage);
  }, [hydrated]);

  const addItem = useCallback(
    (detail: CartAddDetail): AddToCartResult => {
      const result = addCartItem(linesRef.current, detail, catalogRef.current);
      if (result.ok) {
        commitLines(result.lines);
        setNotice(result.message);
        setIsOpen(true);
      } else {
        setNotice(result.message);
      }
      return result;
    },
    [commitLines],
  );

  // Puente desacoplado del Prompt 10: cualquier vista puede emitir CART_ADD_EVENT.
  useEffect(() => {
    const handleAddEvent = (event: Event) => {
      const detail = (event as CustomEvent<CartAddDetail>).detail;
      if (!detail) {
        return;
      }
      addItem(detail);
    };

    window.addEventListener(CART_ADD_EVENT, handleAddEvent as EventListener);
    return () => window.removeEventListener(CART_ADD_EVENT, handleAddEvent as EventListener);
  }, [addItem]);

  const validation = useMemo(() => validateCart(lines, catalog), [lines, catalog]);

  // Normaliza precio/stock/cantidades contra el catálogo público vigente.
  useEffect(() => {
    if (!hydrated || !validation.needsSync) {
      return;
    }
    commitLines(validation.linesActualizadas);
  }, [hydrated, validation, commitLines]);

  const updateQuantity = useCallback(
    (productoPublicoVarianteId: number, cantidad: number) => {
      const current = linesRef.current;
      const next = updateCartItemQuantity(current, productoPublicoVarianteId, cantidad);
      const unchanged =
        next.length === current.length && next.every((line, index) => line === current[index]);
      if (!unchanged) {
        commitLines(next);
      }
    },
    [commitLines],
  );

  const removeItem = useCallback(
    (productoPublicoVarianteId: number) => {
      const current = linesRef.current;
      const next = removeCartItem(current, productoPublicoVarianteId);
      if (next.length !== current.length) {
        commitLines(next);
      }
    },
    [commitLines],
  );

  const clearCart = useCallback(() => {
    commitLines(clearCartItems());
  }, [commitLines]);

  const syncCatalog = useCallback(
    (nextProducts: CartCatalogProduct[]): CartValidation => {
      const nextValidation = validateCart(linesRef.current, nextProducts);
      catalogRef.current = nextProducts;
      setCatalog(nextProducts);
      if (nextValidation.needsSync) {
        commitLines(nextValidation.linesActualizadas);
      }
      return nextValidation;
    },
    [commitLines],
  );

  const openCart = useCallback(() => {
    setNotice(null);
    setIsOpen(true);
  }, []);

  const closeCart = useCallback(() => {
    setIsOpen(false);
    setNotice(null);
  }, []);

  const value = useMemo<CartContextValue>(
    () => ({
      lines: validation.lines,
      count: validation.cantidadTotal,
      subtotal: validation.subtotal,
      hayNoDisponibles: validation.hayNoDisponibles,
      canCheckout: validation.canCheckout,
      hydrated,
      isOpen,
      notice,
      addItem,
      updateQuantity,
      removeItem,
      clearCart,
      syncCatalog,
      openCart,
      closeCart,
    }),
    [
      validation,
      hydrated,
      isOpen,
      notice,
      addItem,
      updateQuantity,
      removeItem,
      clearCart,
      syncCatalog,
      openCart,
      closeCart,
    ],
  );

  return <CartContext.Provider value={value}>{children}</CartContext.Provider>;
}
