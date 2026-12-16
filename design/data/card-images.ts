/// <reference types="vite/client" />
import { artId, waitingForArt } from '../../src/cards/identity';
import { publishedIds, publishedImage } from '../../src/cards/published-art';
import type { CardView } from '../../src/ui/card';

export interface CardImage { src: string; meme?: string }

let cache: Map<string, CardImage> | undefined;

// Public builds never enumerate the authoring directory.
export async function loadCardImages(): Promise<Map<string, CardImage>> {
  if (cache) return cache;
  cache = new Map();
  for (const id of publishedIds()) {
    const src = publishedImage(id, import.meta.env.BASE_URL);
    if (src) cache.set(id, { src });
  }
  return cache;
}

export function withImage<T extends CardView>(c: T, map: Map<string, CardImage>): T {
  if (waitingForArt(c.id)) return { ...c, image: undefined, meme: undefined };
  const hit = map.get(artId(c.id));
  return hit ? { ...c, image: hit.src } : c;
}

export function attachImages(cards: CardView[], redraw: () => void): void {
  void loadCardImages().then((map) => {
    for (const c of cards) {
      const n = withImage(c, map);
      c.image = n.image;
      c.meme = n.meme;
    }
    redraw();
  });
}
