'use client';

import { useParams } from 'next/navigation';

import { ProductForm } from '@/components/web/product-form';

export default function WebProductoEditarPage() {
  const params = useParams<{ id: string }>();
  return <ProductForm productId={Number(params.id)} />;
}
