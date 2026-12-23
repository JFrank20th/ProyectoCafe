'use client';

import { useParams } from 'next/navigation';

import { StoryForm } from '@/components/web/story-form';

export default function WebHistoriaEditarPage() {
  const params = useParams<{ id: string }>();
  return <StoryForm storyId={Number(params.id)} />;
}
