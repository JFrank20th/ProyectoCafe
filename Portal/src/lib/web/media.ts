import type { MediaVariantDto } from '@/lib/web/types';

export type MediaImageGroup = {
  key: string;
  hash: string;
  variants: MediaVariantDto[];
  primary: MediaVariantDto;
  alt: string;
  credito: string;
  ancho: number;
  alto: number;
};

export function mediaGroupKeyFromBlobName(blobName: string): string {
  const withoutExtension = blobName.replace(/\.[^.]+$/, '');
  const dash = withoutExtension.lastIndexOf('-');
  return dash > 0 ? withoutExtension.slice(0, dash) : withoutExtension;
}

function pickPrimaryVariant(variants: readonly MediaVariantDto[]): MediaVariantDto {
  const sorted = [...variants].sort((left, right) => {
    const formatRank = (mime: string) => {
      const lower = mime.toLowerCase();
      if (lower.includes('webp')) return 0;
      if (lower.includes('avif')) return 1;
      return 2;
    };
    const widthRank = (width: number) => {
      const order = [960, 480, 1600, 2400];
      const index = order.indexOf(width);
      return index === -1 ? order.length : index;
    };
    const formatDiff = formatRank(left.mime) - formatRank(right.mime);
    if (formatDiff !== 0) return formatDiff;
    const widthDiff = widthRank(left.ancho) - widthRank(right.ancho);
    if (widthDiff !== 0) return widthDiff;
    return left.ancho - right.ancho;
  });
  return sorted[0];
}

export function filterMediaForContext(
  media: readonly MediaVariantDto[],
  context: 'products' | 'stories',
  slug: string,
): MediaVariantDto[] {
  const normalizedSlug = (slug ?? '').trim().toLowerCase();
  if (!normalizedSlug) return [];
  const prefix = `${context}/${normalizedSlug}/`;
  return media.filter((item) => item.blobName.startsWith(prefix));
}

export function groupMediaByImage(media: readonly MediaVariantDto[]): MediaImageGroup[] {
  const grouped = new Map<string, MediaVariantDto[]>();

  for (const item of media) {
    if (!item.blobName || item.blobName.startsWith('og/')) continue;
    const key = mediaGroupKeyFromBlobName(item.blobName);
    const list = grouped.get(key) ?? [];
    list.push(item);
    grouped.set(key, list);
  }

  const groups: MediaImageGroup[] = [];
  for (const [key, variants] of grouped.entries()) {
    const primary = pickPrimaryVariant(variants);
    const alt = variants.find((item) => item.alt)?.alt ?? primary.alt ?? '';
    const credito = variants.find((item) => item.credito)?.credito ?? primary.credito ?? '';
    const basename = key.split('/').pop() ?? key;
    groups.push({
      key,
      hash: basename,
      variants,
      primary,
      alt,
      credito,
      ancho: primary.ancho,
      alto: primary.alto,
    });
  }

  return groups.sort((left, right) => left.primary.recursoMultimediaId - right.primary.recursoMultimediaId);
}

export function sortMediaGroups(
  groups: readonly MediaImageGroup[],
  order: readonly string[],
): MediaImageGroup[] {
  if (order.length === 0) return [...groups];
  const rank = new Map(order.map((key, index) => [key, index]));
  return [...groups].sort((left, right) => {
    const leftRank = rank.get(left.key);
    const rightRank = rank.get(right.key);
    if (leftRank == null && rightRank == null) {
      return left.primary.recursoMultimediaId - right.primary.recursoMultimediaId;
    }
    if (leftRank == null) return 1;
    if (rightRank == null) return -1;
    return leftRank - rightRank;
  });
}

export function findMediaGroupByResourceId(
  groups: readonly MediaImageGroup[],
  recursoId: number | null | undefined,
): MediaImageGroup | null {
  if (recursoId == null) return null;
  return (
    groups.find((group) =>
      group.variants.some((variant) => variant.recursoMultimediaId === recursoId),
    ) ?? null
  );
}

export function findMediaUrlById(
  media: readonly MediaVariantDto[],
  recursoId: number | null | undefined,
): string | null {
  if (recursoId == null) return null;
  const exact = media.find((item) => item.recursoMultimediaId === recursoId);
  if (exact) return exact.url;
  const group = findMediaGroupByResourceId(groupMediaByImage(media), recursoId);
  return group?.primary.url ?? null;
}

export type MediaMetaOverride = {
  alt?: string;
  credito?: string;
};

export function applyMediaMetaOverrides(
  groups: readonly MediaImageGroup[],
  overrides: Readonly<Record<string, MediaMetaOverride>>,
): MediaImageGroup[] {
  return groups.map((group) => {
    const override = overrides[group.key];
    if (!override) return group;
    return {
      ...group,
      alt: override.alt ?? group.alt,
      credito: override.credito ?? group.credito,
    };
  });
}
