import Image from 'next/image';
import Link from 'next/link';

import { Badge } from '@/components/ui/Badge';
import { Card } from '@/components/ui/Card';
import type { PublicProduct } from '@/lib/api/types';
import { formatCop } from '@/lib/format';
import { formatAltitude, getProductGallery, getProductPrice } from '@/lib/shop';

type ProductCardProps = {
  product: PublicProduct;
  priority?: boolean;
};

export function ProductCard({ product, priority = false }: ProductCardProps) {
  const price = getProductPrice(product);
  const origin = [product.finca, product.region].filter(Boolean).join(' · ');
  const altitude = formatAltitude(product.alturaMsnm);
  const cover = getProductGallery(product)[0];
  const hasStock = (product.variantes ?? []).some(
    (variant) => variant.activo && variant.stockPublico > 0,
  );

  return (
    <Card interactive className="group flex h-full flex-col overflow-hidden">
      <Link
        href={`/tienda/${product.slug}`}
        className="flex h-full flex-col rounded-sm focus-visible:outline-none"
      >
        <div className="relative aspect-[4/5] w-full overflow-hidden bg-cafe">
          <Image
            src={cover.src}
            alt={cover.alt}
            fill
            priority={priority}
            unoptimized
            sizes="(min-width: 1024px) 33vw, (min-width: 640px) 50vw, 100vw"
            className="object-cover transition-transform duration-500 group-hover:scale-[1.03]"
          />
          <div
            aria-hidden="true"
            className="absolute inset-0 bg-gradient-to-t from-tinta/45 via-transparent to-transparent"
          />
          <div className="absolute left-4 top-4 z-20 flex flex-wrap gap-2">
            <Badge tone="light">{product.proceso}</Badge>
            {!hasStock ? <Badge tone="light">Agotado</Badge> : null}
          </div>
        </div>

        <div className="flex flex-1 flex-col p-5 sm:p-6">
          {origin ? (
            <p className="font-label text-[0.66rem] uppercase tracking-[0.18em] text-oliva">
              {origin}
            </p>
          ) : null}
          <h3 className="mt-2 font-display text-2xl font-semibold leading-tight text-tinta group-hover:text-cafe">
            {product.nombre}
          </h3>
          {product.tituloEditorial ? (
            <p className="mt-1 font-display text-base italic text-cafe/85">
              {product.tituloEditorial}
            </p>
          ) : null}
          {product.notasCata ? (
            <p className="mt-4 line-clamp-2 font-body text-sm leading-relaxed text-tinta/75">
              {product.notasCata}
            </p>
          ) : product.resumen ? (
            <p className="mt-4 line-clamp-2 font-body text-sm leading-relaxed text-tinta/75">
              {product.resumen}
            </p>
          ) : null}

          <p className="mt-4 font-label text-[0.64rem] uppercase tracking-[0.16em] text-[#6A5B4F]">
            <span>{product.proceso}</span>
            {altitude ? (
              <>
                <span aria-hidden="true"> · </span>
                <span>{altitude}</span>
              </>
            ) : null}
          </p>

          <div className="mt-auto flex items-end justify-between gap-4 pt-6">
            <div>
              <p className="font-label text-[0.62rem] uppercase tracking-[0.18em] text-[#6A5B4F]">
                Desde
              </p>
              <p className="mt-0.5 font-body text-base font-semibold text-tinta">
                {formatCop(price)}
              </p>
            </div>
            <span className="inline-flex items-center gap-1.5 font-label text-[0.68rem] font-semibold uppercase tracking-[0.16em] text-oliva underline decoration-arena decoration-2 underline-offset-4 group-hover:text-tinta">
              Ver ficha
            </span>
          </div>
        </div>
      </Link>
    </Card>
  );
}
