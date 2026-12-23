import type { ReactNode } from 'react';

import { Reveal } from '@/components/motion/Reveal';
import { Container } from '@/components/ui/Container';
import { EditorialImage } from '@/components/ui/EditorialImage';
import { SectionHeading } from '@/components/ui/SectionHeading';
import { cn } from '@/lib/cn';

type SplitFeatureProps = {
  id?: string;
  overline: string;
  title: string;
  children: ReactNode;
  imageSrc: string;
  imageAlt: string;
  caption?: string;
  credit?: string;
  reverse?: boolean;
  tone?: 'default' | 'paper' | 'cafe';
  imageAspect?: string;
};

export function SplitFeature({
  id,
  overline,
  title,
  children,
  imageSrc,
  imageAlt,
  caption,
  credit,
  reverse = false,
  tone = 'default',
  imageAspect = 'aspect-[4/3]',
}: SplitFeatureProps) {
  const dark = tone === 'cafe';

  return (
    <section
      id={id}
      aria-labelledby={id ? `${id}-titulo` : undefined}
      className={cn(
        'py-16 sm:py-24',
        tone === 'default' && 'bg-hueso',
        tone === 'paper' && 'bg-paper',
        tone === 'cafe' && 'bg-cafe text-paper',
      )}
    >
      <Container>
        <div className="grid items-center gap-10 lg:grid-cols-2 lg:gap-16">
          <div className={cn(reverse && 'lg:order-2')}>
            <EditorialImage
              src={imageSrc}
              alt={imageAlt}
              fill
              parallax
              aspectClassName={imageAspect}
              sizes="(min-width: 1024px) 50vw, 100vw"
              caption={caption}
              credit={credit}
              tone={dark ? 'light' : 'default'}
            />
          </div>
          <Reveal className={cn(reverse && 'lg:order-1')}>
            <SectionHeading
              id={id ? `${id}-titulo` : undefined}
              overline={overline}
              title={title}
              tone={dark ? 'light' : 'default'}
              headingSize="lg"
            />
            <div
              className={cn(
                'mt-6 space-y-4 font-body text-[0.98rem] leading-[1.75] sm:text-base',
                dark ? 'text-crema/85' : 'text-tinta/80',
              )}
            >
              {children}
            </div>
          </Reveal>
        </div>
      </Container>
    </section>
  );
}
