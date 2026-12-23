import Image from 'next/image';

import { Container } from '@/components/ui/Container';
import { Overline } from '@/components/ui/typography';

type PageHeroProps = {
  overline: string;
  title: string;
  lead?: string;
  imageSrc?: string;
  imageAlt?: string;
};

export function PageHero({ overline, title, lead, imageSrc, imageAlt }: PageHeroProps) {
  return (
    <section className="relative isolate overflow-hidden bg-tinta pb-16 pt-[7.5rem] text-paper sm:pb-20 sm:pt-[9.5rem]">
      {imageSrc ? (
        <>
          <Image
            src={imageSrc}
            alt={imageAlt ?? ''}
            fill
            priority
            unoptimized
            sizes="100vw"
            className="-z-20 object-cover"
          />
          <div
            aria-hidden="true"
            className="absolute inset-0 -z-10 bg-gradient-to-r from-tinta/90 via-tinta/65 to-tinta/35"
          />
        </>
      ) : (
        <div
          aria-hidden="true"
          className="absolute inset-0 -z-10 bg-gradient-to-br from-[#333C24] via-[#2E3111] to-[#533C2F]"
        />
      )}
      <Container className="relative">
        <Overline tone="light">{overline}</Overline>
        <h1 className="mt-4 max-w-4xl font-display text-4xl font-semibold leading-[1.06] tracking-[-0.015em] text-paper sm:text-5xl lg:text-6xl">
          {title}
        </h1>
        {lead ? (
          <p className="mt-5 max-w-[58ch] font-body text-base leading-[1.75] text-crema sm:text-lg">
            {lead}
          </p>
        ) : null}
      </Container>
    </section>
  );
}
