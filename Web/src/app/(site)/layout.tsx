import type { ReactNode } from 'react';

import { CartDrawer } from '@/components/cart/CartDrawer';
import { CartProvider } from '@/components/cart/CartProvider';
import { PageTransition } from '@/components/motion/PageTransition';
import { SmoothScroll } from '@/components/motion/SmoothScroll';
import { Footer } from '@/components/ui/Footer';
import { Header } from '@/components/ui/Header';
import { getAllProducts, getSite } from '@/lib/api/client';
import { toCartCatalog } from '@/lib/cart';
import { getRuntimeConfig } from '@/lib/runtime-config';

export const revalidate = 120;

export default async function PublicSiteLayout({ children }: { children: ReactNode }) {
  const [site, products] = await Promise.all([getSite(), getAllProducts(200)]);
  const { APP_NAME } = getRuntimeConfig();
  const cartCatalog = toCartCatalog(products);

  return (
    <CartProvider products={cartCatalog}>
      <SmoothScroll />
      <div className="flex min-h-screen flex-col bg-hueso">
        <Header />
        <div className="flex-1">
          <PageTransition>{children}</PageTransition>
        </div>
        <Footer site={site} appName={APP_NAME} />
      </div>
      <CartDrawer />
    </CartProvider>
  );
}
